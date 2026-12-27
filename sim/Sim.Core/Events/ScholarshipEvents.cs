using Sim.Core.People;

using Sim.Core.Town;

namespace Sim.Core.Events
{
    /// <summary>Graduates are on this season's scholarship card (spec 043 §3.7).</summary>
    public sealed class ScholarshipsOffered : SimEvent
    {
        public int Count { get; }

        public ScholarshipsOffered(long simTime, int count) : base(simTime) { Count = count; }

        protected override string Describe() { return "ScholarshipsOffered(" + Count + ")"; }
    }

    /// <summary>A citizen's event in a scholarship: who and what they study.</summary>
    public sealed class ScholarshipStarted : SimEvent
    {
        public long CitizenId { get; }
        public PersonName Name { get; }
        public ScholarSubject Subject { get; }

        public ScholarshipStarted(long simTime, long citizenId, PersonName name, ScholarSubject subject) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            Subject = subject;
        }

        protected override string Describe() { return "ScholarshipStarted(" + CitizenId + ", " + Subject + ")"; }
    }

    /// <summary>A student came home with nothing finished: you stopped, or couldn't pay.</summary>
    public sealed class ScholarshipStopped : SimEvent
    {
        public long CitizenId { get; }
        public PersonName Name { get; }
        public bool CouldNotPay { get; }

        public ScholarshipStopped(long simTime, long citizenId, PersonName name, bool couldNotPay) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            CouldNotPay = couldNotPay;
        }

        protected override string Describe() { return "ScholarshipStopped(" + CitizenId + (CouldNotPay ? ", could not pay)" : ")"); }
    }

    /// <summary>A graduate is back, trained and bonded.</summary>
    public sealed class ScholarReturned : SimEvent
    {
        public long CitizenId { get; }
        public PersonName Name { get; }
        public ScholarSubject Subject { get; }

        public ScholarReturned(long simTime, long citizenId, PersonName name, ScholarSubject subject) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            Subject = subject;
        }

        protected override string Describe() { return "ScholarReturned(" + CitizenId + ", " + Subject + ")"; }
    }

    /// <summary>A student or bonded professional is no longer in town (their family left, or they died).</summary>
    public sealed class ScholarGone : SimEvent
    {
        public long CitizenId { get; }
        public PersonName Name { get; }
        public ScholarSubject Subject { get; }

        public ScholarGone(long simTime, long citizenId, PersonName name, ScholarSubject subject) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            Subject = subject;
        }

        protected override string Describe() { return "ScholarGone(" + CitizenId + ", " + Subject + ")"; }
    }

    /// <summary>A bonded professional left: no post for too long.</summary>
    public sealed class ScholarLeft : SimEvent
    {
        public long CitizenId { get; }
        public PersonName Name { get; }
        public ScholarSubject Subject { get; }

        public ScholarLeft(long simTime, long citizenId, PersonName name, ScholarSubject subject) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            Subject = subject;
        }

        protected override string Describe() { return "ScholarLeft(" + CitizenId + ", " + Subject + ")"; }
    }
}
