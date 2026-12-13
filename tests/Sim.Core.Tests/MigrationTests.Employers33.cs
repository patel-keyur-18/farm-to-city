using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Employers33Fixture { get { return Path.Combine(Dir, "schema33-employers.ftc"); } }

        /// <summary>
        /// Sprint 42 (US-305, US-306): your construction firm, a house built to sell and waiting for a family, and the village lane paved and worn.
        /// Written while schema 33 is current (<c>FTC_UPDATE_SAVES=1</c>); once schema 34 exists it is frozen.
        /// </summary>
        private static void WriteEmployers33Fixture()
        {
            Simulation sim = Uses.Town();
            FirmKit.Open(sim);
            Ok(sim, new BuyParcel(sim.State.Clock.SimTime, "e1"));
            int tile = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("e1")].Tiles[0];
            Uses.Zoned(sim, tile, Zone.Residential);
            Ok(sim, new BuildToSell(sim.State.Clock.SimTime, tile));
            foreach (BuildProject p in ConstructionRules.Projects(sim).ToList())
            {
                if (p.Working) sim.CompleteJob(sim.State.Jobs.Find(p.JobId));
                else ConstructionRules.Finish(sim, p);
            }
            RoadWayState lane = RoadWayRules.Of(sim, 1);
            lane.Status = WayStatus.Paved;
            lane.Condition = (int)RoadCondition.Worn;
            lane.RenewalDue = sim.Period + 3;
            sim.DrainEvents();
            File.WriteAllBytes(Employers33Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
        }

        // Sprint 42: the firm, the house waiting for a family and the worn lane load as they were, and the town carries on through a close.
        [Test]
        public void Schema33_Employers()
        {
            if (Update && SaveCodec.SchemaVersion == 33) WriteEmployers33Fixture();
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Employers33Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(sim.State.Businesses.Businesses.Exists(b => BusinessRules.TypeOf(sim, b).IsFirm), Is.True, "your firm");
            Assert.That(sim.State.Land.Buildings.Exists(b => b.ForSale), Is.True, "a house waiting for a family");
            Assert.That((RoadWayRules.Of(sim, 1).Status, RoadWayRules.Condition(sim, 1)), Is.EqualTo((WayStatus.Paved, RoadCondition.Worn)));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
