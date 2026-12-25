using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>A hostile council's vote and protests on screen (spec 041 §3.10, US-311, Preview 36; AC-11).</summary>
    public class CouncilViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static int Dept(Simulation sim)
        {
            for (int i = 0; i < TreasuryState.Departments; i++) if (TreasuryRules.Needs(sim, i) > 0) return i;
            Assert.Fail("a department with needs");
            return -1;
        }

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("council.").And.Not.Contain("petition."));
        }

        private static LineVm Strip(SheetVm vm) { return vm.Lines.First(l => l.Banner && l.WhyKey == CouncilSheet.Why); }

        // Screens 1 and 2: with nothing changed the strip says the chance and offers Accept; after a change it offers Put to the council and the row says what was wanted.
        [Test]
        public void StripAndRows()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Build(ctx, TreasurySheet.BudgetTab);
            LineVm strip = Strip(vm);
            Assert.That(strip.Note, Does.Contain("hostile").And.Contain("55 in 100 pass").And.Contain("Nothing waits yet"));
            Assert.That(strip.Action.Label, Is.EqualTo("Accept"));
            Words(ctx, vm);

            int d = Dept(sim);
            long want = sim.State.Treasury.Budget[d] + 1_000_00;
            Ok(sim, new SetBudget(Now(sim), d, want));
            vm = TreasurySheet.Build(ctx, TreasurySheet.BudgetTab);
            strip = Strip(vm);
            Assert.That(strip.Label, Is.EqualTo("1 change waits for the council"));
            Assert.That(strip.Note, Does.Contain("55 in 100 pass").And.Contain("closes either way"));
            Assert.That(strip.Action.Label, Is.EqualTo("Put to the council"));
            Assert.That(vm.Lines.Any(l => l.Note != null && l.Note.StartsWith("Wanted ") && l.Note.EndsWith("waits for the vote")));
            Words(ctx, vm);
            WhyTests.AssertWords("chance", WhyView.Build(ctx, strip.WhyKey, strip.WhyId));

            // The change sheet starts at what you wanted and says it waits; the in-force amount sets it back.
            SheetVm set = TreasurySheet.BudgetSet(ctx, d);
            AmountVm amount = set.Lines.First(l => l.Amount != null).Amount;
            Assert.That(amount.Start, Is.EqualTo(want));
            Assert.That(amount.Pick(want).Note, Does.EndWith("This waits for the council's vote."));
            Assert.That(amount.Pick(sim.State.Treasury.Budget[d]).Note, Does.EndWith("it sets the change back."));
        }

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name); }

        // Screen 3: the vote's card shows each change, the approval and the chance, never the result.
        [Test]
        public void VoteCard()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(ConfirmCards.For(ctx, new PutRevision(Now(sim))), Is.Null, "nothing waits: the sim refuses, no card");
            int d = Dept(sim);
            Ok(sim, new SetBudget(Now(sim), d, sim.State.Treasury.Budget[d] + 1_000_00));
            ConfirmCardVm card = ConfirmCards.For(ctx, new PutRevision(Now(sim)));
            Assert.That(card.Title, Is.EqualTo("Put 1 change to the council?"));
            Assert.That(card.Rows.Select(r => r.Label).Skip(1), Is.EqualTo(new[] { "Your approval today", "Chance the council agrees" }));
            Assert.That(card.Rows[0].Value, Does.Contain("→"));
            Assert.That(card.Rows.Last().Value, Is.EqualTo("55 in 100"));
            Assert.That(card.Warning, Does.Contain("One vote"));
            Assert.That(card.GoLabel, Is.EqualTo("Put to the council"));
            Assert.That(sim.State.Treasury.Window, Is.EqualTo(BudgetWindow.Revise), "the card changed nothing");
        }

        // Screen 4: the result toasts.
        [Test]
        public void Toasts()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            string yes = CouncilSheet.Toast(ctx, new CouncilVoted(0, 55, true, 2)), no = CouncilSheet.Toast(ctx, new CouncilVoted(0, 55, false, 1));
            Assert.That(yes, Is.EqualTo("The council agreed. What you asked for (2 changes) is the budget now. (55 in 100)"));
            Assert.That(no, Is.EqualTo("The council said no. The budget stays as it was: nothing you asked for (1 change) was made. (55 in 100)"));
        }

        // Screens 6 and 7: a protest on the Town life tab, its Why?, the happiness Whys and the bell.
        [Test]
        public void ProtestRow()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Build(ctx, TreasurySheet.LifeTab);
            LineVm row = vm.Lines.Single(l => l.WhyKey == "lifePetition" && l.WhyId == 77);
            Assert.That(row.Badge, Is.Null, "a badge would take the place of Promise");
            Assert.That(row.Note, Does.StartWith("Protest at the hall · 4 closes left.").And.Contain("3 points less happy").And.Contain("Ignored at the end: −2"));
            Assert.That(row.Action.Label, Is.EqualTo("Promise"));
            Assert.That(row.Also.Label, Is.EqualTo("Decline"));
            Words(ctx, vm);
            Assert.That(WhyView.Build(ctx, "lifePetition", 77).Rows.Any(r => r.Label.Contains("stays open as a protest")));

            Assert.That(WhyView.Build(ctx, "townHappiness", 0).Rows.Any(r => r.Label == "A protest at the hall" && r.Value == "−3"));
            var alert = Alerts.Build(ctx).First(a => a.Text.StartsWith("A protest at the hall"));
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Urgent));
            Assert.That(alert.Text, Does.Contain("3 points less happy"));
        }

        [Test]
        public void AwayRows()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(CouncilSheet.PetitionText(ctx, 77), Does.Contain("5 families").And.Contain("community hall"));
            Assert.That(CouncilSheet.PetitionText(ctx, 9999), Is.EqualTo("a petition"));
        }

        // Screen 8 (G33): in daylight up to 6 adults of the households with the need stand at the council hall; at night, none.
        [Test]
        public void AtTheHall()
        {
            Simulation sim = Situations.Council();
            int hall = sim.Config.Game.Map.Places.Single(p => p.Kind == "council_hall").Tile; // not the community hall (Sprint 51, A4)
            long day = (Now(sim) / 86_400 + 1) * 86_400;
            sim.AdvanceTo(day + 10 * 3600);
            MapVm morning = MapView.Build(ViewKit2.Clear(sim));
            var at = morning.People.Where(p => p.Festival).ToList();
            Assert.That(at.Count, Is.EqualTo(MapView.ProtestDrawn), "six, though eight families share the need");
            Assert.That(at.All(p => p.Kind == PersonKind.Citizen && p.AtHall && p.TileId == hall && p.Patrol.Count == 0 && !p.Working), Is.True);
            Assert.That(at.All(p => p.Look != "boy" && p.Look != "girl"), Is.True, "adults");
            Assert.That(at.Select(p => p.Spot).OrderBy(x => x), Is.EqualTo(Enumerable.Range(0, 6)));
            sim.AdvanceTo(day + 20 * 3600);
            Assert.That(MapView.Build(ViewKit2.Clear(sim)).People.Any(p => p.Festival), Is.False, "at night they are home");
            sim.AdvanceTo(day + 86_400 + 10 * 3600);
            foreach (TownPetition t in TownLifeRules.State(sim).Petitions) typeof(TownPetition).GetProperty("Protest").GetSetMethod(true).Invoke(t, new object[] { false });
            Assert.That(MapView.Build(ViewKit2.Clear(sim)).People.Any(p => p.Festival), Is.False, "no protest, no crowd");
        }
    }
}
