using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-304 (spec 038 §7, Preview 9): the rice and oil mill's market, plan, day, settings and enlarge card.</summary>
    public class MillViewTests
    {
        private static int Type(Simulation sim) { return sim.Config.Game.Businesses.IndexOfType("rice_oil_mill"); }

        [Test]
        public void ResearchHasSizeRowsAndNoBottomButton()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessResearchSheet.Build(ctx, Type(sim));
            Assert.That(vm.Actions, Is.Empty, "the sizes are rows with their own buttons (ADR 0233)");
            LineVm[] sizes = vm.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("plan:")).ToArray();
            Assert.That(sizes.Select(l => l.Label), Is.EqualTo(new[] { "Small · 6 workers", "Medium · 12 workers", "Large · 20 workers" }));
            Assert.That(sizes.Select(l => l.Action.Label).Distinct(), Is.EqualTo(new[] { "Plan" }));
            Assert.That(sizes[1].Action.Opens.Value.Arg, Is.EqualTo("hire:s1"));
            Assert.That(vm.Lines.Any(l => l.Label.StartsWith("A kg of paddy leaves")), Is.True);
        }

        [Test]
        public void PlanReadsItsSizeAndSplitsTheWage()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm small = BusinessPlanSheet.Build(ctx, Type(sim), false, false, 0), medium = BusinessPlanSheet.Build(ctx, Type(sim), false, false, 1);
            Assert.That(medium.Title, Is.EqualTo("A medium rice and oil mill: the plan"));
            Assert.That(medium.Lines.Single(l => l.Label == "Crew of 11").Value, Is.Not.EqualTo(small.Lines.Single(l => l.Label == "Crew of 5").Value));
            Assert.That(small.Lines.Any(l => l.Label.EndsWith("miller's wage")), Is.True);
            Assert.That(small.Actions.Single().Label, Is.EqualTo("Choose the plot"));
            Assert.That(small.Actions.Single().Opens.Value.Arg, Is.EqualTo("hire"));
            Assert.That(medium.Actions.Single().Opens.Value.Arg, Is.EqualTo("hire:s1"));
            Assert.That(BusinessWords.Size("self:s2:loan"), Is.EqualTo(2));
            Assert.That(BusinessWords.Loan("self:s2:loan") && BusinessWords.Self("self:s2:loan"), Is.True);
        }

        // Editor check (Sprint 42): a mill still being built is not "unpaid": wages start when it opens.
        [Test]
        public void BeingBuiltIsNotUnpaid()
        {
            Simulation sim = Situations.RiceMill();
            Business old = sim.State.Businesses.Businesses.Last();
            Situations.Ok(sim, new CloseBusiness(Situations.T(sim), old.Id));
            Situations.Ok(sim, new FoundBusiness(Situations.T(sim), "rice_oil_mill", old.TileId, 3_000_000_00, false));
            Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Building));
            LineVm workers = BusinessSheet.Build(ViewKit2.Context(sim), b.Id).Lines.Single(l => l.Label == "Workers");
            Assert.That(workers.Note, Is.Null.Or.Not.Contain("unpaid"), "no warning about wages before it opens");
            Assert.That(workers.Value, Does.Contain("opens"));
        }

        // Editor check (Sprint 42): once you press Enlarge, the Size row says what is being built.
        [Test]
        public void SizeRowSaysItIsGrowing()
        {
            Simulation sim = Situations.RiceMill();
            Business b = sim.State.Businesses.Businesses.Last();
            Situations.Ok(sim, new EnlargeBusiness(Situations.T(sim), b.Id, 1));
            LineVm size = BusinessSheet.Build(ViewKit2.Context(sim), b.Id, "settings").Lines.Single(l => l.Label == "Size");
            Assert.That(size.Note, Does.Contain("Making it medium"));
        }

        [Test]
        public void TodayShowsYesterdaysSettlement()
        {
            Simulation sim = Situations.RiceMill();
            ViewContext ctx = ViewKit2.Context(sim);
            Business b = sim.State.Businesses.Businesses.Last();
            SheetVm vm = BusinessSheet.Build(ctx, b.Id);
            string[] labels = vm.Lines.Select(l => l.Label).ToArray();
            Assert.That(labels, Does.Contain("Workers"));
            Assert.That(labels, Does.Contain("The last day, settled at 18:00"));
            Assert.That(labels, Does.Contain("Bought from the valley"));
            Assert.That(labels, Does.Contain("Left before wages"));
            Assert.That(vm.Lines.Single(l => l.Label == "Workers").Value, Does.Contain("of 6 working"));
        }

        [Test]
        public void SettingsCycleTheirPresetsAndEnlarge()
        {
            Simulation sim = Situations.RiceMill();
            ViewContext ctx = ViewKit2.Context(sim);
            Business b = sim.State.Businesses.Businesses.Last();
            SheetVm vm = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Settings);
            string[] rows = vm.Lines.Select(l => l.Label).ToArray();
            foreach (string r in new[] { "Today's split", "Buy only while it pays", "Your paddy a day", "Your mustard a day", "Villagers' fee", "Size" }) Assert.That(rows, Does.Contain(r), r);
            LineVm split = vm.Lines.Single(l => l.Label == "Today's split");
            Assert.That(split.Value, Is.EqualTo("Paddy 75% · mustard 25%"));
            Assert.That(split.Action.Detail, Is.EqualTo("Paddy 50% · mustard 50%"));
            Assert.That(vm.Lines.Single(l => l.Label == "Your paddy a day").Value, Is.EqualTo("500 kg"));
            ActionVm larger = vm.Lines.Single(l => l.Label == "Size").Action;
            Assert.That((larger.Label, larger.Enabled), Is.EqualTo(("Make larger", true)));
            ConfirmCardVm card = ConfirmCards.For(ctx, larger.Create(ctx.Now));
            Assert.That(card.Title, Is.EqualTo("Make it larger?"));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Medium: 12 workers, 42 tonnes a day", "Cash after", "Crew's wages a season" }));
            Assert.That(card.Warning, Does.Contain("48 hours"));
            Assert.That(card.SafeLabel, Is.EqualTo("Not now"));
        }

        [Test]
        public void ALosingDayIsSaid()
        {
            Simulation sim = Situations.RiceMill();
            Business b = sim.State.Businesses.Businesses.Last();
            sim.State.Market.DailyFactor[sim.Config.Game.Market.IndexOf("rice")] = Sim.Core.Maths.Fixed.FromRatio(13, 10);
            SheetVm vm = BusinessSheet.Build(ViewKit2.Context(sim), b.Id);
            LineVm warn = vm.Lines.Single(l => l.Label == "Buying paddy");
            Assert.That(warn.NoteTone, Is.EqualTo(Tone.Warn));
            Assert.That(warn.Value, Does.StartWith("would lose "));
        }
    }
}
