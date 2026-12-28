using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The two-storey pucca house as the player reads it (US-303, spec 037 §7, Preview 5): flat by flat, the layout choice, and who is away.</summary>
    public static class FlatViews
    {
        public const string MakeKind = "MakePucca", BuildKind = "BuildHome";
        public const string FlatWhy = "flatRent", HouseWhy = "flats", TerraceWhy = "terrace", AwayWhy = "moveOut", NewWhy = "puccaNew";

        private static readonly string[] Floors = { "ground", "first", "second", "third" };

        /// <summary>"Ground floor 1", "First floor 2"; four a floor in a big building.</summary>
        public static string FlatName(ViewContext ctx, Building b, int flat)
        {
            return ctx.Strings.Get("flat." + Floors[FlatRules.Floor(b, flat)], "n", ctx.Fmt.Integer((flat - 1) % FlatRules.PerFloor(b) + 1));
        }

        /// <summary>A household's home with its floor: "Pucca house 1, first floor 2".</summary>
        public static string Where(ViewContext ctx, Household x)
        {
            string home = TownWords.Home(ctx, x.HomeId);
            return x.Flat == 0 ? home : ctx.Strings.Get("flat.where", "home", home, "flat", FlatName(ctx, ctx.Sim.State.Land.FindBuilding(x.HomeId), x.Flat).ToLowerInvariant());
        }

        /// <summary>The market rent of every home in a house under a layout, all let.</summary>
        private static long Yield(ViewContext ctx, int tileId, HouseLayout layout)
        {
            if (layout == HouseLayout.ShopHouse) return 2 * FlatRules.Rent(ctx.Sim, tileId, 3) + ShopHouseRules.MarketRent(ctx.Sim, tileId); // two upstairs flats and the shop let
            if (layout == HouseLayout.BigBuilding) return BigBuildingRules.Yield(ctx.Sim, tileId);
            return layout == HouseLayout.Flats ? 2 * (FlatRules.Rent(ctx.Sim, tileId, 1) + FlatRules.Rent(ctx.Sim, tileId, 3)) : UpgradeRules.PuccaRent(ctx.Sim, tileId);
        }

        private static ActionVm Open(string id, string label, SheetRequest to, ActionKind kind = ActionKind.Secondary)
        {
            return new ActionVm(id, label, null, kind, true, null, null, to);
        }

        private static ActionVm See(ViewContext ctx, Household x) { return Open("household:" + x.Id, ctx.Strings.Get("action.see"), new SheetRequest("Household", x.Id)); }

        /// <summary>A house let by the floor on its acre's sheet: the building with Join (or its works), a row a flat, the terrace.</summary>
        internal static void HouseRows(ViewContext ctx, SheetVm vm, Building b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BuildProject works = UpgradeRules.Underway(sim, b.Id);
            bool shop = b.Layout == HouseLayout.ShopHouse, big = b.Layout == HouseLayout.BigBuilding;
            var head = new LineVm(s.Get(shop ? "flat.shophouse" : big ? "flat.big" : "flat.house", "home", TownWords.Home(ctx, b.Id)),
                works == null ? s.Get(shop ? "flat.shopYield" : "flat.yield", "rent", ctx.Fmt.Coins(Yield(ctx, b.TileId, b.Layout))) : WorksValue(ctx, works), HouseWhy, b.Id) { Icon = big ? BigBuildingSheet.Icon : "family_house" };
            if (works == null && !b.Builders && !big) // a big building stays one (spec 047 §3.3)
            {
                long id = b.Id;
                HouseLayout to = shop ? HouseLayout.Flats : HouseLayout.OneFamily;
                ActionVm join = ActionVm.Checked(ctx, "join:" + id, s.Get(shop ? "action.fourFlats" : "action.join"), null, ActionKind.Secondary, at => new SetHouseLayout(at, id, to));
                int families = 0;
                foreach (Household x in sim.State.Citizens.Households) if (x.HomeId == b.Id) families++;
                head.Action = families > 1 ? join.As(join.Label, s.Get("flat.live", "n", ctx.Fmt.Integer(families))) : join;
            }
            vm.Lines.Add(head);
            if (works != null)
            {
                if (!works.Working) BuildingSheet.Site(ctx, vm, works); // working: the head row says when it is ready (Preview 5)
                AwayRows(ctx, vm, b);
                return;
            }
            if (shop)
            {
                ShopHouseRows.Add(ctx, vm, b);
                vm.Lines.Add(LineVm.Header(s.Get("flat.flats")));
            }
            for (int i = 0; i < FlatRules.Homes(b); i++) vm.Lines.Add(FlatRow(ctx, b, FlatRules.FlatNumber(b, i)));
            vm.Lines.Add(new LineVm(s.Get("flat.terrace"), s.Get("flat.terraceValue"), TerraceWhy, b.Id));
            if (!shop && !big && !b.Builders) ShopHouseRows.Convert(ctx, vm, b);
        }

        /// <summary>The families of a house, on the same page: two of one name also say whose they are.</summary>
        private static List<Household> Beside(Simulation sim, Building b) { return sim.State.Citizens.Households.FindAll(h => h.HomeId == b.Id || h.AwayHomeId == b.Id); }

        private static LineVm FlatRow(ViewContext ctx, Building b, int flat)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Household x = FlatRules.In(sim, b, flat);
            Household lodger = null;
            foreach (Household h in sim.State.Citizens.Households) if (h.AwayHomeId == b.Id && h.AwayFlat == flat) lodger = h;
            string value = x != null ? s.Get("flat.let", "family", TownWords.Household(ctx, x, Beside(sim, b)), "rent", RentWords(ctx, x))
                : lodger != null ? s.Get("flat.lodger", "family", TownWords.Household(ctx, lodger, Beside(sim, b)))
                : s.Get("flat.empty");
            var line = new LineVm(FlatName(ctx, b, flat), value, x == null && lodger == null ? null : FlatWhy, b.Id * 100 + flat);
            Household who = x ?? lodger;
            if (who != null) line.Action = See(ctx, who);
            return line;
        }

        private static string RentWords(ViewContext ctx, Household x)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (x.LeaseRent <= 0) return HouseholdRules.HasHand(sim, x) ? s.Get("flat.inPay") : s.Get("flat.noLease");
            long season = sim.Config.Game.Population.LeaseSeasons, left = LeaseRules.SeasonsLeft(sim, x);
            return s.Get("flat.rentLease", "rent", ctx.Fmt.Coins(x.LeaseRent), "k", ctx.Fmt.Integer(System.Math.Max(1, season - left + 1)), "n", ctx.Fmt.Integer(season));
        }

        private static string WorksValue(ViewContext ctx, BuildProject p)
        {
            string what = ctx.Strings.Get(p.Layout == HouseLayout.ShopHouse ? "flat.works.shophouse" : p.Kind == UpgradeDef.Divide
                ? p.Layout == HouseLayout.Flats ? "flat.works.divide" : "flat.works.join"
                : p.Layout == HouseLayout.Flats ? "flat.works.flats" : "flat.works.single");
            return p.Working ? ctx.Strings.Get("flat.worksReady", "what", what, "time", ctx.Fmt.Duration(System.Math.Max(0, p.ReadyAt - ctx.Now))) : what;
        }

        /// <summary>The building row of a house under works, and the families away from it with what their rent loses.</summary>
        internal static string Works(ViewContext ctx, BuildProject p) { return WorksValue(ctx, p); }

        internal static void AwayRows(ViewContext ctx, SheetVm vm, Building b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BuildProject works = UpgradeRules.Underway(sim, b.Id);
            foreach (Household x in sim.State.Citizens.Households)
            {
                if (x.HomeId == b.Id && x.Away)
                {
                    string where = s.Get(x.AwayHomeId == 0 ? "away.relatives" : "away.yourHouse");
                    string back = works != null && works.Layout == HouseLayout.Flats ? s.Get("flat.ground", "n", ctx.Fmt.Integer(1)).ToLowerInvariant() : s.Get("away.theHouse");
                    vm.Lines.Add(new LineVm(TownWords.Household(ctx, x, Beside(sim, b)), s.Get("away.back", "where", where, "to", back), AwayWhy, x.Id) { Action = See(ctx, x) });
                    if (x.RentCut > 0 || x.Rent > 0) vm.Lines.Add(new LineVm(s.Get("away.rentRow"), s.Get("away.rentLess", "rent", ctx.Fmt.Coins(Lost(ctx, x, works))), AwayWhy, x.Id));
                }
                else if (x.AwayHomeId == b.Id && !FlatRules.Divided(b))
                    vm.Lines.Add(new LineVm(TownWords.Household(ctx, x, Beside(sim, b)), s.Get("away.lodging"), AwayWhy, x.Id) { Action = See(ctx, x) });
            }
        }

        /// <summary>This season's rent not asked: what is counted so far, and what the rest of the works will add.</summary>
        internal static long Lost(ViewContext ctx, Household x, BuildProject works)
        {
            Simulation sim = ctx.Sim;
            if (works == null || !works.Working || x.Rent <= 0) return x.RentCut;
            Building temp = x.AwayHomeId > 0 ? sim.State.Land.FindBuilding(x.AwayHomeId) : null;
            long paid = temp == null ? 0 : System.Math.Min(x.Rent, FlatRules.HomeRent(sim, temp, x.AwayFlat));
            long season = sim.Clock.SecondsPerSeason, close = (ctx.Now / season + 1) * season, to = System.Math.Min(works.ReadyAt, close);
            return x.RentCut + Money.MulRate(x.Rent - paid, Fixed.FromRatio(System.Math.Max(0, to - x.AwaySince), season));
        }

        /// <summary>What happens to the family while the works go on, in words (the card says which, spec 037 §3.3).</summary>
        internal static string MoveWords(ViewContext ctx, Building b, long hours)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Household x = FlatRules.In(sim, b, 0);
            if (x == null) return s.Get("move.nobody");
            string family = TownWords.Household(ctx, x);
            Building temp = FlatRules.LodgingFor(sim, x, b, out int flat);
            long rent = x.LeaseRent;
            if (temp != null) return s.Get(rent > 0 ? "move.yours" : "move.yoursNoRent", "family", family);
            long lost = Money.MulRate(rent, Fixed.FromRatio(System.Math.Min(hours * 3600, sim.Clock.SecondsPerSeason), sim.Clock.SecondsPerSeason));
            return rent > 0 ? s.Get("move.relatives", "family", family, "rent", ctx.Fmt.Coins(lost / Money.Coin * Money.Coin)) : s.Get("move.relativesNoRent", "family", family);
        }

        // ---- make a family house pucca: a row a layout ----

        public static SheetVm Make(ViewContext ctx, long buildingId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Building b = sim.State.Land.FindBuilding(buildingId);
            if (b == null) return new SheetVm { Icon = "family_house", Title = s.Get("town.noHome") };
            Household x = FlatRules.In(sim, b, 0);
            var vm = new SheetVm
            {
                Icon = "family_house", Title = s.Get("make.title"),
                Subtitle = s.Get("make.subtitle", "home", TownWords.Home(ctx, b.Id), "who", x == null ? s.Get("town.houseEmpty").ToLowerInvariant() : TownWords.HouseholdMid(ctx, x)),
            };
            BuildQuote q = UpgradeRules.Quote(sim, BuildProject.Yours);
            vm.Lines.Add(new LineVm(s.Get("make.cost"), s.Get("make.costValue", "cost", ctx.Fmt.Coins(q.Total), "hours", ctx.Fmt.Integer(q.Hours)), UpgradeSheet.Why, b.Id));
            vm.Lines.Add(new LineVm(s.Get("make.while"), MoveWords(ctx, b, q.Hours), AwayWhy, x == null ? -1 : x.Id));
            foreach (HouseLayout layout in new[] { HouseLayout.Flats, HouseLayout.OneFamily, HouseLayout.ShopHouse })
            {
                long id = b.Id;
                HouseLayout to = layout;
                bool flats = layout == HouseLayout.Flats, shop = layout == HouseLayout.ShopHouse;
                var line = new LineVm(s.Get(shop ? "make.shop" : flats ? "make.flats" : "make.single"), s.Get(shop ? "make.shopValue" : flats ? "make.flatsValue" : "make.oneValue", "rent", ctx.Fmt.Coins(Yield(ctx, b.TileId, layout))), HouseWhy, b.Id);
                ActionVm choose = ActionVm.Checked(ctx, "make:" + (int)layout, s.Get("action.choose"), null, flats ? ActionKind.Primary : ActionKind.Secondary, at => new UpgradeHouse(at, id, to));
                UpgradeCheck c = UpgradeRules.Check(sim, b, layout);
                line.Action = shop && !ShopHouseRules.RoadFront(sim, b.TileId) ? choose.As(choose.Label, s.Get("make.noRoad"))
                    : c.Offered ? choose : choose.As(choose.Label, UpgradeSheet.State(ctx, c, null));
                vm.Lines.Add(line);
            }
            return vm;
        }

        // ---- build a home: a row a kind ----

        /// <summary>From the Township a home's kind is chosen first (spec 037 §3.4, Preview 5).</summary>
        public static bool Chooses(Simulation sim) { return UpgradeRules.On(sim) && FlatRules.Def(sim) != null; }

        public static SheetVm Build(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int room = sim.Config.Game.Population.HousesPerAcre - HouseRules.HousesOn(sim, tileId);
            var vm = new SheetVm { Icon = "family_house", Title = s.Get("buildHome.title"), Subtitle = s.Plural("buildHome.room", System.Math.Max(0, room)) };
            LineVm big = BigBuildingSheet.Choice(ctx, tileId); // from the Town, on an empty acre (spec 047 §3.3, Preview 76)
            if (big != null) vm.Subtitle = s.Get("buildHome.roomBig", "n", ctx.Fmt.Integer(room));

            ActionVm kutcha = HomesteadSheet.BuildKutcha(ctx, tileId);
            long cost = TownSheet.HouseCost(sim);
            vm.Lines.Add(new LineVm(s.Get("buildHome.kutcha"), s.Get("buildHome.kutchaValue", "cost", ctx.Fmt.Coins(cost), "hours", ctx.Fmt.Integer(ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1).Hours),
                "rent", ctx.Fmt.Coins(LeaseRules.MarketRent(sim, tileId))), HomesteadSheet.CostWhy, tileId)
            { Action = kutcha.As(s.Get("action.build"), kutcha.DisabledReason) });

            BuildQuote q = ConstructionRules.Quote(sim, UpgradeDef.New, BuildProject.Yours, 1);
            UpgradeWhy why = UpgradeRules.CanBuildNew(sim, tileId);
            string blocked = why == UpgradeWhy.Offered ? null
                : why == UpgradeWhy.LandValue ? s.Get("buildHome.landValue", "have", ctx.Fmt.Percent(LandValueRules.Of(sim, tileId)), "need", ctx.Fmt.Percent(UpgradeRules.Def(sim).PuccaMinLandValue))
                : why == UpgradeWhy.Water ? s.Get("upgrade.state.water") : s.Get("buildHome.quarters");
            foreach (HouseLayout layout in new[] { HouseLayout.Flats, HouseLayout.OneFamily, HouseLayout.ShopHouse })
            {
                HouseLayout to = layout;
                bool flats = layout == HouseLayout.Flats, shop = layout == HouseLayout.ShopHouse;
                string value = s.Get("buildHome.puccaValue", "cost", ctx.Fmt.Coins(q.Total), "hours", ctx.Fmt.Integer(q.Hours));
                if (blocked == null) value = s.Get(shop ? "buildHome.shopRent" : "buildHome.puccaRent", "value", value, "rent", ctx.Fmt.Coins(Yield(ctx, tileId, layout)));
                ActionVm build = ActionVm.Checked(ctx, "buildPucca:" + (int)layout, s.Get("action.build"), null, ActionKind.Secondary, at => new BuildFamilyHouse(at, tileId, null, true, to));
                string refused = blocked ?? (shop && !ShopHouseRules.RoadFront(sim, tileId) ? s.Get("make.noRoad") : null);
                vm.Lines.Add(new LineVm(s.Get(shop ? "buildHome.shop" : flats ? "buildHome.flats" : "buildHome.single"), value, NewWhy, tileId * 10L + (int)layout) { Action = refused == null ? build : build.As(build.Label, refused) });
                if (flats && big != null) vm.Lines.Add(big);
            }
            BuildToSellSheets.Section(ctx, vm, tileId, blocked == null, blocked); // with your firm open, a house a waiting family buys (spec 038 §3.5)
            return vm;
        }

        // ---- the divide or join card ----

        internal static void ConvertCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, SetHouseLayout c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Building b = sim.State.Land.FindBuilding(c.BuildingId);
            bool divide = c.Layout == HouseLayout.Flats;
            bool shop = c.Layout == HouseLayout.ShopHouse;
            Household x = FlatRules.In(sim, b, 0);
            BuildQuote q = FlatRules.DivideQuote(sim);
            vm.Title = s.Get(shop ? "convert.shopTitle" : divide ? "convert.divideTitle" : "convert.joinTitle");
            vm.Subtitle = s.Get("make.subtitle", "home", TownWords.Home(ctx, b.Id), "who", x == null ? s.Get("town.houseEmpty").ToLowerInvariant() : TownWords.HouseholdMid(ctx, x));
            vm.Rows.Add(new ConfirmRowVm(s.Get(shop ? "convert.shopCost" : divide ? "convert.divideCost" : "convert.joinCost"), ctx.Fmt.Coins(sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get(shop ? "convert.shopRent" : "convert.rent"), s.Get("convert.rentValue", "from", ctx.Fmt.Coins(Yield(ctx, b.TileId, b.Layout)), "to", ctx.Fmt.Coins(Yield(ctx, b.TileId, c.Layout)))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), true));
            vm.Reassure = true;
        }

        internal static string ConvertWarning(ViewContext ctx, SetHouseLayout c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Building b = sim.State.Land.FindBuilding(c.BuildingId);
            BuildQuote q = FlatRules.DivideQuote(sim);
            string timing = s.Get("convert.timing", "hours", ctx.Fmt.Integer(q.Hours));
            Household x = FlatRules.In(sim, b, 0);
            if (x == null) return timing;
            string family = TownWords.Household(ctx, x), after;
            if (c.Layout == HouseLayout.OneFamily) after = s.Get("convert.join", "family", family);
            else if (c.Layout == HouseLayout.ShopHouse) after = s.Get("convert.shop", "family", family);
            else
            {
                long flat = FlatRules.Rent(sim, b.TileId, 1);
                after = x.LeaseRent > flat
                    ? s.Get("convert.divideDrop", "family", family, "from", ctx.Fmt.Coins(x.LeaseRent), "to", ctx.Fmt.Coins(flat))
                    : s.Get("convert.divide", "family", family);
            }
            return timing + " " + MoveWords(ctx, b, q.Hours) + " " + after;
        }

        // ---- Why? ----

        /// <summary>A flat's rent (id: building × 100 + flat).</summary>
        internal static WhyVm Why(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Building b = sim.State.Land.FindBuilding(id / 100);
            int flat = (int)(id % 100);
            if (b == null) return new WhyVm { Title = s.Get("why.flatRent.title"), Value = s.Get("town.noHome") };
            HomesDef d = FlatRules.Def(sim);
            Household x = FlatRules.In(sim, b, flat);
            bool let = x != null && x.LeaseRent > 0;
            var vm = new WhyVm { Title = s.Get("why.flatRent.title"), Value = ctx.Fmt.Coins(let ? x.LeaseRent : FlatRules.HomeRent(sim, b, flat)) }; // what the row says
            if (let) vm.Rows.Add(new WhyRowVm(s.Get("why.flatRent.market"), ctx.Fmt.Coins(FlatRules.HomeRent(sim, b, flat))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.flatRent.base"), ctx.Fmt.Coins(d.FlatBaseRent)));
            int floor = FlatRules.Floor(b, flat);
            Fixed share = d.FloorRent[floor];
            if (floor > 0) vm.Rows.Add(new WhyRowVm(s.Get("why.flatRent." + Floors[floor]), share == Fixed.One ? s.Get("why.flatRent.same")
                : s.Get(share > Fixed.One ? "why.flatRent.more" : "why.flatRent.less", "pct", ctx.Fmt.Percent(share > Fixed.One ? share - Fixed.One : Fixed.One - share))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.flatRent.place"), LandValueViews.Mult(ctx, LeaseRules.Place(sim, b.TileId))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.flatRent.prices"), LandValueViews.Mult(ctx, sim.State.Market.PriceIndex)));
            if (let) vm.Rows.Add(new WhyRowVm(s.Get("why.flatRent.lease"), RentWords(ctx, x)));
            PopulationDefs p = sim.Config.Game.Population;
            vm.Rows.Add(new WhyRowVm(s.Get("why.flatRent.cap"), s.Get("why.flatRent.capValue", "cap", ctx.Fmt.Integer(p.MaxRise.MulRatio(100, 1).RoundToLong()), "pct", ctx.Fmt.Integer(p.BurdenLimit.MulRatio(100, 1).RoundToLong()))));
            vm.Footnote = s.Get("why.flatRent.lesson");
            return vm;
        }

        internal static WhyVm WhyHouse(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Building b = sim.State.Land.FindBuilding(id);
            int tile = b == null ? 0 : b.TileId;
            if (b != null && b.Layout == HouseLayout.BigBuilding)
            {
                var all = new WhyVm { Title = s.Get("why.flats.bigTitle"), Value = ctx.Fmt.Coins(Yield(ctx, tile, b.Layout)) };
                for (int floor = 0; floor < BigBuildingRules.Floors; floor++) all.Rows.Add(new WhyRowVm(s.Get("why.flats." + Floors[floor]), s.Get("why.flats.four", "rent", ctx.Fmt.Coins(FlatRules.FloorRent(sim, tile, floor)))));
                all.Rows.Add(new WhyRowVm(s.Get("why.flats.tax"), s.Get("why.flats.taxFlat", "value", ctx.Fmt.Coins(FlatRules.Def(sim).PuccaValue / 4))));
                all.Footnote = s.Get("why.big.lesson");
                return all;
            }
            long flats = Yield(ctx, tile, HouseLayout.Flats), one = Yield(ctx, tile, HouseLayout.OneFamily);
            var vm = new WhyVm { Title = s.Get("why.flats.title"), Value = ctx.Fmt.Coins(flats) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.flats.ground"), s.Get("why.flats.two", "rent", ctx.Fmt.Coins(FlatRules.Rent(sim, tile, 1)))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.flats.first"), s.Get("why.flats.two", "rent", ctx.Fmt.Coins(FlatRules.Rent(sim, tile, 3)))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.flats.single"), ctx.Fmt.Coins(one)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.flats.tax"), s.Get("why.flats.taxValue", "value", ctx.Fmt.Coins(FlatRules.Def(sim).PuccaValue))));
            vm.Footnote = s.Get("why.flats.lesson");
            return vm;
        }

        internal static WhyVm WhyTerrace(ViewContext ctx, long id)
        {
            var s = ctx.Strings;
            var vm = new WhyVm { Title = s.Get("why.terrace.title"), Value = s.Get("why.terrace.value") };
            vm.Rows.Add(new WhyRowVm(s.Get("why.terrace.text"), null));
            vm.Footnote = s.Get("why.terrace.lesson");
            return vm;
        }

        internal static WhyVm WhyAway(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new WhyVm { Title = s.Get("why.moveOut.title"), Value = s.Get("why.moveOut.value") };
            vm.Rows.Add(new WhyRowVm(s.Get("why.moveOut.where"), s.Get("why.moveOut.whereValue")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.moveOut.rent"), s.Get("why.moveOut.rentValue")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.moveOut.belong"), s.Get("why.moveOut.belongValue")));
            vm.Footnote = s.Get("why.moveOut.lesson");
            return vm;
        }

        internal static WhyVm WhyNew(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int tile = (int)(id / 10);
            var layout = (HouseLayout)(id % 10);
            BuildQuote q = ConstructionRules.Quote(sim, UpgradeDef.New, BuildProject.Yours, 1);
            var vm = new WhyVm { Title = s.Get("why.puccaNew.title"), Value = ctx.Fmt.Coins(q.Total) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.puccaNew.materials"), ctx.Fmt.Coins(q.Materials)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.puccaNew.masons"), ctx.Fmt.Coins(q.MasonPay)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.puccaNew.needs"), s.Get("why.puccaNew.needsValue", "need", ctx.Fmt.Percent(UpgradeRules.Def(sim).PuccaMinLandValue))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.puccaNew.rent"), ctx.Fmt.Coins(Yield(ctx, tile, layout))));
            vm.Footnote = s.Get("why.flats.lesson");
            return vm;
        }
    }
}
