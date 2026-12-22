using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>The river's quality and its last load (spec 042 §3.6, save schema 37). Hashed once read, so a town before the Town hashes as before.</summary>
    public sealed class RiverState
    {
        public bool Read { get; internal set; }
        public int Quality { get; internal set; }
        public int Sewage { get; internal set; }
        public int Effluent { get; internal set; }

        internal bool IsDefault { get { return !Read && Quality == 0 && Sewage == 0 && Effluent == 0; } }

        internal RiverState Clone() { return (RiverState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteBool(Read);
            h.WriteInt(Quality);
            h.WriteInt(Sewage);
            h.WriteInt(Effluent);
        }

        internal static RiverState ReadFrom(SaveReader r)
        {
            return new RiverState { Read = r.ReadBool(), Quality = r.ReadInt(), Sewage = r.ReadInt(), Effluent = r.ReadInt() };
        }
    }
}
