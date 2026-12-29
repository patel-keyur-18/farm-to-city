using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        /// <summary>Written while schema 46 was current: a City with an IT firm, four graduates at its desks, six people from other cities and five desks on projects.</summary>
        private static string City46Fixture { get { return Path.Combine(Dir, "schema46-city.ftc"); } }

        private static void WriteCity46()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Assert.That(sim.Execute(new SetDesks(Uses.T(sim), b.Id, 5)).Reason, Is.EqualTo(RejectReason.None));
            ItKit.Close(sim);
            sim.AdvanceTo(Uses.T(sim) + 38 * 3600);
            File.WriteAllBytes(City46Fixture, SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0));
        }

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
