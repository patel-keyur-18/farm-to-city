namespace Sim.Core.Events
{
    /// <summary>Your general manager starts (spec 043 §3.6): the season's wage and what was paid of it now.</summary>
    public sealed class GeneralManagerHired : SimEvent
    {
        public long Wage { get; }
        public long Prepaid { get; }

        public GeneralManagerHired(long simTime, long wage, long prepaid) : base(simTime) { Wage = wage; Prepaid = prepaid; }

        protected override string Describe() { return "GeneralManagerHired(wage=" + Wage + ", prepaid=" + Prepaid + ")"; }
    }

    /// <summary>He is gone: let go, or his wage could not be paid; the group is broken up.</summary>
    public sealed class GeneralManagerLeft : SimEvent
    {
        public long Severance { get; }

        public GeneralManagerLeft(long simTime, long severance) : base(simTime) { Severance = severance; }

        protected override string Describe() { return "GeneralManagerLeft(severance=" + Severance + ")"; }
    }

    /// <summary>His report at a close: his share of the group's profit and what buying together saved.</summary>
    public sealed class HoldingReported : SimEvent
    {
        public long Share { get; }
        public long Saved { get; }

        public HoldingReported(long simTime, long share, long saved) : base(simTime) { Share = share; Saved = saved; }

        protected override string Describe() { return "HoldingReported(share=" + Share + ", saved=" + Saved + ")"; }
    }
}
