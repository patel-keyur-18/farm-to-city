namespace Sim.Core.Commands
{
    /// <summary>Hires one more worker for a shop or restaurant of yours (ADR 0387).</summary>
    public sealed class HireHelper : TimedCommand
    {
        public long BusinessId { get; }
        public HireHelper(long at, long businessId) : base(at) { BusinessId = businessId; }
        protected override CommandResult ApplyAt(Simulation sim) { return Business.HelperRules.Hire(sim, BusinessId); }
    }

    /// <summary>How many of a shop's helpers go at the season's end; 0 keeps them all (ADR 0387).</summary>
    public sealed class LetHelpersGo : TimedCommand
    {
        public long BusinessId { get; }
        public int Count { get; }
        public LetHelpersGo(long at, long businessId, int count) : base(at) { BusinessId = businessId; Count = count; }
        protected override CommandResult ApplyAt(Simulation sim) { return Business.HelperRules.SetLeaving(sim, BusinessId, Count); }
    }
}
