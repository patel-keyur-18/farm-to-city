using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string FlatsFixture { get { return Path.Combine(Dir, "schema30-flats.ftc"); } }

        /// <summary>
        /// Sprint 41 (spec 037, US-303): four flats let, and a family with relatives while its kutcha house is made pucca. Written while schema 30
        /// is current: <c>FTC_UPDATE_SAVES=1</c>; its facts are pinned by <see cref="EverySchemaLoads"/>. Once schema 31 exists it is frozen.
        /// </summary>
        private static void WriteFlatsFixture()
        {
            Simulation sim = Flats.Township();
            Flats.NewSeason(sim);
            int tile = UpgradeTests.WaterTile(sim);
            Building b = Flats.Pucca(sim, tile, HouseLayout.Flats);
            for (int flat = 1; flat <= 4; flat++) Flats.In(sim, b, flat);
            Building kutcha = UpgradeTests.House(sim, tile);
            Flats.In(sim, kutcha, 0);
            Ok(sim, new UpgradeHouse(sim.State.Clock.SimTime, kutcha.Id));
            Flats.Supply(sim, kutcha.Id);
            sim.DrainEvents();
            File.WriteAllBytes(FlatsFixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
        }

        // AC-1: the flats town loads with its homes, flats and the family away, and carries on until that family is home.
        [Test]
        public void Schema30_Flats()
        {
            if (Update && SaveCodec.SchemaVersion == 30) WriteFlatsFixture();
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(FlatsFixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Building flats = r.State.Land.Buildings.Single(y => y.Layout == HouseLayout.Flats);
            Assert.That(r.State.Citizens.Households.Where(x => x.HomeId == flats.Id).Select(x => x.Flat), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Household away = r.State.Citizens.Households.Single(x => x.Away);
            Simulation sim = Simulation.FromState(config, r.State);
            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * sim.Clock.SecondsPerSeason);
            Household home = sim.State.Citizens.Households.Find(x => x.Id == away.Id);
            Assert.That(home == null || !home.Away, Is.True, "the works finished and nobody stayed away");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
