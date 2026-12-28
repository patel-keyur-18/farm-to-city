using Sim.Core.Town;

namespace Sim.Core.Commands
{
    /// <summary>Sends a grown child or grandchild of yours to the college (spec 049 §3.5): the first season's fee is paid now.</summary>
    public sealed class SendToCollege : TimedCommand
    {
        public long CitizenId { get; }
        public ScholarSubject Subject { get; }

        public SendToCollege(long at, long citizenId, ScholarSubject subject) : base(at)
        {
            CitizenId = citizenId;
            Subject = subject;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return SponsorStudent.Result(FamilyCollegeRules.Send(sim, CitizenId, Subject)); }
    }

    /// <summary>Brings a child of yours home from the college with nothing finished (spec 049 §3.5).</summary>
    public sealed class LeaveCollege : TimedCommand
    {
        public long CitizenId { get; }

        public LeaveCollege(long at, long citizenId) : base(at) { CitizenId = citizenId; }

        protected override CommandResult ApplyAt(Simulation sim) { return SponsorStudent.Result(FamilyCollegeRules.Leave(sim, CitizenId)); }
    }

    /// <summary>Gives a graduate child of yours the post of their trade in a business of yours (spec 049 §3.5).</summary>
    public sealed class GiveFamilyPost : TimedCommand
    {
        public long CitizenId { get; }
        public long BusinessId { get; }

        public GiveFamilyPost(long at, long citizenId, long businessId) : base(at)
        {
            CitizenId = citizenId;
            BusinessId = businessId;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return SponsorStudent.Result(FamilyCollegeRules.Give(sim, CitizenId, BusinessId)); }
    }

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
