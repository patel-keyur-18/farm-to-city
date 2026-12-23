using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>Scholarships (spec 043 §3.7, ADR 0296, <c>content/scholarships.json</c>). Money is year-0, a season.</summary>
    public sealed class ScholarshipDef
    {
        public long Cost { get; internal set; }

        /// <summary>Graduates offered at a close, and the age they are offered at.</summary>
        public int Offers { get; internal set; }
        public int Age { get; internal set; }
        public int BondSeasons { get; internal set; }

        /// <summary>Closes a bonded professional waits without their post before leaving.</summary>
        public int UnfilledCloses { get; internal set; }

        /// <summary>The crafting skill a graduate comes back with, at least.</summary>
        public int TrainedSkill { get; internal set; }

        /// <summary>Seasons of study, by <see cref="Town.ScholarSubject"/>.</summary>
        public int[] Seasons { get; internal set; }

        public int TuitionGain { get; internal set; }

        /// <summary>What the district tops a trained teacher's family up to, a season (ADR 0298).</summary>
        public long TeacherFamilyPay { get; internal set; }
        public int NurseCapacity { get; internal set; }
        public long NurseWage { get; internal set; }
        public Fixed EngineerWageBoost { get; internal set; }
        public Fixed MasonDaysBoost { get; internal set; }
        public Fixed DoctorShareBoost { get; internal set; }
    }
}
