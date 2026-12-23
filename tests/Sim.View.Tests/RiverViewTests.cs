using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-315 (spec 042 §3.5, §3.6, Preview 43, ADR 0273): the plants' plots and sheets, the tower standing by and the river on Town life.</summary>
    public class RiverViewTests
    {
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name); }

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static SheetVm Plot(Simulation sim, int u) { return FieldSheets.ForTile(ViewKit2.Context(sim), UtilityRules.Def(sim, u).Tile); }

        private static Simulation Town()
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            Situations.SetCash(sim, 600_000_000_00);
            Ok(sim, new GiveToTreasury(Now(sim), 5_000_000 * 100));
            return sim;
        }

        private static void Build(Simulation sim, string work)
        {
            while (sim.Execute(new CommissionWorks(Now(sim), work)).Reason == RejectReason.CodeOfConduct) sim.AdvanceTo(Now(sim) + 86400);
            for (int k = 0; k < 2000 && !UtilityRules.Built(sim, UtilityRules.OfWork(sim, work)); k++) sim.AdvanceTo(Now(sim) + 6 * 3600);
        }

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
            Assert.That(Plot(Situations.Township(), UtilityDef.Treatment).Actions, Is.Empty, "a kept plot before the Town");

            Simulation sim = Town();
            SheetVm plot = Plot(sim, UtilityDef.Treatment);
            Assert.That(plot.Title, Is.EqualTo("Water treatment plant"));
            Assert.That(plot.Lines.Single(l => l.Label == "Who runs it").Value, Is.EqualTo("the district's water department"));
            AssertWhys(sim, plot);
            AssertWhys(sim, Plot(sim, UtilityDef.Sewage));

            Build(sim, "water_tower");
            Build(sim, "grid_connection");
            Build(sim, "water_treatment");
            sim.State.Township.Events.Effects.Clear(); // a flood may have stopped the river plants while these were built (spec 043 §3.3)
            SheetVm open = Plot(sim, UtilityDef.Treatment);
            AssertWhys(sim, open);
            Assert.That(open.Actions.Select(a => a.Id), Is.EqualTo(new[] { "budget" }));
            SheetVm tower = Plot(sim, UtilityDef.Tower);
            Assert.That(tower.Title, Is.EqualTo("Water tower"));
            Assert.That(tower.Subtitle, Does.Contain("Standing by"));
            AssertWhys(sim, tower);

            Build(sim, "sewage_plant");
            SheetVm before = new SheetVm();
            TownLifeSheet.Rows(ViewKit2.Context(sim), before);
            if (RiverRules.Known(sim)) Assert.That(before.Lines.Single(l => l.Label == "Sewage going in").Value, Does.StartWith("0 "), "what goes in today, not at the last close");
            sim.AdvanceTo((Now(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason);
            SheetVm sewage = Plot(sim, UtilityDef.Sewage);
            AssertWhys(sim, sewage);
            Assert.That(sewage.Actions.Select(a => a.Id), Is.EqualTo(new[] { "budget", "river" }));

            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm life = new SheetVm();
            TownLifeSheet.Rows(ctx, life);
            Assert.That(life.Lines.Single(l => l.Label == "Quality").Value, Does.Contain("of 100"));
            Assert.That(life.Lines.Single(l => l.Label == "Sewage going in").Value, Does.Contain("sewage plant"));
            AssertWhys(sim, life);
        }

        // A dirty river takes land value from a bank acre, shown with a minus.
        [Test]
        public void BankAcre_Why()
        {
            Simulation sim = Town();
            sim.AdvanceTo((Now(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason);
            typeof(RiverState).GetProperty("Quality").GetSetMethod(true).Invoke(sim.State.Township.River, new object[] { 30 });
            int bank = Enumerable.Range(0, sim.State.Land.Tiles.Count).First(t => sim.State.Land.Tiles[t].Terrain != Terrain.River && RiverRules.OnBank(sim, t));
            WhyVm why = WhyView.Build(ViewKit2.Context(sim), "landValue", bank);
            Assert.That(why.Rows.Single(r => r.Label == "Beside a dirty river").Value, Is.EqualTo("−4%"));
        }
    }
}
