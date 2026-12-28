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
    /// <summary>
    /// The big building (US-345, spec 047 §3.3 and §3.4, ADR 0349): from the Town, one building of four storeys and 16 flats on an acre, in place of the
    /// houses that stand there. It is a build like any other (<c>big_building</c> in the construction kinds) less the materials of each pucca house it
    /// replaces and more mason-days for each house taken down; the families move out while it goes up and come back to the lowest flats.
    /// </summary>
    public static class BigBuildingRules
    {
        public const int Floors = 4, PerFloor = 4, Flats = Floors * PerFloor;

        /// <summary>Homes it adds in place of two houses of flats: what the builders count.</summary>
        public const int Added = 8;

        /// <summary>From the Town, with the content.</summary>
        public static bool On(Simulation sim)
        {
            return UpgradeRules.On(sim) && FlatRules.Def(sim) != null && ConstructionRules.Def(sim).Kind(UpgradeDef.Big) != null && TownshipRules.TownReached(sim);
        }

        /// <summary>The houses standing on an acre, in building order.</summary>
        public static List<Building> Standing(Simulation sim, int tileId)
        {
            var list = new List<Building>();
            foreach (Building b in sim.State.Land.Buildings) if (b.TileId == tileId && HouseRules.IsHouse(sim, b)) list.Add(b);
            return list;
        }

        /// <summary>The big building going up on an acre, or null.</summary>
        public static BuildProject Underway(Simulation sim, int tileId)
        {
            if (sim.State.Township == null) return null;
            foreach (BuildProject p in sim.State.Township.Projects) if (p.Tile == tileId && p.Kind == UpgradeDef.Big) return p;
            return null;
        }

        // ---- whether ----

        /// <summary>Why you can't put one up on this acre, or None (spec 047 §5): each reason its own.</summary>
        public static RejectReason Check(Simulation sim, int tileId)
        {
            if (!On(sim)) return RejectReason.EraLocked;
            RejectReason place = HouseRules.Ground(sim, tileId, false);
            if (place != RejectReason.None) return place;
            if (sim.State.Land.Tiles[tileId].Terrain != Terrain.Farm) return RejectReason.TerrainNotAllowed; // the labour quarters hold your hands' huts
            if (Underway(sim, tileId) != null) return RejectReason.WorksUnderWay;
            foreach (Construction c in sim.State.Citizens.Constructions) if (c.TileId == tileId) return RejectReason.WorksUnderWay;
            foreach (Building b in Standing(sim, tileId))
            {
                if (b.Layout == HouseLayout.BigBuilding) return RejectReason.StoreysStay;
                if (b.Layout == HouseLayout.ShopHouse) return RejectReason.ShopStands;
                if (b.ForSale) return RejectReason.HouseForSale;
                if (UpgradeRules.Underway(sim, b.Id) != null) return RejectReason.WorksUnderWay;
            }
            return Services(sim, tileId);
        }

        /// <summary>What the acre lacks for one, yours or a builder's: land value, the town's water, drains and power, each reaching it and working.</summary>
        public static RejectReason Services(Simulation sim, int tileId)
        {
            if (LandValueRules.Of(sim, tileId) < UpgradeRules.Def(sim).PuccaMinLandValue) return RejectReason.LandValueLow;
            if (!UtilityRules.Covers(sim, UtilityDef.Tower, tileId) && !UtilityRules.Covers(sim, UtilityDef.Treatment, tileId)) return RejectReason.NoTownWater;
            if (!UtilityRules.Drained(sim, tileId)) return RejectReason.NoDrains;
            return UtilityRules.Power(sim, tileId) > Fixed.Zero ? RejectReason.None : RejectReason.NoElectricity;
        }

        // ---- the price ----

        /// <summary>What the build takes on an acre with this much standing: the whole building, less each pucca house's materials and masons, more the masons to take each house down.</summary>
        internal static BuildKindDef Kind(Simulation sim, int reused, int cleared)
        {
            ConstructionDef d = ConstructionRules.Def(sim);
            BuildKindDef whole = d.Kind(UpgradeDef.Big), house = d.Kind(UpgradeDef.New);
            return new BuildKindDef
            {
                Id = whole.Id, Hours = whole.Hours,
                Bricks = Math.Max(0, whole.Bricks - reused * house.Bricks), Cement = Math.Max(0, whole.Cement - reused * house.Cement),
                Timber = Math.Max(0, whole.Timber - reused * house.Timber), Steel = Math.Max(0, whole.Steel - reused * house.Steel),
                MasonDays = Math.Max(0, whole.MasonDays - reused * house.MasonDays) + cleared * FlatRules.Def(sim).ClearMasonDays,
            };
        }

        public static BuildQuote Quote(Simulation sim, int tileId, int owner)
        {
            List<Building> standing = Standing(sim, tileId);
            return ConstructionRules.Quote(sim, Kind(sim, Reused(standing), standing.Count), owner, 1);
        }

        private static int Reused(List<Building> standing)
        {
            int n = 0;
            foreach (Building b in standing) if (b.Pucca) n++;
            return n;
        }

        /// <summary>A season's rent with every flat let.</summary>
        public static long Yield(Simulation sim, int tileId)
        {
            long sum = 0;
            for (int floor = 0; floor < Floors; floor++) sum += PerFloor * FlatRules.FloorRent(sim, tileId, floor);
            return sum;
        }

        /// <summary>What the houses there let for with every home let.</summary>
        public static long YieldNow(Simulation sim, int tileId)
        {
            long sum = 0;
            foreach (Building b in Standing(sim, tileId))
                for (int i = 0; i < FlatRules.Homes(b); i++) sum += FlatRules.HomeRent(sim, b, FlatRules.FlatNumber(b, i));
            return sum;
        }

        // ---- putting it up ----

        /// <summary>The player's order (<see cref="PutUpBigBuilding"/>): paid at the start, in cash or partly by a home loan, into the building's book value.</summary>
        internal static CommandResult Order(Simulation sim, int tileId, Financing financing)
        {
            RejectReason r = Check(sim, tileId);
            if (r != RejectReason.None) return CommandResult.Reject(r);
            List<Building> standing = Standing(sim, tileId);
            if (standing.Count == 0) return BuildFamilyHouse.Run(sim, tileId, financing, true, HouseLayout.BigBuilding, false);
            BuildQuote q = Quote(sim, tileId, BuildProject.Yours);
            long cost = q.Total;
            r = BuildFamilyHouse.Finance(sim, financing, cost, out int lender);
            if (r != RejectReason.None) return CommandResult.Reject(r);
            if (financing != null) CreditSystem.Create(sim, lender, financing.Amount, financing.TermSeasons);
            long t = sim.State.Clock.SimTime;
            Building b = standing[0];
            sim.State.Ledger.Post(t, sim.Period, "ledger.bigBuilding", "house:" + b.Id, new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));
            b.Cost += cost;
            Begin(sim, tileId, standing, BuildProject.Yours, q, cost);
            return CommandResult.Ok;
        }

        private static void Begin(Simulation sim, int tileId, List<Building> standing, int owner, BuildQuote q, long paid)
        {
            Building b = standing[0];
            sim.Emit(new HouseUpgradeStarted(sim.State.Clock.SimTime, b.Id, tileId, b.Owner));
            ConstructionRules.Start(sim, UpgradeDef.Big, owner, tileId, 1, -1, q, paid, b.Id, HouseLayout.BigBuilding, Reused(standing), standing.Count);
        }

        /// <summary>
        /// The works are done: the first house's place is the big building's, on the book value of what it replaced and cost, and the families come back:
        /// those with an elder or a baby to the ground floor first, the rest in the order they lived, on their old leases.
        /// </summary>
        internal static void OnBuilt(Simulation sim, BuildProject p)
        {
            long t = sim.State.Clock.SimTime;
            List<Building> standing = Standing(sim, p.Tile);
            if (standing.Count == 0) return;
            Building b = standing[0];
            var back = new List<Household>();
            foreach (bool ground in new[] { true, false })
                foreach (Building old in standing)
                {
                    var here = sim.State.Citizens.Households.FindAll(x => x.HomeId == old.Id && FlatRules.NeedsGround(sim, x) == ground);
                    here.Sort((x, y) => x.Flat != y.Flat ? x.Flat.CompareTo(y.Flat) : x.Id.CompareTo(y.Id));
                    back.AddRange(here);
                }
            long cost = 0, worn = 0;
            foreach (Building old in standing) { cost += old.Cost; worn += old.Depreciated; }
            if (worn > 0) // the old houses' wear goes with them: the new building starts on what was left of them and what it cost
                sim.State.Ledger.Post(t, sim.Period, "ledger.bigBuildingBook", "house:" + b.Id, new Posting(Account.AccumulatedDepreciation, worn), new Posting(Account.Buildings, -worn));
            b.Cost = cost - worn;
            b.Depreciated = 0;
            b.SeasonsDepreciated = 0;
            b.Pucca = true;
            b.Layout = HouseLayout.BigBuilding;
            for (int i = 1; i < standing.Count; i++) sim.State.Land.Buildings.Remove(standing[i]);
            for (int i = 0; i < back.Count; i++)
            {
                bool whole = back[i].Flat == 0; // it had a house to itself: never charged for rooms taken away (ADR 0235)
                back[i].HomeId = b.Id;
                FlatRules.ComeBack(sim, back[i], b, i + 1, whole);
            }
            sim.Emit(new BigBuildingDone(t, b.Id, p.Tile, b.Owner));
        }

        // ---- the builders ----

        /// <summary>An acre where the builders could put one up at a close: both houses their own flats, the services there, nothing under way.</summary>
        private static bool BuildersMay(Simulation sim, int tileId, List<Building> standing)
        {
            if (standing.Count < 2) return false;
            foreach (Building b in standing) if (!b.Builders || b.Layout != HouseLayout.Flats || UpgradeRules.Underway(sim, b.Id) != null) return false;
            return Services(sim, tileId) == RejectReason.None && !(LandUseRules.On(sim) && LandUseRules.TouchesIndustry(sim, tileId));
        }

        /// <summary>The builders' acres with two houses of flats that could be one building, in building order.</summary>
        private static List<List<Building>> BuildersAcres(Simulation sim, bool first)
        {
            var found = new List<List<Building>>();
            if (!On(sim)) return found;
            var at = new Dictionary<int, List<Building>>();
            var order = new List<int>();
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (b.TileId < 0 || !HouseRules.IsHouse(sim, b)) continue;
                if (!at.TryGetValue(b.TileId, out List<Building> here)) { at[b.TileId] = here = new List<Building>(); order.Add(b.TileId); }
                here.Add(b);
            }
            foreach (int tile in order)
            {
                if (!BuildersMay(sim, tile, at[tile])) continue;
                found.Add(at[tile]);
                if (first) break;
            }
            return found;
        }

        /// <summary>Whether the builders have an acre to raise so (the Town page's growth line).</summary>
        public static bool BuildersCould(Simulation sim) { return BuildersAcres(sim, true).Count > 0; }

        /// <summary>The close, after the kutcha homes are raised (spec 047 §3.4): one for every 8 families still waiting, within the works left.</summary>
        internal static void Close(Simulation sim, int works)
        {
            TownshipState s = sim.State.Township;
            if (works <= 0 || s.TurnedAway <= 0) return;
            foreach (List<Building> standing in BuildersAcres(sim, false))
            {
                if (works-- <= 0 || s.TurnedAway <= 0) return;
                Begin(sim, standing[0].TileId, standing, BuildProject.Builders, Quote(sim, standing[0].TileId, BuildProject.Builders), 0);
                s.TurnedAway = Math.Max(0, s.TurnedAway - Added);
            }
        }
    }
}
