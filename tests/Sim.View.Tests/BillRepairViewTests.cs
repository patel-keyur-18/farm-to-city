using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-341 and US-342 (specs 045 and 046 §7, Previews 69 and 70): the families' bills and the town buildings' big repairs on the pages that exist.</summary>
    public class BillRepairViewTests
    {
        private const int Grid = RepairRules.Grid;

        /// <summary>A Township with the grid, its families with something left after their basics.</summary>
        private static Simulation Town()
        {
            Simulation sim = Situations.TownshipBuilt();
            if (!UtilityRules.Built(sim, UtilityDef.Grid)) { sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid; }
            foreach (Household x in sim.State.Citizens.Households) { x.Saved = 0; x.Leisure = BillRules.SetAside(sim, x, 5_000_00); }
            RepairRules.Hourly(sim);
            RepairState r = RepairRules.Of(sim, Grid);
            r.Due = sim.Period + 6;
            r.Step = 0;
            return sim;
        }

        private static SheetVm Page(Simulation sim) { return FieldSheets.ForTile(ViewKit2.Context(sim), UtilityRules.Def(sim, UtilityDef.Grid).Tile); }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        private static void AssertWhys(Simulation sim, SheetVm vm) { foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId)); }

        [Test]
        public void FamilyRows()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            Household x = sim.State.Citizens.Households.First(h => !HouseholdRules.InHut(sim, h) && h.PowerBill > 0);
            SheetVm vm = HouseholdSheet.Build(ctx, x.Id);
            LineVm power = vm.Lines.Single(l => l.WhyKey == BillViews.PowerWhy);
            Assert.That((power.Label, power.Value, power.Note), Is.EqualTo(("Electricity", ctx.Fmt.Coins(x.PowerBill) + " a season", "To the town")));
            Assert.That(vm.Lines.Single(l => l.Pie != null).Pie.Single(p => p.Label == "Water and electricity").Value, Is.EqualTo(ctx.Fmt.Coins(x.PowerBill + x.WaterBill)));
            BillRules.SetAside(sim, x, 60_00);
            x.Leisure = x.Saved = 0;
            power = HouseholdSheet.Build(ctx, x.Id).Lines.Single(l => l.WhyKey == BillViews.PowerWhy);
            Assert.That(power.Value, Does.StartWith("60 of "));
            Assert.That(power.Note, Is.EqualTo("All it had left. The town lets it off the rest"));
            WhyTests.AssertWords("electricity", WhyView.Build(ctx, power.WhyKey, power.WhyId));
        }

        [Test]
        public void TreasuryRows_And_Utility()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            BillRules.Bills b = BillRules.Expected(sim);
            SheetVm vm = TreasurySheet.Build(ctx);
            Assert.That(Row(vm, "Electricity bills").Value, Is.EqualTo(ctx.Fmt.Coins(b.Power)));
            Assert.That(Row(vm, "Electricity bills").Note, Does.Contain("pay"));
            int coming = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "Big repairs coming");
            Assert.That(coming, Is.GreaterThan(0));
            Assert.That(vm.Lines.Skip(coming + 1).TakeWhile(l => !l.IsHeader).Count(), Is.InRange(1, 3));
            AssertWhys(sim, vm);
            Assert.That(Row(Page(sim), "Families pay a season").Value, Is.EqualTo(ctx.Fmt.Coins(b.Power)));
        }

        [Test]
        public void BuildingPage()
        {
            Simulation sim = Town();
            SheetVm good = Page(sim);
            Assert.That(good.Lines.FindIndex(l => l.Label == "Condition"), Is.EqualTo(good.Lines.FindIndex(l => l.IsHeader) + 1), "first in its section");
            Assert.That((Row(good, "Condition").Value, Row(good, "Big repair").Note), Is.EqualTo(("100%", "In 6 seasons, paid by the town")));
            Assert.That(good.Actions.Any(a => a.Id.StartsWith("repair")), Is.False, "nothing to do yet");
            AssertWhys(sim, good);
            SheetVm school = FieldSheets.ForTile(ViewKit2.Context(sim), SchoolRules.Def(sim).Tile);
            if (RepairRules.InUse(sim, RepairRules.School)) Assert.That(school.Lines[0].Label, Is.EqualTo("Condition"), "the page opens with rows under no heading: not under the adult class's");

            RepairRules.Of(sim, Grid).Due = sim.Period - 1;
            RepairRules.Of(sim, Grid).Step = 1;
            SheetVm worn = Page(sim);
            Assert.That(worn.Lines[0].Banner, Is.True);
            Assert.That(worn.Subtitle, Is.EqualTo("Worn: it gives 75% of what it should"));
            Assert.That(worn.Lines[0].Label, Does.Contain("The electricity grid gives 75%, and 50% if it goes unpaid again."));
            Assert.That(Row(worn, "Condition").Value, Is.EqualTo("Worn: 75%"));
            Assert.That(worn.Actions.Select(a => a.Label), Is.EqualTo(new[] { "Repair now", "Give the repair" }), "one line of two");
            AssertWhys(sim, worn);
            long cash = sim.State.Treasury.Cash;
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -cash), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, cash));
            ActionVm poor = Page(sim).Actions.Single(a => a.Label == "Repair now");
            Assert.That((poor.Enabled, poor.DisabledReason.Contains("town")), Is.EqualTo((false, true)), "the town is short, not you");
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, cash), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -cash));
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new RepairBuilding(sim.State.Clock.SimTime, Grid, false));
            Assert.That(card.Title, Is.EqualTo("Repair the electricity grid?"));
            Assert.That(card.GoLabel, Does.Contain(ViewKit2.Context(sim).Fmt.Coins(RepairRules.Price(sim, Grid))));
        }

        // R2: the bell from the season before, with whether the town has the money; a worn building until it is mended.
        [Test]
        public void Bell_And_Message()
        {
            Simulation sim = Town();
            string[] Said() { return Alerts.Build(ViewKit2.Context(sim)).Select(a => a.Text).Where(t => t.StartsWith("The electricity grid")).ToArray(); }
            Assert.That(Said(), Is.Empty);
            RepairRules.Of(sim, Grid).Due = sim.Period + 1;
            Assert.That(Said().Single(), Does.Contain("needs its big repair at the").And.Match("The town (has enough|is short by)"));
            RepairRules.Of(sim, Grid).Step = 1;
            Assert.That(Said().Single(), Is.EqualTo("The electricity grid is worn and gives 75%: its big repair was not paid."));
            AlertVm a1 = Alerts.Build(ViewKit2.Context(sim)).Single(a => a.Text.StartsWith("The electricity grid"));
            Assert.That((a1.Level, a1.Action.Opens), Is.EqualTo((AlertLevel.Urgent, new SheetRequest("Tile", UtilityRules.Def(sim, UtilityDef.Grid).Tile))));
            Assert.That(RepairViews.Toast(ViewKit2.Context(sim), new RepairMissed(0, Grid, 1)), Is.EqualTo("The electricity grid is worn: it gives 75%"));
        }

        // Every building's names, plots and prices are there, so no page can miss its rows.
        [Test]
        public void EveryBuildingHasWords()
        {
            ViewContext ctx = ViewKit2.Context(Town());
            for (int i = 0; i < RepairRules.Count; i++)
                foreach (string part in new[] { "repair.name.", "repair.less." }) Assert.That(ctx.Strings.Get(part + RepairRules.Ids[i]), Does.Not.Contain("⟦"), part + RepairRules.Ids[i]);
        }
    }
}
