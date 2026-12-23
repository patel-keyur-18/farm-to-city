using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The dairy farm's screens (spec 043 §3.5, US-320, Preview 47).</summary>
    public class DairyFarmViewTests
    {
        private static int Type(Simulation sim) { return sim.Config.Game.Businesses.IndexOfType("dairy_farm"); }

        [Test]
        public void Research_ARowForEachHerd_AndThePlanFollowsIt()
        {
            Simulation sim = Situations.DairyFarm();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessResearchSheet.Build(ctx, Type(sim));
            var rows = vm.Lines.Where(l => l.Action != null).ToList();
            Assert.That(rows.Select(l => l.Label), Is.EqualTo(new[] { "1 shed · 8 buffaloes", "2 sheds · 16 buffaloes", "3 sheds · 24 buffaloes", "1 shed · 8 cows", "2 sheds · 16 cows", "3 sheds · 24 cows" }));
            string arg = rows[1].Action.Opens.Value.Arg;
            int buffalo = BusinessWords.Animal(arg);
            Assert.That((BusinessWords.Size(arg), sim.Config.Game.Livestock.Animals[buffalo].Id), Is.EqualTo((1, "buffalo")));
            SheetVm plan = BusinessPlanSheet.Build(ctx, Type(sim), false, false, 1, buffalo);
            var p = Sim.Core.Business.DairyFarmRules.Projected(sim, sim.Config.Game.Businesses.Types[Type(sim)], false, 0, 1, buffalo);
            Assert.That(plan.Lines.Single(l => l.Label == "Profit").Value, Is.EqualTo(ctx.Fmt.Coins(p.Profit)));
            LineVm milk = plan.Lines.Single(l => l.Label == "Milk a season");
            Assert.That(WhyView.Build(ctx, milk.WhyKey, milk.WhyId).Value, Is.EqualTo(milk.Value), "the Why is about the buffalo plan, not the cows'");
        }

        [Test]
        public void Today_ShowsTheHerdAndTheMorning_AndAShedCanBeAdded()
        {
            Simulation sim = Situations.DairyFarm();
            ViewContext ctx = ViewKit2.Context(sim);
            var b = sim.State.Businesses.Businesses.Last();
            SheetVm vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That(vm.Lines.Single(l => l.Label == "Shed 1").Value, Does.StartWith("8 cows · about "));
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Milk sold").And.Contain("Dung sold").And.Contain("Feed bought"));
            Assert.That(vm.Tabs.Select(t => t.Id), Does.Not.Contain("tab:orders"));
            SheetVm add = DairyFarmSheets.AddShed(ctx, b.Id);
            ActionVm buffaloes = add.Lines.First(l => l.Label == "8 buffaloes").Action;
            Assert.That(buffaloes.Enabled, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ctx, new EnlargeBusiness(ctx.Now, b.Id, 1, BusinessWords.Animal(":a0")));
            Assert.That(card.Title, Is.EqualTo("Add a shed?"));
            Assert.That(card.Rows.First().Label, Is.EqualTo("Shed with 8 buffaloes"));
        }

        [Test]
        public void TheFoundingCardSaysWhenItOpens()
        {
            Simulation sim = Situations.DairyFarm();
            var b = sim.State.Businesses.Businesses.Last();
            long now = sim.State.Clock.SimTime;
            int cow = sim.Config.Game.Livestock.Animals.ToList().FindIndex(x => x.Id == "cow");
            Assert.That(sim.Execute(new CloseBusiness(now, b.Id)).Accepted, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new FoundBusiness(now, "dairy_farm", b.TileId, 4_000_000_00L, false, animal: cow));
            Assert.That((card.Warning, card.Reassure), Is.EqualTo(("Ready in 2 days. The cows come with it.", true)));
        }
    }
}
