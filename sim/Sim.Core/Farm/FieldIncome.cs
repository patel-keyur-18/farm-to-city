namespace Sim.Core.Farm
{
    /// <summary>One field's takings in one season less its seed and fertiliser.</summary>
    public readonly struct FieldSeason
    {
        public int Tile { get; }
        public long Period { get; }
        public long Net { get; }

        public FieldSeason(int tile, long period, long net)
        {
            Tile = tile;
            Period = period;
            Net = net;
        }
    }

    /// <summary>
    /// What each field earned (spec 037 §3.6, ADR 0287): a harvest at the trader's price the day it is cut, less the seed, fertiliser and
    /// spray put into it, in the season it is cut; wages aren't taken off. Kept once land has a value (from the Township).
    /// </summary>
    public static class FieldIncome
    {
        /// <summary>This season's, or null when nothing has been taken or lost yet.</summary>
        public static long? ThisSeason(Simulation sim, int tileId) { return Of(sim, tileId, sim.Period); }

        /// <summary>Last season's, or null when nothing was taken.</summary>
        public static long? LastSeason(Simulation sim, int tileId) { return Of(sim, tileId, sim.Period - 1); }

        private static long? Of(Simulation sim, int tileId, long period)
        {
            if (sim.State.Farm == null) return null;
            foreach (FieldSeason x in sim.State.Farm.Fields) if (x.Tile == tileId && x.Period == period) return x.Net;
            return null;
        }

        internal static void Add(Simulation sim, int tileId, long amount)
        {
            if (!Town.LandValueRules.On(sim)) return;
            var list = sim.State.Farm.Fields;
            long period = sim.Period;
            list.RemoveAll(x => x.Period < period - 1);
            int i = list.FindIndex(x => x.Tile == tileId && x.Period == period);
            if (i < 0) list.Add(new FieldSeason(tileId, period, amount));
            else list[i] = new FieldSeason(tileId, period, list[i].Net + amount);
        }
    }
}
