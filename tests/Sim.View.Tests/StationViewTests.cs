using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-314 (spec 043 §3.1, Preview 42, ADR 0270): the stations' plots in each state, their cards, their *Why?* rows and the lines elsewhere.</summary>
    public class StationViewTests
    {
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name); }

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static Simulation Town()
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            Situations.SetCash(sim, 600_000_000_00);
            Ok(sim, new GiveToTreasury(Now(sim), 5_000_000 * 100));
            sim.DrainEvents();
            return sim;
        }

        private static SheetVm Plot(Simulation sim, int i) { return FieldSheets.ForTile(ViewKit2.Context(sim), StationRules.Def(sim, i).Tile); }

        private static void AssertWhys(Simulation sim, SheetVm vm)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null))
            {
                Assert.That(WhyView.Has(l.WhyKey), Is.True, l.Label);
                WhyVm why = WhyView.Build(ctx, l.WhyKey, l.WhyId);
                Assert.That(why, Is.Not.Null, l.Label);
                WhyTests.AssertWords(l.Label, why);
            }
        }

        [Test]
        public void Sheets()
        {
            Assert.That(Plot(Situations.Township(), StationRules.Police).Actions, Is.Empty, "a kept plot before the Town");

            Simulation sim = Town();
            foreach (int i in new[] { StationRules.Police, StationRules.Fire })
            {
                SheetVm plot = Plot(sim, i);
                // A share over 1,00,000 offers its ways to pay as rows (spec 040 §3.1); the town's own money is one of them.
                Assert.That(plot.Actions, Is.Empty);
                Assert.That(plot.Lines.Count(l => l.Action != null && l.Action.Id == "commission"), Is.EqualTo(1));
                AssertWhys(sim, plot);
                string work = StationRules.Def(sim, i).Work;
                ViewContext ctx = ViewKit2.Context(sim);
                ConfirmCardVm card = ConfirmCards.For(ctx, new CommissionWorks(Now(sim), work));
                Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "The town's cash now", "The town's share", "The town's cash after" }));
                Assert.That(card.Note, Does.Contain("district"));
                Assert.That(card.Warning, Does.Contain("Safety"));
                Ok(sim, new CommissionWorks(Now(sim), work));
                AssertWhys(sim, Plot(sim, i));
            }
            sim.AdvanceTo(Now(sim) + 96 * 3600);
            var away = sim.PendingEvents.ToList();
            SheetVm police = Plot(sim, StationRules.Police), fire = Plot(sim, StationRules.Fire);
            Assert.That(police.Title, Is.EqualTo("The police station"));
            Assert.That(fire.Title, Is.EqualTo("The fire station"));
            Assert.That(fire.Actions.Select(a => a.Id), Is.EqualTo(new[] { "budget", "reach" }));
            Assert.That(police.Actions.Select(a => a.Id), Is.EqualTo(new[] { "budget", "reach" }));
            Assert.That(fire.Lines.Single(l => l.Label == "A fire in reach").Value, Does.Contain("15%"));
            AssertWhys(sim, police);
            AssertWhys(sim, fire);
            Assert.That(away.OfType<Sim.Core.Events.StationOpened>().Count(), Is.EqualTo(2));

            int tile = StationRules.Def(sim, StationRules.Fire).Tile;
            OverlayCardVm acre = OverlayView.Card(ViewKit2.Context(sim), OverlayKind.Coverage, tile);
            Assert.That(acre.Value, Does.Contain("of 5"));
            WhyVm why = WhyView.Build(ViewKit2.Context(sim), acre.WhyKey, acre.WhyId);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Fire station").And.Contain("Police station"));
        }
    }
}
