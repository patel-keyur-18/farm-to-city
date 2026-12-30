using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>A title earned at Winter's close: what the year gave (in its goal's unit) and how far that was past the goal.</summary>
    public sealed class TitleEarned
    {
        public string Id { get; internal set; }
        public long Got { get; internal set; }
        public int Percent { get; internal set; }
    }

    /// <summary>The City's title and the year it is read from (spec 053 §3.4, save schema 47); hashed once the City has begun its first reading.</summary>
    public sealed class TitleState
    {
        /// <summary>The title the City holds, or null.</summary>
        public string Held { get; internal set; }

        /// <summary>The titles earned at Winter's close that wait for your choice; at the next close the first is taken (the one held, else the furthest past its goal).</summary>
        public List<TitleEarned> Choice { get; internal set; } = new List<TitleEarned>();

        /// <summary>After a Winter that gave none: the nearest and its per cent, and the day it was read.</summary>
        public string Nearest { get; internal set; }
        public int NearestPercent { get; internal set; }
        public long ReadDay { get; internal set; }

        // This year so far: metres of cloth, what crops and fruit sold for in the closed seasons and what other cities paid (both at first-year prices), the environment scores of its closes.
        public long Cloth { get; internal set; }
        public long Crops { get; internal set; }
        public long Trade { get; internal set; }
        public Fixed Environment { get; internal set; }
        public int Closes { get; internal set; }

        internal bool IsDefault { get { return Held == null && Choice.Count == 0 && Nearest == null && ReadDay == 0 && Cloth == 0 && Crops == 0 && Trade == 0 && Environment == Fixed.Zero && Closes == 0; } }

        internal void NewYear() { Cloth = Crops = Trade = 0; Environment = Fixed.Zero; Closes = 0; }

        internal TitleState Clone() { var c = (TitleState)MemberwiseClone(); c.Choice = new List<TitleEarned>(Choice); return c; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteString(Held ?? "");
            h.WriteInt(Choice.Count);
            foreach (TitleEarned t in Choice) { h.WriteString(t.Id); h.WriteLong(t.Got); h.WriteInt(t.Percent); }
            h.WriteString(Nearest ?? ""); h.WriteInt(NearestPercent); h.WriteLong(ReadDay);
            h.WriteLong(Cloth); h.WriteLong(Crops); h.WriteLong(Trade); h.WriteFixed(Environment); h.WriteInt(Closes);
        }

        internal static TitleState ReadFrom(SaveReader r)
        {
            var s = new TitleState { Held = Name(r) };
            for (int i = 0, n = r.ReadCount(); i < n; i++) s.Choice.Add(new TitleEarned { Id = r.ReadString(), Got = r.ReadLong(), Percent = r.ReadInt() });
            s.Nearest = Name(r); s.NearestPercent = r.ReadInt(); s.ReadDay = r.ReadLong();
            s.Cloth = r.ReadLong(); s.Crops = r.ReadLong(); s.Trade = r.ReadLong(); s.Environment = r.ReadFixed(); s.Closes = r.ReadInt();
            return s;
        }

        private static string Name(SaveReader r) { string id = r.ReadString(); return id.Length == 0 ? null : id; }
    }
}
