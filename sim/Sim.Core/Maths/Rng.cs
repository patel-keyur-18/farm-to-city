using System;

namespace Sim.Core.Maths
{
    /// <summary>
    /// Fixed stream ids, one per system (spec 001 §3.1). Values never change once assigned, so adding a
    /// system never changes another system's random sequence.
    /// </summary>
    public enum RngStream : ulong
    {
        Weather = 1,
        Forecast = 2,
        Inflation = 3,
        Pest = 4,
        FounderSick = 5,
        People = 6,
        DayLabourPool = 7,
        Applicants = 8,
        DailyPrice = 9,
        Orders = 10,
        Livestock = 11,
        Citizens = 12,
        Births = 13,
        Deaths = 14,
        Migration = 15,

        /// <summary>HR events (spec 015 §3.7): key = the worker (a hand's id, or a business worker's id + 2^32), counter = day × 8 + kind.</summary>
        HrEvents = 16,

        /// <summary>A trader taking your godown at a close (spec 013 §3.4, ADR 0087): key 0, counter = the season that opens.</summary>
        Godown = 17,

        /// <summary>A bought machine breaking down (spec 013 §3.2): key = the machine, counter = the day.</summary>
        Equipment = 18,

        /// <summary>A newcomer setting up at a close (spec 017 §3.7): key = the shop kind, counter = the season that ended.</summary>
        Rival = 19,

        /// <summary>The small business grant's 40% that come to nothing (spec 022 §3.5): key 0, counter = the season that ended.</summary>
        Grants = 20,

        /// <summary>The event engine (spec 027 §3.1): key = the day, counter = what is drawn (1 a major, 2 a minor, 3 the pick, 100+ a target).</summary>
        Events = 21,

        /// <summary>A manager mis-setting a day (spec 028 §3.2): key = the business, counter = the day.</summary>
        Managers = 22,

        /// <summary>A business's sale (spec 028 §3.3): key = the business, counter = day × 8 + what is drawn (1 the buyer, 2 the days, 3 the share).</summary>
        Exit = 23,

        /// <summary>A hand or worker giving notice to start a stall (spec 029 §3.6): key = the citizen, counter = the season that opens.</summary>
        Stories = 24,
        /// <summary>People's names (spec 048 §3.2): key = whose (<c>NameRules</c>), counter = what is drawn (the group, a tie between family names, one between first names, man or woman).</summary>
        Names = 30,
        /// <summary>A let shop's tenant and trade (spec 037 §3.5).</summary>
        ShopTenants = 29,

        /// <summary>The poll's swing (spec 041 §3.1): key = the poll's number, counter 1.</summary>
        Polls = 25,

        /// <summary>The two outside bids of a tender (spec 041 §3.8): key = the sim second the command applies, counter = the work's index × 4 + which bidder.</summary>
        Tenders = 26,

        /// <summary>The scandal roll (spec 041 §3.9): key = the day, counter 1.</summary>
        Scandals = 27,

        /// <summary>The council's vote on a revision (spec 041 §3.10): key = the sim second the command applies, counter 1.</summary>
        Votes = 28,

        /// <summary>Who asks for a unit in the mall (spec 051 §3.2): key = the season the list is for, counter = what is drawn.</summary>
        Mall = 31,

        /// <summary>Whether a client of the IT firm walks away (spec 051 §3.5): key = the season, counter 1.</summary>
        ItFirm = 32,

        /// <summary>The share market (spec 053): key = the company, counter = day × 2 + which of two rolls; key 100 + the company, counter = season × 2 + what is rolled (0 trouble, 1 its end).</summary>
        Shares = 33,
    }

    /// <summary>
    /// Counter-based random numbers (spec 001 §3.1): every draw is a pure function of
    /// (seed, stream, key, counter), so results never depend on call order. Never use <c>System.Random</c>.
    /// </summary>
    public static class Rng
    {
        private const ulong Gamma = 0x9E3779B97F4A7C15UL;

        /// <summary>
        /// SplitMix64 mixing of the four inputs:
        /// h = Mix(seed + γ); then h = Mix(h ⊕ Mix(x + kγ)) for stream (k = 2), key (k = 3) and counter (k = 4).
        /// </summary>
        public static ulong Next(ulong seed, RngStream stream, ulong key, ulong counter)
        {
            unchecked
            {
                ulong h = Mix(seed + Gamma);
                h = Mix(h ^ Mix((ulong)stream + 2 * Gamma));
                h = Mix(h ^ Mix(key + 3 * Gamma));
                return Mix(h ^ Mix(counter + 4 * Gamma));
            }
        }

        /// <summary>Uniform integer in [0, n) from a 64-bit draw: (r × n) >> 64 (Lemire's multiply-high).</summary>
        public static ulong Below(ulong r, ulong n)
        {
            if (n == 0) throw new ArgumentOutOfRangeException(nameof(n), "n must be greater than 0.");
            return Wide.MultiplyHigh(r, n);
        }

        /// <summary>
        /// True with probability p (0–1), using the draw's top 32 bits: (r >> 32) &lt; p × 2^32.
        /// Exact at p = 0 (never) and p = 1 (always).
        /// </summary>
        public static bool Chance(ulong r, Fixed p)
        {
            return (long)(r >> 32) < p.Raw;
        }

        /// <summary>
        /// Weighted pick: draws u in [0, ΣWeights), then walks the weights in declared order.
        /// Weights are non-negative and their sum must be greater than 0.
        /// </summary>
        public static int WeightedPick(ulong r, int[] weights)
        {
            long total = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] < 0) throw new ArgumentException("Weights must be non-negative.", nameof(weights));
                total += weights[i];
            }
            if (total <= 0) throw new ArgumentException("The sum of weights must be greater than 0.", nameof(weights));

            long u = (long)Below(r, (ulong)total);
            for (int i = 0; i < weights.Length; i++)
            {
                u -= weights[i];
                if (u < 0) return i;
            }
            throw new InvalidOperationException("Unreachable: weighted pick walked past the total.");
        }

        private static ulong Mix(ulong z)
        {
            unchecked
            {
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
