using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Town
{
    /// <summary>Shop-houses (spec 037 §3.5, US-324, ADR 0289): a shop below and two flats above on an acre that fronts a road, your shop or a let one.</summary>
    public static class ShopHouseRules
    {
        private static HomesDef Def(Simulation sim) { return FlatRules.Def(sim); }

        /// <summary>One of the acre's four sides is a road, a highway, a laid lane or the village centre's street.</summary>
        public static bool RoadFront(Simulation sim, int tileId)
        {
            MapDef map = sim.Config.Game.Map;
            int x = map.X(tileId), y = map.Y(tileId);
            for (int i = 0; i < 4; i++)
            {
                int n = map.TileAt(x + (i == 1 ? -1 : i == 2 ? 1 : 0), y + (i == 0 ? -1 : i == 3 ? 1 : 0));
                if (n < 0) continue;
                Terrain t = sim.State.Land.Tiles[n].Terrain;
                if (t == Terrain.Road || t == Terrain.Highway || t == Terrain.Village || t == Terrain.Lane && LaneRules.BuiltLane(sim, n)) return true;
            }
            return false;
        }

        /// <summary>Your shop in this house, building or open, or null.</summary>
        public static Business.Business ShopOf(Simulation sim, Building b)
        {
            return sim.State.Businesses?.Businesses.Find(x => x.House == b.Id && x.Status != Business.BusinessStatus.Closed);
        }

        public static bool IsLet(Building b) { return b.ShopRent > 0; }

        /// <summary>A let shop's rent a season on the acre: the base × the place × prices, to a whole coin.</summary>
        public static long MarketRent(Simulation sim, int tileId)
        {
            return Money.MulRate(MarketRules.Indexed(sim, Def(sim).ShopRent), LeaseRules.Place(sim, tileId)) / Money.Coin * Money.Coin;
        }

        /// <summary>The rent at a renewal with the raise the cap allows, never below what the market asks if that is lower.</summary>
        public static long Allowed(Simulation sim, Building b)
        {
            long market = MarketRent(sim, b.TileId);
            long cap = b.ShopRent + Money.MulRate(b.ShopRent, PolicyRules.RentCap(sim, sim.Config.Game.Population.MaxRise)) / Money.Coin * Money.Coin;
            return System.Math.Min(market, cap);
        }

        /// <summary>Whether a shop-house of yours can take a shop of this kind now.</summary>
        public static RejectReason CanHaveShop(Simulation sim, long buildingId, BusinessTypeDef t)
        {
            Building b = sim.State.Land?.Buildings.Find(x => x.Id == buildingId);
            if (b == null || Def(sim) == null) return RejectReason.UnknownBuilding;
            if (t.Kind != ShopKind.Veg && t.Kind != ShopKind.Chai && t.Kind != ShopKind.Sweets && t.Kind != ShopKind.Grocery && !Business.BazaarRules.Is(t.Kind) || !t.IsShop) return RejectReason.InvalidArgument;
            if (b.Builders || b.ForSale) return RejectReason.NotOwned;
            if (!b.Pucca || b.Layout != HouseLayout.ShopHouse || UpgradeRules.Underway(sim, b.Id) != null) return RejectReason.NotOffered;
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[b.TileId].ParcelId];
            if (p.Locked) return p.LockReason;
            if (b.ShopOffered || IsLet(b)) return RejectReason.ShopThere;
            return ShopOf(sim, b) != null ? RejectReason.NoRoom : RejectReason.None;
        }

        internal static CommandResult Let(Simulation sim, long buildingId)
        {
            Building b = sim.State.Land?.Buildings.Find(x => x.Id == buildingId);
            if (b == null || b.Builders || !b.Pucca || b.Layout != HouseLayout.ShopHouse) return CommandResult.Reject(RejectReason.UnknownBuilding);
            if (b.ShopOffered || IsLet(b) || ShopOf(sim, b) != null) return CommandResult.Reject(RejectReason.ShopThere);
            if (UpgradeRules.Underway(sim, b.Id) != null) return CommandResult.Reject(RejectReason.NotOffered); // being made into something else
            b.ShopOffered = true;
            return CommandResult.Ok;
        }

        internal static CommandResult End(Simulation sim, long buildingId)
        {
            Building b = sim.State.Land?.Buildings.Find(x => x.Id == buildingId);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBuilding);
            if (IsLet(b)) b.ShopEnding = true; // at its close
            else if (b.ShopOffered) b.ShopOffered = false;
            else return CommandResult.Reject(RejectReason.NoLease);
            return CommandResult.Ok;
        }

        internal static CommandResult Renew(Simulation sim, long buildingId, LeaseChoice choice)
        {
            Building b = sim.State.Land?.Buildings.Find(x => x.Id == buildingId);
            if (b == null || !IsLet(b)) return CommandResult.Reject(RejectReason.NoLease);
            if (!InLastSeason(sim, b)) return CommandResult.Reject(RejectReason.LeaseNotDue);
            if (choice != LeaseChoice.Market && choice != LeaseChoice.Keep) return CommandResult.Reject(RejectReason.InvalidArgument);
            b.ShopRenewal = (int)choice;
            return CommandResult.Ok;
        }

        public static bool InLastSeason(Simulation sim, Building b) { return IsLet(b) && LeaseRules.Season(sim) - b.ShopLeaseStart >= sim.Config.Game.Population.LeaseSeasons - 1; }

        /// <summary>At the close, with the homes' rents: the season's shop rent, the lease's end or renewal, and a tenant for an offered shop.</summary>
        internal static void Close(Simulation sim)
        {
            HomesDef d = Def(sim);
            if (d == null) return;
            long t = sim.State.Clock.SimTime, season = LeaseRules.Season(sim);
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (IsLet(b))
                {
                    long rent = System.Math.Max(0, b.ShopRent - b.ShopRepair);
                    b.ShopRepair = 0;
                    if (rent > 0)
                    {
                        sim.State.Ledger.Post(t, sim.Period, "ledger.shopRent", "house:" + b.Id, new Posting(Account.Cash, rent), new Posting(Account.RentReceived, -rent));
                        sim.Emit(new ShopRentPaid(t, b.Id, rent));
                    }
                    if (b.ShopEnding)
                    {
                        sim.Emit(new ShopLeaseEnded(t, b.Id, b.ShopTrade, b.ShopRent));
                        b.ShopRent = b.ShopLeaseStart = 0;
                        b.ShopTrade = b.ShopRenewal = 0;
                        b.ShopOffered = b.ShopEnding = false;
                    }
                    else if (season - b.ShopLeaseStart >= sim.Config.Game.Population.LeaseSeasons)
                    {
                        b.ShopRent = (LeaseChoice)b.ShopRenewal == LeaseChoice.Keep ? System.Math.Min(b.ShopRent, MarketRent(sim, b.TileId)) : Allowed(sim, b);
                        b.ShopLeaseStart = season;
                        b.ShopRenewal = 0;
                    }
                }
                else if (b.ShopOffered && b.Layout == HouseLayout.ShopHouse)
                {
                    ulong roll = Rng.Next(sim.State.Seed, RngStream.ShopTenants, (ulong)b.Id, (ulong)season);
                    if (Fixed.FromRaw((long)(roll >> 32)) >= d.ShopTenantChance) continue;
                    b.ShopOffered = false;
                    b.ShopRent = MarketRent(sim, b.TileId);
                    b.ShopTrade = (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.ShopTenants, (ulong)b.Id, (ulong)season + 1_000_000UL), (ulong)d.ShopTrades.Count);
                    b.ShopLeaseStart = season;
                    sim.Emit(new ShopLet(t, b.Id, b.ShopTrade, b.ShopRent));
                }
            }
        }

        /// <summary>A flood reaches the ground floor (spec 037 §3.5): a let shop's repair, half a season's rent at full strength, comes off the next rent.</summary>
        internal static void Flooded(Simulation sim, Fixed factor, Fixed share)
        {
            foreach (Building b in sim.State.Land.Buildings)
                if (IsLet(b) && FloodRules.OnPlain(sim, b.TileId)) b.ShopRepair = System.Math.Min(b.ShopRent, b.ShopRepair + Money.MulRate(b.ShopRent, share * factor));
        }

        /// <summary>The jobs your let shops give (spec 036 §3.7).</summary>
        public static int Jobs(Simulation sim)
        {
            if (Def(sim) == null || sim.State.Land == null) return 0;
            int n = 0;
            foreach (Building b in sim.State.Land.Buildings) if (IsLet(b)) n += Def(sim).ShopJobs;
            return n;
        }
    }
}
