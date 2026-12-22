using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-104 (spec 036 §3.7 to §3.9, ADR 0264; AC-15, AC-16): the Town's gate and its unlock.</summary>
    public class TownGateTests
    {
        private static long NextClose(Simulation sim) { return (sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason; }

        /// <summary>A Township town with a family, a rich treasury and small gate numbers (100 residents, 2 jobs) so each goal can be reached on its own.</summary>
        private static Simulation Start(System.Func<string, string, string> edit = null)
        {
            Simulation sim;
            TestContent.WithCohort = true; // the old village joins at the Township: 150 of the 100 residents the test asks for
            try
            {
                sim = TreasuryTests.Start((f, j) =>
                {
                    if (f == "town.json") j = j.Replace("\"population\": 350", "\"population\": 100").Replace("\"jobs\": 35", "\"jobs\": 2");
                    return edit == null ? j : edit(f, j);
                });
            }
            finally { TestContent.WithCohort = false; }
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 3_000_000 * Coin), new Posting(Account.Sales, -3_000_000 * Coin));
            TreasuryTests.Family(sim); // adults of working age (it steps the era back to the Village)
            TreasuryTests.Township(sim);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.GiftsFromFounder, -5_000_000 * Coin));
            sim.DrainEvents();
            return sim;
        }

        // The grants are made large so a close ends in surplus on its own.
        private static string RichGrants(string file, string json) { return file == "treasury.json" ? json.Replace("\"grantUntied\": 100", "\"grantUntied\": 6000") : json; }

        // No grants at all and a clerk's wage no town can pay.
        private static string PoorGrants(string file, string json) { return file == "treasury.json" ? json.Replace("\"grantUntied\": 100", "\"grantUntied\": 0").Replace("\"clerkWage\": 20000", "\"clerkWage\": 90000000") : json; }

        private static void Close(Simulation sim) { sim.AdvanceTo(NextClose(sim) + 3600); }

        // AC-16 (ADR 0264 G14): two closes in a row with regular income above the departments' needs; a deficit resets the run; gifts never count.
        [Test]
        public void Surplus()
        {
            Simulation sim = Start(RichGrants);
            Close(sim);
            Assert.That(TownGateRules.State(sim).SurplusRun, Is.EqualTo(1));
            Assert.That(TownGateRules.Holds(sim, TownGateRules.Surplus), Is.False, "one close is not two");
            Close(sim);
            Assert.That(TownGateRules.State(sim).SurplusRun, Is.EqualTo(2));
            Assert.That(TownGateRules.IsMet(sim, TownGateRules.Surplus), Is.True);

            Simulation gifted = Start(), plain = Start();
            Ok(gifted, new GiveToTreasury(gifted.State.Clock.SimTime, 2_000_000 * Coin));
            for (int i = 0; i < 3; i++) { Close(gifted); Close(plain); }
            Assert.That(TownGateRules.State(gifted).SurplusRun, Is.EqualTo(TownGateRules.State(plain).SurplusRun), "a gift is not regular income: it buys no surplus");

            Simulation poor = Start(PoorGrants);
            Close(poor);
            Assert.That(TownGateRules.State(poor).SurplusRun, Is.EqualTo(0), "needs above the regular income: no surplus");
            TownGateRules.State(poor).SurplusRun = 1;
            Close(poor);
            Assert.That(TownGateRules.State(poor).SurplusRun, Is.EqualTo(0), "a bad close after a good one starts again (AC-16)");
        }

        // AC-15 and ADR 0264 G15: each goal on its own; once met it stays met.
        [Test]
        public void Goals_Latch()
        {
            Simulation sim = Start(RichGrants);
            Assert.That(TownGateRules.Residents(sim), Is.GreaterThanOrEqualTo(100), "the old village joined at the Township");
            Assert.That(TownGateRules.Holds(sim, TownGateRules.Population), Is.True);
            Assert.That(TownGateRules.Holds(sim, TownGateRules.School), Is.False, "no school");
            Assert.That(TownGateRules.Holds(sim, TownGateRules.Jobs), Is.False, "nobody has a town job");
            Assert.That(TownGateRules.JobsNow(sim), Is.EqualTo(0));

            TownGateRules.Latch(sim);
            Assert.That(TownGateRules.State(sim).Met, Is.EqualTo(TownGateRules.Population));
            Assert.That(sim.PendingEvents.OfType<TownGoalMet>().Select(e => e.Goal), Is.EqualTo(new[] { TownGateRules.Population }));
            sim.State.Township.Cohort.Households = 0; // the old village shrinks: the goal stays
            Assert.That(TownGateRules.Holds(sim, TownGateRules.Population), Is.False);
            Assert.That(TownGateRules.IsMet(sim, TownGateRules.Population), Is.True, "met for good");
        }

        // AC-15: with every goal met at a close the Town is unlocked once, and the ring is open; nothing before.
        [Test]
        public void Unlock()
        {
            Simulation sim = Start(RichGrants);
            Ok(sim, new CommissionWorks(sim.State.Clock.SimTime, "secondary_school"));
            foreach (Citizen c in sim.State.Citizens.Citizens) if (!HouseholdRules.IsChild(sim, c)) c.Job = CitizenJob.Hand; // jobs in town: everyone of working age
            Assert.That(TownshipRules.TownReached(sim), Is.False);
            for (int i = 0; i < 4 && !TownshipRules.TownReached(sim); i++) Close(sim);
            Assert.That(SecondarySchoolRules.IsOpen(sim), Is.True);
            Assert.That(TownshipRules.TownReached(sim), Is.True, "every goal met: the Town");
            Assert.That(sim.State.Era.Current, Is.EqualTo(sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town")));
            Assert.That(Sim.Core.Land.LandRules.Locked(sim, sim.Config.Game.Map.IndexOfParcel("est2")), Is.False, "the estate opens");
            var unlocked = sim.PendingEvents.OfType<EraUnlocked>().Where(e => e.EraId == "town").ToList();
            Assert.That(unlocked.Count, Is.EqualTo(1), "once");
            Assert.That(sim.PendingEvents.OfType<TownGoalMet>().Select(e => e.Goal).OrderBy(g => g), Is.EqualTo(TownGateRules.Goals.OrderBy(g => g)), "each goal announced once");
            Assert.That(sim.State.Chronicle.Entries.Count(e => e.Kind == Sim.Core.Definitions.ChronicleKind.Town), Is.EqualTo(1), "one Chronicle line, with the people then");
            Assert.That(sim.State.Chronicle.Entries.Single(e => e.Kind == Sim.Core.Definitions.ChronicleKind.Town).A, Is.GreaterThanOrEqualTo(100));
            Close(sim);
            Close(sim);
            Assert.That(sim.PendingEvents.OfType<EraUnlocked>().Count(e => e.EraId == "town"), Is.EqualTo(1), "never again");
            Assert.That(sim.Execute(new DebugNextEra()).Accepted, Is.False, "the last era");
        }

        // Spec 036 §3.8: a job filled counts within the hour, so a worker lost before the close doesn't undo the goal.
        [Test]
        public void JobsLatchBetweenCloses()
        {
            Simulation sim = Start(RichGrants);
            foreach (Citizen c in sim.State.Citizens.Citizens) if (!HouseholdRules.IsChild(sim, c)) c.Job = CitizenJob.Hand;
            Assert.That(TownGateRules.State(sim).Met & TownGateRules.Jobs, Is.EqualTo(0));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            Assert.That(sim.State.Clock.SimTime, Is.LessThan(NextClose(sim)), "no close yet");
            Assert.That(TownGateRules.State(sim).Met & TownGateRules.Jobs, Is.Not.EqualTo(0));
        }

        // ADR 0265: a tiny town's few jobs never meet the goal; it counts only once the population goal is met.
        [Test]
        public void JobsCountOnlyWithThePeople()
        {
            Simulation sim = TreasuryTests.Start((f, j) => f == "town.json" ? j.Replace("\"population\": 350", "\"population\": 5000").Replace("\"jobs\": 35", "\"jobs\": 2") : j);
            TreasuryTests.Family(sim);
            TreasuryTests.Township(sim);
            foreach (Citizen c in sim.State.Citizens.Citizens) if (!HouseholdRules.IsChild(sim, c)) c.Job = CitizenJob.Hand;
            Assert.That(TownGateRules.JobsNow(sim), Is.GreaterThanOrEqualTo(2));
            Assert.That(TownGateRules.IsMet(sim, TownGateRules.Jobs), Is.False, "not before the people");
        }

        // The developer panel's jump still works for an unmet gate, and the gate never opens before the Township.
        [Test]
        public void NotBeforeTheTownship()
        {
            Simulation sim = TreasuryTests.Start((f, j) => f == "town.json" ? j.Replace("\"population\": 350", "\"population\": 50").Replace("\"jobs\": 35", "\"jobs\": 2") : j);
            sim.AdvanceTo(NextClose(sim) + 3600);
            Assert.That(TownshipRules.TownReached(sim), Is.False);
            Assert.That(sim.State.Township == null || sim.State.Township.TownGate.IsDefault, Is.True, "nothing is kept before the Township");
        }
    }
}
