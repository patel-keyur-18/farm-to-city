using Sim.Core.Town;

namespace Sim.Core.Commands
{
    /// <summary>Takes up a graduate on the scholarship card (spec 043 §3.7): the first season is paid now.</summary>
    public sealed class SponsorStudent : TimedCommand
    {
        public long CitizenId { get; }
        public ScholarSubject Subject { get; }

        public SponsorStudent(long at, long citizenId, ScholarSubject subject) : base(at)
        {
            CitizenId = citizenId;
            Subject = subject;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return Result(ScholarshipRules.Sponsor(sim, CitizenId, Subject)); }

        internal static CommandResult Result(RejectReason r) { return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r); }
    }

    /// <summary>Not this one: they come off the card.</summary>
    public sealed class DeclineScholarship : TimedCommand
    {
        public long CitizenId { get; }

        public DeclineScholarship(long at, long citizenId) : base(at) { CitizenId = citizenId; }

        protected override CommandResult ApplyAt(Simulation sim) { return SponsorStudent.Result(ScholarshipRules.Decline(sim, CitizenId)); }
    }

    /// <summary>Stops paying: the student comes home with nothing finished.</summary>
    public sealed class StopScholarship : TimedCommand
    {
        public long CitizenId { get; }

        public StopScholarship(long at, long citizenId) : base(at) { CitizenId = citizenId; }

        protected override CommandResult ApplyAt(Simulation sim) { return SponsorStudent.Result(ScholarshipRules.Stop(sim, CitizenId)); }
    }

    /// <summary>The answer when a graduate is back: give them the job (whoever holds it goes), or not now.</summary>
    public sealed class AnswerScholarPost : TimedCommand
    {
        public long CitizenId { get; }
        public bool Give { get; }

        public AnswerScholarPost(long at, long citizenId, bool give) : base(at)
        {
            CitizenId = citizenId;
            Give = give;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return SponsorStudent.Result(ScholarshipRules.Answer(sim, CitizenId, Give)); }
    }
}
