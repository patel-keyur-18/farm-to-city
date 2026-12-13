using Sim.Core.Definitions;

namespace Sim.Core.Business
{
    /// <summary>Your truck company (spec 039 §3.5, US-161).</summary>
    public static class TruckRules
    {
        /// <summary>Your truck carries <paramref name="grams"/> for a business of yours: what it charges, or -1 when it cannot (no company, no driver, no legs left).</summary>
        internal static long Carry(Simulation sim, Business b, long grams, long hired) { return -1; }
    }
}
