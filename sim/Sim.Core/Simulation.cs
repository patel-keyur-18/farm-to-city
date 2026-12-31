using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.People;
using Sim.Core.Scheduling;
using Sim.Core.Time;
using Sim.Core.Weather;

namespace Sim.Core
{
    /// <summary>
    /// The simulation: the game state plus the rules that change it. State changes only through
    /// <see cref="Execute"/>; the UI reads <see cref="State"/> and the emitted events.
    /// Same seed + same timestamped commands = same state (spec 001, CLAUDE.md determinism rules).
    /// </summary>
    public sealed class Simulation
    {
        public GameState State { get; }
        public SimConfig Config { get; }
        public ClockDef Clock { get { return Config.Clock; } }
        public WeatherSet Weather { get { return Config.Weather; } }

        /// <summary>
        /// Set by the app: a system that throws in a pass is reported here and the systems after it still run that pass (ADR 0143). Left null (tests,
        /// the balancer) the exception propagates at once, so a bug still fails loudly.
        /// </summary>
        public static Action<ISimSystem, ItemClass, Exception> SystemFailed { get; set; }

        private readonly List<ISimSystem> _systems = new List<ISimSystem>();
        private readonly Dictionary<string, IJobHandler> _handlers = new Dictionary<string, IJobHandler>(StringComparer.Ordinal);
        private readonly List<SimEvent> _events = new List<SimEvent>();
        private readonly List<SimEvent> _awayReport = new List<SimEvent>();

        private Simulation(SimConfig config, GameState state)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            State = state;

            AddSystem(new TimeSystem());
            AddSystem(new WeatherSystem());
            if (config.Game != null)
            {
                AddSystem(new LandSystem());
                AddSystem(new FarmSystem());
                AddSystem(new MarketSystem());
                AddSystem(new FounderSystem());
                AddSystem(new FinanceSystem());
                if (config.Game.People != null) AddSystem(new PeopleSystem());
                if (config.Game.Livestock != null) AddSystem(new Livestock.LivestockSystem());
                if (config.Game.Population != null && config.Game.People != null) AddSystem(new People.PopulationSystem());
                if (config.Game.Businesses != null) AddSystem(new Business.BusinessSystem());
                if (config.Game.Equipment != null) AddSystem(new Equipment.EquipmentSystem());
                if (config.Game.Treasury != null) AddSystem(new Town.TreasurySystem());
                if (config.Game.Events != null) AddSystem(new Town.EventsSystem()); // spec 027: last, after the treasury
            }
            foreach (ISimSystem s in config.ExtraSystems) AddSystem(s);
            var handlers = new List<IJobHandler>();
            if (config.Game != null) handlers.AddRange(new IJobHandler[] { new FarmSystem.CropGrowth(), new FarmSystem.GardenGrowth(), new FarmSystem.TreeMaturity(), new FarmSystem.OrchardMaturity(), new FarmSystem.PestCheck(), new MarketSystem.MandiReturn() });
            if (config.Game?.People != null) handlers.Add(new PeopleSystem.HutBuild());
            if (config.Game?.Home != null) handlers.Add(new HomeRules.Done());
            if (config.Game?.Livestock != null) handlers.Add(new Livestock.LivestockSystem.ShedBuild());
            if (config.Game?.Population != null && config.Game.People != null) handlers.Add(new People.HouseRules.Build());
            if (config.Game?.School != null)
            {
                handlers.Add(new People.SchoolRules.Build());
                handlers.Add(new People.SchoolRules.ClassEnds());
            }
            if (config.Game?.Businesses != null) { handlers.Add(new Business.BusinessRules.Build()); handlers.Add(new Business.BusinessRules.Enlarged()); }
            if (config.Game?.Township != null) handlers.Add(new Land.LandSystem.SlowSaleDue());
            if (config.Game?.Township != null)
            {
                handlers.Add(new Town.RoadRules.Build());
                handlers.Add(new Town.HighwayRules.Build());
                handlers.Add(new Town.SecondarySchoolRules.Build());
                handlers.Add(new Town.StationRules.Build());
                handlers.Add(new Town.FloodRules.Build());
                handlers.Add(new Town.SolarRules.Build());
                handlers.Add(new Town.CollegeRules.Build());
                handlers.Add(new Town.HospitalRules.Build());
                handlers.Add(new Town.ClinicRules.Build());
                handlers.Add(new Town.ClinicRules.BuildQuarters());
                handlers.Add(new Town.ClinicRules.Arrive());
                handlers.Add(new Town.CivicRules.Arrive());
                handlers.Add(new Town.FestivalRules.Held());
                handlers.Add(new Town.ConstructionRules.Done());
                handlers.Add(new Town.RoadWayRules.Sanction());
                handlers.Add(new Town.RoadWayRules.Repaired());
                handlers.Add(new Town.TrafficRules.Sanction());
                handlers.Add(new Town.TrafficRules.Widened());
                handlers.Add(new Town.TrafficPoliceRules.Begin());
            }
            handlers.AddRange(config.JobHandlers);
            foreach (IJobHandler h in handlers)
            {
                if (_handlers.ContainsKey(h.JobType)) throw new ArgumentException("Duplicate job handler for '" + h.JobType + "'.");
                _handlers.Add(h.JobType, h); // lookup only; never iterated
            }
        }

        /// <summary>Creates a new game at t = localSecondsSinceMidnight (spec 001 §3.2).</summary>
        public static Simulation NewGame(SimConfig config, NewGame command)
        {
            if (command.LocalSecondsSinceMidnight < 0 || command.LocalSecondsSinceMidnight >= ClockDef.SecondsPerDay)
                throw new ArgumentOutOfRangeException(nameof(command), "localSecondsSinceMidnight must be 0–86 399.");

            var state = new GameState { Seed = command.Seed };
            state.Clock.SimTime = command.LocalSecondsSinceMidnight;
            state.Clock.LastWallUtc = command.StartWallUtc;
            var sim = new Simulation(config, state);
            state.CommandLog.Add(state.Clock.SimTime, command);
            WeatherSystem.Initialise(sim);
            if (config.Game != null)
            {
                state.Land = new LandState();
                state.Ledger = new Ledger();
                state.Finance = new FinanceState();
                MarketSystem.Initialise(sim); // first: land prices and building costs read the price index
                LandSystem.Initialise(sim);
                FarmSystem.Initialise(sim);
                FinanceSystem.Initialise(sim);
                if (config.Game.Credit != null) state.Credit = new CreditState { Score = config.Game.Credit.Score.StartScore, NoticeAnnounced = true };
                FounderRules.PayFirstSeason(sim);
                if (config.Game.People != null) PeopleSystem.Initialise(sim);
                if (config.Game.Livestock != null) state.Livestock = new Livestock.LivestockState();
                if (config.Game.Population != null && config.Game.People != null) state.Citizens = new People.CitizensState();
                if (config.Game.Businesses != null) state.Businesses = new Business.BusinessesState();
                if (config.Game.Godown != null) state.Godown = new Market.GodownState();
                if (config.Game.Irrigation != null) state.Irrigation = new Land.IrrigationState();
                if (config.Game.Equipment != null) state.Equipment = new Equipment.EquipmentState { HiredUntil = new long[config.Game.Equipment.Machines.Count] };
                if (config.Game.Orchard != null) state.Orchards = new Farm.OrchardState();
                if (config.Game.Shops != null) state.Shops = Business.ShopsState.New(config);
                if (config.Game.Treasury != null) state.Treasury = new Town.TreasuryState();
                if (config.Game.Township != null) state.Township = new Town.TownshipState();
                if (config.Game.Chronicle != null) state.Chronicle = new History.ChronicleState(config.Game.Farm.Crops.Count);
                if (config.Game.Onboarding != null)
                {
                    state.Guidance = new Progress.GuidanceState();
                    state.Era = new Progress.EraState();
                    state._stepCount = config.Game.Onboarding.Steps.Count;
                }
            }

            History.ChronicleRules.Founding(sim); // spec 029 §3.2: the first line, once the land is the founder's

            // The first passes are at the next boundary strictly after the start time.
            long t = state.Clock.SimTime;
            foreach (ItemClass pass in new[] { ItemClass.Hourly, ItemClass.Daily, ItemClass.Seasonal, ItemClass.Yearly })
            {
                long period = sim.PassPeriod(pass);
                sim.SchedulePass(pass, (t / period + 1) * period);
            }
            return sim;
        }

        /// <summary>
        /// A simulation continuing from a saved state (the developer panel's snapshot and restore, and the save system of spec 007).
        /// The state is used as given: pass a clone to keep the original.
        /// </summary>
        public static Simulation FromState(SimConfig config, GameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var sim = new Simulation(config, state);
            sim.MendLostPasses();
            Farm.HomeRules.Mend(sim); // a town saved while a home had four garden beds keeps the first two (ADR 0292)
            Town.RoadWayRules.Mend(sim); // the six roads' state, and the main road's clock for a town whose link road was built before schema 33 (spec 039 AC-12)
            Town.LandUseRules.Mend(sim); // a town past the Township before schema 30 gets its plan at the load (spec 036 §3.3)
            History.ChronicleRules.Begin(sim); // an older save: "The Chronicle begins" (spec 029 §3.1)
            return sim;
        }

        /// <summary>The state as it is, nothing mended: for a step of the loader that must leave the rest of an older save as it was (spec 048 §3.5).</summary>
        internal static Simulation Unmended(SimConfig config, GameState state) { return new Simulation(config, state); }

        /// <summary>
        /// A town saved after a pass was lost (an exception inside a pass used to drop it for good): every pass class is scheduled
        /// again at its next boundary and the weather buffer is brought up to the clock. Nothing changes in a healthy town.
        /// </summary>
        private void MendLostPasses()
        {
            long t = State.Clock.SimTime;
            foreach (ItemClass pass in new[] { ItemClass.Hourly, ItemClass.Daily, ItemClass.Seasonal, ItemClass.Yearly })
            {
                if (State.Scheduler.Has(pass)) continue;
                long period = PassPeriod(pass);
                SchedulePass(pass, (t / period + 1) * period);
            }
            WeatherSystem.Mend(this);
        }

        /// <summary>
        /// Rebuilds a simulation from a command log: the first command must be <see cref="Commands.NewGame"/>.
        /// Every command must be accepted again, or the replay has diverged and this throws.
        /// </summary>
        public static Simulation Replay(SimConfig config, IReadOnlyList<Command> commands)
        {
            if (commands == null || commands.Count == 0 || !(commands[0] is NewGame newGame))
                throw new ArgumentException("A replay starts with a NewGame command.", nameof(commands));
            Simulation sim = NewGame(config, newGame);
            for (int i = 1; i < commands.Count; i++)
            {
                CommandResult r = sim.Execute(commands[i]);
                if (!r.Accepted)
                    throw new InvalidOperationException("Replay diverged: command " + i + " (" + commands[i].GetType().Name + ") was " + r + ".");
            }
            return sim;
        }

        /// <summary>Validates and applies a command. Accepted commands are recorded in the command log.</summary>
        public CommandResult Execute(Command command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            long at = State.Clock.SimTime;
            long fromWall = State.Clock.LastWallUtc;
            CommandResult result = command.Apply(this);
            if (!result.Accepted) return result;
            // A live Sync joins the run of live Syncs before it (spec 007 §3.2); away and backwards Syncs stay as they are.
            if (command is Sync sync && sync.NowWallUtc >= fromWall && sync.NowWallUtc - fromWall <= Clock.AwayThresholdSeconds)
                State.CommandLog.AddLive(at, fromWall, sync.NowWallUtc);
            else State.CommandLog.Add(at, command);
            return result;
        }

        /// <summary>
        /// What <see cref="Execute"/> would say about a command right now, without changing anything: it runs on a copy of the
        /// state. The view layer uses it to grey out an action and show why (spec 008 §3.6, "a rejected action"). Never logged.
        /// </summary>
        public CommandResult Preview(Command command) { return Preview(command, out _); }

        /// <summary>This simulation is a copy made by <see cref="Preview(Command, out Simulation)"/>: a chance the player must not see the result of (a tender's outside bids) is not drawn on it (spec 041 §3.8).</summary>
        public bool Previewing { get; private set; }

        /// <summary>
        /// As <see cref="Preview(Command)"/>, also returning the copy the command ran on, so a confirm card can show what it would change
        /// (cash, loans) before the player says yes (spec 008 §3.15). The copy is the view's to read and drop.
        /// </summary>
        public CommandResult Preview(Command command, out Simulation after)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            after = new Simulation(Config, State.Clone(withCommandLog: false)) { Previewing = true };
            return command.Apply(after);
        }

        /// <summary>Shorthand for <c>Execute(new AdvanceTo(target, mode))</c>.</summary>
        public CommandResult AdvanceTo(long target, AdvanceMode mode = AdvanceMode.Live)
        {
            return Execute(new AdvanceTo(target, mode));
        }

        /// <summary>Events emitted since the last <see cref="DrainEvents"/>, in order.</summary>
        public IReadOnlyList<SimEvent> PendingEvents { get { return _events; } }

        /// <summary>Returns and clears the pending events.</summary>
        public List<SimEvent> DrainEvents()
        {
            var copy = new List<SimEvent>(_events);
            _events.Clear();
            return copy;
        }

        /// <summary>The events of the most recent away advance, ending with AwayAdvanceCompleted (the While-you-were-away report).</summary>
        public IReadOnlyList<SimEvent> LastAwayReport { get { return _awayReport; } }

        /// <summary>The season index since t = 0: the ledger period of an entry posted now (spec 005 §3.1).</summary>
        public long Period { get { return State.Clock.SimTime / Clock.SecondsPerSeason; } }

        /// <summary>
        /// The period of the time just ended: at a season boundary, the closing season. Daily-pass accruals for the
        /// day that ended post here (prepaid expensing, day labour, home use), so they belong to the season they
        /// were earned or used in (spec 005 AC-9).
        /// </summary>
        internal long AccrualPeriod { get { return State.Clock.SimTime == 0 ? 0 : (State.Clock.SimTime - 1) / Clock.SecondsPerSeason; } }

        /// <summary>The weather of the current spell.</summary>
        public WeatherTypeDef CurrentWeather
        {
            get { return Weather.Types[State.Weather.WeatherOf(Calendar.SpellAt(State.Clock.SimTime, Clock))]; }
        }

        /// <summary>
        /// The forecast for the next forecastSpells spells (spec 001 §3.6). Deterministic: asking twice at the
        /// same sim time gives the same answer.
        /// </summary>
        public IReadOnlyList<ForecastEntry> Forecast()
        {
            return WeatherSystem.ComputeForecast(this, Calendar.SpellAt(State.Clock.SimTime, Clock));
        }

        /// <summary>
        /// Jobs due at or before <paramref name="untilSimTime"/>, in processing order, with their wall-clock due
        /// times (spec 001 §3.7). The platform layer asks for <c>simTime + awayCap</c>: later jobs can't complete
        /// during a single absence.
        /// </summary>
        public List<UpcomingJob> UpcomingJobs(long untilSimTime)
        {
            var list = new List<UpcomingJob>();
            foreach (ScheduledItem item in State.Scheduler.InOrder())
            {
                if (item.DueTime > untilSimTime) break;
                if (item.Class != ItemClass.Job) continue;
                Job job = State.Jobs.Find(item.JobId);
                if (job == null || job.State != JobState.Running) continue;
                list.Add(new UpcomingJob(job.Id, job.Type, job.TargetId, item.DueTime, WallTimeOf(item.DueTime)));
            }
            return list;
        }

        /// <summary>The wall-clock time (Unix seconds, UTC) of a sim time: lastWallUtc + (t − simTime).</summary>
        public long WallTimeOf(long simTime)
        {
            return State.Clock.LastWallUtc + (simTime - State.Clock.SimTime);
        }

        // ---- Used by systems, job handlers and commands ----

        /// <summary>How many events are waiting: where an away advance's report starts.</summary>
        internal int PendingCount { get { return _events.Count; } }

        internal void Emit(SimEvent e) { _events.Add(e); History.ChronicleRules.Observe(this, e); }

        /// <summary>Starts a job of a registered type, due at <paramref name="dueTime"/> (≥ the current sim time).</summary>
        internal Job ScheduleJob(string type, long targetId, long dueTime)
        {
            if (!_handlers.TryGetValue(type, out IJobHandler handler))
                throw new ArgumentException("No job handler for '" + type + "'.", nameof(type));
            if (dueTime < State.Clock.SimTime)
                throw new ArgumentOutOfRangeException(nameof(dueTime), "A job can't be due in the past.");
            Job job = State.Jobs.Add(type, targetId, State.Clock.SimTime, dueTime);
            State.Scheduler.Schedule(dueTime, ItemClass.Job, handler.System, targetId, job.Id);
            return job;
        }

        /// <summary>Removes a job that has not run; the scheduler skips its item when it comes (a listing taken off the market).</summary>
        internal void CancelJob(long jobId) { State.Jobs.Remove(jobId); }

        /// <summary>Marks a job Done and removes it from the job table.</summary>
        internal void CompleteJob(Job job)
        {
            job.State = JobState.Done;
            State.Jobs.Remove(job.Id);
        }

        /// <summary>Processes every item due up to <paramref name="target"/> in live mode.</summary>
        internal void AdvanceLive(long target)
        {
            ProcessUntil(target);
        }

        /// <summary>An away advance of <paramref name="applied"/> seconds, reported with AwayAdvanceCompleted.</summary>
        internal void AdvanceAway(long requested, long applied, bool capped)
        {
            long from = State.Clock.SimTime;
            int firstEvent = _events.Count;
            State.Clock.IsAway = true;
            try
            {
                ProcessUntil(from + applied);
            }
            finally
            {
                State.Clock.IsAway = false;
            }
            EndAway(from, firstEvent, requested, applied, capped);
        }

        /// <summary>
        /// Part of an away advance run in slices (<see cref="Commands.AwayCatchUp"/>, spec 034 §3.2): items due up to <paramref name="target"/>, away.
        /// Processing in pieces is the same as in one go: items run in due order and nothing runs between the pieces (spec 001 AC-10).
        /// </summary>
        internal void StepAway(long target)
        {
            State.Clock.IsAway = true;
            try { ProcessUntil(target); }
            finally { State.Clock.IsAway = false; }
        }

        /// <summary>What an away advance does once its time has passed: the return's announcements, its completion event, the away report.</summary>
        internal void EndAway(long from, int firstEvent, long requested, long applied, bool capped)
        {
            CreditSystem.AnnounceAfterAway(this); // a default reached while away is shown again on return (ADR 0038)
            Business.MallRules.OnReturn(this); // the shops whose lease ran out, and who asks now (spec 051 §3.2): before the report, so it tells you
            Business.ItFirmRules.OnReturn(this); // the season's client roll, if it waited for you (spec 051 §3.5)
            Town.TrafficRules.OnReturn(this); // a road that filled while you were away (spec 053 §3.5): before the report too
            Finance.ShareRules.OnReturn(this); // a company's trouble or its end, if it waited for you (spec 053 §3.2)
            Emit(new AwayAdvanceCompleted(State.Clock.SimTime, from, State.Clock.SimTime, requested, applied, capped));
            _awayReport.Clear();
            for (int i = firstEvent; i < _events.Count; i++) _awayReport.Add(_events[i]);
            Town.RepairRules.OnReturn(this); // a town building's, the same way (spec 046 §3.4)
            Town.RoadWayRules.OnReturn(this); // a step held while you were away lands now (spec 039 G7)
            Town.ConflictRules.Hourly(this); // the one scandal roll owed since the last close, now you are here (spec 041 §3.9)
            Town.EventRules.OnReturn(this); // today's roll, for a player who is now here (after the away report: its cards are new, not something that happened while away)
        }

        // ---- Processing ----

        private void ProcessUntil(long target)
        {
            if (target < State.Clock.SimTime) throw new InvalidOperationException("Time never moves backwards.");
            Scheduler scheduler = State.Scheduler;
            while (scheduler.Count > 0 && scheduler.Peek().DueTime <= target)
            {
                ScheduledItem item = scheduler.Pop();
                State.Clock.SimTime = item.DueTime;
                if (item.Class == ItemClass.Job) RunJob(item);
                else RunPass(item);
            }
            State.Clock.SimTime = target;
        }

        private void RunJob(ScheduledItem item)
        {
            Job job = State.Jobs.Find(item.JobId);
            if (job == null || job.State != JobState.Running) return;
            job.State = JobState.Ready;
            _handlers[job.Type].OnDue(this, job);
        }

        private void RunPass(ScheduledItem item)
        {
            // The next pass is scheduled even if a system throws: the clock keeps moving, and a pass lost for good leaves the
            // weather behind it (the forecast then throws on every refresh). The same order of scheduling as before on the happy path.
            try
            {
                foreach (ISimSystem system in _systems)
                {
                    try { system.OnPass(this, item.Class); }
                    catch (Exception e) when (SystemFailed != null) { SystemFailed(system, item.Class, e); }
                }
            }
            finally
            {
                SchedulePass(item.Class, item.DueTime + PassPeriod(item.Class));
            }
        }

        private void SchedulePass(ItemClass pass, long dueTime)
        {
            State.Scheduler.Schedule(dueTime, pass, SystemOrder.Time, 0, 0);
        }

        private long PassPeriod(ItemClass pass)
        {
            switch (pass)
            {
                case ItemClass.Hourly: return 3600;
                case ItemClass.Daily: return ClockDef.SecondsPerDay;
                case ItemClass.Seasonal: return Clock.SecondsPerSeason;
                case ItemClass.Yearly: return Clock.SecondsPerYear;
                default: throw new ArgumentOutOfRangeException(nameof(pass));
            }
        }

        /// <summary>Inserts a system, keeping the list in system order (stable for equal orders).</summary>
        private void AddSystem(ISimSystem system)
        {
            int i = _systems.Count;
            while (i > 0 && _systems[i - 1].Order > system.Order) i--;
            _systems.Insert(i, system);
        }
    }
}
