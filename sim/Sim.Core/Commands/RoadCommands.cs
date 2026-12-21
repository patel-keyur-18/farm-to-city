namespace Sim.Core.Commands
{
    /// <summary>
    /// A petition to pave one of the six roads (spec 039 §3.1, US-306): the treasury pays the unbuilt lane sections and either the district's share of the paving (the district sanctions it
    /// after <c>sanctionDays</c>) or all of it (it starts at once). <see cref="Gift"/> is a gift to the town in the same tap, kept only if the work goes ahead. The main road is paved by
    /// <c>PetitionRoad</c> (the link road, spec 023).
    /// </summary>
    public sealed class PaveRoad : TimedCommand
    {
        /// <summary>An index of <c>roads.json</c>'s roads.</summary>
        public int Road { get; }
        public bool Full { get; }
        public long Gift { get; }

        /// <summary>Your construction firm's bid as per cent of the council's estimate (spec 041 §3.8); 0 for none.</summary>
        public int Tender { get; }

        public PaveRoad(long at, int road, bool full, long gift = 0, int tender = 0) : base(at) { Road = road; Full = full; Gift = gift; Tender = tender; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.RoadWayRules.Pave(sim, Road, Full, Gift, Tender);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary><i>Repair now</i> (spec 039 §3.2): the treasury pays the road's renewal at once; 24 hours later the road is paved again and its renewal clock restarts.</summary>
    public sealed class RepairRoad : TimedCommand
    {
        public int Road { get; }
        public long Gift { get; }

        public RepairRoad(long at, int road, long gift = 0) : base(at) { Road = road; Gift = gift; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.RoadWayRules.Repair(sim, Road, Gift);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }
}
