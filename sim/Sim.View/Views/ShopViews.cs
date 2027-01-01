using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.View.Views
{
    /// <summary>Words for shops (spec 017 §7): a pitch's name, a shop's terms, a rival's name, a share's *Why?* id.</summary>
    public static class ShopWords
    {
        /// <summary>The staples' shares of a kirana's customers' baskets as a sentence part: "atta 35%, rice 25%, ..." (from `shops.json`).</summary>
        public static string GroceryShares(ViewContext ctx)
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var kv in ShopRules.Defs(ctx.Sim).GroceryShares)
                parts.Add(ctx.Strings.Get(ctx.Sim.Config.Game.Market.Goods[kv.Key].NameKey).ToLowerInvariant() + " " + ctx.Fmt.Percent(kv.Value));
            return string.Join(", ", parts);
        }

        /// <summary>The khata loss tiers as words for a Why? (the low, middle and high rates and the incomes between), in today's coins.</summary>
        public static string[] KhataLoss(ViewContext ctx)
        {
            var tiers = ShopRules.Defs(ctx.Sim).KhataLoss;
            string Rate(int i) { return i < tiers.Count ? ctx.Fmt.Percent(tiers[i].Value) : ""; }
            string Income(int i) { return i < tiers.Count && tiers[i].Key > 0 ? ctx.Fmt.Coins(MarketRules.Indexed(ctx.Sim, tiers[i].Key)) : ""; }
            return new[] { "lossLow", Rate(0), "incLow", Income(0), "lossMid", Rate(1), "incMid", Income(1), "lossHigh", Rate(2) };
        }

        /// <summary>"Pitch I", "Pitch II", "Pitch III".</summary>
        public static string Pitch(ViewContext ctx, int pitch) { return ctx.Strings.Get("shop.pitch", "n", Roman(pitch + 1)); }

        private static string Roman(int n) { return n == 1 ? "I" : n == 2 ? "II" : n == 3 ? "III" : n == 4 ? "IV" : n == 5 ? "V" : n.ToString(System.Globalization.CultureInfo.InvariantCulture); }

        public static string Rival(ViewContext ctx, RivalDef d) { return ctx.Strings.Get("shop.rival." + d.Id); }

        /// <summary>A rival's name: the village's own, or "A newcomer's chai cart, on Pitch II" / "by the square" (spec 017 §3.7).</summary>
        public static string Rival(ViewContext ctx, Rival r)
        {
            if (r.Mall) return ctx.Strings.Get("shop.inMall", "trade", ctx.Strings.Get("mall.trade." + r.Id.Substring("mall_".Length)).ToLowerInvariant()); // spec 051 §3.4
            if (!r.Newcomer) return Rival(ctx, ShopRules.Defs(ctx.Sim).Rivals[r.Def]);
            if (r.Owner != 0) return ctx.Strings.Get("shop.ownedStall", "owner", StoryWords.Name(ctx, r.Owner), "kind", ctx.Strings.Get("story.stall.kind." + KindKey(r.Kind))); // a hand's own stall (spec 029 §3.6)
            return ctx.Strings.Get("shop.newcomer", "name", ctx.Strings.Get("shop.newcomerKind." + KindKey(r.Kind)),
                "where", r.Pitch >= 0 ? ctx.Strings.Get("shop.newcomerOn", "pitch", Pitch(ctx, r.Pitch)) : ctx.Strings.Get("shop.newcomerCart"));
        }

        /// <summary>A rival's picture: its place on the map, the halwai's, or a newcomer's cart ("newcomer_chai").</summary>
        public static string RivalIcon(ViewContext ctx, Rival r)
        {
            if (r.Mall) return MallSheets.Icon(r.Id.Substring("mall_".Length));
            if (r.Newcomer) return "newcomer_" + KindKey(r.Kind);
            RivalDef d = ShopRules.Defs(ctx.Sim).Rivals[r.Def];
            if (d.Kind == ShopKind.Meals) return "restaurant"; // the town dhaba, off the map
            if (BazaarRules.Is(d.Kind)) return KindKey(d.Kind); // the village's tailor and carpenter: their own picture
            return "place_" + (d.Tile >= 0 ? ShopResearch.PlaceKind(ctx.Sim, d.Tile) : "halwai");
        }

        /// <summary>What the mall's supermarket or food court takes, in words: "15% of customers while the mall is open".</summary>
        internal static string MallTakes(ViewContext ctx, Rival r)
        {
            Business mall = MallRules.Of(ctx.Sim);
            return mall == null ? "" : ctx.Strings.Get("shop.mallTakes", "pct", ctx.Fmt.Percent(MallRules.Def(ctx.Sim, mall).RivalShare));
        }

        public static string KindKey(ShopKind kind) { return kind.ToString().ToLowerInvariant(); }

        /// <summary>"10% below", "the reference", "20% above".</summary>
        public static string PriceSetting(ViewContext ctx, Fixed factor)
        {
            if (factor == Fixed.One) return ctx.Strings.Get("shop.priceReference");
            Fixed off = factor > Fixed.One ? factor - Fixed.One : Fixed.One - factor;
            return ctx.Strings.Get(factor > Fixed.One ? "shop.priceAbove" : "shop.priceBelow", "pct", ctx.Fmt.Percent(off));
        }

        /// <summary>A shop's price in its unit: a cup of chai, a kg of a sweet, or the stall's prices as a share of the reference.</summary>
        public static string Price(ViewContext ctx, ShopKind kind, Fixed factor)
        {
            Simulation sim = ctx.Sim;
            if (BazaarRules.Is(kind)) return ctx.Strings.Get("shop.perPiece", "price", Piece(ctx, BazaarRules.Reference(sim, kind) * factor));
            if (kind == ShopKind.Chai) return ctx.Strings.Get("shop.perCup", "price", ctx.Fmt.Coins(Sim.Core.Finance.Money.Value(1, ShopRules.Reference(sim, kind, -1) * factor, 1)));
            if (kind == ShopKind.Sweets)
            {
                int g = ShopRules.Defs(sim).Kind(kind).References[0].Key;
                return ctx.Fmt.PricePerKg(ShopRules.Reference(sim, kind, g) * factor);
            }
            return PriceSetting(ctx, factor);
        }

        /// <summary>A piece's price in coins.</summary>
        internal static string Piece(ViewContext ctx, Fixed price) { return ctx.Fmt.Coins(Sim.Core.Finance.Money.Value(1, price, 1)); }

        /// <summary>A tailor's piece in whole coins, so its parts add up to it: a metre of cloth, all its cloth, and the stitching that is left.</summary>
        internal static void TailorPiece(ViewContext ctx, Business b, out long piece, out long metre, out long stitch)
        {
            Simulation sim = ctx.Sim;
            ShopKindDef d = BazaarRules.Def(sim, ShopKind.Tailor);
            long coin = Sim.Core.Finance.Money.Coin;
            long Whole(long x) { return (x + coin / 2) / coin * coin; }
            piece = Whole(Sim.Core.Finance.Money.Value(1, ShopRules.Price(sim, b, -1), 1));
            metre = Whole(Sim.Core.Finance.Money.Value(1, BusinessRules.InputPrice(sim, d.ClothGood), 1));
            stitch = piece - d.ClothMetres * metre;
        }

        /// <summary>A share's *Why?* id: a business, or a rival (1,000,000 + its index).</summary>
        public static long ShareId(Business b) { return b.Id; }
        public static long ShareId(int rival) { return RivalBase + rival; }
        public const long RivalBase = 1_000_000;

        /// <summary>"cups", "portions", "pieces" or "kg" figures for a kind.</summary>
        public static string Amount(ViewContext ctx, ShopKind kind, long n) { return BazaarRules.Is(kind) ? Pieces(ctx, n) : kind == ShopKind.Chai ? Cups(ctx, n) : kind == ShopKind.Meals ? Portions(ctx, n) : ctx.Fmt.Kg(n); }

        public static string Portions(ViewContext ctx, long n) { return ctx.Strings.Get(n == 1 ? "shop.portions.one" : "shop.portions.other", "n", ctx.Fmt.Integer(n)); }

        public static string Pieces(ViewContext ctx, long n) { return ctx.Strings.Get(n == 1 ? "shop.pieces.one" : "shop.pieces.other", "n", ctx.Fmt.Integer(n)); }

        public static string Cups(ViewContext ctx, long n) { return ctx.Strings.Get(n == 1 ? "shop.cups.one" : "shop.cups.other", "n", ctx.Fmt.Integer(n)); }

        /// <summary>Stars to one decimal: "2.5 stars".</summary>
        public static string Stars(ViewContext ctx, Fixed stars) { return ctx.Strings.Get("shop.stars", "n", ctx.Fmt.Decimal1(stars)); }

        /// <summary>A step in stars, its sign dropped: "half a star" or "0.3 stars".</summary>
        public static string StarStep(ViewContext ctx, Fixed stars)
        {
            Fixed v = stars < Fixed.Zero ? Fixed.Zero - stars : stars;
            return v == Fixed.FromRatio(1, 2) ? ctx.Strings.Get("shop.halfStar") : Stars(ctx, v);
        }

        public static string Quality(ViewContext ctx, int quality, bool capital = false)
        {
            string q = ctx.Strings.Get(quality >= 2 ? "shop.qualityGood" : "shop.qualityStandard");
            return capital ? char.ToUpperInvariant(q[0]) + q.Substring(1) : q;
        }

        /// <summary>A shop's terms in a line: price, quality, stars and its queue.</summary>
        public static string Terms(ViewContext ctx, ShopKind kind, Fixed factor, int quality, Fixed stars, Fixed wait)
        {
            string queue = wait <= Fixed.Zero ? ctx.Strings.Get("shop.noWait") : ctx.Strings.Get("shop.wait", "min", ctx.Fmt.Integer(wait.RoundToLong()));
            return Price(ctx, kind, factor) + " · " + Quality(ctx, quality) + " · " + Stars(ctx, stars) + " · " + queue;
        }
    }

    /// <summary>A shop's research (spec 017 §3.2, §3.3, §7): who buys, how much, at what price, the rivals and the share you'd get.</summary>
    public static class ShopResearch
    {
        internal static void Add(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ShopDefs d = ShopRules.Defs(sim);
            if (t.IsMeals) MealsSheet.AddResearch(ctx, vm, t, type);
            else
            {
            vm.Lines.Add(new LineVm(s.Get("research.shopPeople"), s.Get("research.shopPeopleValue", "n", ctx.Fmt.Integer(d.VillagePeople), "town", ctx.Fmt.Integer(sim.State.Citizens?.Population ?? 0)),
                "shopPeople", type) { Icon = "population" });
            long demand = 0;
            foreach (int g in ShopRules.KindGoods(sim, t.Kind))
                if (t.Kind != ShopKind.Veg || t.Sells(g))
                    foreach (ShopGroup grp in new[] { ShopGroup.Town, ShopGroup.Village }) demand += ShopRules.DemandPerDay(sim, t.Kind, g, grp);
            vm.Lines.Add(new LineVm(s.Get("research.shopDemand." + t.Kind.ToString().ToLowerInvariant()), ShopWords.Amount(ctx, t.Kind, demand), "shopDemand", type) { Icon = t.Id });
            if (t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery)
                vm.Lines.Add(new LineVm(s.Get("research.shopReference." + t.Kind.ToString().ToLowerInvariant()), s.Get("research.shopMarkup", "pct", ctx.Fmt.Percent(d.RetailMarkup - Fixed.One)), "shopReference", type) { Icon = "coin" });
            else if (BazaarRules.Is(t.Kind))
                vm.Lines.Add(new LineVm(s.Get("research.shopReference.piece"), ShopWords.Price(ctx, t.Kind, Fixed.One), "shopReference", type) { Icon = "coin" });
            else
                foreach (int g in ShopRules.KindGoods(sim, t.Kind))
                    vm.Lines.Add(new LineVm(s.Get("research.shopReference", "good", g < 0 ? s.Get("shop.chai") : s.Get(sim.Config.Game.Market.Goods[g].NameKey)),
                        g < 0 ? ShopWords.Price(ctx, t.Kind, Fixed.One) : ctx.Fmt.PricePerKg(ShopRules.Reference(sim, t.Kind, g)), "shopReference", type) { Icon = "coin" });
            }
            List<Rival> rivals = sim.State.Shops.All();
            for (int i = 0; i < rivals.Count; i++)
            {
                Rival x = rivals[i];
                if (x.Kind != t.Kind) continue;
                if (x.Mall) { vm.Lines.Add(new LineVm(ShopWords.Rival(ctx, x), ShopWords.MallTakes(ctx, x), "shopShare", ShopWords.ShareId(i)) { Icon = ShopWords.RivalIcon(ctx, x) }); continue; }
                int metres = ShopRules.RivalMetres(sim, x, ShopGroup.Village);
                vm.Lines.Add(new LineVm(ShopWords.Rival(ctx, x), s.Get("research.rivalValue", "terms", ShopWords.Price(ctx, t.Kind, x.PriceFactor) + " · " + ShopWords.Quality(ctx, ShopRules.RivalQuality(sim, x))
                    + " · " + ShopWords.Stars(ctx, x.Stars), "m", ctx.Fmt.Integer(metres)), "shopShare", ShopWords.ShareId(i)) { Icon = ShopWords.RivalIcon(ctx, x) });
            }
            vm.Lines.Add(new LineVm(s.Get("research.shopExpected"), ctx.Fmt.Percent(ShopRules.ExpectedShare(sim, t.Kind, ShopGroup.Village, d.SquareTile)), "shopExpected", type) { Icon = "population" });
            vm.Lines.Add(new LineVm(s.Get("research.pitchRent"), s.Get("research.pitchRentValue", "rent", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.PitchRent))), "pitchRent", type) { Icon = "coin" });
            if (t.Kind == ShopKind.Chai)
            {
                long[] herd = BusinessRules.HerdMilk(sim);
                long mine = 0;
                foreach (long ml in herd) mine += ml;
                string price = ctx.Fmt.PricePerLitre(BusinessRules.NeighbourMilkPrice(sim, t));
                vm.Lines.Add(new LineVm(s.Get("research.shopMilk"), mine > 0 ? s.Get("research.shopMilkValue", "milk", ctx.Fmt.Litres(mine), "price", price) : s.Get("research.shopMilkNeighbours", "price", price),
                    "dairyNeighbours", type) { Icon = "milk" });
            }
            foreach (int g in BusinessRules.BoughtInputs(t))
                vm.Lines.Add(new LineVm(s.Get("research.input", "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey)), ctx.Fmt.PricePerKg(BusinessRules.InputPrice(sim, g)), "recipeInput", g)
                    { Icon = sim.Config.Game.Market.Goods[g].Id });
            vm.Lines.Add(new LineVm(s.Get("research.wage", "role", s.Get("business.role." + t.Worker)), s.Get("research.wageValue", "wage", ctx.Fmt.Coins(BusinessRules.Wage(sim, t))), "businessWage", type)
                { Icon = "person_hand_m" });
        }

        internal static string PlaceKind(Simulation sim, int tile)
        {
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Tile == tile) return p.Kind;
            return "house";
        }
    }

    /// <summary>
    /// Where a shop stands (spec 017 §3.4, §7): the square's pitches (rent, the village passing by), each free or whose; or your own acre
    /// (no rent, fewer pass by), chosen on the map.
    /// </summary>
    public static class ShopPlaceSheet
    {
        public const string Kind = "ShopPlace";

        public static SheetVm Build(ViewContext ctx, int type, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            ShopDefs d = ShopRules.Defs(sim);
            bool self = BusinessWords.Self(arg), loan = BusinessWords.Loan(arg);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("shopPlace.title", "name", BusinessWords.InSentence(ctx, t)), Subtitle = s.Get("shopPlace.subtitle") };
            long borrow = BusinessWords.LoanFor(sim, t, loan);
            LineVm shares = ShopSite.Shares(ctx, t);
            if (shares != null) vm.Lines.Add(shares);
            List<ShopSite> acres = ShopSite.Best(ctx, type, null, self, borrow, out bool _);
            var pitches = new ShopSite[d.Pitches];
            ShopSite best = acres.Count > 0 ? acres[0] : null;
            for (int p = 0; p < d.Pitches; p++)
            {
                if (sim.State.Businesses.OnPitch(p) != null || sim.State.Shops.OnPitch(p) != null) continue;
                pitches[p] = ShopSite.At(ctx, type, p, -1, 0, null, self, borrow);
                if (best == null || pitches[p].Season.Profit > best.Season.Profit) best = pitches[p];
            }
            string id = t.Id, lender = BusinessRules.Defs(sim).LenderId;
            int term = BusinessRules.Defs(sim).TermSeasons;
            LineVm Free(ShopSite site)
            {
                long capital = site.Season.CashNeeded - borrow;
                int tile = site.Pitch >= 0 ? 0 : site.Tile, pitch = site.Pitch;
                return site.Row(ctx, ActionVm.Checked(ctx, pitch >= 0 ? "pitch:" + pitch : "build:" + tile, s.Get("action.buildHere"), ctx.Fmt.Coins(capital), site == best ? ActionKind.Primary : ActionKind.Secondary,
                    at => new FoundBusiness(at, id, tile, capital, self, loan ? new Financing(lender, borrow, term) : null, pitch)), site == best ? s.Get("site.best") : null);
            }
            vm.Lines.Add(LineVm.Header(s.Get("shopPlace.acre")));
            foreach (ShopSite site in acres) vm.Lines.Add(Free(site));
            vm.Lines.Add(new LineVm(s.Get(acres.Count > 0 ? "shopPlace.other" : "shopPlace.none"), s.Get(acres.Count > 0 ? "shopPlace.otherValue" : "shopPlace.noneValue")) { Icon = "field", Action = ShopSite.OnMap(ctx, type, arg) });
            vm.Lines.Add(LineVm.Header(s.Get("shopPlace.square")));
            for (int p = 0; p < d.Pitches; p++)
            {
                if (pitches[p] != null) { vm.Lines.Add(Free(pitches[p])); continue; }
                Business there = sim.State.Businesses.OnPitch(p);
                vm.Lines.Add(new LineVm(ShopWords.Pitch(ctx, p), there != null ? s.Get("shopPlace.taken", "name", BusinessWords.InSentence(ctx, BusinessRules.TypeOf(sim, there)))
                    : s.Get("shopPlace.takenNewcomer", "name", s.Get("shop.newcomerKind." + ShopWords.KindKey(sim.State.Shops.OnPitch(p).Kind))), "pitchRent", type) { Icon = "pitch" });
            }
            return vm;
        }
    }

    /// <summary>A shop's card (spec 017 §7): its Today, its Customers (each shop's share with a *Why?*), its Settings.</summary>
    public static class ShopSheet
    {
        public const string Customers = "customers";

        private static readonly int[][] HourPresets = { new[] { 8, 20 }, new[] { 8, 14 }, new[] { 14, 20 } };

        /// <summary>Today: what's out and in stock, what's been sold.</summary>
        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TeamView.AddToday(ctx, vm, b, t); // ADR 0387: how many work there, and what one more would leave
            var sold = new LineVm(s.Get("shop.soldToday"), ShopWords.Amount(ctx, t.Kind, b.ServedToday), "shopToday", b.Id) { Icon = t.Id };
            long missed = b.CustomersToday - b.ServedToday;
            if (missed * 20 > b.CustomersToday) // over 5% left with nothing: say how many, and what would serve them
            {
                bool milk = t.Kind == ShopKind.Chai && ShopRules.Milk(sim, b) < t.CupMl(b.Quality), empty = t.Kind == ShopKind.Sweets && System.Array.TrueForAll(b.Stock, x => x <= 0), shelf = ShopRules.Stocked(t) && System.Linq.Enumerable.Any(t.Goods, g => b.PutOut[g] > 0 && b.Stock[g] <= 0);
                string n = ShopWords.Amount(ctx, t.Kind, missed);
                sold.Note = (milk || empty || shelf ? null : TeamView.Missed(ctx, b, t, n)) ?? s.Get(milk ? "shop.missedMilk" : empty ? "shop.missedStock" : shelf ? "shop.missedShelf" : "shop.missed", "n", n);
                sold.NoteTone = Tone.Warn;
            }
            vm.Lines.Add(sold);
            vm.Lines.Add(StarsLine(ctx, b));
            if (t.IsMeals) MealsSheet.AddToday(ctx, vm, b, t);
            if (t.Kind == ShopKind.Chai)
            {
                vm.Lines.Add(new LineVm(s.Get("shop.milk"), ctx.Fmt.Litres(ShopRules.Milk(sim, b)), "shopMilk", b.Id) { Icon = "milk" });
                foreach (int g in t.Goods)
                    vm.Lines.Add(new LineVm(s.Get("business.stock", "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey)), ctx.Fmt.Kg(b.Stock[g]), "shopPutOut", BusinessWords.GoodId(b.Id, g))
                        { Icon = sim.Config.Game.Market.Goods[g].Id });
            }
            else if (BazaarRules.Is(t.Kind)) AddPieceToday(ctx, vm, b, t);
            else if (t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery)
            {
                foreach (int g in t.Goods)
                {
                    if (b.PutOut[g] <= 0 && b.Stock[g] <= 0) continue;
                    vm.Lines.Add(new LineVm(s.Get(sim.Config.Game.Market.Goods[g].NameKey), s.Get("shop.outValue", "kg", ctx.Fmt.Quantity(sim.Config.Game.Market.Goods[g], b.Stock[g]), "of", ctx.Fmt.Quantity(sim.Config.Game.Market.Goods[g], b.PutOut[g])), "shopPutOut",
                        BusinessWords.GoodId(b.Id, g)) { Icon = sim.Config.Game.Market.Goods[g].Id, Note = EveningNote(ctx, b, g) });
                }
            }
            GrowthSheet.AddToday(ctx, vm, b, t); // spec 028 §3.10: marketing and khata, a line each
            if (t.Kind != ShopKind.Grocery && (Fee(sim) > Fixed.Zero || b.FeeHeld > 0))
                vm.Lines.Add(new LineVm(s.Get("shop.fee"), ctx.Fmt.Coins(b.FeeHeld), "shopFee", b.Id) { Icon = "coin", Note = s.Get("shop.feeNote") });
        }

        // The tailor's cloth, a piece's price and what goes into it, and the families yet to order (spec 043 §3.8, Preview 57).
        private static void AddPieceToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ShopKindDef d = BazaarRules.Def(sim, t.Kind);
            bool tailor = t.Kind == ShopKind.Tailor;
            if (tailor)
                vm.Lines.Add(new LineVm(s.Get("shop.cloth"), s.Get(b.Stock[d.ClothGood] / d.ClothMetres == 1 ? "shop.clothValue.one" : "shop.clothValue.other",
                    "m", ctx.Fmt.Integer(b.Stock[d.ClothGood]), "n", ctx.Fmt.Integer(b.Stock[d.ClothGood] / d.ClothMetres)), "shopCloth", b.Id) { Icon = "cloth" });
            string note;
            if (tailor)
            {
                ShopWords.TailorPiece(ctx, b, out _, out long metre, out long stitch);
                note = s.Get("shop.pieceNote.tailor", "stitch", ctx.Fmt.Coins(stitch), "m", ctx.Fmt.Integer(d.ClothMetres), "metre", ctx.Fmt.Coins(metre));
            }
            else note = s.Get("shop.pieceNote.carpenter", "cost", ctx.Fmt.Coins(BazaarRules.PieceCost(sim, t.Kind)));
            vm.Lines.Add(new LineVm(s.Get("shop.piece"), ShopWords.Piece(ctx, ShopRules.Price(sim, b, -1)), "shopPiece", b.Id) { Icon = "coin", Note = note });
            if (!tailor && sim.State.Citizens != null)
            {
                int waiting = 0;
                foreach (var h in sim.State.Citizens.Households) if (h.WantsFurniture) waiting++;
                vm.Lines.Add(new LineVm(s.Get("shop.furniture"), ctx.Fmt.Integer(waiting), "shopFurniture", b.Id) { Icon = "population", Note = s.Get("shop.furnitureNote") });
            }
        }

        // Grams that read as at least 0.1 kg: less than this would say "+0.0 kg".
        private const long Shown = 50;

        /// <summary>Whether the good was topped up this evening (spec 037 §3.6): the round is today's and brought some.</summary>
        internal static bool ToppedUp(Simulation sim, Business b, int g)
        {
            return b.Round != null && b.StockedDay == sim.State.Clock.SimTime / 86_400 && b.Round.FromStore[g] + b.Round.FromMarket[g] >= Shown;
        }

        // "Topped up at 16:00: +10 kg (5 kg from your store, 5 kg from the mandi)"; your products say your businesses and bought in.
        private static string EveningNote(ViewContext ctx, Business b, int g)
        {
            Simulation sim = ctx.Sim;
            if (!ToppedUp(sim, b, g)) return null;
            long mine = b.Round.FromStore[g], bought = b.Round.FromMarket[g];
            string key = (mine >= Shown && bought >= Shown ? "shop.eveningBoth" : mine >= Shown ? "shop.eveningStore" : "shop.eveningMarket") + (ShopRules.VegShare(sim, g) > Fixed.Zero ? "" : "Yours");
            return ctx.Strings.Get(key, "h", ctx.Fmt.Integer(ShopRules.Defs(sim).EveningRoundHour), "kg", ctx.Fmt.Kg(mine + bought), "store", ctx.Fmt.Kg(mine), "market", ctx.Fmt.Kg(bought));
        }

        /// <summary>The market fee in force, or zero before the town has a treasury.</summary>
        internal static Fixed Fee(Simulation sim) { return sim.State.Treasury == null ? Fixed.Zero : sim.State.Treasury.MarketRate; }

        /// <summary>What a shopper pays with the market fee on top (spec 040 §3.6, Preview 29): a cup's price for chai, else your price and the fee.</summary>
        private static void AddShopperPrice(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Fixed fee = Fee(sim);
            if (fee <= Fixed.Zero || t.Kind == ShopKind.Grocery) return;
            string value, note;
            if (t.Kind == ShopKind.Chai)
            {
                long yours = Sim.Core.Finance.Money.Value(1, ShopRules.Price(sim, b, -1), 1), paid = Sim.Core.Finance.Money.Value(1, ShopRules.Price(sim, b, -1) * (Fixed.One + fee), 1);
                value = ctx.Fmt.PaiseCoins(paid);
                vm.Lines[vm.Lines.Count - 1].Value = s.Get("shop.perCup", "price", ctx.Fmt.Paise(yours)); // to the paisa, beside what the shopper pays
                note = s.Get("shop.payCupNote", "yours", ctx.Fmt.Paise(yours), "fee", ctx.Fmt.Paise(paid - yours));
            }
            else
            {
                value = s.Get("shop.payPlus", "pct", ctx.Fmt.Percent(fee));
                note = s.Get("shop.payNote", "pct", ctx.Fmt.Percent(fee));
            }
            vm.Lines.Add(new LineVm(s.Get("shop.pays"), value, "shopFee", b.Id) { Icon = "coin", Note = note });
        }

        /// <summary>Its stars (§3.5): the card's Today for a shop and the mill.</summary>
        internal static LineVm StarsLine(ViewContext ctx, Business b)
        {
            return new LineVm(ctx.Strings.Get("shop.reputation"), ShopWords.Stars(ctx, b.Stars), "shopStars", b.Id) { Icon = "star" };
        }

        /// <summary>
        /// Customers (spec 017 §7): today's customers of its kind and your share, then each shop open today (yours, the village's, the
        /// town's) with its terms and share, and those no shop could serve.
        /// </summary>
        internal static void AddCustomers(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ShopsState st = sim.State.Shops;
            long lost = st.LostToday[(int)t.Kind], all = Everyone(sim, t.Kind) - lost;
            vm.Lines.Add(new LineVm(s.Get("shop.today"), s.Get("shop.todayValue", "n", ShopWords.Amount(ctx, t.Kind, all + lost), "pct", ctx.Fmt.Percent(Share(b.CustomersToday, all + lost))),
                "shopToday", b.Id) { Icon = "population" });
            foreach (Business x in sim.State.Businesses.Businesses)
            {
                if (x.Status != BusinessStatus.Open || BusinessRules.TypeOf(sim, x).Kind != t.Kind) continue;
                string name = x == b ? s.Get("shop.you") : s.Get("shop.yourOther", "name", ShopMoveSheet.Where(ctx, x)); // its pitch, shop-house or your acre
                vm.Lines.Add(new LineVm(name, ctx.Fmt.Percent(Share(x.CustomersToday, all + lost)), "shopShare", ShopWords.ShareId(x))
                    { Icon = t.Id, Note = ShopWords.Terms(ctx, t.Kind, x.PriceFactor, x.Quality, x.Stars, ShopRules.WaitMinutes(x.LastArrivals, x.LastCapacity)) });
                if (x == b) GrowthSheet.AddCustomers(ctx, vm, b, t); // its own parts of the score: marketing, khata
            }
            List<Rival> rivals = st.All();
            for (int i = 0; i < rivals.Count; i++)
            {
                Rival r = rivals[i];
                if (r.Kind != t.Kind) continue;
                vm.Lines.Add(new LineVm(ShopWords.Rival(ctx, r), ctx.Fmt.Percent(Share(r.CustomersToday, all + lost)), "shopShare", ShopWords.ShareId(i))
                    { Icon = ShopWords.RivalIcon(ctx, r), Note = r.Mall ? ShopWords.MallTakes(ctx, r) : ShopWords.Terms(ctx, t.Kind, r.PriceFactor, ShopRules.RivalQuality(sim, r), r.Stars, ShopRules.WaitMinutes(r.LastArrivals, ShopRules.RivalCapacity(sim, r))) });
            }
            vm.Lines.Add(new LineVm(s.Get("shop.lost"), ShopWords.Amount(ctx, t.Kind, lost), "shopLost", b.Id) { Icon = "population" });
            GrowthSheet.AddReaction(ctx, vm, b, t); // what the village shop does about your share, in words
        }

        /// <summary>Today's customers of a kind: every shop's, and those no shop could serve.</summary>
        internal static long Everyone(Simulation sim, ShopKind kind)
        {
            long all = sim.State.Shops.LostToday[(int)kind];
            foreach (Business x in sim.State.Businesses.Businesses) if (x.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, x).Kind == kind) all += x.CustomersToday;
            foreach (Rival r in sim.State.Shops.All()) if (r.Kind == kind) all += r.CustomersToday;
            return all;
        }

        internal static Fixed Share(long part, long all) { return all <= 0 ? Fixed.Zero : Fixed.FromRatio(part, all); }

        /// <summary>The tea stall's milk a day, Change cycling the presets (on its Supply tab).</summary>
        internal static void AddMilkADay(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id, own = b.OwnPerDay;
            Fixed fee = b.Fee;
            bool market = b.BuyFromMarket;
            int open = b.OpenHour, close = b.CloseHour;
            long need = ShopRules.DefaultMilk(sim, t, b.TileId) * t.CupMl(b.Quality) / t.CupMilkMl; // good cups take more
            var milkPresets = new List<long>();
            foreach (long v in new[] { need, need * 3 / 2, need / 2 }) if (v > 0 && !milkPresets.Contains(v)) milkPresets.Add(v);
            if (milkPresets.Count == 0) milkPresets.Add(0);
            long nextMilk = milkPresets[(milkPresets.IndexOf(own) + 1) % milkPresets.Count];
            var milk = new LineVm(s.Get("business.milkADay"), ctx.Fmt.Litres(own), "shopMilk", id) { Icon = "milk" };
            milk.Action = new ActionVm("milkADay", s.Get("business.change"), ctx.Fmt.Litres(nextMilk), ActionKind.Secondary, true, null, at => new SetBusiness(at, id, open, close, fee, nextMilk, market));
            vm.Lines.Add(milk);
        }

        /// <summary>
        /// What you set for the day (Preview 65 A, ADR 0324): hours, price, quality and what it puts out, each choice a button with the one in use
        /// marked. The tea stall's milk a day and every shop's buying at the market are on its Supply tab (spec 030 §3.5, US-268).
        /// </summary>
        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id, own = b.OwnPerDay;
            Fixed fee = b.Fee;
            bool market = b.BuyFromMarket;
            if (!t.IsMeals) // a kitchen's two sittings are fixed
            {
                var hours = new List<ActionVm>();
                var seen = new List<string>();
                foreach (int[] h in new[] { new[] { t.OpenHour, t.CloseHour }, HourPresets[0], HourPresets[1], HourPresets[2], new[] { b.OpenHour, b.CloseHour } }) // its own usual day stays a choice
                {
                    string words = BusinessWords.Hours(ctx, h[0], h[1]);
                    if (seen.Contains(words)) continue;
                    seen.Add(words);
                    int from = h[0], to = h[1];
                    hours.Add(Pick("hours:" + from + "-" + to, words, SolarSheet.LightChoice(ctx, b, from, to), at => new SetBusiness(at, id, from, to, fee, own, market)));
                }
                vm.Lines.Add(new LineVm(s.Get("business.hours"), BusinessWords.Hours(ctx, b.OpenHour, b.CloseHour), "businessHours", id)
                    { Tabs = hours, TabOn = "hours:" + b.OpenHour + "-" + b.CloseHour, Note = SolarSheet.LightNote(ctx, b) });
            }

            bool set = ManagerSheet.Sets(ctx, b); // a manager sets price, quality and the stall each morning: plain rows, no choices
            int quality = b.Quality;
            Fixed factor = b.PriceFactor;
            string unit = t.Kind == ShopKind.Sweets ? "Kg" : t.Kind == ShopKind.Chai ? "Cup" : BazaarRules.Is(t.Kind) ? "Piece" : null;
            var price = new LineVm(s.Get(set ? "shop.price" : "shop.price" + (unit ?? "s")), set ? Capital(ShopWords.Price(ctx, t.Kind, factor)) : ShopWords.Price(ctx, t.Kind, factor), "shopPrice", id) { Icon = "coin" };
            if (!set)
            {
                var levels = new List<Fixed>(ShopRules.Defs(sim).PricePresets);
                if (!levels.Contains(factor)) levels.Add(factor);
                levels.Sort();
                price.Tabs = new List<ActionVm>();
                foreach (Fixed level in levels)
                {
                    Fixed pick = level;
                    string off = PriceOff(ctx, level);
                    price.Tabs.Add(Pick("price:" + level.Raw, unit == null ? Capital(off) : PriceNumber(ctx, t.Kind, level), unit == null ? null : off, at => new SetShop(at, id, pick, quality)));
                }
                price.TabOn = "price:" + factor.Raw;
            }
            vm.Lines.Add(price);
            AddShopperPrice(ctx, vm, b, t);

            // Quality (§3.5, ADR 0092): standard or good, and what good means at this kind of shop.
            if (t.Kind != ShopKind.Grocery && !BazaarRules.Is(t.Kind)) // one grade: a kirana, a tailor, a carpenter
            {
                var q = new LineVm(s.Get("shop.quality"), ShopWords.Quality(ctx, quality, true), "shopQuality", id) { Icon = "star" };
                if (!set)
                {
                    q.Tabs = new List<ActionVm>();
                    foreach (int grade in new[] { 1, 2 })
                    {
                        int pick = grade;
                        q.Tabs.Add(Pick("quality:" + grade, ShopWords.Quality(ctx, grade, true), grade == 2 ? s.Get("shop.good." + t.Kind.ToString().ToLowerInvariant()) : null, at => new SetShop(at, id, factor, pick)));
                    }
                    q.TabOn = "quality:" + quality;
                }
                vm.Lines.Add(q);
            }

            if (t.IsMeals) MealsSheet.AddSettings(ctx, vm, b, t); // its sittings and its menu
            if (t.Kind == ShopKind.Sweets) // the day's batches: its own choice, a manager's shop too
                foreach (int g in t.Products)
                {
                    string good = sim.Config.Game.Market.Goods[g].Id;
                    vm.Lines.Add(KgADay(ctx, g, b.Mix[g], BusinessSheet.MixPresets(sim, t, g, b.TileId), "recipeMix", id, set, v => at => new SetMix(at, id, good, v)));
                }
            if (ShopRules.Stocked(t))
            {
                long[] usual = ShopRules.DefaultPutOut(sim, t, b.TileId);
                foreach (int g in t.Goods)
                {
                    string good = sim.Config.Game.Market.Goods[g].Id;
                    vm.Lines.Add(KgADay(ctx, g, b.PutOut[g], new List<long> { usual[g], usual[g] * 3 / 2, usual[g] / 2, 0L }, "shopPutOut", id, set, v => at => new SetStallGoods(at, id, good, v)));
                }
            }
        }

        private static string Capital(string words) { return char.ToUpperInvariant(words[0]) + words.Substring(1); }

        /// <summary>One choice on a row of them; the one in use is the row's <see cref="LineVm.TabOn"/>.</summary>
        internal static ActionVm Pick(string id, string label, string detail, Func<long, Command> make) { return new ActionVm(id, label, detail, ActionKind.Secondary, true, null, make); }

        /// <summary>"10% less", "usual", "20% more".</summary>
        private static string PriceOff(ViewContext ctx, Fixed factor)
        {
            if (factor == Fixed.One) return ctx.Strings.Get("shop.priceUsual");
            return ctx.Strings.Get(factor > Fixed.One ? "shop.priceMore" : "shop.priceLess", "pct", ctx.Fmt.Percent(factor > Fixed.One ? factor - Fixed.One : Fixed.One - factor));
        }

        /// <summary>A kg's, a cup's or a piece's price at this level, the number alone.</summary>
        private static string PriceNumber(ViewContext ctx, ShopKind kind, Fixed factor)
        {
            if (BazaarRules.Is(kind)) return ctx.Fmt.Amount(Sim.Core.Finance.Money.Value(1, BazaarRules.Reference(ctx.Sim, kind) * factor, 1));
            return ctx.Fmt.Decimal2(ShopRules.Reference(ctx.Sim, kind, kind == ShopKind.Chai ? -1 : ShopRules.Defs(ctx.Sim).Kind(kind).References[0].Key) * factor);
        }

        /// <summary>A good's kg a day: none, then the amounts from least to most, with the one in use among them. A good with nothing to choose, or set by a manager, is a plain row.</summary>
        private static LineVm KgADay(ViewContext ctx, int good, long now, List<long> amounts, string why, long id, bool set, Func<long, Func<long, Command>> make)
        {
            var g = ctx.Sim.Config.Game.Market.Goods[good];
            var picks = new List<ActionVm>();
            var shown = new List<string> { Kg(ctx, now) };
            var list = new List<long> { now };
            foreach (long v in amounts)
                if (!shown.Contains(Kg(ctx, v))) { shown.Add(Kg(ctx, v)); list.Add(v); } // two that read alike are one choice
            list.Sort();
            bool choose = !set && list.Count > 1;
            foreach (long v in list) picks.Add(Pick("kg:" + g.Id + ":" + v, Kg(ctx, v), null, make(v)));
            return new LineVm(ctx.Strings.Get(!choose ? "shop.putOut" : g.Unit == GoodUnit.Litre ? "shop.litresADay" : "shop.kgADay", "good", ctx.Strings.Get(g.NameKey)), now == 0 ? Kg(ctx, 0) : ctx.Fmt.Quantity(g, now), why, BusinessWords.GoodId(id, good))
                { Icon = g.Id, Tabs = choose ? picks : null, TabOn = choose ? "kg:" + g.Id + ":" + now : null };
        }

        private static string Kg(ViewContext ctx, long grams) { return grams == 0 ? ctx.Strings.Get("growth.none") : ctx.Fmt.KgNumber(grams); }
    }

    /// <summary>The village square (spec 017 §3.4): the banyan's three pitches, whose shop is on each, or free to rent.</summary>
    public static class SquareView
    {
        internal static void AddPitches(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            ShopDefs d = ShopRules.Defs(sim);
            if (d == null || sim.State.Businesses == null) return;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("square.pitches")));
            for (int p = 0; p < d.Pitches; p++)
            {
                Business b = sim.State.Businesses.OnPitch(p);
                if (b != null)
                {
                    BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                    vm.Lines.Add(new LineVm(ShopWords.Pitch(ctx, p), s.Get("square.yours", "name", BusinessWords.InSentence(ctx, t)), "pitchRent", b.Type)
                        { Icon = t.Id, Action = ActionVm.Open("pitch:" + p, s.Get("action.see"), new SheetRequest("Business", b.Id)), Note = BusinessSheet.StatusText(ctx, b) });
                    continue;
                }
                Rival newcomer = sim.State.Shops.OnPitch(p);
                if (newcomer != null)
                {
                    vm.Lines.Add(NewcomerLine(ctx, ShopWords.Pitch(ctx, p), newcomer));
                    continue;
                }
                bool open = false;
                foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types) if (t.IsShop && BusinessRules.Unlocked(sim, t)) open = true;
                vm.Lines.Add(new LineVm(ShopWords.Pitch(ctx, p), s.Get("square.free", "rent", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.PitchRent))), "pitchRent", 0)
                {
                    Icon = "pitch",
                    Action = new ActionVm("pitch:" + p, s.Get("square.openShop"), null, ActionKind.Open, open, open ? null : s.Get("businesses.locked.village"), null, new SheetRequest("Businesses", 0)),
                });
            }
            Rival cart = sim.State.Shops.Newcomers.Find(x => x.Pitch < 0);
            if (cart != null) vm.Lines.Add(NewcomerLine(ctx, s.Get("square.cart"), cart)); // ADR 0095 §2: every pitch was taken
        }

        /// <summary>A newcomer in the square: whose, its terms, its share's *Why?* (spec 017 §3.7).</summary>
        private static LineVm NewcomerLine(ViewContext ctx, string label, Rival r)
        {
            Simulation sim = ctx.Sim;
            return new LineVm(label, ctx.Strings.Get("square.newcomer", "name", ctx.Strings.Get("shop.newcomerKind." + ShopWords.KindKey(r.Kind))), "shopShare",
                ShopWords.ShareId(sim.State.Shops.All().IndexOf(r)))
            {
                Icon = ShopWords.RivalIcon(ctx, r),
                Note = ShopWords.Terms(ctx, r.Kind, r.PriceFactor, ShopRules.RivalQuality(sim, r), r.Stars, ShopRules.WaitMinutes(r.LastArrivals, ShopRules.RivalCapacity(sim, r))),
            };
        }
    }
}
