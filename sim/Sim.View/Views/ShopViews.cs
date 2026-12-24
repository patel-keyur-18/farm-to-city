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
            if (!r.Newcomer) return Rival(ctx, ShopRules.Defs(ctx.Sim).Rivals[r.Def]);
            if (r.Owner != 0) return ctx.Strings.Get("shop.ownedStall", "owner", StoryWords.Name(ctx, r.Owner), "kind", ctx.Strings.Get("story.stall.kind." + KindKey(r.Kind))); // a hand's own stall (spec 029 §3.6)
            return ctx.Strings.Get("shop.newcomer", "name", ctx.Strings.Get("shop.newcomerKind." + KindKey(r.Kind)),
                "where", r.Pitch >= 0 ? ctx.Strings.Get("shop.newcomerOn", "pitch", Pitch(ctx, r.Pitch)) : ctx.Strings.Get("shop.newcomerCart"));
        }

        /// <summary>A rival's picture: its place on the map, the halwai's, or a newcomer's cart ("newcomer_chai").</summary>
        public static string RivalIcon(ViewContext ctx, Rival r)
        {
            if (r.Newcomer) return "newcomer_" + KindKey(r.Kind);
            RivalDef d = ShopRules.Defs(ctx.Sim).Rivals[r.Def];
            if (d.Kind == ShopKind.Meals) return "restaurant"; // the town dhaba, off the map
            if (BazaarRules.Is(d.Kind)) return KindKey(d.Kind); // the village's tailor and carpenter: their own picture
            return "place_" + (d.Tile >= 0 ? ShopResearch.PlaceKind(ctx.Sim, d.Tile) : "halwai");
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
            vm.Lines.Add(LineVm.Header(s.Get("shopPlace.square")));
            long borrow = BusinessWords.LoanFor(sim, t, loan);
            for (int p = 0; p < d.Pitches; p++)
            {
                Business there = sim.State.Businesses.OnPitch(p);
                Rival newcomer = sim.State.Shops.OnPitch(p);
                var line = new LineVm(ShopWords.Pitch(ctx, p), there != null ? s.Get("shopPlace.taken", "name", BusinessWords.Name(ctx, BusinessRules.TypeOf(sim, there)))
                    : newcomer != null ? s.Get("shopPlace.takenNewcomer", "name", s.Get("shop.newcomerKind." + ShopWords.KindKey(newcomer.Kind)))
                    : s.Get("shopPlace.free", "rent", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.PitchRent))), "pitchRent", type) { Icon = "pitch" };
                if (there == null && newcomer == null)
                {
                    long capital = BusinessRules.Projected(sim, t, self, BusinessRules.DefaultOwnPerDay(sim, t, d.SquareTile), t.Fee, borrow, null, p).CashNeeded - borrow;
                    int pitch = p;
                    string id = t.Id, lender = BusinessRules.Defs(sim).LenderId;
                    int term = BusinessRules.Defs(sim).TermSeasons;
                    line.Action = ActionVm.Checked(ctx, "pitch:" + p, s.Get("action.buildHere"), ctx.Fmt.Coins(capital), ActionKind.Primary,
                        at => new FoundBusiness(at, id, 0, capital, self, loan ? new Financing(lender, borrow, term) : null, pitch));
                    line.Note = s.Get("shopPlace.share", "pct", ctx.Fmt.Percent(ShopRules.ExpectedShare(sim, t.Kind, ShopGroup.Village, d.SquareTile)));
                }
                vm.Lines.Add(line);
            }
            vm.Lines.Add(LineVm.Header(s.Get("shopPlace.acre")));
            var acre = new LineVm(s.Get("shopPlace.acreRow"), s.Get("shopPlace.acreValue"))
                { Icon = "field", Action = ActionVm.Open("acre", s.Get("shopPlace.chooseAcre"), new SheetRequest("BusinessPlacement", type, arg)) };
            Fixed best = Fixed.Zero; // the share your nearest free acre would get (ADR 0093): far from the square, few pass by
            foreach (HutPlaceVm place in BusinessPlacement.Places(ctx, sim.Config.Game.Businesses.IndexOfType(t.Id)))
            {
                Fixed share = place.Allowed ? ShopRules.ExpectedShare(sim, t.Kind, ShopGroup.Village, place.TileId) : Fixed.Zero;
                if (share > best) best = share;
            }
            if (best > Fixed.Zero) acre.Note = s.Get("shopPlace.acreShare", "pct", ctx.Fmt.Percent(best));
            vm.Lines.Add(acre);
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
            vm.Lines.Add(new LineVm(s.Get("shop.soldToday"), ShopWords.Amount(ctx, t.Kind, b.ServedToday), "shopToday", b.Id) { Icon = t.Id });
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
                    vm.Lines.Add(new LineVm(s.Get(sim.Config.Game.Market.Goods[g].NameKey), s.Get("shop.outValue", "kg", ctx.Fmt.Kg(b.Stock[g]), "of", ctx.Fmt.Kg(b.PutOut[g])), "shopPutOut",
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
                    { Icon = ShopWords.RivalIcon(ctx, r), Note = ShopWords.Terms(ctx, t.Kind, r.PriceFactor, ShopRules.RivalQuality(sim, r), r.Stars, ShopRules.WaitMinutes(r.LastArrivals, ShopRules.RivalCapacity(sim, r))) });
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

        /// <summary>Settings: hours, price, what a stall puts out (the tea stall's snacks); its milk and buying at the market are on its Supply tab.</summary>
        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            Fixed fee = b.Fee;
            long own = b.OwnPerDay;
            bool market = b.BuyFromMarket;
            int open = b.OpenHour, close = b.CloseHour;
            int hi = 0;
            for (int i = 0; i < HourPresets.Length; i++) if (HourPresets[i][0] == open && HourPresets[i][1] == close) hi = i;
            int[] next = HourPresets[(hi + 1) % HourPresets.Length];
            if (t.IsMeals) MealsSheet.AddSettings(ctx, vm, b, t); // its two sittings are fixed; its menu is the choice
            else
            {
                var hours = new LineVm(s.Get("business.hours"), BusinessWords.Hours(ctx, open, close), "businessHours", id);
                hours.Action = ActionVm.Checked(ctx, "hours", s.Get("business.change"), BusinessWords.Hours(ctx, next[0], next[1]), ActionKind.Secondary,
                    at => new SetBusiness(at, id, next[0], next[1], fee, own, market));
                vm.Lines.Add(hours);
            }

            var presets = ShopRules.Defs(sim).PricePresets;
            int pi = 0;
            for (int i = 0; i < presets.Count; i++) if (presets[i] == b.PriceFactor) pi = i;
            Fixed nextPrice = presets[(pi + 1) % presets.Count];
            var price = new LineVm(s.Get("shop.price"), ShopWords.Price(ctx, t.Kind, b.PriceFactor), "shopPrice", id) { Icon = "coin", Note = t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery ? null : ShopWords.PriceSetting(ctx, b.PriceFactor) };
            int quality = b.Quality, nextQuality = 3 - b.Quality;
            price.Action = new ActionVm("price", s.Get("business.change"), ShopWords.Price(ctx, t.Kind, nextPrice), ActionKind.Secondary, true, null, at => new SetShop(at, id, nextPrice, quality));
            vm.Lines.Add(price);
            AddShopperPrice(ctx, vm, b, t);

            // Quality (§3.5, ADR 0092): standard or good, and what good costs this kind of shop.
            if (t.Kind != ShopKind.Grocery && !BazaarRules.Is(t.Kind)) // one grade: a kirana, a tailor, a carpenter
            {
                Fixed factor = b.PriceFactor;
                var q = new LineVm(s.Get("shop.quality"), ShopWords.Quality(ctx, quality, true), "shopQuality", id)
                    { Icon = "star", Note = s.Get("shop.qualityNote." + t.Kind.ToString().ToLowerInvariant()) };
                q.Action = new ActionVm("quality", s.Get("business.change"), ShopWords.Quality(ctx, nextQuality, true), ActionKind.Secondary, true, null, at => new SetShop(at, id, factor, nextQuality));
                vm.Lines.Add(q);
            }

            if (t.Kind == ShopKind.Sweets) BusinessSheet.AddMixFor(ctx, vm, b, t);
            // The tea stall's milk a day and every shop's buying at the market are on its Supply tab (spec 030 §3.5, US-268).
            if (ShopRules.Stocked(t))
            {
                long[] usual = ShopRules.DefaultPutOut(sim, t, b.TileId);
                foreach (int g in t.Goods)
                {
                    var list = new List<long>();
                    foreach (long v in new[] { usual[g], usual[g] * 3 / 2, usual[g] / 2, 0L }) if (!list.Contains(v)) list.Add(v);
                    long nextPut = list[(list.IndexOf(b.PutOut[g]) + 1) % list.Count];
                    string good = sim.Config.Game.Market.Goods[g].Id;
                    var line = new LineVm(s.Get("shop.putOut", "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey)), ctx.Fmt.Kg(b.PutOut[g]), "shopPutOut", BusinessWords.GoodId(id, g)) { Icon = good };
                    line.Action = new ActionVm("put:" + good, s.Get("business.change"), ctx.Fmt.Kg(nextPut), ActionKind.Secondary, true, null, at => new SetStallGoods(at, id, good, nextPut));
                    vm.Lines.Add(line);
                }
            }
            if (t.IsMeals) { GrowthSheet.AddSettings(ctx, vm, b, t); return; } // the kitchen buys from your store, your businesses, then the market
            GrowthSheet.AddSettings(ctx, vm, b, t); // spec 028 §3.10: marketing and khata
        }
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
