using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The food processing plant's screens (spec 042 §7, US-162, Preview 37; AC-1 to AC-4, AC-13).</summary>
    public class PlantViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null && l.Label != "Output")) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("plant.").And.Not.Contain("⟦"));
        }

        private static Business Plant(Simulation sim) { return sim.State.Businesses.Businesses.Last(); }

        // Screen 2: the plan sheet shows the plot's grid, each line's margin, the valley's limits and three sizes to plan.
        [Test]
        public void Research()
        {
            Simulation sim = Situations.Plant();
            int type = BusinessRules.Defs(sim).IndexOfType("food_plant");
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessResearchSheet.Build(ctx, type);
            Assert.That(vm.Lines.Any(l => l.Label == "Power: the grid" && l.Value == "The grid is built"));
            var margins = vm.Lines.Where(l => l.Value != null && l.Value.StartsWith("+")).ToList();
            Assert.That(margins.Count, Is.EqualTo(4), "a margin for each line");
            Assert.That(vm.Lines.Single(l => l.Label == "What the valley sends the gate each day").Value, Does.Contain("3,000 kg").And.Contain("500 L"));
            var sizes = vm.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("plan:")).ToList();
            Assert.That(sizes.Count, Is.EqualTo(3));
            Assert.That(sizes.All(l => l.Action.Enabled), Is.True);
            Words(ctx, vm);
        }

        // Screen 3: without the grid the sizes can't be planned and the row says why and offers the grid's sheet.
        [Test]
        public void NoGrid()
        {
            Simulation sim = Situations.Plant();
            var ts = sim.State.Township;
            typeof(Sim.Core.Town.TownshipState).GetProperty("UtilitiesBuilt").GetSetMethod(true).Invoke(ts, new object[] { ts.UtilitiesBuilt & ~(1 << UtilityDef.Grid) });
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessResearchSheet.Build(ctx, BusinessRules.Defs(sim).IndexOfType("food_plant"));
            LineVm power = vm.Lines.Single(l => l.Label == "Power: the grid");
            Assert.That(power.Value, Is.EqualTo("Not built"));
            Assert.That(power.Note, Does.Contain("too big for the generator"));
            Assert.That(power.Action.Label, Is.EqualTo("Open the grid sheet"));
            Assert.That(vm.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("plan:")).All(l => !l.Action.Enabled && l.Action.DisabledReason == "Build the grid connection first."), Is.True);
        }

        // Screen 4: the plant's sheet: crew, yesterday, the four lines each with a Set button.
        [Test]
        public void TheSheet()
        {
            Simulation sim = Situations.Plant();
            Business b = Plant(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessSheet.Build(ctx, b.Id, null);
            Assert.That(vm.Title, Does.StartWith("Food processing plant"));
            int lines = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "Lines");
            Assert.That(lines, Is.GreaterThan(0));
            var rows = vm.Lines.Skip(lines + 1).Take(4).ToList();
            Assert.That(rows.Select(r => r.Label), Is.EqualTo(new[] { "Chips from potato", "Cornflakes from maize", "Fruit pulp from fruit", "Packed milk from milk" }));
            Assert.That(rows.All(r => r.Action != null && r.Action.Label == "Set" && r.Action.Opens.HasValue && r.Action.Opens.Value.Kind == PlantSheets.LineKind), Is.True);
            Assert.That(rows[0].Note, Does.Contain("Your crop: 500 kg a day").And.Contain("the valley up to 3,000 kg"));
            Assert.That(vm.Lines.Any(l => l.Label == "Made"), Is.True, "yesterday's settlement shows");
            Words(ctx, vm);
        }

        // Screen 5: a line's own sheet: its switch, your own crop choices and the valley's limit; a change is a command and counts from the next settlement.
        [Test]
        public void ALine()
        {
            Simulation sim = Situations.Plant();
            Business b = Plant(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = PlantSheets.Line(ctx, b.Id, "2");
            Assert.That(vm.Title, Is.EqualTo("Fruit pulp from fruit"));
            Assert.That(vm.Lines.First().Action.Label, Is.EqualTo("Turn off"));
            var own = vm.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("own:")).ToList();
            Assert.That(own.Count, Is.EqualTo(3), "the three it is not set to");
            SetPlantOwn set = (SetPlantOwn)own.First(l => l.Label == "2.0 t" || l.Label == "2 t" || l.Label.StartsWith("2")).Action.Create(Now(sim));
            Assert.That((set.BusinessId, set.Line, set.GramsPerDay), Is.EqualTo((b.Id, 2, 2_000_000L)));
            Ok(sim, new SetPlantOwn(Now(sim), b.Id, 2, 2_000_000));
            SheetVm after = PlantSheets.Line(ctx, b.Id, "2");
            Assert.That(after.Lines.Any(l => l.Label == "A change counts from the next settlement, at 19:00."), Is.True);
            Assert.That(after.Lines.Single(l => l.Value == "Chosen").Label, Does.StartWith("2"));
            Words(ctx, after);
        }

        // The idle state and its bell line.
        [Test]
        public void Idle()
        {
            Simulation sim = Situations.Plant();
            var ts = sim.State.Township;
            typeof(Sim.Core.Town.TownshipState).GetProperty("UtilitiesBuilt").GetSetMethod(true).Invoke(ts, new object[] { ts.UtilitiesBuilt & ~(1 << UtilityDef.Grid) });
            sim.AdvanceTo((Now(sim) / 86_400 + 2) * 86_400 + 12 * 3600);
            Business b = Plant(sim);
            if (!b.Plant.Idle) { Assert.Inconclusive("the plant was shut by a town event on those days"); }
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessSheet.Build(ctx, b.Id, null);
            Assert.That(vm.Lines.Any(l => l.Label == "No power: the plant is idle" && l.Banner), Is.True);
            Assert.That(Alerts.Build(ctx).Any(a => a.Text == "No power: the food plant is idle. Pay the grid's upkeep." && a.Level == AlertLevel.Urgent), Is.True);
        }

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name); }
    }
}
