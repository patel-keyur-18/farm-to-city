using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 016 §3.3, §7 (US-115): the Businesses sheet, research, the plan, placement and the business card.</summary>
    public class BusinessViewTests
    {
        private static MapVm MapAt(Simulation sim, int hour)
        {
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + hour * 3600);
            return MapView.Build(ViewKit2.Clear(sim));
        }

        // ADR 0376, Preview 94: a dairy whose mix asks for more than its dairyman has time for says so on its milk, on what falls short and in the Why?; one that keeps up says nothing.
        [Test]
        public void Dairy_MoreAskedThanItCanWork()
        {
            Simulation sim = Situations.Dairy();
            Business b = sim.State.Businesses.Businesses.Single(x => BusinessRules.TypeOf(sim, x).Id == "dairy");
            LineVm Milk() { return BusinessSheet.Build(ViewKit2.Context(sim), b.Id, "supply").Lines.Single(l => l.WhyKey == "dairyMilkADay"); }
            LineVm Mix(string good) { return BusinessSheet.Build(ViewKit2.Context(sim), b.Id, "settings").Lines.Single(l => l.WhyKey == "recipeMix" && l.Icon == good); }
            Assert.That(Milk().Note, Is.Null, "a small town's mix is a day's work at most");
            Assert.That(Mix("curd").Note, Is.Null);

            long T() { return sim.State.Clock.SimTime; }
            Assert.That(sim.Execute(new SetMix(T(), b.Id, "paneer", 200_000)).Accepted);
            Assert.That(sim.Execute(new SetMix(T(), b.Id, "curd", 3_000_000)).Accepted);
            Assert.That(sim.Execute(new SetBusiness(T(), b.Id, 8, 18, b.Fee, BusinessRules.MilkFor(BusinessRules.TypeOf(sim, b), b.Mix), true)).Accepted);
            ViewContext ctx = ViewKit2.Context(sim);
            long work = BusinessRules.DayWork(sim, b);
            LineVm milk = Milk();
            Assert.That(milk.Value, Is.EqualTo(ctx.Fmt.Litres(work)));
            Assert.That(milk.Note, Is.EqualTo("All your dairyman can handle in a day. The mix asks for 4,000 L."));
            Assert.That(milk.Action.Detail, Is.Not.EqualTo(milk.Value), "Change goes to another amount");
            Assert.That(Mix("paneer").Note, Is.Null, "made first, and whole");
            Assert.That(Mix("curd").Note, Is.EqualTo("Your dairyman has time for " + ctx.Fmt.Kg(BusinessRules.MakesADay(sim, b)[sim.Config.Game.Market.IndexOf("curd")]) + " of it. Paneer comes first."));

            WhyVm why = WhyView.Build(ctx, "dairyMilkADay", b.Id);
            Assert.That(why.Value, Is.EqualTo(milk.Value));
            Assert.That(why.Rows.Select(r => r.Value), Does.Contain("4,000 L").And.Contain(milk.Value));
            Assert.That(why.Footnote, Does.Contain("longer hours or a more skilled dairyman").And.Not.Contain("night"), "no night shift is offered here");
            Assert.That(sim.Execute(new SetBusiness(T(), b.Id, 7, 19, b.Fee, b.OwnPerDay, true)).Accepted);
            Assert.That(WhyView.Build(ViewKit2.Context(sim), "dairyMilkADay", b.Id).Footnote, Does.Not.Contain("longer hours"), "these are the longest");
        }

        // AC-16: whoever works a business is seen there while it's open: the hired worker as themselves, not also at home, gone when it
        // shuts; run by you, you're there instead of on the fields.
        [Test]
        public void WorkerOnMap()
        {
            Simulation sim = Situations.Mill();
            Business b = sim.State.Businesses.Businesses.Single();
            Worker w = BusinessRules.HiredWorker(sim, b);
            Citizen c = sim.State.Citizens.Citizen(b.WorkerCitizen);
            Assert.That(c, Is.Not.Null, "a townsperson was hired");

            MapVm day = MapAt(sim, 12);
            PersonVm seen = day.People.Single(p => p.Key == "worker:" + w.Id);
            Assert.That((seen.Kind, seen.TileId, seen.Look), Is.EqualTo((PersonKind.Worker, b.TileId, MapView.Look(sim, c))));
            Assert.That(seen.Patrol, Is.EqualTo(new[] { b.TileId }));
            Assert.That(seen.Business, Is.EqualTo(b.Id), "the worker belongs to this one business (the map keeps them at its counter, no hoe)");
            Assert.That(seen.HomeHut, Is.EqualTo(sim.State.Citizens.Household(c.HouseholdId).HomeId), "they walk from their house");
            Assert.That(day.People.Any(p => p.Key == "citizen:" + c.Id), Is.False, "not also at home");
            Assert.That(day.People.Single(p => p.Kind == PersonKind.Founder).Patrol, Does.Not.Contain(b.TileId));
            Assert.That(MapAt(sim, 20).People.Any(p => p.Kind == PersonKind.Worker), Is.False, "shut for the night");

            Assert.That(sim.Execute(new LetWorkerGo(sim.State.Clock.SimTime, b.Id)).Accepted, Is.True);
            Assert.That(MapAt(sim, 12).People.Any(p => p.Kind == PersonKind.Worker), Is.False, "nobody there, nobody drawn");
            Assert.That(sim.Execute(new RunBusinessYourself(sim.State.Clock.SimTime, b.Id)).Accepted, Is.True);
            PersonVm me = MapAt(sim, 12).People.Single(p => p.Kind == PersonKind.Founder);
            Assert.That((me.TileId, me.Patrol.Single()), Is.EqualTo((b.TileId, b.TileId)), "run by you: you're there");
            Assert.That(me.Business, Is.EqualTo(0L), "the founder is not a business worker");
            Assert.That(MapAt(sim, 20).People.Any(p => p.Kind == PersonKind.Founder), Is.False, "the mill shut: you're in for the night (spec 034 §3.4)");
        }

        // The owner's bug (2026-12-06): a townsperson hired into one of your businesses has the town job Business, and the citizen card said "At home"
        // for them (and its *Why?* "Elders stay at home"). The hired worker reads "Works at your ...", the manager "Runs your ...", and one let go is
        // "At home" again.
        [Test]
        public void CitizenCard_SaysWhereTheyWork()
        {
            Simulation sim = Situations.Mill();
            Business b = sim.State.Businesses.Businesses.Single();
            Citizen c = sim.State.Citizens.Citizen(b.WorkerCitizen);
            Assert.That(c.Job, Is.EqualTo(CitizenJob.Business));
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(TownWords.Job(ctx, c), Is.EqualTo("Works at your flour mill"));
            SheetVm card = CitizenSheet.Build(ctx, c.Id);
            Assert.That(card.Lines.Single(l => l.Label == "Work").Value, Is.EqualTo("Works at your flour mill"));
            WhyVm why = WhyView.Build(ctx, "citizen.job", c.Id);
            Assert.That(why.Rows.Any(r => (r.Label + r.Note).Contains("Elders")), Is.False, "not 'Elders stay at home'");
            Assert.That(why.Rows.First().Value, Is.EqualTo(ctx.Fmt.Coins(sim.State.People.Workers.Single(w => w.CitizenId == c.Id).Wage)), "their wage");

            Assert.That(sim.Execute(new LetWorkerGo(sim.State.Clock.SimTime, b.Id)).Accepted, Is.True);
            Assert.That(TownWords.Job(ViewKit2.Context(sim), c), Is.Not.EqualTo("Works at your flour mill"), "let go, they are no longer there");
        }

        [Test]
        public void CitizenCard_ManagerRunsTheBusiness()
        {
            Simulation sim = Situations.Township();
            Situations.SetCash(sim, 3_000_000_00);
            int tile = sim.State.Land.Tiles.First(t => BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "bakery", tile, 300_000_00, false));
            long bakery = sim.State.Businesses.Businesses.Last().Id;
            Ok(sim, new PostJob(sim.State.Clock.SimTime, HiringRules.ManagerPlace, false));
            Applicant a = null;
            for (int i = 0; i < 24 * 40 && a == null; i++)
            {
                sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
                a = sim.State.People.ApplicantsFor(HiringRules.ManagerPlace).FirstOrDefault(x => x.CitizenId != 0);
            }
            Assert.That(a, Is.Not.Null, "a townsperson applied for the manager's post");
            if (sim.State.Businesses.Find(bakery).WorkerCitizen != 0 || sim.State.People.Workers.Any(w => w.Place == bakery && !w.IsManager))
                Ok(sim, new LetWorkerGo(sim.State.Clock.SimTime, bakery));
            // The offer card reads the same whatever the answer will be: the cost, and the business's own cash after it.
            Sim.Core.Business.Business shop = sim.State.Businesses.Find(bakery);
            ViewContext before = ViewKit2.Context(sim);
            foreach (OfferLevel level in new[] { OfferLevel.Low, OfferLevel.Asked, OfferLevel.High })
            {
                ConfirmCardVm card = ConfirmCards.For(before, new HireManager(sim.State.Clock.SimTime, a.Id, bakery, level));
                long cost = PeopleRules.RestOfSeason(sim, HiringRules.OfferWage(sim, a, level, bakery));
                Assert.That(card.CashChange, Is.EqualTo(-cost));
                Assert.That(card.Rows.Last().Value, Is.EqualTo(before.Fmt.Coins(System.Math.Max(0, shop.Ledger.Cash - cost))));
            }
            Ok(sim, new HireManager(sim.State.Clock.SimTime, a.Id, bakery, OfferLevel.High));
            Citizen c = sim.State.Citizens.Citizen(a.CitizenId);
            Assert.That(c.Job, Is.EqualTo(CitizenJob.Business));
            Assert.That(TownWords.Job(ViewKit2.Context(sim), c), Is.EqualTo("Runs your bakery"));
        }

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        // AC-14 (the plan shown; compared after 4 seasons in US-116): from the Menu to an open mill, every step in words.
        [Test]
        public void Founding_Flow()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(MenuSheet.Build(ctx).Lines.Select(l => l.Label), Does.Contain("Businesses"));
            SheetVm list = BusinessesSheet.Build(ctx);
            var buttons = list.Lines.Where(l => l.Buttons != null).SelectMany(l => l.Buttons).ToList();
            Assert.That(list.Lines.Where(l => l.Buttons != null).Select(l => l.Buttons.Count), Is.EqualTo(new[] { 3, 3, 3, 3, 3, 3, 3, 3, 1 }), "three to a row (twenty-five kinds now, with the export house)");
            ActionVm start = buttons[0];
            Assert.That((start.Label, start.Enabled), Is.EqualTo(("Start a flour mill", true)));
            Assert.That(buttons.Skip(1).Select(b => (b.Label, b.Enabled, b.DisabledReason)),
                Is.EqualTo(new[] { ("Start a bakery", false, "Comes with the Village"), ("Start a dairy", false, "Comes with the Village"), ("Start a vegetable stall", false, "Comes with the Village"), ("Start a tea stall", false, "Comes with the Village"), ("Start a sweet shop", false, "Comes with the Village"), ("Start a brick kiln", false, "Comes with the Village"), ("Start a tailor", false, "Comes with the Village"), ("Start a carpenter", false, "Comes with the Village"), ("Start a tuition centre", false, "Comes with the Township"), ("Start a restaurant", false, "Comes with the Township"), ("Start a kirana", false, "Comes with the Township"), ("Start a rice and oil mill", false, "Comes with the Township"), ("Start a construction firm", false, "Comes with the Township") , ("Start a truck company", false, "Comes with the Township"), ("Start a bus company", false, "Comes with the Town"), ("Start a food processing plant", false, "Comes with the Town"), ("Start a hardware store", false, "Comes with the Town"), ("Start a dairy farm", false, "Comes with the Town"), ("Start a private clinic", false, "Comes with the Town"), ("Start a hotel", false, "Comes with the Town"), ("Start a textile mill", false, "Comes with the City"), ("Start a shopping mall", false, "Comes with the City"), ("Start an IT firm", false, "Comes with the City"), ("Start an export house", false, "Comes with the City")}), "Village businesses and shops greyed until then");
            Assert.That(list.Lines.Any(l => l.Label == "None yet"), Is.True);

            SheetVm research = BusinessResearchSheet.Build(ctx, 0);
            Assert.That(research.Lines.Single(l => l.Label == "Grain the area brings a day").Value, Does.StartWith("about 3,"));
            Assert.That(research.Lines.Single(l => l.Label == "Atta at the trader today").Value, Does.Contain("/kg"));
            SheetVm plan = BusinessPlanSheet.Build(ctx, 0, false);
            Assert.That(plan.Lines.Single(l => l.Label == "Who runs it").Value, Is.EqualTo("A hired miller"));
            BusinessRules.Projection p = BusinessRules.Projected(sim, sim.Config.Game.Businesses.Types[0], false, 200_000, Sim.Core.Maths.Fixed.FromInt(4));
            Assert.That(plan.Lines.Single(l => l.Label == "Profit").Value, Is.EqualTo(ctx.Fmt.Coins(p.Profit)));
            Assert.That(plan.Lines.Single(l => l.Label == "Cash to put in").Value, Is.EqualTo(ctx.Fmt.Coins(p.CashNeeded)));
            Assert.That(BusinessPlanSheet.Build(ctx, 0, true).Lines.Any(l => l.Label.StartsWith("The miller")), Is.False, "no wage when you run it");
            Assert.That(BusinessPlanSheet.Build(ctx, 0, true).Lines.Single(l => l.Label == "Your hours there").Value, Does.Match(@"^\d+ h a day: about .+ a season as day labour$"), "what your hours are worth");
            ActionVm place = plan.Actions.Single();
            Assert.That(place.Opens.Value.Kind, Is.EqualTo("BusinessPlacement"));

            int tile = BusinessPlacement.Places(ctx, 0).First(x => x.Allowed).TileId;
            Assert.That(BusinessPlacement.ReasonFor(ctx, 86, 0), Is.EqualTo("Something is growing here"));
            Ok(sim, BusinessPlacement.Confirm(ctx, tile, 0, false).Create(sim.State.Clock.SimTime));
            Business b = sim.State.Businesses.Businesses.Single();
            Assert.That(FieldSheets.ForTile(ViewKit2.Context(sim), tile).Title, Is.EqualTo("Flour mill"), "the acre opens its card");
            Assert.That(BusinessesSheet.Build(ViewKit2.Context(sim)).Lines.Single(l => l.Label == "Flour mill").Value, Does.StartWith("Being built"));
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 2) * 86_400 + 12 * 3600);
            SheetVm card = BusinessSheet.Build(ViewKit2.Context(sim), b.Id);
            Assert.That(card.Lines.Single(l => l.Label == "Who works here").Note, Does.StartWith("Nobody works here: hire someone on the board"), "spec 015: the stopgap is gone");
            Assert.That(card.Subtitle, Is.EqualTo("Closed · nobody works here"), "at noon, in its hours: shut for want of a worker, not till 8:00");
            Assert.That(card.Lines.Single(l => l.Label == "Who works here").Action.Opens.Value, Is.EqualTo(new SheetRequest("Word", b.Id)));
            Assert.That(card.Lines.Single(l => l.Label == "Run it yourself").Action.Enabled, Is.True);
            Ok(sim, new PostJob(sim.State.Clock.SimTime, b.Id, false));
            Ok(sim, new OfferContract(sim.State.Clock.SimTime, sim.State.People.ApplicantsFor(b.Id)[0].Id));
            card = BusinessSheet.Build(ViewKit2.Context(sim), b.Id);
            Assert.That(card.Subtitle, Is.EqualTo("Open now · until 18:00"));
            Assert.That(card.Tabs.Select(t => t.Label), Is.EqualTo(new[] { "Today", "Books", "Supply", "Settings" }));
            Assert.That(card.Lines.Single(l => l.Label == "Ground for the area today").Value, Does.Contain("in fees"));
            Assert.That(card.Lines.Single(l => l.Label == "Who works here").Action.Id, Is.EqualTo("letGo"));
            Assert.That(card.Lines.Single(l => l.Label == "Who works here").Value, Is.EqualTo("Manoj Negi (miller)").Or.EqualTo("Usha Negi (miller)"), "the most skilled townsperson, hired from the board");

            SheetVm settings = BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings);
            LineVm hours = settings.Lines.Single(l => l.Label == "Open");
            Assert.That(hours.Value, Is.EqualTo("8:00–18:00"));
            Ok(sim, hours.Action.Create(sim.State.Clock.SimTime));
            Assert.That((b.OpenHour, b.CloseHour), Is.EqualTo((8, 14)));
            Assert.That(BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings).Lines.Single(l => l.Label == "Open").Value, Is.EqualTo("8:00–14:00"));
        }

        // AC-14 and §3.2 (US-116): the Books tab's statements, a past season's report, cash in and out, and after 4 full seasons the plan
        // against the actual, line by line, with why they differ in words; every number with a Why?.
        [Test]
        public void Plan_VsActual()
        {
            Simulation sim = Situations.Mill();
            Business b = sim.State.Businesses.Businesses.Single();
            SheetVm books = BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Books);
            Assert.That(books.Lines.Where(l => l.IsHeader).Select(l => l.Label), Is.EqualTo(new[]
                { "Profit and loss, this season so far", "Cash in and out, this season so far", "What it owns and owes now", "Plan vs actual, a season" }));
            Assert.That(books.Lines.Single(l => l.Label == "After 4 full seasons").Value, Is.EqualTo("0 of 4 so far"));
            Assert.That(books.Lines.Single(l => l.Label == "Its worth to you").Value, Is.EqualTo(ViewKit2.Context(sim).Fmt.Coins(BusinessBooks.Equity(b))));

            // Cash out to you, back to its books.
            SheetVm take = BusinessCashSheet.Build(ViewKit2.Context(sim), b.Id, BusinessCashSheet.Take);
            long cash = b.Ledger.Cash;
            Ok(sim, take.Lines.First().Action.Create(sim.State.Clock.SimTime));
            Assert.That(b.Ledger.Cash, Is.EqualTo(cash - 5_000_00));
            Assert.That(take.Lines.First().Value, Is.EqualTo("Your capital back"));
            Ok(sim, BusinessCashSheet.Build(ViewKit2.Context(sim), b.Id, BusinessCashSheet.Put).Lines.First().Action.Create(sim.State.Clock.SimTime));
            Assert.That(b.Ledger.Cash, Is.EqualTo(cash));

            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((sim.State.Clock.SimTime / season + 5) * season + 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            books = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Books);
            Assert.That(books.Lines.Count(l => l.Opens == null && l.Action?.Opens?.Kind == "BusinessReport"), Is.EqualTo(4), "the last 4 seasons, each opens its report");
            LineVm fees = books.Lines.Last(l => l.Label == "Grinding fees");
            Assert.That(fees.Value, Does.Contain(" · plan "));
            Assert.That(fees.Note, Is.Not.Null.And.Not.Empty);
            LineVm wages = books.Lines.Last(l => l.Label == "Wages");
            Assert.That(wages.Note, Is.EqualTo("Prices have moved since the plan").Or.EqualTo("As planned"));
            Assert.That(books.Lines.Last(l => l.Label == "Atta and bran sold").Note, Is.EqualTo("None of your wheat was milled: none in store, or set to 0 a day"), "this town has no wheat");
            LineVm profit = books.Lines.Last(l => l.Label == "Net profit");
            Assert.That(profit.Note, Does.Match("As planned|more than planned, most of it from|less than planned, most of it from"));
            Assert.That(BusinessCashSheet.Build(ctx, b.Id, BusinessCashSheet.Take).Subtitle, Does.Contain("keep"), "what the next close needs");

            var sheets = new[] { books, BusinessReportSheet.Build(ctx, b.Id, "1"), BusinessReportSheet.Build(ctx, b.Id, "4") };
            Assert.That(sheets[1].Title, Does.StartWith("Flour mill: "));
            foreach (SheetVm sheet in sheets)
                foreach (LineVm l in sheet.Lines.Where(l => !l.IsHeader))
                {
                    Assert.That(WhyView.Has(l.WhyKey), Is.True, sheet.Title + ": " + l.Label);
                    WhyTests.AssertWords(sheet.Title + ": " + l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
                }
            BusinessReport last = b.Reports.Last();
            Assert.That(sheets[1].Lines.Single(l => l.Label == "Cash at the end").Value, Is.EqualTo(ctx.Fmt.Coins(last.Closing)));
        }

        // §3.8, §3.10 (US-117): a plan with a business loan; the card's overdraft and loan; a short business's alert and note; closing
        // from its sheet, the figures in words.
        [Test]
        public void Loan_Trouble_Closing()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            var mill = sim.Config.Game.Businesses.Types[0];
            SheetVm plan = BusinessPlanSheet.Build(ctx, 0, false, true);
            long loan = BusinessBooks.MaxLoan(sim, mill);
            BusinessRules.Projection p = BusinessRules.Projected(sim, mill, false, mill.OwnPerDay, mill.Fee, loan);
            Assert.That(plan.Lines.Single(l => l.Label == "How you pay for it").Value, Is.EqualTo("A business loan of " + ctx.Fmt.Coins(loan)));
            Assert.That(plan.Lines.Single(l => l.Label == "Cash to put in").Value, Is.EqualTo(ctx.Fmt.Coins(p.CashNeeded - loan)), "the loan pays for part");
            Assert.That(plan.Lines.Single(l => l.Label == "Interest on the loan").Value, Is.EqualTo("−" + ctx.Fmt.Coins(p.Interest)));
            Assert.That(plan.Actions.Single().Opens.Value.Arg, Is.EqualTo("hire:loan"));
            Assert.That(BusinessPlanSheet.Build(ctx, 0, false).Lines.Single(l => l.Label == "How you pay for it").Action.Opens.Value.Arg, Is.EqualTo("hire:loan"));

            int tile = BusinessPlacement.Places(ctx, 0).First(x => x.Allowed).TileId;
            Ok(sim, BusinessPlacement.Confirm(ctx, tile, 0, false, true).Create(sim.State.Clock.SimTime));
            Business b = sim.State.Businesses.Businesses.Single();
            Assert.That(BusinessBooks.LoanOf(sim, b).Principal, Is.EqualTo(loan));
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 2) * 86_400 + 12 * 3600);
            ctx = ViewKit2.Context(sim);
            SheetVm card = BusinessSheet.Build(ctx, b.Id);
            Assert.That(card.Lines.Single(l => l.Label == "Overdraft").Value, Is.EqualTo("0 coins of " + ctx.Fmt.Coins(BusinessBooks.OverdraftLimit(sim, b))));
            Assert.That(card.Lines.Single(l => l.Label == "Business loan").Value, Does.StartWith("Owes "));
            Assert.That(MoneySheet.Build(ctx, MoneySheet.Wealth).Lines.Any(l => l.Label == "Cooperative bank, for the flour mill"), Is.True, "your guarantee, on Money and loans");

            // Nobody working: the alert and the card say what to do.
            Assert.That(b.Worker, Is.EqualTo(WorkerKind.None), "nobody hired from the board yet");
            ctx = ViewKit2.Context(sim);
            Assert.That(Alerts.Build(ctx).Any(a => a.Text == "Nobody works at the flour mill: hire someone, or run it yourself" && a.Action.Opens.Value.Kind == "Business"), Is.True);
            Assert.That(BusinessSheet.Build(ctx, b.Id).Lines.Single(l => l.Label == "The mill's cash").Note, Is.Null);
            Assert.That(BusinessSheet.Build(ctx, b.Id).Lines.Single(l => l.Label == "Who works here").Value, Is.EqualTo("Nobody yet"));

            SheetVm settings = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Settings);
            Assert.That(settings.Lines.Single(l => l.Label == "Close the flour mill").Action.Opens.Value.Kind, Is.EqualTo("BusinessClose"));
            SheetVm close = BusinessCloseSheet.Build(ctx, b.Id);
            BusinessCloseSheet.Figures(sim, b, out _, out long sale, out long debts, out long net);
            Assert.That(close.Lines.Single(l => l.Label == "Building and equipment, at 60% of book value").Value, Is.EqualTo(ctx.Fmt.Coins(sale)));
            Assert.That(close.Lines.Single(l => l.Label == "Its overdraft and loan, repaid").Value, Is.EqualTo("−" + ctx.Fmt.Coins(debts)));
            Assert.That(close.Lines.Any(l => l.Label == (net >= 0 ? "Comes to you" : "Still owed: your bank loan over 4 seasons")), Is.True);
            long before = sim.State.Ledger.Cash;
            Ok(sim, close.Actions.Single().Create(sim.State.Clock.SimTime));
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Closed));
            if (net >= 0) Assert.That(sim.State.Ledger.Cash - before, Is.EqualTo(net).Within(100), "what the sheet said came to you");
            Assert.That(BusinessesSheet.Build(ViewKit2.Context(sim)).Lines.Any(l => l.Label == "None open"), Is.True);
        }

        // Spec 017 §3.4 (ADR 0093): the place sheet shows what your nearest free acre would get of the village's customers beside the
        // pitches' share, so "no rent; fewer pass by" is a number before you choose.
        [Test]
        public void ShopPlace_AcreShare()
        {
            Simulation sim = Situations.Dairy();
            ViewContext ctx = ViewKit2.Context(sim);
            int type = BusinessRules.Defs(sim).Types.ToList().FindIndex(t => t.Id == "tea_stall");
            SheetVm sheet = ShopPlaceSheet.Build(ctx, type, "hire");
            Fixed best = BusinessPlacement.Places(ctx, 0).Where(p => p.Allowed)
                .Max(p => ShopRules.ExpectedShare(sim, ShopKind.Chai, ShopGroup.Village, p.TileId));
            Fixed pitch = ShopRules.ExpectedShare(sim, ShopKind.Chai, ShopGroup.Village, ShopRules.Defs(sim).SquareTile);
            Assert.That(sheet.Lines.Single(l => l.Label == "Any acre you own").Note,
                Is.EqualTo("Your nearest: about " + ctx.Fmt.Percent(best) + " of the village's customers"));
            Assert.That(best, Is.LessThan(pitch), "an acre out of the village gets fewer than the square");
        }
    }
}
