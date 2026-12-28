using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;

namespace Sim.Core.Tests
{
    /// <summary>US-338 (spec 049 §3.6, §3.7; AC-9): the City's four goals and its unlock.</summary>
    public class CityGateGoalTests
    {
        private static void Hour(Simulation sim) { sim.AdvanceTo(sim.State.Clock.SimTime + 3600); }

        /// <summary>A Town with the grid and clean water, none of the three buildings.</summary>
        private static Simulation Town()
        {
            Simulation sim = SolarKit.Town(false);
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid | 1 << UtilityDef.Tower;
            for (int i = 0; i < TreasuryState.Departments; i++) sim.State.Treasury.Condition[i] = Fixed.One;
            sim.DrainEvents();
            return sim;
        }

        private static void Reach(Simulation sim, int goal)
        {
            TownshipState t = sim.State.Township;
            if (goal == CityGateRules.Population) t.Cohort.Households = CityGateRules.Need(sim) / sim.Config.Game.Township.Cohort.PeoplePerHousehold + 1;
            if (goal == CityGateRules.College) t.College.Status = DistrictBuildStatus.Open;
            if (goal == CityGateRules.Hospital) t.Hospital.Status = DistrictBuildStatus.Open;
            if (goal == CityGateRules.Solar) t.Solar.Status = DistrictBuildStatus.Open;
        }

        // Each goal alone counts within the hour, is announced once and stays met when it no longer holds.
        [Test]
        public void EachGoal_Latches([ValueSource(typeof(CityGateRules), nameof(CityGateRules.Goals))] int goal)
        {
            Simulation sim = Town();
            Assert.That(CityGateRules.Need(sim), Is.EqualTo(1500));
            Hour(sim);
            Assert.That(sim.State.Township.CityMet, Is.Zero);
            Reach(sim, goal);
            Hour(sim);
            Hour(sim);
            Assert.That(sim.State.Township.CityMet, Is.EqualTo(goal));
            Assert.That(sim.PendingEvents.OfType<CityGoalMet>().Select(e => e.Goal), Is.EqualTo(new[] { goal }));
            sim.State.Township.Cohort.Households = 0;
            sim.State.Township.College.Status = sim.State.Township.Hospital.Status = sim.State.Township.Solar.Status = DistrictBuildStatus.None;
            Assert.That((CityGateRules.Holds(sim, goal), CityGateRules.IsMet(sim, goal)), Is.EqualTo((false, true)), "met for good");
            Assert.That(TownshipRules.CityReached(sim), Is.False);
        }

        // In any order; the era unlocks once, takes nothing away, and is the last.
        [Test]
        public void Unlocks_Once([Values(false, true)] bool backwards)
        {
            Simulation sim = Town();
            foreach (int goal in backwards ? CityGateRules.Goals.Reverse() : CityGateRules.Goals)
            {
                Assert.That(TownshipRules.CityReached(sim), Is.False);
                Reach(sim, goal);
                Hour(sim);
            }
            Assert.That(TownshipRules.CityReached(sim) && TownshipRules.TownReached(sim) && TownshipRules.Reached(sim), Is.True);
            Hour(sim);
            Assert.That(sim.PendingEvents.OfType<EraUnlocked>().Select(e => e.EraId), Is.EqualTo(new[] { "city" }));
            ChronicleEntryCheck(sim);
            Assert.That(sim.Execute(new DebugNextEra()).Accepted, Is.False, "the last era");
        }

        private static void ChronicleEntryCheck(Simulation sim)
        {
            Assert.That(sim.State.Chronicle.Entries.Single(e => e.Kind == ChronicleKind.City).A, Is.GreaterThanOrEqualTo(1500), "one Chronicle line, with the people then");
        }

        // A park built but unpaid isn't working, so it doesn't count yet.
        [Test]
        public void TheParkMustWork()
        {
            Simulation sim = Town();
            sim.State.Treasury.Condition[5] = Fixed.Zero;
            Reach(sim, CityGateRules.Solar);
            Assert.That((SolarRules.IsOpen(sim), CityGateRules.Holds(sim, CityGateRules.Solar)), Is.EqualTo((true, false)));
        }

        // Nothing is read before the Town, and a lost election doesn't stop the gate.
        [Test]
        public void OnlyFromTheTown_WhoeverHoldsTheChair()
        {
            Simulation early = Town();
            early.State.Era.Current--;
            foreach (int g in CityGateRules.Goals) Reach(early, g);
            Hour(early);
            Assert.That(early.State.Township.CityMet, Is.Zero);

            Simulation sim = Town();
            ElectionRules.SetChair(sim, 0, 40);
            foreach (int g in CityGateRules.Goals) Reach(sim, g);
            Hour(sim);
            Assert.That((ElectionRules.InOpposition(sim), TownshipRules.CityReached(sim)), Is.EqualTo((true, true)));
        }

        [Test]
        public void Cloned()
        {
            Simulation sim = Town();
            ulong before = sim.State.ComputeHash();
            sim.State.Township.CityMet = CityGateRules.Hospital;
            Assert.That(sim.State.ComputeHash(), Is.Not.EqualTo(before));
            Assert.That(sim.State.Clone().Township.CityMet, Is.EqualTo(CityGateRules.Hospital));
        }
    }
}
