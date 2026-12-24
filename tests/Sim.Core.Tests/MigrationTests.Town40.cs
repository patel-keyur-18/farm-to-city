using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Equipment;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town40Fixture { get { return Path.Combine(Dir, "schema40-town.ftc"); } }
        private static string Farm40Fixture { get { return Path.Combine(Dir, "schema40-farm.ftc"); } }

        /// <summary>
        /// Sprint 49 (US-329, US-330): the recycling yard with a close's sorted waste sold, a tailor and a carpenter that have traded,
        /// and a family still wanting furniture. Written while schema 40 is current (<c>FTC_UPDATE_SAVES=1</c>).
        /// </summary>
        private static void WriteTown40Fixture()
        {
            Simulation sim = PoliceTests.Start();
            LadderTests.Build(sim, "collection_post");
            LadderTests.Build(sim, "recycling_centre");
            Business.Business tailor = InvoiceTests.Found(sim, "tailor"); // on an acre: the shop tests' helper puts the era back to the Village
            InvoiceTests.Found(sim, "carpenter", tailor.TileId);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Household x = AddFamily(sim, 0, 40, 38);
            x.Savings = 0;
            BazaarRules.MovedIn(sim, x);
            Assert.That(UtilityRules.Working(sim, UtilityDef.Recycling), Is.True, "the fixture holds a working yard");
            sim.DrainEvents();
            File.WriteAllBytes(Town40Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        /// <summary>Sprint 49 (US-326): a hired Driver on the tractor and a farm hand on the plough, at work for a day.</summary>
        private static void WriteFarm40Fixture()
        {
            Simulation sim = OperatorTests.Farm();
            OperatorTests.Hire(sim, "tractor");
            Ok(sim, new BuyMachine(sim.State.Clock.SimTime, "ox_plough"));
            OperatorTests.Give(sim, HireHand(sim), "ox_plough");
            OperatorTests.Sown(sim, 4);
            sim.AdvanceTo(sim.State.Clock.SimTime + Day);
            sim.DrainEvents();
            File.WriteAllBytes(Farm40Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        // Sprint 49: everything the sprint added loads as it was, and the town carries on.
        [Test]
        public void Schema40_Town()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = PoliceTests.Start().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town40Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(UtilityRules.Working(sim, UtilityDef.Recycling), Is.True);
            Assert.That(sim.State.Treasury.Ledger.Entries.Any(e => e.DescriptionKey == "ledger.townSortedWaste"), Is.True);
            Assert.That(sim.State.Businesses.Businesses.Select(b => BusinessRules.TypeOf(sim, b).Kind), Is.SupersetOf(new[] { ShopKind.Tailor, ShopKind.Carpenter }));
            Assert.That(sim.State.Citizens.Households.Any(h => h.WantsFurniture), Is.True);
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void Schema40_Farm()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = OperatorTests.Farm().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Farm40Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(sim.State.Equipment.Machines.Select(m => m.Operator), Is.EquivalentTo(new[] { OperatorKind.Hired, OperatorKind.Hand }));
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");
            sim.AdvanceTo(sim.State.Clock.SimTime + Day);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
