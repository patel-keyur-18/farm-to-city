using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>
    /// What the Town's gate keeps (spec 036 §3.8, ADR 0264, save schema 37): the goals met for good (a bitmask) and the closes in a row with a surplus.
    /// Hashed once used, so a town that never reaches for the Town hashes as before.
    /// </summary>
    public sealed class TownGateState
    {
        public const int Schema = 37;

        public int Met { get; internal set; }
        public int SurplusRun { get; internal set; }

        internal bool IsDefault { get { return Met == 0 && SurplusRun == 0; } }

        internal TownGateState Clone() { return (TownGateState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Met);
            h.WriteInt(SurplusRun);
        }

        internal static TownGateState ReadFrom(SaveReader r) { return new TownGateState { Met = r.ReadInt(), SurplusRun = r.ReadInt() }; }
    }
}
