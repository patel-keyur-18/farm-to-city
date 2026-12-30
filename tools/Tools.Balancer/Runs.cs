using System;
using System.Threading.Tasks;

namespace Tools.Balancer
{
    /// <summary>
    /// Runs many towns at once, one a core. Left alone, <c>Parallel.For</c> keeps adding threads to long runs (173 on 8 cores), each holding a whole
    /// town in memory, until the machine swaps (ADR 0275).
    /// </summary>
    public static class Runs
    {
        /// <summary>
        /// How far on the seeds begin (FTC_FIRST, 0 when not set): the balance set over 1,000 towns is five batches of 200, each with the next 200 seeds, and every batch must pass by itself
        /// (US-358, <c>balance.yml</c>). A test asks for seed 1, 2, 3 and gets 201, 202, 203 in the second batch.
        /// </summary>
        public static readonly ulong First = ulong.TryParse(Environment.GetEnvironmentVariable("FTC_FIRST"), out ulong n) ? n : 0;

        public static void Each(int count, Action<int> body)
        {
            Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, body);
        }
    }
}
