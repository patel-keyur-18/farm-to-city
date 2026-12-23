using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town37Fixture { get { return Path.Combine(Dir, "schema37-town.ftc"); } }

        // Sprint 46: the school, the stations, the plants, the river and the gate load as they were, and the town carries on through a close.
        [Test]
        public void Schema37_Town()
        {
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town37Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(SecondarySchoolRules.IsOpen(sim), Is.True);
            Assert.That(sim.State.Citizens.Citizens.Any(c => c.SecondaryYears == 2), Is.True, "the pupil's years");
            Assert.That(StationRules.IsOpen(sim, StationRules.Police) && StationRules.IsOpen(sim, StationRules.Fire), Is.True);
            Assert.That(UtilityRules.Built(sim, UtilityDef.Treatment) && UtilityRules.Built(sim, UtilityDef.Sewage), Is.True);
            Assert.That(RiverRules.Known(sim), Is.True);
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");

            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // Review B1: the plots Sprint 46 put on former scrub acres must be village land in an older save too, or their sheets can't open.
        [Test]
        public void OlderSave_TakesTheMapsGround()
        {
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Industry36Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            MapDef map = config.Game.Map;
            foreach (PlaceDef place in map.Places)
            {
                Land.Tile t = r.State.Land.Tiles[place.Tile];
                Assert.That(t.Terrain, Is.EqualTo(map.Tiles[place.Tile].Terrain), place.Id);
                Assert.That(map.Parcels[t.ParcelId].Tiles, Does.Contain(place.Tile), place.Id);
            }
        }
    }
}
