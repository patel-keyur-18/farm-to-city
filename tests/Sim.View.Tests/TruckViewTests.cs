using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-161 (spec 039 §3.4, §3.5, Preview 26): the truck company's research card, plan, sheet, settings and the Haulage rows.</summary>
    public class TruckViewTests
    {
        private static int Type(Simulation sim) { return sim.Config.Game.Businesses.IndexOfType("truck_company"); }

        private static Business Found(Simulation sim)
        {
            long give = 5_000_000 * Sim.Core.Finance.Money.Coin - sim.State.Ledger.Cash;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, give), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Sales, -give));
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est4"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "truck_company", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.Parcels.ToList().FindIndex(p => p.Id == "est4")].Tiles[0], 3_000_000 * Sim.Core.Finance.Money.Coin, false));
            Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        private static void Ok(Simulation sim, Command c) { CommandResult r = sim.Execute(c); Assert.That(r.Accepted, Is.True, r.Reason.ToString()); }

        private static void WhysResolve(Simulation sim, SheetVm vm)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null))
                Assert.That(WhyView.Build(ctx, l.WhyKey, l.WhyId).Rows, Is.Not.Empty, l.Label);
        }

        [Test]
        public void ResearchAndPlan()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm research = BusinessResearchSheet.Build(ctx, Type(sim));
            Assert.That(research.Lines.Select(l => l.Label), Does.Contain("A truck").And.Contain("A driver a truck").And.Contain("Profit about").And.Contain("You put in"));
            Assert.That(research.Actions.Single().Label, Is.Not.Empty);
            WhysResolve(sim, research);
            SheetVm plan = BusinessPlanSheet.Build(ctx, Type(sim), false, false, 0);
            string[] labels = plan.Lines.Select(l => l.Label).ToArray();
            Assert.That(labels, Does.Contain("Drivers: 1"));
            Assert.That(labels, Does.Contain("Diesel and wear"));
            Assert.That(labels.Any(l => l.Contains("kg")), Is.False, "no grain rows");
            Assert.That(labels.Any(l => l.StartsWith("Who")), Is.False, "nobody to choose: no head (spec 039 G10)");
        }

        [Test]
        public void TodayAndSettings()
        {
            Simulation sim = Situations.Estate();
            Business b = Found(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm today = BusinessSheet.Build(ctx, b.Id);
            Assert.That(today.Title, Does.StartWith("Truck company"));
            Assert.That(today.Icon, Is.EqualTo("truck_company"), "one picture whatever the trucks");
            Assert.That(today.Lines.Single(l => l.Label == "Trucks").Note, Is.EqualTo("Runs on its drivers"));
            Assert.That(today.Lines.Select(l => l.Label ?? ""), Does.Contain("Your own loads").And.Contain("The town's hauls").And.Contain("Outside hauls").And.Not.Contain("Worker"));
            WhysResolve(sim, today);
            SheetVm settings = BusinessSheet.Build(ctx, b.Id, "settings");
            LineVm presets = settings.Lines.Single(l => l.Buttons != null && l.Buttons.Count == 4);
            Assert.That(presets.Buttons.Select(a => a.Label), Is.EqualTo(new[] { "1,200 coins", "1,400 coins", "1,600 coins", "1,800 coins" }));
            Assert.That(presets.Buttons.Count(a => a.Chosen), Is.EqualTo(1), "the rate you have is marked");
            Assert.That(settings.Tabs.Select(a => a.Id), Has.None.EqualTo("tab:invoices"), "a truck company invoices nobody");
            Assert.That(settings.Lines.Select(l => l.WhyKey), Has.None.EqualTo("benefit"), "and has no head to give benefits to");
            Assert.That(settings.Lines.Single(l => l.Label == "Buy another truck").Action.Label, Is.EqualTo("Buy"));
            WhysResolve(sim, settings);
        }

        [Test]
        public void HaulageRowsOnTheMill()
        {
            Simulation sim = Situations.RiceMill();
            Business mill = sim.State.Businesses.Businesses.Last(x => BusinessRules.TypeOf(sim, x).IsMillTrade);
            SheetVm vm = BusinessSheet.Build(ViewKit2.Context(sim), mill.Id);
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Haulage this season").And.Contain("What your road adds to each trip"));
            Assert.That(vm.Lines.Single(l => l.Label == "What your road adds to each trip").Value, Does.EndWith("%"), "a factor in words, not × 1.07");
            WhysResolve(sim, vm);
        }
    }
}
