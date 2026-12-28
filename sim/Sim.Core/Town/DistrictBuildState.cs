using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    public enum DistrictBuildStatus { None = 0, Building = 1, Open = 2 }

    /// <summary>
    /// One of the district's builds on the council's share (the treasury's, or your gift): the secondary school (spec 036 §3.6, ADR 0262), the police station and the
    /// fire station (spec 043, ADR 0272). Save schema 37; hashed once used, so a town that never commissions one hashes as before.
    /// </summary>
    public sealed class DistrictBuildState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 37;

        public DistrictBuildStatus Status { get; internal set; }
        public long StartedAt { get; internal set; }
        public long ReadyAt { get; internal set; }
        public long JobId { get; internal set; }

        /// <summary>What the council's share cost, indexed at the press, and whether you gave it.</summary>
        public long Share { get; internal set; }
        public bool Gifted { get; internal set; }

        internal bool IsDefault { get { return Status == DistrictBuildStatus.None && StartedAt == 0 && ReadyAt == 0 && JobId == 0 && Share == 0 && !Gifted; } }

        /// <summary>The town's share is paid: the district starts, and is done after <paramref name="hours"/>.</summary>
        internal void Begin(Simulation sim, string job, int hours, long share)
        {
            Status = DistrictBuildStatus.Building;
            StartedAt = sim.State.Clock.SimTime;
            ReadyAt = StartedAt + hours * 3600L;
            Share = share;
            JobId = sim.ScheduleJob(job, 0, ReadyAt).Id;
        }

        /// <summary>Its job came due: the building opens. False when there was nothing to finish.</summary>
        internal static bool Finish(Simulation sim, DistrictBuildState s, Scheduling.Job job)
        {
            sim.CompleteJob(job);
            if (s == null || s.Status != DistrictBuildStatus.Building) return false;
            s.Status = DistrictBuildStatus.Open;
            s.JobId = 0;
            return true;
        }

        internal DistrictBuildState Clone() { return (DistrictBuildState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Status);
            h.WriteLong(StartedAt);
            h.WriteLong(ReadyAt);
            h.WriteLong(JobId);
            h.WriteLong(Share);
            h.WriteBool(Gifted);
        }

        internal static DistrictBuildState ReadFrom(SaveReader r)
        {
            return new DistrictBuildState { Status = (DistrictBuildStatus)r.ReadInt(), StartedAt = r.ReadLong(), ReadyAt = r.ReadLong(), JobId = r.ReadLong(), Share = r.ReadLong(), Gifted = r.ReadBool() };
        }
    }
}
