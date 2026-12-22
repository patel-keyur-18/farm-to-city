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
        public static void Each(int count, Action<int> body)
        {
            Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, body);
        }
    }
}
