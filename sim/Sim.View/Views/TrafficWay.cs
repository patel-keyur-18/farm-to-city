using System;
using System.Collections.Generic;

namespace Sim.View.Views
{
    /// <summary>
    /// One piece of a vehicle's way (US-367): a line through an acre from the edge it comes in by to the edge it leaves by, keeping left, or a line of its own over a forecourt.
    /// Places are in acres: u along the map's columns, v along its rows, whole numbers in the middle of an acre. Evenly spaced points, so looking a place up costs nothing.
    /// </summary>
    internal sealed class Leg
    {
        /// <summary>An acre's arms: 0 the next column, 1 the last column, 2 the last row, 3 the next row (the bits of <see cref="TileVm.RoadLinks"/>).</summary>
        public static readonly float[] Du = { 1, -1, 0, 0 }, Dv = { 0, 0, -1, 1 };

        /// <summary>A lane's middle from the road's: on a road, and on an avenue with its planted strip.</summary>
        public const float Lane = 0.10f, AvenueLane = 0.17f;

        public readonly float[] U, V;
        public readonly float Length, Step;
        public readonly int In = -1, Out = -1, Key = -1;

        /// <summary>Where the crossing's middle begins and ends along it.</summary>
        public readonly float From, To;

        private Leg(List<(float U, float V)> line, int key, int a, int b, float middle)
        {
            var at = new float[line.Count];
            for (int i = 1; i < at.Length; i++) at[i] = at[i - 1] + Dist(line[i - 1], line[i]);
            Length = at[at.Length - 1];
            int n = Math.Max(1, (int)Math.Ceiling(Length / 0.03f));
            Step = Length / n;
            U = new float[n + 1];
            V = new float[n + 1];
            for (int i = 0, k = 0; i <= n; i++)
            {
                float s = Math.Min(Length, i * Step);
                while (k < line.Count - 2 && at[k + 1] < s) k++;
                float t = at[k + 1] > at[k] ? Math.Min(1f, (s - at[k]) / (at[k + 1] - at[k])) : 0f;
                U[i] = line[k].U + (line[k + 1].U - line[k].U) * t;
                V[i] = line[k].V + (line[k + 1].V - line[k].V) * t;
            }
            Key = key; In = a; Out = b;
            From = float.MaxValue;
            for (int i = 0; i <= n; i++)
                if (Math.Abs(U[i]) < middle && Math.Abs(V[i]) < middle) { From = Math.Min(From, i * Step); To = i * Step; }
        }

        private static float Dist((float U, float V) a, (float U, float V) b) { return (float)Math.Sqrt((a.U - b.U) * (a.U - b.U) + (a.V - b.V) * (a.V - b.V)); }

        /// <summary>The place and heading so far along it.</summary>
        public void At(float s, out float u, out float v, out float du, out float dv)
        {
            float f = Math.Max(0f, Math.Min(Length, s)) / Step;
            int i = Math.Min(U.Length - 2, (int)f);
            f -= i;
            du = U[i + 1] - U[i];
            dv = V[i + 1] - V[i];
            u = U[i] + du * f;
            v = V[i] + dv * f;
            float l = (float)Math.Sqrt(du * du + dv * dv);
            if (l > 0f) { du /= l; dv /= l; }
        }

        /// <summary>A line of its own through these corners, each rounded.</summary>
        public static Leg Through(float round, params (float U, float V)[] corners) { return new Leg(Rounded(round, corners), -1, -1, -1, 0f); }

        private static List<(float, float)> Rounded(float round, params (float U, float V)[] c)
        {
            var line = new List<(float U, float V)> { c[0] };
            for (int i = 1; i < c.Length - 1; i++)
            {
                float a = Dist(c[i - 1], c[i]), b = Dist(c[i], c[i + 1]), q = Math.Min(round, Math.Min(a, b) / 2f);
                if (q <= 0f) continue;
                (float U, float V) s = (c[i].U + (c[i - 1].U - c[i].U) / a * q, c[i].V + (c[i - 1].V - c[i].V) / a * q), e = (c[i].U + (c[i + 1].U - c[i].U) / b * q, c[i].V + (c[i + 1].V - c[i].V) / b * q);
                for (int k = 0; k <= 6; k++)
                {
                    float t = k / 6f, w = 1f - t;
                    line.Add((w * w * s.U + 2 * w * t * c[i].U + t * t * e.U, w * w * s.V + 2 * w * t * c[i].V + t * t * e.V));
                }
            }
            line.Add(c[c.Length - 1]);
            return line;
        }

        private static readonly Leg[] Cache = new Leg[128];

        /// <summary>The way through an acre from arm to arm, about the acre's middle. An edge between two acres of an avenue has the avenue's lanes.</summary>
        public static Leg Of(int a, int b, bool wideIn, bool wideOut, bool wideMiddle)
        {
            int key = a * 4 + b + (wideIn ? 16 : 0) + (wideOut ? 32 : 0) + (wideMiddle ? 64 : 0);
            if (Cache[key] != null) return Cache[key];
            float oi = wideIn ? AvenueLane : Lane, oo = wideOut ? AvenueLane : Lane;
            // Left of a heading (du, dv) is (dv, −du): vehicles keep left, as in India.
            (float U, float V) s = (Du[a] * 0.5f - Dv[a] * oi, Dv[a] * 0.5f + Du[a] * oi), e = (Du[b] * 0.5f + Dv[b] * oo, Dv[b] * 0.5f - Du[b] * oo);
            List<(float U, float V)> line;
            if (a == b) // the road's end: round and back
            {
                line = new List<(float U, float V)> { s };
                for (int k = 0; k <= 10; k++)
                {
                    double t = Math.PI * k / 10;
                    float along = -(float)Math.Sin(t) * oi, side = (float)Math.Cos(t) * oi;
                    line.Add((Du[a] * along - Dv[a] * side, Dv[a] * along + Du[a] * side));
                }
                line.Add(e);
            }
            else if (a / 2 == b / 2) line = new List<(float U, float V)> { s, e };
            else line = Rounded(0.2f, s, Du[a] != 0f ? (e.U, s.V) : (s.U, e.V), e);
            return Cache[key] = new Leg(line, key, a, b, wideMiddle ? 0.32f : 0.24f);
        }

        private static readonly sbyte[] Meet = new sbyte[128 * 128];

        /// <summary>Two ways over one crossing touch, so the vehicles on them take turns.</summary>
        public static bool Conflict(Leg a, Leg b)
        {
            if (a.Key < 0 || b.Key < 0) return true;
            if (a.In == b.In) return false; // one behind the other
            int k = a.Key * 128 + b.Key;
            if (Meet[k] != 0) return Meet[k] > 0;
            bool hit = false;
            for (int i = 0; i < a.U.Length && !hit; i++)
                for (int j = 0; j < b.U.Length && !hit; j++)
                    hit = (a.U[i] - b.U[j]) * (a.U[i] - b.U[j]) + (a.V[i] - b.V[j]) * (a.V[i] - b.V[j]) < 0.115f * 0.115f;
            Meet[k] = Meet[b.Key * 128 + a.Key] = (sbyte)(hit ? 1 : -1);
            return hit;
        }
    }
}
