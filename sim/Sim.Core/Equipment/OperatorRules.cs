using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Equipment
{
    /// <summary>Who works a machine (spec 044 §3.2).</summary>
    public enum OperatorKind
    {
        None = 0,
        Founder = 1,
        Hand = 2,

        /// <summary>A ploughman or driver from the board: a <see cref="Worker"/> whose place is the machine's (ADR 0299).</summary>
        Hired = 3,
    }

    /// <summary>Why a machine stopped for want of an operator (spec 044 §3.7, §3.8).</summary>
    public enum IdleReason
    {
        Cleared = 0,

        /// <summary>He died, retired, moved away, lapsed or was let go.</summary>
        Gone = 1,
        Unpaid = 2,

        /// <summary>An older town's season of grace ran out with nobody named.</summary>
        GraceEnded = 3,

        /// <summary>He took up another machine.</summary>
        Moved = 4,
    }

    /// <summary>
    /// A machine is someone's day (spec 044, ADR 0299): a plough or tractor runs only with an operator, who gives it hours for each
    /// acre it works that day, your fields first and then the neighbours'. A hand's or your hours come off the fields.
    /// </summary>
    public static class OperatorRules
    {
        private const long Day = ClockDef.SecondsPerDay;

        /// <summary>The <see cref="Worker.Place"/> (and the job post's) of a machine kind's hired operator, below the board's other posts.</summary>
        public static long Place(int kind) { return -10 - kind; }

        public static bool IsPlace(long place) { return place <= -10; }

        public static int KindOf(long place) { return (int)(-10 - place); }

        private static MachineDef Def(Simulation sim, Machine m) { return EquipmentRules.Defs(sim).Machines[m.Kind]; }

        public static Worker HiredFor(Simulation sim, int kind) { return sim.State.People?.Workers.Find(w => w.Place == Place(kind)); }

        /// <summary>Who works it now: None when nobody is named or the one named can't (gone, lapsed).</summary>
        public static OperatorKind Of(Simulation sim, Machine m)
        {
            switch (m.Operator)
            {
                case OperatorKind.Founder: return OperatorKind.Founder;
                case OperatorKind.Hand:
                    Hand h = sim.State.People?.Hand(m.OperatorId);
                    return h != null && h.Contract == ContractState.Active ? OperatorKind.Hand : OperatorKind.None;
                case OperatorKind.Hired: return HiredFor(sim, m.Kind) != null ? OperatorKind.Hired : OperatorKind.None;
                default: return OperatorKind.None;
            }
        }

        /// <summary>An older town's machine still in its season of grace (spec 044 §3.8).</summary>
        public static bool Graced(Simulation sim, Machine m) { return m.GraceUntil > sim.State.Clock.SimTime; }

        /// <summary>It has what it needs of a person: none asked, one named, or the grace.</summary>
        public static bool Manned(Simulation sim, Machine m) { return !Def(sim, m).NeedsOperator || Of(sim, m) != OperatorKind.None || Graced(sim, m); }

        /// <summary>Hours a day its operator has for it (spec 044 §3.3): 0 on a course or sick leave.</summary>
        public static Fixed AvailableHours(Simulation sim, Machine m)
        {
            switch (Of(sim, m))
            {
                case OperatorKind.Founder: return FounderRules.LabourRate(sim);
                case OperatorKind.Hand: return PeopleRules.HandHours(sim, sim.State.People.Hand(m.OperatorId));
                case OperatorKind.Hired:
                    Worker w = HiredFor(sim, m.Kind);
                    if (WorkRules.Away(w)) return Fixed.Zero;
                    HandDef hand = sim.Config.Game.People.Hand;
                    return hand.HoursPerDay * (hand.ProductivityBase + hand.ProductivityPerSkill * w.Skill.MulRatio(1, 100));
                default: return Fixed.Zero;
            }
        }

        /// <summary>Your growing fields it works today (the cap already taken, see <see cref="EquipmentRules.Cover"/>).</summary>
        public static int AcresToday(Simulation sim, Machine m, int[] cover)
        {
            int n = 0;
            foreach (Crop c in sim.State.Farm.Crops) if (c.State == CropState.Growing && cover[c.TileId] == m.Kind) n++;
            return n;
        }

        /// <summary>Your growing fields it would work if its operator had all the hours.</summary>
        public static int AcresWanted(Simulation sim, Machine m, int[] cover)
        {
            int slots = Def(sim, m).Acres, n = 0;
            foreach (int t in EquipmentRules.Fields(sim))
            {
                if (cover[t] >= 0 && cover[t] != m.Kind) continue; // another machine's
                if (slots-- == 0) break;
                if (sim.State.Farm.CropOn(t)?.State == CropState.Growing) n++;
            }
            return n;
        }

        /// <summary>The hours a day it saves on your growing fields under it.</summary>
        public static Fixed SavedHours(Simulation sim, Machine m, int[] cover)
        {
            Fixed saved = Fixed.Zero;
            foreach (Crop c in sim.State.Farm.Crops)
                if (c.State == CropState.Growing && cover[c.TileId] == m.Kind)
                    saved += sim.Config.Game.Farm.Crops[c.Def].LabourPerAcrePerDay * OrchardRules.CropShare(sim, c.TileId) * Def(sim, m).LabourCut;
            return saved;
        }

        /// <summary>The neighbours' acres it works a day (ADR 0137, ADR 0299): what its operator's hours left after your fields allow, to the cap.</summary>
        public static int NeighbourAcres(Simulation sim, Machine m, int[] cover)
        {
            MachineDef d = Def(sim, m);
            if (!m.HireOut || m.Leased || d.CustomAcresPerDay == 0 || !EquipmentRules.Running(sim, m) || Town.EventRules.AnyFlag(sim, Town.EventRules.TractorParked)) return 0;
            if (!d.NeedsOperator || Of(sim, m) == OperatorKind.None) return EquipmentRules.HasDriver(sim) ? d.CustomAcresPerDay : 0; // the grace keeps the old rule
            return SpareAcres(sim, m, cover);
        }

        /// <summary>The neighbours' acres the hiring-out figures reckon on: what the operator's spare hours allow now, else the cap.</summary>
        public static int HireAcres(Simulation sim, Machine m)
        {
            return Def(sim, m).NeedsOperator && Of(sim, m) != OperatorKind.None ? SpareAcres(sim, m, EquipmentRules.Cover(sim)) : Def(sim, m).CustomAcresPerDay;
        }

        private static int SpareAcres(Simulation sim, Machine m, int[] cover)
        {
            MachineDef d = Def(sim, m);
            if (d.OperatorHoursPerAcre == Fixed.Zero) return d.CustomAcresPerDay;
            Fixed left = AvailableHours(sim, m) - d.OperatorHoursPerAcre.MulRatio(AcresToday(sim, m, cover), 1);
            int n = 0;
            while (n < d.CustomAcresPerDay && left >= d.OperatorHoursPerAcre) { left -= d.OperatorHoursPerAcre; n++; }
            return n;
        }

        /// <summary>Hours a day it takes from its operator: your growing fields under it, then the neighbours'.</summary>
        public static Fixed Hours(Simulation sim, Machine m, int[] cover)
        {
            if (Of(sim, m) == OperatorKind.None || !EquipmentRules.Running(sim, m)) return Fixed.Zero;
            return Def(sim, m).OperatorHoursPerAcre.MulRatio(AcresToday(sim, m, cover) + NeighbourAcres(sim, m, cover), 1);
        }

        /// <summary>The hours a day the machines take from you (<paramref name="who"/> Founder) or from a hand.</summary>
        public static Fixed Taken(Simulation sim, OperatorKind who, long handId = 0)
        {
            Fixed hours = Fixed.Zero;
            if (!EquipmentRules.On(sim)) return hours;
            int[] cover = null;
            foreach (Machine m in sim.State.Equipment.Machines)
            {
                if (m.Operator != who || who == OperatorKind.Hand && m.OperatorId != handId) continue;
                hours += Hours(sim, m, cover ?? (cover = EquipmentRules.Cover(sim)));
            }
            return hours;
        }

        /// <summary>A hand, the founder or a hired worker starts on a machine; who was on it goes, and it leaves any other of theirs.</summary>
        internal static void Set(Simulation sim, Machine m, OperatorKind who, long id)
        {
            FarmSystem.Accrue(sim);
            foreach (Machine other in sim.State.Equipment.Machines)
                if (other != m && other.Operator == who && other.OperatorId == id && who != OperatorKind.Hired) Clear(sim, other, IdleReason.Moved);
            if (m.Operator == OperatorKind.Hired && (who != OperatorKind.Hired || m.OperatorId != id)) Dismiss(sim, m.Kind, m.OperatorId, true);
            m.Operator = who;
            m.OperatorId = id;
            m.GraceUntil = 0;
            Fuel(sim, m);
            FarmSystem.Refresh(sim);
            sim.Emit(new MachineOperatorSet(sim.State.Clock.SimTime, m.Id, Def(sim, m).Id, who, id));
        }

        internal static void Clear(Simulation sim, Machine m, IdleReason reason)
        {
            FarmSystem.Accrue(sim);
            if (m.Operator == OperatorKind.Hired) Dismiss(sim, m.Kind, m.OperatorId, reason == IdleReason.Cleared);
            m.Operator = OperatorKind.None;
            m.OperatorId = 0;
            m.GraceUntil = 0;
            FarmSystem.Refresh(sim);
            sim.Emit(new MachineIdle(sim.State.Clock.SimTime, m.Id, Def(sim, m).Id, reason));
        }

        /// <summary>The diesel that naming someone on it now would buy (0 once paid this season).</summary>
        public static long DieselDue(Simulation sim, Machine m)
        {
            if (m.FuelledSeason == Season(sim)) return 0;
            long grace = m.GraceUntil;
            m.GraceUntil = long.MaxValue; // counted as worked, then put back
            long diesel = EquipmentRules.RestOfSeason(sim, EquipmentRules.Diesel(sim, Def(sim, m), EquipmentRules.Acres(sim, m.Kind)));
            m.GraceUntil = grace;
            return diesel;
        }

        /// <summary>The season's diesel, when naming someone is the first time it can work this season (a purchase with nobody named buys none).</summary>
        private static void Fuel(Simulation sim, Machine m)
        {
            long season = Season(sim);
            if (m.FuelledSeason == season) return;
            long diesel = EquipmentRules.RestOfSeason(sim, EquipmentRules.Diesel(sim, Def(sim, m), EquipmentRules.Acres(sim, m.Kind)));
            if (diesel > 0 && !sim.State.Ledger.CanAfford(diesel))
            {
                m.Unpaid = true;
                sim.Emit(new ObligationUnpaid(sim.State.Clock.SimTime, "Equipment", Def(sim, m).Id, diesel));
                return;
            }
            if (diesel > 0)
            {
                sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.machineDiesel", "machine:" + m.Id, new Posting(Account.Power, diesel), new Posting(Account.Cash, -diesel));
                m.FuelledSeason = season;
                m.Unpaid = false;
            }
        }

        private static long Season(Simulation sim) { return sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1; }

        // ---- the hired operator ----

        /// <summary>The offer is taken (spec 044 §3.2): the rest of the season's wage upfront, and he takes the machine.</summary>
        internal static void Hire(Simulation sim, Applicant a, long wage, int fairness)
        {
            PeopleState s = sim.State.People;
            long t = sim.State.Clock.SimTime;
            int kind = KindOf(a.Place);
            Machine m = EquipmentRules.OfKind(sim, kind);
            Citizen c = a.CitizenId == 0 ? null : sim.State.Citizens.Citizen(a.CitizenId);
            var w = new Worker
            {
                Id = s.NextWorkerId++, Place = a.Place, CitizenId = a.CitizenId, Name = a.Name, Skill = c == null ? Fixed.FromInt(a.Skill) : c.Skill,
                Trait1 = a.Trait1, Trait2 = a.Trait2, Wage = wage, Fairness = fairness, HiredAt = t,
            };
            s.Workers.Add(w);
            long prepay = PeopleRules.RestOfSeason(sim, wage);
            Pay(sim, w, prepay);
            if (c != null)
            {
                c.Job = CitizenJob.Machine;
                c.Story.Add(new StoryLine(StoryKind.Hired, t, 0));
                HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
            }
            s.Applicants.RemoveAll(x => x.Place == a.Place);
            s.Posts.RemoveAll(x => x.Place == a.Place);
            sim.Emit(new WorkerHired(t, a.Place, w.Id, wage, prepay));
            Set(sim, m, OperatorKind.Hired, w.Id);
        }

        private static void Pay(Simulation sim, Worker w, long amount)
        {
            if (amount <= 0) return;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.operatorWage", "worker:" + w.Id, new Posting(Account.HiredLabour, amount), new Posting(Account.Cash, -amount));
        }

        /// <summary>He goes: with severance when you let him go after his first season (spec 015 §3.9), a townsperson back to outside work.</summary>
        /// <summary>What letting a hired operator go now would cost: nothing in his first season (spec 015 §3.9).</summary>
        public static long Severance(Simulation sim, Worker w)
        {
            return w.SeasonsWorked > 0 ? System.Math.Min(Money.MulRate(w.Wage, sim.Config.Game.People.Hand.SeveranceShare), sim.State.Ledger.Cash) : 0;
        }

        private static void Dismiss(Simulation sim, int kind, long workerId, bool letGo)
        {
            PeopleState s = sim.State.People;
            Worker w = s?.Workers.Find(x => x.Place == Place(kind) && x.Id == workerId);
            if (w == null) return;
            if (letGo)
            {
                long severance = Severance(sim, w);
                if (severance > 0)
                    sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.severance", "worker:" + w.Id, new Posting(Account.HiredLabour, severance), new Posting(Account.Cash, -severance));
                HrRules.Repute(sim, w.SeasonsWorked == 0 ? sim.Config.Game.People.Reputation.ProbationLetGo : severance > 0 ? sim.Config.Game.People.Reputation.Severance : 0);
            }
            Remove(sim, w);
        }

        private static void Remove(Simulation sim, Worker w)
        {
            HrRules.Gone(sim, w);
            sim.State.People.Workers.Remove(w);
            Citizen c = w.CitizenId == 0 ? null : sim.State.Citizens?.Citizen(w.CitizenId);
            if (c == null) return;
            c.Skill = w.Skill;
            if (c.Job != CitizenJob.Machine) return;
            c.Job = CitizenJob.None;
            HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
        }

        /// <summary>
        /// Hourly and at each close: a hired operator who died, moved away or turned elder goes; one whose machine is gone goes; a
        /// machine whose named operator can't work it any more is left with nobody, with a note.
        /// </summary>
        internal static void Sweep(Simulation sim)
        {
            if (!EquipmentRules.On(sim) || sim.State.People == null) return;
            foreach (Worker w in sim.State.People.Workers.ToArray())
            {
                if (!IsPlace(w.Place)) continue;
                Citizen c = w.CitizenId == 0 ? null : sim.State.Citizens?.Citizen(w.CitizenId);
                bool left = c != null && (!c.Living || c.Job != CitizenJob.Machine);
                bool retired = c != null && !left && HouseholdRules.IsElder(sim, c);
                Machine theirs = EquipmentRules.OfKind(sim, KindOf(w.Place)); // a lease given back and taken again is a new machine
                if (!left && !retired && theirs != null && theirs.Operator == OperatorKind.Hired && theirs.OperatorId == w.Id) continue;
                Remove(sim, w);
                if (retired)
                {
                    c.Job = CitizenJob.Retired;
                    c.Story.Add(new StoryLine(StoryKind.Retired, sim.State.Clock.SimTime, 0));
                    HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
                }
                sim.Emit(new WorkerLeft(sim.State.Clock.SimTime, w.Place, w.Id, 0));
            }
            foreach (Machine m in sim.State.Equipment.Machines)
                if (m.Operator != OperatorKind.None && Of(sim, m) == OperatorKind.None) Clear(sim, m, IdleReason.Gone);
            // Word sent out for a machine that is gone goes with it.
            sim.State.People.Posts.RemoveAll(x => IsPlace(x.Place) && EquipmentRules.OfKind(sim, KindOf(x.Place)) == null);
            sim.State.People.Applicants.RemoveAll(x => IsPlace(x.Place) && EquipmentRules.OfKind(sim, KindOf(x.Place)) == null);
        }

        /// <summary>The ledger reference of someone on your own books: an operator is a worker, so their id is not a hand's.</summary>
        internal static string StaffRef(IStaff w) { return (w is Worker k && IsPlace(k.Place) ? "worker:" : "hand:") + w.Id; }

        /// <summary>
        /// The close (spec 044 §3.5, §3.10): each hired operator's season paid upfront; one you can't pay leaves at once (ADR 0299, G10),
        /// and so does one refused a raise and still underpaid. Then a grace that has run out is told.
        /// </summary>
        internal static void AtClose(Simulation sim)
        {
            if (!EquipmentRules.On(sim) || sim.State.People == null) return;
            long t = sim.State.Clock.SimTime;
            Sweep(sim);
            foreach (Worker w in sim.State.People.Workers.ToArray())
            {
                if (!IsPlace(w.Place)) continue;
                Machine m = EquipmentRules.OfKind(sim, KindOf(w.Place));
                if (HrRules.Leaves(sim, w))
                {
                    sim.Emit(new WorkerLeft(t, w.Place, w.Id, 0));
                    Clear(sim, m, IdleReason.Gone);
                    continue;
                }
                long wage = Town.PolicyRules.WageFloor(sim, w.Wage, HiringRules.MarketWage(sim, w.Place));
                if (!sim.State.Ledger.CanAfford(wage - w.Hr.Advance))
                {
                    sim.Emit(new ObligationUnpaid(t, "Wages", "worker:" + w.Id, wage));
                    HrRules.Repute(sim, sim.Config.Game.People.Reputation.Lapse);
                    Clear(sim, m, IdleReason.Unpaid);
                    continue;
                }
                Pay(sim, w, wage - HrRules.RepayAdvance(sim, w, sim.State.Ledger, "worker:" + w.Id));
                w.Wage = wage;
                sim.Emit(new ObligationPaid(t, "Wages", "worker:" + w.Id, wage));
                HiringRules.Renewed(sim, w); // the season's skill, then a raise may be asked (ADR 0081)
            }
            foreach (Machine m in sim.State.Equipment.Machines)
                if (m.GraceUntil != 0 && m.GraceUntil <= t && m.Operator == OperatorKind.None)
                {
                    m.GraceUntil = 0;
                    sim.Emit(new MachineIdle(t, m.Id, Def(sim, m).Id, IdleReason.GraceEnded));
                }
        }

        /// <summary>A save from before schema 40 (spec 044 §3.8): each plough and tractor works on unnamed until this season ends.</summary>
        /// <remarks>On the state alone: a <see cref="Simulation"/> would mend the town.</remarks>
        internal static bool Migrate(GameState state, SimConfig config)
        {
            EquipmentDefs defs = config.Game?.Equipment;
            if (defs == null || state.Equipment == null) return false;
            long season = state.Clock.SimTime / config.Clock.SecondsPerSeason + 1;
            bool any = false;
            foreach (Machine m in state.Equipment.Machines)
            {
                if (!defs.Machines[m.Kind].NeedsOperator) continue;
                m.GraceUntil = season * config.Clock.SecondsPerSeason;
                m.FuelledSeason = season;
                any = true;
            }
            return any;
        }
    }
}
