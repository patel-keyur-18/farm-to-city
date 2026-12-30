using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        /// <summary>Written while schema 46 was current, and never again: a City with an IT firm, four graduates at its desks, six people from other cities and five desks on projects, a textile mill, and an export house with a contract for its cloth.</summary>
        private static string City46Fixture { get { return Path.Combine(Dir, "schema46-city.ftc"); } }

        // Spec 051 AC-11: the firm, its desks and its season load as they were, and go on.
        [Test]
        public void City46()
        {
            SimConfig config = SolarKit.Town().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(City46Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Business.Business b = ItFirmRules.Of(sim);
            Assert.That((b.Crewed.Members.Count, b.It.Outsiders, b.It.Projects, b.It.Bring), Is.EqualTo((4, 6, 5, true)));
            Assert.That((b.It.RolledSeason, b.It.PowerHours > 0), Is.EqualTo((sim.Period, true)));
            ItKit.Close(sim);
            Assert.That(ItKit.Last(b).Balance(Finance.Account.Sales), Is.LessThan(0L));
        }

        // Spec 052 AC-9: the export house's contract, what your mill made and the city's trust load as they were, and go on.
        [Test]
        public void City46Trade()
        {
            SimConfig config = SolarKit.Town().Config;
            Simulation sim = Simulation.FromState(config, SaveCodec.Read(File.ReadAllBytes(City46Fixture), config, MinSchema).State);
            SeasonContract c = ExportRules.State(sim).Contracts.Single();
            GoodMade made = ExportRules.MadeOf(sim, ExportKit.Good(sim, "cloth"));
            Assert.That((c.Good, c.Amount, c.Delivered, ExportRules.State(sim).TrustOf("sagarbandar")), Is.EqualTo(("cloth", 4_000L, 1_000L, 6)));
            TradeState t = ExportRules.State(sim);
            Assert.That((t.Records.Single(x => x.TrustBefore == 11).Cost, t.Offers.Single(x => x.Good == "chips").Amount, t.Owed), Is.EqualTo((9_000 * Finance.Money.Coin, 500_000L, 1_000 * Finance.Money.Coin)));
            Assert.That((made.Now > 0, made.Last > 0, ExportRules.Of(sim).Status), Is.EqualTo((true, true, BusinessStatus.Open)));
            ExportKit.To(sim, 0, 19);
            Assert.That(c.Delivered, Is.EqualTo(2_000L));
        }

        // Spec 053 AC-11: an avenue, a busy road and one that waits for the district load as they were, and go on.
        [Test]
        public void City46Roads()
        {
            SimConfig config = SolarKit.Town().Config;
            Simulation sim = Simulation.FromState(config, SaveCodec.Read(File.ReadAllBytes(City46Fixture), config, MinSchema).State);
            RoadWayState lane = RoadWayRules.Of(sim, 1), farm = RoadWayRules.Of(sim, 2);
            Assert.That((lane.Avenue, lane.HauledLast, farm.Traffic, farm.Widening), Is.EqualTo((true, 64_000_000L, TrafficRules.Busy, TrafficRules.Waiting)));
            sim.AdvanceTo(farm.WidenAt + 25 * 3600);
            Assert.That(RoadWayRules.Of(sim, 2).Avenue, Is.True);
        }

        // A City saved before the IT firm's plot: the ground is today's map's, its hospital's plot an acre further east (ADR 0366).
        [Test]
        public void City45GroundMoves()
        {
            SimConfig config = SolarKit.Town().Config;
            Simulation sim = Simulation.FromState(config, SaveCodec.Read(File.ReadAllBytes(City45Fixture), config, MinSchema).State);
            foreach (int t in LandUseRules.TownPlot(sim, "it_plot").Concat(HospitalRules.Def(sim).Tiles)) Assert.That(sim.State.Land.Tiles[t].Terrain, Is.EqualTo(Terrain.Village), "acre " + t);
            Assert.That(BusinessRules.Defs(sim).Types.All(t => t.Plot == null || LandUseRules.TownPlot(sim, t).Count == 2), Is.True);
        }
    }
}
