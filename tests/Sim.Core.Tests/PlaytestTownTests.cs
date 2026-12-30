using System.IO;
using NUnit.Framework;
using Sim.Core.Saves;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    /// <summary>US-237: the playtest town the balancer writes imports and plays on.</summary>
    [Category("Balance")]
    public class PlaytestTownTests
    {
        [Test]
        public void Town_ImportsAndPlays()
        {
            SimConfig config = new SimConfig(TestContent.Clock(), TestContent.Weather(), game: TestContent.Game());
            string path = Path.Combine(Path.GetTempPath(), "ftc-playtest-" + System.Guid.NewGuid().ToString("N") + ".ftc");
            try
            {
                Assert.That(Playtest.Save(config, 2, path, "test"), Is.EqualTo(0));
                LoadResult r = SaveCodec.Read(File.ReadAllBytes(path), config);
                Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
                Assert.That(Sim.Core.Progress.EraRules.Households(Simulation.FromState(config, r.State)), Is.GreaterThanOrEqualTo(Playtest.ThirdHousehold));
                Assert.That(r.State.Finance.Reports.Count, Is.GreaterThanOrEqualTo(1), "a close has happened");
                Assert.That(Sim.Core.Time.ClockAlign.Offset(r.State.Clock.SimTime, (long)System.DateTime.Now.TimeOfDay.TotalSeconds), Is.EqualTo(0), "the game's time of day is the machine's");
                Assert.That(r.State.Businesses.Businesses, Is.Empty, "no business yet");
                Simulation sim = Simulation.FromState(config, r.State);
                ulong before = sim.State.ComputeHash();
                sim.AdvanceTo(sim.State.Clock.SimTime + 4 * 86400); // a season of play on
                Assert.That(sim.State.ComputeHash(), Is.Not.EqualTo(before));
                Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        // US-249: the Phase 3 playtest town is the close after the Village unlock; it imports, is in the Village era and plays on.
        [Test]
        public void VillageTown_ImportsAndPlays()
        {
            SimConfig config = new SimConfig(TestContent.Clock(), TestContent.Weather(), game: TestContent.Game());
            string path = Path.Combine(Path.GetTempPath(), "ftc-playtest-" + System.Guid.NewGuid().ToString("N") + ".ftc");
            try
            {
                Assert.That(Playtest.Save(config, 2, path, "test", "village"), Is.EqualTo(0));
                LoadResult r = SaveCodec.Read(File.ReadAllBytes(path), config);
                Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
                Assert.That(config.Game.Onboarding.Eras[r.State.Era.Current].Id, Is.EqualTo("village"));
                Simulation sim = Simulation.FromState(config, r.State);
                ulong before = sim.State.ComputeHash();
                sim.AdvanceTo(sim.State.Clock.SimTime + 4 * 86400);
                Assert.That(sim.State.ComputeHash(), Is.Not.EqualTo(before));
                Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        // US-332 (ADR 0309): the Town playtest town is a Township about three weeks short of the Town: no foreclosure, the school open, not yet a Town; it imports and plays on.
        // Seed 1 since Sprint 56: with cotton to sell, seeds 3 and 4 of 1 to 12 are a Town before day 224.
        [Test]
        public void TownshipTown_ImportsShortOfTheTown()
        {
            SimConfig config;
            TestContent.WithCohort = true; // the old village joins at the Township, as in the game
            try { config = new SimConfig(TestContent.Clock(), TestContent.Weather(), game: TestContent.Game()); }
            finally { TestContent.WithCohort = false; }
            string path = Path.Combine(Path.GetTempPath(), "ftc-playtest-" + System.Guid.NewGuid().ToString("N") + ".ftc");
            try
            {
                Assert.That(Playtest.Save(config, 1, path, "test", "town"), Is.EqualTo(0));
                LoadResult r = SaveCodec.Read(File.ReadAllBytes(path), config);
                Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
                Assert.That(config.Game.Onboarding.Eras[r.State.Era.Current].Id, Is.EqualTo("township"), "the Town is still to come");
                Assert.That(r.State.Credit.Foreclosures, Is.Zero);
                Simulation sim = Simulation.FromState(config, r.State);
                Assert.That(sim.State.Clock.SimTime / 86400, Is.InRange(224L, 232L));
                // The checklist promises one goal left: residents, the school and the surplus are met; jobs are not.
                var gate = sim.Config.Game.Town.Gate;
                Assert.That(Sim.Core.Town.TownGateRules.Residents(sim), Is.GreaterThanOrEqualTo(gate.Population));
                Assert.That(Sim.Core.Town.SecondarySchoolRules.IsOpen(sim), Is.True);
                Assert.That(Sim.Core.Town.TownGateRules.State(sim).SurplusRun, Is.GreaterThanOrEqualTo(gate.SurplusCloses));
                Assert.That(Sim.Core.Town.TownGateRules.JobsNow(sim), Is.InRange(20, gate.Jobs - 1), "jobs are the goal left for the player");
                ulong before = sim.State.ComputeHash();
                sim.AdvanceTo(sim.State.Clock.SimTime + 4 * 86400);
                Assert.That(sim.State.ComputeHash(), Is.Not.EqualTo(before));
                Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        // US-359 (ADR 0341 §13): the City playtest town is a Town about two weeks short of the City, its shops and crews looked after: residents are the goal left.
        [Test]
        public void TownTown_ImportsShortOfTheCity()
        {
            SimConfig config;
            TestContent.WithCohort = true;
            try { config = new SimConfig(TestContent.Clock(), TestContent.Weather(), game: TestContent.Game()); }
            finally { TestContent.WithCohort = false; }
            string path = Path.Combine(Path.GetTempPath(), "ftc-playtest-" + System.Guid.NewGuid().ToString("N") + ".ftc");
            try
            {
                Assert.That(Playtest.Save(config, 1, path, "test", "citysoon"), Is.EqualTo(0));
                LoadResult r = SaveCodec.Read(File.ReadAllBytes(path), config);
                Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
                Assert.That(config.Game.Onboarding.Eras[r.State.Era.Current].Id, Is.EqualTo("town"), "the City is still to come");
                Assert.That(r.State.Credit.Foreclosures, Is.Zero);
                Simulation sim = Simulation.FromState(config, r.State);
                Assert.That(Sim.Core.Town.TreasuryRules.Residents(sim), Is.InRange(1200, Sim.Core.Town.CityGateRules.Need(sim) - 1));
                Assert.That(sim.State.Businesses.Businesses, Is.Not.Empty);
                foreach (var b in sim.State.Businesses.Businesses)
                    Assert.That(Sim.Core.Business.BusinessRules.Staffed(sim, b), Is.True, "every business has its worker: " + b.Id);
                sim.AdvanceTo(sim.State.Clock.SimTime + 4 * 86400);
                Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
