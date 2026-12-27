using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-149 (spec 026 §3.1, §7, Preview 14): the festival on the hall's and the square's sheets, the planning sheet, its card, the bell and the day's banner.</summary>
    public class FestivalViewTests
    {
        private static ViewContext Shown(Simulation sim, string weather)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            ctx.WeatherShown = weather;
            return ctx;
        }

        private static Simulation Town()
        {
            Simulation sim = Situations.TownshipBuilt();
            if (!TownLifeRules.Known(sim)) TownLifeRules.AtClose(sim);
            return sim;
        }

        private const long DayS = 86400;

        private static string Text(SheetVm vm) { return string.Join("\n", vm.Lines.Select(l => l.Label + "|" + l.Value + "|" + l.Note + "|" + (l.Figures == null ? "" : string.Join("|", l.Figures.Select(f => f.Label + " " + f.Value))))) + "\n" + string.Join("\n", vm.Actions.Select(x => x.Label)); }

        private static AlertVm Bell(ViewContext ctx) { return Alerts.Build(ctx).SingleOrDefault(a => a.Action != null && a.Action.Id == "festival"); }

        // Preview 63 A: what it costs, gives and takes first; the three choices named at their left; who rests, stays open and sells more by name; the day and the price on the button.
        [Test]
        public void Planning()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            FestivalDef d = FestivalRules.Def(sim);
            int kind = FestivalRules.KindNow(sim);
            long cost = FestivalRules.Cost(sim, kind);
            SheetVm tile = FieldSheets.ForTile(ctx, sim.Config.Game.Shops.SquareTile);
            Assert.That(tile.Lines.Any(l => l.IsHeader && l.Label == ctx.Strings.Get("festival.header")), Is.True, "the square holds festivals");
            Assert.That(tile.Actions.Single(a => a.Id == "festival").Opens.Value.Kind, Is.EqualTo(FestivalSheet.Kind));

            SheetVm plan = FestivalSheet.Build(ctx, null);
            Assert.That(plan.Title, Is.EqualTo(ctx.Strings.Get("festival." + d.Kinds[kind].Id)));
            Assert.That(plan.Lines[0].Figures.Select(f => f.Value), Is.EqualTo(new[] { ctx.Fmt.Amount(cost), "+" + d.InReach, ctx.Strings.Get("festival.allDay") }), "cost, gain and hours first");
            Assert.That(plan.Lines[0].Figures.All(f => f.WhyKey != null), Is.True);
            Assert.That(plan.Lines.Skip(1).Take(3).Select(l => l.Label), Is.EqualTo(new[] { "festival.where", "festival.who", "festival.which" }.Select(k => ctx.Strings.Get(k))), "each choice is named");
            Assert.That(plan.Lines.Skip(1).Take(3).All(l => l.Tabs != null), Is.True);
            ActionVm go = plan.Actions.Single(a => a.Id == "holdFestival");
            Assert.That(go.Enabled, Is.True);
            Assert.That(go.Label, Does.Contain("tomorrow").And.Contain(ctx.Fmt.Coins(cost)));

            // A choice is a tab that reopens the sheet with it chosen; the button follows.
            LineVm payer = plan.Lines[2];
            Assert.That(payer.Tabs.Single(t => t.Id == "replace:fest:p" + FestivalDef.You).Opens.Value.Arg, Does.Contain(":1:"));
            Assert.That(payer.TabOn, Is.EqualTo("replace:fest:p" + FestivalDef.Town));
            Assert.That(FestivalSheet.Build(ctx, "1:1:2").Actions.Single(a => a.Id == "holdFestival").Label, Does.Contain("in 2 days"));

            // The hall needs its caretaker: chosen, the sheet and the button say so.
            if (!FestivalRules.VenueReady(sim, FestivalDef.Hall))
            {
                SheetVm hall = FestivalSheet.Build(ctx, FestivalDef.Hall + ":0:1");
                Assert.That(hall.Actions.Single(a => a.Id == "holdFestival").Enabled, Is.False);
                Assert.That(hall.Actions.Single(a => a.Id == "holdFestival").DisabledReason, Does.Contain("caretaker"));
            }

            // Its Why?: each person at this year's prices, times the people, is the cost (finding A4).
            WhyVm why = WhyView.Build(ctx, "festival", kind);
            Assert.That(why.Rows.Any(r => r.Value == ctx.Fmt.PaiseCoins(Sim.Core.Market.MarketRules.Indexed(sim, d.Kinds[kind].PerPerson * Sim.Core.Finance.Money.Coin))), Is.True);
        }

        // Who rests and who stays open, by name, as the rules have it: every shop and a hotel stay open, not only the stalls.
        [Test]
        public void OnTheDay_Names()
        {
            foreach (Simulation sim in new[] { Situations.Commerce(), Situations.Hotel(), Town() })
            {
                if (!FestivalRules.On(sim)) continue;
                ViewContext ctx = ViewKit2.Context(sim);
                var s = ctx.Strings;
                string rests = "", open = "";
                int resting = 0;
                foreach (Sim.Core.Business.Business b in sim.State.Businesses?.Businesses ?? new System.Collections.Generic.List<Sim.Core.Business.Business>())
                {
                    if (b.Status != Sim.Core.Business.BusinessStatus.Open || !Sim.Core.Business.BusinessRules.Staffed(sim, b)) continue;
                    BusinessTypeDef type = Sim.Core.Business.BusinessRules.TypeOf(sim, b);
                    if (type.Kind == ShopKind.None && !type.IsHotel) { rests += BusinessWords.InSentence(ctx, type) + ";"; resting++; }
                    else open += BusinessWords.InSentence(ctx, type) + ";";
                }
                SheetVm vm = FestivalSheet.Build(ctx, null);
                LineVm rest = vm.Lines.Single(l => l.Label == s.Get("festival.rest")), stay = vm.Lines.Single(l => l.Label == s.Get("festival.stay"));
                foreach (string n in rests.Split(';')) Assert.That(rest.Note.ToLowerInvariant(), Does.Contain(n));
                foreach (string n in open.Split(';')) Assert.That((stay.Value + stay.Note).ToLowerInvariant(), Does.Contain(n));
                if (resting > 0) Assert.That(rest.Value, Does.Contain(s.Plural("festival.businesses", resting)));
            }
        }

        // The card: its name, the hours, what you gain and give up, the cost and what is left, whether the town still pays its bills; it can't be undone.
        [Test]
        public void Card()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            string name = ctx.Strings.Get("festival." + FestivalRules.Def(sim).Kinds[FestivalRules.KindNow(sim)].Id);
            ConfirmCardVm card = ConfirmCards.For(ctx, new ScheduleFestival(ctx.Now, FestivalDef.Square, FestivalDef.Town, 2));
            Assert.That(card.Title, Does.Contain(name));
            Assert.That(card.Rows.Count, Is.EqualTo(6));
            Assert.That(card.Rows[0].Value, Does.Contain(ctx.Strings.Get("festival.dayN", "n", "2")).And.Contain("0:00 to 24:00"));
            Assert.That(card.Rows[1].Value, Is.EqualTo(ctx.Strings.Get("festival.venue.square")));
            Assert.That(card.Rows[2].Value, Does.Contain("+8").And.Contain("+3"));
            Assert.That(card.Rows[3].Value, Does.Contain("rest"));
            Assert.That(card.Rows[4].Value, Is.EqualTo(ctx.Fmt.Coins(FestivalRules.Cost(sim, FestivalRules.KindNow(sim)))));
            Assert.That(card.Rows[5].Total, Is.True);
            Assert.That(card.Rows[5].Value, Does.Contain("bills"));
            Assert.That(card.Warning, Does.Contain(ctx.Strings.Get("confirm.ScheduleFestival.warn")));
            ConfirmCardVm gift = ConfirmCards.For(ctx, new ScheduleFestival(ctx.Now, FestivalDef.Square, FestivalDef.You, 1));
            Assert.That(gift.Warning, Does.Contain("outside your farm profit"));
        }

        // Booked, on the day, the day after: the page, the bell and the label on the map each say where things stand (findings B7, B11 to B13).
        [Test]
        public void Booked_Today_Over()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(FestivalSheet.TodayNote(ctx), Is.Null);
            int kind = FestivalRules.KindNow(sim);
            string name = ctx.Strings.Get("festival." + FestivalRules.Def(sim).Kinds[kind].Id), cost = ctx.Fmt.Coins(FestivalRules.Cost(sim, kind));
            string planning = FestivalSheet.Build(ctx, null).Page;
            Assert.That(sim.Execute(new ScheduleFestival(ctx.Now, FestivalDef.Square, FestivalDef.Town, 1)).Accepted, Is.True);
            long day = FestivalRules.Today(sim) + 1;
            ctx = ViewKit2.Context(sim);
            AlertVm bell = Bell(ctx);
            Assert.That(bell.Text, Does.Contain("tomorrow").And.Contain("0:00 to 24:00").And.Contain("+8"));
            Assert.That(Alerts.Build(ctx).First(a => a.Level == AlertLevel.Info), Is.SameAs(Alerts.Build(ctx).First(a => a.Level == AlertLevel.Info && a.Action?.Id == "festival")).Or.Property("Text").EqualTo(bell.Text), "first of the notes");
            SheetVm page = FestivalSheet.Build(ctx, null);
            Assert.That(page.Lines.Any(l => l.Tabs != null), Is.False, "booked: no more choices");
            Assert.That(page.Page, Is.Not.EqualTo(planning), "another page: it opens at its top");
            Assert.That(page.Lines[0].Label, Does.Contain("tomorrow").And.Contain("0:00 to 24:00").And.Contain(cost));
            Assert.That(page.Lines[1].Figures[0].Label, Is.EqualTo(ctx.Strings.Get("festival.startsIn")));
            Assert.That(page.Lines[1].Figures[0].Value, Is.EqualTo(ctx.Fmt.Duration(day * DayS - ctx.Now)));
            Assert.That(page.Lines.Any(l => l.Label == ctx.Strings.Get("festival.rest")), Is.True);

            sim.AdvanceTo(day * DayS + 10 * 3600);
            ctx = ViewKit2.Context(sim);
            Assert.That(FestivalSheet.TodayNote(ctx), Does.Contain("today"));
            Assert.That(Bell(ctx).Text, Does.Contain("today"));
            page = FestivalSheet.Build(ctx, null);
            Assert.That(page.Lines[1].Figures[0].Label, Is.EqualTo(ctx.Strings.Get("festival.endsIn")));
            Assert.That(page.Lines[1].Figures[0].Value, Is.EqualTo(ctx.Fmt.Duration((day + 1) * DayS - ctx.Now)));
            Assert.That(PeopleWords.Resting(ctx), Does.Contain(name), "the People page: nobody works today");

            sim.AdvanceTo((day + 1) * DayS + 3600);
            ctx = ViewKit2.Context(sim);
            Assert.That(FestivalSheet.TodayNote(ctx), Is.Null, "gone the next day");
            Assert.That(PeopleWords.Resting(ctx), Is.Null);
            Assert.That(Bell(ctx).Text, Does.Contain("over"));
            if (FestivalRules.DoneThisSeason(sim))
            {
                page = FestivalSheet.Build(ctx, null);
                Assert.That(page.Title, Is.EqualTo(name));
                Assert.That(page.Lines[0].Label, Does.Contain("yesterday"));
                string next = ctx.Strings.Get("festival." + FestivalRules.Def(sim).Kinds[(kind + 1) % 4].Id);
                Assert.That(Text(page), Does.Contain(cost).And.Contain(next).And.Contain(ctx.Fmt.Duration(sim.Clock.SecondsPerSeason - ctx.Now % sim.Clock.SecondsPerSeason)));
                Assert.That(page.Actions, Is.Empty);
            }
            SheetVm square = FieldSheets.ForTile(ctx, sim.Config.Game.Shops.SquareTile);
            Assert.That(square.Lines.Any(l => l.IsHeader && l.Label == ctx.Strings.Get("festival.last")), Is.True, "the record");
        }

        // Booked on a season's last day for the next: the page still shows the one that is coming, not the new season's choices.
        [Test]
        public void Booked_AcrossTheClose()
        {
            Simulation sim = Town();
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((sim.State.Clock.SimTime / season + 1) * season - 6 * 3600);
            int kind = FestivalRules.KindNow(sim);
            Assert.That(sim.Execute(new ScheduleFestival(sim.State.Clock.SimTime, FestivalDef.Square, FestivalDef.Town, 2)).Accepted, Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + 12 * 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm page = FestivalSheet.Build(ctx, null);
            Assert.That(page.Title, Is.EqualTo(ctx.Strings.Get("festival." + FestivalRules.Def(sim).Kinds[kind].Id)));
            Assert.That(page.Lines.Any(l => l.Tabs != null), Is.False);
        }

        // Finding B10: on the first day of a season with none booked, the bell says one can be held; the list of what a Township opens has festivals.
        [Test]
        public void Found()
        {
            Simulation sim = Town();
            long season = sim.Clock.SecondsPerSeason;
            long start = (sim.State.Clock.SimTime / season + 1) * season;
            sim.AdvanceTo(start + 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(Bell(ctx).Text, Does.Contain(ctx.Strings.Get("festival." + FestivalRules.Def(sim).Kinds[FestivalRules.KindNow(sim)].Id)));
            sim.AdvanceTo(start + DayS + 3600);
            Assert.That(Bell(ViewKit2.Context(sim)), Is.Null, "the first day only");
        }

        // Finding B14: back from an absence over a festival, the card has it among the rows shown, however much else happened.
        [Test]
        public void Away_Shown()
        {
            Simulation sim = Town();
            Assert.That(sim.Execute(new ScheduleFestival(sim.State.Clock.SimTime, FestivalDef.Square, FestivalDef.Town, 1)).Accepted, Is.True);
            string name = ViewKit2.Context(sim).Strings.Get("festival." + FestivalRules.Def(sim).Kinds[FestivalRules.KindNow(sim)].Id);
            sim.DrainEvents();
            sim.Execute(new Sync(sim.State.Clock.LastWallUtc + 3 * DayS));
            var events = sim.DrainEvents().ToList();
            ViewContext ctx = ViewKit2.Context(sim);
            AwayCard.Vm card = AwayCard.Build(ctx, events);
            Assert.That(card.Lines.Count(l => l.Value != null && l.Value.Contains(name)), Is.EqualTo(1), "not under \"and N more\"");
            int at = card.Lines.FindIndex(l => l.Value != null && l.Value.Contains(name)), orders = card.Lines.FindIndex(l => l.WhyId == (long)AwayRow.Orders);
            Assert.That(orders < 0 || at < orders, Is.True, "right under the money, before the orders");
        }

        // Finding B14: a phone notification on the day's morning, naming it.
        [Test]
        public void Notification()
        {
            Simulation sim = Town();
            Assert.That(sim.Execute(new ScheduleFestival(sim.State.Clock.SimTime, FestivalDef.Square, FestivalDef.Town, 2)).Accepted, Is.True);
            long starts = sim.State.Clock.LastWallUtc + (FestivalRules.Today(sim) + 2) * DayS - sim.State.Clock.SimTime;
            Sim.Core.Saves.AbsenceItem note = Sim.Core.Saves.NotificationPlanner.Absence(sim).Single(i => i.Kind == Sim.Core.Saves.NotifyKind.FestivalDay);
            Assert.That(note.WallUtc, Is.EqualTo(starts));
            ViewContext ctx = ViewKit2.Context(sim);
            NotifyDef def = Sim.Content.ContentLoader.LoadSaves(ViewKit.ReadContent("saves.json")).Notify;
            var planned = Sim.Core.Saves.NotificationPlanner.Plan(sim, def, true, 0).Single(n => n.Kind == Sim.Core.Saves.NotifyKind.FestivalDay);
            Assert.That(NotificationText.For(ctx, planned).Title, Does.Contain(ctx.Strings.Get("festival." + FestivalRules.Def(sim).Kinds[FestivalRules.KindNow(sim)].Id)));
        }

        // Owner, 2026-11-20: on a festival's day everyone rests at the venue, except the stalls' keepers and customers.
        [Test]
        public void Crowd_AtVenue()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            // Give the founder a family or two at home so there is a crowd.
            Assert.That(sim.Execute(new ScheduleFestival(ctx.Now, FestivalDef.Square, FestivalDef.Town, 1)).Accepted, Is.True);
            long day = FestivalRules.Today(sim) + 1;
            int venue = FestivalRules.Tile(sim, FestivalDef.Square);

            sim.AdvanceTo((day - 1) * 86400 + 10 * 3600); // the day before, mid-morning: people about their work
            MapVm before = MapView.Build(ViewKit2.Context(sim));
            Assert.That(before.People.Any(p => p.Festival), Is.False);

            sim.AdvanceTo(day * 86400 + 10 * 3600); // the festival, mid-morning
            MapVm map = MapView.Build(ViewKit2.Clear(sim));
            var gone = map.People.Where(p => p.Kind != PersonKind.Customer && p.Kind != PersonKind.Worker).ToList();
            Assert.That(gone, Is.Not.Empty, "the founder, at least");
            Assert.That(gone.All(p => p.Festival && p.TileId == venue && p.Patrol.Count == 0 && !p.Working), Is.True, "everyone is at the venue, resting");
            Assert.That(gone.Count, Is.LessThanOrEqualTo(MapView.FestivalDrawn));
            Assert.That(gone.Select(p => p.Spot).Distinct().Count(), Is.EqualTo(gone.Count), "each has a place in the crowd");
            Assert.That(map.People.Any(p => p.Kind == PersonKind.Labourer), Is.False, "neighbours hired for the day rest too");

            // Rain or a storm sends the crowd home, back when it passes (spec 034 §3.4).
            foreach (string w in new[] { "rain", "storm" })
            {
                MapVm wet = MapView.Build(Shown(sim, w));
                Assert.That(wet.People.Any(p => p.Festival), Is.False, w);
                // Nobody works on the festival's day, so nobody is drawn at the fields in light rain either (the sprint's review).
                Assert.That(wet.People.Any(p => p.Kind == PersonKind.Founder || p.Kind == PersonKind.Hand || p.Kind == PersonKind.Labourer), Is.False, w + ": at home");
            }
            sim.AdvanceTo(day * 86400 + 21 * 3600); // the evening: the crowd stays till 22:00, the founder with it (spec 034 §3.4, owner 2026-12-05)
            MapVm evening = MapView.Build(ViewKit2.Clear(sim));
            Assert.That(evening.People.Single(p => p.Kind == PersonKind.Founder).Festival, Is.True);
            Assert.That(evening.People.Where(p => p.Kind != PersonKind.Customer && p.Kind != PersonKind.Worker).All(p => p.Festival), Is.True);
            sim.AdvanceTo(day * 86400 + 23 * 3600); // late evening: home again
            Assert.That(MapView.Build(ViewKit2.Clear(sim)).People.Any(p => p.Festival), Is.False);
            sim.AdvanceTo((day + 1) * 86400 + 10 * 3600);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).People.Any(p => p.Festival), Is.False, "the next day: back to work");
        }
    }
}
