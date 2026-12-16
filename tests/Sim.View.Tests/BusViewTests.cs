using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The bus company's screens (spec 039 §3.6, §7, Preview 27, AC-14).</summary>
    public class BusViewTests
    {
        private static int Type(Simulation sim)
        {
            var types = BusinessRules.Defs(sim).Types;
            for (int i = 0; i < types.Count; i++) if (types[i].IsBus) return i;
            return -1;
        }

        private static (Simulation, Business) Open()
        {
            Simulation sim = Situations.Estate(); // the Town, with the estate open
            sim.State.Township.LanesBuilt = -1; // every lane built: a bus runs only on built roads
            Situations.Ok(sim, new BuyParcel(sim.State.Clock.SimTime, "e1"));
            Situations.Ok(sim, new ZoneParcel(sim.State.Clock.SimTime, "e1", Zone.Commercial));
            int tile = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("e1")].Tiles[0];
            Situations.Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "bus_company", tile, 3_000_000 * 100L, false, size: 0));
            Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            return (sim, b);
        }

        private static void WhysResolve(Simulation sim, SheetVm vm)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null))
                WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
        }

        [Test]
        public void TodayAndSettings()
        {
            (Simulation sim, Business b) = Open();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm today = BusinessSheet.Build(ctx, b.Id);
            Assert.That(today.Lines.Select(l => l.Label), Does.Contain("Riders").And.Contain("Who wants to ride"));
            WhysResolve(sim, today);
            SheetVm settings = BusinessSheet.Build(ctx, b.Id, "settings");
            WhysResolve(sim, settings);
            Assert.That(settings.Tabs.Select(a => a.Id), Has.None.EqualTo("tab:invoices"));
            LineVm fares = settings.Lines.Single(l => l.Buttons != null && l.Buttons.Count == 4);
            Assert.That(fares.Buttons.Count(a => a.Chosen), Is.EqualTo(1), "the fare you charge is marked");
            var roads = settings.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("road:")).ToList();
            Assert.That(roads.Count, Is.EqualTo(RoadWayRules.Count(sim)));
            Assert.That(roads.Count(l => l.Action.Label == "Stop"), Is.EqualTo(BusRules.Ticked(b.Bus.Roads)));
            Assert.That(roads.Where(l => l.Action.Label == "Serve").All(l => l.Action.Enabled == (BusRules.Ticked(b.Bus.Roads) < 4)), "a fifth road waits for a second bus");
        }

        [Test]
        public void ResearchAndMap()
        {
            (Simulation sim, Business b) = Open();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm research = BusinessResearchSheet.Build(ctx, Type(sim));
            Assert.That(research.Lines.Select(l => l.Label), Does.Contain("A bus").And.Contain("A road never paved"));
            WhysResolve(sim, research);
            WhysResolve(sim, BusinessPlanSheet.Build(ctx, Type(sim), false, false, 0));
            Assert.That(MapView.Build(ctx).Buses.Count, Is.EqualTo(1), "one bus on a road it serves");
        }
    }
}
