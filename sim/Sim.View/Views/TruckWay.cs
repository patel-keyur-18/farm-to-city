using System.Collections.Generic;

namespace Sim.View.Views
{
    /// <summary>The trader's truck's way to its stop and home again (spec 011 §7, US-367): it keeps left like everybody, waits on the verge at the road's end, off the lanes, and turns round there to leave.</summary>
    public sealed class TruckWay
    {
        /// <summary>How far from the road's middle it waits: on the grass, clear of whoever passes.</summary>
        public const float Verge = 0.30f, AvenueVerge = 0.42f;

        private readonly Leg _in, _out;

        /// <summary>By the acres its road runs through, from the map's edge to the stop, in columns and rows, and whether each is an avenue: its lanes and its grass lie further out.</summary>
        public TruckWay(IReadOnlyList<(int X, int Y, bool Avenue)> road)
        {
            var at = new List<(float U, float V, float Lane)>();
            foreach ((int x, int y, bool avenue) in road) at.Add((x, y, avenue ? Leg.AvenueLane : Leg.Lane));
            (float U, float V) first = Way(at[0], at[1]);
            at.Insert(0, (at[0].U - first.U, at[0].V - first.V, at[0].Lane)); // it drives in from past the map's edge
            int n = at.Count;
            (float U, float V) d = Way(at[n - 2], at[n - 1]);
            (float U, float V, float Lane) stop = at[n - 1];
            float verge = stop.Lane > Leg.Lane ? AvenueVerge : Verge;
            var there = new List<(float, float)>();
            var back = new List<(float, float)>();
            for (int i = 0; i < n - 1; i++)
            {
                (float U, float V) a = i == 0 ? Way(at[0], at[1]) : Way(at[i - 1], at[i]), b = Way(at[i], at[i + 1]);
                bool corner = a.U != b.U || a.V != b.V;
                float la = i == 0 ? at[0].Lane : at[i - 1].Lane, lb = at[i + 1].Lane;
                if (i > 0 && !corner && la == lb) continue;
                float u = b.V * lb + (corner ? a.V * la : 0f), v = -b.U * lb - (corner ? a.U * la : 0f);
                there.Add((at[i].U + u, at[i].V + v));
                back.Insert(0, (at[i].U - u, at[i].V - v));
            }
            (float U, float V) left = (d.V, -d.U);
            (float, float) Spot(float along, float side) { return (stop.U + d.U * along + left.U * side, stop.V + d.V * along + left.V * side); }
            there.Add(Spot(-0.60f, stop.Lane));
            there.Add(Spot(-0.25f, verge));
            there.Add(Spot(0f, verge));
            back.Insert(0, Spot(0.30f, -stop.Lane));
            back.Insert(0, Spot(0.30f, verge));
            back.Insert(0, Spot(0f, verge));
            _in = Leg.Through(0.16f, there.ToArray());
            _out = Leg.Through(0.16f, back.ToArray());
            (Van, VanHeading) = (Spot(-0.9f, verge), d);
        }

        private static (float U, float V) Way((float U, float V, float) a, (float U, float V, float) b) { return (System.Math.Sign(b.U - a.U), System.Math.Sign(b.V - a.V)); }

        public float Length(bool leaving) { return (leaving ? _out : _in).Length; }

        /// <summary>Where it is so far along its way in, or its way home.</summary>
        public void At(bool leaving, float s, out float u, out float v, out float du, out float dv) { (leaving ? _out : _in).At(s, out u, out v, out du, out dv); }

        /// <summary>Where the supermarket's van waits: on the same verge, an acre back.</summary>
        public (float U, float V) Van { get; }
        public (float U, float V) VanHeading { get; }
    }
}
