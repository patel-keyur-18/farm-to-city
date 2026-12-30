using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>The export house's pages (spec 052 §3.1, §7, US-356), as Preview 88: its plan from what your mills made, and its page with its contracts.</summary>
    public static class ExportSheets
    {
        public const string Why = "export", PlanWhy = "exportPlan", GoodWhy = "exportGood", OfferWhy = "exportOffer", CityWhy = "exportCity", PastWhy = "exportPast", Place = "export_plot", OfferKind = "TradeOffer", CityKind = "TradeCity", ShortKind = "TradeShort";

        // Rows of its page (the *Why?* id is the row), and of its plan (what is planned × 100 + the row).
        private const int Freight = 0, MadeSoFar = 1, Wants = 2, Owes = 3;
        private const int Plot = 20, Contracts = 21, HeadPay = 22, Rent = 23, Wear = 24, Interest = 25, Left = 26, MillsKeep = 27, FullTrust = 28, Who = 29, Building = 30, FirstPay = 31, Payback = 32, Costs = 33, Hours = 34;

        // A good's *Why?* (its index × 10 + what is asked): a first contract, or the one that runs.
        private const int First = 0, Now = 1, Offered = 2;

        // An offer's rows and a city's (the *Why?* id is the good or the city × 100 + the row).
        private const int OfAmount = 0, OfPay = 1, OfKeeps = 2, OfMiss = 3, OfTrust = 4;
        private const int CityTrust = 0, CitySeasons = 1, CityPaid = 2, CityPrice = 3, CityEnd = 4, CityNext = 5;

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(Money.RoundToCoin(amount)); }

        /// <summary>A round figure for what is only expected: hundreds of coins.</summary>
        private static string About(ViewContext ctx, long amount) { long step = 100 * Money.Coin; return ctx.Fmt.Coins((amount + (amount < 0 ? -step : step) / 2) / step * step); }

        /// <summary>A share in a sentence: "8%", "8.5%".</summary>
        private static string Pct(ViewContext ctx, Fixed f) { return ctx.Fmt.Percent(f).Replace(".0%", "%"); }

        private static string Price(ViewContext ctx, Fixed f) { return ctx.Strings.Get("unit.paiseCoins", "amount", ctx.Fmt.Decimal2(f)); }

        private static int IndexOf(ViewContext ctx, string good) { return ctx.Sim.Config.Game.Market.IndexOf(good); }

        private static int CityIndex(ViewContext ctx, int good) { TradeDefs d = ExportRules.Def(ctx.Sim); return d.IndexOf(d.For(good).Id); }

        private static ActionVm SeeCity(ViewContext ctx, int city, string label) { return new ActionVm("city:" + city, ctx.Strings.Get(label), null, ActionKind.Secondary, true, null, null, new SheetRequest(CityKind, city)); }

        private static GoodDef Good(ViewContext ctx, int good) { return ctx.Sim.Config.Game.Market.Goods[good]; }

        /// <summary>An amount as people say it: cloth in metres, the rest in kilos.</summary>
        public static string Amount(ViewContext ctx, int good, long quantity) { return Good(ctx, good).Unit == GoodUnit.Each ? ctx.Strings.Get("export.metres", "n", Int(ctx, quantity)) : ctx.Strings.Get("export.kilos", "n", Int(ctx, quantity / Good(ctx, good).UnitSize)); }

        public static string City(ViewContext ctx, int good) { return ctx.Strings.Get(ExportRules.Def(ctx.Sim).For(good).NameKey); }

        /// <summary>"a metre" or "a kilo": what a good is priced by.</summary>
        public static string Unit(ViewContext ctx, int good) { return ctx.Strings.Get(Good(ctx, good).Unit == GoodUnit.Each ? "export.aMetre" : "export.aKilo"); }

        private static string Route(ViewContext ctx, int good) { return ctx.Strings.Get("export.route", "good", ctx.Strings.Get(Good(ctx, good).NameKey), "city", City(ctx, good)); }

        public static BusinessTypeDef Type(Simulation sim) { foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types) if (t.IsExport) return t; return null; }

        private static bool Makes(ViewContext ctx, CityDef c) { foreach (int g in c.Goods) if (ExportRules.Reckoned(ctx.Sim, g) > 0) return true; return false; }

        // ---- before you spend ----

        internal static SheetVm Plan(ViewContext ctx, int type, bool self, bool loan)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            string runBlocked = RunOne.Blocked(ctx, "runone.plan");
            if (runBlocked != null) self = false;
            long borrow = BusinessWords.LoanFor(sim, t, loan), id = (self ? 2 : 0) + (loan ? 1 : 0);
            BusinessRules.Projection p = ExportRules.Projected(sim, t, self, borrow);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("export.planTitle"), Subtitle = s.Get("export.planLine") };
            bool any = p.OwnGrams > 0;
            if (!any)
            {
                bool some = ExportRules.Wanted(sim).Exists(g => ExportRules.Reckoned(sim, g) > 0);
                vm.Lines.Add(new LineVm(s.Get(some ? "export.tooLittle" : "export.makeNothing"), null) { Banner = true, NoteTone = Tone.Warn });
            }
            vm.Lines.Add(new LineVm(s.Get("export.plot"), s.Get("export.plotWhere"), PlanWhy, id * 100 + Plot) { Icon = "field", Note = s.Get("export.plotNote", "rent", Coins(ctx, MarketRules.Indexed(sim, t.Export.PlotRent))) });
            vm.Lines.Add(LineVm.Header(s.Get(any ? "export.first" : "export.wants")));
            foreach (CityDef c in ExportRules.Def(sim).Cities)
            {
                if (!Makes(ctx, c)) { vm.Lines.Add(new LineVm(s.Get("export.none." + c.Id), s.Get("export.youMakeNone"), Why, Wants) { Icon = Good(ctx, c.Goods[0]).Id, Note = s.Get("export.maker." + c.Id) }); continue; }
                foreach (int good in c.Goods)
                {
                    long made = ExportRules.Reckoned(sim, good), amount = ExportRules.First(sim, good);
                    if (made == 0) continue;
                    string from = s.Get(ExportRules.MadeOf(sim, good).Last > 0 ? "export.madeLast" : "export.madeNow", "n", Amount(ctx, good, made));
                    int trust = ExportRules.TrustFor(sim, good);
                    var row = new LineVm(Route(ctx, good), amount == 0 ? s.Get("export.little") : s.Get("export.firstValue", "n", Amount(ctx, good, amount), "left", Int(ctx, About(ExportRules.Average(sim, good, amount, trust).Left))), GoodWhy, good * 10 + First) { Icon = Good(ctx, good).Id };
                    row.Note = amount == 0 ? s.Get("export.madeOnly", "from", from) : s.Get(trust == 0 ? "export.quarter" : "export.part", "from", from, "pct", Pct(ctx, Share(sim, trust)));
                    vm.Lines.Add(row);
                }
            }
            if (p.OwnGrams > ExportRules.Def(sim).Offers) vm.Lines.Add(new LineVm(s.Get("export.twoOffers", "n", Int(ctx, ExportRules.Def(sim).Offers)), null) { Dim = true });
            vm.Lines.Add(LineVm.Header(s.Get(any ? "export.season" : "export.seasonNone")));
            void Add(string label, long amount, int row) { vm.Lines.Add(new LineVm(label, (amount > 0 ? "+" : "") + Coins(ctx, amount), PlanWhy, id * 100 + row)); }
            if (any) Add(s.Get("export.contracts"), p.Sales - p.Wheat - p.Haulage, Contracts);
            if (!self) Add(s.Get("export.head"), -p.Wage, HeadPay);
            Add(s.Get("it.planRent"), -p.Rent, Rent);
            Add(s.Get("it.planWear"), -p.Depreciation, Wear);
            if (p.Interest > 0) Add(s.Get("plan.interest"), -p.Interest, Interest);
            vm.Lines.Add(new LineVm(s.Get("it.left"), (p.Profit > 0 ? "+" : "") + Coins(ctx, p.Profit), PlanWhy, id * 100 + Left) { Total = true, NoteTone = p.Profit > 0 ? Tone.Good : Tone.Warn });
            if (self)
            {
                BusinessPlanSheet.HoursOff(sim, t, out int hours, out long value); // what your day there would earn elsewhere (spec 016 §6)
                vm.Lines.Add(new LineVm(s.Get("plan.hours"), s.Get("plan.hoursValue", "hours", Int(ctx, hours), "value", Coins(ctx, value)), PlanWhy, id * 100 + Hours));
            }
            if (any)
            {
                vm.Lines.Add(new LineVm(s.Get("export.millsKeep"), "+" + About(ctx, ExportRules.MillsKeep(sim)), PlanWhy, id * 100 + MillsKeep) { Icon = "textile_mill", Note = s.Get("export.millsKeepNote") });
                vm.Lines.Add(new LineVm(s.Get("export.fullTrust"), s.Get("export.fullTrustValue", "left", About(ctx, ExportRules.Projected(sim, t, self, borrow, 100).Profit)), PlanWhy, id * 100 + FullTrust) { Icon = "star", Note = s.Get("export.fullTrustNote", "pct", Pct(ctx, ExportRules.Def(sim).PremiumHigh), "n", Int(ctx, Seasons(sim))) });
            }
            vm.Lines.Add(LineVm.Header(s.Get("plan.money")));
            var who = new LineVm(s.Get("plan.who"), self ? s.Get("plan.whoYou", "role", s.Get("business.role." + t.Worker)) : s.Get("it.planHead"), PlanWhy, id * 100 + Who);
            who.Action = new ActionVm("who", s.Get("plan.change"), null, ActionKind.Open, runBlocked == null, runBlocked, null, new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(!self, loan)));
            vm.Lines.Add(who);
            var funding = new LineVm(s.Get("plan.funding"), loan ? s.Get("plan.fundingLoan", "amount", Coins(ctx, borrow)) : s.Get("plan.fundingCash"), "planLoan", BusinessWords.PlanId(type, self, loan));
            string refused = loan ? null : BusinessPlanSheet.LoanRefused(ctx, t);
            funding.Action = new ActionVm("funding", s.Get("plan.change"), null, ActionKind.Open, refused == null, refused, null, new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(self, !loan)));
            vm.Lines.Add(funding);
            vm.Lines.Add(new LineVm(s.Get("export.building"), Coins(ctx, p.Cost), PlanWhy, id * 100 + Building));
            vm.Lines.Add(new LineVm(s.Get("export.firstPay"), Coins(ctx, p.CashNeeded - p.Cost), PlanWhy, id * 100 + FirstPay));
            vm.Lines.Add(new LineVm(s.Get("plan.payback"), PaysBack(ctx, p), PlanWhy, id * 100 + Payback) { Note = any ? s.Get("export.counting") : null });
            string tid = t.Id, lender = BusinessRules.Defs(sim).LenderId;
            int term = BusinessRules.Defs(sim).TermSeasons;
            long capital = p.CashNeeded - borrow;
            bool run = self;
            vm.Actions.Add(ActionVm.Checked(ctx, "buildExport", s.Get("mall.build"), Coins(ctx, capital), ActionKind.Primary, at => new FoundBusiness(at, tid, -1, capital, run, loan ? new Financing(lender, borrow, term) : null)));
            return vm;
        }

        private static long About(long amount) { return (amount / Money.Coin + 50) / 100 * 100; }

        private static Fixed Share(Simulation sim, int trust) { TradeDefs d = ExportRules.Def(sim); return d.ShareLow + (d.ShareHigh - d.ShareLow).MulRatio(trust, 100); }

        // Full seasons from no trust to all of it.
        private static int Seasons(Simulation sim) { int up = ExportRules.Def(sim).TrustUp; return (100 + up - 1) / up; }

        // The house's own profit and what your mills keep because of it.
        private static string PaysBack(ViewContext ctx, BusinessRules.Projection p)
        {
            long profit = p.Profit + (p.OwnGrams > 0 ? ExportRules.MillsKeep(ctx.Sim) : 0);
            return profit <= 0 ? ctx.Strings.Get("plan.never") : ctx.Strings.Plural("plan.seasons", (p.Cost + profit - 1) / profit);
        }

        /// <summary>From the City a tap on the empty plot opens its plan; null for any other acre and before.</summary>
        internal static SheetVm OfPlot(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim) == null || sim.State.Businesses == null ? null : Type(sim);
            if (t == null || !BusinessRules.Unlocked(sim, t)) return null;
            foreach (int p in LandUseRules.TownPlot(sim, t)) if (p == tileId) return Plan(ctx, BusinessRules.Defs(sim).IndexOfType(t.Id), false, false);
            return null;
        }

        /// <summary>Tapping the plot before the City: kept for an export house.</summary>
        internal static void FillPlot(ViewContext ctx, SheetVm vm)
        {
            BusinessTypeDef t = BusinessRules.Defs(ctx.Sim) == null ? null : Type(ctx.Sim);
            if (t == null) return;
            bool open = BusinessRules.Unlocked(ctx.Sim, t);
            string again = ExitSheet.Again(ctx, t); // you sold one less than a year ago (ADR 0373)
            vm.Actions.Add(new ActionVm("exportPlan", ctx.Strings.Get("mall.seePlan"), null, ActionKind.Open, open && again == null, open ? again : ctx.Strings.Get("businesses.locked.city"), null, new SheetRequest("BusinessPlan", BusinessRules.Defs(ctx.Sim).IndexOfType(t.Id), BusinessWords.PlanArg(false, false))));
        }

        // ---- its page ----

        private static List<SeasonContract> Running(Simulation sim) { TradeState st = ExportRules.State(sim); return st == null ? new List<SeasonContract>() : st.Contracts.FindAll(c => c.From <= sim.Period); }

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            List<SeasonContract> running = Running(sim);
            bool open = b.Status == BusinessStatus.Open;
            if (!open) vm.Lines.Add(new LineVm(s.Get("export.beingBuilt"), null) { Banner = true, NoteTone = Tone.Plain, Dim = true });
            else if (running.Count > 0 || BusinessBooks.Report(b, sim.Period).Balance(Account.Sales) != 0)
            {
                var top = new SheetVm();
                BusinessEarnings.Add(ctx, top, b, t);
                bool nobody = b.Worker == WorkerKind.None;
                if (nobody) top.Lines.RemoveAll(l => l.Banner);
                vm.Lines.AddRange(top.Lines);
                if (nobody) vm.Lines.Add(new LineVm(s.Get("export.nobody"), null) { Banner = true, NoteTone = Tone.Warn, Action = ActionVm.Open("hireHead", s.Get("business.workerHire"), new SheetRequest("Word", b.Id)) });
            }
            else
            {
                TradeState st = ExportRules.State(sim);
                bool signed = st != null && st.Contracts.Count > 0, asked = st != null && st.Offers.Count > 0;
                vm.Lines.Add(new LineVm(s.Get(signed ? "export.firstBegins" : asked ? "export.askedYou" : "export.noContract", "when", Ends(ctx)), null) { Banner = true, NoteTone = Tone.Plain, Dim = true });
            }

            if (running.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("export.yours")));
                foreach (SeasonContract c in running) { LineVm row = Contract(ctx, b, c); row.Action = SeeCity(ctx, CityIndex(ctx, IndexOf(ctx, c.Good)), "action.see"); vm.Lines.Add(row); }
            }
            if (AddSigned(ctx, vm) | AddOffers(ctx, vm) | running.Count > 0) AddOthers(ctx, vm);
            else
            {
                vm.Lines.Add(LineVm.Header(s.Get("export.madeHeader")));
                foreach (CityDef c in ExportRules.Def(sim).Cities)
                {
                    if (!Makes(ctx, c)) { vm.Lines.Add(new LineVm(s.Get("export.none." + c.Id), s.Get("export.youMakeNone"), Why, Wants) { Icon = Good(ctx, c.Goods[0]).Id, Note = s.Get("export.maker." + c.Id), Action = SeeCity(ctx, ExportRules.Def(sim).IndexOf(c.Id), "export.theCity") }); continue; }
                    foreach (int good in c.Goods)
                    {
                        GoodMade m = ExportRules.MadeOf(sim, good);
                        if (m == null || m.Now + m.Last == 0) continue;
                        long offer = ExportRules.First(sim, good);
                        vm.Lines.Add(new LineVm(Route(ctx, good), s.Get("export.soFar", "n", Amount(ctx, good, m.Now)), Why, MadeSoFar) { Icon = Good(ctx, good).Id, Note = offer == 0 ? s.Get("export.little") : s.Get("export.wouldOffer", "n", Amount(ctx, good, offer)), Action = SeeCity(ctx, CityIndex(ctx, good), "export.theCity") });
                    }
                }
            }
            vm.Lines.Add(LineVm.Header(s.Get("export.house")));
            long owed = ExportRules.State(sim)?.Owed ?? 0;
            if (owed > 0) vm.Lines.Add(new LineVm(s.Get("export.owes"), Coins(ctx, owed), Why, Owes) { Icon = "coin", Note = s.Get("export.owesNote"), NoteTone = Tone.Warn });
        }

        // Signed and not yet begun.
        private static bool AddSigned(ViewContext ctx, SheetVm vm)
        {
            var s = ctx.Strings;
            bool any = false;
            foreach (SeasonContract c in ExportRules.State(ctx.Sim)?.Contracts ?? new List<SeasonContract>())
            {
                if (c.From <= ctx.Sim.Period) continue;
                if (!any) vm.Lines.Add(LineVm.Header(s.Get("export.signed")));
                any = true;
                int good = IndexOf(ctx, c.Good);
                vm.Lines.Add(new LineVm(Route(ctx, good), s.Get("export.eachSeason", "n", Amount(ctx, good, c.Amount)), OfferWhy, good * 100 + OfTrust) { Icon = c.Good, Note = s.Get("export.begins", "when", Ends(ctx)), Action = SeeCity(ctx, CityIndex(ctx, good), "action.see") });
            }
            return any;
        }

        private static bool AddOffers(ViewContext ctx, SheetVm vm)
        {
            var s = ctx.Strings;
            List<TradeOffer> offers = ExportRules.State(ctx.Sim)?.Offers;
            if (offers == null || offers.Count == 0) return false;
            vm.Lines.Add(LineVm.Header(s.Get(offers.Count == 1 ? "export.anOffer" : "export.offers")));
            foreach (TradeOffer o in offers)
            {
                int good = IndexOf(ctx, o.Good);
                vm.Lines.Add(new LineVm(Route(ctx, good), s.Get("export.eachSeason", "n", Amount(ctx, good, o.Amount)), GoodWhy, good * 10 + Offered)
                    { Icon = o.Good, Note = s.Get("export.offerWaits", "when", Ends(ctx)), Action = ActionVm.Open("offer:" + o.Good, s.Get("export.seeOffer"), new SheetRequest(OfferKind, good)) });
            }
            return true;
        }

        // The cities with no contract and no offer: their pages always say what they want.
        private static void AddOthers(ViewContext ctx, SheetVm vm)
        {
            var s = ctx.Strings;
            TradeState st = ExportRules.State(ctx.Sim);
            TradeDefs d = ExportRules.Def(ctx.Sim);
            bool header = false;
            for (int i = 0; i < d.Cities.Count; i++)
            {
                CityDef city = d.Cities[i];
                bool shown = false;
                foreach (int g in city.Goods) { string id = Good(ctx, g).Id; shown |= st.Contracts.Exists(c => c.Good == id) || st.Offers.Exists(o => o.Good == id); }
                if (shown) continue;
                if (!header) vm.Lines.Add(LineVm.Header(s.Get("export.others")));
                header = true;
                vm.Lines.Add(new LineVm(s.Get(city.NameKey), s.Get("export.city.buys", "about", s.Get(city.NameKey + ".about"), "goods", Goods(ctx, city)), CityWhy, i * 100 + CityTrust) { Icon = Good(ctx, city.Goods[0]).Id, Action = SeeCity(ctx, i, "export.theCity") });
            }
        }

        private static string Goods(ViewContext ctx, CityDef city)
        {
            var names = new List<string>();
            foreach (int g in city.Goods) names.Add(ctx.Strings.Get(Good(ctx, g).NameKey).ToLowerInvariant());
            return ProgressSheet.And(ctx, names);
        }

        // ---- an offer (Preview 89) ----

        /// <summary>A city's offer; null once it is signed, refused or gone.</summary>
        public static SheetVm Offer(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int good = (int)id;
            string goodId = Good(ctx, good).Id;
            TradeOffer o = ExportRules.OfferFor(sim, goodId);
            if (o == null || ExportRules.Of(sim) == null) return null;
            TradeDefs d = ExportRules.Def(sim);
            ExportRules.Terms a = ExportRules.Average(sim, good, o.Amount, o.Trust, true);
            Fixed[] prices = ExportRules.Prices(sim, o);
            string city = City(ctx, good);
            var vm = new SheetVm { Icon = goodId, Title = s.Get("export.offerTitle", "city", city), Subtitle = s.Get("export.offerSub", "good", s.Get(Good(ctx, good).NameKey)) };
            LineVm Row(string label, string value, string note, string icon, string why, long whyId) { var l = new LineVm(label, value, why, whyId) { Icon = icon, Note = note }; vm.Lines.Add(l); return l; }
            int days = sim.Clock.DaysPerSeason;
            string made = s.Get("export.madeLast", "n", Amount(ctx, good, ExportRules.MadeOf(sim, good)?.Last ?? 0));
            Row(s.Get("export.of.each"), s.Get("export.of.eachValue", "n", Amount(ctx, good, o.Amount), "day", Amount(ctx, good, (o.Amount + days - 1) / days)), s.Get(o.Trust == 0 ? "export.quarter" : "export.part", "from", made, "pct", Pct(ctx, Share(sim, o.Trust))), goodId, OfferWhy, id * 100 + OfAmount);
            bool one = OnePrice(prices);
            Row(s.Get(one ? "export.of.pay" : "export.of.payUnit", "unit", Unit(ctx, good)), one ? s.Get("export.of.payValue", "price", Price(ctx, prices[0]), "unit", Unit(ctx, good)) : Seasons(ctx, prices),
                s.Get(one ? "export.of.payNote" : "export.of.payNoteSeasons", "pct", Pct(ctx, Premium(sim, o.Trust))), "coin", OfferWhy, id * 100 + OfPay);
            Row(s.Get("export.of.earns"), s.Get("export.of.aSeason", "n", About(ctx, a.Left)), s.Get("export.of.earnsNote"), "export_house", GoodWhy, good * 10 + Offered);
            Row(s.Get("export.of.keeps"), s.Get("export.of.aSeason", "n", About(ctx, a.MillKeeps)), s.Get("export.of.keepsNote"), Maker(ctx, good), OfferWhy, id * 100 + OfKeeps);
            LineVm miss = Row(s.Get("export.of.miss"), s.Get("export.of.missValue", "n", About(ctx, Tenth(sim, good, o))), s.Get("export.of.missNote", "pct", Pct(ctx, d.Hurry)), "coin", OfferWhy, id * 100 + OfMiss);
            miss.NoteTone = Tone.Warn;
            Row(s.Get("export.trustIn", "city", city), Of100(ctx, ExportRules.TrustFor(sim, good)), s.Get("export.of.trustNote", "up", Int(ctx, d.TrustUp)), "star", OfferWhy, id * 100 + OfTrust);
            vm.Lines.Add(new LineVm(s.Get("export.of.waits", "when", Ends(ctx)), null) { Dim = true });
            vm.Actions.Add(ActionVm.Checked(ctx, "refuseOffer", s.Get("export.refuse"), null, ActionKind.Secondary, at => new RefuseOffer(at, goodId)));
            vm.Actions.Add(ActionVm.Checked(ctx, "signContract", s.Get("export.sign"), null, ActionKind.Primary, at => new SignContract(at, goodId)));
            return vm;
        }

        private static bool OnePrice(Fixed[] prices) { foreach (Fixed p in prices) if (p != prices[0]) return false; return true; }

        // "Summer 75.60 · Monsoon 86.94 · Winter 83.16 · Spring 66.87": in the order they come.
        private static string Seasons(ViewContext ctx, Fixed[] prices)
        {
            var parts = new List<string>();
            for (int n = 1; n <= prices.Length; n++) { int k = (int)((ctx.Sim.Period + n) % prices.Length); parts.Add(FieldSheets.SeasonName(ctx, k) + " " + ctx.Fmt.Decimal2(prices[k])); }
            return string.Join(" · ", parts);
        }

        private static Fixed Premium(Simulation sim, int trust) { TradeDefs d = ExportRules.Def(sim); return d.PremiumLow + (d.PremiumHigh - d.PremiumLow).MulRatio(trust, 100); }

        private static string Of100(ViewContext ctx, int trust) { return ctx.Strings.Get("export.of100", "n", Int(ctx, trust)); }

        /// <summary>The kind of business that makes a good: its picture.</summary>
        private static string Maker(ViewContext ctx, int good)
        {
            foreach (BusinessTypeDef t in BusinessRules.Defs(ctx.Sim).Types) if (ExportRules.MakesGood(t, good)) return t.Id;
            return "business";
        }

        // What a season a tenth short costs, an average of the year at usual prices.
        private static long Tenth(Simulation sim, int good, TradeOffer o)
        {
            long sum = 0;
            Fixed[] prices = ExportRules.Prices(sim, o);
            for (int k = 0; k < prices.Length; k++)
            {
                Fixed over = MarketRules.ComingPrice(sim, good, k) * (Fixed.One + ExportRules.Def(sim).Hurry) - prices[k];
                if (over > Fixed.Zero) sum += MarketRules.Value(sim, good, o.Amount / 10, over);
            }
            return sum / prices.Length;
        }

        internal static void SignCard(ViewContext ctx, ConfirmCardVm vm, SignContract c)
        {
            var s = ctx.Strings;
            int good = IndexOf(ctx, c.GoodId);
            TradeOffer o = ExportRules.OfferFor(ctx.Sim, c.GoodId);
            Fixed[] prices = ExportRules.Prices(ctx.Sim, o);
            vm.Tight = true;
            vm.Subtitle = Route(ctx, good);
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.of.each"), Amount(ctx, good, o.Amount)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.of.pay"), OnePrice(prices) ? s.Get("export.of.payValue", "price", Price(ctx, prices[0]), "unit", Unit(ctx, good)) : s.Get("export.of.payBySeason", "pct", Pct(ctx, Premium(ctx.Sim, o.Trust)))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.sign.begins"), s.Get("export.sign.beginsValue", "when", Ends(ctx))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.sign.runs"), s.Plural("export.sign.runsValue", ExportRules.Def(ctx.Sim).Seasons)));
        }

        internal static string SignNote(ViewContext ctx) { return ctx.Strings.Get("export.sign.note", "trust", Int(ctx, ExportRules.Def(ctx.Sim).EndTrust)); }

        internal static void EndCard(ViewContext ctx, ConfirmCardVm vm, EndContract c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int good = IndexOf(ctx, c.GoodId), trust = ExportRules.TrustFor(sim, good);
            SeasonContract x = ExportRules.ToEnd(sim, good);
            vm.Tight = true;
            vm.Subtitle = Route(ctx, good);
            if (x.From <= sim.Period)
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("export.end.missing"), Amount(ctx, good, x.Amount - x.Delivered)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("export.end.pays"), Coins(ctx, ExportRules.EndCost(sim, x))));
            }
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.end.trust"), trust == 0 ? "0" : s.Get("export.trustThen", "a", Int(ctx, trust), "b", Int(ctx, System.Math.Max(0, trust - ExportRules.Def(sim).EndTrust)))));
        }

        internal static string EndNote(ViewContext ctx, EndContract c)
        {
            SeasonContract x = ExportRules.ToEnd(ctx.Sim, IndexOf(ctx, c.GoodId));
            int left = ExportRules.EveningsLeft(ctx.Sim, 18);
            Business house = ExportRules.Of(ctx.Sim);
            if (house != null && ExportRules.EndCost(ctx.Sim, x) > BusinessBooks.CanSpend(ctx.Sim, house)) return ctx.Strings.Get("export.end.notePart", "now", Coins(ctx, BusinessBooks.CanSpend(ctx.Sim, house)));
            return x.From > ctx.Sim.Period || x.Delivered >= x.Amount ? ctx.Strings.Get("export.end.noteOver") : left == 0 || ExportRules.Behind(ctx.Sim, x) > 0 ? ctx.Strings.Get("export.end.notePays") : ctx.Strings.Plural("export.end.note", left);
        }

        /// <summary>Closing or selling a mill that makes a good under contract: the contract stays (§3.7). Null when there is none.</summary>
        internal static string MillNote(ViewContext ctx, long businessId)
        {
            Simulation sim = ctx.Sim;
            Business b = sim.State.Businesses?.Find(businessId);
            TradeState st = ExportRules.State(sim);
            if (b == null || st == null) return null;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (t.IsExport) return st.Contracts.Count == 0 ? null : ctx.Strings.Plural("export.houseNote", st.Contracts.Count, "cost", Coins(ctx, AllEnds(sim)));
            foreach (SeasonContract c in st.Contracts)
            {
                int good = IndexOf(ctx, c.Good);
                if (Maker(ctx, good) == t.Id && !sim.State.Businesses.Businesses.Exists(x => x != b && x.Type == b.Type && x.Status == BusinessStatus.Open)) return ctx.Strings.Get("export.millNote", "route", Route(ctx, good));
            }
            return null;
        }

        private static long AllEnds(Simulation sim) { long sum = 0; foreach (SeasonContract c in ExportRules.State(sim).Contracts) sum += ExportRules.EndCost(sim, c); return sum; }

        // ---- a city's page (Preview 89) ----

        public static SheetVm CityPage(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TradeDefs d = ExportRules.Def(sim);
            CityDef city = d.Cities[(int)id];
            TradeState st = ExportRules.State(sim) ?? new TradeState();
            CityBook book = st.BookOf(city.Id);
            int trust = book?.Trust ?? 0;
            var vm = new SheetVm { Icon = "export_house", Title = s.Get(city.NameKey), Subtitle = s.Get("export.city.buys", "about", s.Get(city.NameKey + ".about"), "goods", Goods(ctx, city)) };
            FigureVm Fig(string label, string value, int row) { return new FigureVm { Label = s.Get(label), Value = value, WhyKey = CityWhy, WhyId = id * 100 + row }; }
            if (book != null && book.Seasons + book.Paid > 0)
                vm.Lines.Add(new LineVm(null, null) { Figures = new List<FigureVm> { Fig("export.city.trust", Of100(ctx, trust), CityTrust), Fig("export.city.seasons", s.Get("export.city.seasonsValue", "n", Int(ctx, book.Full), "of", Int(ctx, book.Seasons)), CitySeasons), Fig("export.city.paid", Int(ctx, Money.RoundToCoin(book.Paid) / Money.Coin), CityPaid) } });
            var its = st.Contracts.FindAll(c => d.For(IndexOf(ctx, c.Good)) == city);
            Business house = ExportRules.Of(sim);
            if (its.Count > 0 && house != null)
            {
                vm.Lines.Add(LineVm.Header(s.Get(its.Count == 1 ? "export.city.contract" : "export.city.contracts")));
                foreach (SeasonContract c in its)
                {
                    int good = IndexOf(ctx, c.Good), season = (int)(sim.Period % 4);
                    bool runs = c.From <= sim.Period;
                    LineVm row = runs ? Contract(ctx, house, c) : new LineVm(null, s.Get("export.eachSeason", "n", Amount(ctx, good, c.Amount)), OfferWhy, good * 100 + OfTrust) { Icon = c.Good, Note = s.Get("export.begins", "when", Ends(ctx)) };
                    vm.Lines.Add(new LineVm(s.Get(Good(ctx, good).NameKey), row.Value, row.WhyKey, row.WhyId) { Icon = c.Good, Note = row.Note, NoteTone = row.NoteTone });
                    if (runs) vm.Lines.Add(new LineVm(s.Get("export.city.price"), s.Get("export.of.payValue", "price", Price(ctx, c.Prices[season]), "unit", Unit(ctx, good)), CityWhy, id * 100 + CityPrice) { Icon = "coin", Note = s.Get("export.city.market", "price", ctx.Fmt.Decimal2(MarketRules.RegionalPrice(sim, good))) });
                    string goodId = c.Good;
                    if (c != ExportRules.ToEnd(sim, good)) continue; // a year signed on top of the one that runs: the running one ends first
                    long cost = ExportRules.EndCost(sim, c);
                    int loses = System.Math.Min(trust, d.EndTrust);
                    vm.Lines.Add(new LineVm(s.Get("export.city.end"), s.Get(cost > 0 ? loses > 0 ? "export.city.endValue" : "export.city.endCost" : loses > 0 ? "export.city.endTrust" : "export.city.endFree", "cost", About(ctx, cost), "trust", Int(ctx, loses)), CityWhy, id * 100 + CityEnd)
                    {
                        Icon = "coin", Note = !runs ? s.Get("export.city.endUnbegun") : c.Delivered >= c.Amount ? s.Get("export.allSent") : s.Get("export.city.endNote", "n", Amount(ctx, good, c.Amount - c.Delivered)),
                        Action = ActionVm.Checked(ctx, "endContract:" + goodId, s.Get("export.city.endIt"), null, ActionKind.Danger, at => new EndContract(at, goodId)),
                    });
                }
            }
            else
            {
                if (!Makes(ctx, city)) vm.Lines.Add(new LineVm(s.Get("export.city.none." + city.Id), null) { Banner = true, NoteTone = Tone.Plain, Dim = true });
                vm.Lines.Add(LineVm.Header(s.Get("export.city.what")));
                foreach (int good in city.Goods)
                {
                    long made = ExportRules.Reckoned(sim, good);
                    GoodMade m = ExportRules.MadeOf(sim, good);
                    vm.Lines.Add(new LineVm(s.Get(Good(ctx, good).NameKey), made == 0 ? s.Get("export.youMakeNone") : s.Get(m.Last > 0 ? "export.city.madeLast" : "export.soFar", "n", Amount(ctx, good, made)), Why, made == 0 ? Wants : MadeSoFar) { Icon = Good(ctx, good).Id });
                }
            }
            vm.Lines.Add(LineVm.Header(s.Get("export.city.brings")));
            if (book == null || book.Seasons + book.Paid == 0) vm.Lines.Add(new LineVm(s.Get("export.city.trust"), Of100(ctx, trust), CityWhy, id * 100 + CityTrust) { Icon = "star", Note = s.Get("export.city.trustNote", "up", Int(ctx, d.TrustUp)) });
            vm.Lines.Add(new LineVm(s.Get(book == null || book.Seasons == 0 ? "export.city.first" : "export.city.next"), s.Get("export.city.nextValue", "share", Pct(ctx, Share(sim, trust)), "pct", Pct(ctx, Premium(sim, trust))), CityWhy, id * 100 + CityNext) { Icon = "star", Note = s.Get(trust < 100 ? "export.city.nextNote" : "export.city.nextFull", "pct", Pct(ctx, d.PremiumHigh)) });
            var past = st.Records.FindAll(r => d.For(IndexOf(ctx, r.Good)) == city);
            if (past.Count > 0) vm.Lines.Add(LineVm.Header(s.Get("export.city.past")));
            for (int i = past.Count - 1; i >= 0; i--)
            {
                LineVm row = Past(ctx, past[i]);
                string when = ReportSheet.PeriodName(ctx, past[i].Period);
                vm.Lines.Add(new LineVm(city.Goods.Count > 1 ? s.Get("export.city.pastOf", "when", when, "good", s.Get(Good(ctx, IndexOf(ctx, past[i].Good)).NameKey).ToLowerInvariant()) : when, row.Value, row.WhyKey, row.WhyId) { Note = row.Note, NoteTone = row.NoteTone });
            }
            return vm;
        }

        // A season past: what was sent, and how it ended.
        private static LineVm Past(ViewContext ctx, TradeRecord r)
        {
            var s = ctx.Strings;
            int good = IndexOf(ctx, r.Good), moved = r.TrustAfter - r.TrustBefore;
            bool full = !r.Ended && ExportRules.Full(r.Delivered, r.Amount);
            string trust = moved == 0 ? "" : " · " + s.Get(moved > 0 ? "export.past.more" : "export.past.less", "n", Int(ctx, System.Math.Abs(moved)));
            string head = s.Get(r.Ended ? "export.past.ended" : full ? "export.past.full" : r.Cost > 0 ? "export.past.short" : "export.past.shortFree", "cost", Coins(ctx, r.Cost));
            if ((r.Ended || full) && r.Cost > 0) head += " · " + s.Get("export.past.paid", "cost", Coins(ctx, r.Cost));
            return new LineVm(Route(ctx, good), s.Get("export.past.value", "n", Amount(ctx, good, r.Delivered), "of", Amount(ctx, good, r.Amount)), PastWhy, r.Period * 100 + good) { Icon = r.Good, Note = head + trust, NoteTone = full ? Tone.Plain : Tone.Warn };
        }

        /// <summary>Last season's promises on *Your season* (Preview 89), before its last line.</summary>
        internal static void AddSeason(ViewContext ctx, SheetVm vm, long period)
        {
            List<TradeRecord> its = ExportRules.State(ctx.Sim)?.Records.FindAll(r => r.Period == period);
            if (its == null || its.Count == 0) return;
            vm.Lines.Add(LineVm.Header(ctx.Strings.Get("export.promises")));
            foreach (TradeRecord r in its) { LineVm row = Past(ctx, r); row.Action = SeeCity(ctx, CityIndex(ctx, IndexOf(ctx, r.Good)), "action.see"); vm.Lines.Add(row); }
        }

        // ---- a season that fell short ----

        private static TradeRecord ShortOf(ViewContext ctx, long good)
        {
            string id = Good(ctx, (int)good).Id;
            return ExportRules.State(ctx.Sim)?.Records.Find(r => r.Good == id && r.Period == ctx.Sim.Period - 1 && !r.Ended && !ExportRules.Full(r.Delivered, r.Amount));
        }

        /// <summary>The message when a season fell short (Preview 89), told when you are next there; null once that season is past.</summary>
        public static SheetVm Short(ViewContext ctx, long id)
        {
            var s = ctx.Strings;
            TradeRecord r = ShortOf(ctx, id);
            if (r == null) return null;
            int good = (int)id;
            string city = City(ctx, good);
            var vm = new SheetVm { Icon = r.Good, Title = s.Get("export.short.title", "good", s.Get(Good(ctx, good).NameKey), "city", city), Subtitle = ReportSheet.PeriodName(ctx, r.Period) };
            vm.Lines.Add(new LineVm(s.Get("export.short.sent"), s.Get("export.past.value", "n", Amount(ctx, good, r.Delivered), "of", Amount(ctx, good, r.Amount)), PastWhy, r.Period * 100 + good) { Icon = r.Good });
            vm.Lines.Add(new LineVm(s.Get("export.short.paid"), Coins(ctx, r.Cost), PastWhy, r.Period * 100 + good)
            {
                Icon = "coin", NoteTone = r.Cost > 0 ? Tone.Warn : Tone.Plain,
                Note = s.Get(r.Cost > 0 ? "export.short.paidNote" : "export.short.freeNote", "n", Amount(ctx, good, r.Amount - r.Delivered), "price", ctx.Fmt.Decimal2(r.Elsewhere), "unit", Unit(ctx, good), "yours", ctx.Fmt.Decimal2(r.Price)),
            });
            long owed = ExportRules.State(ctx.Sim).Owed;
            if (owed > 0) vm.Lines.Add(new LineVm(s.Get("export.short.owed"), Coins(ctx, owed), PastWhy, r.Period * 100 + good) { Icon = "coin", Note = s.Get("export.short.owedNote"), NoteTone = Tone.Warn });
            vm.Lines.Add(new LineVm(s.Get("export.trustIn", "city", city), r.TrustBefore == r.TrustAfter ? Of100(ctx, r.TrustAfter) : s.Get("export.trustNow", "a", Int(ctx, r.TrustBefore), "b", Int(ctx, r.TrustAfter)), CityWhy, CityIndex(ctx, good) * 100 + CityTrust) { Icon = "star", Note = s.Get("export.short.trustNote", "up", Int(ctx, ExportRules.Def(ctx.Sim).TrustUp)) });
            SeasonContract goes = ExportRules.Running(ctx.Sim, good);
            if (goes != null) vm.Lines.Add(new LineVm(s.Get("export.short.goes", "n", Amount(ctx, good, goes.Amount)), null) { Dim = true });
            vm.Actions.Add(new ActionVm(AlmanacSheet.CloseId, s.Get("action.close"), null, ActionKind.Secondary, true, null, null));
            Business house = ExportRules.Of(ctx.Sim);
            if (house != null) vm.Actions.Add(ActionVm.Open("exportHouse", s.Get("export.short.open"), new SheetRequest("Business", house.Id)));
            return vm;
        }

        // ---- the news ----

        /// <summary>One line of the away card or a toast for a trade event, or null.</summary>
        public static string News(ViewContext ctx, SimEvent e)
        {
            var s = ctx.Strings;
            switch (e)
            {
                case ContractsOffered o:
                    if (o.Goods.Count == 1) return s.Get("export.news.offer", "city", City(ctx, IndexOf(ctx, o.Goods[0])), "good", s.Get(Good(ctx, IndexOf(ctx, o.Goods[0])).NameKey).ToLowerInvariant());
                    return s.Get("export.news.offers", "n", Int(ctx, o.Goods.Count));
                case ContractSeason c:
                {
                    int good = IndexOf(ctx, c.GoodId);
                    return ExportRules.Full(c.Delivered, c.Amount) ? s.Get("export.news.full", "route", Route(ctx, good)) : s.Get("export.news.short", "route", Route(ctx, good), "cost", Coins(ctx, c.Cost));
                }
                case ContractEnded x when !x.Early: return s.Get("export.news.over", "route", Route(ctx, IndexOf(ctx, x.GoodId)));
                case ContractBehind b: return Falls(ctx, IndexOf(ctx, b.GoodId), b.Missing, b.Cost);
                default: return null;
            }
        }

        private static string Falls(ViewContext ctx, int good, long missing, long cost)
        {
            return ctx.Strings.Get(cost > 0 ? "export.alertShort" : "export.alertShortFree", "route", Route(ctx, good), "n", Amount(ctx, good, missing), "when", Ends(ctx), "cost", About(ctx, cost));
        }

        private static LineVm Contract(ViewContext ctx, Business b, SeasonContract c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int good = sim.Config.Game.Market.IndexOf(c.Good);
            int left = ExportRules.EveningsLeft(sim, 18), passed = sim.Clock.DaysPerSeason - left;
            long after = c.From + ExportRules.Def(sim).Seasons - 1 - sim.Period, missing = c.Amount - c.Delivered;
            bool behind = c.Delivered < c.Amount / sim.Clock.DaysPerSeason * passed;
            var row = new LineVm(Route(ctx, good), s.Get("export.delivered", "n", Amount(ctx, good, c.Delivered), "of", Amount(ctx, good, c.Amount)), GoodWhy, good * 10 + Now) { Icon = c.Good };
            if (missing > 0 && (b.Worker == WorkerKind.None || left == 0)) { row.Note = left == 0 ? s.Get("export.short", "n", Amount(ctx, good, missing)) : s.Get("export.waitsForHead"); row.NoteTone = Tone.Warn; }
            else if (behind) { row.Note = s.Plural("export.behind", left, "n", Amount(ctx, good, (missing + left - 1) / left)); row.NoteTone = Tone.Warn; }
            else row.Note = (missing <= 0 ? s.Get("export.allSent") : s.Get("export.onTime")) + " · " + (after == 0 ? s.Get("export.lastSeason") : s.Plural("export.moreSeasons", after));
            return row;
        }

        /// <summary>What sending goods costs, under the house's money.</summary>
        internal static void AddFreight(ViewContext ctx, SheetVm vm)
        {
            vm.Lines.Add(new LineVm(ctx.Strings.Get("export.freight"), ctx.Strings.Get("export.freightValue", "pct", Pct(ctx, ExportRules.Def(ctx.Sim).FreightShare)), Why, Freight) { Icon = "truck", Note = ctx.Strings.Get("export.freightNote") });
        }

        private static string Ends(ViewContext ctx)
        {
            long S = ctx.Sim.Clock.SecondsPerSeason;
            return ctx.Fmt.Duration((ctx.Now / S + 1) * S - ctx.Now);
        }

        internal static void FoundCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, FoundBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Subtitle = BusinessWords.Name(ctx, t);
            long building = BusinessRules.Cost(sim, t);
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.building"), Coins(ctx, building)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.firstPay"), Coins(ctx, c.Capital + vm.LoanTaken - building)));
            if (vm.LoanTaken > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("plan.loan"), "− " + Coins(ctx, vm.LoanTaken)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), Coins(ctx, after.State.Ledger.Cash), total: true));
        }

        internal static string FoundNote(ViewContext ctx, BusinessTypeDef t) { return ctx.Strings.Plural("confirm.readyDays", t.BuildHours / 24) + " " + ctx.Strings.Get("export.cardNote"); }

        /// <summary>The bell: nobody runs it while a contract waits for its goods.</summary>
        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Business b = ExportRules.Of(ctx.Sim);
            if (b == null) return;
            var s = ctx.Strings;
            foreach (TradeOffer o in ExportRules.State(ctx.Sim)?.Offers ?? new List<TradeOffer>())
            {
                int good = IndexOf(ctx, o.Good);
                list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get("export.alertOffer", "city", City(ctx, good), "n", Amount(ctx, good, o.Amount), "good", s.Get(Good(ctx, good).NameKey).ToLowerInvariant()), Action = ActionVm.Open("offer:" + o.Good, s.Get("export.seeOffer"), new SheetRequest(OfferKind, good)) });
            }
            if (b.Worker != WorkerKind.None && ExportRules.WarnTime(ctx.Sim))
                foreach (SeasonContract c in Running(ctx.Sim))
                {
                    int good = IndexOf(ctx, c.Good);
                    long missing = ExportRules.Behind(ctx.Sim, c);
                    if (missing > 0) list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = Falls(ctx, good, missing, ExportRules.Missed(ctx.Sim, c, missing, (int)(ctx.Sim.Period % 4))), Action = SeeCity(ctx, CityIndex(ctx, good), "action.see") });
                }
            if (b.Worker != WorkerKind.None || !Running(ctx.Sim).Exists(c => c.Delivered < c.Amount)) return;
            list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = ctx.Strings.Get("export.alertNobody"), Action = ActionVm.Open("export:" + b.Id, ctx.Strings.Get("action.open"), new SheetRequest("Business", b.Id)) });
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            TradeDefs d = ExportRules.Def(ctx.Sim);
            return WhyView.Words(ctx, "why.export.title." + id, id == Freight ? Pct(ctx, d.FreightShare) : id == Owes ? Coins(ctx, ExportRules.State(ctx.Sim)?.Owed ?? 0) : null, "why.export." + id,
                "pct", Pct(ctx, d.FreightShare), "low", Pct(ctx, d.ShareLow), "high", Pct(ctx, d.ShareHigh), "least", Coins(ctx, MarketRules.Indexed(ctx.Sim, d.MinWorth)));
        }

        /// <summary>A contract, a metre or a kilo at a time (Preview 88): what the city pays, what your mill is paid, the freight, and what is left.</summary>
        internal static WhyVm WhyOfGood(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int good = (int)(id / 10), trust = ExportRules.TrustFor(sim, good);
            TradeDefs d = ExportRules.Def(sim);
            SeasonContract c = id % 10 == Now ? ExportRules.Running(sim, good) : null;
            TradeOffer offered = id % 10 == Offered ? ExportRules.OfferFor(sim, Good(ctx, good).Id) : null;
            if (offered != null) trust = offered.Trust;
            long amount = c != null ? c.Amount : offered != null ? offered.Amount : ExportRules.First(sim, good);
            var vm = new WhyVm { Title = s.Get("why.exportGood.title", "route", Route(ctx, good)) };
            if (amount == 0) return WhyView.Words(ctx, "why.exportGood.littleTitle", null, "why.exportGood.little", "least", Coins(ctx, MarketRules.Indexed(sim, d.MinWorth)));
            string unit = Unit(ctx, good);
            Fixed city, mill;
            if (c == null)
            {
                ExportRules.Terms a = ExportRules.Average(sim, good, amount, trust, offered != null);
                vm.Value = s.Get("export.about", "left", About(ctx, a.Left));
                city = Fixed.Zero; mill = Fixed.Zero;
                for (int k = 0; k < 4; k++) { city += offered != null ? ExportRules.OfferPrice(sim, good, k, trust) : ExportRules.Price(sim, good, k, trust); mill += offered != null ? MarketRules.ComingPrice(sim, good, k) : MarketRules.UsualPrice(sim, good, k); }
                city = city.MulRatio(1, 4); mill = mill.MulRatio(1, 4);
            }
            else
            {
                city = c.Prices[(int)Sim.Core.Time.Calendar.From(ctx.Now, sim.Clock).Season];
                mill = MarketRules.RegionalPrice(sim, good);
            }
            Fixed freight = city * d.FreightShare, left = city - mill - freight;
            if (c != null) vm.Value = s.Get("export.about", "left", About(ctx, MarketRules.Value(sim, good, amount, left > Fixed.Zero ? left : Fixed.Zero - left) * (left < Fixed.Zero ? -1 : 1)));
            string P(Fixed f) { return s.Get("unit.paiseCoins", "amount", ctx.Fmt.Decimal2(f)); }
            string pct = Pct(ctx, Premium(sim, trust));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.city", "city", City(ctx, good), "unit", unit), P(city), s.Get(c != null ? "why.exportGood.cityFixed" : offered != null ? "why.exportGood.cityComing" : "why.exportGood.cityNote", "pct", pct)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.mill", "unit", unit), "−" + P(mill), s.Get(c != null ? "why.exportGood.millToday" : offered != null ? "why.exportGood.millComing" : "why.exportGood.millNote")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.freight", "unit", unit), "−" + P(freight), s.Get("why.exportGood.freightNote", "pct", Pct(ctx, d.FreightShare))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.left", "unit", unit), P(left)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.season", "n", Amount(ctx, good, amount)), vm.Value));
            Fixed tenth = mill.MulRatio(1, 10), after = left - tenth; // the lesson of a fixed price: the market rises a tenth after you sign
            long house = MarketRules.Value(sim, good, amount, after < Fixed.Zero ? Fixed.Zero - after : after);
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.rise"), s.Get("export.about", "left", (after < Fixed.Zero ? "−" : "") + About(ctx, house)), s.Get(after < Fixed.Zero ? "why.exportGood.riseLoss" : "why.exportGood.riseLess", "more", About(ctx, MarketRules.Value(sim, good, amount, tenth)))));
            vm.Footnote = s.Get("why.exportGood.lesson");
            return vm;
        }

        internal static WhyVm WhyOffer(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            TradeDefs d = ExportRules.Def(sim);
            int good = (int)(id / 100), row = (int)(id % 100);
            TradeOffer o = ExportRules.OfferFor(sim, Good(ctx, good).Id);
            int trust = o?.Trust ?? ExportRules.TrustFor(sim, good);
            string value = row == OfTrust ? Of100(ctx, ExportRules.TrustFor(sim, good)) : o == null ? null : row == OfAmount ? Amount(ctx, good, o.Amount) : row == OfPay && OnePrice(o.Prices) ? Price(ctx, ExportRules.Prices(sim, o)[0])
                : row == OfKeeps ? About(ctx, ExportRules.Average(sim, good, o.Amount, trust, true).MillKeeps) : row == OfMiss ? About(ctx, Tenth(sim, good, o)) : null;
            WhyVm vm = WhyView.Words(ctx, "why.exportOffer.title." + row, value, "why.exportOffer." + row, "city", City(ctx, good), "share", Pct(ctx, Share(sim, trust)), "low", Pct(ctx, d.ShareLow), "high", Pct(ctx, d.ShareHigh), "pct", Pct(ctx, Premium(sim, trust)),
                "from", Pct(ctx, d.PremiumLow), "to", Pct(ctx, d.PremiumHigh), "hurry", Pct(ctx, d.Hurry), "up", Int(ctx, d.TrustUp), "down", Int(ctx, d.TrustDown), "end", Int(ctx, d.EndTrust), "rise", Pct(ctx, MarketRules.UsualRise(sim)));
            if (row == OfPay && Sim.Core.Town.TitleRules.Held(sim) is TitleDef named && named.ContractPrice > Fixed.Zero) vm.Rows.Add(new WhyRowVm(TitleSheet.HeldName(ctx), "+" + ctx.Fmt.Percent(named.ContractPrice))); // spec 053 §3.4
            vm.Footnote = ctx.Strings.Get("why.export.lesson");
            return vm;
        }

        internal static WhyVm WhyCity(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            TradeDefs d = ExportRules.Def(sim);
            int row = (int)(id % 100);
            CityDef city = d.Cities[(int)(id / 100)];
            CityBook book = ExportRules.State(sim)?.BookOf(city.Id);
            int trust = book?.Trust ?? 0;
            string value = row == CityTrust || row == CityNext ? Of100(ctx, trust) : row == CityPaid ? Coins(ctx, book?.Paid ?? 0) : row == CitySeasons ? Int(ctx, book?.Full ?? 0) : null;
            return WhyView.Words(ctx, "why.exportCity.title." + row, value, "why.exportCity." + row, "city", ctx.Strings.Get(city.NameKey), "up", Int(ctx, d.TrustUp), "down", Int(ctx, d.TrustDown), "end", Int(ctx, d.EndTrust), "hurry", Pct(ctx, d.Hurry),
                "low", Pct(ctx, d.ShareLow), "high", Pct(ctx, d.ShareHigh), "from", Pct(ctx, d.PremiumLow), "to", Pct(ctx, d.PremiumHigh));
        }

        /// <summary>A season past: what was missing, what the city paid elsewhere, and the difference you paid.</summary>
        internal static WhyVm WhyPast(ViewContext ctx, long id)
        {
            var s = ctx.Strings;
            int good = (int)(id % 100);
            string goodId = Good(ctx, good).Id;
            TradeRecord r = ExportRules.State(ctx.Sim)?.Records.FindLast(x => x.Good == goodId && x.Period == id / 100);
            if (r == null || r.Delivered >= r.Amount) return WhyView.Words(ctx, "why.exportPast.fullTitle", null, "why.exportPast.full", "up", Int(ctx, ExportRules.Def(ctx.Sim).TrustUp));
            string unit = Unit(ctx, good);
            var vm = new WhyVm { Title = s.Get("why.exportPast.title", "route", Route(ctx, good)), Value = Coins(ctx, r.Cost) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportPast.missing"), Amount(ctx, good, r.Amount - r.Delivered)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportPast.elsewhere", "unit", unit), Price(ctx, r.Elsewhere), s.Get("why.exportPast.elsewhereNote", "pct", Pct(ctx, ExportRules.Def(ctx.Sim).Hurry))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportPast.yours", "unit", unit), Price(ctx, r.Price)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportPast.paid"), Coins(ctx, r.Cost), r.Cost > 0 ? s.Get("why.exportPast.paidNote") : s.Get("why.exportPast.freeNote")));
            vm.Footnote = s.Get("why.export.lesson");
            return vm;
        }

        internal static WhyVm WhyPlan(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = Type(sim);
            TradeDefs d = ExportRules.Def(sim);
            int row = (int)(id % 100), plan = (int)(id / 100);
            bool self = (plan & 2) != 0, loan = (plan & 1) != 0;
            BusinessRules.Projection p = ExportRules.Projected(sim, t, self, BusinessWords.LoanFor(sim, t, loan));
            string value = row == Contracts ? Coins(ctx, p.Sales - p.Wheat - p.Haulage) : row == HeadPay || row == Who || row == FirstPay ? Coins(ctx, BusinessRules.Wage(sim, t)) : row == Rent || row == Plot ? Coins(ctx, p.Rent) : row == Wear ? Coins(ctx, p.Depreciation)
                : row == Interest ? Coins(ctx, p.Interest) : row == Left ? Coins(ctx, p.Profit) : row == MillsKeep ? About(ctx, ExportRules.MillsKeep(sim)) : row == Building ? Coins(ctx, p.Cost) : row == Payback ? PaysBack(ctx, p) : null;
            WhyVm vm = WhyView.Words(ctx, "why.export.title." + row, value, "why.export." + row, "rent", Coins(ctx, p.Rent), "wage", Coins(ctx, BusinessRules.Wage(sim, t)), "low", Pct(ctx, d.ShareLow), "high", Pct(ctx, d.ShareHigh),
                "from", Pct(ctx, d.PremiumLow), "to", Pct(ctx, d.PremiumHigh), "up", Int(ctx, d.TrustUp), "building", Int(ctx, t.BuildingLifeSeasons), "equipment", Int(ctx, t.EquipmentLifeSeasons), "open", Int(ctx, t.OpenHour) + ":00", "close", Int(ctx, t.CloseHour) + ":00");
            if (row == Left || row == FullTrust) vm.Footnote = ctx.Strings.Get("why.export.lesson");
            return vm;
        }
    }
}
