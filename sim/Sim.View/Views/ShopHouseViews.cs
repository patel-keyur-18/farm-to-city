using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>A shop-house's shop on the house sheet (spec 037 §3.5, Preview 51): your shop, or let, offered or empty.</summary>
    public static class ShopHouseRows
    {
        public const string RentWhy = "shopHouseRent", LetWhy = "shopHouseLet";

        internal static void Add(ViewContext ctx, SheetVm vm, Building b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            vm.Lines.Add(LineVm.Header(s.Get("shophouse.shop")));
            Business mine = ShopHouseRules.ShopOf(sim, b);
            if (mine != null)
            {
                BusinessTypeDef t = BusinessRules.TypeOf(sim, mine);
                vm.Lines.Add(new LineVm(BusinessWords.Name(ctx, t), s.Get("shophouse.yourShop", "stars", ShopWords.Stars(ctx, mine.Stars), "status", BusinessSheet.StatusText(ctx, mine)), "shopStars", mine.Id)
                    { Icon = t.Id, Action = ActionVm.Open("business:" + mine.Id, s.Get("action.see"), new SheetRequest("Business", mine.Id)) });
                return;
            }
            if (ShopHouseRules.IsLet(b))
            {
                HomesDef d = FlatRules.Def(sim);
                long season = sim.Config.Game.Population.LeaseSeasons, k = LeaseRules.Season(sim) - b.ShopLeaseStart + 1;
                var row = new LineVm(s.Get("shop.trade." + d.ShopTrades[b.ShopTrade]), s.Get("shophouse.let", "rent", ctx.Fmt.Coins(b.ShopRent), "k", ctx.Fmt.Integer(System.Math.Min(season, k)), "n", ctx.Fmt.Integer(season),
                    "jobs", ctx.Fmt.Integer(d.ShopJobs)), RentWhy, id) { Icon = "family_house" };
                if (b.ShopEnding) row.Note = s.Get("shophouse.ending");
                else row.Action = ActionVm.Checked(ctx, "endShop:" + id, s.Get("shophouse.end"), null, ActionKind.Secondary, at => new EndShopLease(at, id));
                vm.Lines.Add(row);
                if (!b.ShopEnding && ShopHouseRules.InLastSeason(sim, b)) Renewal(ctx, vm, b);
                return;
            }
            if (b.ShopOffered)
            {
                vm.Lines.Add(new LineVm(s.Get("shophouse.waiting"), s.Get("shophouse.waitingValue"), LetWhy, id)
                    { Action = ActionVm.Checked(ctx, "takeBack:" + id, s.Get("shophouse.takeBack"), null, ActionKind.Secondary, at => new EndShopLease(at, id)) });
                return;
            }
            vm.Lines.Add(new LineVm(s.Get("shophouse.open"), s.Get("shophouse.openValue"), LetWhy, id)
                { Action = ActionVm.Open("shopHere:" + id, s.Get("shophouse.openGo"), new SheetRequest(ShopHereSheet.Kind, id)) });
            vm.Lines.Add(new LineVm(s.Get("shophouse.letRow"), s.Get("shophouse.letValue", "rent", ctx.Fmt.Coins(ShopHouseRules.MarketRent(sim, b.TileId)), "jobs", ctx.Fmt.Integer(FlatRules.Def(sim).ShopJobs)), RentWhy, id)
                { Action = ActionVm.Checked(ctx, "letShop:" + id, s.Get("shophouse.letGo"), null, ActionKind.Secondary, at => new LetShop(at, id)) });
        }

        // The lease's last season: the raise within the cap (the default) or the rent kept, a row each.
        private static void Renewal(ViewContext ctx, SheetVm vm, Building b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            bool keep = (LeaseChoice)b.ShopRenewal == LeaseChoice.Keep;
            foreach (LeaseChoice c in new[] { LeaseChoice.Market, LeaseChoice.Keep })
            {
                bool chosen = (c == LeaseChoice.Keep) == keep;
                long rent = c == LeaseChoice.Keep ? System.Math.Min(b.ShopRent, ShopHouseRules.MarketRent(sim, b.TileId)) : ShopHouseRules.Allowed(sim, b);
                LeaseChoice pick = c;
                var row = new LineVm(s.Get(c == LeaseChoice.Keep ? "shophouse.keep" : "shophouse.raise", "rent", ctx.Fmt.Coins(rent)), s.Get(chosen ? "shophouse.chosen" : "shophouse.atEnd"));
                if (!chosen) row.Action = ActionVm.Checked(ctx, "renewShop:" + (int)c, s.Get("action.choose"), null, ActionKind.Secondary, at => new RenewShopLease(at, id, pick));
                vm.Lines.Add(row);
            }
        }

        // A pucca house that fronts a road may be made a shop-house (spec 037 §3.3's conversion).
        internal static void Convert(ViewContext ctx, SheetVm vm, Building b)
        {
            Simulation sim = ctx.Sim;
            if (!b.Pucca || b.Layout == HouseLayout.ShopHouse || !ShopHouseRules.RoadFront(sim, b.TileId)) return;
            long id = b.Id;
            vm.Lines.Add(new LineVm(ctx.Strings.Get("make.shop"), ctx.Strings.Get("shophouse.convertValue"), FlatViews.HouseWhy, id)
                { Action = ActionVm.Checked(ctx, "shopify:" + id, ctx.Strings.Get("shophouse.convertGo"), null, ActionKind.Secondary, at => new SetHouseLayout(at, id, HouseLayout.ShopHouse)) });
        }

        /// <summary>A let shop's rent: the base × the place × prices, the jobs and the flood.</summary>
        internal static WhyVm Why(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Building b = sim.State.Land.FindBuilding(id);
            if (b == null) return new WhyVm { Title = s.Get("why.shopHouse.title"), Value = s.Get("town.noHome") };
            HomesDef d = FlatRules.Def(sim);
            var vm = new WhyVm { Title = s.Get("why.shopHouse.title"), Value = ctx.Fmt.Coins(ShopHouseRules.IsLet(b) ? b.ShopRent : ShopHouseRules.MarketRent(sim, b.TileId)) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.shopHouse.rent", "base", ctx.Fmt.Coins(d.ShopRent), "market", ctx.Fmt.Coins(ShopHouseRules.MarketRent(sim, b.TileId))), null));
            vm.Rows.Add(new WhyRowVm(s.Get("why.shopHouse.tenant", "n", ctx.Fmt.Integer(sim.Config.Game.Population.LeaseSeasons), "jobs", ctx.Fmt.Integer(d.ShopJobs), "pct", ctx.Fmt.Percent(d.ShopTenantChance)), null));
            if (b.ShopRepair > 0) vm.Rows.Add(new WhyRowVm(s.Get("why.shopHouse.repair"), ctx.Fmt.Coins(b.ShopRepair)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.shopHouse.flood"), null));
            return vm;
        }

        /// <summary>Opening or letting: your own shop's gains beside a shopkeeper's rent.</summary>
        internal static WhyVm Choice(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Building b = sim.State.Land.FindBuilding(id);
            if (b == null) return new WhyVm { Title = s.Get("why.shopHouseChoice.title"), Value = s.Get("town.noHome") };
            HomesDef d = FlatRules.Def(sim);
            var vm = new WhyVm { Title = s.Get("why.shopHouseChoice.title") };
            vm.Rows.Add(new WhyRowVm(s.Get("why.shopHouseChoice.own", "share", ctx.Fmt.Percent(d.ShopFitOutShare), "front", ctx.Fmt.Decimal2(d.RoadFrontScore)), null));
            vm.Rows.Add(new WhyRowVm(s.Get("why.shopHouseChoice.let", "rent", ctx.Fmt.Coins(ShopHouseRules.MarketRent(sim, b.TileId))), null));
            return vm;
        }
    }

    /// <summary>"Your shop here" (Preview 51): a new shop of one of the four kinds, or one of yours moved in.</summary>
    public static class ShopHereSheet
    {
        public const string Kind = "ShopHere";

        public static SheetVm Build(ViewContext ctx, long house)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "family_house", Title = s.Get("shophouse.hereTitle"), Subtitle = s.Get("make.subtitle", "home", TownWords.Home(ctx, house), "who", s.Get("flat.shopWord")) };
            BusinessDefs d = BusinessRules.Defs(sim);
            vm.Lines.Add(LineVm.Header(s.Get("shophouse.openNew")));
            for (int i = 0; i < d.Types.Count; i++)
            {
                BusinessTypeDef t = d.Types[i];
                if (!t.IsShop || t.Kind == ShopKind.Meals || !BusinessRules.Unlocked(sim, t) || ShopHouseRules.CanHaveShop(sim, house, t) != RejectReason.None) continue;
                long fit = ShopRules.BuildingCost(sim, t, ShopRules.ShopHousePitch);
                vm.Lines.Add(new LineVm(BusinessWords.Name(ctx, t), fit > 0 ? s.Get("shophouse.fitOut", "amount", ctx.Fmt.Coins(fit)) : s.Get("shophouse.noFitOut"))
                    { Icon = t.Id, Action = ActionVm.Open("plan:" + t.Id, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", i, BusinessWords.PlanArg(false, false, 0, -1, house))).As(s.Get("mill.planIt"), ExitSheet.Again(ctx, t)) });
            }
            bool headed = false;
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                if (b.Status != BusinessStatus.Open || b.House == house || !t.IsShop || t.Kind == ShopKind.Meals) continue;
                if (!headed) vm.Lines.Add(LineVm.Header(s.Get("shophouse.moveYours")));
                headed = true;
                long id = b.Id;
                vm.Lines.Add(new LineVm(s.Get("shophouse.yourAt", "name", BusinessWords.Name(ctx, t), "where", ShopMoveSheet.Where(ctx, b)),
                    s.Get("shophouse.moveValue", "stars", ShopWords.Stars(ctx, b.Stars), "amount", ctx.Fmt.Coins(ShopRules.BuildingCost(sim, t, ShopRules.ShopHousePitch))))
                    { Icon = t.Id, Action = ActionVm.Checked(ctx, "move:" + id, s.Get("shophouse.move"), null, ActionKind.Secondary, at => new MoveShop(at, id, house)) });
            }
            return vm;
        }
    }

    /// <summary>Where a shop may move (Preview 51, screen 8): a free pitch or a free shop-house of yours; and the move's card.</summary>
    public static class ShopMoveSheet
    {
        public const string Kind = "ShopMove";

        /// <summary>A shop's place in words: its pitch, its shop-house or your acre.</summary>
        public static string Where(ViewContext ctx, Business b)
        {
            return b.House > 0 ? TownWords.Home(ctx, b.House) : b.Pitch >= 0 ? ShopWords.Pitch(ctx, b.Pitch) : ctx.Strings.Get("shop.yourAcre");
        }

        /// <summary>Whether a shop can move: any kind, open (ADR 0387).</summary>
        internal static bool Moves(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            return b.Status == BusinessStatus.Open && t.IsShop && sim.Config.Game.Shops != null;
        }

        public static SheetVm Build(ViewContext ctx, long businessId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(businessId);
            if (b == null) return new SheetVm { Icon = "business", Title = s.Get("reject.UnknownBusiness") };
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("shophouse.moveTitle", "name", BusinessWords.InSentence(ctx, t)), Subtitle = s.Get("shophouse.moveSubtitle", "n", ctx.Fmt.Integer(t.BuildHours)) };
            long id = b.Id;
            ShopSite now = ShopSite.Of(ctx, b), best = now;
            List<ShopSite> acres = ShopSite.Best(ctx, b.Type, b, false, 0, out bool more);
            var others = new List<ShopSite>();
            for (int p = 0; p < sim.Config.Game.Shops.Pitches; p++)
                if (sim.State.Businesses.OnPitch(p) == null && sim.State.Shops?.OnPitch(p) == null) others.Add(ShopSite.At(ctx, b.Type, p, -1, 0, b));
            var houses = new List<ShopSite>();
            if (FlatRules.Def(sim) != null)
                foreach (Building h in sim.State.Land.Buildings)
                    if (h.Id != b.House && ShopHouseRules.CanHaveShop(sim, h.Id, t) == RejectReason.None) houses.Add(ShopSite.At(ctx, b.Type, -1, -1, h.Id, b));
            foreach (ShopSite x in acres) if (x.Season.Profit > best.Season.Profit) best = x;
            foreach (ShopSite x in others) if (x.Season.Profit > best.Season.Profit) best = x;
            foreach (ShopSite x in houses) if (x.Season.Profit > best.Season.Profit) best = x;
            LineVm shares = ShopSite.Shares(ctx, t, b);
            if (shares != null) vm.Lines.Add(shares);
            vm.Lines.Add(new LineVm(s.Get("shophouse.now", "where", PeopleWords.Mid(now.Pitch < 0 && now.House == 0 ? PeopleWords.Field(ctx, b.TileId) : now.Name(ctx))), now.Value(ctx), ShopSite.Why, now.Id)
                { Icon = now.Pitch >= 0 ? "pitch" : now.House > 0 ? "family_house" : t.Id, Note = now.Near(ctx), Tag = best == now ? s.Get("site.bestNow") : null });
            LineVm Row(ShopSite x)
            {
                int tile = x.Tile, pitch = x.Pitch;
                long house = x.House;
                LineVm line = x.Row(ctx, ActionVm.Checked(ctx, house > 0 ? "moveHouse:" + house : pitch >= 0 ? "movePitch:" + pitch : "moveAcre:" + tile, s.Get("site.move"), null, x == best ? ActionKind.Primary : ActionKind.Secondary,
                    at => house > 0 ? new MoveShop(at, id, house) : pitch >= 0 ? new MoveShop(at, id, 0, pitch) : new MoveShop(at, id, 0, -1, tile)), x == best ? s.Get("site.bestNow") : null);
                if (x.Season.Profit < now.Season.Profit) { line.Note = s.Get(now.Pitch >= 0 ? "shophouse.lessPitch" : "shophouse.less"); line.NoteTone = Tone.Warn; }
                return line;
            }
            vm.Lines.Add(LineVm.Header(s.Get("shopPlace.acre")));
            foreach (ShopSite x in acres) vm.Lines.Add(Row(x));
            if (acres.Count == 0 || more) vm.Lines.Add(new LineVm(s.Get(acres.Count > 0 ? "shopPlace.other" : "shopPlace.none"), s.Get(acres.Count > 0 ? "shopPlace.otherValue" : "shopPlace.noneValue")) { Icon = "field", Action = ShopSite.OnMap(ctx, b.Type, BusinessWords.MoveArg(b)) });
            if (houses.Count > 0) vm.Lines.Add(LineVm.Header(s.Get("shophouse.houses")));
            foreach (ShopSite x in houses) vm.Lines.Add(Row(x));
            if (others.Count > 0) vm.Lines.Add(LineVm.Header(s.Get("shopPlace.square")));
            foreach (ShopSite x in others) vm.Lines.Add(Row(x));
            return vm;
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, MoveShop c)
        {
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(c.BusinessId), moved = after.State.Businesses.Find(c.BusinessId);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            string to = c.House > 0 ? TownWords.Home(ctx, c.House) : c.Pitch >= 0 ? ShopWords.Pitch(ctx, c.Pitch) : ShopSite.At(ctx, b.Type, -1, c.Tile, 0, b).Name(ctx);
            vm.Subtitle = s.Get("shophouse.cardFromTo", "name", BusinessWords.Name(ctx, t), "from", Where(ctx, b), "to", to);
            long got = 0;
            foreach (var e in moved.Ledger.Entries)
                if (e.DescriptionKey == "ledger.businessSold")
                    foreach (var p in e.Postings) if (p.Account == Sim.Core.Finance.Account.Cash) got = p.Amount;
            vm.Rows.Add(new ConfirmRowVm(s.Get("shophouse.cardFit"), ctx.Fmt.Coins(ShopRules.BuildingCost(sim, t, c.House > 0 ? ShopRules.ShopHousePitch : c.Pitch))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("shophouse.cardSold"), ctx.Fmt.Coins(got)));
            if (c.Pitch >= 0 && c.House <= 0 && b.Pitch < 0) vm.Rows.Add(new ConfirmRowVm(s.Get("shophouse.cardRent"), ctx.Fmt.Coins(MarketRules.Indexed(sim, sim.Config.Game.Shops.PitchRent))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("shophouse.cardShut"), s.Get("shophouse.cardHours", "n", ctx.Fmt.Integer(t.BuildHours))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("shophouse.cardKeeps"), s.Get("shophouse.cardKeepsValue", "stars", ShopWords.Stars(ctx, b.Stars))));
            vm.Reassure = true;
        }
    }
}
