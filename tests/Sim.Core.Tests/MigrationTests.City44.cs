using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string City44Fixture { get { return Path.Combine(Dir, "schema44-city.ftc"); } }

        /// <summary>US-348 (spec 049 §3.2): a Town whose college has students and a graduate, its repair on the clock. Written while schema 44 is current (<c>FTC_UPDATE_SAVES=1</c>).</summary>
        private static void WriteCity44Fixture()
        {
            Simulation sim = CollegeTests.Town();
            Citizen[] g = CollegeTests.Young(sim, 17, 18, 19);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            g[0].CollegeLeft = 0;
            g[0].Education = CollegeRules.Level;
            g[0].Subject = ScholarSubject.Engineer;
            RepairRules.Of(sim, RepairRules.College).Due = 77;
            HospitalRules.State(sim).Status = DistrictBuildStatus.Open; // US-349: the hospital, worn once
            RepairRules.Of(sim, RepairRules.Hospital).Step = 1;
            sim.State.Township.CityMet = CityGateRules.College; // US-338: a goal of the City met
            sim.State.CommandLog.Checkpoint(null); // the test's own cash commands have no save encoding
            sim.DrainEvents();
            File.WriteAllBytes(City44Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        // Spec 049 AC-10: the college, its students and its graduate load as they were, and the students go on.
        [Test]
        public void City44()
        {
            if (Update) WriteCurrentFixtures();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(City44Fixture), SolarKit.Town().Config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(SolarKit.Town().Config, r.State);
            Assert.That((CollegeRules.IsOpen(sim), RepairRules.Of(sim, RepairRules.College).Due), Is.EqualTo((true, 77L)));
            Assert.That((HospitalRules.IsOpen(sim), RepairRules.Of(sim, RepairRules.Hospital).Step), Is.EqualTo((true, 1)));
            Assert.That(sim.State.Township.CityMet, Is.EqualTo(CityGateRules.College));
            Citizen graduate = CollegeRules.Graduates(sim).Single();
            Assert.That(graduate.Subject, Is.EqualTo(ScholarSubject.Engineer));
            Citizen student = CollegeRules.Students(sim).First();
            Assert.That(student.CollegeLeft, Is.EqualTo(4));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            Assert.That(student.CollegeLeft, Is.EqualTo(3));
        }
    }
}
