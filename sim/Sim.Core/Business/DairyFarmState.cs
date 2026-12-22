using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>
    /// A dairy farm's herd (spec 043 §3.5, ADR 0280), counted by shed: each shed holds one kind of animal (the livestock kind's index).
    /// The last morning's milk, dung and share of the feed bought. Hashed once a farm exists (schema 38).
    /// </summary>
    public sealed class DairyFarmState
    {
        public const int Schema = 38;

        public List<int> Sheds { get; internal set; } = new List<int>();

        /// <summary>The kind the sheds being built will hold, or −1.</summary>
        public int NextAnimal { get; internal set; } = -1;

        public long MilkMl { get; internal set; }
        public long DungGrams { get; internal set; }

        /// <summary>The morning's milk your own businesses took, and what the milk, dung and feed came to.</summary>
        public long YoursMl { get; internal set; }
        public long MilkAmount { get; internal set; }
        public long DungAmount { get; internal set; }
        public long FeedAmount { get; internal set; }
        public Fixed Fed { get; internal set; } = Fixed.One;

        internal DairyFarmState Clone()
        {
            var c = (DairyFarmState)MemberwiseClone();
            c.Sheds = new List<int>(Sheds);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Sheds.Count);
            foreach (int kind in Sheds) h.WriteInt(kind);
            h.WriteInt(NextAnimal);
            h.WriteLong(MilkMl);
            h.WriteLong(DungGrams);
            h.WriteLong(YoursMl);
            h.WriteLong(MilkAmount);
            h.WriteLong(DungAmount);
            h.WriteLong(FeedAmount);
            h.WriteFixed(Fed);
        }

        internal static DairyFarmState ReadFrom(SaveReader r)
        {
            var s = new DairyFarmState();
            int n = r.ReadInt();
            for (int i = 0; i < n; i++) s.Sheds.Add(r.ReadInt());
            s.NextAnimal = r.ReadInt();
            s.MilkMl = r.ReadLong();
            s.DungGrams = r.ReadLong();
            s.YoursMl = r.ReadLong();
            s.MilkAmount = r.ReadLong();
            s.DungAmount = r.ReadLong();
            s.FeedAmount = r.ReadLong();
            s.Fed = r.ReadFixed();
            return s;
        }
    }
}
