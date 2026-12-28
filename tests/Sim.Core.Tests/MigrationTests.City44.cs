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
        /// <summary>Written while schema 44 was current: a Town whose college has students and a graduate, its hospital worn once, a goal of the City met.</summary>
        private static string City44Fixture { get { return Path.Combine(Dir, "schema44-city.ftc"); } }

        // Spec 049 AC-10: the college, its students and its graduate load as they were, and the students go on.
        [Test]
        public void City44()
        {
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
