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
    /// The pucca house as flats (US-303, spec 037 §3.1–§3.4, ADR 0235): the homes a building holds, which is free, a flat's rent, the move out
    /// while a home is worked on, and dividing or joining. A building holds one home (flat number 0) unless it is divided.
    /// </summary>
    public static class FlatRules
    {
        public static HomesDef Def(Simulation sim) { return sim.Config.Game.Town?.Homes; }

        /// <summary>A pucca house let by the flat.</summary>
        public static bool Divided(Building b) { return b.Pucca && b.Layout != HouseLayout.OneFamily; }

        /// <summary>The homes a building holds, and the flat number of the i-th: in a house 1 and 2 on the ground floor, 3 and 4 on the first; in a big building four a floor.</summary>
        public static int Homes(Building b) { return b.Layout == HouseLayout.Flats ? 4 : b.Layout == HouseLayout.ShopHouse ? 2 : b.Layout == HouseLayout.BigBuilding ? BigBuildingRules.Flats : 1; }
        public static int FlatNumber(Building b, int i) { return b.Layout == HouseLayout.Flats || b.Layout == HouseLayout.BigBuilding ? i + 1 : b.Layout == HouseLayout.ShopHouse ? i + 3 : 0; }

        /// <summary>Flats on each floor, and the floor a flat is on (0 the ground; a whole house is on it).</summary>
        public static int PerFloor(Building b) { return b.Layout == HouseLayout.BigBuilding ? BigBuildingRules.PerFloor : 2; }
        public static int Floor(Building b, int flat) { return flat <= 0 ? 0 : (flat - 1) / PerFloor(b); }
        public static bool Ground(Building b, int flat) { return Floor(b, flat) == 0; }

        /// <summary>The household whose home a flat is (flat 0: whoever has the house), or null.</summary>
        public static Household In(Simulation sim, Building b, int flat)
        {
            if (sim.State.Citizens == null) return null;
            foreach (Household x in sim.State.Citizens.Households)
                if (x.HomeId == b.Id && (flat == 0 || x.Flat == flat)) return x;
            return null;
        }

        internal static bool Taken(Simulation sim, Building b, int flat)
        {
            foreach (Household x in sim.State.Citizens.Households)
                if (x.HomeId == b.Id && (flat == 0 || x.Flat == flat) || x.AwayHomeId == b.Id && (flat == 0 || x.AwayFlat == flat)) return true;
            return false;
        }

        /// <summary>Every taken home of the town, for a walk over all its houses (US-343): <see cref="Taken"/>'s answers, asked by <see cref="Key"/>, never walked.</summary>
        public static HashSet<long> AllTaken(Simulation sim)
        {
            var taken = new HashSet<long>();
            foreach (Household x in sim.State.Citizens.Households)
            {
                if (x.HomeId > 0) { taken.Add(Key(x.HomeId, 0)); taken.Add(Key(x.HomeId, x.Flat)); }
                if (x.AwayHomeId > 0) { taken.Add(Key(x.AwayHomeId, 0)); taken.Add(Key(x.AwayHomeId, x.AwayFlat)); }
            }
            return taken;
        }

        private static long Key(long building, int flat) { return building * 32 + flat; }

        /// <summary>Whether somebody lives or lodges in a flat, from <see cref="AllTaken"/>.</summary>
        public static bool IsTaken(Building b, int flat, HashSet<long> taken) { return taken.Contains(Key(b.Id, flat)); }

        /// <summary>The homes of a house nobody lives in or lodges in, from <see cref="AllTaken"/>.</summary>
        public static int Empty(Building b, HashSet<long> taken)
        {
            int n = 0;
            for (int i = 0; i < Homes(b); i++) if (!taken.Contains(Key(b.Id, FlatNumber(b, i)))) n++;
            return n;
        }

        /// <summary>
        /// The lowest-numbered free flat of a house (0 for a whole house that stands empty), or −1: none is free, or the house is being worked on.
        /// A house for sale is nobody's free home: it waits for its buyer (spec 038 §3.5).
        /// With <paramref name="keepOffer"/>, a house offered to a hand keeps one back for him (spec 014 §3.13). <paramref name="taken"/>: <see cref="AllTaken"/>, for a walk over many houses.
        /// </summary>
        public static int FreeFlat(Simulation sim, Building b, bool keepOffer = true, HashSet<long> taken = null)
        {
            if (sim.State.Citizens == null || b.ForSale || UpgradeRules.Underway(sim, b.Id) != null) return -1;
            bool keep = keepOffer && b.Id == sim.State.Citizens.OfferHouseId;
            for (int i = 0; i < Homes(b); i++)
            {
                int flat = FlatNumber(b, i);
                if (taken != null ? taken.Contains(Key(b.Id, flat)) : Taken(sim, b, flat)) continue;
                if (!keep) return flat;
                keep = false;
            }
            return -1;
        }

        /// <summary>An elder or a baby under 2 takes a ground-floor flat first (spec 037 §3.2).</summary>
        public static bool NeedsGround(Simulation sim, Household x)
        {
            foreach (long id in x.Members)
            {
                Citizen c = sim.State.Citizens.Citizen(id);
                if (HouseholdRules.IsElder(sim, c) || CitizenRules.Age(sim, c) < 2) return true;
            }
            return false;
        }

        // ---- rent ----

        /// <summary>A flat's market rent on an acre by its floor: the base × the floor's share × the place × prices, to a whole coin.</summary>
        public static long FloorRent(Simulation sim, int tileId, int floor)
        {
            HomesDef d = Def(sim);
            long rent = Market.MarketRules.Indexed(sim, d.FlatBaseRent);
            if (d.FloorRent[floor] != Fixed.One) rent = Money.MulRate(rent, d.FloorRent[floor]);
            return Money.MulRate(rent, LeaseRules.Place(sim, tileId)) / Money.Coin * Money.Coin;
        }

        /// <summary>A flat's market rent in a house of two floors: 1 and 2 on the ground, 3 and 4 on the first.</summary>
        public static long Rent(Simulation sim, int tileId, int flat) { return FloorRent(sim, tileId, flat <= 2 ? 0 : 1); }

        /// <summary>The market rent of one home in a house: a flat's, or the whole house's.</summary>
        public static long HomeRent(Simulation sim, Building b, int flat)
        {
            return Divided(b) ? FloorRent(sim, b.TileId, Floor(b, flat)) : LeaseRules.MarketRent(sim, b.TileId, b.Pucca);
        }

        // ---- the move out while a home is worked on (§3.3) ----

        /// <summary>The works begin: the house's families, and anyone lodging there, go to an empty home of the same owner, else to relatives.</summary>
        internal static void MoveOut(Simulation sim, long buildingId)
        {
            Building b = sim.State.Land.FindBuilding(buildingId);
            if (b == null || sim.State.Citizens == null) return;
            foreach (Household x in sim.State.Citizens.Households)
            {
                bool lodger = x.AwayHomeId == b.Id;
                if (!lodger && (x.HomeId != b.Id || x.Away)) continue;
                if (lodger) Charge(sim, x);
                Lodge(sim, x, b);
            }
        }

        /// <summary>Where a family would lodge while <paramref name="worked"/> is worked on: the first empty home of the same owner, or null for relatives.</summary>
        public static Building LodgingFor(Simulation sim, Household x, Building worked, out int flat)
        {
            flat = 0;
            foreach (Building h in sim.State.Land.Buildings)
            {
                if (!HouseRules.IsHouse(sim, h) || h.Builders != worked.Builders || h.Id == worked.Id || h.Id == x.HomeId) continue;
                int free = FreeFlat(sim, h);
                if (free < 0) continue;
                flat = free;
                return h;
            }
            return null;
        }

        private static void Lodge(Simulation sim, Household x, Building worked)
        {
            long t = sim.State.Clock.SimTime;
            x.AwayHomeId = 0; // not counted anywhere while the search runs
            Building temp = LodgingFor(sim, x, worked, out int flat);
            x.AwayHomeId = temp?.Id ?? 0;
            x.AwayFlat = flat;
            x.AwaySince = t;
            x.MovedSeason = LeaseRules.Season(sim);
            sim.Emit(new HouseholdMovedOut(t, x.Id, x.AwayHomeId, !worked.Builders));
        }

        /// <summary>
        /// Counts the rent a family away will not be asked for since it was last counted: the lower of the two rents in a home of yours, nothing
        /// with relatives (§3.3).
        /// </summary>
        internal static void Charge(Simulation sim, Household x)
        {
            if (!x.Away) return;
            long t = sim.State.Clock.SimTime;
            if (x.Rent > 0)
            {
                Building temp = x.AwayHomeId > 0 ? sim.State.Land.FindBuilding(x.AwayHomeId) : null;
                long paid = temp == null ? 0 : System.Math.Min(x.Rent, HomeRent(sim, temp, x.AwayFlat));
                x.RentCut += Money.MulRate(x.Rent - paid, Fixed.FromRatio(t - x.AwaySince, sim.Clock.SecondsPerSeason));
            }
            x.AwaySince = t;
        }

        /// <summary>
        /// The works are done: the families come back, the one household taking ground flat 1 or the whole house. After a divide it is never
        /// charged for rooms taken away (ADR 0235): its rent drops to its flat's, for the rest of this season and the lease.
        /// </summary>
        internal static void MoveBack(Simulation sim, Building b, bool divided)
        {
            if (sim.State.Citizens == null) return;
            int i = 0;
            foreach (Household x in sim.State.Citizens.Households)
                if (x.HomeId == b.Id) ComeBack(sim, x, b, FlatNumber(b, i++), divided && Divided(b));
        }

        /// <summary>A family takes its flat when the works are done; with <paramref name="fewerRooms"/> its rent drops to the flat's if it was higher.</summary>
        internal static void ComeBack(Simulation sim, Household x, Building b, int flat, bool fewerRooms)
        {
            long t = sim.State.Clock.SimTime;
            bool away = x.Away;
            if (away)
            {
                Charge(sim, x);
                x.AwayHomeId = -1;
                x.AwayFlat = 0;
                x.AwaySince = 0;
            }
            x.Flat = flat;
            if (fewerRooms)
            {
                long rent = HomeRent(sim, b, flat), season = sim.Clock.SecondsPerSeason;
                if (x.Rent > rent) x.RentCut += Money.MulRate(x.Rent - rent, Fixed.FromRatio(season - t % season, season));
                if (x.LeaseRent > rent) x.LeaseRent = rent;
            }
            if (away) sim.Emit(new HouseholdMovedBack(t, x.Id, b.Id));
        }

        // ---- divide and join (§3.3) ----

        public static BuildQuote DivideQuote(Simulation sim) { return ConstructionRules.Quote(sim, UpgradeDef.Divide, BuildProject.Yours, 1); }

        /// <summary>Why a house can't take this layout, or None.</summary>
        public static RejectReason CanSetLayout(Simulation sim, long buildingId, HouseLayout layout)
        {
            if (!UpgradeRules.On(sim) || Def(sim) == null) return RejectReason.NoTownship;
            Building b = sim.State.Land.FindBuilding(buildingId);
            if (b == null || !HouseRules.IsHouse(sim, b)) return RejectReason.UnknownBuilding;
            if (b.Builders) return RejectReason.NotOwned;
            if (b.Layout == HouseLayout.BigBuilding) return RejectReason.StoreysStay; // it can't be joined, or changed to or from a shop-house (spec 047 §3.3)
            if (layout == HouseLayout.BigBuilding) return RejectReason.NotOffered; // its own command puts it up
            if (!b.Pucca || b.Layout == layout || UpgradeRules.Underway(sim, b.Id) != null) return RejectReason.NotOffered;
            if (layout == HouseLayout.ShopHouse && !ShopHouseRules.RoadFront(sim, b.TileId)) return RejectReason.NotRoadFront;
            if (b.Layout == HouseLayout.ShopHouse && (b.ShopOffered || ShopHouseRules.IsLet(b) || ShopHouseRules.ShopOf(sim, b) != null)) return RejectReason.ShopThere;
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[b.TileId].ParcelId];
            if (p.Locked) return p.LockReason;
            if (layout != HouseLayout.ShopHouse && LandUseRules.On(sim) && LandUseRules.UseOf(sim, p.Id) == Zone.Commercial) return RejectReason.WrongUse; // as a new home there (spec 037 §3.5)
            int households = 0;
            foreach (Household x in sim.State.Citizens.Households) if (x.HomeId == b.Id) households++;
            return households > 1 ? RejectReason.HouseOccupied : RejectReason.None;
        }

        internal static CommandResult SetLayout(Simulation sim, long buildingId, HouseLayout layout)
        {
            RejectReason r = CanSetLayout(sim, buildingId, layout);
            if (r != RejectReason.None) return CommandResult.Reject(r);
            Building b = sim.State.Land.FindBuilding(buildingId);
            BuildQuote q = DivideQuote(sim);
            long cost = q.Total;
            if (!sim.State.Ledger.CanAfford(cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            long t = sim.State.Clock.SimTime;
            sim.State.Ledger.Post(t, sim.Period, "ledger.convertHouse", "house:" + b.Id, new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));
            b.Cost += cost;
            ConstructionRules.Start(sim, UpgradeDef.Divide, BuildProject.Yours, b.TileId, 1, -1, q, cost, b.Id, layout);
            return CommandResult.Ok;
        }
    }
}
