using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The people views (ADR 0039 §7–§9, spec 006 AC-21, AC-22).</summary>
    public class PeopleViewTests
    {
        private const long Hour = 3600, Day = 86400;

        // Spec 020 AC-24: a hand's order sheet lists this season's crops and an Other seasons row, under "Let him choose"; choosing
        // Winter wheat there in Spring sets the same order as before (ADR 0048: his best in-season pick till Winter).
        [Test]
        public void Order_OtherSeasons()
        {
            Simulation sim = Rich();
            Hand h = Hire(sim);
            Assert.That(Sim.Core.Time.Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock), Is.EqualTo(Sim.Core.Time.Season.Spring), "hired in the first Spring");
            ViewContext ctx = ViewKit2.Context(sim);
            SowSheetVm crops = OrderSheet.Crops(ctx, 85, "+compost");
            Assert.That(crops.Rows.Select(r => r.CropId), Is.EqualTo(new[] { "methi", "radish", "okra", "maize", "potato" }));
            Assert.That(crops.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Let " + PeopleWords.First(ctx, h.Name) + " choose", "Other seasons" }));
            LineVm other = crops.Lines[1];
            Assert.That(other.Value, Is.EqualTo("Set a crop for its season; till then " + PeopleWords.First(ctx, h.Name) + " sows the best crop in season"));
            Assert.That(other.Action.Opens.Value.Arg, Is.EqualTo("+compost"), "the list keeps the fertiliser chosen");

            SheetVm list = OrderSheet.Other(ctx, 85, other.Action.Opens.Value.Arg);
            Assert.That(list.Title, Is.EqualTo(PeopleWords.First(ctx, h.Name) + ": other seasons"));
            // Soonest season first (Summer, then Winter), quickest first within it; fodder only with cattle.
            Assert.That(list.Lines.Select(l => l.Icon), Is.EqualTo(new[] { "amaranth", "lentils", "rice", "peas", "wheat", "mustard" }));
            Assert.That(list.Lines.Single(l => l.Icon == "wheat").Value, Is.EqualTo("Winter · 6 h"));
            Assert.That(list.Lines.Single(l => l.Icon == "lentils").Value, Is.EqualTo("Summer and Winter · 8 h"));
            foreach (LineVm l in list.Lines) WhyTests.AssertWords("other " + l.Icon, WhyView.Build(ctx, l.WhyKey, l.WhyId));

            // Choose Winter wheat: the same order steps, and the same order, as choosing it on the old sheet.
            ActionVm wheat = list.Lines.Single(l => l.Icon == "wheat").Action;
            Assert.That(wheat.Opens.Value.Kind + " " + wheat.Opens.Value.Arg, Is.EqualTo("Order wheat+compost"));
            ActionVm set = OrderSheet.Build(ctx, OrderTargetKind.Field, 85, wheat.Opens.Value.Arg + "|every").Lines.Single(l => l.Action?.Id == "set:trader").Action;
            Assert.That(sim.Execute(set.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            StandingOrder kept = sim.State.People.OrderFor(OrderTargetKind.Field, 85);
            Assert.That(sim.Config.Game.Farm.Crops[kept.Crop].Id + " " + sim.Config.Game.Farm.Fertilisers[kept.Fertiliser].Id + " " + kept.Once, Is.EqualTo("wheat compost False"));
            Assert.That(PeopleWords.Order(ctx, kept), Does.StartWith("Keep Wheat with compost"));
        }

        internal static Simulation Rich(ulong seed = 42)
        {
            return ViewKit.NewGame(seed: seed, edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
        }

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name); }

        /// <summary>On to 10:00 if it's outside the map's working day (ADR 0083 §5: people are home at night).</summary>
        private static void Daytime(Simulation sim)
        {
            long t = sim.State.Clock.SimTime;
            if (!MapView.WorkingHours(t % Day)) sim.AdvanceTo(t / Day * Day + (t % Day >= 19 * Hour ? Day : 0) + 10 * Hour);
        }

        /// <summary>A hut on field 18, then a hand (the first applicant who accepts).</summary>
        internal static Hand Hire(Simulation sim)
        {
            Ok(sim, new BuildHandHut(sim.State.Clock.SimTime, 119));
            for (int i = 0; i < 24 * 10; i++)
            {
                sim.AdvanceTo(sim.State.Clock.SimTime + Hour);
                if (sim.State.People.Applicants.Count == 0) continue;
                Ok(sim, new OfferContract(sim.State.Clock.SimTime, sim.State.People.Applicants[0].Id));
                if (sim.State.People.Hands.Count > 0) return sim.State.People.Hands[0];
            }
            Assert.Fail("nobody accepted");
            return null;
        }

        private static IEnumerable<string> Texts(SheetVm s)
        {
            yield return s.Title;
            yield return s.Subtitle;
            foreach (LineVm l in s.Lines)
            {
                yield return l.Label;
                yield return l.Value;
                if (l.Action != null) { yield return l.Action.Label; yield return l.Action.Detail; yield return l.Action.DisabledReason; }
            }
            foreach (ActionVm a in s.Actions) { yield return a.Label; yield return a.Detail; yield return a.DisabledReason; }
        }

        /// <summary>Words, not raw factors: no decimal numbers like 7.6 or 0.85 anywhere a player reads.</summary>
        private static void AssertWords(SheetVm s)
        {
            foreach (string t in Texts(s).Where(x => x != null))
                Assert.That(System.Text.RegularExpressions.Regex.IsMatch(t, @"\d\.\d"), Is.False, "a raw factor in: " + t);
        }

        // Spec 006 AC-22.
        [Test]
        public void Words()
        {
            Simulation sim = Rich();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(PeopleWords.Stars(ctx, 39, 69), Is.EqualTo(new StarsVm(2, 1)));
            Assert.That(PeopleWords.Stars(ctx, 54, 54), Is.EqualTo(new StarsVm(3, 0)));
            Assert.That(PeopleWords.Stars(ctx, 100, 100), Is.EqualTo(new StarsVm(5, 0)));
            Assert.That(PeopleWords.Band(ctx, 34), Is.EqualTo("Beginner"));
            Assert.That(PeopleWords.Band(ctx, 35), Is.EqualTo("Capable"));
            Assert.That(PeopleWords.Band(ctx, 55), Is.EqualTo("Skilled"));
            Assert.That(PeopleWords.Band(ctx, 75), Is.EqualTo("Expert"));
            Assert.That(PeopleWords.Range(ctx, 39, 69), Is.EqualTo("Capable to Skilled"));
            Assert.That(PeopleWords.Tends(ctx, Fixed.Parse("7.6")), Is.EqualTo("Tends about 2½ acres"));
            Assert.That(PeopleWords.Tends(ctx, Fixed.Parse("6.0")), Is.EqualTo("Tends about 2 acres"));

            Hand h = Hire(sim);
            ctx = ViewKit2.Context(sim);
            SheetVm hand = HandSheet.Build(ctx, h.Id);
            Assert.That(hand.Lines.Single(l => l.Label == "Skill").Stars, Is.Not.Null);
            AssertWords(hand);
            AssertWords(PeopleSheet.Build(ctx));
        }

        // Spec 015 §7 (US-113): a worker's output in words and stars with its Why?; a hand's long days; Send on a course; the same
        // output row on a business's card.
        [Test]
        public void WorkerCard()
        {
            Simulation sim = Rich();
            Hand h = Hire(sim);
            h.Trait1 = h.Trait2 = sim.Config.Game.People.IndexOfTrait("steady");
            h.Skill = Fixed.FromInt(50);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm card = HandSheet.Build(ctx, h.Id);
            LineVm output = card.Lines.Single(l => l.Label == "Output");
            Assert.That((output.Value, output.Stars), Is.EqualTo(("Works well", (StarsVm?)new StarsVm(4, 0))), "a typical, fairly paid hand");
            Assert.That((output.Action.Label, output.Action.Detail, output.Action.Enabled), Is.EqualTo(("Send on a course", "6,000 coins · +10 skill · 1 day away", true)));
            WhyVm why = WhyView.Build(ctx, output.WhyKey, output.WhyId);
            Assert.That(why.Title, Is.EqualTo(PeopleWords.Name(ctx, h.Name) + "'s output"));
            Assert.That(why.Rows.Select(r => r.Label), Is.SupersetOf(new[] { "Skill (Capable) and traits", "Fair pay", "Motivation, all told", "Tiredness", "Against a typical worker" }));
            Assert.That(why.Rows.Single(r => r.Label == "Against a typical worker").Value, Is.EqualTo("no change"));

            LineVm longDays = card.Lines.Single(l => l.Label == "Long days");
            Assert.That((longDays.Value, longDays.Action.Label), Is.EqualTo(("8 hours a day", "Start")));
            Ok(sim, longDays.Action.Create(sim.State.Clock.SimTime));
            ctx = ViewKit2.Context(sim);
            longDays = HandSheet.Build(ctx, h.Id).Lines.Single(l => l.Label == "Long days");
            Assert.That(longDays.Value, Does.StartWith("10 hours a day · ").And.EndWith(" a day extra"));
            Assert.That(longDays.Action.Label, Is.EqualTo("Stop"));
            Assert.That(WhyView.Build(ctx, longDays.WhyKey, longDays.WhyId).Rows[0].Label, Does.Contain("time and a half"));

            Ok(sim, new SendOnCourse(sim.State.Clock.SimTime, 0, h.Id));
            output = HandSheet.Build(ViewKit2.Context(sim), h.Id).Lines.Single(l => l.Label == "Output");
            Assert.That(output.Value, Is.EqualTo("Away on a course · back in 1 d"));
            Assert.That(output.Action.Enabled, Is.False, "already away");
            Assert.That(HandSheet.Build(ViewKit2.Context(sim), h.Id).Lines.Single(l => l.Label == "Long days").Value, Does.StartWith("On, paused"));
            Assert.That(HandSheet.Build(ViewKit2.Context(sim), h.Id).Lines.Single(l => l.Label == "Work").Value, Is.EqualTo("Away on a course"));

            Simulation mill = Situations.Mill();
            var b = mill.State.Businesses.Businesses.Last();
            SheetVm business = BusinessSheet.Build(ViewKit2.Context(mill), b.Id);
            Assert.That(business.Lines.Single(l => l.Label == "Output").WhyKey, Is.EqualTo("staffOutputAt"));
        }

        // Spec 015 §7 (US-114): an HR event as a card, an alert and a sheet with its two choices; reputation on the People sheet.
        [Test]
        public void HrEventCard()
        {
            Simulation sim = Rich();
            Hand h = Hire(sim);
            h.Skill = h.Skill + Fixed.FromInt(20);
            PeopleState p = sim.State.People;
            var e = new HrEvent { Id = p.NextHrEventId++, Kind = HrEventKind.RaiseRequest, Place = 0, WorkerId = h.Id, At = sim.State.Clock.SimTime, Amount = HrRules.Asked(sim, h) };
            p.HrEvents.Add(e);
            ViewContext ctx = ViewKit2.Context(sim);
            string name = PeopleWords.Name(ctx, h.Name);
            CardVm card = HrEventSheet.Card(ctx, e.Id);
            Assert.That(card.Title, Is.EqualTo(name + " (farm hand) asks for a raise"));
            Assert.That(card.Text, Does.StartWith(PeopleWords.First(ctx, h.Name) + " asks for " + ctx.Fmt.Coins(e.Amount) + " a season; you pay " + ctx.Fmt.Coins(h.Wage) + ". Their skill has grown"));
            Assert.That(card.Text, Does.EndWith("Saying yes costs " + ctx.Fmt.Coins(HrRules.CostNow(sim, e)) + " now, from your cash."));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "Pay " + ctx.Fmt.Coins(e.Amount) + " from now", "Not now" }));
            AlertVm alert = Alerts.Build(ctx).Single(x => x.Text == card.Title);
            Assert.That((alert.Level, alert.Action.Label, alert.Action.Opens.Value.Kind), Is.EqualTo((AlertLevel.Decision, "Answer", "HrEvent")));
            SheetVm sheet = HrEventSheet.Build(ctx, e.Id);
            Assert.That(sheet.Actions.Select(x => x.Label), Is.EqualTo(card.Buttons.Select(b => b.Label)));
            Assert.That(sheet.Actions[0].Detail, Is.EqualTo(ctx.Fmt.Coins(HrRules.CostNow(sim, e)) + " now"));

            LineVm rep = PeopleSheet.Build(ctx).Lines.Single(l => l.Label == "Your name as an employer");
            Assert.That(rep.Value, Is.EqualTo("Fair (50)"));
            Assert.That(WhyView.Build(ctx, rep.WhyKey, rep.WhyId).Rows.Count, Is.GreaterThanOrEqualTo(3));

            Ok(sim, sheet.Actions[0].Create(sim.State.Clock.SimTime));
            Assert.That(p.HrEvents, Is.Empty);
            Assert.That(h.Wage, Is.EqualTo(e.Amount));
            Assert.That(HrEventSheet.Card(ViewKit2.Context(sim), e.Id), Is.Null, "answered");
        }

        [Test]
        public void PeopleSheet_ThroughHiring()
        {
            Simulation sim = Rich();
            SheetVm s = PeopleSheet.Build(ViewKit2.Context(sim));
            Assert.That(PeopleSheet.Hire(ViewKit2.Context(sim)).Lines.Count(l => l.Action != null && l.Action.Id.StartsWith("hire:")), Is.EqualTo(0), "nothing growing to hire for (ADR 0049)");
            // US-215: the Store's layout, picture buttons for hiring, a hut and sending word.
            List<ActionVm> buttons = s.Lines.Single(l => l.Buttons != null).Buttons;
            Assert.That(buttons.Select(b => b.Id), Is.EqualTo(new[] { "hire", "buildHut", "word" }));
            Assert.That(buttons.Select(b => b.Opens.Value.Kind), Is.EqualTo(new[] { "Hire", "HutPlacement", HiringBoard.ListKind }));
            Assert.That(buttons.All(b => b.Icon != null && b.Detail != null), Is.True);
            Assert.That(HiringBoard.Build(ViewKit2.Context(sim), 0).Lines.Any(l => l.Action?.Id == "postMarket:0"), Is.True, "the board: a hand's post");

            // Hut placement: the six inherited acres, the yard is not among them.
            List<HutPlaceVm> places = HutPlacement.Places(ViewKit2.Context(sim));
            Assert.That(places.Select(p => p.TileId), Is.EquivalentTo(new[] { 119 }), "the labour quarters (ADR 0040)");
            Assert.That(places.All(p => p.Allowed), Is.True);
            Assert.That(HutPlacement.ReasonFor(ViewKit2.Context(sim), 87), Is.EqualTo("A hand's hut goes in the labour quarters beside your yard."));
            Assert.That(HutPlacement.ReasonFor(ViewKit2.Context(sim), 84), Is.EqualTo("A hand's hut goes in the labour quarters beside your yard."));

            Hand h = Hire(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(HutPlacement.Places(ctx).Single(p => p.TileId == 119).Allowed, Is.True, "room for a second hut");
            s = PeopleSheet.Build(ctx);
            Assert.That(s.Lines.Single(l => l.Action?.Id == "hand:" + h.Id).Icon, Does.StartWith("person_hand_"));
            Assert.That(s.Lines.Single(l => l.Action?.Id == "hand:" + h.Id).Note, Is.Not.Null, "the hand's orders");
            Assert.That(s.Lines.Any(l => l.Icon == "hand_hut" && l.Action?.Id?.StartsWith("hut:") == true), Is.True, "the hut he lives in");
            Assert.That(FieldSheets.ForTile(ctx, 119).Lines.Any(l => l.Label.StartsWith("Hut place")), Is.True);

            // A field sheet offers the order; the order sheet steps crop, then sell rule.
            LineVm give = FieldSheets.ForTile(ctx, 85).Lines.Single(l => l.Action?.Id == "order");
            Assert.That(give.Action.Opens.Value.Kind, Is.EqualTo("Order"));
            // ADR 0059 §3: the crop step is the player's sow sheet, with the fertiliser choice and every figure, and Choose.
            Assert.That(OrderSheet.IsCropStep(OrderTargetKind.Field, null), Is.True);
            SowSheetVm crops = OrderSheet.Crops(ctx, 85, null);
            int seasonNow = (int)Sim.Core.Time.Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock);
            Assert.That(crops.Rows.Count, Is.EqualTo(sim.Config.Game.Farm.Crops.Count(c => !c.Fodder && c.SowSeasons[seasonNow])),
                "this season's crops (fodder has its own card, US-205; other seasons behind their row, spec 020 G22)");
            Assert.That(crops.Fertilisers.Select(f => f.Name), Is.EqualTo(new[] { "Normal", "Compost", "Chemical" }));
            Assert.That(crops.Lines[0].Action.Opens.Value.Arg, Is.EqualTo(OrderSpec.HandChooses + "+none"), "the hand's choice first");
            Assert.That(crops.Lines[1].Action.Opens.Value.Kind, Is.EqualTo(OrderSheet.OtherSheet), "then Other seasons");
            Assert.That(crops.Rows.All(r => r.Sow.Label == "Choose" && r.Sow.Opens.HasValue), Is.True);
            SowSheetVm compost = OrderSheet.Crops(ctx, 85, "+compost");
            Assert.That(OrderSheet.IsCropStep(OrderTargetKind.Field, "+compost"), Is.True);
            Assert.That(compost.Fertilisers.Single(f => f.Selected).Id, Is.EqualTo("compost"));
            SowSheetVm own = SowSheet.Build(ctx, 85, "compost");
            Assert.That(compost.Rows.Select(r => r.HarvestText + r.SpendText + r.GetText + r.ProfitText + r.InputsText + r.LabourText + r.SoilText),
                Is.EqualTo(own.Rows.Select(r => r.HarvestText + r.SpendText + r.GetText + r.ProfitText + r.InputsText + r.LabourText + r.SoilText)), "the same figures as sowing yourself");
            Assert.That(compost.Rows.Single(r => r.CropId == "radish").Sow.Opens.Value.Arg, Is.EqualTo("radish+compost"));
            SheetVm withCompost = OrderSheet.Build(ctx, OrderTargetKind.Field, 85, "radish+compost|once");
            Assert.That(withCompost.Subtitle, Does.StartWith("Keep Radish with compost"));
            Simulation c2 = Rich();
            Hand h2 = Hire(c2);
            ViewContext ctx2 = ViewKit2.Context(c2);
            ActionVm trader = OrderSheet.Build(ctx2, OrderTargetKind.Field, 85, "radish+compost|every").Lines.Single(l => l.Action?.Id == "set:trader").Action;
            Assert.That(c2.Execute(trader.Create(c2.State.Clock.SimTime)).Accepted, Is.True);
            StandingOrder kept = c2.State.People.OrderFor(OrderTargetKind.Field, 85);
            Assert.That(c2.Config.Game.Farm.Fertilisers[kept.Fertiliser].Id, Is.EqualTo("compost"), "the order keeps the fertiliser");
            Assert.That(PeopleWords.Order(ctx2, kept), Does.StartWith("Keep Radish with compost"));
            Assert.That(OrderSheet.Crops(ctx2, 85, null).Lines[0].Label, Is.EqualTo("The order now"));
            Assert.That(OrderSheet.Crops(ctx2, 85, null).Actions.Single().Id, Is.EqualTo("clearOrder"));
            Assert.That(OrderSheet.Crops(ctx2, 85, null).Fertilisers.Single(f => f.Selected).Id, Is.EqualTo("compost"), "a changed order starts from its fertiliser");
            Assert.That(OrderSheet.Crops(ctx2, 85, "+none").Fertilisers.Single(f => f.Selected).Id, Is.EqualTo("none"), "until another is tapped");
            SheetVm auto = OrderSheet.Build(ctx, OrderTargetKind.Field, 100, OrderSpec.HandChooses + "|every");
            Assert.That(auto.Lines.Any(l => l.Action?.Id == "set:offer"), Is.False, "no minimum price: his crop changes with the season");
            Assert.That(sim.Execute(auto.Lines.Single(l => l.Action?.Id == "set:store").Action.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(sim.State.People.OrderFor(OrderTargetKind.Field, 100).Crop, Is.EqualTo(-1));
            Assert.That(sim.State.Farm.CropOn(100), Is.Not.Null, "he sows at once");
            string pick = ctx.Strings.Get(sim.Config.Game.Farm.Crops[sim.State.Farm.CropOn(100).Def].NameKey);
            Assert.That(PeopleWords.Order(ctx, sim.State.People.OrderFor(OrderTargetKind.Field, 100)), Does.StartWith("Let ").And.Contain("(" + pick + " now)"));
            SheetVm how = OrderSheet.Build(ctx, OrderTargetKind.Field, 85, "radish");
            Assert.That(how.Lines.Select(l => l.Action?.Opens?.Arg), Is.EqualTo(new[] { "radish|once", "radish|every" }), "this season only, or every season");
            SheetVm sell = OrderSheet.Build(ctx, OrderTargetKind.Field, 85, "radish|every");
            ActionVm offer = sell.Lines.Single(l => l.Action?.Id == "set:offer").Action;
            Assert.That(offer.Enabled, Is.True);
            Assert.That(sim.Execute(offer.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(PeopleWords.Order(ViewKit2.Context(sim), sim.State.People.OrderFor(OrderTargetKind.Field, 85)), Does.StartWith("Keep Radish · Sell at the market, not below").And.EndWith("Every season"));
            SheetVm up = OrderSheet.Build(ViewKit2.Context(sim), OrderTargetKind.Field, 85, "radish|once|30");
            Assert.That(up.Lines.Single(l => l.Action?.Id == "min:up").Action.Opens.Value.Arg, Is.EqualTo("radish|once|31"));
            AssertWords(HandSheet.Build(ViewKit2.Context(sim), h.Id));
        }

        // ADR 0039 §6: sowing another crop on an ordered field asks whether to change the order.
        [Test]
        public void SowOnOrderedField_AsksToChangeTheOrder()
        {
            Simulation sim = Rich();
            Hand h = Hire(sim);
            // The order sows at once (ADR 0049); clearing the field leaves it empty with its order until the next hour.
            Ok(sim, new SetStandingOrder(sim.State.Clock.SimTime, h.Id, OrderSpec.KeepCrop(85, "radish", SeedSource.Certified, "none", SellRule.Store)));
            Ok(sim, new ClearField(sim.State.Clock.SimTime, 85));
            Assert.That(sim.State.Farm.CropOn(85), Is.Null);
            SowSheetVm sow = SowSheet.Build(ViewKit2.Context(sim), 85);
            Assert.That(sow.Rows.Single(r => r.CropId == "radish").Sow.Confirm, Is.Null, "same crop: no question");
            CropRowVm potato = sow.Rows.Single(r => r.CropId == "potato");
            Assert.That(potato.Sow.Confirm.Question, Does.Contain("Potato"));
            long t = sim.State.Clock.SimTime;
            foreach (Command c in potato.Sow.Confirm.Yes(t)) Ok(sim, c);
            Assert.That(sim.Config.Game.Farm.Crops[sim.State.People.OrderFor(OrderTargetKind.Field, 85).Crop].Id, Is.EqualTo("potato"));
            Assert.That(sim.State.Farm.CropOn(85), Is.Not.Null);
        }

        // Spec 006 AC-21.
        [Test]
        public void AwayCard_People()
        {
            Simulation sim = Rich();
            Hand h = Hire(sim);
            long t = sim.State.Clock.SimTime;
            Ok(sim, new SetStandingOrder(t, h.Id, OrderSpec.KeepCrop(85, "radish", SeedSource.Certified, "none", SellRule.Trader)));
            Ok(sim, new SetStandingOrder(t, h.Id, OrderSpec.KeepCrop(86, "wheat", SeedSource.Certified, "none", SellRule.Store)));
            Ok(sim, new AdvanceTo(t + 30 * Hour, AdvanceMode.Away));
            IReadOnlyList<SimEvent> events = sim.LastAwayReport;
            AwayVm card = AwayView.People(ViewKit2.Context(sim), events);
            Assert.That(card, Is.Not.Null);
            var done = events.OfType<OrderExecuted>().ToList();
            Assert.That(card.OrderSales, Is.EqualTo(done.Where(e => e.Action != OrderAction.Sowed).Sum(e => e.Amount)));
            Assert.That(card.OrderInputs, Is.EqualTo(-done.Where(e => e.Action == OrderAction.Sowed).Sum(e => e.Amount)));
            Assert.That(card.OrderSales, Is.GreaterThan(0));
            Assert.That(card.Lines.Count, Is.LessThanOrEqualTo(8));
            Assert.That(card.Lines.Any(l => l.Value.StartsWith("Brought in")), Is.True);
            Assert.That(card.Subtitle, Is.EqualTo("30 h away").Or.EqualTo("1 d 6 h away"));
        }

        // ADR 0040: people move between the fields with work for them, and go home when there's none.
        [Test]
        public void Map_Patrols_And_Homes()
        {
            Simulation sim = Rich();
            Hand h = Hire(sim);
            Daytime(sim);
            long t = sim.State.Clock.SimTime;
            Ok(sim, new Sow(t, 85, "radish", SeedSource.Certified, "none"));
            Ok(sim, new Sow(t, 86, "radish", SeedSource.Certified, "none"));
            PersonVm idle = MapView.Build(ViewKit2.Context(sim)).People.Single(p => p.Kind == PersonKind.Hand);
            Assert.That(idle.Patrol, Is.EqualTo(new[] { 85, 86 }), "no orders: his hours still tend the growing fields (ADR 0048 §2)");
            Assert.That(idle.HomeTile, Is.EqualTo(119));
            Assert.That(idle.HomeHut, Is.EqualTo(h.HutId));
            Ok(sim, new SetStandingOrder(t, h.Id, OrderSpec.KeepCrop(85, "radish", SeedSource.Certified, "none", SellRule.Store)));
            Ok(sim, new SetStandingOrder(t, h.Id, OrderSpec.KeepCrop(86, "radish", SeedSource.Certified, "none", SellRule.Store)));
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.People.Single(p => p.Kind == PersonKind.Hand).Patrol, Is.EquivalentTo(new[] { 85, 86 }));
            Assert.That(map.People.Single(p => p.Kind == PersonKind.Founder).Patrol, Is.Empty, "the founder keeps off the hand's fields (owner, 2026-10-19)");
            Ok(sim, new Sow(t, 100, "radish", SeedSource.Certified, "none"));
            map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.People.Single(p => p.Kind == PersonKind.Founder).Patrol, Is.EqualTo(new[] { 100 }), "and works the field nobody else has");
            Assert.That(map.People.Single(p => p.Kind == PersonKind.Hand).Patrol, Is.EqualTo(new[] { 85, 86, 100 }), "his own fields first, then the rest");

            // Nothing growing and no orders: home.
            foreach (int tile in new[] { 85, 86 }) Ok(sim, new ClearStandingOrder(t, h.Id, OrderTargetKind.Field, tile));
            foreach (int tile in new[] { 85, 86, 100 }) Ok(sim, new ClearField(t, tile));
            Assert.That(MapView.Build(ViewKit2.Context(sim)).People.Single(p => p.Kind == PersonKind.Hand).Patrol, Is.Empty);
        }

        // Spec 006 AC-25 (ADR 0049 §3): labourers are hired from People, till the crops growing now are in; never from a field.
        [Test]
        public void PeopleSheet_HiresTillCropsIn()
        {
            Simulation sim = Rich();
            Daytime(sim);
            long t = sim.State.Clock.SimTime;
            SheetVm people = PeopleSheet.Hire(ViewKit2.Context(sim));
            Assert.That(people.Lines.Any(l => l.Action?.Id?.StartsWith("hire:") == true), Is.False, "nothing growing");
            Assert.That(people.Lines.Any(l => l.Value == "Sow something first: they stay till its harvest"), Is.True);
            Ok(sim, new Sow(t, 86, "potato", SeedSource.Certified, "none"));
            Assert.That(FieldSheets.ForTile(ViewKit2.Context(sim), 86).Lines.Any(l => l.Action?.Id?.StartsWith("hire:") == true), Is.False, "not on the field");
            people = PeopleSheet.Hire(ViewKit2.Context(sim));
            List<LineVm> hires = people.Lines.Where(l => l.Action?.Id?.StartsWith("hire:") == true).ToList();
            Assert.That(hires.Count, Is.EqualTo(1), "one field you tend yourself needs nobody: one row, for the harvest (US-343)");
            Assert.That(people.Lines[0].Note, Does.StartWith("Your fields already have all the care they can use."));
            Assert.That(hires[0].Label, Is.EqualTo("1 labourer till harvest"));
            Assert.That(sim.Execute(hires[0].Action.Create(t)).Accepted, Is.True);
            Assert.That(PeopleSheet.Hire(ViewKit2.Context(sim)).Lines.Single(l => l.Label == "Working today").Value, Is.EqualTo("1, till the crops are in"));
            Assert.That(PeopleSheet.Build(ViewKit2.Context(sim)).Lines.Single(l => l.Icon == "person_labourer_m" && l.Note != null).Label, Is.EqualTo("1 from a nearby village"));
            Assert.That(MapView.Build(ViewKit2.Context(sim)).People.Single(p => p.Kind == PersonKind.Labourer).Patrol, Is.EqualTo(new[] { 86 }));
        }

        // Spec 014 §3.13 (AC-14): every needs row says what would help, or that it can't be changed yet; never a bare number.
        [Test]
        public void NeedsLevers()
        {
            Simulation sim = Rich();
            Hand h = Hire(sim);
            Household x = sim.State.Citizens.Household(sim.State.Citizens.OfHand(h.Id).HouseholdId);
            List<LineVm> rows = NeedsView.Rows(ViewKit2.Context(sim), x);
            Assert.That(rows.Count(r => r.IsHeader), Is.EqualTo(4), "the four layers");
            Assert.That(rows.Where(r => !r.IsHeader).All(r => !string.IsNullOrEmpty(r.Note)), Is.True, "every need names its lever");
            Assert.That(rows.Single(r => r.Label == "Steady work").Note, Is.EqualTo("1 of 1 adults work for you"));
            Assert.That(rows.Single(r => r.Label == "School").Note, Is.EqualTo("No school yet: build one on the school plot"), "spec 018: the school is yours to build from the Hamlet");
            x.FoodMet = Sim.Core.Maths.Fixed.Parse("0.83");
            sim.State.Citizens.OfHand(h.Id).Job = CitizenJob.Outside;
            rows = NeedsView.Rows(ViewKit2.Context(sim), x);
            Assert.That(rows.Single(r => r.Label == "Food").Note, Is.EqualTo("Their money buys 83% of the food they need: a better wage or a job here helps"));
            Assert.That(rows.Single(r => r.Label == "Food").NoteTone, Is.EqualTo(Tone.Good), "0.83 is above the 0.8 gate");
            Assert.That(rows.Single(r => r.Label == "Steady work").Note, Does.EndWith("give someone here a job (your hand)"));
            Assert.That(rows.Single(r => r.Label == "Steady work").NoteTone, Is.EqualTo(Tone.Warn));
        }

        // Spec 014 §7, §3.13 (US-210): the Town tab, the household and citizen cards, placing a house, the HUD and the away lines.
        [Test]
        public void TownScreens()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            ulong hash = sim.State.ComputeHash();

            SheetVm workers = PeopleSheet.Build(ctx), town = TownSheet.Build(ctx);
            Assert.That(workers.Tabs.Select(t => t.Label), Is.EqualTo(new[] { "Workers", "Town" }));
            Assert.That(workers.Tab, Is.EqualTo("tab:workers"));
            Assert.That(town.Tab, Is.EqualTo("tab:town"));
            Assert.That(town.Subtitle, Is.EqualTo("6 people in 2 households"), "the hand alone in his hut counts as a household (§3.13)");
            Assert.That(town.Lines.Single(l => l.Label == "Work in town").Value, Is.EqualTo("1 of 3 adults"), "the hand; Manoj and Usha work outside");
            Household family = sim.State.Citizens.Households.Single(x => x.Members.Count == 5);
            LineVm row = town.Lines.Single(l => l.Label == "The Negi family");
            Assert.That(row.Value, Does.StartWith("5 people · Family house 1 · income "));
            Assert.That(row.Opens.Value.Kind, Is.EqualTo("Household"));
            List<string> bySize = TownSheet.Build(ctx, TownSheet.BySize).Lines.Where(l => l.Opens.HasValue && l.Opens.Value.Kind == "Household").Select(l => l.Label).ToList();
            Assert.That(bySize.First(), Is.EqualTo("The Negi family"), "the biggest first");
            Assert.That(town.Lines.Single(l => l.Buttons != null).Buttons.Single().Label, Is.EqualTo("Build a family house"));

            // The household card: the small tree, members, the budget pie, rent, needs.
            SheetVm card = HouseholdSheet.Build(ctx, family.Id);
            FamilyTreeVm tree = card.Lines.First(l => l.Tree != null).Tree;
            Assert.That(tree.Generations.Select(g => g.Select(p => p.Text)), Is.EqualTo(new[]
                { new[] { "Kamala (66)" }, new[] { "Manoj (38)", "Usha (35)" }, new[] { "Asha (9)", "Ravi (12)" }.Reverse().ToArray() }));
            Assert.That(tree.Generations[1][1].SpouseOfPrevious, Is.True);
            LineVm budget = card.Lines.Single(l => l.Label == "Budget");
            Assert.That(budget.Pie.First().Label, Is.EqualTo("Food"));
            Assert.That(budget.Pie.Sum(p => p.Percent), Is.InRange(97, 103), "rounded shares");
            Assert.That(card.Lines.First(l => l.Label == "Rent").Value, Does.Match(@"^2,1\d\d coins a season · paid$"), "2,125 at today's prices: 2,500 × 0.85 for an inner acre");
            Assert.That(card.Lines.Single(l => l.Label == "Happiness").WhyKey, Is.EqualTo("household.happiness"));
            AssertWords(card);

            // The citizen card: close family with links, the departed folded.
            Citizen manoj = sim.State.Citizens.Citizens.Single(c => c.Living && PeopleWords.First(ctx, c.Name) == "Manoj");
            SheetVm me = CitizenSheet.Build(ctx, manoj.Id);
            Assert.That(me.Lines.Single(l => l.Label == "Age").Value, Is.EqualTo("38 · adult"));
            Assert.That(me.Lines.Where(l => l.Opens.HasValue && l.Opens.Value.Kind == "Citizen").Select(l => l.Value),
                Is.EqualTo(new[] { "mother, 66", "wife, 35", "son, 12", "daughter, 9" }));
            Assert.That(me.Lines.Single(l => l.Label == "1 who has passed away or moved").Opens.Value.Kind, Is.EqualTo("Departed"));
            Assert.That(CitizenSheet.Departed(ctx, manoj.Id).Lines.Single().Value, Is.EqualTo("Passed away at 74"));
            Assert.That(WhyView.Build(ctx, "citizen.age", manoj.Id).Rows[0].Label, Does.StartWith("People age a year each season"));
            AssertWords(me);

            // Placing a house: lit where it may go, refusals in words; an empty field offers it, the house acre is a homestead.
            int acre = sim.State.Land.Buildings.Single(b => HouseRules.IsHouse(sim, b)).TileId;
            List<HutPlaceVm> places = HousePlacement.Places(ctx);
            Assert.That(places.Single(p => p.TileId == acre).Allowed, Is.True, "room for a second house");
            Assert.That(places.Single(p => p.TileId == 86).Reason, Is.EqualTo("Something is growing here"));
            Assert.That(FieldSheets.ForTile(ctx, Situations.HouseTile(sim)).Actions.Select(a => a.Label), Does.Contain("Build a family house"));
            SheetVm homestead = FieldSheets.ForTile(ctx, acre);
            Assert.That(homestead.Title, Is.EqualTo("Family houses"));
            Assert.That(homestead.Actions.Select(a => a.Label), Does.Not.Contain("Sow"));
            Assert.That(homestead.Lines.First().Value, Is.EqualTo("The Negi family"));

            HudVm hud = HudView.Build(ctx);
            Assert.That(hud.HasTown && hud.Population == 6 && hud.HasHappiness, Is.True);
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash), "views never change the state");

            // A second house fills the acre: "This acre has 2 houses".
            Ok(sim, new BuildFamilyHouse(sim.State.Clock.SimTime, acre));
            Assert.That(HousePlacement.ReasonFor(ViewKit2.Context(sim), acre), Is.EqualTo("This acre has 2 houses"));

            // Away lines: the season's rent, a hand gone home, a family that left, gently and in words.
            int raju = sim.Config.Game.People.Names.ToList().FindIndex(d => d.Id == "raju");
            var events = new List<SimEvent>
            {
                new RentPaid(1, family.Id, 6_000_00), new CitizenRetired(2, 1, 1, new Sim.Core.People.PersonName(raju), 60, true),
                new HouseholdLeft(3, family.Id, 5, LeaveReason.LandTaken, manoj.Name),
            };
            List<LineVm> away = TownAway.Rows(ctx, events);
            Assert.That(away.Select(l => l.Label + ": " + l.Value), Is.EqualTo(new[]
                { "Your people: Raju (60) retired and went home", "Your people: The Negi family left: the bank took the land" }));
            Assert.That(TownAway.Rent(events, out int payers), Is.EqualTo(6_000_00));
            Assert.That(payers, Is.EqualTo(1), "a money row on the card: \"Rent from 1 family\"");
            Assert.That(card.Lines.Single(l => l.Label == "Budget").Value, Does.EndWith(budget.Pie.First().Percent + "%"), "the pie's food share as the row says");
        }

        // Spec 014 §3.9, ADR 0070: births, marriages and deaths in gentle words on the away card and the Town tab's "This season".
        [Test]
        public void Flows_InWords()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            CitizensState town = sim.State.Citizens;
            Citizen Named(string n) => town.Citizens.Single(c => PeopleWords.First(ctx, c.Name) == n);
            Citizen mohan = Named("Mohan"), manoj = Named("Manoj"), asha = Named("Asha"), kamala = Named("Kamala");
            Household family = town.Household(manoj.HouseholdId);
            int village = sim.Config.Game.Population.Villages.ToList().IndexOf("rampur");
            var events = new List<SimEvent>
            {
                new CitizenBorn(1, asha.Id, asha.Name, true, family.Id, asha.Mother),
                new CitizenMarried(2, manoj.Id, manoj.Name, false, kamala.Id, village, family.Id, family.Id),
                new CitizenMarried(3, asha.Id, asha.Name, true, 0, village, family.Id, family.Id),
                new CitizenDied(4, mohan.Id, mohan.Name, false, 74, family.Id, false),
            };
            Assert.That(TownAway.Rows(ctx, events).Select(l => l.Value), Is.EqualTo(new[]
            {
                "A baby girl, Asha, was born to the Negi family",
                "Manoj Negi married Kamala from Rampur",
                "Asha Negi married and moved to her husband's village, Rampur",
                "Mohan Negi (74), Manoj's father, passed away peacefully. His family mourns this season.",
            }));

            // The Town tab tells this season's story from the record.
            asha.Story.Add(new StoryLine(StoryKind.Born, ctx.Now, 0));
            mohan.Story.Add(new StoryLine(StoryKind.Died, ctx.Now, 0));
            SheetVm tab = TownSheet.Build(ctx);
            int at = tab.Lines.FindIndex(l => l.IsHeader && l.Label == "This season");
            Assert.That(tab.Lines.Skip(at + 1).Take(2).Select(l => l.Label), Is.EqualTo(new[]
                { "Mohan Negi (74), Manoj's father, passed away peacefully. His family mourns this season.", "A baby girl, Asha, was born to the Negi family" }));
            Assert.That(CitizenSheet.Build(ctx, asha.Id).Lines.Any(l => l.Label == "Born here"), Is.True);
        }

        // Spec 014 §3.6, §3.13 (US-110): a free house is offered to the hand living alone: the card says what changes, an alert
        // answers Yes, the away card tells who moved in, and from the next renewal the wage's Why? shows the house as part of the pay.
        [Test]
        public void HandFamily_Card()
        {
            Simulation sim = Situations.Town();
            long t = sim.State.Clock.SimTime;
            Ok(sim, new BuildFamilyHouse(t, Situations.HouseTile(sim)));
            sim.DrainEvents();
            sim.AdvanceTo(t + 49 * Hour);
            ViewContext ctx = ViewKit2.Context(sim);
            FamilyRequest ask = sim.DrainEvents().OfType<FamilyRequest>().Single();
            Citizen me = sim.State.Citizens.OfHand(ask.HandId);
            string name = PeopleWords.Name(ctx, me.Name), her = me.Female ? "her" : "his";

            CardVm card = Cards.FamilyRequest(ctx, ask.HandId);
            Assert.That(card.Title, Is.EqualTo(name + " asks to bring " + her + " family here"));
            Assert.That(card.Text, Does.StartWith("Family house 2 is free. The " + ctx.Strings.Get(sim.Config.Game.People.FamilyNames[me.Name.Family].NameKey) + " family would come from "));
            Assert.That(card.Text, Does.Contain("the wage is 2,1"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "Yes, bring them", "Not now" }));
            AlertVm alert = Alerts.Build(ctx).Single(a => a.Text == card.Title);
            Assert.That(alert.Action.Label, Is.EqualTo("Yes, bring them"));

            Ok(sim, alert.Action.Create(sim.State.Clock.SimTime));
            Assert.That(Cards.FamilyRequest(ViewKit2.Context(sim), ask.HandId), Is.Null, "answered: no card");
            List<LineVm> away = TownAway.Rows(ViewKit2.Context(sim), sim.DrainEvents().ToList());
            Assert.That(away.Single().Value, Is.EqualTo("The " + ctx.Strings.Get(sim.Config.Game.People.FamilyNames[me.Name.Family].NameKey) + " family came to live in Family house 2"));
            Assert.That(WhyView.Build(ViewKit2.Context(sim), "hand.wage", ask.HandId).Rows.Any(r => r.Label.StartsWith("The family's house becomes part of the pay at the next renewal: 2,1")), Is.True, "before the renewal");

            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason);
            WhyRowVm cut = WhyView.Build(ViewKit2.Context(sim), "hand.wage", ask.HandId).Rows.Single(r => r.Label.EndsWith("for the family house"));
            Hand h = sim.State.People.Hand(ask.HandId);
            Assert.That(cut.Value, Is.EqualTo(ViewKit2.Context(sim).Fmt.Coins(h.Wage)), "in cash");
            Assert.That(WhyView.Build(ViewKit2.Context(sim), "hand.home", ask.HandId).Rows.Any(r => r.Label.StartsWith("The family house, part of the pay")), Is.True);
        }

        // Spec 014 §3.3, §7 (US-111): a bride who married in shows her home village; a hand living alone has family in theirs.
        [Test]
        public void FamilyTree_Words()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            CitizensState town = sim.State.Citizens;
            Citizen manoj = town.Citizens.Single(c => PeopleWords.First(ctx, c.Name) == "Manoj"), usha = town.Citizen(manoj.Spouse);
            usha.Story.Add(new StoryLine(StoryKind.Married, ctx.Now, manoj.Id));
            FamilyTreeVm tree = HouseholdSheet.Build(ctx, manoj.HouseholdId).Lines.First(l => l.Tree != null).Tree;
            Assert.That(tree.Generations[1].Select(p => p.Text), Is.EqualTo(new[] { "Manoj (38)", "Usha (35, from Rampur)" }));
            Assert.That(CitizenSheet.Build(ctx, manoj.Id).Lines.Single(l => l.Label == "Usha Negi").Value, Is.EqualTo("wife, 35, from Rampur"));
            Assert.That(CitizenSheet.Build(ctx, manoj.Id).Lines.Single(l => l.Label == "Asha Negi").Value, Is.EqualTo("daughter, 9"), "born here");

            Citizen hand = town.Citizens.Single(c => c.Living && c.Job == CitizenJob.Hand);
            LineVm home = CitizenSheet.Build(ctx, hand.Id).Lines.Single(l => l.Label == "Their family lives in");
            Assert.That(home.Value, Is.EqualTo(TownWords.Village(ctx, hand)));
        }

        // ADR 0071: a family house with the bank's home loan: the Build button stays open when the loan covers the shortfall; the
        // placement offers "With a home loan"; its sheet has a row a term, each building with the loan.
        [Test]
        public void HomeLoan_Sheet()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            int tile = Situations.HouseTile(sim);
            long cost = TownSheet.HouseCost(sim), loan = HouseLoanSheet.Loan(sim, cost);
            Assert.That(loan, Is.GreaterThan(0), "the bank lends against the houses");
            Assert.That(HousePlacement.WithLoan(ctx, tile).Enabled, Is.True);
            // An empty field's sheet with cash for the down payment but not the price offers the loan, not a greyed button.
            long burn = sim.State.Ledger.Balance(Sim.Core.Finance.Account.Cash) - (cost - loan);
            sim.State.Ledger.Post(0, sim.Period, "test.burn", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.SeedsAndPlanting, burn), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -burn));
            ActionVm build = FieldSheets.ForTile(ctx, tile).Actions.Single(a => a.Id == "buildHouse" || a.Id == "houseLoan");
            Assert.That(build.Id, Is.EqualTo("houseLoan"));
            Assert.That(build.Enabled, Is.True);
            Assert.That(build.Label, Is.EqualTo("Build a family house"));
            Assert.That(build.Detail, Is.EqualTo("with a home loan: you pay " + ctx.Fmt.Coins(cost - loan) + " now"));
            SheetVm sheet = HouseLoanSheet.Build(ctx, tile);
            Assert.That(sheet.Title, Is.EqualTo("Build with a home loan"));
            LineVm row = sheet.Lines.First(l => l.Action != null);
            Assert.That(row.Action.Label, Is.EqualTo("Build here"));
            Assert.That(row.Action.Detail, Is.EqualTo(ctx.Fmt.Coins(cost - loan)), "the down payment");
            AssertWords(sheet);
            int loans = sim.State.Credit.Loans.Count;
            Ok(sim, row.Action.Create(sim.State.Clock.SimTime));
            Assert.That(sim.State.Credit.Loans.Count, Is.EqualTo(loans + 1));
            Assert.That(sim.State.Citizens.Constructions.Count, Is.EqualTo(1));
        }

        [Test]
        public void LivesAlone()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            Citizen hand = sim.State.Citizens.Citizens.Single(c => c.Living && c.Job == CitizenJob.Hand);
            Citizen manoj = sim.State.Citizens.Citizens.Single(c => c.Living && PeopleWords.First(ctx, c.Name) == "Manoj");
            string LivesIn(SheetVm s) => s.Lines.Single(l => l.Label == "Lives in").Value;

            Assert.That(LivesIn(CitizenSheet.Build(ctx, hand.Id)), Is.EqualTo("Hut 1 · alone"), "not their own name (owner, 2026-10-25)");
            Assert.That(LivesIn(HandSheet.Build(ctx, hand.HandId)), Is.EqualTo("Hut 1 · alone"));
            Assert.That(LivesIn(CitizenSheet.Build(ctx, manoj.Id)), Is.EqualTo("Family house 1 · the Negi family"));
        }

        // Spec 015 AC-11, ADR 0083 §1–3: Offer work as a hand on a townsperson's card (none for a child or an elder); the offer
        // says the house becomes part of the pay; once one hand has it, the next one's offer and card say his wage is all cash.
        [Test]
        public void OfferFromCard()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            Citizen Named(string n) => sim.State.Citizens.Citizens.Single(c => c.Living && PeopleWords.First(ctx, c.Name) == n);
            ActionVm Offer(Citizen c) => CitizenSheet.Build(ctx, c.Id).Lines.Single(l => l.Label == "Work").Action;
            Citizen manoj = Named("Manoj"), usha = Named("Usha"), ravi = Named("Ravi"), kamala = Named("Kamala");

            Assert.That((Offer(manoj).Label, Offer(manoj).Enabled), Is.EqualTo(("Offer work as a hand", true)));
            Assert.That((Offer(ravi), Offer(kamala)), Is.EqualTo(((ActionVm)null, (ActionVm)null)), "the Work line already says why (too young, retired)");

            SheetVm offer = HiringBoard.TownOffer(ctx, manoj.Id);
            LineVm asked = offer.Lines.First(l => l.Action != null && l.Action.Kind == ActionKind.Primary);
            long wage = HiringRules.OfferWage(sim, HiringRules.TownApplicant(sim, manoj, 0), OfferLevel.Asked);
            long house = Sim.Core.People.LeaseRules.TypicalRent(sim); // US-240: a typical house's market rent (2,500 × the lane's 1.00 × prices)
            Assert.That(asked.Note, Does.EndWith("From next season: " + ctx.Fmt.Coins(wage - house) + " in cash + the house (worth " + ctx.Fmt.Coins(house) + ")"));
            Ok(sim, asked.Action.Create(sim.State.Clock.SimTime));
            Assert.That(manoj.Job, Is.EqualTo(CitizenJob.Hand));
            Assert.That(HandSheet.Build(ctx, manoj.HandId).Lines.Single(l => l.Label == "Housing").Value, Does.StartWith("Family house, part of the pay from the next renewal"));

            Assert.That(HiringBoard.TownOffer(ctx, usha.Id).Lines.First(l => l.Action != null).Note, Does.EndWith("The house is already part of Manoj's pay: all of this is cash"));
            Ok(sim, new OfferTownsperson(sim.State.Clock.SimTime, usha.Id));
            Assert.That(HandSheet.Build(ctx, usha.HandId).Lines.Single(l => l.Label == "Housing").Value, Is.EqualTo("Family house, counted in Manoj's pay: this wage is all cash"));
        }

        // Editor review (2026-10-30): someone away on a course is back at the first hourly pass after it ends, so the countdown runs to
        // that hour and is never negative ("back in −1 min 33 s" was seen).
        [Test]
        public void BackIn_NeverNegative()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            long hour = (ctx.Now / 3600 + 1) * 3600;
            Assert.That(StaffView.BackIn(ctx, hour - 3600 + 60), Is.EqualTo(hour - ctx.Now), "ended this hour: back at the next pass");
            Assert.That(StaffView.BackIn(ctx, hour - 7200), Is.EqualTo(0L));
            Assert.That(StaffView.BackIn(ctx, hour + 3600), Is.EqualTo(hour + 3600 - ctx.Now));
        }

        // Spec 014 AC-17, ADR 0083 §6 and the clarity line (owner, 2026-10-30): the People sheet counts your townspeople at work and names
        // each (their house, opening their card), the neighbours on one row; out of working hours, everyone is home for the night.
        [Test]
        public void TownLabourers_Named()
        {
            Simulation sim = MapViewTests.Hired(10);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm day = PeopleSheet.Build(ctx);
            Assert.That(day.Lines.Any(l => l.IsHeader && l.Label == "3 labourers at work"), Is.True, "your townspeople counted");
            LineVm manoj = day.Lines.Single(l => l.Label == "Manoj Negi"), usha = day.Lines.Single(l => l.Label == "Usha Negi");
            Assert.That((manoj.Note, manoj.Action.Opens?.Kind), Is.EqualTo(("Family house 1", "Citizen")));
            Assert.That(usha.Value, Does.StartWith("Till "));
            Assert.That(day.Lines.Single(l => l.Label == "1 from a nearby village").Note, Is.EqualTo("They harvest ripe fields with no hand's order, then go home"));

            sim = MapViewTests.Hired(21);
            ctx = ViewKit2.Context(sim);
            Citizen m = sim.State.Citizens.Citizens.Single(c => c.Living && PeopleWords.First(ctx, c.Name) == "Manoj");
            long morning = ctx.Now / Day * Day + Day + 7 * Hour;
            string expected = m.LabourUntil > morning ? "Home for the night · back at 7:00" : "Home for the night"; // back only if still hired
            SheetVm night = PeopleSheet.Build(ctx);
            Assert.That(night.Lines.Single(l => l.Label == "Manoj Negi").Note, Is.EqualTo(expected));
            Assert.That(night.Lines.Single(l => l.Label == "1 from a nearby village").Note, Is.EqualTo(expected));
            string hand = PeopleWords.Name(ViewKit2.Context(sim), sim.State.People.Hands[0].Name);
            Assert.That(night.Lines.Single(l => l.Label == hand).Note, Does.StartWith("Home for the night · back at 7:00 · "));
        }

        [Test]
        public void Map_People_And_Construction()
        {
            Simulation sim = Rich();
            Ok(sim, new Sow(sim.State.Clock.SimTime, 86, "potato", SeedSource.Certified, "none"));
            Ok(sim, new HireLabourers(sim.State.Clock.SimTime, 2));
            Ok(sim, new BuildHandHut(sim.State.Clock.SimTime, 119));
            sim.AdvanceTo(sim.State.Clock.SimTime + 12 * Hour);
            MapVm map = MapView.Build(ViewKit2.Clear(sim));
            Assert.That(map.People.Count(p => p.Kind == PersonKind.Founder), Is.EqualTo(MapView.WorkingHours(map.SecondOfDay) ? 1 : 0), "indoors at night (spec 034 §3.4)");
            Assert.That(map.People.Count(p => p.Kind == PersonKind.Labourer), Is.EqualTo(PeopleRules.DayLabourHours(sim) > Fixed.Zero && MapView.WorkingHours(map.SecondOfDay) ? 2 : 0), "home at night (ADR 0083 §5)");
            Assert.That(map.Constructions.Single().Progress, Is.EqualTo(0.5f).Within(0.05f));
            ulong hash = sim.State.ComputeHash();
            ViewContext ctx = ViewKit2.Context(sim);
            PeopleSheet.Build(ctx);
            HutPlacement.Places(ctx);
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash), "views never change the state");
        }
    }
}
