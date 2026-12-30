using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Town
{
    /// <summary>What an industrial plot must have before a business is founded on it (spec 036 §3.4).</summary>
    [Flags]
    public enum PlotNeed
    {
        None = 0,
        Road = 1,
        Power = 2,
        Water = 4,

        /// <summary>The town's grid connection works (spec 042 §3.2, G12): on any plot, the estate's included.</summary>
        Grid = 8,
    }

    /// <summary>
    /// Land uses, the town plan, the buffer between homes and industry, ready plots and the industrial estate (US-302, spec 036 §3.2–§3.5, ADR 0232).
    /// From the Township with <c>town.json</c>. The plan is of whole parcels. Nothing here runs on a clock but the estate's rent at each close.
    /// </summary>
    public static class LandUseRules
    {
        public static bool On(Simulation sim) { return sim.Config.Game?.Town != null && ZoningRules.On(sim); }

        private static ParcelDef Def(Simulation sim, int parcelId) { return sim.Config.Game.Map.Parcels[parcelId]; }

        /// <summary>A parcel's use: an estate plot is always industrial.</summary>
        public static Zone UseOf(Simulation sim, int parcelId) { return Def(sim, parcelId).Estate ? Zone.Industrial : (Zone)sim.State.Land.Parcels[parcelId].Zone; }

        /// <summary>From the Town the district's estate is open, and new industry goes on its plots only; what stands elsewhere stays (ADR 0379).</summary>
        public static bool EstateOnly(Simulation sim) { return On(sim) && TownshipRules.TownReached(sim); }

        public static bool InPlan(Simulation sim, int tileId)
        {
            return On(sim) && sim.State.Land.Parcels[sim.State.Land.Tiles[tileId].ParcelId].InPlan;
        }

        // ---- neighbours: side or corner ----

        private static IEnumerable<int> Around(MapDef map, int tile)
        {
            int x = map.X(tile), y = map.Y(tile);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int n = map.TileAt(x + dx, y + dy);
                    if (n >= 0) yield return n;
                }
        }

        // ---- what stands ----

        private static bool IsHome(Simulation sim, Building b)
        {
            string id = sim.Config.Game.Buildings[b.Def].Id;
            return HouseRules.IsHouse(sim, b) || id == "hut" || id == "hand_hut" || id == "doctor_quarters";
        }

        /// <summary>Every tile with a home: yours, a hand's, a builder's, one being built, and the old village's houses (spec 036 §3.4).</summary>
        private static bool[] HomeMap(Simulation sim)
        {
            var map = sim.Config.Game.Map;
            var home = new bool[sim.State.Land.Tiles.Count];
            foreach (Building b in sim.State.Land.Buildings)
                if (b.TileId >= 0 && IsHome(sim, b)) home[b.TileId] = true;
            if (sim.State.Citizens != null)
                foreach (Construction c in sim.State.Citizens.Constructions) home[c.TileId] = true;
            foreach (PlaceDef p in map.Places)
                if (p.Kind == "old_house") home[p.Tile] = true;
            return home;
        }

        /// <summary>A crop or an orchard on any acre of the parcel.</summary>
        internal static bool Growing(Simulation sim, int parcelId)
        {
            foreach (int t in Def(sim, parcelId).Tiles)
                if (sim.State.Farm.CropOn(t) != null || Farm.OrchardRules.Of(sim, t) != null) return true;
            return false;
        }

        /// <summary>
        /// Something stands on the parcel that does not belong to <paramref name="use"/>: a home outside residential land, a business outside its own
        /// use, a shed or a godown outside farmland. Irrigation goes with the land; a hand's hut may stand on farmland or among homes.
        /// </summary>
        internal static bool StandsOfAnotherUse(Simulation sim, int parcelId, Zone use)
        {
            LandState land = sim.State.Land;
            foreach (Building b in land.Buildings)
            {
                if (b.TileId < 0 || land.Tiles[b.TileId].ParcelId != parcelId || IrrigationRules.IsIrrigation(sim, b)) continue;
                if (IsHome(sim, b))
                {
                    if (use != Zone.Residential && !(use == Zone.Agricultural && sim.Config.Game.Buildings[b.Def].Id == "hand_hut")) return true;
                }
                else if (use != Zone.Agricultural && sim.State.Businesses?.On(b.TileId) == null) return true;
            }
            if (sim.State.Citizens != null && use != Zone.Residential)
                foreach (Construction c in sim.State.Citizens.Constructions)
                    if (land.Tiles[c.TileId].ParcelId == parcelId) return true;
            if (sim.State.Businesses != null)
                foreach (Business.Business b in sim.State.Businesses.Businesses)
                    if (b.TileId >= 0 && b.Pitch < 0 && b.House == 0 && land.Tiles[b.TileId].ParcelId == parcelId && b.Status != Business.BusinessStatus.Closed
                        && sim.Config.Game.Businesses.Types[b.Type].Use != (int)use) return true;
            return false;
        }

        /// <summary>A business standing on land of another use: it was there before the town plan, and stays (spec 036 §3.2). Derived: nothing new can be founded so.</summary>
        public static bool BeforePlan(Simulation sim, Business.Business b)
        {
            return On(sim) && b.TileId >= 0 && b.Pitch < 0 && b.House == 0 && sim.Config.Game.Businesses.Types[b.Type].Use != (int)UseOf(sim, sim.State.Land.Tiles[b.TileId].ParcelId);
        }

        // ---- the buffer ----

        /// <summary>True when a tile touches an industrial parcel: no home goes there.</summary>
        public static bool TouchesIndustry(Simulation sim, int tileId)
        {
            foreach (int n in Around(sim.Config.Game.Map, tileId))
                if (UseOf(sim, sim.State.Land.Tiles[n].ParcelId) == Zone.Industrial) return true;
            return false;
        }

        /// <summary>
        /// The tile that stops a parcel taking a use, or −1 (spec 036 §3.4). Industry may not touch a home, the school or the clinic (what is built,
        /// so an empty residential field never blocks it); homes may not be zoned against industrial land.
        /// </summary>
        public static int BufferBlocker(Simulation sim, int parcelId, Zone use)
        {
            if (use != Zone.Industrial && use != Zone.Residential) return -1;
            MapDef map = sim.Config.Game.Map;
            bool[] home = use == Zone.Industrial ? HomeMap(sim) : null;
            int school = sim.Config.Game.School?.Tile ?? -1, clinic = sim.Config.Game.Township?.Clinic?.Tile ?? -1;
            foreach (int t in Def(sim, parcelId).Tiles)
                foreach (int n in Around(map, t))
                {
                    if (use == Zone.Industrial) { if (home[n] || n == school || n == clinic) return n; }
                    else if (sim.State.Land.Tiles[n].ParcelId != parcelId && UseOf(sim, sim.State.Land.Tiles[n].ParcelId) == Zone.Industrial) return n;
                }
            return -1;
        }

        // ---- ready plots ----

        /// <summary>What a parcel lacks of <paramref name="needs"/> (spec 036 §3.4). An estate plot lacks nothing: the district brought it.</summary>
        public static PlotNeed Missing(Simulation sim, int parcelId, PlotNeed needs)
        {
            PlotNeed grid = (needs & PlotNeed.Grid) != 0 && !(UtilityRules.On(sim) && UtilityRules.Working(sim, UtilityDef.Grid)) ? PlotNeed.Grid : PlotNeed.None; // the plant's own need: even the district's estate does not bring the town's grid
            needs &= ~PlotNeed.Grid;
            if (Def(sim, parcelId).Estate) return grid;
            PlotNeed missing = needs | grid;
            MapDef map = sim.Config.Game.Map;
            foreach (int t in Def(sim, parcelId).Tiles)
            {
                if (TouchesRoad(sim, t)) missing &= ~PlotNeed.Road;
                if (UtilityRules.Power(sim, t) > Fixed.Zero) missing &= ~PlotNeed.Power;
                if (UtilityRules.On(sim) && (UtilityRules.Covers(sim, UtilityDef.Tower, t) || UtilityRules.Covers(sim, UtilityDef.Treatment, t))) missing &= ~PlotNeed.Water;
                foreach (Building b in sim.State.Land.Buildings)
                    if (b.TileId == t && (sim.Config.Game.Buildings[b.Def].Id == BuildingDef.WellId || sim.Config.Game.Buildings[b.Def].Id == "borewell")) missing &= ~PlotNeed.Water; // a borewell is the plot's own well
            }
            return missing;
        }

        private static bool TouchesRoad(Simulation sim, int tile)
        {
            if (LeaseRules.RoadAccess(sim, tile) > 0) return true;
            MapDef map = sim.Config.Game.Map;
            int x = map.X(tile), y = map.Y(tile);
            for (int i = 0; i < 4; i++)
            {
                int n = map.TileAt(x + (i == 1 ? -1 : i == 2 ? 1 : 0), y + (i == 0 ? -1 : i == 3 ? 1 : 0));
                if (n < 0) continue;
                Terrain terrain = sim.State.Land.Tiles[n].Terrain;
                if (terrain == Terrain.Road || terrain == Terrain.Highway || terrain == Terrain.Lane) return true;
            }
            return false;
        }

        /// <summary>The town's acres kept for one business (a place kind of the map: the mall's, the IT firm's), in order.</summary>
        public static IReadOnlyList<int> TownPlot(Simulation sim, string kind)
        {
            var tiles = new List<int>();
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Kind == kind) tiles.Add(p.Tile);
            tiles.Sort();
            return tiles;
        }

        public static IReadOnlyList<int> TownPlot(Simulation sim, BusinessTypeDef t) { return TownPlot(sim, t.Plot); }

        /// <summary>What that plot still needs before it can be built on: the town's water and its grid.</summary>
        public static RejectReason TownPlotLacks(Simulation sim, BusinessTypeDef t)
        {
            IReadOnlyList<int> plot = TownPlot(sim, t);
            if (plot.Count == 0) return RejectReason.PlotNotReady;
            return Missing(sim, sim.State.Land.Tiles[plot[0]].ParcelId, (PlotNeed)t.Needs) == PlotNeed.None ? RejectReason.None : RejectReason.PlotNotReady;
        }

        /// <summary>Whether this kind may be founded on this acre: the parcel's use, then a ready plot (spec 036 §3.2, §3.4). Pitches are not asked.</summary>
        public static RejectReason CanFound(Simulation sim, BusinessTypeDef type, int tileId)
        {
            if (!On(sim)) return RejectReason.None;
            int parcel = sim.State.Land.Tiles[tileId].ParcelId;
            if (type.Use == (int)Zone.Industrial && EstateOnly(sim) && !Def(sim, parcel).Estate) return RejectReason.EstateOnly;
            if (type.Use != (int)UseOf(sim, parcel)) return RejectReason.WrongUse;
            return Missing(sim, parcel, (PlotNeed)type.Needs) == PlotNeed.None ? RejectReason.None : RejectReason.PlotNotReady;
        }

        // ---- the town plan ----

        private static bool Neither(Terrain t) { return t == Terrain.Road || t == Terrain.Highway || t == Terrain.Lane || t == Terrain.River; }

        /// <summary>
        /// The council's first plan (spec 036 §3.3, ADR 0232): every parcel with an acre that holds a home, a business or the village centre, or touches
        /// one, and every parcel already zoned; roads and the river are neither in nor out. Estate plots stand outside it.
        /// </summary>
        internal static void DrawPlan(Simulation sim)
        {
            if (sim.Config.Game?.Town == null) return;
            MapDef map = sim.Config.Game.Map;
            LandState land = sim.State.Land;
            bool[] built = HomeMap(sim);
            if (sim.State.Businesses != null)
                foreach (Business.Business b in sim.State.Businesses.Businesses)
                    if (b.TileId >= 0 && b.Pitch < 0 && b.Status != Business.BusinessStatus.Closed) { built[b.TileId] = true; if (b.SecondTile >= 0) built[b.SecondTile] = true; }
            for (int i = 0; i < built.Length; i++)
                if (land.Tiles[i].Terrain == Terrain.Village) built[i] = true;

            foreach (Parcel p in land.Parcels)
            {
                if (Def(sim, p.Id).Estate) continue;
                if (p.BuilderOwned) p.Zone = (int)Zone.Residential;
                foreach (int t in Def(sim, p.Id).Tiles)
                {
                    if (Neither(land.Tiles[t].Terrain)) continue;
                    if (p.Zone == (int)Zone.Residential) p.InPlan = true;
                    foreach (int n in Around(map, t))
                        if (built[n]) p.InPlan = true;
                    if (p.InPlan) break;
                }
            }
        }

        /// <summary>A save past the Township from before schema 30 has no plan: it is drawn at the load, and land values read again.</summary>
        internal static void Mend(Simulation sim)
        {
            if (sim.Config.Game == null || !On(sim)) return;
            foreach (Parcel p in sim.State.Land.Parcels)
                if (p.InPlan) return;
            DrawPlan(sim);
            LandValueRules.Read(sim);
        }

        /// <summary>Why a parcel can't be taken into the plan, or None. The chair's check joins with elections (US-310).</summary>
        public static RejectReason CanWiden(Simulation sim, int parcelId)
        {
            if (!On(sim)) return RejectReason.NoTownship;
            Parcel p = sim.State.Land.Parcels[parcelId];
            if (p.InPlan) return RejectReason.AlreadyInPlan;
            if (Def(sim, parcelId).Estate) return RejectReason.WrongUse;
            if (LandRules.Locked(sim, parcelId)) return RejectReason.LandClosed;
            bool land = false, touches = false;
            foreach (int t in Def(sim, parcelId).Tiles)
            {
                if (Neither(sim.State.Land.Tiles[t].Terrain)) continue;
                land = true;
                foreach (int n in Around(sim.Config.Game.Map, t))
                    if (sim.State.Land.Parcels[sim.State.Land.Tiles[n].ParcelId].InPlan) touches = true;
            }
            if (!land) return RejectReason.TerrainNotAllowed;
            return touches ? RejectReason.None : RejectReason.NotTouchingPlan;
        }

        /// <summary>An acre's stored land value with the in-plan part added or taken away, held between the floor and the ceiling.</summary>
        private static Fixed Moved(Simulation sim, int tileId, bool into)
        {
            LandValueDef d = LandValueRules.Def(sim);
            Fixed part = sim.Config.Game.Town.InPlanValue, v = LandValueRules.Of(sim, tileId) + (into ? part : Fixed.Zero - part);
            return v < d.Floor ? d.Floor : v > d.Ceiling ? d.Ceiling : v;
        }

        /// <summary>What your own parcel would gain in value by coming into the plan: 0 when it isn't yours (spec 036 §3.3, the card's share).</summary>
        public static long YourShare(Simulation sim, int parcelId)
        {
            Parcel p = sim.State.Land.Parcels[parcelId];
            if (!On(sim) || !p.Owned || p.InPlan) return 0;
            long gain = 0;
            foreach (int t in Def(sim, parcelId).Tiles)
                gain += LandRules.TilePrice(sim, sim.State.Land.Tiles[t], Moved(sim, t, true)) - LandRules.TilePrice(sim, sim.State.Land.Tiles[t]);
            return gain;
        }

        /// <summary>Moves a parcel into or out of the plan: its land value moves at once; returns what your own parcel gained.</summary>
        private static long Move(Simulation sim, Parcel p, bool into)
        {
            long before = p.Owned ? LandRules.ParcelPrice(sim, p) : 0;
            foreach (int t in Def(sim, p.Id).Tiles) sim.State.Township.LandValues[t] = Moved(sim, t, into);
            p.InPlan = into;
            return p.Owned ? LandRules.ParcelPrice(sim, p) - before : 0;
        }

        internal static RejectReason Widen(Simulation sim, string parcelId)
        {
            int id = sim.Config.Game == null ? -1 : sim.Config.Game.Map.IndexOfParcel(parcelId);
            if (id < 0) return RejectReason.UnknownParcel;
            RejectReason r = CanWiden(sim, id);
            if (r != RejectReason.None) return r;
            Parcel p = sim.State.Land.Parcels[id];
            // Your own land's rise is paid to the town at once (a betterment charge, ADR 0310), so planning it and selling it makes nothing.
            long charge = YourShare(sim, id);
            if (charge > 0 && !sim.State.Ledger.CanAfford(charge)) return RejectReason.InsufficientFunds;
            if (p.Owned) ConflictRules.Add(sim, sim.Config.Game.Elections?.WidenPoints ?? 0, "widen"); // onto your own land (spec 041 §3.9)
            long share = Move(sim, p, true);
            if (charge > 0)
            {
                sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.bettermentCharge", "parcel:" + parcelId, new Posting(Account.Land, charge), new Posting(Account.Cash, -charge));
                p.CostBasis += charge;
                TreasuryRules.CollectFee(sim, "betterment", charge, Account.GiftsFromFounder); // yours, like a gift: never regular income, so it buys no surplus
            }
            sim.Emit(new TownPlanChanged(sim.State.Clock.SimTime, parcelId, true, share));
            return RejectReason.None;
        }

        /// <summary>Why a parcel can't be taken out of the plan, or None: nothing may be built on it.</summary>
        public static RejectReason CanNarrow(Simulation sim, int parcelId)
        {
            if (!On(sim)) return RejectReason.NoTownship;
            Parcel p = sim.State.Land.Parcels[parcelId];
            if (!p.InPlan) return RejectReason.NotInPlan;
            if (p.BuilderOwned) return RejectReason.Built;
            bool[] home = HomeMap(sim);
            foreach (int t in Def(sim, parcelId).Tiles)
                if (home[t] || sim.State.Land.Tiles[t].Terrain == Terrain.Village || sim.State.Businesses?.On(t) != null) return RejectReason.Built;
            return RejectReason.None;
        }

        internal static RejectReason Narrow(Simulation sim, string parcelId)
        {
            int id = sim.Config.Game == null ? -1 : sim.Config.Game.Map.IndexOfParcel(parcelId);
            if (id < 0) return RejectReason.UnknownParcel;
            RejectReason r = CanNarrow(sim, id);
            if (r != RejectReason.None) return r;
            Parcel p = sim.State.Land.Parcels[id];
            long share = Move(sim, p, false);
            p.Zone = (int)Zone.Agricultural; // back to farming, free
            sim.Emit(new TownPlanChanged(sim.State.Clock.SimTime, parcelId, false, share));
            return RejectReason.None;
        }

        // ---- the industrial estate ----

        /// <summary>A season's rent of an estate plot today.</summary>
        public static long PlotRent(Simulation sim, int parcelId)
        {
            return Money.MulRate(LandRules.ParcelPrice(sim, sim.State.Land.Parcels[parcelId]), sim.Config.Game.Town.LeaseYield);
        }

        /// <summary>
        /// The plot rent a season a business's plan counts (spec 036 §3.4): none on a plot you own or on your own land, the plot's own on a
        /// leased one, and before a plot is picked the estate's, as if leased.
        /// </summary>
        public static long PlanRent(Simulation sim, int tile)
        {
            if (tile < 0) tile = PlanPlot(sim);
            if (tile < 0) return 0;
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            return !p.Owned && Def(sim, p.Id).Estate ? PlotRent(sim, p.Id) : 0;
        }

        /// <summary>The acre a plan reckons on before a plot is picked: the estate's first; -1 until the district opens the estate (the Town).</summary>
        public static int PlanPlot(Simulation sim)
        {
            if (!On(sim)) return -1;
            foreach (Parcel p in sim.State.Land.Parcels)
                if (Def(sim, p.Id).Estate && !LandRules.Locked(sim, p.Id)) return Def(sim, p.Id).Tiles[0];
            return -1;
        }

        private static RejectReason Plot(Simulation sim, string parcelId, out int id)
        {
            id = sim.Config.Game == null ? -1 : sim.Config.Game.Map.IndexOfParcel(parcelId);
            if (id < 0) return RejectReason.UnknownParcel;
            if (!On(sim)) return RejectReason.NoTownship;
            if (!Def(sim, id).Estate) return RejectReason.NotEstatePlot;
            return LandRules.Locked(sim, id) ? RejectReason.LandClosed : RejectReason.None; // the district opens it at the Town
        }

        internal static RejectReason BuyPlot(Simulation sim, string parcelId)
        {
            RejectReason r = Plot(sim, parcelId, out int id);
            if (r != RejectReason.None) return r;
            Parcel p = sim.State.Land.Parcels[id];
            if (p.Owned || p.EstateLease != 0) return RejectReason.EstatePlotTaken;
            long price = LandRules.ParcelPrice(sim, p);
            if (!sim.State.Ledger.CanAfford(price)) return RejectReason.InsufficientFunds;
            long t = sim.State.Clock.SimTime;
            sim.State.Ledger.Post(t, sim.Period, "ledger.buyParcel", "parcel:" + parcelId, new Posting(Account.Land, price), new Posting(Account.Cash, -price));
            p.CostBasis = price;
            p.Zone = (int)Zone.Industrial;
            LandSystem.Acquire(sim, p, t);
            sim.Emit(new EstatePlotChanged(t, parcelId, 0, true, price));
            return RejectReason.None;
        }

        internal static RejectReason LeasePlot(Simulation sim, string parcelId)
        {
            RejectReason r = Plot(sim, parcelId, out int id);
            if (r != RejectReason.None) return r;
            Parcel p = sim.State.Land.Parcels[id];
            if (p.Owned || p.EstateLease != 0) return RejectReason.EstatePlotTaken;
            long rent = PlotRent(sim, id);
            if (!sim.State.Ledger.CanAfford(rent)) return RejectReason.InsufficientFunds;
            p.EstateLease = (int)LeaseStatus.Active;
            PayRent(sim, p, rent);
            sim.Emit(new EstatePlotChanged(sim.State.Clock.SimTime, parcelId, p.EstateLease, false, rent));
            return RejectReason.None;
        }

        internal static RejectReason EndPlotLease(Simulation sim, string parcelId)
        {
            RejectReason r = Plot(sim, parcelId, out int id);
            if (r != RejectReason.None) return r;
            Parcel p = sim.State.Land.Parcels[id];
            if (p.EstateLease != (int)LeaseStatus.Active) return RejectReason.NotOwned;
            foreach (int t in Def(sim, id).Tiles)
                if (sim.State.Businesses?.On(t) != null) return RejectReason.ParcelInUse;
            p.EstateLease = (int)LeaseStatus.Ending;
            sim.Emit(new EstatePlotChanged(sim.State.Clock.SimTime, parcelId, p.EstateLease, false, 0));
            return RejectReason.None;
        }

        private static void PayRent(Simulation sim, Parcel p, long rent)
        {
            // ponytail: unpaid when cash is short, as a pitch's rent is (ADR 0096); a debt to the district if the bots find it abused.
            if (rent <= 0) return;
            foreach (int t in Def(sim, p.Id).Tiles)
            {
                Business.Business b = sim.State.Businesses?.On(t);
                if (b == null) continue;
                if (Business.BusinessBooks.CanSpend(sim, b) < rent) return; // a business on the plot pays it from its own books, as a pitch's rent is
                Business.BusinessBooks.Draw(sim, b, rent, sim.Period);
                b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.plotRent", "business:" + b.Id, new Posting(Account.Rent, rent), new Posting(Account.Cash, -rent));
                return;
            }
            if (!sim.State.Ledger.CanAfford(rent)) return;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.plotRent", "parcel:" + Def(sim, p.Id).Id, new Posting(Account.Rent, rent), new Posting(Account.Cash, -rent));
        }

        /// <summary>At the close: a lease given up ends; the rest pay the district for the season ahead.</summary>
        internal static void Close(Simulation sim)
        {
            if (!On(sim)) return;
            foreach (Parcel p in sim.State.Land.Parcels)
            {
                if (p.EstateLease == 0) continue;
                if (p.EstateLease == (int)LeaseStatus.Ending && !Used(sim, p.Id))
                {
                    p.EstateLease = 0;
                    p.Zone = 0;
                    sim.Emit(new EstatePlotChanged(sim.State.Clock.SimTime, Def(sim, p.Id).Id, 0, false, 0));
                }
                else PayRent(sim, p, PlotRent(sim, p.Id));
            }
        }

        private static bool Used(Simulation sim, int parcelId)
        {
            foreach (int t in Def(sim, parcelId).Tiles)
                if (sim.State.Businesses?.On(t) != null) return true;
            return false;
        }
    }
}
