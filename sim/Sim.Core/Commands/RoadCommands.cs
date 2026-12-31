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

    /// <summary>
    /// Makes one of the six roads an avenue (spec 053 §3.6, US-328): the treasury pays the district's share and waits <c>sanctionDays</c>, or all of it and the masons begin.
    /// <see cref="Gift"/> is a gift to the town in the same tap.
    /// </summary>
    public sealed class WidenRoad : TimedCommand
    {
        public int Road { get; }
        public bool Full { get; }
        public long Gift { get; }

        public WidenRoad(long at, int road, bool full, long gift = 0) : base(at) { Road = road; Full = full; Gift = gift; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TrafficRules.Widen(sim, Road, Full, Gift);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Posts traffic police on a busy or jammed road from 6:00 the next morning (ADR 0381); the town pays them at the season's close, for the days they worked.</summary>
    public sealed class PostTrafficPolice : TimedCommand
    {
        public int Road { get; }

        public PostTrafficPolice(long at, int road) : base(at) { Road = road; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TrafficPoliceRules.Post(sim, Road);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Sends a road's traffic police back to the station (ADR 0381).</summary>
    public sealed class StopTrafficPolice : TimedCommand
    {
        public int Road { get; }

        public StopTrafficPolice(long at, int road) : base(at) { Road = road; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TrafficPoliceRules.Stop(sim, Road);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary><i>Repair now</i> of a town building (spec 046 §3.5): its big repair, from the town's cash or as your gift; 24 hours later it is in good order and its clock starts again.</summary>
    public sealed class RepairBuilding : TimedCommand
    {
        /// <summary>One of <see cref="Town.RepairRules"/>' buildings.</summary>
        public int Building { get; }
        public bool Gift { get; }

        public RepairBuilding(long at, int building, bool gift) : base(at) { Building = building; Gift = gift; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.RepairRules.Repair(sim, Building, Gift);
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
