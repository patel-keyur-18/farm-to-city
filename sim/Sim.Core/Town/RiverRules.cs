using System;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Land;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// The river downstream (spec 042 §3.6, US-315): from the Town a quality of 0 to 100, read at each close, that moves a step towards 100 less what goes into it:
    /// the town's untreated sewage and the plants' effluent. Murky or foul it costs the environment score and the bank acres' land value; foul it also takes a
    /// share of the yield of canal-watered fields.
    /// </summary>
    public static class RiverRules
    {
        public const int Clean = 0, Murky = 1, Foul = 2;

        public static RiverDef Def(Simulation sim) { return sim.Config.Game?.Town?.River; }

        public static bool On(Simulation sim) { return Def(sim) != null && sim.State.Township != null && sim.State.Citizens != null; }

        public static RiverState State(Simulation sim) { return sim.State.Township?.River; }

        /// <summary>The river has been read at least once (from the Town's first close): before that nothing about it applies.</summary>
        public static bool Known(Simulation sim) { return On(sim) && State(sim).Read; }

        public static int StateOf(RiverDef d, int quality) { return quality >= d.MurkyBelow ? Clean : quality >= d.FoulBelow ? Murky : Foul; }

        public static int StateNow(Simulation sim) { return Known(sim) ? StateOf(Def(sim), State(sim).Quality) : Clean; }

        /// <summary>
        /// What the sewage puts in now: the full load with no sewer, the drains' share with drains (they carry it to the river), and only what is over the sewage
        /// plant's capacity once it works.
        /// </summary>
        public static int Sewage(Simulation sim)
        {
            RiverDef d = Def(sim);
            int residents = TreasuryRules.Residents(sim);
            if (residents <= 0) return 0;
            Fixed untreated = UtilityRules.Working(sim, UtilityDef.Drains) || UtilityRules.StandingBy(sim, UtilityDef.Drains) ? d.DrainsShare : Fixed.One;
            if (UtilityRules.Working(sim, UtilityDef.Sewage))
            {
                int over = Math.Max(0, residents - UtilityRules.Capacity(sim, UtilityDef.Sewage));
                untreated = untreated * Fixed.FromRatio(over, residents);
            }
            return (int)(Fixed.FromInt(d.SewageLoad) * untreated).RoundToLong();
        }

        /// <summary>What one business puts in: its type's load for its size, none while it is not open or (the food plant) has no power, halved by the pollution limits.</summary>
        public static Fixed Effluent(Simulation sim, Business.Business b)
        {
            if (b.Status != BusinessStatus.Open) return Fixed.Zero;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            int[] loads = Def(sim).Effluent(t.Id);
            if (loads == null || (t.Plant != null && !PlantRules.Powered(sim, t))) return Fixed.Zero;
            int size = b.Crewed?.Size ?? 0;
            Fixed load = Fixed.FromInt(loads[Math.Min(size, loads.Length - 1)]);
            return b.Plant != null && b.Plant.CleaningPlant ? load * t.Plant.CleaningLeaves : load * SmokeRules.Cut(sim); // its own cleaning plant stands for the limits' filters (spec 050 §3.6)
        }

        public static int Effluents(Simulation sim)
        {
            Fixed sum = Fixed.Zero;
            if (sim.State.Businesses != null) foreach (Business.Business b in sim.State.Businesses.Businesses) sum += Effluent(sim, b);
            return (int)sum.RoundToLong();
        }

        public static int Target(int sewage, int effluent) { return Math.Max(0, 100 - sewage - effluent); }

        /// <summary>At each close from the Town, before the town is read: the river moves towards what goes into it.</summary>
        internal static void AtClose(Simulation sim)
        {
            if (!On(sim) || !TownshipRules.TownReached(sim)) return;
            RiverDef d = Def(sim);
            RiverState s = State(sim);
            if (!s.Read) { s.Read = true; s.Quality = 100; }
            int before = StateOf(d, s.Quality);
            s.Sewage = Sewage(sim);
            s.Effluent = Effluents(sim);
            int target = Target(s.Sewage, s.Effluent);
            s.Quality = target > s.Quality ? Math.Min(target, s.Quality + d.Step) : Math.Max(target, s.Quality - d.Step);
            int after = StateOf(d, s.Quality);
            if (after != before) sim.Emit(new RiverTurned(sim.State.Clock.SimTime, after));
        }

        // ---- what a dirty river costs ----

        public static Fixed EnvironmentPenalty(Simulation sim) { return Known(sim) ? Fixed.FromInt(Def(sim).Environment[StateNow(sim)]) : Fixed.Zero; }

        /// <summary>The acre touches a river tile (its own edge-neighbours).</summary>
        public static bool OnBank(Simulation sim, int tile)
        {
            MapDef map = sim.Config.Game.Map;
            int x = map.X(tile), y = map.Y(tile);
            foreach (int n in new[] { map.TileAt(x, y - 1), map.TileAt(x - 1, y), map.TileAt(x + 1, y), map.TileAt(x, y + 1) })
                if (n >= 0 && sim.State.Land.Tiles[n].Terrain == Terrain.River) return true;
            return false;
        }

        /// <summary>The land value a bank acre loses (0 elsewhere and by a clean river).</summary>
        public static Fixed BankLandValue(Simulation sim, int tile)
        {
            int state = StateNow(sim);
            return state == Clean || !OnBank(sim, tile) ? Fixed.Zero : Def(sim).BankLandValue[state];
        }

        /// <summary>The yield factor of a field on the canal's water: 1, less the foul river's share.</summary>
        public static Fixed CanalFactor(Simulation sim, int tile)
        {
            if (StateNow(sim) != Foul || !IrrigationRules.CanalFlowing(sim) || !IrrigationRules.Channelled(sim, tile) || !IrrigationRules.Reached(sim)[tile]) return Fixed.One;
            return Fixed.One - Def(sim).CanalYield;
        }
    }
}
