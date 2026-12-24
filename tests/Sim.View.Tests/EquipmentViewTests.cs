using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 013 §7 (US-128): Menu → Equipment, its buttons and refusals in words, yours with book and resale, the field's "Worked by".</summary>
    public class EquipmentViewTests
    {
        private static ActionVm Button(SheetVm sheet, string id) { return sheet.Lines.Where(l => l.Buttons != null).SelectMany(l => l.Buttons).Single(b => b.Id == id); }

        private static void Era(Simulation sim, string era)
        {
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == era) sim.State.Era.Current = i;
        }

        [Test]
        public void Sheet()
        {
            Simulation sim = ViewKit.NewGame(edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
            Era(sim, "hamlet");
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(MenuSheet.Build(ctx).Lines.Any(l => l.Label == "Equipment"), Is.True);
            SheetVm sheet = EquipmentSheet.Build(ctx);
            Assert.That(sheet.Lines.Where(l => l.IsHeader).Select(l => l.Label), Is.EqualTo(new[] { "Ox plough", "Tractor", "Tempo" }));
            Assert.That(sheet.Lines.First(l => l.Label == "What it does").Value, Is.EqualTo("Works 6 fields · labour −15% · harvests 3% more · carts 500 kg"));
            ActionVm plough = Button(sheet, "buy:ox_plough");
            Assert.That((plough.Enabled, plough.Detail, plough.DisabledReason), Is.EqualTo((false, "70,000 coins with the pair", "Build a second shed for the bullocks, with 2 free places.")));
            Assert.That(Button(sheet, "hire:ox_plough").Enabled, Is.True, "hiring a day is the affordable way in");
            Assert.That(Button(sheet, "buy:tractor").DisabledReason, Is.EqualTo("Comes once you're a Village"));
            Assert.That(Button(sheet, "lease:tractor").DisabledReason, Is.EqualTo("Comes once you're a Village"));
            Assert.That(Button(sheet, "buyLoan:tractor").DisabledReason, Is.EqualTo("Comes once you're a Village"));
            Assert.That(sheet.Lines.Where(l => l.Buttons != null).Select(l => l.Buttons.Count), Is.EqualTo(new[] { 2, 2, 2, 2, 1 }), "two a row: the tractor's four on two rows, the tempo's three on two");

            // In the Village with too little cash: the price stays in sight, and the loan's down payment is refused before its sheet.
            Era(sim, "village");
            Sim.Core.Finance.Ledger books = sim.State.Ledger;
            books.Post(sim.State.Clock.SimTime, sim.Period, "ledger.opening", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -(books.Cash - 100_000 * Sim.Core.Finance.Money.Coin)),
                new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.OwnersCapital, books.Cash - 100_000 * Sim.Core.Finance.Money.Coin));
            ctx = ViewKit2.Context(sim);
            sheet = EquipmentSheet.Build(ctx);
            Assert.That(Button(sheet, "buy:tractor").DisabledReason, Does.Match("^[0-9,]+ coins: more than you have$"));
            Assert.That(Button(sheet, "buyLoan:tractor").DisabledReason, Does.Match("^You pay [0-9,]+ coins now: more than you have$"));
            Assert.That(Button(sheet, "lease:tractor").Enabled, Is.True);
            Era(sim, "hamlet");
            ctx = ViewKit2.Context(sim);
            sheet = EquipmentSheet.Build(ctx);
            Assert.That(FieldSheets.ForTile(ctx, 84).Lines.Single(l => l.Label == "Worked by").Value, Is.EqualTo("Hand tools"));

            Assert.That(sim.Execute(Button(sheet, "hire:ox_plough").Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            ctx = ViewKit2.Context(sim);
            Assert.That(FieldSheets.ForTile(ctx, 84).Lines.Single(l => l.Label == "Worked by").Value, Is.EqualTo("Ox plough"));
            ActionVm hired = Button(EquipmentSheet.Build(ctx), "hire:ox_plough");
            Assert.That((hired.Label, hired.Enabled, hired.DisabledReason), Is.EqualTo(("Hired today", false, "Working your fields until midnight")));
            WhyVm why = WhyView.Build(ctx, "fieldTools", 84);
            Assert.That(why.Value, Is.EqualTo("Ox plough"));
        }

        [Test]
        public void Yours()
        {
            Simulation sim = Situations.Equipped();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm sheet = EquipmentSheet.Build(ctx);
            LineVm[] yours = sheet.Lines.Where(l => l.Label == "Yours").ToArray();
            Assert.That(yours.Length, Is.EqualTo(2));
            Assert.That(yours.Select(l => l.Value), Has.All.Match("Working [0-9]+ fields?|Broken down: .*"));
            LineVm value = sheet.Lines.Last(l => l.Label == "Book value · if sold");
            Sim.Core.Equipment.Machine tractor = sim.State.Equipment.Machines[1];
            Assert.That(tractor.Depreciated, Is.EqualTo(tractor.Cost / 60), "a season's depreciation");
            Assert.That(value.Value, Is.EqualTo(ctx.Fmt.Coins(tractor.Cost - tractor.Depreciated) + " · " + ctx.Fmt.Coins(Sim.Core.Equipment.EquipmentRules.Resale(sim, tractor))));
            Assert.That(sheet.Lines.Single(l => l.Label == "Maintenance at each close").Value, Is.EqualTo("Skipped: it breaks down more often"));
            Assert.That(sheet.Lines.Where(l => l.Label == "Sell it").Select(l => l.Action.Enabled), Is.EqualTo(new[] { true, true }));
            Sim.Core.Equipment.Machine plough = sim.State.Equipment.Machines[0];
            long pair = sim.State.Livestock.Animals.Where(x => sim.Config.Game.Livestock.Animals[x.Kind].Draught).Sum(x => Sim.Core.Livestock.LivestockRules.SellPrice(sim, x));
            Assert.That(sheet.Lines.First(l => l.Label == "Sell it").Action.Detail, Is.EqualTo(ctx.Fmt.Coins(Sim.Core.Equipment.EquipmentRules.Resale(sim, plough) + pair) + " with the pair"),
                "selling the plough sells its bullocks too");
            WhyVm why = WhyView.Build(ctx, value.WhyKey, value.WhyId);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Depreciation so far (1 of 60 seasons)"));
        }
    
        // ADR 0088: machines at work on a growing field by day, a field an hour; at night the tractor parks on lane acre 167 with its
        // trolley and the bullocks rest in the second shed; out at the plough, they aren't in it. Spec 032 AC-21: a man walks behind the
        // plough at work (the working tractor's driver is in its picture); nobody is on a parked machine.
        [Test]
        public void Map()
        {
            Simulation sim = Situations.Equipped();
            long day = sim.State.Clock.SimTime / 86400 * 86400 + 86400;
            sim.AdvanceTo(day + 22 * 3600);
            MapVm night = MapView.Build(ViewKit2.Context(sim));
            Assert.That(night.Machines.Select(m => (m.Sprite, m.TileId, m.Parked)), Is.EqualTo(new[] { ("tractor_trolley", 167, true) }));
            Assert.That(night.SecondCattle.Animals.Select(a => a.Kind), Is.EqualTo(new[] { "bullock", "bullock" }));
            Assert.That(night.Machines.Select(m => m.Operator), Has.All.Null, "parked, with nobody");

            // The tractor sold: the ox plough works the growing fields by day, and its pair leave the shed.
            Assert.That(sim.Execute(new SellMachine(sim.State.Clock.SimTime, sim.State.Equipment.Machines[1].Id)).Accepted, Is.True);
            sim.AdvanceTo(day + 86400 + 10 * 3600);
            foreach (int t in Sim.Core.Equipment.EquipmentRules.Fields(sim))
                if (sim.State.Farm.CropOn(t) == null) sim.Execute(new Sow(sim.State.Clock.SimTime, t, "radish", Sim.Core.Farm.SeedSource.Certified, "none"));
            Assert.That(sim.State.Farm.Crops.Any(c => c.State == Sim.Core.Farm.CropState.Growing), Is.True);
            MapVm work = MapView.Build(ViewKit2.Clear(sim));
            MachineVm plough = work.Machines.Single();
            Assert.That((plough.Sprite, plough.Parked), Is.EqualTo(("plough_team", false)));
            Assert.That(sim.State.Farm.CropOn(plough.TileId).State, Is.EqualTo(Sim.Core.Farm.CropState.Growing));
            Assert.That(work.SecondCattle.Animals, Is.Empty);
            Assert.That(plough.Operator, Is.EqualTo("person_hand_m"), "the ploughman");
            Assert.That(CropArtTests.PpuByName().Keys, Does.Contain(plough.Operator + "_front"));

            // A festival's day: nobody works (ADR 0147), so no plough is out, no man walks behind one, and the bullocks stay in.
            Assert.That(Sim.Core.Progress.EraRules.Unlock(sim), Is.True, "festivals come with the Township");
            if (!Sim.Core.Town.TownLifeRules.Known(sim)) Sim.Core.Town.TownLifeRules.AtClose(sim);
            Sim.Core.Town.TownLifeState life = Sim.Core.Town.TownLifeRules.State(sim);
            Set(life, "FestivalOn", true);
            Set(life, "FestivalDay", Sim.Core.Town.FestivalRules.Today(sim));
            Assert.That(Sim.Core.Town.FestivalRules.IsDay(sim), Is.True);
            MapVm festival = MapView.Build(ViewKit2.Context(sim));
            Assert.That(festival.Machines, Is.Empty, "no machine at work on a festival's day");
            Assert.That(festival.SecondCattle.Animals.Select(a => a.Kind), Is.EqualTo(new[] { "bullock", "bullock" }), "the pair rests");
        }

        private static void Set(object target, string property, object value)
        {
            target.GetType().GetProperty(property).GetSetMethod(true).Invoke(target, new[] { value });
        }

        // Spec 044 AC-13: each machine says who works it, with a button that opens the rows; idle ones warn and the bell keeps a note.
        [Test]
        public void OperatorRow()
        {
            Simulation sim = Situations.Equipped();
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm[] rows = EquipmentSheet.Build(ctx).Lines.Where(l => l.Label == "Worked by").ToArray();
            Assert.That(rows.Length, Is.EqualTo(2));
            Assert.That(rows[0].Value, Is.EqualTo("Name who works it"), "the plough, in its grace");
            Assert.That(rows[1].Value, Does.Match("^You · takes [0-9.]+ h a day · saves [0-9.]+ h a day$"));
            Assert.That(rows[1].Action.Label, Is.EqualTo("Change"));
            Assert.That(WhyView.Build(ctx, rows[1].WhyKey, rows[1].WhyId).Rows, Is.Not.Empty);

            Assert.That(sim.Execute(new ClearMachineOperator(sim.State.Clock.SimTime, sim.State.Equipment.Machines[1].Id)).Accepted, Is.True);
            ctx = ViewKit2.Context(sim);
            LineVm idle = EquipmentSheet.Build(ctx).Lines.Where(l => l.Label == "Worked by").Last();
            Assert.That((idle.Value, idle.NoteTone, idle.Action.Label), Is.EqualTo(("Nobody works it", Tone.Warn, "Choose")));
            Assert.That(Alerts.Build(ctx).Select(a => a.Text), Does.Contain("Nobody works your tractor"));
        }

        // Spec 044 AC-8, AC-13: Buy and Lease open "Who works it?"; one press buys and names; change offers the rows.
        [Test]
        public void ChangeRows()
        {
            Simulation sim = ViewKit.NewGame(edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
            Era(sim, "village");
            ViewContext ctx = ViewKit2.Context(sim);
            ActionVm lease = Button(EquipmentSheet.Build(ctx), "lease:tractor");
            Assert.That(lease.Opens, Is.EqualTo(new SheetRequest(OperatorSheet.Kind, 1, "lease")));

            SheetVm pick = OperatorSheet.Build(ctx, 1, "lease");
            Assert.That(pick.Title, Is.EqualTo("Who works the tractor?"));
            Assert.That(pick.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Drive it yourself", "Hire a driver", "Decide later" }), "no hand yet");
            Assert.That(pick.Lines[0].Action.Label, Is.EqualTo("Chosen"));
            Assert.That(pick.Actions.Select(a => a.Label).First(), Is.EqualTo("Not now"));
            ActionVm go = pick.Actions.Last();
            Assert.That((go.Enabled, go.Asked), Is.EqualTo((true, true)));
            long t = sim.State.Clock.SimTime;
            Command first = go.Create(t), then = go.Then(t);
            Assert.That(sim.Execute(first).Accepted && sim.Execute(then).Accepted, Is.True);
            Assert.That(sim.State.Equipment.Machines.Single().Operator, Is.EqualTo(Sim.Core.Equipment.OperatorKind.Founder));

            SheetVm change = OperatorSheet.Build(ViewKit2.Context(sim), 1, "change|nobody");
            Assert.That(change.Subtitle, Is.EqualTo("Now: You"));
            Assert.That(change.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Drive it yourself", "Hire a driver", "Nobody" }));
            Assert.That(change.Actions.Last().Label, Is.EqualTo("Leave it idle"));
            SheetVm later = OperatorSheet.Build(ctx, 0, "buy|later");
            Assert.That(later.Actions.Last().Then, Is.Null, "decide later buys only");
        }

        // A driver's offer card shows what acceptance costs (wage and diesel), never the previewed answer: a refusal would read "0 coins".
        [Test]
        public void OfferCard_DoesNotGiveTheAnswerAway()
        {
            Simulation sim = ViewKit.NewGame(edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
            Era(sim, "village");
            Assert.That(sim.Execute(new BuyMachine(sim.State.Clock.SimTime, "tractor")).Accepted, Is.True);
            long place = Sim.Core.Equipment.OperatorRules.Place(1);
            Assert.That(sim.Execute(new PostJob(sim.State.Clock.SimTime, place, false)).Accepted, Is.True);
            for (int i = 0; i < 96 && sim.State.People.ApplicantsFor(place).Count == 0; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            var a = sim.State.People.ApplicantsFor(place).First();
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (OfferLevel level in new[] { OfferLevel.Low, OfferLevel.Asked, OfferLevel.High })
            {
                ConfirmCardVm card = ConfirmCards.For(ctx, new OfferContract(sim.State.Clock.SimTime, a.Id, level));
                long wage = Sim.Core.People.HiringRules.OfferWage(sim, a, level);
                Assert.That(card.CashChange, Is.LessThan(-Sim.Core.People.PeopleRules.RestOfSeason(sim, wage)), "wage and the season's diesel");
                Assert.That(card.Rows.Last().Value, Is.EqualTo(ctx.Fmt.Coins(sim.State.Ledger.Cash + card.CashChange)), "cash after acceptance, whatever the answer");
                Assert.That(HiringBoard.Offer(ctx, a.Id).Lines.Count, Is.GreaterThanOrEqualTo(3));
            }
        }

        // Sprint 49 review: the sheet says what each choice costs before the press, and a lease's button says lease.
        [Test]
        public void Choices_SayWhatTheyCost()
        {
            Simulation sim = ViewKit.NewGame(edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
            Era(sim, "village");
            SheetVm hire = OperatorSheet.Build(ViewKit2.Context(sim), 1, "lease|hire");
            Assert.That(hire.Actions.Last().Label, Is.EqualTo("Lease and post for a driver"));
            Assert.That(hire.Subtitle, Does.Contain("Sending word costs"));
            Assert.That(sim.Execute(new BuyMachine(sim.State.Clock.SimTime, "tractor")).Accepted, Is.True);
            SheetVm change = OperatorSheet.Build(ViewKit2.Context(sim), 1, "change|founder");
            Assert.That(change.Subtitle, Does.Match("buys [0-9,]+ coins of diesel"));
        }

        // Spec 044 §3.4: Care's Why? says where the machine's hours went, and a family's needs are not short of a line for them.
        [Test]
        public void CareWhy_NamesTheMachine()
        {
            Simulation sim = Situations.Equipped();
            MapByDay(sim);
            WhyVm why = WhyView.Build(ViewKit2.Context(sim), "care", 0);
            Assert.That(why.Rows.Any(r => r.Label.StartsWith("You drive the tractor: ", System.StringComparison.Ordinal)), Is.True, string.Join(" | ", why.Rows.Select(r => r.Label)));
        }

        // Spec 044 AC-12: a manned tractor is drawn at work by day; with nobody it is parked on the farm lane with its trolley.
        [Test]
        public void MapWorking()
        {
            Simulation sim = Situations.Equipped();
            Assert.That(MapByDay(sim).Machines.Select(m => m.Sprite), Does.Contain("tractor_cultivator"));
        }

        [Test]
        public void MapIdle()
        {
            Simulation sim = Situations.Equipped();
            Assert.That(sim.Execute(new ClearMachineOperator(sim.State.Clock.SimTime, sim.State.Equipment.Machines[1].Id)).Accepted, Is.True);
            MachineVm tractor = MapByDay(sim).Machines.Single(m => m.Sprite.StartsWith("tractor", System.StringComparison.Ordinal));
            Assert.That((tractor.Sprite, tractor.Parked, tractor.TileId), Is.EqualTo(("tractor_trolley", true, 167)));
        }

        /// <summary>The map at 10:00 tomorrow, in clear weather, with every empty field sown.</summary>
        private static MapVm MapByDay(Simulation sim)
        {
            sim.AdvanceTo(sim.State.Clock.SimTime / 86400 * 86400 + 86400 + 10 * 3600);
            foreach (int t in Sim.Core.Equipment.EquipmentRules.Fields(sim))
                if (sim.State.Farm.CropOn(t) == null) sim.Execute(new Sow(sim.State.Clock.SimTime, t, "radish", Sim.Core.Farm.SeedSource.Certified, "none"));
            return MapView.Build(ViewKit2.Clear(sim));
        }
    }
}
