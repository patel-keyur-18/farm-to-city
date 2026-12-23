using System;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Market;
using Sim.Core.Scheduling;
using Sim.Core.Town;

namespace Sim.Core.Farm
{
    /// <summary>Why the next home step can or cannot be built now, in the order the rules are checked (spec 034 §3.3).</summary>
    public enum HomeWhy
    {
        Offered = 0,

        /// <summary>No home ladder in this content, or no farm.</summary>
        Off = 1,

        /// <summary>The haveli is built: there is no next step.</summary>
        TopStep = 2,

        /// <summary>A step is being built (one at a time).</summary>
        Building = 3,

        /// <summary>The next step opens in a later era.</summary>
        NotOpenYet = 4,

        /// <summary>Too little cash for its price.</summary>
        NeedCash = 5,
    }

    /// <summary>What the next step costs now: its price, and the bricks your kiln's yard gives it (the pucca's, at their cost).</summary>
    public sealed class HomeQuote
    {
        public HomeStepDef Step { get; internal set; }

        /// <summary>Money paid upfront: the step's price × the index, less the trader's price of your kiln's bricks, plus what they cost your kiln; a project's quote.</summary>
        public long Cost { get; internal set; }

        /// <summary>Bricks taken from your kiln's yard, what they cost it, and what the trader would have charged for them (the saving is the difference).</summary>
        public long KilnBricks { get; internal set; }
        public long KilnCost { get; internal set; }
        public long TraderPrice { get; internal set; }

        /// <summary>The construction quote of a project step (null for a paid one).</summary>
        public BuildQuote Build { get; internal set; }

        /// <summary>Hours from payment (a paid step) or from the materials being in (a project).</summary>
        public int Hours { get; internal set; }
    }

    /// <summary>
    /// The founder's home ladder (spec 034 §3.3, US-290, ADR 0210): the hut becomes a khaprail in the Hamlet, a pucca house in the Village and a haveli
    /// in the Township, one step at a time. The home stays the hut's building: its store, rest, garden beds, tax value, useful life and Livability
    /// follow <see cref="FounderState.HomeStep"/>. A paid step is ready after its hours; the haveli is a construction project like a pucca upgrade.
    /// While a step is built you live in the old home, whose numbers hold until it is done.
    /// </summary>
    public static class HomeRules
    {
        public const string Job = "home.build";

        public static HomeDefs Def(Simulation sim) { return sim.Config.Game?.Home; }

        public static bool On(Simulation sim) { return Def(sim) != null && sim.State.Farm != null; }

        /// <summary>The founder's hut (the building the steps are built on), or null.</summary>
        public static Building Hut(Simulation sim)
        {
            HomeDefs d = Def(sim);
            if (d == null || sim.State.Land == null) return null;
            return sim.State.Land.Buildings.Find(b => b.Def == d.Hut);
        }

        public static bool IsHome(Simulation sim, Building b) { HomeDefs d = Def(sim); return d != null && b.Def == d.Hut; }

        public static int StepIndex(Simulation sim) { return On(sim) ? sim.State.Farm.Founder.HomeStep : 0; }

        /// <summary>The home lived in now (step 0, the hut, when there is no ladder).</summary>
        public static HomeStepDef Step(Simulation sim) { return On(sim) ? Def(sim).Steps[StepIndex(sim)] : null; }

        /// <summary>The next step, or null at the top.</summary>
        public static HomeStepDef Next(Simulation sim)
        {
            if (!On(sim)) return null;
            int i = StepIndex(sim) + 1;
            return i < Def(sim).Steps.Count ? Def(sim).Steps[i] : null;
        }

        /// <summary>The haveli being built (waiting for its materials, or working), or null.</summary>
        public static BuildProject Project(Simulation sim)
        {
            HomeStepDef next = Next(sim);
            if (next == null || !next.IsProject || sim.State.Township == null) return null;
            foreach (BuildProject p in sim.State.Township.Projects) if (p.Kind == next.Project && p.Owner == BuildProject.Yours) return p;
            return null;
        }

        /// <summary>A step is being built.</summary>
        public static bool Building(Simulation sim)
        {
            return On(sim) && (sim.State.Farm.Founder.HomeBuildReadyAt > 0 || Project(sim) != null);
        }

        /// <summary>Beds past what the home gives go, with whatever grew in them (ADR 0292: every home keeps two).</summary>
        internal static void Mend(Simulation sim)
        {
            if (!On(sim)) return;
            var beds = sim.State.Farm.Beds;
            for (int i = beds.Count - 1; i >= Step(sim).GardenBeds; i--)
            {
                if (beds[i].JobId != 0) sim.CancelJob(beds[i].JobId);
                beds.RemoveAt(i);
            }
        }

        // ---- what the home gives ----

        public static long StoreCapacityKg(Simulation sim, BuildingDef hut) { return On(sim) ? Step(sim).StoreCapacityKg : hut.StoreCapacityKg; }

        public static Fixed RestRecovery(Simulation sim, BuildingDef hut) { return On(sim) ? Step(sim).RestRecovery : hut.RestRecovery; }

        /// <summary>Points the home adds to Livability (the haveli's 5).</summary>
        public static int Livability(Simulation sim) { return On(sim) ? Step(sim).Livability : 0; }

        /// <summary>The home's assessed value for the house tax at index 1.00 (taxed by the step, US-290).</summary>
        public static long TaxValue(Simulation sim, BuildingDef hut) { return On(sim) ? Step(sim).Value : hut.Value; }

        /// <summary>The home's useful life: the step's, counted from its completion.</summary>
        public static int UsefulLife(Simulation sim, BuildingDef hut) { return On(sim) ? Step(sim).UsefulLifeSeasons : hut.UsefulLifeSeasons; }

        /// <summary>
        /// Depreciated on what is left once the home has been upgraded or is being built (each step's life from its completion); the hut alone
        /// keeps the straight line every other building has, so a town that never upgrades depreciates exactly as before.
        /// </summary>
        public static bool OnRemainder(Simulation sim) { return On(sim) && (StepIndex(sim) > 0 || Building(sim)); }

        // ---- the quote and the check ----

        public static HomeQuote Quote(Simulation sim, HomeStepDef step)
        {
            var q = new HomeQuote { Step = step, Hours = step.BuildHours };
            if (step.IsProject)
            {
                q.Build = ConstructionRules.Quote(sim, step.Project, BuildProject.Yours, 1, firm: false); // the founder's home is not the firm's work (US-305)
                q.Cost = q.Build.Total;
                q.Hours = q.Build.Hours;
                q.KilnBricks = q.Build.KilnBricks;
                q.KilnCost = q.Build.KilnCost;
                return q;
            }
            q.Cost = MarketRules.Indexed(sim, step.Cost);
            ConstructionDef c = ConstructionRules.Def(sim);
            if (step.Bricks > 0 && c != null && sim.State.Businesses != null)
            {
                q.KilnBricks = Math.Min(step.Bricks, KilnRules.Yards(sim)); // your kiln's bricks first, at what they cost it (spec 034 §3.3)
                q.KilnCost = KilnRules.CostOf(sim, q.KilnBricks);
                q.TraderPrice = MarketRules.Indexed(sim, q.KilnBricks * c.BrickPrice);
                q.Cost = q.Cost - q.TraderPrice + q.KilnCost;
            }
            return q;
        }

        public static HomeWhy Check(Simulation sim, out HomeQuote quote)
        {
            quote = null;
            if (!On(sim)) return HomeWhy.Off;
            HomeStepDef next = Next(sim);
            if (next == null) return HomeWhy.TopStep;
            if (Building(sim)) return HomeWhy.Building;
            if (sim.State.Era == null || sim.State.Era.Current < next.Era || (next.IsProject && !ConstructionRules.On(sim))) return HomeWhy.NotOpenYet;
            quote = Quote(sim, next);
            return sim.State.Ledger.CanAfford(quote.Cost) ? HomeWhy.Offered : HomeWhy.NeedCash;
        }

        /// <summary>When the step being built is ready from now (seconds), or 0 when none is.</summary>
        public static long ReadyIn(Simulation sim)
        {
            if (!On(sim)) return 0;
            long at = sim.State.Farm.Founder.HomeBuildReadyAt;
            if (at > 0) return Math.Max(0, at - sim.State.Clock.SimTime);
            BuildProject p = Project(sim);
            return p == null ? 0 : ConstructionRules.EstimateReady(sim, p);
        }

        // ---- the order and the completion ----

        /// <summary>The player's order (<c>UpgradeHome</c>): paid at the start and capitalised onto the home (account 1600).</summary>
        internal static Commands.CommandResult Order(Simulation sim)
        {
            HomeWhy why = Check(sim, out HomeQuote q);
            switch (why)
            {
                case HomeWhy.Off: return Commands.CommandResult.Reject(Commands.RejectReason.InvalidArgument);
                case HomeWhy.TopStep: return Commands.CommandResult.Reject(Commands.RejectReason.HomeTopStep);
                case HomeWhy.Building: return Commands.CommandResult.Reject(Commands.RejectReason.HomeBuilding);
                case HomeWhy.NotOpenYet: return Commands.CommandResult.Reject(Commands.RejectReason.EraLocked);
                case HomeWhy.NeedCash: return Commands.CommandResult.Reject(Commands.RejectReason.InsufficientFunds);
            }
            Building hut = Hut(sim);
            if (hut == null) return Commands.CommandResult.Reject(Commands.RejectReason.InvalidArgument);
            long t = sim.State.Clock.SimTime;
            int step = StepIndex(sim) + 1;
            if (q.Cost > 0)
                sim.State.Ledger.Post(t, sim.Period, "ledger.upgradeHome", "building:" + hut.Id, new Posting(Account.Buildings, q.Cost), new Posting(Account.Cash, -q.Cost));
            hut.Cost += q.Cost;
            if (q.Step.IsProject)
                ConstructionRules.Start(sim, q.Step.Project, BuildProject.Yours, hut.TileId, 1, -1, q.Build, q.Cost, 0); // takes the kiln's bricks itself
            else
            {
                if (q.KilnBricks > 0) KilnRules.TakeForBuild(sim, q.KilnBricks); // the kiln is paid what they cost it
                FounderState f = sim.State.Farm.Founder;
                f.HomeBuildReadyAt = t + q.Hours * 3600L;
                sim.ScheduleJob(Job, hut.Id, f.HomeBuildReadyAt);
            }
            sim.Emit(new HomeUpgradeStarted(t, step, q.Cost));
            return Commands.CommandResult.Ok;
        }

        /// <summary>The step is done: the home is the new step at once (its store, rest and beds; new beds empty), its life counted from now.</summary>
        internal static void Complete(Simulation sim)
        {
            FounderState f = sim.State.Farm.Founder;
            HomeStepDef before = Step(sim);
            f.HomeStep++;
            f.HomeBuildReadyAt = 0;
            HomeStepDef now = Step(sim);
            Building hut = Hut(sim);
            if (hut != null) hut.SeasonsDepreciated = 0;
            FarmState farm = sim.State.Farm;
            long id = 0;
            foreach (GardenBed b in farm.Beds) id = Math.Max(id, b.Id);
            for (int i = before.GardenBeds; i < now.GardenBeds; i++)
                farm.Beds.Add(new GardenBed { Id = ++id, RemainingGrams = sim.Config.Game.Farm.Farm.GardenSeasonOutputGrams });
            sim.Emit(new HomeUpgraded(sim.State.Clock.SimTime, f.HomeStep, hut?.Cost ?? 0));
        }

        /// <summary>The haveli's build is done (<see cref="ConstructionRules"/>'s finish).</summary>
        internal static bool OnBuilt(Simulation sim, BuildProject p)
        {
            HomeStepDef next = Next(sim);
            if (next == null || next.Project != p.Kind || p.Owner != BuildProject.Yours) return false;
            Complete(sim);
            return true;
        }

        internal sealed class Done : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Job job)
            {
                sim.CompleteJob(job);
                if (sim.State.Farm.Founder.HomeBuildReadyAt > 0) Complete(sim);
            }
        }
    }
}
