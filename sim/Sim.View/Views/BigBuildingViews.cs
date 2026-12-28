using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The big building as the player reads it (US-345, spec 047 §3.3, Preview 76): the offer on a house acre's page and on *Build a home*, the card before
    /// paying, the acre while it goes up with where its families are, and the *Why?* of its price.
    /// </summary>
    public static class BigBuildingSheet
    {
        public const string Why = "bigBuilding", Icon = "big_building"; // IconBank draws big_building_s

        private static ActionVm Build(ViewContext ctx, int tileId, string detail, ActionKind kind)
        {
            return ActionVm.Checked(ctx, "bigBuilding:" + tileId, ctx.Strings.Get("action.build"), detail, kind, at => new PutUpBigBuilding(at, tileId));
        }

        /// <summary>The first row of an acre of yours with houses, from the Town; null where one stands or goes up, or none may (a builder's acre, the labour quarters).</summary>
        internal static LineVm Offer(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            if (!BigBuildingRules.On(sim) || sim.State.Land.Tiles[tileId].Terrain != Terrain.Farm || BigBuildingRules.Underway(sim, tileId) != null) return null;
            List<Building> standing = BigBuildingRules.Standing(sim, tileId);
            int homes = 0;
            bool shop = false;
            foreach (Building b in standing)
            {
                if (b.Builders || b.Layout == HouseLayout.BigBuilding) return null;
                homes += FlatRules.Homes(b);
                shop |= b.Layout == HouseLayout.ShopHouse;
            }
            if (standing.Count == 0) return null;
            var s = ctx.Strings;
            ActionVm build = Build(ctx, tileId, ctx.Fmt.Integer(BigBuildingRules.Quote(sim, tileId, BuildProject.Yours).Total / Money.Coin), ActionKind.Primary);
            string value = shop ? s.Get("big.shopFirst") : s.Get("big.offerValue", "n", ctx.Fmt.Integer(BigBuildingRules.Flats - homes),
                "rent", ctx.Fmt.Coins(BigBuildingRules.Yield(sim, tileId) - BigBuildingRules.YieldNow(sim, tileId)));
            return new LineVm(s.Get("big.offer"), value, Why, tileId) { Icon = Icon, Action = build.Enabled ? build : build.As(build.Label) };
        }

        /// <summary>The choice on *Build a home* for an empty acre: its whole price, hours and rent; null before the Town or beside a house.</summary>
        internal static LineVm Choice(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            if (!BigBuildingRules.On(sim) || HouseRules.HousesOn(sim, tileId) > 0 || sim.State.Land.Tiles[tileId].Terrain != Terrain.Farm) return null;
            var s = ctx.Strings;
            BuildQuote q = BigBuildingRules.Quote(sim, tileId, BuildProject.Yours);
            return new LineVm(s.Get("big.choice"), s.Get("buildHome.puccaRent", "value", s.Get("buildHome.puccaValue", "cost", ctx.Fmt.Coins(q.Total), "hours", ctx.Fmt.Integer(q.Hours)),
                "rent", ctx.Fmt.Coins(BigBuildingRules.Yield(sim, tileId))), Why, tileId) { Action = Build(ctx, tileId, null, ActionKind.Secondary) };
        }

        // ---- while it goes up ----

        /// <summary>A family moved out for one or home in one: the building's own line says it, not a line for each of them.</summary>
        internal static bool Moves(Simulation sim, Household x)
        {
            Building home = sim.State.Land.FindBuilding(x.HomeId);
            return home != null && (home.Layout == HouseLayout.BigBuilding || BigBuildingRules.Underway(sim, home.TileId) != null);
        }

        private static List<Household> Families(Simulation sim, int tileId)
        {
            var ids = new HashSet<long>();
            foreach (Building b in BigBuildingRules.Standing(sim, tileId)) ids.Add(b.Id);
            return sim.State.Citizens.Households.FindAll(x => ids.Contains(x.HomeId));
        }

        /// <summary>The acre under works: the building and when it is ready, its site, and its families in three lines, not one by one.</summary>
        internal static void Works(ViewContext ctx, SheetVm vm, int tileId, BuildProject p)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Lines.Add(new LineVm(s.Get("big.name"), p.Working ? s.Get("big.ready", "time", ctx.Fmt.Duration(System.Math.Max(0, p.ReadyAt - ctx.Now)))
                : s.Get("build.waitingFor", "good", BuildingSheet.Good(ctx, ConstructionRules.Missing(sim, p))), Why, tileId) { Icon = Icon });
            BuildingSheet.Site(ctx, vm, p, head: false);
            List<Household> here = Families(sim, tileId);
            if (here.Count == 0) return;
            vm.Lines.Add(LineVm.Header(s.Plural("big.families", here.Count)));
            if (!p.Working)
            {
                vm.Lines.Add(new LineVm(s.Get("big.atHome"), s.Get("big.atHomeValue"), FlatViews.AwayWhy, -1));
                return;
            }
            int yours = 0, relatives = 0;
            long less = 0;
            foreach (Household x in here)
            {
                if (x.Away && x.AwayHomeId > 0) yours++; else relatives++;
                less += FlatViews.Lost(ctx, x, p);
            }
            if (yours > 0) vm.Lines.Add(new LineVm(s.Get("big.inYours"), s.Plural("big.backWhenDone", yours), FlatViews.AwayWhy, -1));
            if (relatives > 0) vm.Lines.Add(new LineVm(s.Get("big.withRelatives"), s.Plural("big.backWhenDone", relatives), FlatViews.AwayWhy, -1));
            vm.Lines.Add(new LineVm(s.Get("away.rentRow"), s.Get("away.rentLess", "rent", ctx.Fmt.Coins(less)), FlatViews.AwayWhy, -1));
        }

        // ---- the card ----

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, PutUpBigBuilding c)
        {
            var s = ctx.Strings;
            List<Building> standing = BigBuildingRules.Standing(sim, c.TileId);
            int homes = 0;
            foreach (Building b in standing) homes += FlatRules.Homes(b);
            vm.Title = homes == 0 ? s.Get("big.cardNew") : s.Plural("big.cardTitle", homes);
            vm.Subtitle = null;
            vm.Tight = true;
            // Its own words for the masons' row: then why your firm is not building it is left out, so every price shows with the largest text.
            BuildingSheet.CardRows(ctx, vm, BigBuildingRules.Quote(sim, c.TileId, BuildProject.Yours), "build.cardNowYours", "build.cardAfterYours", sim.State.Ledger.Cash, after.State.Ledger.Cash,
                standing.Count == 0 ? null : s.Plural("big.cardMasons", standing.Count));
        }

        /// <summary>The card's closing words: how long the families are away, what rent that loses and when it is ready.</summary>
        internal static string Warning(ViewContext ctx, Simulation sim, Simulation after, PutUpBigBuilding c)
        {
            var s = ctx.Strings;
            BuildProject p = BigBuildingRules.Underway(after, c.TileId);
            string ready = s.Get("big.cardReady", "time", Kept(ctx.Fmt.Duration(ConstructionRules.EstimateReady(after, p))));
            int families = Families(sim, c.TileId).Count;
            if (families == 0) return ready;
            long less = RentLost(sim, c.TileId, p.Hours) / Money.Coin * Money.Coin;
            return s.Plural(less > 0 ? "big.cardOut" : "big.cardOutFree", families, "time", Kept(ctx.Fmt.Duration(p.Hours * 3600L)), "rent", ctx.Fmt.Coins(less)) + " " + ready;
        }

        /// <summary>A time that never breaks across two lines.</summary>
        private static string Kept(string time) { return time.Replace(' ', '\u00a0'); }

        /// <summary>The rent the families would not pay while they are away: each in the next empty home of yours at the lower of the two rents, else with relatives at none.</summary>
        public static long RentLost(Simulation sim, int tileId, long hours)
        {
            var free = new List<long>();
            HashSet<long> taken = FlatRules.AllTaken(sim);
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (b.TileId == tileId || b.Builders || b.ForSale || !HouseRules.IsHouse(sim, b) || UpgradeRules.Underway(sim, b.Id) != null) continue;
                int first = free.Count;
                for (int i = 0; i < FlatRules.Homes(b); i++)
                    if (!FlatRules.IsTaken(b, FlatRules.FlatNumber(b, i), taken)) free.Add(FlatRules.HomeRent(sim, b, FlatRules.FlatNumber(b, i)));
                if (b.Id == sim.State.Citizens.OfferHouseId && free.Count > first) free.RemoveAt(first); // one is kept for a hand's family
            }
            long lost = 0;
            int at = 0;
            foreach (Building b in BigBuildingRules.Standing(sim, tileId))
                foreach (Household x in sim.State.Citizens.Households)
                {
                    if (x.HomeId != b.Id) continue;
                    long paid = at < free.Count ? System.Math.Min(x.Rent, free[at++]) : 0;
                    lost += Money.MulRate(x.Rent - paid, Fixed.FromRatio(hours * 3600, sim.Clock.SecondsPerSeason));
                }
            return lost;
        }

        // ---- Why? ----

        internal static WhyVm WhyPrice(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int tile = (int)id;
            BuildProject p = BigBuildingRules.Underway(sim, tile);
            List<Building> standing = BigBuildingRules.Standing(sim, tile);
            bool shop = false, stands = false;
            int reused = 0;
            foreach (Building b in standing) { shop |= b.Layout == HouseLayout.ShopHouse; stands |= b.Layout == HouseLayout.BigBuilding; if (b.Pucca) reused++; }
            var vm = new WhyVm { Title = s.Get("why.big.title") };
            long rent = BigBuildingRules.Yield(sim, tile);
            if (p != null || stands) // paid already: what it was paid and what it will let for
            {
                if (p != null) vm.Rows.Add(new WhyRowVm(s.Get("why.big.paid"), ctx.Fmt.Coins(p.Paid)));
                vm.Value = ctx.Fmt.Coins(p?.Paid ?? rent);
                vm.Rows.Add(new WhyRowVm(s.Get("why.big.rentAll"), ctx.Fmt.Coins(rent)));
                vm.Footnote = s.Get("why.big.lesson");
                return vm;
            }
            ConstructionDef d = ConstructionRules.Def(sim);
            BuildQuote q = BigBuildingRules.Quote(sim, tile, BuildProject.Yours);
            long Price(BuildKindDef k, long masonDays) { return MarketRules.Indexed(sim, ConstructionRules.Value(d, 0, k.Bricks) + ConstructionRules.Value(d, 1, k.Cement) + ConstructionRules.Value(d, 2, k.Timber) + ConstructionRules.Value(d, 3, k.Steel) + d.MasonDay * masonDays); }
            BuildKindDef whole = d.Kind(UpgradeDef.Big), house = d.Kind(UpgradeDef.New);
            long full = Price(whole, whole.MasonDays), back = reused * Price(house, house.MasonDays), clear = MarketRules.Indexed(sim, d.MasonDay * standing.Count * FlatRules.Def(sim).ClearMasonDays);
            vm.Value = ctx.Fmt.Coins(q.Total);
            vm.Rows.Add(new WhyRowVm(s.Get("why.big.whole"), ctx.Fmt.Coins(full)));
            if (reused > 0) vm.Rows.Add(new WhyRowVm(s.Plural("why.big.reused", reused), ctx.Fmt.Coins(back)));
            if (standing.Count > 0) vm.Rows.Add(new WhyRowVm(s.Plural("why.big.clear", standing.Count), ctx.Fmt.Coins(clear)));
            long own = full - back + clear - q.Total; // your kiln, store or firm makes it cheaper; the district's gang dearer
            if (System.Math.Abs(own) >= Money.Coin) vm.Rows.Add(new WhyRowVm(s.Get(own > 0 ? "why.big.own" : "why.big.gang"), ctx.Fmt.Coins(System.Math.Abs(own))));
            long more = rent - BigBuildingRules.YieldNow(sim, tile);
            vm.Rows.Add(new WhyRowVm(s.Get(standing.Count > 0 ? "why.big.more" : "why.big.rentAll"), ctx.Fmt.Coins(more)));
            if (more > 0) vm.Rows.Add(new WhyRowVm(s.Get("why.big.payback"), s.Plural("why.big.seasons", (int)((q.Total + more - 1) / more))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.big.needs", "need", ctx.Fmt.Percent(UpgradeRules.Def(sim).PuccaMinLandValue)), null));
            if (shop) vm.Rows.Add(new WhyRowVm(s.Get("why.big.shop"), null));
            if (reused < standing.Count) vm.Rows.Add(new WhyRowVm(s.Get("why.big.kutcha"), null));
            vm.Footnote = s.Get("why.big.lesson");
            return vm;
        }
    }
}
