using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.Core.Business
{
    /// <summary>Who buys at the shops (spec 017 §3.2): your town's households and the village's old families.</summary>
    public enum ShopGroup
    {
        Town = 0,
        Village = 1,
    }

    /// <summary>A shop's attraction to a customer group (spec 017 §3.3), part by part so the *Why?* can show each.</summary>
    public struct Attraction
    {
        public Fixed Price, Quality, Stars, Distance, Wait, Marketing, Khata, Total;

        /// <summary>The road front of your shop-house (spec 037 §3.5).</summary>
        public Fixed Front;
        public int Metres;
        public Fixed WaitMinutes;
    }

    /// <summary>
    /// Shops and customer choice (spec 017): demand by group and kind, each shop's attraction, the hour's shares and sales (stock-outs
    /// passing customers on), the stalls' morning stock, the pitch rent, the mill's area customers against the chakki, and a shop's plan.
    /// </summary>
    public static class ShopRules
    {
        private const long Hour = 3600, Day = 86_400;
        private static readonly Fixed NeutralStars = Fixed.FromRatio(5, 2);

        public static ShopDefs Defs(Simulation sim) { return sim.Config.Game.Shops; }

        // ---- demand (§3.2) ----

        /// <summary>People in a group: your town's, or the village's old families (their products: the area the village shops serve).</summary>
        private static int PeopleIn(Simulation sim, ShopGroup g, bool product)
        {
            if (g == ShopGroup.Town) return sim.State.Citizens?.Population ?? 0;
            return product ? BusinessRules.Defs(sim).CatchmentPeople : Defs(sim).VillagePeople;
        }

        /// <summary>A vegetable's or fruit's share of a person's vegetables, or zero.</summary>
        public static Fixed VegShare(Simulation sim, int good)
        {
            foreach (KeyValuePair<int, Fixed> kv in Defs(sim).VegShares) if (kv.Key == good) return kv.Value;
            return Fixed.Zero;
        }

        /// <summary>A staple's share of a person's groceries (§3.10), or zero.</summary>
        public static Fixed GroceryShare(Simulation sim, int good)
        {
            foreach (KeyValuePair<int, Fixed> kv in Defs(sim).GroceryShares) if (kv.Key == good) return kv.Value;
            return Fixed.Zero;
        }

        /// <summary>What the village shops buy of one of your products a person a day of life (spec 016 §3.9c), or zero.</summary>
        public static Fixed ProductKg(Simulation sim, int good)
        {
            foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types)
                foreach (KeyValuePair<int, Fixed> kv in t.Shops) if (kv.Key == good) return kv.Value;
            return Fixed.Zero;
        }

        /// <summary>Whether a vegetable stall's good is one of your products (pav, paneer, curd: ADR 0091 §2), not produce from your store.</summary>
        public static bool IsProduct(Simulation sim, int good) { return VegShare(sim, good) == Fixed.Zero && ProductKg(sim, good) > Fixed.Zero; }

        /// <summary>The goods customers come for at a kind of shop, in good order: chai is one (−1), cups.</summary>
        public static List<int> KindGoods(Simulation sim, ShopKind kind)
        {
            var list = new List<int>();
            if (kind == ShopKind.Chai || kind == ShopKind.Meals || BazaarRules.Is(kind)) { list.Add(-1); return list; } // cups, portions, pieces
            if (kind == ShopKind.Sweets)
            {
                foreach (KeyValuePair<int, Fixed> kv in Defs(sim).Kind(kind).References) list.Add(kv.Key);
            }
            else if (kind == ShopKind.Grocery)
            {
                foreach (KeyValuePair<int, Fixed> kv in Defs(sim).GroceryShares) list.Add(kv.Key);
            }
            else
            {
                foreach (KeyValuePair<int, Fixed> kv in Defs(sim).VegShares) list.Add(kv.Key);
                foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types)
                    if (t.Kind == ShopKind.Veg)
                        foreach (int g in t.Goods) if (!list.Contains(g) && IsProduct(sim, g)) list.Add(g);
            }
            list.Sort();
            return list;
        }

        /// <summary>
        /// A group's demand a real day (§3.2), grams (cups for chai): people × the kind's amount a person a day of life × days of life a
        /// real day; vegetables by each good's share, your products by what the village shops buy of them (ADR 0091 §2), sweets shared
        /// evenly between the sweets.
        /// </summary>
        public static long DemandPerDay(Simulation sim, ShopKind kind, ShopGroup g)
        {
            long n = 0;
            foreach (int good in KindGoods(sim, kind)) n += DemandPerDay(sim, kind, good, g);
            return n;
        }

        public static long DemandPerDay(Simulation sim, ShopKind kind, int good, ShopGroup g)
        {
            // Highway travellers eat one meal and drink one tea, shared as townspeople are (spec 043 §3.4, ADR 0284).
            long stopping = g == ShopGroup.Village && (kind == ShopKind.Meals || kind == ShopKind.Chai) ? Town.TravellerRules.PerGameDay(sim) : 0;
            if (kind == ShopKind.Meals) return MealsRules.PerDay(sim, g) + stopping; // from the households' leisure (spec 028 §3.7)
            if (BazaarRules.Is(kind) && (g == ShopGroup.Town || !BazaarRules.On(sim, kind))) return BazaarRules.TownPiecesPerDay(sim, kind); // from the households' money (spec 043 §3.8)
            ShopKindDef k = Defs(sim).Kind(kind);
            bool product = kind == ShopKind.Veg && IsProduct(sim, good);
            Fixed people = Fixed.FromInt(PeopleIn(sim, g, product)) * k.AdultShare * sim.Config.Game.Population.RealDaysPerGameDay;
            switch (kind)
            {
                case ShopKind.Chai: return (k.PerPerson * people).RoundToLong() + stopping;
                case ShopKind.Tailor:
                case ShopKind.Carpenter: return (k.PerPerson * people).RoundToLong();
                case ShopKind.Sweets: return (k.PerPerson * people).MulRatio(1000, k.References.Count).RoundToLong();
                case ShopKind.Grocery: return (k.PerPerson * GroceryShare(sim, good) * people).MulRatio(1000, 1).RoundToLong(); // the staples' shares of a person's groceries (§3.10)
                default: return ((product ? ProductKg(sim, good) : k.PerPerson * VegShare(sim, good)) * people).MulRatio(1000, 1).RoundToLong();
            }
        }

        /// <summary>The hour's share of a day's demand: customers come over the usual hours (8:00–20:00); none at other hours.</summary>
        public static long DemandThisHour(Simulation sim, ShopKind kind, int good, ShopGroup g, int hour)
        {
            ShopDefs d = Defs(sim);
            BusinessTypeDef meals = kind == ShopKind.Meals ? MealsRules.Type(sim) : null;
            if (kind == ShopKind.Meals ? !MealsRules.Sitting(meals, hour) : hour < d.OpenHour || hour >= d.CloseHour) return 0; // diners come at the two sittings
            long hourly = DemandPerDay(sim, kind, good, g) / (kind == ShopKind.Meals ? MealsRules.SittingHours(meals) : d.CloseHour - d.OpenHour);
            if (BazaarRules.Is(kind)) // a few pieces a day: spread so they add up to the day's (an hourly floor would lose them all)
            {
                long a = DemandPerDay(sim, kind, good, g), span = d.CloseHour - d.OpenHour, h = hour - d.OpenHour;
                hourly = a * (h + 1) / span - a * h / span;
            }
            Fixed rise = Town.FestivalRules.ShopRise(sim, kind) + Town.EventRules.ShopRise(sim); // spec 026 §3.1: a festival's day brings the crowd; spec 027: a viral rush, a closure
            return rise == Fixed.Zero ? hourly : System.Math.Max(0, hourly + (Fixed.FromInt((int)hourly) * rise).RoundToLong());
        }

        // ---- prices (§3.3) ----

        /// <summary>
        /// The reference price a kg (a cup for chai, good −1) at today's prices: vegetables the local market's × the retail markup, your
        /// products and snacks the trader's × the markup (ADR 0091 §2), chai and sweets their reference × the index.
        /// </summary>
        public static Fixed Reference(Simulation sim, ShopKind kind, int good)
        {
            ShopDefs d = Defs(sim);
            Fixed index = sim.State.Market.PriceIndex;
            if (kind == ShopKind.Chai && good < 0) return d.Kind(kind).Reference * index;
            if (kind == ShopKind.Meals) return MealsRules.Average(sim, MealsRules.Type(sim).Meals);
            if (BazaarRules.Is(kind)) return BazaarRules.Reference(sim, kind);
            if (kind == ShopKind.Sweets)
                foreach (KeyValuePair<int, Fixed> kv in d.Kind(kind).References) if (kv.Key == good) return kv.Value * index;
            if (kind == ShopKind.Veg && VegShare(sim, good) > Fixed.Zero) return MarketRules.Uncut(sim, sim.State.Market.Price[good], good) * d.RetailMarkup; // in a recession shoppers buy less; your price holds
            return (MarketRules.BuyRegional(sim, good) - MarketRules.TransportCost(sim, good)) * d.RetailMarkup;
        }

        /// <summary>A shop's price for a good: the reference × its price setting.</summary>
        public static Fixed Price(Simulation sim, Business b, int good) { return Reference(sim, BusinessRules.TypeOf(sim, b).Kind, good) * b.PriceFactor; }

        // ---- where (§3.3, §3.4) ----

        /// <summary>The middle of your town's houses (§3.3): the square when you have no households yet.</summary>
        public static int TownCentre(Simulation sim) { return HousesMiddle(sim) ?? Defs(sim).SquareTile; }

        /// <summary>
        /// The middle of your land for the mill's area (ADR 0091 §3, owner 2026-11-05): the area's farm families live round your land, so
        /// the middle of your houses, or your yard before you have any.
        /// </summary>
        public static int LandCentre(Simulation sim)
        {
            int? houses = HousesMiddle(sim);
            if (houses.HasValue) return houses.Value;
            foreach (Land.Tile t in sim.State.Land.Tiles) if (t.Terrain == Terrain.Yard) return t.Id;
            return Defs(sim).SquareTile;
        }

        private static int? HousesMiddle(Simulation sim)
        {
            // Kept while the time and every household's home are the same (a cheap key: the homes' ids summed with their count).
            ShopsState s = sim.State.Shops;
            long homes = 0;
            if (sim.State.Citizens != null)
                foreach (People.Household h in sim.State.Citizens.Households) homes = homes * 31 + h.HomeId + 1;
            if (s != null && s.CentreAt == sim.State.Clock.SimTime && s.CentreHomes == homes) return s.CentreTile < 0 ? (int?)null : s.CentreTile;
            int? middle = WorkOutMiddle(sim);
            if (s != null)
            {
                s.CentreAt = sim.State.Clock.SimTime;
                s.CentreHomes = homes;
                s.CentreTile = middle ?? -1;
            }
            return middle;
        }

        private static int? WorkOutMiddle(Simulation sim)
        {
            Definitions.MapDef map = sim.Config.Game.Map;
            long x = 0, y = 0, n = 0;
            if (sim.State.Citizens != null)
                foreach (People.Household h in sim.State.Citizens.Households)
                {
                    Land.Building home = sim.State.Land.FindBuilding(h.HomeId);
                    if (home == null) continue;
                    x += map.X(home.TileId);
                    y += map.Y(home.TileId);
                    n++;
                }
            if (n == 0) return null;
            int middle = map.TileAt((int)(x / n), (int)(y / n));
            return middle < 0 ? (int?)null : middle;
        }

        /// <summary>Metres between two tiles: an acre is 100 m, Manhattan.</summary>
        public static int Between(Simulation sim, int from, int to)
        {
            Definitions.MapDef map = sim.Config.Game.Map;
            return (System.Math.Abs(map.X(from) - map.X(to)) + System.Math.Abs(map.Y(from) - map.Y(to))) * Defs(sim).MetresPerAcre;
        }

        public static int Centre(Simulation sim, ShopGroup g) { return g == ShopGroup.Town ? TownCentre(sim) : Defs(sim).SquareTile; }

        /// <summary>Metres from a group's centre to a tile (an acre is 100 m, Manhattan), or to a place off the map past the square.</summary>
        public static int Metres(Simulation sim, ShopGroup g, int tile, int offMapMetres = 0)
        {
            int metres = Between(sim, Centre(sim, g), tile < 0 ? Defs(sim).SquareTile : tile) + (tile < 0 ? offMapMetres : 0);
            // A group living near a bus road shops as if next door (spec 039 §3.6); the old village is along its lane (G14).
            BusCompanyDef bus = BusRules.Def(sim);
            bool rides = bus != null && (g == ShopGroup.Village ? BusRules.Served(sim, BusRules.Road(sim, bus.OldVillageRoad)) : BusRules.Near(sim, Centre(sim, g)));
            return rides && !(tile < 0 && offMapMetres > 0) ? System.Math.Min(metres, 100) : metres; // a shop off the map is on none of your roads
        }

        /// <summary>Minutes in the queue (§3.3) from last hour's customers over what it could serve: 10 × max(0, load − 0.8) ÷ 0.2.</summary>
        public static Fixed WaitMinutes(long arrivals, long capacity)
        {
            if (capacity <= 0 || arrivals <= 0) return Fixed.Zero;
            Fixed over = Fixed.FromRatio(arrivals, capacity) - Fixed.FromRatio(4, 5);
            return over <= Fixed.Zero ? Fixed.Zero : over * Fixed.FromInt(50);
        }

        /// <summary>
        /// The attraction (§3.3): max(floor, 1 + wPrice × (1 − price ÷ reference) + wQuality × (quality − 1) + wStars × (stars − 2.5) ÷ 2.5
        /// − wDistance × metres ÷ 100 − wWait × wait ÷ 10 minutes).
        /// </summary>
        public static Attraction Attract(Simulation sim, Fixed priceFactor, int quality, Fixed stars, int metres, Fixed waitMinutes, Fixed marketing = default(Fixed), Fixed khata = default(Fixed), Fixed front = default(Fixed))
        {
            ShopDefs d = Defs(sim);
            var a = new Attraction
            {
                Price = d.WPrice * (Fixed.One - priceFactor),
                Quality = d.WQuality * Fixed.FromInt(quality - 1),
                Stars = d.WStars * (stars - NeutralStars) / NeutralStars,
                Distance = -d.WDistance.MulRatio(metres, 100),
                Wait = -d.WWait.MulRatio(1, 10) * waitMinutes,
                Marketing = marketing, Khata = khata, Front = front,
                Metres = metres, WaitMinutes = waitMinutes,
            };
            Fixed total = Fixed.One + a.Price + a.Quality + a.Stars + a.Distance + a.Wait + a.Marketing + a.Khata + a.Front;
            a.Total = total < d.AttractionFloor ? d.AttractionFloor : total;
            return a;
        }

        /// <summary>Your shop's attraction to a group now: marketing lifts it for both groups, khata for your town's low-income regulars (§3.10).</summary>
        public static Attraction Attract(Simulation sim, Business b, ShopGroup g)
        {
            return Attract(sim, b.PriceFactor, b.Quality, b.Stars, Metres(sim, g, b.TileId), WaitMinutes(b.LastArrivals, b.LastCapacity), b.MarketLift, g == ShopGroup.Town ? b.KhataLiftNow : Fixed.Zero, Front(sim, b));
        }

        // A passing trade: every shop-house fronts a road, so your shop in one draws a little more (spec 037 §3.5); so does any shop of yours on an acre by a road (ADR 0387).
        private static Fixed Front(Simulation sim, Business b) { return b.Pitch >= 0 ? Fixed.Zero : FrontAt(sim, b.TileId); }

        /// <summary>What a road before its acre adds to a shop's attraction, or 0: a pitch in the square has the square itself.</summary>
        public static Fixed FrontAt(Simulation sim, int tile)
        {
            HomesDef d = Town.FlatRules.Def(sim);
            return d == null || tile < 0 || tile == Defs(sim).SquareTile || !Town.ShopHouseRules.RoadFront(sim, tile) ? Fixed.Zero : d.RoadFrontScore;
        }

        // ---- two small shops on an acre (ADR 0387) ----

        /// <summary>The shops that need only half an acre: every shop but the restaurant, which has its tables.</summary>
        public static bool Small(BusinessTypeDef t) { return t.IsShop && !t.IsMeals; }

        /// <summary>Whether a small shop fits beside the one that stands on this acre alone.</summary>
        public static bool RoomBeside(Simulation sim, BusinessTypeDef t, int tile)
        {
            List<Business> there = sim.State.Businesses.AllOn(tile);
            return Small(t) && there.Count == 1 && there[0].SecondTile < 0 && Small(BusinessRules.TypeOf(sim, there[0]));
        }

        /// <summary>The free place on an acre: the first, or the one its other shop leaves.</summary>
        internal static int FreeSpot(Simulation sim, int tile)
        {
            List<Business> there = sim.State.Businesses.AllOn(tile);
            return there.Count == 0 ? 0 : 1 - there[0].Spot;
        }

        /// <summary>A shop's attraction to a household at a home tile, without khata's own lift (who its regulars are, §3.10).</summary>
        internal static Fixed AttractFrom(Simulation sim, Outlet o, int from)
        {
            ShopDefs d = Defs(sim);
            if (o.B != null)
                return Attract(sim, o.B.PriceFactor, o.B.Quality, o.B.Stars, Between(sim, from, o.B.TileId < 0 ? d.SquareTile : o.B.TileId), WaitMinutes(o.B.LastArrivals, o.B.LastCapacity), o.B.MarketLift, default(Fixed), Front(sim, o.B)).Total;
            Rival r = o.R;
            if (r.Mall) return Fixed.Zero; // nobody is a regular of the mall
            int tile = r.Newcomer ? d.SquareTile : d.Rivals[r.Def].Tile < 0 ? d.SquareTile : d.Rivals[r.Def].Tile;
            int off = r.Newcomer ? (r.Pitch >= 0 ? 0 : d.CartMetres) : d.Rivals[r.Def].Tile < 0 ? d.Rivals[r.Def].Metres : 0;
            return Attract(sim, r.PriceFactor, RivalQuality(sim, r), r.Stars, Between(sim, from, tile) + off, WaitMinutes(r.LastArrivals, RivalCapacity(sim, r))).Total;
        }

        /// <summary>A rival's attraction to a group now: the village's on its place, a newcomer on a pitch or as the cart by the square.</summary>
        public static Attraction Attract(Simulation sim, Rival r, ShopGroup g)
        {
            if (r.Mall) return new Attraction(); // it takes its share of the customers before the others are compared (Share)
            return Attract(sim, r.PriceFactor, RivalQuality(sim, r), r.Stars, RivalMetres(sim, r, g), WaitMinutes(r.LastArrivals, RivalCapacity(sim, r)));
        }

        /// <summary>A rival's attraction on a usual day, nobody waiting: what a plan reckons with, so last hour's queue doesn't swing it (ADR 0387).</summary>
        private static Fixed Steady(Simulation sim, Rival r, ShopGroup g)
        {
            return r.Mall ? Fixed.Zero : Attract(sim, r.PriceFactor, RivalQuality(sim, r), r.Stars, RivalMetres(sim, r, g), Fixed.Zero).Total;
        }

        /// <summary>A good's price at a stall over the year, as <see cref="Reference"/> has it today: produce at the market's usual price, products at the trader's, × the markup.</summary>
        private static Fixed YearReference(Simulation sim, ShopKind kind, int good)
        {
            if (kind == ShopKind.Veg && VegShare(sim, good) > Fixed.Zero) return MarketRules.YearPrice(sim, good) * Defs(sim).RetailMarkup;
            return kind == ShopKind.Veg || kind == ShopKind.Grocery ? YearFloor(sim, good) * Defs(sim).RetailMarkup : Reference(sim, kind, good);
        }

        private static Fixed YearFloor(Simulation sim, int good) { return MarketRules.YearPrice(sim, good) - MarketRules.TransportCost(sim, good); }

        public static int RivalQuality(Simulation sim, Rival r) { return r.Mall ? 1 : r.Newcomer ? Defs(sim).NewcomerQuality : Defs(sim).Rivals[r.Def].Quality; }

        /// <summary>A rival's customers a real hour (cups or grams), 0 for no limit: a newcomer's tea or vegetable cart serves whoever comes, its food cart so many meals (ADR 0284).</summary>
        public static long RivalCapacity(Simulation sim, Rival r) { return r.Mall ? 0 : !r.Newcomer ? Defs(sim).Rivals[r.Def].CapacityPerHour : r.Kind == ShopKind.Meals ? Defs(sim).NewcomerMealsPerHour : 0; }

        /// <summary>Metres from a group to a rival: a newcomer on a pitch stands in the square, its cart <c>cartMetres</c> beyond it.</summary>
        public static int RivalMetres(Simulation sim, Rival r, ShopGroup g)
        {
            if (r.Mall) return Metres(sim, g, MallRules.Of(sim)?.TileId ?? -1);
            if (!r.Newcomer) return Metres(sim, g, Defs(sim).Rivals[r.Def].Tile, Defs(sim).Rivals[r.Def].Metres);
            return Metres(sim, g, -1, r.Pitch >= 0 ? 0 : Defs(sim).CartMetres);
        }

        /// <summary>A rival open this hour: the village's by its hours, a newcomer by the village's shop hours.</summary>
        public static bool RivalOpen(Simulation sim, Rival r, int hour)
        {
            if (r.Mall)
            {
                Business mall = MallRules.Of(sim);
                return mall != null && !mall.Mall.Dark && BusinessRules.OpenAt(sim, mall, hour) && (r.Kind != ShopKind.Meals || MealsRules.Sitting(MealsRules.Type(sim), hour));
            }
            if (!r.Newcomer) return RivalOpen(Defs(sim).Rivals[r.Def], hour);
            if (r.Kind == ShopKind.Meals) return MealsRules.Sitting(MealsRules.Type(sim), hour);
            return hour >= Defs(sim).OpenHour && hour < Defs(sim).CloseHour;
        }

        /// <summary>A shop's most this hour: its rate × its worker's share (spec 015 §3.4), cups or grams.</summary>
        public static long Capacity(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            People.Worker w = BusinessRules.HiredWorker(sim, b);
            long rate = (w == null ? t.CapacityPerHour : People.WorkRules.RelativeOutput(sim, w).MulRatio(t.CapacityPerHour, 1).RoundToLong()) + HelperRules.AtWork(b) * t.CapacityPerHour; // its helpers beside them (ADR 0387)
            return Stocked(t) || t.IsMeals || BazaarRules.Is(t.Kind) ? ManagerRules.Scale(sim, b, rate) : rate; // a stall's or a kitchen's mis-set day is a stock-out (spec 028 §3.2); a maker's is cut where it makes
        }

        /// <summary>A shop's price as a share of the reference and its quality (US-121), as <c>SetShop</c> and a manager's style set them: the same cups a day when the tea stall changes quality.</summary>
        internal static void SetLook(Simulation sim, Business b, Fixed priceFactor, int quality)
        {
            b.PriceFactor = priceFactor;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (BazaarRules.Is(t.Kind)) quality = 1; // one grade (ADR 0303), whatever a manager's style says
            if (quality != b.Quality && t.TakesMilk) b.OwnPerDay = b.OwnPerDay * t.CupMl(quality) / t.CupMl(b.Quality);
            b.Quality = quality;
        }

        public static bool RivalOpen(RivalDef d, int hour) { return hour >= d.OpenHour && hour < d.CloseHour; }

        // ---- the mill and the chakki (§3.6) ----

        /// <summary>
        /// The area's share that grinds at your mill (§3.6): your attraction at your fee (against the chakki's as the reference), quality,
        /// stars and distance from the middle of your land (ADR 0091 §3), over yours and the chakki's (1.5 km away). Without shops content,
        /// spec 016's cliff.
        /// </summary>
        public static Fixed MillShare(Simulation sim, Fixed fee, int quality, Fixed stars, int tile)
        {
            BusinessDefs bd = BusinessRules.Defs(sim);
            ShopDefs d = Defs(sim);
            if (d == null) return fee <= bd.NextVillageFee + bd.FeeTolerance ? Fixed.One : Fixed.Zero;
            Fixed factor = bd.NextVillageFee == Fixed.Zero ? Fixed.One : fee / bd.NextVillageFee;
            int metres = tile < 0 ? 0 : Between(sim, LandCentre(sim), tile);
            Fixed yours = Attract(sim, factor, quality, stars, metres, Fixed.Zero).Total;
            return yours / (yours + Chakki(sim).Total);
        }

        public static Fixed MillShare(Simulation sim, Business b) { return MillShare(sim, b.Fee, b.Quality, b.Stars, b.TileId); }

        /// <summary>The chakki's attraction (§3.6): its fee is the reference, its quality and stars, 1.5 km from the middle of your land.</summary>
        public static Attraction Chakki(Simulation sim)
        {
            ShopDefs d = Defs(sim);
            return Attract(sim, Fixed.One, d.ChakkiQuality, d.ChakkiStars, d.ChakkiMetres, Fixed.Zero);
        }

        /// <summary>Your mill's attraction to the area, part by part (its *Why?*).</summary>
        public static Attraction MillAttraction(Simulation sim, Business b)
        {
            BusinessDefs bd = BusinessRules.Defs(sim);
            Fixed factor = bd.NextVillageFee == Fixed.Zero ? Fixed.One : b.Fee / bd.NextVillageFee;
            return Attract(sim, factor, b.Quality, b.Stars, Between(sim, LandCentre(sim), b.TileId), Fixed.Zero);
        }

        // ---- the hour (§3.3, §3.8) ----

        /// <summary>A shop open this hour: one of yours or a rival, with what's left of its rate.</summary>
        internal sealed class Outlet
        {
            public Business B;
            public Rival R;
            public long CapLeft;
            public long Capacity;
            public long Arrivals, Served, Amount;

            /// <summary>What it sold your town this hour (money), and its khata regulars (§3.10) when khata is on.</summary>
            public long TownAmount;
            public KhataStanding Standing;
        }

        private static readonly ShopKind[] HourKinds = { ShopKind.Veg, ShopKind.Chai, ShopKind.Sweets, ShopKind.Meals, ShopKind.Grocery, ShopKind.Tailor, ShopKind.Carpenter };

        /// <summary>
        /// The hour's customers (§3.3, §3.8), after the market and the businesses' hour: for each kind of shop, each good and each group,
        /// the hour's demand at the shops' mean price is shared by attraction among the shops open with it in stock; a shop out of stock or
        /// full passes the rest of its share on; what nobody serves is lost. Your shops first by id, then the rivals.
        /// </summary>
        internal static void Hourly(Simulation sim)
        {
            ShopsState s = sim.State.Shops;
            if (s == null || sim.State.Businesses == null) return;
            long start = sim.State.Clock.SimTime - Hour;
            NewDay(sim, start / Day);
            int hour = (int)(start % Day / Hour);
            List<Rival> rivals = s.All();
            foreach (ShopKind kind in HourKinds)
            {
                if (BazaarRules.Is(kind) && !BazaarRules.On(sim, kind)) continue;
                if (kind == ShopKind.Meals && !MealsRules.Running(sim)) continue; // diners are worked out once a restaurant of yours is open
                if (kind == ShopKind.Grocery && !Kirana(sim)) continue; // and the village grocer's staples compete once a kirana of yours is open
                var outlets = new List<Outlet>();
                foreach (Business b in sim.State.Businesses.Businesses)
                    if (b.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, b).Kind == kind && BusinessRules.OpenAt(sim, b, hour))
                    {
                        if (BazaarRules.Is(kind)) BazaarRules.Stock(sim, b, BusinessRules.TypeOf(sim, b));
                        long cap = Capacity(sim, b);
                        outlets.Add(new Outlet { B = b, CapLeft = cap, Capacity = cap });
                    }
                foreach (Rival r in rivals)
                {
                    long cap = RivalCapacity(sim, r);
                    if (r.Kind == kind && RivalOpen(sim, r, hour)) outlets.Add(new Outlet { R = r, CapLeft = cap > 0 ? cap : long.MaxValue, Capacity = cap });
                }
                KhataRules.Prepare(sim, outlets); // spec 028 §3.10: who is a regular of which shop, and what khata lifts
                Fixed cover = Fixed.Zero;
                foreach (Outlet o in outlets) if (o.B != null) cover += o.B.KhataCover;
                if (outlets.Count > 0)
                    foreach (int good in KindGoods(sim, kind))
                        foreach (ShopGroup g in Groups)
                        {
                            long demand = DemandThisHour(sim, kind, good, g, hour);
                            if (g == ShopGroup.Town && kind == ShopKind.Carpenter && hour >= Defs(sim).OpenHour && hour < Defs(sim).CloseHour)
                            {
                                demand += s.MoveInPieces; // families' orders (ADR 0302)
                                s.MoveInPieces = 0;
                            }
                            if (g == ShopGroup.Town && cover > Fixed.Zero) demand += (Defs(sim).KhataKilos * cover).MulRatio(demand, 1).RoundToLong(); // low-income regulars on khata buy a tenth more
                            Share(sim, s, kind, good, g, demand, outlets);
                        }
                foreach (Outlet o in outlets) Close(sim, o);
                foreach (Business b in sim.State.Businesses.Businesses) // a shop shut this hour has no queue next hour
                    if (b.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, b).Kind == kind && !outlets.Exists(o => o.B == b)) b.LastArrivals = b.LastCapacity = 0;
                foreach (Rival r in rivals) if (r.Kind == kind && !outlets.Exists(o => o.R == r)) r.LastArrivals = 0;
            }
        }

        /// <summary>The shops of a kind a customer could choose between, whatever the hour: yours open, then the rivals (a view's khata standing, §3.10).</summary>
        internal static List<Outlet> OutletsOf(Simulation sim, ShopKind kind)
        {
            var list = new List<Outlet>();
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, b).Kind == kind) list.Add(new Outlet { B = b });
            foreach (Rival r in sim.State.Shops.All()) if (r.Kind == kind) list.Add(new Outlet { R = r });
            return list;
        }

        /// <summary>A kirana of yours is open (the village grocer's staples compete with it, and with nothing before).</summary>
        public static bool Kirana(Simulation sim)
        {
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, b).Kind == ShopKind.Grocery) return true;
            return false;
        }

        /// <summary>
        /// A new day: yesterday's stars for your shops and your mill (§3.5), then the day's figures start again; your town's buying at your
        /// stalls moves to yesterday's.
        /// </summary>
        internal static void NewDay(Simulation sim, long day)
        {
            ShopsState s = sim.State.Shops;
            if (s.Day == day) return;
            s.Day = day;
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status == BusinessStatus.Open && Rated(BusinessRules.TypeOf(sim, b))) Rate(sim, b);
                b.OpenToday = false;
                HelperRules.NewDay(b);
            }
            System.Array.Copy(s.TownToday, s.TownYesterday, s.TownToday.Length);
            System.Array.Clear(s.TownToday, 0, s.TownToday.Length);
            System.Array.Clear(s.LostToday, 0, s.LostToday.Length);
            foreach (Rival r in s.All()) r.CustomersToday = 0;
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                b.CustomersToday = 0;
                b.ServedToday = 0;
            }
        }

        /// <summary>What a shop can serve of a good now: its rate left, its stock (cups: its milk).</summary>
        private static long Limit(Simulation sim, Outlet o, ShopKind kind, int good)
        {
            if (o.R != null) return o.CapLeft;
            if (kind == ShopKind.Meals) return System.Math.Min(o.CapLeft, MealsRules.Afford(sim, o.B)); // the kitchen cooks what its cash can pay for
            BusinessTypeDef t = BusinessRules.TypeOf(sim, o.B);
            if (BazaarRules.Is(kind)) return System.Math.Min(o.CapLeft, BazaarRules.CanMake(sim, o.B, t));
            long stock = kind == ShopKind.Chai ? Milk(sim, o.B) / t.CupMl(o.B.Quality) : o.B.Stock[good];
            return System.Math.Min(o.CapLeft, stock);
        }

        /// <summary>A tea stall's milk of every kind, ml.</summary>
        public static long Milk(Simulation sim, Business b)
        {
            long ml = 0;
            var kinds = sim.Config.Game.Livestock?.Animals;
            if (kinds == null) return 0;
            foreach (Definitions.AnimalDef k in kinds)
            {
                int g = sim.Config.Game.Market.IndexOf("milk_" + k.Id);
                if (g >= 0) ml += b.Stock[g];
            }
            return ml;
        }

        private static Fixed PriceFactor(Outlet o) { return o.B != null ? o.B.PriceFactor : o.R.PriceFactor; }

        /// <summary>One good's hour for one group: the price response, the shares, the stock-outs, the sales.</summary>
        private static void Share(Simulation sim, ShopsState s, ShopKind kind, int good, ShopGroup g, long demand, List<Outlet> all)
        {
            if (demand <= 0) return;
            var open = new List<Outlet>();
            var attraction = new List<Fixed>();
            foreach (Outlet o in all)
            {
                if (Limit(sim, o, kind, good) <= 0) continue;
                open.Add(o);
                attraction.Add(o.B != null ? Attract(sim, o.B, g).Total : Attract(sim, o.R, g).Total);
            }
            if (open.Count == 0)
            {
                s.LostToday[(int)kind] += demand;
                s.LostSeason[(int)kind] += demand;
                return;
            }
            int inMall = open.FindIndex(o => o.R != null && o.R.Mall);
            if (inMall >= 0)
            {
                // The mall's supermarket or food court (spec 051 §3.4): its part of the customers wherever it stands, the rest choose among the others as before.
                Fixed others = Fixed.Zero, part = MallRules.Def(sim, MallRules.Of(sim)).RivalShare;
                foreach (Fixed a in attraction) others += a;
                attraction[inMall] = others == Fixed.Zero ? Fixed.One : others * part / (Fixed.One - part);
            }
            // The price response (§3.2): fewer buy when the shops' mean price (by attraction) is above the reference.
            Fixed sum = Fixed.Zero, weighted = Fixed.Zero;
            for (int i = 0; i < open.Count; i++)
            {
                sum += attraction[i];
                weighted += attraction[i] * PriceFactor(open[i]);
            }
            Fixed mean = weighted / sum;
            // The market fee is part of what a shopper pays, at every stall alike (spec 040 §3.6): it lowers what is bought, not who is picked. Daily staples are free of it.
            Fixed fee = kind != ShopKind.Grocery && sim.State.Treasury != null ? sim.State.Treasury.MarketRate : Fixed.Zero;
            if (fee > Fixed.Zero) mean *= Fixed.One + fee;
            long total = mean == Fixed.One ? demand : Fixed.Pow(Fixed.One / mean, Defs(sim).Kind(kind).Elasticity).MulRatio(demand, 1).RoundToLong();

            // Shares by attraction, the remainder to the first; a shop that can't take its share passes the rest to those still serving.
            var got = new long[open.Count];
            var full = new bool[open.Count];
            long left = total;
            for (int round = 0; round < open.Count && left > 0; round++)
            {
                Fixed active = Fixed.Zero;
                int first = -1;
                for (int i = 0; i < open.Count; i++)
                    if (!full[i])
                    {
                        active += attraction[i];
                        if (first < 0) first = i;
                    }
                if (first < 0) break;
                var share = new long[open.Count];
                long given = 0;
                for (int i = 0; i < open.Count; i++)
                    if (!full[i])
                    {
                        share[i] = (attraction[i] / active).MulRatio(left, 1).FloorToLong();
                        given += share[i];
                    }
                share[first] += left - given;
                if (round == 0)
                    for (int i = 0; i < open.Count; i++) open[i].Arrivals += share[i]; // the customers who chose it, for its queue and its figures
                bool passed = false;
                long served = 0;
                for (int i = 0; i < open.Count; i++)
                {
                    if (full[i]) continue;
                    long can = Limit(sim, open[i], kind, good) - got[i];
                    long take = System.Math.Min(share[i], can);
                    got[i] += take;
                    served += take;
                    if (take < share[i]) { full[i] = true; passed = true; }
                }
                left -= served;
                if (!passed) break;
            }
            s.LostToday[(int)kind] += left;
            s.LostSeason[(int)kind] += left;
            for (int i = 0; i < open.Count; i++)
            {
                Outlet o = open[i];
                if (got[i] <= 0) continue;
                o.CapLeft -= got[i];
                o.Served += got[i];
                if (o.B != null)
                {
                    long sold = Sell(sim, o.B, kind, good, got[i]);
                    o.Amount += sold;
                    if (fee > Fixed.Zero) o.B.FeeHeld += Sim.Core.Finance.Money.MulRate(sold, fee); // paid on top of the price: never your sales
                    if (g == ShopGroup.Town) o.TownAmount += sold;
                    if (g == ShopGroup.Town && kind == ShopKind.Veg) s.TownToday[good] += got[i];
                }
            }
        }

        /// <summary>The hour's figures kept for the next hour's queue and today's and this season's counts.</summary>
        private static void Close(Simulation sim, Outlet o)
        {
            if (o.R != null)
            {
                o.R.LastArrivals = o.Arrivals;
                o.R.CustomersToday += o.Arrivals;
                o.R.SeasonServed += o.Served;
                return;
            }
            Business b = o.B;
            b.LastArrivals = o.Arrivals;
            b.LastCapacity = o.Capacity;
            b.CustomersToday += o.Arrivals;
            b.ServedToday += o.Served;
            b.SeasonCustomers += o.Arrivals;
            b.SeasonServed += o.Served;
            b.SeasonAtPrice += b.PriceFactor.MulRatio(o.Served, 1).RoundToLong();
            KhataRules.Credit(sim, o);
            BusinessBooks.Sweep(sim, b);
            if (o.Arrivals > 0) sim.Emit(new ShopSales(sim.State.Clock.SimTime, b.Id, o.Arrivals, o.Served, o.Amount));
        }

        /// <summary>
        /// Sells <paramref name="q"/> grams of a good (cups of chai) at the shop's price: its sales and cost of goods. A cup takes its milk
        /// (the dearest kind first) and its tea and sugar; a share of cups take a snack from its stock at the snack's price.
        /// </summary>
        private static long Sell(Simulation sim, Business b, ShopKind kind, int good, long q)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (kind == ShopKind.Meals) return MealsRules.Sell(sim, b, t, q);
            if (BazaarRules.Is(kind)) return BazaarRules.Sell(sim, b, t, q);
            if (kind != ShopKind.Chai)
            {
                long amount = BusinessRules.SalePrice(sim, b, MarketRules.Value(sim, good, q, Price(sim, b, good)));
                BusinessRules.Sold(sim, b, good, q, amount);
                return amount;
            }
            long now = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            long cups = BusinessRules.SalePrice(sim, b, Money.Value(q, Price(sim, b, -1), 1));
            if (cups > 0) b.Ledger.Post(now, sim.Period, "ledger.sales", reference, new Posting(Account.Cash, cups), new Posting(Account.Sales, -cups));
            long milk = q * t.CupMl(b.Quality);
            foreach (int g in MilkGoods(sim))
            {
                long use = System.Math.Min(milk, b.Stock[g]);
                if (use <= 0) continue;
                Use(sim, b, g, use);
                milk -= use;
            }
            long supplies = Money.Value(q, t.CupSupplies * sim.State.Market.PriceIndex * BusinessRules.CostFactor(sim, b), 1);
            BusinessBooks.Draw(sim, b, supplies);
            if (supplies > 0) b.Ledger.Post(now, sim.Period, "ledger.supplies", reference, new Posting(Account.CostOfGoodsSold, supplies), new Posting(Account.Cash, -supplies));
            long snacks = Defs(sim).Kind(kind).SnackShare.MulRatio(q, 1).FloorToLong() * t.SnackGrams, total = cups;
            foreach (int g in t.Goods)
            {
                long take = System.Math.Min(snacks, b.Stock[g]);
                if (take <= 0) continue;
                long amount = BusinessRules.SalePrice(sim, b, MarketRules.Value(sim, g, take, Reference(sim, ShopKind.Veg, g) * b.PriceFactor));
                BusinessRules.Sold(sim, b, g, take, amount);
                total += amount;
                snacks -= take;
            }
            return total;
        }

        /// <summary>The milk goods, the dearest first (buffalo's).</summary>
        private static List<int> MilkGoods(Simulation sim)
        {
            var list = new List<int>();
            var kinds = sim.Config.Game.Livestock?.Animals;
            if (kinds == null) return list;
            var order = new List<int>();
            for (int k = 0; k < kinds.Count; k++) if (!kinds[k].Draught) order.Add(k);
            order.Sort((x, y) => { int c = Livestock.LivestockRules.MilkPrice(sim, y).CompareTo(Livestock.LivestockRules.MilkPrice(sim, x)); return c != 0 ? c : x.CompareTo(y); });
            foreach (int k in order) list.Add(sim.Config.Game.Market.IndexOf("milk_" + kinds[k].Id));
            return list;
        }

        /// <summary>Stock used up in what's sold, at its cost.</summary>
        internal static long Use(Simulation sim, Business b, int good, long grams)
        {
            long cost = (long)((System.Numerics.BigInteger)b.StockCost[good] * grams / b.Stock[good]);
            b.Stock[good] -= grams;
            b.StockCost[good] -= cost;
            if (cost > 0) b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.costOfGoods", "business:" + b.Id, new Posting(Account.CostOfGoodsSold, cost), new Posting(Account.BusinessStock, -cost));
            return cost;
        }

        // ---- the morning (§5 SetStallGoods) ----

        // ---- quality and stars (§3.5, ADR 0092) ----

        /// <summary>Whether a business earns stars: the shops and the mill (the bakery and dairy sell at the morning round, chosen by nobody).</summary>
        public static bool Rated(BusinessTypeDef t) { return !t.IsKiln && !t.IsTuition && !t.IsDairyFarm && !t.IsClinic && !t.IsHotel && !t.IsMall && !t.IsIt && !t.IsExport && (t.IsShop || !t.ByRecipe); }

        /// <summary>Whether it keeps nothing overnight: good quality at the vegetable stall and the sweet shop.</summary>
        public static bool Fresh(BusinessTypeDef t, Business b) { return b.Quality == 2 && t.GoodFresh; }

        /// <summary>Its price as a share of the reference: a shop's setting, the mill's fee over the chakki's.</summary>
        public static Fixed PriceShare(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (t.IsShop || t.IsHardware) return b.PriceFactor;
            Fixed chakki = BusinessRules.Defs(sim).NextVillageFee;
            return chakki == Fixed.Zero ? Fixed.One : b.Fee / chakki;
        }

        /// <summary>Value for money's part of a day's score: full at or below the reference, nothing at <c>valueGoneAbove</c> above it.</summary>
        public static Fixed ValuePart(Simulation sim, Business b)
        {
            ShopDefs d = Defs(sim);
            Fixed over = PriceShare(sim, b) - Fixed.One;
            if (over <= Fixed.Zero) return d.ScoreValue;
            if (over >= d.ValueGoneAbove) return Fixed.Zero;
            return d.ScoreValue * (Fixed.One - over / d.ValueGoneAbove);
        }

        /// <summary>The served share so far today: what it served of those who chose it (all, if nobody came).</summary>
        public static Fixed ServedShare(Business b) { return b.CustomersToday > 0 ? Fixed.FromRatio(b.ServedToday, b.CustomersToday) : Fixed.One; }

        /// <summary>A day's score on the stars' scale (0–5): served share × 2 + quality + value, over the best day's.</summary>
        public static Fixed DayScore(Simulation sim, Business b, Fixed served)
        {
            ShopDefs d = Defs(sim);
            Fixed best = d.ScoreServed + d.ScoreGood + d.ScoreValue;
            Fixed raw = served * d.ScoreServed + (b.Quality == 2 ? d.ScoreGood : d.ScoreStandard) + ValuePart(sim, b);
            return raw * Fixed.FromInt(5) / best;
        }

        /// <summary>
        /// Yesterday's stars: a tenth of the way to its day score. A day it never opened scores as if it served nobody, but the first such
        /// day in a row is forgiven (everyone has a day of personal work or an emergency: owner, 2026-11-05).
        /// </summary>
        private static void Rate(Simulation sim, Business b)
        {
            ShopDefs d = Defs(sim);
            Fixed served;
            if (!b.OpenToday)
            {
                b.ShutDays++;
                if (b.ShutDays <= d.ForgivenShutDays) return;
                served = Fixed.Zero;
            }
            else
            {
                b.ShutDays = 0;
                served = ServedShare(b);
            }
            Fixed stars = b.Stars + d.StarsStep * (DayScore(sim, b, served) - b.Stars);
            b.Stars = stars < Fixed.Zero ? Fixed.Zero : stars > Fixed.FromInt(5) ? Fixed.FromInt(5) : stars;
        }

        /// <summary>Whether a business is a stall that's stocked each morning (the vegetable stall, the tea stall's snacks), not one that makes its goods.</summary>
        public static bool Stocked(BusinessTypeDef t) { return t.IsShop && !t.ByRecipe && !t.IsMeals && !BazaarRules.Is(t.Kind); }

        /// <summary>
        /// The stalls' 6:00 round, before your bakery and dairy sell to the village shops (§5, ADR 0091 §2): what's left from yesterday
        /// spoils by its rate, then each good is filled up to its amount a day, produce from your store at today's market price (an
        /// internal sale: the farm's sales), your products from your businesses at the trader's price, else (if allowed) the market's at
        /// its import price. Returns the grams of each good taken from your businesses (the village shops buy that much less).
        /// </summary>
        internal static long[] Stock(Simulation sim)
        {
            var took = new long[sim.Config.Game.Market.Goods.Count];
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                if (b.Status != BusinessStatus.Open || !Stocked(t)) continue;
                foreach (int g in t.Goods)
                    if (b.Stock[g] > 0) BusinessRules.Spoil(sim, b, g, Fresh(t, b) ? b.Stock[g] : sim.Config.Game.Market.Goods[g].SpoilagePerDay.MulRatio(b.Stock[g], 1).RoundToLong()); // good: nothing kept overnight
                if (!BusinessRules.Staffed(sim, b)) continue; // nobody to take it out today
                Fill(sim, b, took);
            }
            return took;
        }

        /// <summary>
        /// A stall's first stock on a day it missed the 6:00 round (it opened, or someone first came to work it, later that day: ADR 0091
        /// §4, owner 2026-11-05): its goods by the morning's rules and, for the tea stall, neighbours' milk up to its milk a day (your
        /// herd's went to the co-op at 6:00). Before 6:00, or once it has shut for the day, it waits for the morning round.
        /// </summary>
        internal static void FirstStock(Simulation sim, long day)
        {
            int hour = MarketRules.HourOfDay(sim);
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                if (b.Status != BusinessStatus.Open || !Stocked(t) || b.StockedDay == day || hour >= b.CloseHour || !BusinessRules.Staffed(sim, b)) continue;
                if (t.TakesMilk && b.BuyFromMarket && b.OwnPerDay > Milk(sim, b)) BusinessRules.Neighbours(sim, b, b.OwnPerDay - Milk(sim, b));
                Fill(sim, b, new long[sim.Config.Game.Market.Goods.Count]);
            }
        }

        /// <summary>Fills each of a stall's goods up to its amount a day: produce from your store, products from yours, else the market's.</summary>
        private static void Fill(Simulation sim, Business b, long[] took)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            foreach (int g in t.Goods)
            {
                long need = b.PutOut[g] - b.Stock[g];
                if (need <= 0) continue;
                bool produce = VegShare(sim, g) > Fixed.Zero;
                if (t.Kind == ShopKind.Grocery) // §3.10: your store's goods first, then your businesses', then the wholesaler's at the trader's price
                {
                    need -= FromStore(sim, b, g, need);
                    if (need > 0) need -= FromYours(sim, b, g, need, took);
                    if (need > 0 && b.BuyFromMarket) FromMarket(sim, b, g, need, MarketRules.Floor(sim, g)); // a wholesaler's price, the trader's: the kirana's margin is its markup
                    continue;
                }
                need -= produce ? FromStore(sim, b, g, need) : FromYours(sim, b, g, need, took);
                if (need > 0 && b.BuyFromMarket) FromMarket(sim, b, g, need, produce ? MarketRules.Uncut(sim, sim.State.Market.Price[g], g) : MarketRules.Ceiling(sim, g)); // the mandi's produce, else the import price
            }
            BusinessBooks.Sweep(sim, b);
            b.StockedDay = sim.State.Clock.SimTime / Day;
            if (t.Kind == ShopKind.Veg && Defs(sim).EveningRoundHour > 0) b.Round = StallRound.After(sim, b);
        }

        /// <summary>
        /// The evening round (spec 037 §3.6): a vegetable stall still open tops up each good that will run out before it shuts (sold since it
        /// opened ÷ hours open × hours left), from your store or businesses first, then the market at this hour's price; never past what you
        /// put out, and a Manual cap counts both rounds.
        /// </summary>
        internal static void Evening(Simulation sim)
        {
            ShopDefs d = Defs(sim);
            int hour = MarketRules.HourOfDay(sim);
            long now = sim.State.Clock.SimTime;
            var took = new long[sim.Config.Game.Market.Goods.Count];
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                int left = System.Math.Min(b.CloseHour, d.CloseHour) - hour, open = hour - d.OpenHour;
                if (b.Status != BusinessStatus.Open || t.Kind != ShopKind.Veg || b.Round == null || b.StockedDay != now / Day
                    || left <= 0 || open <= 0 || !BusinessRules.Staffed(sim, b) || Town.EventRules.Shut(sim, b)) continue;
                foreach (int g in t.Goods)
                {
                    long sold = b.Round.Filled[g] - b.Stock[g];
                    if (sold <= 0) continue;
                    long need = System.Math.Min(sold * left / open, b.PutOut[g]) - b.Stock[g];
                    if (need <= 0) continue;
                    bool produce = VegShare(sim, g) > Fixed.Zero;
                    long fromStore = produce ? FromStore(sim, b, g, need) : FromYours(sim, b, g, need, took);
                    Fixed price = produce ? MarketRules.Uncut(sim, sim.State.Market.Price[g], g) : MarketRules.Ceiling(sim, g);
                    long had = b.Stock[g];
                    if (need > fromStore && b.BuyFromMarket) FromMarket(sim, b, g, need - fromStore, price);
                    long bought = b.Stock[g] - had;
                    if (fromStore + bought == 0) continue;
                    b.Round.Sold[g] = sold;
                    b.Round.Had[g] = had - fromStore;
                    b.Round.FromStore[g] += fromStore;
                    b.Round.FromMarket[g] += bought;
                    b.Round.Price[g] = price;
                    sim.Emit(new Events.StallEveningBuy(now, b.Id, sim.Config.Game.Market.Goods[g].Id, fromStore, bought, price));
                }
                BusinessBooks.Sweep(sim, b);
            }
        }

        /// <summary>What your kirana puts out of a good a day, and your restaurant used of it: a mill keeps that back from the wholesaler (spec 038 §3.3).</summary>
        internal static long YourShopsNeed(Simulation sim, int g)
        {
            long need = 0;
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status != BusinessStatus.Open) continue;
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                if (t.Kind == ShopKind.Grocery) need += System.Math.Max(0, b.PutOut[g] - b.Stock[g]);
                else if (t.Kind == ShopKind.Tailor && g == BazaarRules.Def(sim, t.Kind).ClothGood) need += BazaarRules.Expected(sim, b, t); // a full day's: its shelf may be empty by the morning
                else if (t.IsMeals) need += SupplyRules.FromYouTodayOf(sim, b, g) + SupplyRules.BoughtTodayOf(sim, b, g);
            }
            return need;
        }

        /// <summary>Produce from your store at today's market price (the trader's, as spec 016's own wheat): Cr the farm's sales, Dr the stall's stock.</summary>
        internal static long FromStore(Simulation sim, Business b, int g, long need)
        {
            need = SupplyRules.Allowed(sim, b, g, need); // Manual: no more than its cap a day (spec 030 §3.5)
            long q = System.Math.Min(need, sim.State.Market.Stock[g] - sim.State.Market.Offered[g]);
            Fixed price = MarketRules.Floor(sim, g);
            q = System.Math.Min(q, Money.QuantityFor(System.Math.Max(0, BusinessBooks.CanSpend(sim, b)), price, 1000));
            if (q <= 0) return 0;
            long value = MarketRules.Value(sim, g, q, price), now = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            BusinessBooks.Draw(sim, b, value);
            Store.Take(sim, g, q);
            if (value > 0)
            {
                Account sales = sim.Config.Game.Market.Goods[g].Sales == SalesKind.Fruit ? Account.FruitSales : Account.CropSales;
                sim.State.Ledger.Post(now, sim.Period, "ledger.soldToBusiness", reference, new Posting(Account.Cash, value), new Posting(sales, -value));
                sim.State.Finance.Sales.Add(sim, g, SoldTo.Business, value);
                b.Ledger.Post(now, sim.Period, "ledger.boughtFromFarm", reference, new Posting(Account.BusinessStock, value), new Posting(Account.Cash, -value));
            }
            b.Stock[g] += q;
            b.StockCost[g] += value;
            SupplyRules.FromYou(sim, b, g, q);
            return q;
        }

        /// <summary>Your product from your businesses that make it, in id order, at the trader's price (an internal sale, as the mill's atta).</summary>
        internal static long FromYours(Simulation sim, Business to, int g, long need, long[] took)
        {
            long got = 0;
            need = SupplyRules.Allowed(sim, to, g, need); // Manual: no more than its cap a day, with what your store gave it
            foreach (Business from in sim.State.Businesses.Businesses)
            {
                if (from == to || from.Status != BusinessStatus.Open || from.Stock[g] <= 0 || !BusinessRules.TypeOf(sim, from).Supplies(g) || InvoiceRules.Blocked(sim, from, to)) continue;
                Fixed price = MarketRules.Floor(sim, g);
                long q = System.Math.Min(System.Math.Min(need - got, from.Stock[g]), Money.QuantityFor(System.Math.Max(0, BusinessBooks.CanSpend(sim, to)), price, 1000));
                if (q <= 0) continue;
                long value = MarketRules.Value(sim, g, q, price);
                InvoiceRules.Sale(sim, from, to, g, q, value);
                BusinessBooks.Sweep(sim, from);
                took[g] += q;
                got += q;
                SupplyRules.FromYou(sim, to, g, q);
            }
            return got;
        }

        /// <summary>
        /// What your store and businesses can't give, bought as far as its cash goes: vegetables and fruit at the local market's price (a
        /// sabziwala at the mandi each morning, ADR 0093), snacks and products at the import price.
        /// </summary>
        internal static void FromMarket(Simulation sim, Business b, int g, long need, Fixed price)
        {
            long q = System.Math.Min(need, Money.QuantityFor(System.Math.Max(0, BusinessBooks.CanSpend(sim, b)), price, 1000));
            long value = MarketRules.Value(sim, g, q, price);
            if (q <= 0 || value <= 0) return;
            BusinessBooks.Draw(sim, b, value);
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.boughtAtMarket", "business:" + b.Id, new Posting(Account.BusinessStock, value), new Posting(Account.Cash, -value));
            b.Stock[g] += q;
            b.StockCost[g] += value;
            SupplyRules.Bought(sim, b, g, q);
        }

        // ---- the season (§3.4) ----

        /// <summary>
        /// A pitch's rent for the season ahead (§3.4), paid upfront to the council: Dr Rent, Cr Cash, on its overdraft if need be. Past the
        /// overdraft's limit it goes unpaid that season, as a wage does (spec 016 §3.10): the shop is short and its card says so.
        /// </summary>
        internal static void PayRent(Simulation sim, Business b, long period)
        {
            if (b.Pitch < 0 || Defs(sim) == null) return;
            long rent = MarketRules.Indexed(sim, Defs(sim).PitchRent);
            if (rent <= 0) return;
            if (BusinessBooks.CanSpend(sim, b) < rent)
            {
                sim.Emit(new ObligationUnpaid(sim.State.Clock.SimTime, "PitchRent", "business:" + b.Id, rent));
                return;
            }
            BusinessBooks.Draw(sim, b, rent, period);
            b.Ledger.Post(sim.State.Clock.SimTime, period, "ledger.pitchRent", "business:" + b.Id, new Posting(Account.Rent, rent), new Posting(Account.Cash, -rent));
            Town.TreasuryRules.CreditPitchRent(sim, b.Id, rent, period); // spec 021 §3.3: the town's income, in the same step
        }

        /// <summary>The season's counts start again at the close.</summary>
        internal static void CloseSeason(Simulation sim)
        {
            if (sim.State.Shops == null) return;
            foreach (Rival r in sim.State.Shops.All()) r.SeasonServed = 0;
            System.Array.Clear(sim.State.Shops.LostSeason, 0, sim.State.Shops.LostSeason.Length);
        }

        // ---- rivals at the close (§3.7, ADR 0095 §1–3) ----

        /// <summary>A kind's season: what each shop served (yours and the rivals') and the customers nobody served.</summary>
        public static void SeasonOf(Simulation sim, ShopKind kind, out long served, out long demand)
        {
            served = 0;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status != BusinessStatus.Closed && BusinessRules.TypeOf(sim, b).Kind == kind) served += b.SeasonServed;
            foreach (Rival r in sim.State.Shops.All()) if (r.Kind == kind) served += r.SeasonServed;
            demand = served + sim.State.Shops.LostSeason[(int)kind];
        }

        /// <summary>A rival's share of its kind's demand this season, or 0 with no demand.</summary>
        public static Fixed SeasonShare(Simulation sim, Rival r)
        {
            SeasonOf(sim, r.Kind, out _, out long demand);
            return demand <= 0 ? Fixed.Zero : Fixed.FromRatio(r.SeasonServed, demand);
        }

        /// <summary>One of your open shops of a kind sold the season above the reference (its customer-weighted price over 1.0, ADR 0095 §1).</summary>
        public static bool RichPrices(Simulation sim, ShopKind kind)
        {
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, b).Kind == kind && b.SeasonServed > 0 && b.SeasonAtPrice > b.SeasonServed) return true;
            return false;
        }

        /// <summary>A kind's shops are open to the player (a newcomer comes only then: the village's own serve it before).</summary>
        public static bool KindUnlocked(Simulation sim, ShopKind kind)
        {
            foreach (BusinessTypeDef t in sim.Config.Game.Businesses.Types) if (t.Kind == kind && BusinessRules.Unlocked(sim, t)) return true;
            return false;
        }

        /// <summary>The first pitch with neither a shop of yours nor a newcomer, or −1.</summary>
        public static int FreePitch(Simulation sim)
        {
            for (int p = 0; p < Defs(sim).Pitches; p++)
                if (sim.State.Businesses.OnPitch(p) == null && sim.State.Shops.OnPitch(p) == null) return p;
            return -1;
        }

        /// <summary>
        /// At the close, before the season's counts start again, for each kind in order: the grocer's and tea stall's reaction to their
        /// share; a newcomer under the exit share for <c>exitSeasons</c> running packs up; then, with none of that kind, a gap or your
        /// rich prices draws one with the seeded chance, on the first free pitch or as the cart by the square.
        /// </summary>
        internal static void Rivals(Simulation sim)
        {
            ShopsState s = sim.State.Shops;
            if (s == null || sim.State.Businesses == null) return;
            ShopDefs d = Defs(sim);
            long t = sim.State.Clock.SimTime, season = t / sim.Clock.SecondsPerSeason;
            foreach (ShopKind kind in new[] { ShopKind.Veg, ShopKind.Chai, ShopKind.Sweets, ShopKind.Meals, ShopKind.Grocery }) // no newcomer tailor or carpenter
            {
                SeasonOf(sim, kind, out long served, out long demand);
                if (demand <= 0) continue;
                foreach (Rival r in s.Rivals)
                {
                    if (r.Kind != kind || !d.Rivals[r.Def].Reacts) continue;
                    Fixed share = Fixed.FromRatio(r.SeasonServed, demand), was = r.LastShare, before = r.PriceFactor;
                    if (was > Fixed.Zero && share < was * (Fixed.One - d.ReactChange))
                        r.PriceFactor = Hundredths(Max(d.RivalFloor, r.PriceFactor - d.RivalStep));
                    else if (was > Fixed.Zero && share > was * (Fixed.One + d.ReactChange))
                        r.PriceFactor = Hundredths(Min(d.Rivals[r.Def].PriceFactor, r.PriceFactor + d.RivalStep));
                    r.LastShare = share;
                    if (r.PriceFactor == before) continue;
                    r.ChangedAt = t;
                    sim.Emit(new RivalPriceCut(t, r.Id, kind, r.PriceFactor, r.PriceFactor > before));
                }
                if (kind == ShopKind.Grocery) continue; // no newcomer kirana: the village grocer's staples are its one rival (§3.10)
                Rival n = s.Newcomers.Find(x => x.Kind == kind);
                if (n != null)
                {
                    n.LowSeasons = Fixed.FromRatio(n.SeasonServed, demand) < d.NewcomerExitShare ? n.LowSeasons + 1 : 0;
                    if (n.LowSeasons < d.NewcomerExitSeasons) continue;
                    s.Newcomers.Remove(n);
                    sim.Emit(new RivalClosed(t, kind, n.Pitch));
                    continue; // never one out and another in at the same close
                }
                bool gap = served < d.NewcomerGap.MulRatio(demand, 1).RoundToLong();
                bool grant = Town.PolicyRules.GrantBoost(sim); // spec 022 §3.5: a small business grant opens the door
                if (!KindUnlocked(sim, kind) || !(gap || RichPrices(sim, kind) || grant)) continue;
                Fixed chance = (grant ? d.NewcomerChance * Town.PolicyRules.Def(sim).GrantNewcomerChance : d.NewcomerChance) * Town.PolicyRules.NewcomerFactor(sim);
                if (!Rng.Chance(Rng.Next(sim.State.Seed, RngStream.Rival, (ulong)kind, (ulong)season), chance)) continue;
                if (grant) Town.PolicyRules.UseGrantBoost(sim, true);
                Open(sim, kind, gap, 0);
            }
        }

        /// <summary>A newcomer of <paramref name="kind"/> opens on the first free pitch or as the cart by the square, owned by a citizen when <paramref name="owner"/> is not 0.</summary>
        private static void Open(Simulation sim, ShopKind kind, bool gap, long owner)
        {
            ShopDefs d = Defs(sim);
            long t = sim.State.Clock.SimTime;
            int pitch = FreePitch(sim);
            sim.State.Shops.Newcomers.Add(new Rival { Def = -1, Id = "newcomer_" + kind.ToString().ToLowerInvariant(), Kind = kind, Pitch = pitch, OpenedAt = t,
                PriceFactor = Fixed.One, Stars = d.NewcomerStars, Gap = gap, Owner = owner });
            sim.Emit(new RivalOpened(t, kind, pitch, gap));
        }

        /// <summary>Whether a stall of a kind could be founded now: its kind is open to the player and no newcomer of it stands (at most one of each kind).</summary>
        public static bool CanFound(Simulation sim, ShopKind kind)
        {
            return sim.State.Shops != null && KindUnlocked(sim, kind) && !sim.State.Shops.Newcomers.Exists(x => x.Kind == kind);
        }

        /// <summary>Founds a citizen's own stall (spec 029 §3.6, ADR 0167): the story opens it itself, so a hand who gives notice is never left without one. False when it could not.</summary>
        internal static bool FoundOwned(Simulation sim, ShopKind kind, long owner)
        {
            if (!CanFound(sim, kind)) return false;
            Open(sim, kind, false, owner);
            return true;
        }

        private static Fixed Max(Fixed a, Fixed b) { return a > b ? a : b; }

        /// <summary>A price factor to the nearest hundredth, so steps of 0.05 land on 0.95, 0.90, 0.85 and back on 1.00 exactly.</summary>
        private static Fixed Hundredths(Fixed f) { return Fixed.FromRatio(f.MulRatio(100, 1).RoundToLong(), 100); }
        private static Fixed Min(Fixed a, Fixed b) { return a < b ? a : b; }

        // ---- the plan (§3.1, spec 016 §3.3) ----

        /// <summary>
        /// A new shop's expected share of a group (the plan's): its attraction at the reference, standard, the starting stars and no queue,
        /// against the rivals of its kind and your own other shops of it, which share the same customers (ADR 0387).
        /// </summary>
        /// <param name="like">A shop of yours asked about this place: at its own stars, and not its own rival.</param>
        public static Fixed ExpectedShare(Simulation sim, ShopKind kind, ShopGroup g, int tile, Business like = null)
        {
            Fixed yours = Attract(sim, Fixed.One, 1, like?.Stars ?? Defs(sim).StartStars, Metres(sim, g, tile), Fixed.Zero, default(Fixed), default(Fixed), FrontAt(sim, tile)).Total, all = yours;
            foreach (Rival r in sim.State.Shops.All()) if (r.Kind == kind) all += Steady(sim, r, g);
            foreach (Business x in sim.State.Businesses.Businesses)
                if (x != like && x.Status != BusinessStatus.Closed && BusinessRules.TypeOf(sim, x).Kind == kind)
                    all += Attract(sim, x.PriceFactor, x.Quality, x.Stars, Metres(sim, g, x.TileId), Fixed.Zero, default(Fixed), default(Fixed), Front(sim, x)).Total;
            return yours / all * (Fixed.One - MallRules.Takes(sim, kind, false));
        }

        private static readonly ShopGroup[] Groups = { ShopGroup.Town, ShopGroup.Village };

        /// <summary>The share of the town's and of the village's demand: the same for every good of a kind, so a walk over its goods asks once (US-343).</summary>
        public static Fixed[] ExpectedShares(Simulation sim, ShopKind kind, int tile, Business like = null)
        {
            return new[] { ExpectedShare(sim, kind, ShopGroup.Town, tile, like), ExpectedShare(sim, kind, ShopGroup.Village, tile, like) };
        }

        /// <summary>What a shop at <paramref name="tile"/> would sell a day of a good (cups of chai): each group's demand × its expected share.</summary>
        public static long ExpectedPerDay(Simulation sim, ShopKind kind, int good, int tile, Fixed[] shares = null)
        {
            long n = 0;
            shares = shares ?? ExpectedShares(sim, kind, tile);
            foreach (ShopGroup g in Groups) n += shares[g == ShopGroup.Town ? 0 : 1].MulRatio(DemandPerDay(sim, kind, good, g), 1).FloorToLong();
            return n;
        }

        /// <summary>
        /// What your shop would sell a day of a good (cups of chai) at another price and quality: each group's demand at the shops' mean price, by its share against every other
        /// shop of its kind open now (spec 017 §3.3), its stars and marketing as they are and nobody waiting.
        /// </summary>
        internal static long ExpectedAt(Simulation sim, Business b, int good, Fixed factor, int quality)
        {
            ShopKind kind = BusinessRules.TypeOf(sim, b).Kind;
            Fixed fee = kind != ShopKind.Grocery && sim.State.Treasury != null ? sim.State.Treasury.MarketRate : Fixed.Zero, others = Fixed.One - MallRules.Takes(sim, kind, false);
            long n = 0;
            foreach (ShopGroup g in Groups)
            {
                long demand = DemandPerDay(sim, kind, good, g);
                if (demand <= 0) continue;
                Fixed mine = Attract(sim, factor, quality, b.Stars, Metres(sim, g, b.TileId), Fixed.Zero, b.MarketLift, g == ShopGroup.Town ? b.KhataLiftNow : Fixed.Zero, Front(sim, b)).Total;
                Fixed all = mine, weighted = mine * factor;
                foreach (Rival r in sim.State.Shops.All())
                {
                    if (r.Kind != kind || r.Mall) continue;
                    Fixed a = Steady(sim, r, g);
                    all += a;
                    weighted += a * r.PriceFactor;
                }
                foreach (Business x in sim.State.Businesses.Businesses)
                {
                    if (x == b || x.Status != BusinessStatus.Open || BusinessRules.TypeOf(sim, x).Kind != kind) continue;
                    Fixed a = Attract(sim, x, g).Total;
                    all += a;
                    weighted += a * x.PriceFactor;
                }
                Fixed mean = weighted / all * (Fixed.One + fee);
                Fixed share = mine / all * others * (mean == Fixed.One ? Fixed.One : Fixed.Pow(Fixed.One / mean, Defs(sim).Kind(kind).Elasticity));
                n += share.MulRatio(demand, 1).FloorToLong();
            }
            return n;
        }

        /// <summary>The most a shop serves in a day: its rate by its worker and helpers (or <paramref name="helpers"/> of them) over the hours customers come.</summary>
        internal static long DayCapacity(Simulation sim, Business b, BusinessTypeDef t, int helpers = -1)
        {
            if (t.CapacityPerHour <= 0) return long.MaxValue;
            People.Worker w = BusinessRules.HiredWorker(sim, b);
            long rate = w == null ? t.CapacityPerHour : People.WorkRules.RelativeOutput(sim, w).MulRatio(t.CapacityPerHour, 1).RoundToLong();
            return (rate + (helpers < 0 ? HelperRules.Count(b) : helpers) * t.CapacityPerHour) * (t.IsMeals ? MealsRules.SittingHours(t) : Defs(sim).CloseHour - Defs(sim).OpenHour);
        }

        /// <summary>The most the usual worker serves in a day: what a plan may promise (ADR 0387). 0 capacity: no limit.</summary>
        public static long UsualDay(Simulation sim, BusinessTypeDef t) { return t.CapacityPerHour <= 0 ? long.MaxValue : t.CapacityPerHour * (t.IsMeals ? MealsRules.SittingHours(t) : Defs(sim).CloseHour - Defs(sim).OpenHour); }

        /// <summary>What a new shop at this place would sell of each good a day: what its customers ask for, cut alike when one worker can't serve them all (ADR 0387).</summary>
        /// <param name="like">A shop of yours that would stand there, with its stars and its workers; or null for a new one.</param>
        public static long[] PlanDay(Simulation sim, BusinessTypeDef t, int tile, Business like = null)
        {
            var day = new long[sim.Config.Game.Market.Goods.Count];
            Fixed[] shares = ExpectedShares(sim, t.Kind, tile, like);
            long asked = 0, most = UsualDay(sim, t);
            if (most < long.MaxValue && like != null) most *= HelperRules.Team(like);
            List<int> goods = KindGoods(sim, t.Kind);
            foreach (int g in goods)
            {
                if ((t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery) && !t.Sells(g) || t.Kind == ShopKind.Sweets && !t.Makes(g)) continue;
                asked += day[System.Math.Max(0, g)] = ExpectedPerDay(sim, t.Kind, g, tile, shares);
            }
            if (asked > most) for (int i = 0; i < day.Length; i++) day[i] = day[i] * most / asked; // grams and portions a day: far inside a long
            return day;
        }

        /// <summary>
        /// What a shop you run yourself puts out, makes or takes in milk, when its team changes (ADR 0387): with more workers at least what they can expect to sell, and never more
        /// than those left can serve. A manager sets it every morning.
        /// </summary>
        internal static void PutOutFor(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (ManagerRules.Of(sim, b.Id) != null || t.IsMeals || BazaarRules.Is(t.Kind)) return;
            long[] day = PlanDay(sim, t, b.TileId, b);
            long can = DayCapacity(sim, b, t);
            if (t.Kind == ShopKind.Chai)
            {
                long cup = t.CupMl(b.Quality);
                b.OwnPerDay = System.Math.Min(System.Math.Max(b.OwnPerDay, day[0] * cup), can * cup);
                if (t.Goods.Count > 0) b.PutOut[t.Goods[0]] = System.Math.Max(b.PutOut[t.Goods[0]], Defs(sim).Kind(ShopKind.Chai).SnackShare.MulRatio(day[0], 1).FloorToLong() * t.SnackGrams);
                return;
            }
            long[] set = t.Kind == ShopKind.Sweets ? b.Mix : b.PutOut;
            long all = 0;
            for (int g = 0; g < set.Length; g++) all += set[g] = System.Math.Max(set[g], day[g]);
            if (all > can) for (int g = 0; g < set.Length; g++) set[g] = Fixed.FromRatio(can, all).MulRatio(set[g], 1).FloorToLong();
        }

        /// <summary>The square's tile for a pitch, or the acre.</summary>
        public static int SiteTile(Simulation sim, int pitch, int tile) { return pitch >= 0 ? Defs(sim).SquareTile : tile; }

        /// <summary>A stall's goods a day to start with (the plan's): what it would sell of each (the tea stall's snack: the first one, for its cups).</summary>
        public static long[] DefaultPutOut(Simulation sim, BusinessTypeDef t, int tile)
        {
            var put = new long[sim.Config.Game.Market.Goods.Count];
            if (t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery) return PlanDay(sim, t, tile);
            if (t.Kind == ShopKind.Chai && t.Goods.Count > 0)
                put[t.Goods[0]] = Defs(sim).Kind(ShopKind.Chai).SnackShare.MulRatio(PlanDay(sim, t, tile)[0], 1).FloorToLong() * t.SnackGrams;
            return put;
        }

        /// <summary>The sweet shop's day's batches to start with: what it would sell of each sweet.</summary>
        public static long[] DefaultMix(Simulation sim, BusinessTypeDef t, int tile)
        {
            return PlanDay(sim, t, tile);
        }

        /// <summary>The tea stall's milk a day to start with: its cups' milk.</summary>
        public static long DefaultMilk(Simulation sim, BusinessTypeDef t, int tile) { return PlanDay(sim, t, tile)[0] * t.CupMilkMl; }

        /// <summary>The building on its site: on a pitch, the type's pitch building when it has one (the vegetable stall's handcart).</summary>
        /// <summary>A plan's or a cost's pitch for a shop in your shop-house (never a business's own <c>Pitch</c>, which is −1 there).</summary>
        public const int ShopHousePitch = -2;

        /// <summary>The building a shop pays for where it opens, at today's prices: a third of the own-acre building in your shop-house (ADR 0289).</summary>
        public static long BuildingCost(Simulation sim, BusinessTypeDef t, int pitch)
        {
            return pitch == ShopHousePitch ? Money.MulRate(MarketRules.Indexed(sim, t.BuildingValue), Town.FlatRules.Def(sim).ShopFitOutShare) : MarketRules.Indexed(sim, BuildingValue(t, pitch));
        }

        public static long BuildingValue(BusinessTypeDef t, int pitch) { return pitch >= 0 && t.PitchBuildingValue >= 0 ? t.PitchBuildingValue : t.BuildingValue; }

        public static int BuildingLife(BusinessTypeDef t, int pitch) { return pitch >= 0 && t.PitchBuildingValue >= 0 ? t.PitchBuildingLifeSeasons : t.BuildingLifeSeasons; }

        /// <summary>
        /// A shop's season ahead (the plan, §3.1): what it would sell at the reference (your expected share of each group's demand), its
        /// goods at what they'd cost it (produce and products at the trader's price, your milk at the co-op's, a cup's tea and sugar,
        /// the sweets by their recipes), against the wage, the pitch's rent, repairs and wear; the cash a day's stock and the rent need.
        /// </summary>
        public static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int pitch, int tile, Business like = null)
        {
            int days = sim.Clock.DaysPerSeason;
            int at = SiteTile(sim, pitch, tile);
            long sales = 0, inputs = 0, fuel = 0;
            long[] day = PlanDay(sim, t, at, like);
            foreach (int good in KindGoods(sim, t.Kind))
            {
                if ((t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery) && !t.Sells(good)) continue;
                if (t.Kind == ShopKind.Sweets && !t.Makes(good)) continue;
                if (t.Kind == ShopKind.Meals)
                {
                    MealsRules.Plan(sim, t, day[0], out long dishes, out long cooked, out long burned);
                    sales += dishes; inputs += cooked; fuel += burned;
                    continue;
                }
                long q = day[System.Math.Max(0, good)] * days;
                if (BazaarRules.Is(t.Kind))
                {
                    sales += Money.Value(q, Reference(sim, t.Kind, -1), 1);
                    inputs += q * BazaarRules.PieceCost(sim, t.Kind);
                    continue;
                }
                if (t.Kind == ShopKind.Chai)
                {
                    sales += Money.Value(q, Reference(sim, t.Kind, -1), 1);
                    inputs += Money.Value(q * t.CupMilkMl, MilkCost(sim, t), 1000) + Money.Value(q, t.CupSupplies * sim.State.Market.PriceIndex, 1);
                    long snack = Defs(sim).Kind(t.Kind).SnackShare.MulRatio(q, 1).FloorToLong() * t.SnackGrams;
                    if (snack > 0 && t.Goods.Count > 0)
                    {
                        int g = t.Goods[0];
                        sales += MarketRules.Value(sim, g, snack, Reference(sim, ShopKind.Veg, g));
                        inputs += MarketRules.Value(sim, g, snack, BusinessRules.InputPrice(sim, g));
                    }
                    continue;
                }
                sales += MarketRules.Value(sim, good, q, YearReference(sim, t.Kind, good));
                if (t.Kind == ShopKind.Sweets)
                {
                    RecipeDef r = BusinessRules.First(t, good);
                    Fixed unit = BusinessRules.UnitCost(sim, t, good), fuelUnit = r.Fuel * sim.State.Market.PriceIndex;
                    inputs += MarketRules.Value(sim, good, q, unit - fuelUnit.MulRatio(1000, r.OutputGrams));
                    fuel += Money.Value(q, fuelUnit, r.OutputGrams);
                }
                else if (VegShare(sim, good) > Fixed.Zero)
                {
                    // Your store's produce at the trader's price, the rest bought at the local market's (ADR 0093), both over the year.
                    long held = System.Math.Min(q, System.Math.Max(0, sim.State.Market.Stock[good] - sim.State.Market.Offered[good]));
                    inputs += MarketRules.Value(sim, good, held, YearFloor(sim, good)) + MarketRules.Value(sim, good, q - held, MarketRules.YearPrice(sim, good));
                }
                else inputs += MarketRules.Value(sim, good, q, YearFloor(sim, good));
            }
            long building = BuildingCost(sim, t, pitch), equipment = MarketRules.Indexed(sim, t.EquipmentValue);
            long repairs = Money.MulRate(equipment, t.RepairsShare);
            long depreciation = building / BuildingLife(t, pitch) + equipment / t.EquipmentLifeSeasons;
            long wage = (runYourself ? 0 : BusinessRules.Wage(sim, t)) + (like == null ? 0 : HelperRules.Count(like) * HelperRules.Wage(sim, t));
            long rent = pitch >= 0 ? MarketRules.Indexed(sim, Defs(sim).PitchRent) : 0;
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = inputs + fuel + repairs + depreciation + wage + rent + interest;
            long aDay = (inputs + fuel + days - 1) / days;
            return new BusinessRules.Projection
            {
                Sales = sales, Wheat = inputs, Power = fuel, Repairs = repairs, Depreciation = depreciation, Wage = wage, Rent = rent, Interest = interest, Loan = loan,
                Revenue = sales, Costs = costs, Profit = sales - costs, Cost = building + equipment,
                CashNeeded = building + equipment + (runYourself ? repairs : wage) + rent + aDay,
            };
        }

        /// <summary>A litre of the tea stall's milk as the plan sees it: your herd's at the co-op's price while it lasts, else neighbours'.</summary>
        internal static Fixed MilkCost(Simulation sim, BusinessTypeDef t)
        {
            long[] herd = BusinessRules.HerdMilk(sim);
            var kinds = sim.Config.Game.Livestock.Animals;
            for (int k = 0; k < kinds.Count; k++) if (!kinds[k].Draught && herd[k] > 0) return Livestock.LivestockRules.MilkPrice(sim, k);
            return BusinessRules.NeighbourMilkPrice(sim, t);
        }
    }
}
