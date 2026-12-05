using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Farm;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 035 §3.2, §7 (US-292, Preview 47): Dadi's page about the match, the wedding card and *Your family*.</summary>
    public class FamilyViewTests
    {
        private static Simulation Hamlet(System.Func<string, string, string> edit = null)
        {
            Simulation sim = ViewKit.NewGame(edit: edit);
            Assert.That(sim.Execute(new NameTown(sim.State.Clock.SimTime, "Ravi", "Kesarpur")).Accepted, Is.True);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_00), new Posting(Account.Sales, -50_000_00));
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "hamlet") sim.State.Era.Current = i;
            return sim;
        }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.FirstOrDefault(l => !l.IsHeader && l.Label == label); }

        // AC-1 on screen: the page names the founder, the village and the cost; the card suggests a woman's name, holds the wedding with
        // "Pay …" (locked "Need …" when short), sends Marry; Find a match from the Hamlet, the wife's row after.
        [Test]
        public void MatchPage()
        {
            Simulation sim = Hamlet();
            ViewContext ctx = ViewKit2.Context(sim);
            string village = FamilyView.Village(ctx);
            LetterVm page = FamilyView.MatchLetter(ctx);
            Assert.That(page.Title, Is.EqualTo("A match for you"));
            Assert.That(page.Text, Does.StartWith("My dear Ravi,"));
            Assert.That(page.Text, Does.Contain("a good family in " + village + ".").And.Contain("about 30,000 if it is kept simple"));
            Assert.That(page.Buttons.Select(b => b.Id), Is.EqualTo(new[] { LetterIds.Continue }));

            NameCardVm card = Sim.View.Views.NamingCard.Match(ctx);
            Assert.That((card.Title, card.Text), Is.EqualTo(("A match for you", "Dadi has found a family in " + village + ". What is your bride's name?")));
            long planCost = sim.Config.Game.Farm.DietPlans[sim.State.Farm.Founder.DietPlan].CostPerSeason;
            Assert.That(card.Hint, Is.EqualTo("A wedding costs 30,000. Your living costs rise from " + ctx.Fmt.Amount(FamilyRules.LivingCost(sim, sim.State.Farm.Founder.DietPlan))
                + " to " + ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, sim.State.Farm.Founder.DietPlan, 150)) + " a season. She can work 4 hours a day on your fields, or keep to the home."));
            Assert.That(planCost, Is.GreaterThan(0));
            Assert.That((card.SubmitLabel, card.SubmitDetail, card.CancelLabel, card.CanSubmit), Is.EqualTo(("Hold the wedding", "Pay 30,000", "Not yet", true)));
            NameFieldVm her = card.Fields.Single();
            Assert.That((her.Id, her.Label), Is.EqualTo((Sim.View.Views.NamingCard.BrideField, "Her name")));
            var women = sim.Config.Game.People.Names.Where(n => n.Female).Select(n => ctx.Strings.Get(n.NameKey)).ToList();
            Assert.That(women, Does.Contain(her.Value), "a woman's name");
            for (int roll = 0; roll < 10; roll++) Assert.That(women, Does.Contain(Sim.View.Views.NamingCard.Suggest(ctx, Sim.View.Views.NamingCard.BrideField, roll)));
            her.Value = "S";
            Sim.View.Views.NamingCard.Check(ctx, card);
            Assert.That((her.Error, card.CanSubmit), Is.EqualTo(("Use 2–16 letters", false)));
            her.Value = "Sita";

            long keep = sim.State.Ledger.Cash;
            long spend = keep - 100;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.LivingCosts, spend), new Posting(Account.Cash, -spend));
            Sim.View.Views.NamingCard.Check(ctx, card);
            Assert.That((card.SubmitDetail, card.CanSubmit), Is.EqualTo(("Need 30,000", false)), "no loan, no overdraft");
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, spend), new Posting(Account.Sales, -spend));
            Sim.View.Views.NamingCard.Check(ctx, card);
            Assert.That(card.CanSubmit, Is.True);

            SheetVm sheet = FounderSheet.Build(ctx);
            LineVm find = Row(sheet, "A match for you");
            Assert.That(find, Is.Not.Null, "Find a match");
            Assert.That((find.Value, find.Action.Id, find.Action.Label, find.Action.Detail), Is.EqualTo(("Dadi has found a family in " + village, Sim.View.Views.NamingCard.MatchId, "Find a match", "30,000 coins")));
            Assert.That(sheet.Lines.FindIndex(l => l.IsHeader && l.Label == "Your family"), Is.LessThan(sheet.Lines.FindIndex(l => l.IsHeader && l.Label == "Today")), "before Today");

            Command marry = Sim.View.Views.NamingCard.Command(card, sim.State.Clock.SimTime);
            Assert.That(marry, Is.TypeOf<Marry>());
            Assert.That(sim.Execute(marry).Accepted, Is.True);
            HudVm hud = HudView.Build(ctx);
            Assert.That((hud.HasTown, hud.Population, hud.HasHappiness), Is.EqualTo((true, 1, false)), "your wife alone: people, no town happiness to show");
            sheet = FounderSheet.Build(ctx);
            Assert.That(Row(sheet, "A match for you"), Is.Null);
            Assert.That(Row(sheet, "Sita, your wife").Value, Is.EqualTo("Works 4 h a day on your fields"));
            int plan = sim.State.Farm.Founder.DietPlan;
            WhyVm why = WhyView.Build(ctx, "diet", plan);
            Assert.That(why.Value, Is.EqualTo(ctx.Fmt.Amount(FamilyRules.LivingCost(sim, plan)) + " coins").Or.EqualTo(ctx.Fmt.Coins(FamilyRules.LivingCost(sim, plan))), "the row's figure");
            Assert.That(why.Rows.Select(r => (r.Label, r.Value)), Does.Contain(("Your family of 2: each other adult adds half of yours, each child 30%", "50% more")));
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("For you alone"));
            Assert.That(FamilyView.Married(ctx, new Sim.Core.Events.FounderMarried(0, FamilyRules.Wife(sim).Id, 0, FamilyRules.Wife(sim).Village)),
                Is.EqualTo("You married Sita of " + village + "."));
        }

        // The Homestead: no Find a match.
        [Test]
        public void NoMatchBeforeHamlet()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(FounderSheet.Build(ctx).Lines.Any(l => l.Label == "Your family"), Is.False);
        }
            // AC-5 on screen (Preview 48): a birth at the close; the card ("A son is born" / "A daughter is born") holds the drawn name, rolls
        // names of the child's sex, refuses spec 034's names, has one button and sends NameChild; the away line, the family's rows, the
        // wish switch and its *Why?*.
        [Test]
        public void NamingCard()
        {
            Simulation sim = Hamlet((f, j) => f == "founder.json" ? j.Replace("\"birthChance\": 0.35", "\"birthChance\": 1") : j);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Execute(new Marry(sim.State.Clock.SimTime, "Sita")).Accepted, Is.True);
            SheetVm sheet = FounderSheet.Build(ctx);
            LineVm wish = Row(sheet, "We'd like a child");
            Assert.That((wish.Value, wish.Action.Label, wish.WhyKey), Is.EqualTo(("On · about 1 in 1 a season", "On", "familyChild")));
            WhyVm why = WhyView.Build(ctx, "familyChild", 0);
            Assert.That(why.Value, Is.EqualTo("100%"));
            Assert.That(why.Rows.Take(4).Select(r => (r.Label, r.Value)), Is.EqualTo(new[] { ("We'd like a child", "On"), ("Room at home", "2 of 4 live here"), ("Children", "0 of at most 3"), ("Since the last birth", "Ready") }));

            long S = sim.Clock.SecondsPerSeason, season = sim.State.Clock.SimTime / S;
            sim.AdvanceTo((season + 1) * S + 60);
            Citizen child = FamilyRules.Unnamed(sim);
            Assert.That(child, Is.Not.Null, "born at the close");
            string g = child.Female ? "daughter" : "son", drawn = PeopleWords.Name(ctx, child.Name);
            Assert.That(TownNews.Born(ctx, child.Name, child.Female, child.HouseholdId, child.Mother), Is.EqualTo("You and Sita have a " + g), "the away card's line");

            NameCardVm card = Sim.View.Views.NamingCard.Child(ctx, child);
            Assert.That((card.Title, card.Text, card.SubmitLabel, card.CancelLabel), Is.EqualTo(
                ("A " + g + " is born", "Sita has had a baby " + (child.Female ? "girl. What will you name her?" : "boy. What will you name him?"), child.Female ? "Name her" : "Name him", (string)null)));
            Assert.That(card.Hint, Is.EqualTo("Free, and " + (child.Female ? "hers" : "his") + " for life: 2–16 letters."));
            NameFieldVm box = card.Fields.Single();
            Assert.That((box.Id, box.Label, box.Value, card.CanSubmit), Is.EqualTo((child.Female ? Sim.View.Views.NamingCard.DaughterField : Sim.View.Views.NamingCard.SonField, child.Female ? "Her name" : "His name", drawn, true)), "the drawn name stands");
            var names = sim.Config.Game.People.Names.Where(n => n.Female == child.Female).Select(n => ctx.Strings.Get(n.NameKey)).ToList();
            for (int roll = 0; roll < 10; roll++) Assert.That(names, Does.Contain(Sim.View.Views.NamingCard.Suggest(ctx, box.Id, roll)), "the die rolls names of the child's sex");
            box.Value = "A";
            Sim.View.Views.NamingCard.Check(ctx, card);
            Assert.That((box.Error, card.CanSubmit), Is.EqualTo(("Use 2–16 letters", false)));
            box.Value = "Arjun";
            Sim.View.Views.NamingCard.Check(ctx, card);
            Command name = Sim.View.Views.NamingCard.Command(card, sim.State.Clock.SimTime);
            Assert.That(name, Is.TypeOf<NameChild>());
            Assert.That(sim.Execute(name).Accepted, Is.True);
            Assert.That(FamilyRules.Unnamed(sim), Is.Null);
            // The given name wherever the town's words name him (Sprint 37 review): stories and the Almanac's spotlight, the town news.
            Assert.That(StoryWords.Name(ctx, child.Id), Is.EqualTo("Arjun"));
            Assert.That(TownNews.Married(ctx, child.Id, child.Name, true, 0, 0, 0), Does.StartWith("Arjun married"));
            Assert.That(TownNews.Died(ctx, child.Id, child.Name, child.Female, 0), Does.StartWith("Arjun (0) passed away"));

            sheet = FounderSheet.Build(ctx);
            LineVm row = Row(sheet, "Arjun, 0");
            Assert.That(row, Is.Not.Null, "named, with the age");
            Assert.That((row.Value, row.Icon, row.Action.Label), Is.EqualTo(("At home", TownWords.Portrait(ctx, child), "See")));
            Assert.That(Row(sheet, "We'd like a child").Value, Is.EqualTo("On · not for 2 seasons (a season between births)"));
            int plan = sim.State.Farm.Founder.DietPlan;
            string cost = ctx.Fmt.Amount(Sim.Core.Market.MarketRules.Indexed(sim, sim.Config.Game.Farm.DietPlans[plan].CostPerSeason)), total = ctx.Fmt.Amount(FamilyRules.LivingCost(sim, plan));
            Assert.That(Row(sheet, "Living costs").Value, Does.EndWith(cost + " × 1.8 for 3 people = " + total + " a season"));
            Assert.That(Row(sheet, "Sita, your wife").Value, Is.EqualTo("Works 2 h a day on your fields"), "a baby under 1");
            sim.State.Farm.Founder.DietPlan = sim.Config.Game.Farm.IndexOfDietPlan("subsistence");
            Assert.That(Row(FounderSheet.Build(ctx), "Living costs").Value, Is.EqualTo("Bare minimum: nothing to pay, for 3 people"), "nothing to multiply");
            sim.State.Farm.Founder.DietPlan = plan;

            Assert.That(sim.Execute(Row(sheet, "We'd like a child").Action.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            sheet = FounderSheet.Build(ctx);
            Assert.That((Row(sheet, "We'd like a child").Value, Row(sheet, "We'd like a child").Action.Label), Is.EqualTo(("Off", "Off")));
            sim.State.Farm.Founder.WantChild = true;
            sim.AdvanceTo((season + 3) * S + 60);
            Assert.That(FamilyRules.Children(sim), Is.EqualTo(2));
            Assert.That(Row(FounderSheet.Build(ctx), "We'd like a child").Value, Is.EqualTo("No room at home: 4 of 4 live here. A khaprail house has room for 6"));
        }
        // Who each member is to you (Sprint 37 review): a son's wife and a grandson's wife told apart by her husband; a wish with no chance in the content.
        [Test]
        public void Relations()
        {
            Simulation sim = Hamlet((f, j) => f == "founder.json" ? j.Replace("\"birthChance\": 0.35", "\"birthChance\": 0") : j);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Execute(new Marry(sim.State.Clock.SimTime, "Sita")).Accepted, Is.True);
            Assert.That(FamilyView.Wish(ctx), Is.EqualTo("On"), "no chance to show, and no divide by zero");
            Citizen arjun = Grown(sim, false, 48, "Arjun"), kishore = Grown(sim, false, 24, "Kishore");
            kishore.Father = arjun.Id;
            Citizen meena = Grown(sim, true, 44, "Meena"), radha = Grown(sim, true, 22, "Radha");
            meena.Father = radha.Father = 0;
            meena.Mother = radha.Mother = 0;
            meena.Spouse = arjun.Id;
            radha.Spouse = kishore.Id;
            Assert.That(new[] { arjun, kishore, meena, radha }.Select(c => (FamilyCard.Relation(ctx, c), FamilyCard.FounderIs(ctx, c))), Is.EqualTo(new[]
                { ("Your son", "Father"), ("Your grandson", "Grandfather"), ("Your son's wife", "Father-in-law"), ("Your grandson's wife", "Grandfather-in-law") }));
        }

        // ADR 0220: with your fields fully looked after without her, Our fields says her hours add little (on her card's choice and her row);
        // once the crops need her, the line goes.
        [Test]
        public void FieldsFull()
        {
            Simulation sim = Hamlet();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Execute(new Marry(sim.State.Clock.SimTime, "Sita")).Accepted, Is.True);
            Citizen wife = FamilyRules.Wife(sim);
            const string full = "Your fields have all the hands they need now, so her hours add little.";
            Assert.That(CitizenSheet.Build(ctx, wife.Id).Lines.Single(l => l.Label == "Our fields").Note, Is.EqualTo(full), "nothing growing: nothing needs her");
            Assert.That(Row(FounderSheet.Build(ctx), "Sita, your wife").Note, Is.EqualTo(full));

            foreach (Sim.Core.Land.Tile t in sim.State.Land.Tiles)
                if (t.Terrain == Sim.Core.Definitions.Terrain.Farm && sim.State.Land.Parcels[t.ParcelId].Owned)
                    sim.Execute(new Sow(sim.State.Clock.SimTime, t.Id, "radish", Sim.Core.Farm.SeedSource.Certified, "none"));
            Fixed others = PeopleRules.CareSupply(sim) - FamilyRules.MemberHours(sim, wife) * FounderRules.Nutrition(sim);
            Assert.That(others, Is.LessThan(Sim.Core.Farm.FarmRules.LabourDemand(sim)), "the crops need more than you and your hands give");
            Assert.That(CitizenSheet.Build(ctx, wife.Id).Lines.Single(l => l.Label == "Our fields").Note, Is.Null, "her hours count now");
            Assert.That(Row(FounderSheet.Build(ctx), "Sita, your wife").Note, Is.Null);
        }

        // The Town sheet counts your family as its Why? does (Sprint 37 review): the work row and the employment rate from one count.
        [Test]
        public void TownCountsFamily()
        {
            Simulation sim = Situations.Married();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm town = TownSheet.Build(ctx);
            Assert.That(town.Subtitle, Does.EndWith(" and your family"));
            HouseholdRules.Jobs(sim, out int inTown, out int adults);
            int townAdults = 0;
            foreach (Household x in sim.State.Citizens.Households) { HappinessRules.Jobs(sim, x, out _, out int a); townAdults += a; }
            Assert.That(adults, Is.GreaterThan(townAdults), "your grown family are counted");
            Assert.That(town.Lines.Single(l => l.Label == "Work in town").Value, Is.EqualTo(inTown + " of " + adults + " adults"));
            Assert.That(WhyView.Build(ctx, "employment", 0).Value, Is.EqualTo(ctx.Fmt.Percent(Fixed.FromRatio(inTown, adults))));
        }

        private static Citizen Grown(Simulation sim, bool female, int age, string name)
        {
            CitizensState s = sim.State.Citizens;
            var c = new Citizen
            {
                Id = s.NextCitizenId++, Female = female, BornSeason = CitizenRules.BornFor(sim, age), Health = Sim.Core.Maths.Fixed.One, Father = Citizen.FounderId,
                Mother = FamilyRules.Wife(sim).Id, HouseholdId = s.Family.Id, Village = -1, GivenName = name,
            };
            s.Citizens.Add(c);
            s.Family.Members.Add(c.Id);
            return c;
        }

        // AC-7 and AC-12 on screen (Preview 48 pictures 4 and 5): a member's card says who they are to you and where they live, a grown
        // member's work choice (Our fields chosen, Work outside a tap away), the wife's (Our fields, At home), none for a child, and you at
        // the head of their family; each work row has its *Why?*.
        [Test]
        public void MemberCard()
        {
            Simulation sim = Hamlet();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Execute(new Marry(sim.State.Clock.SimTime, "Sita")).Accepted, Is.True);
            Citizen wife = FamilyRules.Wife(sim), son = Grown(sim, false, 19, "Arjun"), girl = Grown(sim, true, 7, "Meera");
            string pay = ctx.Fmt.Amount(HouseholdRules.OutsideDayPay(sim));

            SheetVm card = CitizenSheet.Build(ctx, son.Id);
            Assert.That(card.Subtitle, Is.EqualTo("Your son · works on your fields"));
            Assert.That(Row(card, "Lives in").Value, Is.EqualTo("Your home · lives with you and 2 others"));
            Assert.That(Row(card, "Work"), Is.Null, "his work is its own section");
            int work = card.Lines.FindIndex(l => l.IsHeader && l.Label == "His work");
            Assert.That(work, Is.GreaterThan(0));
            LineVm fields = card.Lines[work + 1], outside = card.Lines[work + 2];
            Assert.That((fields.Label, fields.Value, fields.WhyKey, fields.Action.Label, fields.Action.Enabled), Is.EqualTo(("Our fields", "8 h a day on your fields · no wage: he eats at home", "familyFields", "Chosen", false)));
            Assert.That((outside.Label, outside.Value, outside.WhyKey, outside.Action.Label), Is.EqualTo(("Work outside", "Day labour nearby: about " + pay + " coins a day on average, into your wallet", "familyOutside", "Choose")));
            int fam = card.Lines.FindIndex(l => l.IsHeader && l.Label == "Family");
            Assert.That((card.Lines[fam + 1].Label, card.Lines[fam + 1].Value, card.Lines[fam + 1].Icon), Is.EqualTo(("Ravi (you)", "Father", "portrait_founder")), "you at the head, no age");
            Assert.That(card.Lines.Skip(fam + 2).Select(l => l.Label), Does.Contain("Sita").And.Contain("Meera"));
            Assert.That(WhyView.Build(ctx, "familyFields", son.Id).Value, Is.EqualTo(ctx.Strings.Get("unit.h", "n", ctx.Fmt.Decimal1(sim.Config.Game.Family.GrownHours * Sim.Core.Farm.FounderRules.Nutrition(sim)))));
            Assert.That(WhyView.Build(ctx, "familyOutside", son.Id).Value, Is.EqualTo(ctx.Fmt.Coins(HouseholdRules.OutsideDayPay(sim))));

            Assert.That(sim.Execute(outside.Action.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            card = CitizenSheet.Build(ctx, son.Id);
            Assert.That(card.Subtitle, Is.EqualTo("Your son · works outside"));
            Assert.That(Row(FounderSheet.Build(ctx), "Arjun, 19").Value, Is.EqualTo("Works outside · about " + pay + " coins a day"));

            card = CitizenSheet.Build(ctx, wife.Id);
            Assert.That(card.Subtitle, Is.EqualTo("Your wife · works on your fields"));
            work = card.Lines.FindIndex(l => l.IsHeader && l.Label == "Her work");
            Assert.That(card.Lines.Skip(work + 1).Take(2).Select(l => (l.Label, l.Value, l.Action.Label)), Is.EqualTo(new[]
                { ("Our fields", "4 h a day on your fields", "Chosen"), ("At home", "Keeps the home: no hours on the fields", "Choose") }));
            fam = card.Lines.FindIndex(l => l.IsHeader && l.Label == "Family");
            Assert.That((card.Lines[fam + 1].Label, card.Lines[fam + 1].Value), Is.EqualTo(("Ravi (you)", "Husband")));

            card = CitizenSheet.Build(ctx, girl.Id);
            Assert.That(card.Subtitle, Is.EqualTo("Your daughter · at home").Or.EqualTo("Your daughter · at school"));
            Assert.That(card.Lines.Any(l => l.IsHeader && (l.Label == "Her work" || l.Label == "His work")), Is.False, "children never work");
        }

        // AC-8 on screen (Preview 48 pictures 6 and 7): a son's match card with no box, the cost and the living costs after; locked "No room at
        // home" with the next home's room when full; a daughter's says where she will live and is never locked for room; Hold sends AnswerMatch.
        [Test]
        public void ChildMatch()
        {
            Simulation sim = Hamlet();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Execute(new Marry(sim.State.Clock.SimTime, "Sita")).Accepted, Is.True);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 100_000_00), new Posting(Account.Sales, -100_000_00));
            Citizen son = Grown(sim, false, 24, "Arjun");
            long season = CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime);
            son.Match = season;
            Assert.That(FamilyRules.PendingMatch(sim), Is.SameAs(son));
            int plan = sim.State.Farm.Founder.DietPlan;
            string village = FamilyCard.VillageName(ctx, FamilyRules.MatchVillageOf(sim, son)), cost = ctx.Fmt.Amount(FamilyRules.WeddingCost(sim));

            NameCardVm card = Sim.View.Views.NamingCard.ChildMatch(ctx, son);
            Assert.That((card.Title, card.Fields.Count, card.SubmitLabel, card.CancelLabel), Is.EqualTo(("A match for Arjun", 0, "Hold the wedding", "Not yet")));
            Assert.That(card.Text, Is.EqualTo("Arjun (24) has a match from " + village + ". Her family farms there; Dadi says she is careful and kind."));
            Assert.That(card.Hint, Is.EqualTo("A wedding costs " + cost + ". She will live with you: your living costs rise to " + ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, plan, 250))
                + " a season, and she can work 8 hours a day on your fields."));
            Assert.That((card.SubmitDetail, card.CanSubmit), Is.EqualTo(("Pay " + cost, true)));
            Assert.That(Sim.View.Views.NamingCard.Command(card, sim.State.Clock.SimTime), Is.TypeOf<AnswerMatch>());
            Assert.That(FamilyCard.MatchNews(ctx, new Sim.Core.Events.MatchOffered(0, son.Id, FamilyRules.MatchVillageOf(sim, son))), Is.EqualTo("Arjun has a match from " + village));

            Citizen girl = Grown(sim, true, 3, "Meera");
            Assert.That(FamilyRules.HasRoom(sim), Is.False, "the hut holds 4");
            card = Sim.View.Views.NamingCard.ChildMatch(ctx, son);
            Assert.That(card.Hint, Is.EqualTo("A wedding costs " + cost + ". She will live with you, but your home is full: 4 of 4. A khaprail house has room for 6"));
            Assert.That((card.SubmitDetail, card.CanSubmit), Is.EqualTo(("No room at home", false)));

            Citizen daughter = Grown(sim, true, 23, "Asha");
            daughter.Match = season;
            card = Sim.View.Views.NamingCard.ChildMatch(ctx, daughter);
            string dv = FamilyCard.VillageName(ctx, FamilyRules.MatchVillageOf(sim, daughter));
            Assert.That(card.Text, Is.EqualTo("Asha (23) has a match from " + dv + ". His family farms there; Dadi says he is steady and kind. She will move to " + dv + "."));
            Assert.That(card.Hint, Is.EqualTo("A wedding costs " + cost + ". She will live in " + dv + ": your living costs fall to " + ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, plan, FamilyRules.ScalePct(sim) - 50)) + " a season."));
            Assert.That(card.CanSubmit, Is.True, "a daughter moves out: never locked for room");
        }

        // AC-12 (US-295): *You and your family* shows the Family section: the household's tree with you and your wife at the top and your
        // children below, each member's row opening their card, the wish with its *Why?*, the living costs with theirs; and the Chronicle
        // keeps the family's moments (the wedding once, every birth, a child's wedding) by the names you gave.
        [Test]
        public void Section()
        {
            Simulation sim = Hamlet((f, j) => f == "founder.json" ? j.Replace("\"birthChance\": 0.35", "\"birthChance\": 1") : j);
            ViewContext ctx = ViewKit2.Context(sim);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 100_000_00), new Posting(Account.Sales, -100_000_00));
            Assert.That(sim.Execute(new Marry(sim.State.Clock.SimTime, "Sita")).Accepted, Is.True);
            Citizen wife = FamilyRules.Wife(sim);
            string bride = FamilyCard.VillageName(ctx, (int)sim.State.Chronicle.Entries.Single(e => e.Kind == Sim.Core.Definitions.ChronicleKind.FounderWedding).A);
            Assert.That(ChronicleWords.Line(ctx, sim.State.Chronicle.Entries.Last(e => e.Kind == Sim.Core.Definitions.ChronicleKind.FounderWedding)), Is.EqualTo("You married Sita of " + bride + "."));

            long S = sim.Clock.SecondsPerSeason, season = sim.State.Clock.SimTime / S;
            sim.AdvanceTo((season + 1) * S + 60);
            Citizen baby = FamilyRules.Unnamed(sim);
            Assert.That(sim.Execute(new NameChild(sim.State.Clock.SimTime, baby.Id, "Arjun")).Accepted, Is.True);
            var birth = sim.State.Chronicle.Entries.Single(e => e.Kind == Sim.Core.Definitions.ChronicleKind.FamilyBirth);
            Assert.That(ChronicleWords.Line(ctx, birth), Is.EqualTo((baby.Female ? "Your daughter" : "Your son") + " Arjun was born."));
            Assert.That(sim.State.Chronicle.Entries.Any(e => e.Kind == Sim.Core.Definitions.ChronicleKind.FirstChild), Is.False, "the town's first child is a settler's");
            Citizen asha = Grown(sim, true, 23, "Asha");

            SheetVm sheet = FounderSheet.Build(ctx);
            int h = sheet.Lines.FindIndex(l => l.IsHeader && l.Label == "Your family");
            FamilyTreeVm tree = sheet.Lines[h + 1].Tree;
            Assert.That(tree, Is.Not.Null, "the tree first");
            Assert.That(tree.Generations[0].Select(p => (p.Text, p.Icon, p.CitizenId, p.SpouseOfPrevious)), Is.EqualTo(new[]
                { ("Ravi (you)", "portrait_founder", Citizen.FounderId, false), (TownWords.NameAgeFrom(ctx, wife), "portrait_wife", wife.Id, true) }), "you and your wife at the top");
            Assert.That(tree.Generations[1].Select(p => p.CitizenId), Is.EquivalentTo(new[] { baby.Id, asha.Id }), "your children below");
            Assert.That(tree.Generations.Count, Is.EqualTo(2));
            foreach (Citizen c in FamilyRules.Members(sim))
            {
                LineVm row = sheet.Lines.Single(l => l.Opens.HasValue && l.Opens.Value.Kind == "Citizen" && l.Opens.Value.Id == c.Id);
                Assert.That((row.Icon, row.Action.Label), Is.EqualTo((TownWords.Portrait(ctx, c), "See")));
                Assert.That(CitizenSheet.Build(ctx, c.Id).Subtitle, Does.StartWith(FamilyCard.Relation(ctx, c)), "their card");
            }
            foreach (LineVm l in sheet.Lines.Skip(h).Where(l => l.WhyKey != null).TakeWhile(l => l.Label != "Today"))
                Assert.That(WhyView.Build(ctx, l.WhyKey, l.WhyId).Value, Is.Not.Empty, l.Label + "'s Why?");
            Assert.That((Row(sheet, "We'd like a child").WhyKey, Row(sheet, "Living costs").WhyKey), Is.EqualTo(("familyChild", "diet")));
            // Care's Why? names each member on the fields (Sprint 37 review): Sita (nursing) and Asha, the rows adding up to the supply.
            WhyVm care = WhyView.Build(ctx, "care", 0);
            Fixed n = FounderRules.Nutrition(sim);
            Assert.That(care.Rows.Single(r => r.Label == "Sita gives").Value, Is.EqualTo(ctx.Strings.Get("why.hoursADay", "n", ctx.Fmt.Decimal1(sim.Config.Game.Family.NursingHours * n))));
            Assert.That(care.Rows.Single(r => r.Label == "Asha gives").Value, Is.EqualTo(ctx.Strings.Get("why.hoursADay", "n", ctx.Fmt.Decimal1(sim.Config.Game.Family.GrownHours * asha.Health * n))));
            Assert.That((FamilyRules.MemberHours(sim, wife) + FamilyRules.MemberHours(sim, asha) + FamilyRules.MemberHours(sim, baby)) * n, Is.EqualTo(FamilyRules.Hours(sim)), "each member's row makes up the family's hours");

            asha.Match = CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime);
            int village = FamilyRules.MatchVillageOf(sim, asha);
            Assert.That(sim.Execute(new AnswerMatch(sim.State.Clock.SimTime, asha.Id, true)).Accepted, Is.True);
            var wed = sim.State.Chronicle.Entries.Single(e => e.Kind == Sim.Core.Definitions.ChronicleKind.FamilyWedding);
            string line = "Asha married into a family in " + FamilyCard.VillageName(ctx, village) + ".";
            Assert.That(ChronicleWords.Line(ctx, wed), Is.EqualTo(line), "by the name you gave");
            Assert.That(FamilyCard.WeddingNews(ctx, asha.Id, village, asha.Name), Is.EqualTo(line.TrimEnd('.')).Or.EqualTo(line), "the away card's line");
        }
    }
}
