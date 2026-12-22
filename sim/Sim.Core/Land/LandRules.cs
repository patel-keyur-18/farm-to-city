using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;

namespace Sim.Core.Land
{
    /// <summary>Spec 002's pure formulas: the Soil factor (§3.4) and parcel prices (§3.5).</summary>
    public static class LandRules
    {
        /// <summary>
        /// True while a parcel is closed (spec 025 §3.4): the ring's land and the hills (opened by US-147) until the Township, the Town
        /// ring's until the Town (spec 036 §3.1). A closed parcel can't be bought, built on, zoned or leased, a builder skips it, and its
        /// tiles are not simulated.
        /// </summary>
        public static bool Locked(Simulation sim, int parcelId)
        {
            string opens = sim.Config.Game.Map.Parcels[parcelId].Opens;
            if (opens == null) return false;
            return opens == "town" ? !Town.TownshipRules.TownReached(sim) : !Town.TownshipRules.Reached(sim);
        }

        /// <summary>Land that can be sown or planted: the valley's farm acres and the hills (spec 025 §3.5). Hills take no house, shop, zone or builder.</summary>
        public static bool Tillable(Terrain terrain) { return terrain == Terrain.Farm || terrain == Terrain.Hill; }

        /// <summary>The closed parcels, by id, or null when the map has none (so the hourly pass pays nothing for them).</summary>
        public static bool[] LockedParcels(Simulation sim)
        {
            MapDef map = sim.Config.Game.Map;
            bool[] locked = null;
            for (int p = 0; p < map.Parcels.Count; p++)
            {
                if (map.Parcels[p].Opens == null) continue;
                if (locked == null) locked = new bool[map.Parcels.Count];
                locked[p] = Locked(sim, p);
            }
            return locked;
        }

        private static readonly Fixed Hundred = Fixed.FromInt(100);

        /// <summary>SoilDef.yieldFactor × FertilityFactor(fertility) × ShadeFactor (spec 002 §3.4), used by the yield formula.</summary>
        public static Fixed SoilFactor(Simulation sim, Tile tile)
        {
            GameDefs defs = sim.Config.Game;
            return defs.Soils[tile.Soil].YieldFactor * FertilityFactor(defs.Land, tile.Fertility) * ShadeFactor(sim, tile) * Town.RiverRules.CanalFactor(sim, tile.Id);
        }

        /// <summary>max(minShadeFactor, 1 − Σ shade of the mature trees in the tile's field-edge slots and the bearing orchards beside it) (ADR 0037, 0090).</summary>
        public static Fixed ShadeFactor(Simulation sim, Tile tile)
        {
            Fixed f = Fixed.One;
            foreach (TreeSlot slot in sim.State.Land.Slots)
                if (slot.TileId == tile.Id && slot.Kind == SlotKind.FieldEdge && slot.TreeId != 0 && slot.TreeMature) f -= slot.Shade;
            f -= Farm.OrchardRules.Shade(sim, tile.Id); // a bearing orchard beside it, as one edge tree of its kind (ADR 0090 §1)
            LandDef land = sim.Config.Game.Land;
            return f < land.MinShadeFactor ? land.MinShadeFactor : f;
        }

        /// <summary>Piecewise linear through LandDef.fertilityFactorCurve: y0 + (y1 − y0) × (f − x0) ÷ (x1 − x0).</summary>
        public static Fixed FertilityFactor(LandDef land, Fixed fertility)
        {
            var curve = land.FertilityFactorCurve;
            int i = 1;
            while (i < curve.Count - 1 && fertility > curve[i].X) i++;
            CurvePoint a = curve[i - 1], b = curve[i];
            return a.Y + (b.Y - a.Y) * (fertility - a.X) / (b.X - a.X);
        }

        /// <summary>min + (max − min) × f ÷ 100.</summary>
        public static Fixed FertilityPriceFactor(LandDef land, Fixed fertility)
        {
            return land.FertilityPriceMin + (land.FertilityPriceMax - land.FertilityPriceMin) * fertility / Hundred;
        }

        /// <summary>
        /// round_coin(Indexed(acreBasePrice) × soil × drainage × fertility × location): the factors multiplied as Fixed,
        /// applied to the money once, then rounded to a whole coin (spec 002 §3.5, ADR 0034).
        /// </summary>
        public static long TilePrice(Simulation sim, Tile tile) { return TilePrice(sim, tile, Town.LandValueRules.Of(sim, tile.Id)); }

        /// <summary>An acre's price at a land value given (for the views: what the pollution limits would keep).</summary>
        public static long PriceAt(Simulation sim, Tile tile, Fixed landValue) { return TilePrice(sim, tile, landValue); }

        /// <summary>The same at a land value given: what a change would make the acre worth.</summary>
        internal static long TilePrice(Simulation sim, Tile tile, Fixed landValue)
        {
            GameDefs defs = sim.Config.Game;
            Fixed factor = defs.Soils[tile.Soil].PriceFactor * defs.Drainages[tile.Drainage].PriceFactor
                * FertilityPriceFactor(defs.Land, tile.Fertility) * defs.Map.Parcels[tile.ParcelId].LocationFactor
                * landValue; // land value from the Township (1.00 before it; spec 024 §3.5)
            return Money.RoundToCoin(Money.MulRate(Market.MarketRules.Indexed(sim, defs.Land.AcreBasePrice), factor));
        }

        /// <summary>The sum of the parcel's tile prices; also its market value for net worth.</summary>
        public static long ParcelPrice(Simulation sim, Parcel parcel)
        {
            GameDefs defs = sim.Config.Game;
            long sum = 0;
            foreach (int tileId in defs.Map.Parcels[parcel.Id].Tiles) sum += TilePrice(sim, sim.State.Land.Tiles[tileId]);
            int halves = 2 * defs.Map.Parcels[parcel.Id].Tiles.Count;
            return parcel.SoldHalves == 0 ? sum : sum * (halves - parcel.SoldHalves) / halves; // without the half acres sold with a house (spec 038 §3.5, AC-16)
        }
    }
}
