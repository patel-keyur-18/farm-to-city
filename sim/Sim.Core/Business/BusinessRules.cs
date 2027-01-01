using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Scheduling;

namespace Sim.Core.Business
{
    /// <summary>
    /// Businesses (spec 016): where one may stand, founding, the worker, the mill's hour (the area's grinding, then your own wheat,
    /// then the market's), its sales, and its season close. Every coin amount is a year-0 price × the index when charged.
    /// </summary>
    public static class BusinessRules
    {
        public const string Job = "business.build";
        private const long Hour = 3600, Day = 86_400;

        public static BusinessDefs Defs(Simulation sim) { return sim.Config.Game.Businesses; }

        public static BusinessTypeDef TypeOf(Simulation sim, Business b) { return Defs(sim).Types[b.Type]; }

        /// <summary>Save schema 31: what a kirana or a restaurant stocked as rice becomes Rice (spec 038 §3.2). True when anything moved.</summary>
        internal static bool RenameRice(GameState state, SimConfig config)
        {
            if (state.Businesses == null || config.Game?.Businesses == null) return false;
            int from = config.Game.Market.IndexOf("rice"), to = config.Game.Market.IndexOf("rice_milled");
            if (from < 0 || to < 0) return false;
            bool any = false;
            foreach (Business b in state.Businesses.Businesses)
            {
                BusinessTypeDef t = config.Game.Businesses.Types[b.Type];
                if (t.Kind != ShopKind.Grocery && !t.IsMeals) continue;
                any = true;
                Move(b.Stock, from, to);
                Move(b.StockCost, from, to);
                Move(b.PutOut, from, to);
                Move(b.FromYouToday, from, to);
                Move(b.BoughtToday, from, to);
                Move(b.CapGrams, from, to);
                if (b.CapShare != null) { b.CapShare[to] = b.CapShare[from]; b.CapShare[from] = 100; }
                foreach (long[] day in b.BoughtDays) Move(day, from, to);
            }
            return any;
        }

        private static void Move(long[] byGood, int from, int to)
        {
            if (byGood == null) return;
            byGood[to] += byGood[from];
            byGood[from] = 0;
        }

        public static bool Unlocked(Simulation sim, BusinessTypeDef t) { return sim.State.Era != null && sim.State.Era.Current >= t.Era; }

        /// <summary>The business on a tile (being built or open), or null.</summary>
        public static Business On(Simulation sim, int tileId) { return sim.State.Businesses?.On(tileId); }

        /// <summary>
        /// Where a business may stand (§3.3): an acre you own with nothing growing, no house, one business an acre; a small shop (<paramref name="type"/>) also beside another
        /// small shop that stands alone (ADR 0387).
        /// </summary>
        public static RejectReason Place(Simulation sim, int tileId, BusinessTypeDef type = null)
        {
            if (sim.State.Businesses == null || tileId < 0 || tileId >= sim.State.Land.Tiles.Count) return RejectReason.UnknownTile;
            Tile tile = sim.State.Land.Tiles[tileId];
            Parcel parcel = sim.State.Land.Parcels[tile.ParcelId];
            bool plot = Town.LandUseRules.On(sim) && tile.Terrain == Terrain.Estate; // an estate plot, bought or leased from the district (spec 036 §3.5)
            if (!parcel.Owned && !(plot && parcel.EstateLease == (int)LeaseStatus.Active)) return RejectReason.NotOwned; // not on a lease you are giving up
            if (parcel.Locked) return parcel.LockReason; // a listed acre is locked (spec 024 §3.4)
            if (tile.Terrain != Terrain.Farm && !(plot && sim.Config.Game.Map.Parcels[parcel.Id].Estate)) return RejectReason.TerrainNotAllowed;
            if (sim.State.Farm.CropOn(tileId) != null || HouseRules.HousesOn(sim, tileId) > 0 || Livestock.LivestockRules.SecondShedTile(sim) == tileId
                || Farm.OrchardRules.Of(sim, tileId) != null)
                return RejectReason.TileOccupied;
            return On(sim, tileId) == null || type != null && ShopRules.RoomBeside(sim, type, tileId) ? RejectReason.None : RejectReason.NoRoom;
        }

        /// <summary>
        /// The second acre of a business that covers two (spec 050 G8): the free acre beside <paramref name="tileId"/> on the same plot, or −1. A plot has one use, and the estate's
        /// long plots are two acres, so both are ready together.
        /// </summary>
        public static int Beside(Simulation sim, int tileId)
        {
            MapDef map = sim.Config.Game.Map;
            foreach (int t in map.Parcels[sim.State.Land.Tiles[tileId].ParcelId].Tiles)
                if (System.Math.Abs(map.X(t) - map.X(tileId)) + System.Math.Abs(map.Y(t) - map.Y(tileId)) == 1 && Place(sim, t) == RejectReason.None) return t;
            return -1;
        }

        /// <summary>The building and equipment at today's prices; on a pitch, a shop's pitch building (spec 017 §3.1).</summary>
        public static long Cost(Simulation sim, BusinessTypeDef t, int pitch = -1, int size = 0) { return t.Crew != null ? MarketRules.Indexed(sim, t.Crew.Sizes[size].BuildingValue) + MarketRules.Indexed(sim, t.Crew.Sizes[size].EquipmentValue) : ShopRules.BuildingCost(sim, t, pitch) + MarketRules.Indexed(sim, t.EquipmentValue); }

        public static long Wage(Simulation sim, BusinessTypeDef t) { return MarketRules.Indexed(sim, t.Wage); }

        /// <summary>The area's grain a day (§3.5b): (catchment + your town) × the grain a person brings × days of life a real day, grams.</summary>
        public static long AreaGramsPerDay(Simulation sim)
        {
            BusinessDefs d = Defs(sim);
            int people = d.CatchmentPeople + (sim.State.Citizens?.Population ?? 0);
            return (d.GrainPerPersonPerRealDay * sim.Config.Game.Population.RealDaysPerGameDay * Fixed.FromInt(people) * Fixed.FromInt(1000)).RoundToLong();
        }

        /// <summary>The area's grain that comes to your mill this hour of its usual day (spec 017 §3.6): its share against the chakki's.</summary>
        public static long AreaGramsThisHour(Simulation sim, Business b)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            return ShopRules.MillShare(sim, b).MulRatio(AreaGramsPerDay(sim) / (t.CloseHour - t.OpenHour), 1).FloorToLong();
        }

        /// <summary>The acre the plan reckons a new mill's distance from (spec 017 §3.6, ADR 0091 §3): the nearest it may stand on to the middle of your land.</summary>
        public static int PlanTile(Simulation sim, bool byRoad = false)
        {
            int best = -1, metres = int.MaxValue;
            Fixed road = Fixed.Zero;
            if (sim.Config.Game.Shops == null) return -1;
            int centre = ShopRules.LandCentre(sim);
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (t.Terrain != Terrain.Farm || !sim.State.Land.Parcels[t.ParcelId].Owned || Place(sim, t.Id) != RejectReason.None) continue;
                int m = ShopRules.Between(sim, centre, t.Id);
                Fixed f = byRoad ? HaulageRules.RouteFactor(sim, t.Id) : Fixed.Zero; // a kiln: the best road first (spec 039 §3.4)
                if (best < 0 || f < road || (f == road && m < metres)) { road = f; metres = m; best = t.Id; }
            }
            return best;
        }

        /// <summary>The plan's season, line by line (§3.3), for the plan screen and its *Why?*s.</summary>
        public sealed class Projection
        {
            public long AreaGrams, OwnGrams, Carried, Fees, Sales, Wheat, Dung, Vet, Power, Light, Repairs, Depreciation, Wage, Rent, Haulage, Interest, Loan, Revenue, Costs, Profit, Cost, CashNeeded;

            /// <summary>The costs a season with no work still brings (the kiln's Monsoon: wage, repairs, wear and interest, US-243), or 0.</summary>
            public long Off;
        }

        /// <summary>
        /// The season ahead as planned (§3.3): the area's fees and your wheat's margin at today's prices, against the wage (or none when you
        /// run it), power, repairs and depreciation; a season's running cash is the wage or, run by you, the power and repairs.
        /// </summary>
        public static BusinessPlan Project(Simulation sim, BusinessTypeDef t, bool runYourself, long ownPerDay, Fixed fee, long loan = 0, int pitch = -1, int tile = -1, int size = 0)
        {
            return ToPlan(sim, Projected(sim, t, runYourself, ownPerDay, fee, loan, null, pitch, tile, size));
        }

        private static BusinessPlan ToPlan(Simulation sim, Projection p)
        {
            return new BusinessPlan
            {
                Revenue = p.Revenue, Costs = p.Costs, Profit = p.Profit, CashNeeded = p.CashNeeded, MadeAt = sim.State.Clock.SimTime, AreaGrams = p.AreaGrams, OwnGrams = p.OwnGrams,
                Fees = p.Fees, Sales = p.Sales, Input = p.Wheat, Power = p.Power, Repairs = p.Repairs, Depreciation = p.Depreciation, Wage = p.Wage, Interest = p.Interest,
            };
        }

        /// <param name="loan">A business loan taken (§3.8): its first season's interest is a cost, and it pays for that much of the cash needed.</param>
        /// <param name="pitch">A shop's pitch in the square (spec 017 §3.4), or −1 on <paramref name="tile"/> (−1: the plan's acre).</param>
        public static Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long ownPerDay, Fixed fee, long loan = 0, long[] mix = null, int pitch = -1, int tile = -1, int size = 0)
        {
            // An industrial business (spec 036 §3.4) pays its plot's rent and its haulage (spec 039 §3.4): the plan counts both, as the books will.
            bool industrial = t.IsMillTrade || t.IsPlant || t.IsFirm || t.IsTruck || t.IsKiln;
            int picked = tile;
            if (industrial && tile < 0) tile = Town.LandUseRules.PlanPlot(sim); // before a plot is picked: an estate plot and its road, once the estate is open
            Projection p = ByKind(sim, t, runYourself, ownPerDay, fee, loan, mix, pitch, tile, size);
            long light = LightRules.PerHour(sim, t, tile) * LightRules.DarkHours(t, t.OpenHour, t.CloseHour) * sim.Clock.DaysPerSeason; // spec 049 §3.10: at its usual hours
            p.Light = light;
            p.Costs += light;
            p.Profit -= light;
            if (industrial)
            {
                p.Rent = Town.LandUseRules.PlanRent(sim, picked);
                int site = tile >= 0 ? tile : PlanTile(sim, true); // no estate yet: your free acre with the best road
                long grams = t.IsPlant ? p.Carried : t.IsMillTrade ? p.OwnGrams : t.IsKiln ? p.OwnGrams * (HaulageRules.Def(sim)?.BrickGrams ?? 0)
                    : t.IsFirm && HaulageRules.On(sim) ? (p.OwnGrams + p.AreaGrams) * Money.QuantityFor(HaulageRules.Def(sim).PerMasonDay, HaulageRules.Def(sim).RatePerKg, 1000) : 0;
                p.Haulage = site < 0 ? 0 : HaulageRules.HiredCost(sim, site, grams);
                p.Costs += p.Rent + p.Haulage;
                p.Profit -= p.Rent + p.Haulage;
                if (p.Off > 0) p.Off += p.Rent; // the kiln's Monsoon still pays its rent; nothing fired, nothing carried
            }
            return p;
        }

        private static Projection ByKind(Simulation sim, BusinessTypeDef t, bool runYourself, long ownPerDay, Fixed fee, long loan, long[] mix, int pitch, int tile, int size)
        {
            if (tile < 0 && pitch < 0 && t.IsShop) pitch = 0; // a shop's plan reckons on a pitch in the square
            if (tile < 0 && pitch < 0) tile = PlanTile(sim);
            if (t.IsShop) return ShopRules.Projected(sim, t, runYourself, loan, pitch, tile);
            if (t.IsKiln) return KilnRules.Projected(sim, t, runYourself, loan);
            if (t.IsHardware) return HardwareRules.Projected(sim, t, runYourself, loan);
            if (t.IsMillTrade) return MillTradeRules.Projected(sim, t, runYourself, loan, size);
            if (t.IsPlant) return PlantRules.Projected(sim, t, runYourself, loan, size);
            if (t.IsDairyFarm) return DairyFarmRules.Projected(sim, t, runYourself, loan, size);
            if (t.IsClinic) return PrivateClinicRules.Projected(sim, t, loan);
            if (t.IsMall) return MallRules.Projected(sim, t, loan, size);
            if (t.IsHotel) return HotelRules.Projected(sim, t, runYourself, loan, size);
            if (t.IsIt) return ItFirmRules.Projected(sim, t, runYourself, loan, size);
            if (t.IsExport) return ExportRules.Projected(sim, t, runYourself, loan);
            if (t.IsFirm) return FirmRules.Projected(sim, t, runYourself, loan, size);
            if (t.IsTruck) return TruckRules.Projected(sim, t, runYourself, loan, size, tile);
            if (t.IsTuition) return TuitionRules.Projected(sim, t, runYourself, loan, tile);
            if (t.IsBus) return BusRules.Projected(sim, t, loan, size);
            if (t.ByRecipe) return ProjectedByRecipe(sim, t, runYourself, loan, mix ?? DefaultMix(sim, t), ownPerDay);
            int days = sim.Clock.DaysPerSeason;
            Fixed index = sim.State.Market.PriceIndex;
            Fixed share = ShopRules.MillShare(sim, fee, 1, sim.Config.Game.Shops?.StartStars ?? Fixed.One, tile); // the area's share against the chakki (spec 017 §3.6)
            long day = t.GramsPerHour * (t.CloseHour - t.OpenHour), areaDay = System.Math.Min(share.MulRatio(AreaGramsPerDay(sim), 1).FloorToLong(), day);
            long area = areaDay * days;
            long own = System.Math.Min(ownPerDay, day - areaDay) * days; // your wheat fills what the area leaves (§3.5)
            long fees = Money.Value(area, fee * index, 1000);
            long wheat = MarketRules.Value(sim, t.Input, own, MarketRules.Floor(sim, t.Input));
            long sales = 0;
            foreach (BusinessOutput o in t.Outputs)
                sales += MarketRules.Value(sim, o.Good, (o.Yield * Fixed.FromInt(own)).RoundToLong(), MarketRules.Floor(sim, o.Good));
            long power = Money.Value(area + own, t.PowerPerKg * index * Town.SolarRules.Rate(sim), 1000);
            long repairs = Money.MulRate(MarketRules.Indexed(sim, t.EquipmentValue), t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, t.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, t.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = runYourself ? 0 : Wage(sim, t);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(Defs(sim).LenderId)], sim.State.Credit.Score));
            long revenue = fees + sales, costs = wheat + power + repairs + depreciation + wage + interest;
            return new Projection
            {
                AreaGrams = area, OwnGrams = own, Fees = fees, Sales = sales, Wheat = wheat, Power = power, Repairs = repairs, Depreciation = depreciation, Wage = wage,
                Interest = interest, Loan = loan, Revenue = revenue, Costs = costs, Profit = revenue - costs, Cost = Cost(sim, t),
                CashNeeded = Cost(sim, t) + (runYourself ? power + repairs : wage),
            };
        }

        /// <summary>
        /// A recipe type's season ahead (§3.9c): the day's mix sold to the shops (and the trader for what keeps), its inputs at what
        /// they'd cost (<see cref="InputPrice"/>) less what it makes itself, with the supplies; fuel; against the wage, repairs and wear.
        /// </summary>
        private static Projection ProjectedByRecipe(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, long[] mix, long milkPerDay)
        {
            int days = sim.Clock.DaysPerSeason;
            Fixed index = sim.State.Market.PriceIndex;
            var made = new long[mix.Length];
            long milkCost = 0;
            if (t.TakesMilk) made = DairyDay(sim, t, mix, milkPerDay, UsualDay(t), true, out milkCost); // made as far as the milk goes
            else
            {
                foreach (int p in t.Products) made[p] += mix[p];
                foreach (RecipeDef r in t.Recipes) // a product made into another (pav into rusk) is made as well
                    if (First(t, r.Output) == r)
                        foreach (KeyValuePair<int, long> kv in r.Inputs)
                            if (t.Makes(kv.Key)) made[kv.Key] += Need(kv.Value, mix[r.Output], r.OutputGrams);
            }
            long sales = 0, inputs = milkCost * days, fuel = 0, total = 0;
            foreach (int p in t.Products)
            {
                long sold = System.Math.Min(t.TakesMilk ? made[p] : mix[p], ShopGramsPerDay(sim, t, p) + sim.Config.Game.Market.Region.TraderBuyPerDay(p));
                sales += MarketRules.Value(sim, p, sold * days, MarketRules.Floor(sim, p));
                RecipeDef r = First(t, p);
                foreach (KeyValuePair<int, long> kv in r.Inputs)
                    if (!t.Makes(kv.Key) && !t.TakesMilk) inputs += MarketRules.Value(sim, kv.Key, Need(kv.Value, made[p], r.OutputGrams) * days, InputPrice(sim, kv.Key));
                fuel += Money.Value(made[p] * days, r.Fuel * index, r.OutputGrams);
                inputs += Money.Value(made[p] * days, r.Supplies * index, r.OutputGrams); // supplies go into the goods' cost, as in its books
                total += made[p] * days;
            }
            long repairs = Money.MulRate(MarketRules.Indexed(sim, t.EquipmentValue), t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, t.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, t.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = runYourself ? 0 : Wage(sim, t);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = inputs + fuel + repairs + depreciation + wage + interest;
            // Working capital: a day's inputs and fuel, bought before the next 6:00 round pays for them (§3.8, owner 2026-10-28).
            long aDay = (inputs + fuel + days - 1) / days;
            return new Projection
            {
                OwnGrams = total, Sales = sales, Wheat = inputs, Power = fuel, Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan,
                Revenue = sales, Costs = costs, Profit = sales - costs, Cost = Cost(sim, t), CashNeeded = Cost(sim, t) + (runYourself ? fuel + repairs : wage) + aDay,
            };
        }

        /// <summary>
        /// What a recipe's input costs a kg (§3.9c): the trader's price when a business of yours makes it (your mill's atta, your dairy's
        /// paneer), else the market's import price.
        /// </summary>
        public static Fixed InputPrice(Simulation sim, int good)
        {
            int kind = MilkKind(sim, good);
            if (kind >= 0) return Livestock.LivestockRules.MilkPrice(sim, kind); // your milk, at the co-op's price
            if (sim.State.Businesses != null)
                foreach (Business b in sim.State.Businesses.Businesses)
                {
                    if (b.Status == BusinessStatus.Closed) continue;
                    foreach (BusinessOutput o in TypeOf(sim, b).Outputs) if (o.Good == good) return MarketRules.Floor(sim, good);
                    if (TypeOf(sim, b).Makes(good)) return MarketRules.Floor(sim, good); // your dairy's paneer for your sweet shop (spec 017 §3.1)
                }
            return MarketRules.Ceiling(sim, good);
        }

        /// <summary>The import price a business pays for an input: the market's, and a supplier strike's rise while one runs (spec 027 §3.2).</summary>
        public static Fixed ImportPrice(Simulation sim, Business b, int good) { return MarketRules.Ceiling(sim, good) * Town.EventRules.CostFactor(sim, Town.EventEffect.Inputs, b.Id); }

        /// <summary>The livestock kind whose milk <paramref name="good"/> is, or −1.</summary>
        public static int MilkKind(Simulation sim, int good)
        {
            var kinds = sim.Config.Game.Livestock?.Animals;
            if (kinds == null) return -1;
            for (int k = 0; k < kinds.Count; k++) if (sim.Config.Game.Market.IndexOf("milk_" + kinds[k].Id) == good) return k;
            return -1;
        }

        /// <summary>The milk neighbours sell the dairy (§3.9b): the village's dearest, buffalo milk.</summary>
        public static int NeighbourMilkKind(Simulation sim)
        {
            var kinds = sim.Config.Game.Livestock.Animals;
            int best = 0;
            for (int k = 1; k < kinds.Count; k++) if (Livestock.LivestockRules.MilkPrice(sim, k) > Livestock.LivestockRules.MilkPrice(sim, best)) best = k;
            return best;
        }

        /// <summary>The good the neighbours sell (buffalo milk).</summary>
        public static int NeighbourMilkGood(Simulation sim) { return sim.Config.Game.Market.IndexOf("milk_" + sim.Config.Game.Livestock.Animals[NeighbourMilkKind(sim)].Id); }

        /// <summary>A litre of neighbours' milk: the co-op's price that morning and the dairy's premium (§3.9b).</summary>
        public static Fixed NeighbourMilkPrice(Simulation sim, BusinessTypeDef t)
        {
            return Livestock.LivestockRules.MilkPrice(sim, NeighbourMilkKind(sim)) + t.NeighbourMilkPremium * sim.State.Market.PriceIndex;
        }

        /// <summary>The herd's milk a real day by kind (ml), less what the household drinks (the dearest milk first): the plan's estimate.</summary>
        public static long[] HerdMilk(Simulation sim)
        {
            var kinds = sim.Config.Game.Livestock?.Animals;
            var ml = new long[kinds?.Count ?? 0];
            if (kinds == null || sim.State.Livestock == null) return ml;
            Time.Season season = Time.Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock);
            foreach (Livestock.Animal a in sim.State.Livestock.Animals)
                ml[a.Kind] += (Livestock.LivestockRules.BaseMilkMl(sim, a, season) * a.Health).RoundToLong();
            long home = (Livestock.LivestockRules.PerGameDay(sim, Livestock.LivestockRules.Defs(sim).Livestock.HouseholdLitresPerDay) * Fixed.FromInt(1000)).RoundToLong();
            var order = new List<int>();
            for (int k = 0; k < kinds.Count; k++) order.Add(k);
            order.Sort((x, y) => { int c = Livestock.LivestockRules.MilkPrice(sim, y).CompareTo(Livestock.LivestockRules.MilkPrice(sim, x)); return c != 0 ? c : x.CompareTo(y); });
            foreach (int k in order)
            {
                long q = System.Math.Min(home, ml[k]);
                ml[k] -= q;
                home -= q;
            }
            return ml;
        }

        /// <summary>The milk the day's mix needs (ml), by each product's first recipe.</summary>
        public static long MilkFor(BusinessTypeDef t, long[] mix)
        {
            long n = 0;
            foreach (int p in t.Products)
            {
                RecipeDef r = First(t, p);
                foreach (KeyValuePair<int, long> kv in r.Inputs) if (!t.Makes(kv.Key)) n += Need(kv.Value, mix[p], r.OutputGrams);
            }
            return n;
        }

        /// <summary>A new business's own input a day: the dairy takes the milk its starting mix needs; the mill its type's wheat a day.</summary>
        public static long DefaultOwnPerDay(Simulation sim, BusinessTypeDef t, int tile = -1)
        {
            if (t.Kind == ShopKind.Chai) return ShopRules.DefaultMilk(sim, t, tile < 0 ? sim.Config.Game.Shops.SquareTile : tile); // the tea stall: its cups' milk (spec 017 §3.1)
            return t.TakesMilk ? MilkFor(t, DefaultMix(sim, t)) : t.OwnPerDay;
        }

        /// <summary>
        /// A day at the dairy as the plan sees it (§3.9b, §3.9c): the milk in at 6:00 (your herd's up to the day's amount, then
        /// neighbours' if allowed), each recipe in order toward the mix within the day's rate. Returns what's made; the milk's cost.
        /// </summary>
        private static long[] DairyDay(Simulation sim, BusinessTypeDef t, long[] mix, long perDay, long capacity, bool neighbours, out long milkCost)
        {
            var kinds = sim.Config.Game.Livestock.Animals;
            var stock = new long[mix.Length];
            long room = System.Math.Min(perDay, capacity); // no more than can be worked that day (ADR 0376)
            long[] herd = HerdMilk(sim);
            milkCost = 0;
            for (int k = 0; k < kinds.Count && room > 0; k++)
            {
                if (kinds[k].Draught) continue; // a bullock gives no milk
                long q = System.Math.Min(room, herd[k]);
                stock[sim.Config.Game.Market.IndexOf("milk_" + kinds[k].Id)] += q;
                milkCost += Money.Value(q, Livestock.LivestockRules.MilkPrice(sim, k), 1000);
                room -= q;
            }
            if (neighbours && room > 0)
            {
                stock[sim.Config.Game.Market.IndexOf("milk_" + kinds[NeighbourMilkKind(sim)].Id)] += room;
                milkCost += Money.Value(room, NeighbourMilkPrice(sim, t), 1000);
            }
            var made = new long[mix.Length];
            foreach (RecipeDef r in t.Recipes)
            {
                long q = System.Math.Min(mix[r.Output] - made[r.Output], (long)((System.Numerics.BigInteger)capacity * r.OutputGrams / r.InputGrams));
                foreach (KeyValuePair<int, long> kv in r.Inputs) q = System.Math.Min(q, (long)((System.Numerics.BigInteger)stock[kv.Key] * r.OutputGrams / kv.Value));
                if (q <= 0) continue;
                made[r.Output] += q;
                foreach (KeyValuePair<int, long> kv in r.Inputs) stock[kv.Key] -= Need(kv.Value, q, r.OutputGrams);
                capacity -= RecipeInputs(r, q);
            }
            return made;
        }

        /// <summary>What a worker of usual skill works in the type's usual day, in grams or millilitres of its inputs: the plan's day.</summary>
        public static long UsualDay(BusinessTypeDef t) { return t.GramsPerHour * (t.CloseHour - t.OpenHour); }

        /// <summary>What the dairy can work in a day as it stands: its worker's rate over its hours, and the night shift's over the night's. A manager's mis-set day is not counted here (<see cref="MilkADay"/> takes less that day).</summary>
        public static long DayWork(Simulation sim, Business b) { return DayWork(sim, b, b.CloseHour - b.OpenHour); }

        /// <summary>The same in a day of <paramref name="hours"/>.</summary>
        internal static long DayWork(Simulation sim, Business b, int hours)
        {
            Worker night = NightRules.Active(sim, b) ? NightRules.Of(sim, b) : null;
            return Rate(sim, b, null) * hours + (night == null ? 0 : Rate(sim, b, night) * NightRules.Hours(sim));
        }

        /// <summary>The milk a business takes a day, millilitres: what you set, and at a dairy never more than it can work that day, so none is bought to go sour (ADR 0376): on a day its manager got wrong, half (ADR 0378). A tea stall's is what you set.</summary>
        public static long MilkADay(Simulation sim, Business b) { return TypeOf(sim, b).IsShop ? b.OwnPerDay : System.Math.Min(b.OwnPerDay, ManagerRules.Scale(sim, b, DayWork(sim, b))); }

        /// <summary>What a dairy makes of its mix in a day with the milk it takes: its recipes in order, as far as its worker's time goes.</summary>
        public static long[] MakesADay(Simulation sim, Business b) { return DairyDay(sim, TypeOf(sim, b), b.Mix, b.OwnPerDay, DayWork(sim, b), b.BuyFromMarket, out long _); }

        /// <summary>The goods a recipe type buys in (atta for the bakery), in recipe order, each once.</summary>
        public static List<int> BoughtInputs(BusinessTypeDef t)
        {
            var list = new List<int>();
            foreach (RecipeDef r in t.Recipes)
                foreach (KeyValuePair<int, long> kv in r.Inputs)
                    if (!t.Makes(kv.Key) && !list.Contains(kv.Key)) list.Add(kv.Key);
            return list;
        }

        /// <summary>A product's first recipe (the preferred one), or null.</summary>
        public static RecipeDef First(BusinessTypeDef t, int product)
        {
            foreach (RecipeDef r in t.Recipes) if (r.Output == product) return r;
            return null;
        }

        /// <summary>Grams of an input for <paramref name="made"/> grams of output, rounded up.</summary>
        private static long Need(long perBatch, long made, long outputGrams) { return (long)((System.Numerics.BigInteger)perBatch * made + outputGrams - 1) / outputGrams; }

        /// <summary>The people the village shops serve (§3.9c): the area's and your town's.</summary>
        public static int AreaPeople(Simulation sim) { return Defs(sim).CatchmentPeople + (sim.State.Citizens?.Population ?? 0); }

        /// <summary>What the shops buy of a good each morning, grams: kg a person a day of life × 22.8 × the people.</summary>
        public static long ShopGramsPerDay(Simulation sim, BusinessTypeDef t, int good)
        {
            foreach (KeyValuePair<int, Fixed> kv in t.Shops)
                if (kv.Key == good)
                    return (kv.Value * sim.Config.Game.Population.RealDaysPerGameDay * Fixed.FromInt(AreaPeople(sim)) * Fixed.FromInt(1000)).RoundToLong();
            return 0;
        }

        /// <summary>
        /// The day's mix a new business starts with, and the plan's (§3.9c, owner 2026-10-28): what the shops will buy each morning, and
        /// for what keeps, what the trader takes as well.
        /// </summary>
        public static long[] DefaultMix(Simulation sim, BusinessTypeDef t)
        {
            var mix = new long[sim.Config.Game.Market.Goods.Count];
            foreach (int p in t.Products) mix[p] = ShopGramsPerDay(sim, t, p) + (Pays(sim, t, p) ? sim.Config.Game.Market.Region.TraderBuyPerDay(p) : 0);
            return mix;
        }

        /// <summary>
        /// Whether a product sells for more than it costs to make at today's prices (owner, 2026-10-28, ADR 0080): ghee from whole milk
        /// doesn't, so the starting mix leaves the trader's ghee out.
        /// </summary>
        public static bool Pays(Simulation sim, BusinessTypeDef t, int product) { return MarketRules.Floor(sim, product) > UnitCost(sim, t, product); }

        /// <summary>A kg (or litre) of a good to this business at today's prices: bought inputs at what they cost, made ones by their recipe.</summary>
        public static Fixed UnitCost(Simulation sim, BusinessTypeDef t, int good)
        {
            RecipeDef r = First(t, good);
            if (r == null) return t.TakesMilk && MilkKind(sim, good) >= 0 ? NeighbourMilkPrice(sim, t) : InputPrice(sim, good); // the dairy's next litre is neighbours'
            Fixed batch = (r.Fuel + r.Supplies) * sim.State.Market.PriceIndex;
            foreach (KeyValuePair<int, long> kv in r.Inputs) batch += UnitCost(sim, t, kv.Key).MulRatio(kv.Value, 1000);
            return batch.MulRatio(1000, r.OutputGrams);
        }

        // ---- one business run by you (spec 030 §3.1) ----

        /// <summary>Your businesses you run yourself (not closed), in id order: at most one for a new town, more only in a town saved before the rule.</summary>
        public static List<Business> RunByYou(Simulation sim)
        {
            var list = new List<Business>();
            if (sim.State.Businesses == null) return list;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Worker == WorkerKind.Founder && b.Status != BusinessStatus.Closed) list.Add(b);
            return list;
        }

        /// <summary>The business you run yourself, or null: the first, when an older town runs more than one.</summary>
        public static Business RunByYouNow(Simulation sim)
        {
            List<Business> list = RunByYou(sim);
            return list.Count == 0 ? null : list[0];
        }

        // ---- founding (§3.3) ----

        internal static CommandResult Found(Simulation sim, string typeId, int tileId, long capital, bool runYourself, Financing financing = null, int pitch = -1, int size = 0, int animal = -1, long house = 0)
        {
            BusinessDefs d = Defs(sim);
            int type = d == null ? -1 : d.IndexOfType(typeId);
            if (type < 0) return CommandResult.Reject(RejectReason.UnknownBusiness);
            BusinessTypeDef t = d.Types[type];
            if (!Unlocked(sim, t)) return CommandResult.Reject(RejectReason.EraLocked);
            if (ExitRules.WaitLeft(sim, t.Id) > 0) return CommandResult.Reject(RejectReason.SoldRecently);
            if (runYourself && (t.Headless || t.IsClinic)) return CommandResult.Reject(RejectReason.InvalidArgument); // it runs on its drivers (spec 039 G10)
            if (runYourself && RunByYouNow(sim) != null) return CommandResult.Reject(RejectReason.AlreadyRunOne); // your day has room for one (spec 030 §3.1)
            if (t.Crew != null && (size < 0 || size >= t.Crew.Sizes.Count)) return CommandResult.Reject(RejectReason.InvalidArgument);
            if (t.IsMall && size > 0) return CommandResult.Reject(RejectReason.BuildFirst); // the second floor goes on a mall that stands (spec 051 §3.1)
            if (t.OneOnly)
                foreach (Business other in sim.State.Businesses.Businesses)
                    if (other.Type == type && other.Status != BusinessStatus.Closed) return CommandResult.Reject(RejectReason.AlreadyHaveOne); // you enlarge it instead
            RejectReason tooMany = ExitRules.Branch(sim, type, out Business first); // spec 028 §3.3: a second of a kind is a branch of the first, up to the most
            if (tooMany != RejectReason.None) return CommandResult.Reject(tooMany);
            int second = -1;
            if (house > 0)
            {
                // Your shop-house (spec 037 §3.5): your premises, on a home's acre, so no plot rules of its own.
                if (pitch >= 0) return CommandResult.Reject(RejectReason.InvalidArgument);
                RejectReason shop = Town.ShopHouseRules.CanHaveShop(sim, house, t);
                if (shop != RejectReason.None) return CommandResult.Reject(shop);
                tileId = sim.State.Land.FindBuilding(house).TileId;
            }
            else if (t.Plot != null)
            {
                // The town's plot by the highway (spec 051 §3.1, §3.5), the only place for it, whatever acre was tapped.
                IReadOnlyList<int> plot = Town.LandUseRules.TownPlot(sim, t);
                if (plot.Count != 2) return CommandResult.Reject(RejectReason.PlotNotReady);
                RejectReason use = Town.LandUseRules.TownPlotLacks(sim, t);
                if (use != RejectReason.None) return CommandResult.Reject(use);
                tileId = plot[0];
                second = plot[1];
            }
            else if (pitch >= 0)
            {
                // A pitch in the square (spec 017 §3.4): shops only, one shop a pitch.
                if (!t.IsShop || sim.Config.Game.Shops == null || pitch >= sim.Config.Game.Shops.Pitches) return CommandResult.Reject(RejectReason.InvalidArgument);
                if (sim.State.Businesses.OnPitch(pitch) != null || sim.State.Shops?.OnPitch(pitch) != null) return CommandResult.Reject(RejectReason.PitchTaken);
                tileId = sim.Config.Game.Shops.SquareTile;
            }
            else
            {
                RejectReason place = Place(sim, tileId, t);
                if (place != RejectReason.None) return CommandResult.Reject(place);
                RejectReason use = Town.LandUseRules.CanFound(sim, t, tileId);
                if (use != RejectReason.None) return CommandResult.Reject(use);
                if (t.Acres == 2 && (second = Beside(sim, tileId)) < 0) return CommandResult.Reject(RejectReason.NeedsTwoAcres);
            }
            long loan = financing == null ? 0 : financing.Amount;
            long ownPerDay = DefaultOwnPerDay(sim, t, tileId);
            if (t.IsDairyFarm && !DairyFarmRules.MilkAnimal(sim, animal)) return CommandResult.Reject(RejectReason.InvalidArgument);
            BusinessPlan plan = t.IsDairyFarm ? ToPlan(sim, DairyFarmRules.Projected(sim, t, runYourself, loan, size, animal)) // for the animals chosen
                : Project(sim, t, runYourself, ownPerDay, t.Fee, loan, house > 0 ? ShopRules.ShopHousePitch : pitch, tileId, size);
            int lender = -1;
            if (financing != null)
            {
                RejectReason r = BusinessBooks.CheckLoan(sim, t, financing, out lender);
                if (r != RejectReason.None) return CommandResult.Reject(r);
            }
            if (capital + loan < plan.CashNeeded) return CommandResult.Reject(RejectReason.CapitalTooLow);
            if (!sim.State.Ledger.CanAfford(capital)) return CommandResult.Reject(RejectReason.InsufficientFunds);

            long now = sim.State.Clock.SimTime;
            BusinessesState s = sim.State.Businesses;
            int goods = sim.Config.Game.Market.Goods.Count;
            var b = new Business
            {
                Id = s.NextId++, Type = type, TileId = tileId, SecondTile = second, Status = BusinessStatus.Building, FoundedAt = now, ReadyAt = now + t.BuildHours * Hour,
                OpenHour = t.OpenHour, CloseHour = t.CloseHour, Fee = t.Fee, OwnPerDay = ownPerDay, Worker = runYourself ? WorkerKind.Founder : t.Headless ? WorkerKind.Crew : WorkerKind.None,
                Ledger = new Ledger(), Stock = new long[goods], StockCost = new long[goods], Plan = plan, Day = now / Day,
                Mix = t.Kind == ShopKind.Sweets ? ShopRules.DefaultMix(sim, t, tileId) : DefaultMix(sim, t), MadeToday = new long[goods],
                BuyFromMarket = !t.IsKiln && t.ByRecipe || t.TakesMilk || t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery || t.IsMeals, // the bakery buys atta your mill can't give; the dairy and the tea stall, neighbours' milk; the stall, the mandi's vegetables
                Pitch = pitch, House = house, Spot = pitch < 0 && house == 0 ? ShopRules.FreeSpot(sim, tileId) : 0, PutOut = t.IsShop ? ShopRules.DefaultPutOut(sim, t, tileId) : new long[goods], Stars = t.IsTuition ? t.Tuition.StartStars : sim.Config.Game.Shops?.StartStars ?? Fixed.FromRatio(5, 2),
            };
            string reference = "business:" + b.Id;
            sim.State.Ledger.Post(now, sim.Period, "ledger.putCash", reference, new Posting(Account.InvestmentInBusinesses, capital), new Posting(Account.Cash, -capital));
            b.Ledger.Post(now, sim.Period, "ledger.putCash", reference, new Posting(Account.Cash, capital), new Posting(Account.OwnersCapital, -capital));
            if (t.IsFirm) b.Firm = new FirmState();
            if (t.IsHardware) b.Hardware = new HardwareState();
            if (t.IsMall) b.Mall = new MallState();
            if (t.IsIt) b.It = new ItFirmState();
            if (t.IsHotel) b.Hotel = new HotelState { Period = sim.Period };
            if (t.IsTruck) b.Trucks = new TruckState { Rate = t.Truck.DefaultRate };
            if (t.IsBus) b.Bus = new BusState { Fare = t.Bus.DefaultFare, Roads = BusRules.DefaultRoads(sim, (int)t.Crew.Sizes[size].Capacity) };
            if (t.Crew != null)
                b.Crewed = new CrewState { Size = size, Share = t.MillTrade?.DefaultShare ?? 0, ShareToday = t.MillTrade?.DefaultShare ?? 0, OwnSecondPerDay = ownPerDay };
            if (t.IsPlant)
            {
                b.Plant = new PlantState(t.Plant.Lines.Count);
                for (int i = 0; i < t.Plant.Lines.Count; i++) b.Plant.Own[i] = b.Plant.NextOwn[i] = t.Plant.Lines[i].DefaultOwnGrams;
            }
            if (first != null) ExitRules.StartAs(b, first); // its settings start as the first one's, its books and its manager its own
            s.Businesses.Add(b);
            if (financing != null) b.LoanId = CreditSystem.Create(sim, lender, loan, financing.TermSeasons, b.Id).Id; // to the business, your guarantee (§3.8)
            long building = t.Crew != null ? MarketRules.Indexed(sim, t.Crew.Sizes[size].BuildingValue) : ShopRules.BuildingCost(sim, t, house > 0 ? ShopRules.ShopHousePitch : pitch), equipment = MarketRules.Indexed(sim, t.Crew != null ? t.Crew.Sizes[size].EquipmentValue : t.EquipmentValue);
            b.Ledger.Post(now, sim.Period, "ledger.businessBuilt", reference,
                new Posting(Account.Buildings, building), new Posting(Account.Equipment, equipment), new Posting(Account.Cash, -building - equipment));
            if (t.IsDairyFarm)
            {
                b.Dairy = new DairyFarmState();
                for (int i = 0; i < t.Crew.Sizes[size].Capacity; i++) b.Dairy.Sheds.Add(animal); // each shed arrives full (ADR 0280)
                BuyAnimals(sim, b, b.Dairy.Sheds.Count * DairyFarmRules.ShedAnimalsCost(sim, t, animal));
            }
            ShopRules.PayRent(sim, b, sim.Period); // the first season's pitch rent, upfront
            if (pitch < 0 && house == 0)
            {
                LandSystem.SetOccupied(sim, tileId, true);
                if (second >= 0) LandSystem.SetOccupied(sim, second, true);
                sim.State.People?.Orders.RemoveAll(o => o.Kind == OrderTargetKind.Field && (o.Target == tileId || o.Target == second && second >= 0));
            }
            sim.ScheduleJob(Job, b.Id, b.ReadyAt);
            sim.Emit(new BusinessFounded(now, b.Id, t.Id, tileId, capital));
            return CommandResult.Ok;
        }

        private static void BuyAnimals(Simulation sim, Business b, long cost)
        {
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.animalsBought", "business:" + b.Id, new Posting(Account.Livestock, cost), new Posting(Account.Cash, -cost));
        }

        /// <summary>
        /// Moves a shop of yours to a shop-house, a pitch or your own acre as the same business (spec 037 §3.5, ADR 0289, ADR 0387): its stars, books, stock, worker
        /// and record go with it; the old building is sold off at a loss, the new fit-out paid (from its cash, then yours), and it is shut
        /// while fitted.
        /// </summary>
        internal static CommandResult Move(Simulation sim, long businessId, long house, int pitch, int tile = -1)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            BusinessTypeDef t = TypeOf(sim, b);
            if (b.Status != BusinessStatus.Open) return CommandResult.Reject(b.Status == BusinessStatus.Closed ? RejectReason.BusinessClosed : RejectReason.NotReady);
            if (!t.IsShop) return CommandResult.Reject(RejectReason.InvalidArgument);
            if (house > 0)
            {
                RejectReason shop = Town.ShopHouseRules.CanHaveShop(sim, house, t);
                if (shop != RejectReason.None) return CommandResult.Reject(shop);
            }
            else if (pitch < 0 && tile >= 0)
            {
                RejectReason place = CanMoveTo(sim, b, tile);
                if (place != RejectReason.None) return CommandResult.Reject(place);
            }
            else if (sim.Config.Game.Shops == null || pitch < 0 || pitch >= sim.Config.Game.Shops.Pitches) return CommandResult.Reject(RejectReason.InvalidArgument);
            else if (sim.State.Businesses.OnPitch(pitch) != null || sim.State.Shops?.OnPitch(pitch) != null) return CommandResult.Reject(RejectReason.PitchTaken);

            long cost = ShopRules.BuildingCost(sim, t, house > 0 ? ShopRules.ShopHousePitch : pitch);
            Ledger l = b.Ledger;
            long now = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            if (!BusinessBooks.PutIn(sim, b, cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            // The old building goes for what a closing shop's would, its share of the wear with it.
            long building = l.Balance(Account.Buildings), equipment = l.Balance(Account.Equipment), worn = l.Balance(Account.AccumulatedDepreciation);
            if (building > 0)
            {
                long wear = -worn * building / (building + equipment), book = building - wear, got = Money.RoundToCoin(Money.MulRate(book, Defs(sim).ClosingSaleShare));
                var parts = new System.Collections.Generic.List<Posting> { new Posting(Account.Buildings, -building) };
                if (got != 0) parts.Add(new Posting(Account.Cash, got));
                if (wear != 0) parts.Add(new Posting(Account.AccumulatedDepreciation, wear));
                if (book != got) parts.Add(new Posting(Account.LossOnAssetSales, book - got));
                l.Post(now, sim.Period, "ledger.businessSold", reference, parts.ToArray());
            }
            if (cost > 0) l.Post(now, sim.Period, "ledger.businessBuilt", reference, new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));

            LeaveAcre(sim, b);
            bool newPitch = pitch >= 0 && house <= 0 && b.Pitch < 0; // from a pitch to a pitch the season is already paid
            b.House = house;
            b.Pitch = house > 0 ? -1 : pitch;
            if (newPitch) ShopRules.PayRent(sim, b, sim.Period);
            bool acre = house <= 0 && pitch < 0;
            b.Spot = acre ? ShopRules.FreeSpot(sim, tile) : 0;
            b.TileId = house > 0 ? sim.State.Land.FindBuilding(house).TileId : acre ? tile : sim.Config.Game.Shops.SquareTile;
            if (acre)
            {
                LandSystem.SetOccupied(sim, tile, true);
                sim.State.People?.Orders.RemoveAll(o => o.Kind == OrderTargetKind.Field && o.Target == tile);
            }
            b.Status = BusinessStatus.Building;
            b.ReadyAt = now + t.BuildHours * Hour;
            sim.ScheduleJob(Job, b.Id, b.ReadyAt);
            return CommandResult.Ok;
        }

        /// <summary>Whether a shop of yours may move to this acre of yours: free, or beside another small shop, and set for shops from the Town (ADR 0387). Not the acre it is on.</summary>
        public static RejectReason CanMoveTo(Simulation sim, Business b, int tile)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            if (b.Pitch < 0 && b.House == 0 && b.TileId == tile) return RejectReason.NoRoom;
            RejectReason r = Place(sim, tile, t);
            return r != RejectReason.None ? r : Town.LandUseRules.CanFound(sim, t, tile);
        }

        /// <summary>A business leaves its own acre: the acre is free again unless another small shop stands on it.</summary>
        internal static void LeaveAcre(Simulation sim, Business b)
        {
            if (b.Pitch >= 0 || b.House != 0) return; // a pitch in the square is the village's, a shop-house's acre the house's
            foreach (Business x in sim.State.Businesses.AllOn(b.TileId)) if (x != b) return;
            LandSystem.SetOccupied(sim, b.TileId, false);
        }

        public const string EnlargeJob = "business.enlarge";

        /// <summary>Makes a crewed business larger (spec 038 §3.3): the difference in building and machines, ready after its build hours.</summary>
        internal static CommandResult Enlarge(Simulation sim, long businessId, int size, int animal = -1)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Crewed == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status != BusinessStatus.Open) return CommandResult.Reject(RejectReason.BusinessClosed);
            BusinessTypeDef t = TypeOf(sim, b);
            if (b.Crewed.NextSize >= 0 || size <= b.Crewed.Size || size >= t.Crew.Sizes.Count) return CommandResult.Reject(RejectReason.InvalidArgument);
            CrewSize from = t.Crew.Sizes[b.Crewed.Size], to = t.Crew.Sizes[size];
            long building = MarketRules.Indexed(sim, to.BuildingValue - from.BuildingValue), equipment = MarketRules.Indexed(sim, to.EquipmentValue - from.EquipmentValue);
            if (b.Plant != null && b.Plant.CleaningPlant) equipment += PlantRules.CleaningCost(sim, t, size) - PlantRules.CleaningCost(sim, t, b.Crewed.Size); // a bigger mill needs a bigger one (spec 050 §3.6)
            if (t.IsDairyFarm && !DairyFarmRules.MilkAnimal(sim, animal)) return CommandResult.Reject(RejectReason.InvalidArgument);
            long herd = t.IsDairyFarm ? (to.Capacity - from.Capacity) * DairyFarmRules.ShedAnimalsCost(sim, t, animal) : 0;
            long cost = building + equipment + herd, now = sim.State.Clock.SimTime;
            if (!sim.State.Ledger.CanAfford(cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            string reference = "business:" + b.Id;
            sim.State.Ledger.Post(now, sim.Period, "ledger.putCash", reference, new Posting(Account.InvestmentInBusinesses, cost), new Posting(Account.Cash, -cost));
            b.Ledger.Post(now, sim.Period, "ledger.putCash", reference, new Posting(Account.Cash, cost), new Posting(Account.OwnersCapital, -cost));
            b.Ledger.Post(now, sim.Period, "ledger.businessBuilt", reference, new Posting(Account.Buildings, building), new Posting(Account.Equipment, equipment), new Posting(Account.Cash, -building - equipment));
            if (t.IsDairyFarm) { BuyAnimals(sim, b, herd); b.Dairy.NextAnimal = animal; }
            b.Crewed.NextSize = size;
            sim.ScheduleJob(EnlargeJob, b.Id, now + (to.Hours > 0 ? to.Hours : t.BuildHours) * Hour);
            return CommandResult.Ok;
        }

        internal sealed class Enlarged : IJobHandler
        {
            public string JobType { get { return EnlargeJob; } }
            public SystemOrder System { get { return SystemOrder.BusinessFinance; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                Business b = sim.State.Businesses.Find(job.TargetId);
                sim.CompleteJob(job);
                if (b?.Crewed == null || b.Crewed.NextSize < 0 || b.Status != BusinessStatus.Open) return;
                int more = CrewRules.Paid(sim, b) ? CrewRules.Posts(sim, b) : 0;
                b.Crewed.Size = b.Crewed.NextSize;
                b.Crewed.NextSize = -1;
                if (b.Dairy != null)
                {
                    while (b.Dairy.Sheds.Count < CrewRules.SizeOf(sim, b).Capacity) b.Dairy.Sheds.Add(b.Dairy.NextAnimal);
                    b.Dairy.NextAnimal = -1;
                }
                if (b.Mall != null) MallRules.FloorOpened(sim, b);
                if (b.It != null) { ItFirmRules.Fill(sim, b, true); return; } // the new desks, each at its own wage
                if (more == 0) return;
                // The new posts' wage for what is left of the season, then they are filled at once.
                long extra = People.PeopleRules.RestOfSeason(sim, (CrewRules.Posts(sim, b) - more) * CrewRules.PostWage(sim, TypeOf(sim, b)));
                if (!CrewRules.Pay(sim, b, extra)) CrewRules.Release(sim, b);
                CrewRules.Fill(sim, b);
            }
        }

        /// <summary>Built (§3.3 step 7): it opens, run by you or by whoever you hired on the board (spec 015 §3.1); with nobody it waits for a hire.</summary>
        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.BusinessFinance; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                Business b = sim.State.Businesses.Find(job.TargetId);
                sim.CompleteJob(job);
                if (b == null || b.Status != BusinessStatus.Building) return;
                b.Status = BusinessStatus.Open;
                if (b.Crewed != null) CrewRules.Fill(sim, b); // its crew at once (spec 038 §3.1)
                FirmRules.Opened(sim, b); // a construction firm's season of mason-days
                TuitionRules.Opened(sim, b); // a tuition centre's first pupils, at once
                sim.Emit(new BusinessOpened(sim.State.Clock.SimTime, b.Id, b.Worker, b.WorkerCitizen));
            }
        }

        /// <summary>
        /// A townsperson worker who has gone from the town, or turned elder (and retires), leaves the job (spec 015 §3.9): the business
        /// waits for a hire or for you.
        /// </summary>
        private static void KeepStaffed(Simulation sim, Business b)
        {
            if (b.Worker != WorkerKind.Citizen) return;
            Citizen c = sim.State.Citizens.Citizen(b.WorkerCitizen);
            bool working = c != null && c.Living && c.Job == CitizenJob.Business && c.Employer == b.Id;
            if (working && !HouseholdRules.IsElder(sim, c)) return;
            People.Worker staff = sim.State.People.StaffAt(b.Id);
            long worker = staff?.Id ?? 0;
            bool manager = staff?.Mgr != null;
            LoseWorker(sim, b);
            if (working)
            {
                c.Job = CitizenJob.Retired;
                c.Story.Add(new StoryLine(StoryKind.Retired, sim.State.Clock.SimTime, 0));
                HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
            }
            if (manager) sim.Emit(new ManagerLeft(sim.State.Clock.SimTime, b.Id, worker, 0));
            else sim.Emit(new WorkerLeft(sim.State.Clock.SimTime, b.Id, worker, 0));
        }

        /// <summary>The worker leaves: a townsperson goes back to outside work (their household's budget follows).</summary>
        internal static void LoseWorker(Simulation sim, Business b)
        {
            NightRules.Remove(sim, b, true); // no day worker, no night shift (spec 028 §3.8)
            HiringRules.WorkerGone(sim, b);
            if (b.Worker == WorkerKind.Citizen)
            {
                Citizen c = sim.State.Citizens.Citizen(b.WorkerCitizen);
                if (c != null && c.Job == CitizenJob.Business && c.Employer == b.Id)
                {
                    c.Job = CitizenJob.None;
                    c.Employer = 0;
                    HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
                }
            }
            if (b.Worker != WorkerKind.Founder) b.Worker = WorkerKind.None;
            b.WorkerCitizen = 0;
        }

        internal static void PayWage(Simulation sim, Business b, long wage)
        {
            if (wage <= 0) return;
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.wages", "business:" + b.Id, new Posting(Account.HiredLabour, wage), new Posting(Account.Cash, -wage));
        }

        // ---- the hour (§3.4, §3.5) ----

        /// <summary>Hourly pass (§3.11): each open, staffed business works the hour that just ended, in id order.</summary>
        internal static void Hourly(Simulation sim)
        {
            bool morning = MarketRules.HourOfDay(sim) == (sim.Config.Game.Market.Truck?.ArriveHour ?? 6);
            long[] took = null;
            InvoiceRules.Hourly(sim); // spec 028 §3.1: invoices at their term's end are paid before the hour's work
            ExitRules.Hourly(sim); // spec 028 §3.3: a buyer whose day has come completes, before the hour's work
            if (morning) { ManagerRules.Morning(sim); HoldingRules.Morning(sim); } // spec 028 §3.2: each manager sets his business first, before the stalls fill and the makers start
            if (sim.State.Shops != null) ShopRules.NewDay(sim, (sim.State.Clock.SimTime - Hour) / Day); // yesterday's stars, then today's counts
            if (morning)
            {
                TuitionRules.Morning(sim); // a tuition centre's stars move a tenth toward their target
                KilnRules.Morning(sim); // the trader's stock, with what your kiln sells him, is set first: a build draws on it all day
                // A new day's batches for every maker first (so what your shops still need is counted), then the stalls fill up from your
                // store and businesses before the village shops buy what's left (spec 017 §5, ADR 0091 §2).
                foreach (Business b in sim.State.Businesses.Businesses)
                    if (b.Status == BusinessStatus.Open && TypeOf(sim, b).ByRecipe) System.Array.Clear(b.MadeToday, 0, b.MadeToday.Length);
                if (sim.State.Shops != null) took = ShopRules.Stock(sim);
            }
            else if (sim.State.Shops != null && MarketRules.HourOfDay(sim) > (sim.Config.Game.Market.Truck?.ArriveHour ?? 6))
                ShopRules.FirstStock(sim, sim.State.Clock.SimTime / Day); // a stall that missed the morning round
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status == BusinessStatus.Open)
                {
                    if (morning && b.Crewed != null) CrewRules.Fill(sim, b);
                    if (morning) HelperRules.Fill(sim, b);
                    if (morning && b.Crewed == null && !ShopRules.Stocked(TypeOf(sim, b)) && !TypeOf(sim, b).IsMeals && !TypeOf(sim, b).IsKiln && !TypeOf(sim, b).IsTuition && !Town.FestivalRules.ClosedForFestival(sim, TypeOf(sim, b), sim.State.Clock.SimTime - Hour) && !Town.EventRules.Shut(sim, b)) Morning(sim, b, took);
                    Work(sim, b);
                    if (TypeOf(sim, b).IsMillTrade && MarketRules.HourOfDay(sim) == TypeOf(sim, b).CloseHour) // 18:00: the day settles, worked or not
                    {
                        MillTradeRules.Settle(sim, b, TypeOf(sim, b));
                        BusinessBooks.Sweep(sim, b);
                    }
                    if (TypeOf(sim, b).IsHardware && MarketRules.HourOfDay(sim) == TypeOf(sim, b).CloseHour) // 18:00: the villages have bought their day's goods
                    {
                        HardwareRules.Villages(sim, b);
                        BusinessBooks.Sweep(sim, b);
                    }
                    if (TypeOf(sim, b).IsPlant && MarketRules.HourOfDay(sim) == TypeOf(sim, b).CloseHour) // 19:00: the plant's day settles
                    {
                        PlantRules.Settle(sim, b, TypeOf(sim, b));
                        BusinessBooks.Sweep(sim, b);
                    }
                }
            BusRules.Hourly(sim); // the bus company's day ends at its close
            TruckRules.Hourly(sim); // the truck company's day ends at its close, after every business's hour (your own loads came first)
            ShopRules.Hourly(sim); // the customers (spec 017 §3.8), after the businesses' hour
            if (sim.State.Shops != null && MarketRules.HourOfDay(sim) == sim.Config.Game.Shops.EveningRoundHour) ShopRules.Evening(sim); // with the hour's customers gone (spec 037 §3.6)
        }

        /// <summary>Whether the business works in the hour of day <paramref name="hour"/>: open then and staffed (its worker not away on a course).</summary>
        public static bool OpenAt(Simulation sim, Business b, int hour)
        {
            if (NightRules.Active(sim, b) && NightRules.NightHour(sim, hour)) // spec 028 §3.8: the night shift, on the grid, its worker not away
                return b.Status == BusinessStatus.Open && !Town.EventRules.Shut(sim, b) && !WorkRules.Away(NightRules.Of(sim, b));
            if (b.Worker == WorkerKind.None || hour < b.OpenHour || hour >= b.CloseHour) return false;
            if (TypeOf(sim, b).IsMeals && !MealsRules.Sitting(TypeOf(sim, b), hour)) return false; // the break between lunch and dinner
            if (Town.FestivalRules.ClosedForFestival(sim, TypeOf(sim, b), sim.State.Clock.SimTime - Hour)) return false; // a festival's day: only the stalls stay open (owner, 2026-11-20)
            if (Town.EventRules.Shut(sim, b)) return false; // a strike's pause or a fire's repair (spec 027)
            Worker w = HiredWorker(sim, b);
            return w == null || !WorkRules.Away(w);
        }

        /// <summary>Whether <paramref name="hour"/> is past the village's usual day (the type's hours): a hired worker's overtime (spec 015 §3.4).</summary>
        public static bool Overtime(Simulation sim, Business b, int hour)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            return hour < t.OpenHour || hour >= t.CloseHour + Town.UtilityRules.EveningHours(sim, b); // with power in reach the evening is at the usual wage (spec 025 §3.1)
        }

        /// <summary>Hours a day it's open past the village's usual day: a long day for its worker.</summary>
        public static int LongHours(Simulation sim, Business b)
        {
            int n = 0;
            for (int h = b.OpenHour; h < b.CloseHour; h++) if (Overtime(sim, b, h)) n++;
            return n;
        }

        /// <summary>Someone works it today: you, or a hired worker not away on a course or sick leave.</summary>
        public static bool Staffed(Simulation sim, Business b)
        {
            if (b.Worker == WorkerKind.None) return false;
            Worker w = HiredWorker(sim, b);
            return w == null || !WorkRules.Away(w);
        }

        /// <summary>The business's hired worker, or null when nobody is hired or you run it yourself.</summary>
        public static Worker HiredWorker(Simulation sim, Business b) { return b.Worker == WorkerKind.Founder ? null : sim.State.People?.StaffAt(b.Id); }

        /// <summary>The rate an hour (spec 015 §3.4): its grams an hour × its worker's share (a skill-50 worker's is 1); yours as rated when you run it.</summary>
        public static long Capacity(Simulation sim, Business b, Worker by = null)
        {
            return ManagerRules.Scale(sim, b, Rate(sim, b, by)); // a mis-set day makes only part of it (spec 028 §3.2)
        }

        internal static long Rate(Simulation sim, Business b, Worker by)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            Worker w = by ?? HiredWorker(sim, b);
            return (w == null ? t.GramsPerHour : WorkRules.RelativeOutput(sim, w).MulRatio(t.GramsPerHour, 1).RoundToLong()) + (by == null ? HelperRules.AtWork(b) * t.GramsPerHour : 0); // the day's helpers with them (ADR 0387), never the night shift's
        }

        /// <summary>The product of the worker's two traits' <paramref name="factor"/> (creative's sale, frugal's costs); 1 when you run it.</summary>
        private static Fixed TraitFactor(Simulation sim, Business b, System.Func<TraitDef, Fixed> factor)
        {
            Worker w = HiredWorker(sim, b);
            if (w == null) return Fixed.One;
            var traits = sim.Config.Game.People.Traits;
            return factor(traits[w.Trait1]) * factor(traits[w.Trait2]);
        }

        /// <summary>A sale's price: 5% more when a creative worker made it (spec 015 §3.6).</summary>
        internal static long SalePrice(Simulation sim, Business b, long amount)
        {
            Fixed f = TraitFactor(sim, b, x => x.SaleFactor);
            return f == Fixed.One ? amount : Money.MulRate(amount, f);
        }

        /// <summary>Power, fuel and supplies: 10% less with a frugal worker (spec 015 §3.6).</summary>
        internal static Fixed CostFactor(Simulation sim, Business b) { return TraitFactor(sim, b, x => x.CostFactor); }

        private static void Work(Simulation sim, Business b)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            long start = sim.State.Clock.SimTime - Hour;
            if (start / Day != b.Day)
            {
                b.Day = start / Day;
                b.OwnToday = 0;
                b.AreaToday = 0;
                b.VillageToday = 0;
                b.KilnMade = b.KilnToBuilds = b.KilnSold = 0;
            }
            int hour = (int)(start % Day / Hour);
            KeepStaffed(sim, b);
            LightRules.Hour(sim, b, hour); // spec 049 §3.10
            if (hour == t.CloseHour && b.Worker != WorkerKind.None) NightRules.EndOfDay(sim, b, t, start / Day); // spec 028 §3.8: did the day shift keep up with the day's plan?
            // The hotel's checkout and the clinic's takings run at their hour open or shut, so a shut day shows nothing instead of yesterday's figures.
            if (t.IsHotel) { if (hour == t.CloseHour - 1) { HotelRules.Day(sim, b, b.OpenToday = OpenAt(sim, b, hour)); BusinessBooks.Sweep(sim, b); } return; }
            if (t.IsExport) { ExportRules.Work(sim, b, t, hour); return; } // goods leave when a mill settles its day
            if (t.IsIt) { ItFirmRules.Work(sim, b, t, hour); return; } // its clients pay at the close
            if (t.IsMall) { MallRules.Work(sim, b, t, hour); b.OpenToday |= !b.Mall.Dark; return; } // its money comes at the close
            if (t.IsClinic) { if (hour == t.CloseHour - 1) PrivateClinicRules.Day(sim, b, b.OpenToday = OpenAt(sim, b, hour)); return; }
            if (!OpenAt(sim, b, hour)) return;
            b.OpenToday = true;
            bool night = NightRules.Active(sim, b) && NightRules.NightHour(sim, hour);
            Worker hired = night ? NightRules.Of(sim, b) : HiredWorker(sim, b);
            if (!night && hired != null && Overtime(sim, b, hour) && !WorkRules.Pay(sim, hired, WorkRules.OvertimeHour(sim, hired), "ledger.overtime")) return; // past the overdraft: no overtime (a night worker's wage is the whole of it)
            if (ShopRules.Stocked(t) || t.IsMeals || BazaarRules.Is(t.Kind)) return; // a stall, a kitchen, a tailor and a carpenter sell in the shops' hour (spec 017 §3.8)
            if (t.IsDairyFarm) return; // the farm's day is the morning's milking (DairyFarmRules, MilkIn)
            if (t.IsHardware) return; // the store's sales are the builds' and the villages' (HardwareRules)
            if (t.IsTuition)
            {
                TuitionRules.Teach(sim, b, hour);
                BusinessBooks.Sweep(sim, b);
                return;
            }
            if (t.IsTruck || t.IsBus) { BusinessBooks.Sweep(sim, b); return; } // its legs are the loads' and the day's end (TruckRules)
            if (t.IsFirm) { BusinessBooks.Sweep(sim, b); return; } // its work is the builds' (ConstructionRules), paid when they start
            if (t.IsMillTrade)
            {
                MillTradeRules.Work(sim, b, t, hour);
                BusinessBooks.Sweep(sim, b);
                return;
            }
            if (t.IsPlant)
            {
                PlantRules.Work(sim, b, t, hour);
                BusinessBooks.Sweep(sim, b);
                return;
            }
            if (t.IsKiln)
            {
                KilnRules.Fire(sim, b);
                BusinessBooks.Sweep(sim, b);
                return;
            }
            if (t.ByRecipe)
            {
                long made = 0;
                foreach (int p in t.Products) made += b.MadeToday[p];
                long used = Make(sim, b, t, night ? hired : null);
                if (made == 0 && used > 0) HrRules.FirstBatch(sim, b);
                BusinessBooks.Sweep(sim, b);
                if (used > 0) sim.Emit(new BusinessWorked(sim.State.Clock.SimTime, b.Id, 0, used));
                return;
            }
            long capacity = Capacity(sim, b, night ? hired : null), now = sim.State.Clock.SimTime;
            Fixed index = sim.State.Market.PriceIndex;
            string reference = "business:" + b.Id;

            // The area's grain first (§3.5b): it comes over the village's usual hours, and is lost to the next village if not ground then.
            long area = 0;
            if (hour >= t.OpenHour && hour < t.CloseHour)
            {
                long came = AreaGramsThisHour(sim, b); // its share against the chakki (spec 017 §3.6)
                area = System.Math.Min(capacity, came);
                long fees = Money.Value(area, b.Fee * index, 1000);
                if (PowerCost(sim, b, area) > fees + BusinessBooks.CanSpend(sim, b)) area = fees = 0; // a fee below the power's, with no cash left (§3.10)
                if (fees > 0) b.Ledger.Post(now, sim.Period, "ledger.grindingFees", reference, new Posting(Account.Cash, fees), new Posting(Account.ServiceIncome, -fees));
                Power(sim, b, area);
                b.AreaToday += area;
                b.AreaSeason += area;
                b.CustomersToday += came; // what came to it and what it ground: its stars (§3.5, ADR 0092)
                b.ServedToday += area;
            }
            long left = capacity - area;

            // Then your own wheat, at today's market price, up to the daily amount (§3.5c).
            long own = System.Math.Min(left, b.OwnPerDay - b.OwnToday);
            own = System.Math.Min(own, sim.State.Market.Stock[t.Input] - sim.State.Market.Offered[t.Input] - Town.ContractRules.Held(sim, t.Input));
            own = Affordable(sim, b, t.Input, own, MarketRules.Floor(sim, t.Input));
            if (own > 0)
            {
                long value = MarketRules.Value(sim, t.Input, own, MarketRules.Floor(sim, t.Input));
                BusinessBooks.Draw(sim, b, value + PowerCost(sim, b, own));
                Store.Take(sim, t.Input, own);
                if (value > 0)
                {
                    sim.State.Ledger.Post(now, sim.Period, "ledger.soldToBusiness", reference, new Posting(Account.Cash, value), new Posting(Account.CropSales, -value));
                    sim.State.Finance.Sales.Add(sim, t.Input, SoldTo.Business, value);
                    b.Ledger.Post(now, sim.Period, "ledger.boughtFromFarm", reference, new Posting(Account.BusinessStock, value), new Posting(Account.Cash, -value));
                }
                Grind(sim, b, own, value);
                SupplyRules.FromYou(sim, b, t.Input, own);
                b.OwnToday += own;
                b.OwnSeason += own;
                left -= own;
            }

            // Then the market's, if allowed: at the local import price (wheat bought in is dearer than your own).
            if (b.BuyFromMarket && left > 0)
            {
                Fixed price = ImportPrice(sim, b, t.Input);
                long bought = Affordable(sim, b, t.Input, System.Math.Min(left, MarketRoom(sim, b, t)), price);
                if (bought > 0)
                {
                    long value = MarketRules.Value(sim, t.Input, bought, price);
                    BusinessBooks.Draw(sim, b, value + PowerCost(sim, b, bought));
                    b.Ledger.Post(now, sim.Period, "ledger.boughtAtMarket", reference, new Posting(Account.BusinessStock, value), new Posting(Account.Cash, -value));
                    Grind(sim, b, bought, value);
                    SupplyRules.Bought(sim, b, t.Input, bought);
                    b.OwnSeason += bought;
                }
            }
            if (own > 0 && b.OwnToday == own) HrRules.FirstBatch(sim, b); // the day's first grinding of your wheat
            Sell(sim, b);
            BusinessBooks.Sweep(sim, b);
            if (area > 0 || own > 0) sim.Emit(new BusinessWorked(now, b.Id, area, own));
        }

        /// <summary>
        /// The wheat a mill may still buy at the market (ADR 0140): what it grinds goes to the trader, who takes only so much a day, so it buys
        /// only while its unsold atta and bran stay under <c>marketStockDays</c> days of that (each output's room, over its yield; the least rules).
        /// </summary>
        public static long MarketRoom(Simulation sim, Business b, BusinessTypeDef t)
        {
            long room = long.MaxValue;
            foreach (BusinessOutput o in t.Outputs)
            {
                long yield = (o.Yield * Fixed.FromInt(1000)).RoundToLong();
                if (yield <= 0) continue;
                long free = sim.Config.Game.Market.Region.TraderBuyPerDay(o.Good) * Defs(sim).MarketStockDays - b.Stock[o.Good];
                room = System.Math.Min(room, free <= 0 ? 0 : free * 1000 / yield);
            }
            return room == long.MaxValue ? 0 : room;
        }

        /// <summary>How much of <paramref name="grams"/> its cash and overdraft pay for at <paramref name="price"/>: past the limit, inputs stop (§3.10).</summary>
        private static long Affordable(Simulation sim, Business b, int good, long grams, Fixed price)
        {
            if (grams <= 0) return 0;
            long unit = MarketRules.Value(sim, good, 1000, price + sim.State.Market.PriceIndex * TypeOf(sim, b).PowerPerKg * Town.SolarRules.Rate(sim));
            if (unit <= 0) return grams;
            long spend = BusinessBooks.CanSpend(sim, b);
            long can = System.Math.Min(grams, spend <= 0 ? 0 : (long)((System.Numerics.BigInteger)spend * 1000 / unit));
            // The estimate above rounds the price and the power apart from the amount: the exact cost of what is bought and ground (as the
            // entries will post it) must fit, or paying the power would push the cash below 0 and the hourly pass would throw (ADR 0139).
            while (can > 0 && MarketRules.Value(sim, good, can, price) + PowerCost(sim, b, can) > spend) can -= System.Math.Max(1, can / 1000);
            return can;
        }

        private static long PowerCost(Simulation sim, Business b, long grams) { return Money.Value(grams, TypeOf(sim, b).PowerPerKg * sim.State.Market.PriceIndex * CostFactor(sim, b) * Town.SolarRules.Rate(sim), 1000); }

        private static void Power(Simulation sim, Business b, long grams)
        {
            long cost = PowerCost(sim, b, grams);
            BusinessBooks.Draw(sim, b, cost);
            if (cost > 0) b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.power", "business:" + b.Id, new Posting(Account.Power, cost), new Posting(Account.Cash, -cost));
            Town.SolarRules.Used(sim, cost);
        }

        /// <summary>Input into its outputs by the yields; the input's cost is shared by weight; power paid.</summary>
        private static void Grind(Simulation sim, Business b, long grams, long cost)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            long given = 0;
            for (int i = 0; i < t.Outputs.Count; i++)
            {
                BusinessOutput o = t.Outputs[i];
                long q = (o.Yield * Fixed.FromInt(grams)).RoundToLong();
                long c = i == t.Outputs.Count - 1 ? cost - given : (long)((System.Numerics.BigInteger)cost * q / grams);
                b.Stock[o.Good] += q;
                b.StockCost[o.Good] += c;
                given += c;
            }
            Power(sim, b, grams);
        }

        /// <summary>
        /// Sells what's made (§3.5c): bran to your feed room first if you keep cattle (it replaces cattle feed kg for kg, at the feed's
        /// price), then to the trader's truck at its morning price, inside what it buys a day and its load.
        /// </summary>
        private static void Sell(Simulation sim, Business b)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            foreach (BusinessOutput o in t.Outputs)
            {
                int g = o.Good;
                if (b.Stock[g] <= 0) continue;
                var cattle = sim.Config.Game.Livestock;
                if (g == sim.Config.Game.Market.IndexOf("bran") && cattle != null && Livestock.LivestockRules.Shed(sim) != null && sim.State.Livestock.Animals.Count > 0)
                {
                    int feed = cattle.Feed;
                    Fixed price = MarketRules.InputPrice(sim, feed);
                    long q = System.Math.Min(b.Stock[g], Store.Fits(sim, feed));
                    long value = MarketRules.Value(sim, feed, q, price);
                    if (q > 0 && sim.State.Ledger.CanAfford(value))
                    {
                        sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.boughtFromBusiness", "business:" + b.Id,
                            new Posting(Account.InputsInStore, value), new Posting(Account.Cash, -value));
                        sim.State.Market.Stock[feed] += q;
                        sim.State.Market.StockCost[feed] += value;
                        Livestock.LivestockSystem.Refilled(sim, sim.Config.Game.Market.Goods[feed].Place);
                        Sold(sim, b, g, q, value);
                    }
                }
                ToYourBusinesses(sim, b, g);
                if (b.Stock[g] <= 0 || !MarketRules.TraderBuys(sim)) continue;
                long sell = System.Math.Min(b.Stock[g], MarketRules.TraderCapacityLeft(sim, g));
                if (sell <= 0) continue;
                long amount = SalePrice(sim, b, MarketRules.Value(sim, g, sell, MarketRules.Floor(sim, g)));
                Sold(sim, b, g, sell, amount);
                Store.CountTraderPurchase(sim, g, sell);
            }
        }

        // ---- recipes (§3.9, §3.9b, §3.9c) ----

        /// <summary>
        /// The hour's batches (§3.9c): each recipe in order makes toward its product's mix, up to the rate (grams of inputs a real
        /// hour), from its stock and, if allowed, inputs bought at the market's import price, as far as its cash and overdraft pay;
        /// fuel is expensed, supplies go into the product's cost. Returns the grams of inputs used.
        /// </summary>
        private static long Make(Simulation sim, Business b, BusinessTypeDef t, Worker by = null)
        {
            long capacity = Capacity(sim, b, by), used = 0;
            foreach (RecipeDef r in t.Recipes)
            {
                long want = b.Mix[r.Output] - b.MadeToday[r.Output];
                if (want <= 0 || capacity <= 0) continue;
                long q = System.Math.Min(want, (long)((System.Numerics.BigInteger)capacity * r.OutputGrams / r.InputGrams));
                foreach (KeyValuePair<int, long> kv in r.Inputs)
                    if (!b.BuyFromMarket || t.TakesMilk || t.Makes(kv.Key)) q = System.Math.Min(q, (long)((System.Numerics.BigInteger)b.Stock[kv.Key] * r.OutputGrams / kv.Value));
                for (int pass = 0; pass < 2 && q > 0; pass++) // as far as the money goes (a smaller batch buys no more)
                {
                    long cost = BatchCost(sim, b, r, q), spend = BusinessBooks.CanSpend(sim, b);
                    if (cost > spend) q = cost <= 0 ? 0 : (long)((System.Numerics.BigInteger)q * System.Math.Max(0, spend) / cost);
                }
                while (q > 0 && BatchCost(sim, b, r, q) > BusinessBooks.CanSpend(sim, b)) q = q * 99 / 100 - 1; // rounding can leave it a few coins over
                if (q <= 0) continue;
                used += Batch(sim, b, r, q);
                capacity -= RecipeInputs(r, q);
            }
            return used;
        }

        /// <summary>Good quality's extra on a batch's cost (the sweet shop's pure ghee and fresh paneer, §3.5, ADR 0092), or 0.</summary>
        internal static long GoodExtra(Simulation sim, Business b, long cost)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            return b.Quality == 2 && t.GoodRecipeExtra > Fixed.Zero ? Money.MulRate(cost, t.GoodRecipeExtra) : 0;
        }

        private static long RecipeInputs(RecipeDef r, long q)
        {
            long n = 0;
            foreach (KeyValuePair<int, long> kv in r.Inputs) n += Need(kv.Value, q, r.OutputGrams);
            return n;
        }

        /// <summary>What <paramref name="q"/> grams of the product cost in cash now: inputs to buy, fuel and supplies.</summary>
        private static long BatchCost(Simulation sim, Business b, RecipeDef r, long q)
        {
            Fixed index = sim.State.Market.PriceIndex * CostFactor(sim, b);
            long supplies = Money.Value(q, r.Supplies * index, r.OutputGrams), cost = Money.Value(q, r.Fuel * index, r.OutputGrams) + supplies, inputs = 0;
            foreach (KeyValuePair<int, long> kv in r.Inputs)
            {
                // As the batch will cost it: what it holds at its book cost, the rest bought at the import price.
                long need = Need(kv.Value, q, r.OutputGrams), held = System.Math.Min(need, b.Stock[kv.Key]), buy = need - held;
                long bought = buy > 0 ? MarketRules.Value(sim, kv.Key, buy, ImportPrice(sim, b, kv.Key)) : 0;
                cost += bought;
                inputs += bought + (held <= 0 ? 0 : (long)((System.Numerics.BigInteger)b.StockCost[kv.Key] * held / b.Stock[kv.Key]));
            }
            return cost + GoodExtra(sim, b, inputs + supplies);
        }

        private static long Batch(Simulation sim, Business b, RecipeDef r, long q)
        {
            long now = sim.State.Clock.SimTime, inputCost = 0, used = 0;
            string reference = "business:" + b.Id;
            foreach (KeyValuePair<int, long> kv in r.Inputs)
            {
                int g = kv.Key;
                long need = Need(kv.Value, q, r.OutputGrams), buy = need - b.Stock[g];
                if (buy > 0)
                {
                    long value = MarketRules.Value(sim, g, buy, ImportPrice(sim, b, g));
                    BusinessBooks.Draw(sim, b, value);
                    if (value > 0) b.Ledger.Post(now, sim.Period, "ledger.boughtAtMarket", reference, new Posting(Account.BusinessStock, value), new Posting(Account.Cash, -value));
                    b.Stock[g] += buy;
                    b.StockCost[g] += value;
                    SupplyRules.Bought(sim, b, g, buy);
                }
                long part = (long)((System.Numerics.BigInteger)b.StockCost[g] * need / b.Stock[g]);
                b.Stock[g] -= need;
                b.StockCost[g] -= part;
                inputCost += part;
                used += need;
                if (b.MadeToday[g] > 0) b.MadeToday[g] = System.Math.Max(0, b.MadeToday[g] - need); // pav made into rusk is made again for the shops
            }
            Fixed index = sim.State.Market.PriceIndex * CostFactor(sim, b);
            long fuel = Money.Value(q, r.Fuel * index, r.OutputGrams), supplies = Money.Value(q, r.Supplies * index, r.OutputGrams);
            supplies += GoodExtra(sim, b, inputCost + supplies); // good quality: pure ghee and fresh paneer (§3.5)
            BusinessBooks.Draw(sim, b, fuel + supplies);
            if (fuel > 0) b.Ledger.Post(now, sim.Period, "ledger.fuel", reference, new Posting(Account.Power, fuel), new Posting(Account.Cash, -fuel));
            if (supplies > 0) b.Ledger.Post(now, sim.Period, "ledger.supplies", reference, new Posting(Account.BusinessStock, supplies), new Posting(Account.Cash, -supplies));
            b.Stock[r.Output] += q;
            b.StockCost[r.Output] += inputCost + supplies;
            b.MadeToday[r.Output] += q;
            b.OwnSeason += q;
            return used;
        }

        /// <summary>
        /// The morning round (§3.9c), at the truck's hour: the village shops collect each product up to what they buy, at the
        /// trader's price that morning; then the trader takes what keeps; then what's left spoils by its rate (inputs keep till used;
        /// the dairy's milk till the next milking); the day's counts start again.
        /// </summary>
        private static void Morning(Simulation sim, Business b, long[] took)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            if (t.ByRecipe)
            {
                foreach (int p in t.Products) ToYourBusinesses(sim, b, p); // your sweet shop's paneer and ghee first (spec 017 §3.1)
                foreach (int p in t.Products)
                {
                    long q = System.Math.Min(b.Stock[p], ShopGramsPerDay(sim, t, p) - (took == null ? 0 : took[p])); // less what your stalls took (ADR 0091 §2)
                    if (q > 0) InvoiceRules.VillageShops(sim, b, p, q, SalePrice(sim, b, MarketRules.Value(sim, p, q, MarketRules.Floor(sim, p)))); // the grocer and tea stall, on terms from the Township (spec 028 §3.1)
                }
                foreach (int p in t.Products)
                {
                    if (b.Stock[p] <= 0 || !MarketRules.TraderBuys(sim)) continue;
                    long q = System.Math.Min(b.Stock[p], MarketRules.TraderCapacityLeft(sim, p));
                    if (q <= 0) continue;
                    Sold(sim, b, p, q, SalePrice(sim, b, MarketRules.Value(sim, p, q, MarketRules.Floor(sim, p))));
                    Store.CountTraderPurchase(sim, p, q);
                }
                System.Array.Clear(b.MadeToday, 0, b.MadeToday.Length);
            }
            var goods = sim.Config.Game.Market.Goods;
            for (int g = 0; g < goods.Count; g++)
            {
                if (b.Stock[g] <= 0 || (t.ByRecipe ? !t.Makes(g) : g == t.Input)) continue;
                Spoil(sim, b, g, ShopRules.Fresh(t, b) ? b.Stock[g] : goods[g].SpoilagePerDay.MulRatio(b.Stock[g], 1).RoundToLong()); // good sweets: none kept overnight
            }
            BusinessBooks.Sweep(sim, b);
        }

        /// <summary>Stock lost to spoilage, at its cost, as part of the cost of goods (a real business's waste).</summary>
        internal static void Spoil(Simulation sim, Business b, int good, long grams)
        {
            grams = System.Math.Min(grams, b.Stock[good]);
            if (grams <= 0) return;
            long cost = (long)((System.Numerics.BigInteger)b.StockCost[good] * grams / b.Stock[good]);
            b.Stock[good] -= grams;
            b.StockCost[good] -= cost;
            if (cost > 0) b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.spoiled", "business:" + b.Id, new Posting(Account.CostOfGoodsSold, cost), new Posting(Account.BusinessStock, -cost));
            sim.Emit(new GoodsSpoiled(sim.State.Clock.SimTime, sim.Config.Game.Market.Goods[good].Id, grams, SpoilSource.Business, b.Id));
        }

        /// <summary>
        /// Your mill's atta goes to your bakeries first (§3.9c), up to what their mix still needs today less what they hold, as an
        /// internal sale at the trader's price (the mill's sales, the bakery's stock).
        /// </summary>
        /// <summary>What a business of yours still needs of a good today for its mix, less what it holds (a bakery's atta).</summary>
        private static long NeedOf(Simulation sim, Business to, int good)
        {
            BusinessTypeDef t = TypeOf(sim, to);
            long need = -to.Stock[good];
            foreach (RecipeDef r in t.Recipes)
                foreach (KeyValuePair<int, long> kv in r.Inputs)
                    if (kv.Key == good) need += Need(kv.Value, System.Math.Max(0, to.Mix[r.Output] - to.MadeToday[r.Output]), r.OutputGrams);
            return need;
        }

        /// <summary>
        /// What a mill offers the village market this hour (US-264, spec 016 §3.5c): its unsold atta after what your bakeries still need and the trader's room
        /// (what he still takes today while the truck is here, else tomorrow's whole day). 0 for any other business or good.
        /// </summary>
        internal static long VillageOffer(Simulation sim, Business b, int good)
        {
            if (b.Status != BusinessStatus.Open || b.Stock[good] <= 0) return 0;
            BusinessTypeDef t = TypeOf(sim, b);
            if (t.IsShop || t.ByRecipe || t.IsKiln || t.IsTuition || (t.Crew != null && !t.IsMillTrade && !t.IsPlant)) return 0;
            bool makes = false;
            foreach (BusinessOutput o in t.Outputs) if (o.Good == good) makes = true;
            if (!makes) return 0;
            string id = sim.Config.Game.Market.Goods[good].Id;
            if (!Defs(sim).VillageGoods.Contains(id)) return 0;
            // The rice and oil mill sells to a wholesaler at 18:00, not to the trader: nothing is held for him.
            long reserve = t.IsMillTrade || t.IsPlant ? 0 : MarketRules.TraderBuys(sim) ? MarketRules.TraderCapacityLeft(sim, good) : sim.Config.Game.Market.Region.TraderBuyPerDay(good);
            reserve += ShopRules.YourShopsNeed(sim, good); // your kirana and kitchen come before the village (spec 028 §3.10)
            foreach (Business to in sim.State.Businesses.Businesses)
                if (to != b && to.Status == BusinessStatus.Open) reserve += System.Math.Max(0, NeedOf(sim, to, good));
            return System.Math.Max(0, b.Stock[good] - reserve);
        }

        /// <summary>The open mills offering this good to the village now, in id order, with what each offers.</summary>
        internal static List<KeyValuePair<Business, long>> VillageOffers(Simulation sim, int good)
        {
            var list = new List<KeyValuePair<Business, long>>();
            if (sim.State.Businesses == null) return list;
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                long q = VillageOffer(sim, b, good);
                if (q > 0) list.Add(new KeyValuePair<Business, long>(b, q));
            }
            return list;
        }

        /// <summary>A mill's atta sold at the village market (and what the clearing passed on to the trader's floor): its sales, at the price the market paid.</summary>
        internal static void SoldToVillage(Simulation sim, Business b, int good, long local, long localAmount, long toTrader, long traderAmount)
        {
            if (local + toTrader <= 0) return;
            Sold(sim, b, good, local + toTrader, SalePrice(sim, b, localAmount + traderAmount));
            b.VillageToday += local + toTrader;
        }

        private static void ToYourBusinesses(Simulation sim, Business from, int good)
        {
            foreach (Business to in sim.State.Businesses.Businesses)
            {
                if (to == from || to.Status != BusinessStatus.Open || from.Stock[good] <= 0 || InvoiceRules.Blocked(sim, from, to)) continue;
                long need = SupplyRules.Allowed(sim, to, good, NeedOf(sim, to, good)); // Manual: no more than its cap a day
                long q = System.Math.Min(from.Stock[good], need);
                if (q <= 0) continue;
                long value = MarketRules.Value(sim, good, q, MarketRules.Floor(sim, good));
                q = System.Math.Min(q, BusinessBooks.CanSpend(sim, to) >= value ? q : 0);
                if (q <= 0) continue;
                InvoiceRules.Sale(sim, from, to, good, q, value);
                SupplyRules.FromYou(sim, to, good, q);
            }
        }

        /// <summary>Who is offered your herd's milk, in order: your tea stalls, then your dairies, then the plant, each group in the order founded (spec 042 G7, ADR 0262).</summary>
        internal static List<Business> MilkOrder(Simulation sim)
        {
            var order = sim.State.Businesses.Businesses.FindAll(x => TypeOf(sim, x).IsShop);
            order.AddRange(sim.State.Businesses.Businesses.FindAll(x => !TypeOf(sim, x).IsShop && !TypeOf(sim, x).IsPlant));
            order.AddRange(sim.State.Businesses.Businesses.FindAll(x => !TypeOf(sim, x).IsShop && TypeOf(sim, x).IsPlant));
            return order;
        }

        /// <summary>
        /// The dairy keeps your milk (§3.9b) at the 6:00 milking, before the co-op: yesterday's milk not made up spoils, then each
        /// kind in order up to its milk a day, at the co-op's price (your farm's milk sales either way; the dairy pays from its cash).
        /// Returns the millilitres taken of each kind.
        /// </summary>
        internal static long[] MilkIn(Simulation sim, long[] available)
        {
            var taken = new long[available.Length];
            if (sim.State.Businesses == null) return taken;
            ManagerRules.Morning(sim); // a manager orders the milk for the day he sets (once a day, whichever comes first)
            HoldingRules.Morning(sim);
            var kinds = sim.Config.Game.Livestock.Animals;
            // A dairy farm's morning first: its milk goes where your herd's does, after your herd's (ADR 0280).
            Business farm = sim.State.Businesses.Businesses.Find(x => x.Status == BusinessStatus.Open && x.Dairy != null);
            long[] farmed = farm == null ? new long[available.Length] : DairyFarmRules.Morning(sim, farm);
            List<Business> order = MilkOrder(sim);
            foreach (Business b in order)
            {
                BusinessTypeDef mt = TypeOf(sim, b);
                if (b.Status != BusinessStatus.Open || !(mt.TakesMilk || mt.IsPlant) || !Staffed(sim, b) || IdleToday(sim, b, mt)) continue; // nobody to work it today: the co-op takes it
                long room = mt.IsPlant ? PlantMilkOwn(sim, b) : MilkADay(sim, b);
                for (int k = 0; k < kinds.Count; k++)
                {
                    int good = sim.Config.Game.Market.IndexOf("milk_" + kinds[k].Id);
                    if (good < 0) continue;
                    Spoil(sim, b, good, b.Stock[good]);
                    Fixed price = Livestock.LivestockRules.MilkPrice(sim, k);
                    long q = TakeMilk(sim, b, good, price, System.Math.Min(room, available[k] - taken[k]));
                    taken[k] += q;
                    room -= q;
                    long f = TakeMilk(sim, b, good, price, System.Math.Min(room, farmed[k]));
                    if (f > 0) { DairyFarmRules.Sell(sim, farm, Money.Value(f, price, 1000)); farm.Dairy.YoursMl += f; }
                    farmed[k] -= f;
                    room -= f;
                }
                if (!mt.IsPlant && b.BuyFromMarket && room > 0) Neighbours(sim, b, room);
            }
            if (farm != null)
            {
                for (int k = 0; k < kinds.Count; k++) DairyFarmRules.Sell(sim, farm, Money.Value(farmed[k], Livestock.LivestockRules.MilkPrice(sim, k), 1000)); // the rest to the co-op
                BusinessBooks.Sweep(sim, farm);
            }
            return taken;
        }

        // No milk is made up today: a festival's day of rest (but for a night shift), or an event that keeps it shut past its hours. The morning's milk would only spoil in it.
        private static bool IdleToday(Simulation sim, Business b, BusinessTypeDef t)
        {
            if (Town.FestivalRules.IsDay(sim) && !Town.FestivalRules.StaysOpen(t) && !NightRules.Active(sim, b)) return true;
            Town.EventEffect shut = Town.EventRules.ShutBy(sim, b);
            return shut != null && shut.Until >= sim.State.Clock.SimTime / Day * Day + b.CloseHour * Hour;
        }

        // A buyer takes up to ml of a kind's milk at the co-op's price, as far as its cash goes; what it took.
        private static long TakeMilk(Simulation sim, Business b, int good, Fixed price, long ml)
        {
            long value = Money.Value(ml, price, 1000);
            if (ml > 0 && value > BusinessBooks.CanSpend(sim, b)) ml = Money.QuantityFor(System.Math.Max(0, BusinessBooks.CanSpend(sim, b)), price, 1000);
            if (ml <= 0) return 0;
            value = Money.Value(ml, price, 1000);
            BusinessBooks.Draw(sim, b, value);
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.boughtFromFarm", "business:" + b.Id, new Posting(Account.BusinessStock, value), new Posting(Account.Cash, -value));
            b.Stock[good] += ml;
            b.StockCost[good] += value;
            SupplyRules.FromYou(sim, b, good, ml);
            return ml;
        }

        /// <summary>Your own milk a day the plant takes at the milking (spec 042 §3.1): its milk line's setting while the line is on, millilitres (the line's <c>Own</c>).</summary>
        private static long PlantMilkOwn(Simulation sim, Business b)
        {
            PlantDef d = TypeOf(sim, b).Plant;
            for (int i = 0; i < d.Lines.Count; i++)
                if (d.Lines[i].Neighbours && b.Plant.NextOn[i]) return b.Plant.NextOwn[i];
            return 0;
        }

        /// <summary>Neighbours' milk to fill the day's amount (§3.9b), at the co-op's price and the premium, as far as its cash goes.</summary>
        internal static void Neighbours(Simulation sim, Business b, long ml)
        {
            BusinessTypeDef t = TypeOf(sim, b);
            int good = sim.Config.Game.Market.IndexOf("milk_" + sim.Config.Game.Livestock.Animals[NeighbourMilkKind(sim)].Id);
            Fixed price = NeighbourMilkPrice(sim, t);
            long spend = BusinessBooks.CanSpend(sim, b);
            long value = Money.Value(ml, price, 1000);
            if (value > spend) ml = Money.QuantityFor(System.Math.Max(0, spend), price, 1000);
            value = Money.Value(ml, price, 1000);
            if (ml <= 0 || value <= 0) return;
            BusinessBooks.Draw(sim, b, value);
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.boughtFromNeighbours", "business:" + b.Id, new Posting(Account.BusinessStock, value), new Posting(Account.Cash, -value));
            b.Stock[good] += ml;
            b.StockCost[good] += value;
            SupplyRules.Bought(sim, b, good, ml);
        }

        /// <summary>A business sells grams of a good: its stock leaves at cost, the sale is booked against <paramref name="paidTo"/> (cash, or Owed by buyers for a sale on terms).</summary>
        internal static void Sold(Simulation sim, Business b, int good, long grams, long amount, Account paidTo = Account.Cash)
        {
            long cost = (long)((System.Numerics.BigInteger)b.StockCost[good] * grams / b.Stock[good]);
            b.Stock[good] -= grams;
            b.StockCost[good] -= cost;
            long now = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            if (amount > 0) b.Ledger.Post(now, sim.Period, "ledger.sales", reference, new Posting(paidTo, amount), new Posting(Account.Sales, -amount));
            if (cost > 0) b.Ledger.Post(now, sim.Period, "ledger.costOfGoods", reference, new Posting(Account.CostOfGoodsSold, cost), new Posting(Account.BusinessStock, -cost));
        }

        // ---- the founder's hours (§3.6) ----

        /// <summary>Hours a day the founder spends at businesses they run themselves: their open hours, up to the founder's day (× nutrition).</summary>
        public static Fixed FounderHours(Simulation sim)
        {
            if (sim.State.Businesses == null) return Fixed.Zero;
            Fixed day = sim.State.Farm.Founder.TodayHours, hours = Fixed.Zero;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status == BusinessStatus.Open && b.Worker == WorkerKind.Founder) hours += Fixed.FromInt(TypeOf(sim, b).OpenSpan(b.OpenHour, b.CloseHour));
            return (hours < day ? hours : day) * Farm.FounderRules.Nutrition(sim);
        }

        // ---- the season close (§3.2, §3.11) ----

        /// <summary>
        /// Each business closes its books with the founder's (in id order, spec 016 §3.2, §3.11), before the loans are settled: repairs
        /// (on its overdraft if need be; past the limit they wait), depreciation and the overdraft's interest for the season that ended,
        /// then its report and the close to retained earnings.
        /// </summary>
        internal static void CloseBooks(Simulation sim, long closing)
        {
            if (sim.State.Businesses == null) return;
            ExportRules.AtClose(sim, closing); // spec 052 §3.5, §3.6: shortfalls, trust, contracts that end, and what was made
            ShopRules.Rivals(sim); // spec 017 §3.7: on the season's counts, before each business's close starts them again
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status == BusinessStatus.Closed) continue;
                BusinessTypeDef t = TypeOf(sim, b);
                long now = sim.State.Clock.SimTime;
                string reference = "business:" + b.Id;
                if (b.Status == BusinessStatus.Open)
                {
                    if (b.Mall != null) MallRules.AtClose(sim, b, closing); // spec 051 §3.3: the season's rents first
                    if (t.IsExport) ExportRules.PayPlot(sim, b, closing); // spec 052 §3.1: the town's two acres
                    if (b.It != null) ItFirmRules.AtClose(sim, b, closing); // spec 051 §3.5: what its clients pay
                    // A crewed business repairs its buildings and machines, at its size (spec 038 §3.3).
                    long kept = b.Crewed == null ? MarketRules.Indexed(sim, t.EquipmentValue) : Cost(sim, t, -1, b.Crewed.Size);
                    long repairs = Money.MulRate(kept, t.RepairsShare);
                    if (b.Plant != null && b.Plant.CleaningPlant) repairs += PlantRules.CleaningUpkeep(sim, t, b.Crewed.Size); // spec 050 §3.6
                    BusinessBooks.Draw(sim, b, repairs, closing);
                    repairs = System.Math.Min(repairs, b.Ledger.Cash);
                    if (repairs > 0) b.Ledger.Post(now, closing, "ledger.repairs", reference, new Posting(Account.Repairs, repairs), new Posting(Account.Cash, -repairs));
                    long compliance = Town.SmokeRules.Compliance(sim, b); // spec 042 §3.4: the pollution limits' filters and monitor, from its own cash
                    if (compliance > 0)
                    {
                        BusinessBooks.Draw(sim, b, compliance, closing);
                        compliance = System.Math.Min(compliance, b.Ledger.Cash);
                        if (compliance > 0) b.Ledger.Post(now, closing, "ledger.compliance", reference, new Posting(Account.Compliance, compliance), new Posting(Account.Cash, -compliance));
                    }
                    LightRules.Pay(sim, b, closing); // spec 049 §3.10: the season's evening light, to the town
                    long building = b.Ledger.Balance(Account.Buildings), equipment = b.Ledger.Balance(Account.Equipment);
                    long depreciation = System.Math.Min(building / ShopRules.BuildingLife(t, b.Pitch) + equipment / t.EquipmentLifeSeasons,
                        building + equipment + b.Ledger.Balance(Account.AccumulatedDepreciation));
                    if (depreciation > 0)
                        b.Ledger.Post(now, closing, "ledger.depreciation", reference, new Posting(Account.Depreciation, depreciation), new Posting(Account.AccumulatedDepreciation, -depreciation));
                }
                long interest = Money.MulRate(BusinessBooks.Overdrawn(b), Defs(sim).OverdraftRate);
                if (interest > 0) b.Ledger.Post(now, closing, "ledger.overdraftInterest", reference, new Posting(Account.Interest, interest), new Posting(Account.Overdraft, -interest));
                KhataRules.AtClose(sim, b, closing); // spec 028 §3.10: what khata customers owe is collected, the never-paid written off as bad debt
                HoldingRules.Rebate(sim, b, closing); // spec 043 §3.6: what buying together saved, before anyone takes a share
                ManagerRules.PayShare(sim, b, closing); // spec 028 §3.2: a tenth of the profit to his manager, before the tax
                Town.TaxRules.PayFee(sim, b); // spec 040 §3.6: the season's market fee reaches the town
                Town.TaxRules.BillBusiness(sim, b, closing); // spec 022 §3.2: tax on the season's profit, from its own cash
                OwnerRules.PayProfit(sim, b, closing); // spec 028 §3.4: each outside owner's share of what is left
                ManagerRules.Report(sim, b, closing); // and his report against the target, on the profit as the books show it
                BusinessBooks.CloseSeason(sim, b, closing);
            }
            HoldingRules.AtClose(sim, closing); // the general manager: his share of the group's profit, and its report
            ShopRules.CloseSeason(sim);
            TuitionRules.AtClose(sim); // spec 028 §3.5: a season of tuition adds its skill, then the new season's pupils are enrolled
            OwnerRules.AtClose(sim); // spec 028 §3.4: what a profitable business is offered now
            ExportRules.Offer(sim); // spec 052 §3.3: and what other cities ask for
        }

        /// <summary>The worker is let go (spec 015 §3.9): they keep the season's pay, with severance after their first season; you stop if it was you.</summary>
        internal static void LetWorkerGo(Simulation sim, Business b)
        {
            People.Worker w = sim.State.People?.WorkerAt(b.Id);
            long severance = 0;
            bool family = w != null && Town.FamilyCollegeRules.IsFamily(sim, w); // your own child: no severance, and the days not worked go back (spec 049 §3.5)
            if (family) Town.FamilyCollegeRules.GiveBack(sim, b, w);
            if (w != null && !family && w.SeasonsWorked > 0)
            {
                severance = System.Math.Min(Money.MulRate(w.Wage, sim.Config.Game.People.Hand.SeveranceShare), BusinessBooks.CanSpend(sim, b));
                if (severance > 0 && BusinessBooks.Draw(sim, b, severance))
                    b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.severance", "business:" + b.Id,
                        new Posting(Account.HiredLabour, severance), new Posting(Account.Cash, -severance));
            }
            if (w != null && !family)
                HrRules.Repute(sim, w.SeasonsWorked == 0 ? sim.Config.Game.People.Reputation.ProbationLetGo : severance > 0 ? sim.Config.Game.People.Reputation.Severance : 0);
            Farm.FarmSystem.Accrue(sim);
            LoseWorker(sim, b);
            b.Worker = WorkerKind.None;
            Farm.FarmSystem.Refresh(sim); // your hours back on the farm
            if (w != null) sim.Emit(new WorkerLeft(sim.State.Clock.SimTime, b.Id, w.Id, severance));
        }

        /// <summary>
        /// After the loans are settled: each open business pays its worker the new season's wage upfront, on its overdraft if need be;
        /// past the limit the wage goes unpaid and the worker leaves (§3.10). Cash left pays the overdraft off.
        /// </summary>
        internal static void PayUpfront(Simulation sim, long closing)
        {
            if (sim.State.Businesses == null) return;
            HoldingRules.Renew(sim); // his new season's base from your own cash, or he goes
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status == BusinessStatus.Closed) continue;
                if (b.Status == BusinessStatus.Open) ManagerRules.Renew(sim, b); // spec 028 §3.2: his new season's wage upfront, or he goes
                Worker w = sim.State.People?.WorkerAt(b.Id);
                if (b.Status == BusinessStatus.Open && w != null && HrRules.Leaves(sim, w))
                {
                    LoseWorker(sim, b); // took an offer from elsewhere (spec 015 §3.7): no severance
                    sim.Emit(new WorkerLeft(sim.State.Clock.SimTime, b.Id, w.Id, 0));
                }
                else if (b.Status == BusinessStatus.Open && w != null && Town.FamilyCollegeRules.IsFamily(sim, w)) Town.FamilyCollegeRules.Renew(sim, b, w); // your own child: the usual wage into your wallet, and they stay unpaid if there is none (spec 049 §3.5)
                else if (b.Status == BusinessStatus.Open && w != null)
                {
                    long wage = Town.PolicyRules.WageFloor(sim, w.Wage, HiringRules.MarketWage(sim, b.Id)); // spec 022 §3.5: a renewal can't go below the minimum wage
                    w.Wage = wage;
                    if (BusinessBooks.CanSpend(sim, b) >= wage - w.Hr.Advance)
                    {
                        HrRules.RepayAdvance(sim, w, b.Ledger, "business:" + b.Id);
                        BusinessBooks.Draw(sim, b, wage);
                        PayWage(sim, b, wage);
                        HiringRules.Renewed(sim, w);
                    }
                    else
                    {
                        LoseWorker(sim, b);
                        sim.Emit(new WagesMissed(sim.State.Clock.SimTime, b.Id, wage));
                        HrRules.Repute(sim, sim.Config.Game.People.Reputation.Lapse);
                    }
                }
                FirmRules.Close(sim, b); // the firm's leftover mason-days go to outside contracts, then its pool refills (spec 038 §3.4)
                b.Trucks?.Close();
                b.Bus?.Close();
                b.Haul?.Close(); // the haulage season is kept for the sheet (after the firm's last carrying)
                if (b.Status == BusinessStatus.Open && b.Crewed != null) CrewRules.Renew(sim, b); // the crew's new season, upfront (spec 038 §3.1)
                if (b.Status == BusinessStatus.Open) HelperRules.Renew(sim, b); // and a shop's helpers' (ADR 0387)
                if (b.Status == BusinessStatus.Open)
                {
                    NightRules.Renew(sim, b); // spec 028 §3.8: the night worker's new season, upfront
                    People.BenefitRules.Renew(sim, b.Id); // and the season's benefits for everyone it pays
                }
                if (b.Status == BusinessStatus.Open || b.Status == BusinessStatus.Building) { ShopRules.PayRent(sim, b, sim.Period); KhataRules.PayMarketing(sim, b, sim.Period); } // the new season's pitch rent and marketing, upfront (spec 017 §3.4, 028 §3.10)
                Town.InsuranceRules.CloseBusiness(sim, b); // spec 027 §3.6: its premium from its own cash, or the policy ends
                BusinessBooks.Sweep(sim, b);
                b.Ledger.DropEntriesBefore(closing - sim.Config.Game.Ledger.RetainSeasons + 1);
            }
        }
    }
}
