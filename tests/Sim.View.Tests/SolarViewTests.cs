using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-350 and US-362 (spec 049 §3.4 and §3.10, Preview 79): the solar park's page in each state, its card, the treasury's line, the map, and the light on the hours rows.</summary>
    public class SolarViewTests
    {
        private static Simulation Town(bool grid = true)
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            Situations.SetCash(sim, 600_000_000_00);
            Assert.That(sim.Execute(new GiveToTreasury(sim.State.Clock.SimTime, 5_000_000 * 100)).Accepted, Is.True);
            if (grid) sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid;
            sim.DrainEvents();
            return sim;
        }

        private static SheetVm Page(Simulation sim, int acre = 0) { return FieldSheets.ForTile(ViewKit2.Context(sim), SolarRules.Def(sim).Tiles[acre]); }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.First(l => l.Label == label); }

        private static void AssertWhys(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
        }

        [Test]
        public void ThePlan_OnAnyOfItsAcres()
        {
            Assert.That(Page(Situations.Township()).Actions, Is.Empty, "a kept plot before the Town");
            Simulation dark = Town(false);
            SheetVm no = Page(dark);
            Assert.That(Row(no, "Needs").Value, Does.Contain("not built yet"));
            Assert.That(no.Actions.Single().Label, Is.EqualTo("See the grid"));

            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            for (int acre = 0; acre < 3; acre++) Assert.That(Page(sim, acre).Title, Is.EqualTo("The solar park"));
            SheetVm vm = Page(sim);
            Assert.That(Row(vm, "Electricity for everyone").Value, Is.EqualTo("30% cheaper"));
            Assert.That(Row(vm, "The town's share").Value, Does.StartWith("40%: "));
            Assert.That(vm.Lines.Any(l => l.IsHeader && l.Label == "How to pay"), Is.True);
            AssertWhys(sim, vm);
            ConfirmCardVm card = ConfirmCards.For(ctx, new CommissionWorks(sim.State.Clock.SimTime, "solar_park"));
            Assert.That(card.Title, Is.EqualTo("Build the solar park?"));
            Assert.That(card.Warning, Does.Contain(" a season to Utilities. "));
            Assert.That(sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "solar_park")).Accepted, Is.True);
            SheetVm building = Page(sim);
            Assert.That(building.Subtitle, Is.EqualTo("The district is building it"));
            AssertWhys(sim, building);
        }

        [Test]
        public void Working_WhatItSaves_AndBrings()
        {
            Simulation sim = Town();
            SolarRules.State(sim).Status = DistrictBuildStatus.Open;
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = Page(sim);
            Assert.That(vm.Subtitle, Is.EqualTo("Working: electricity costs 30% less"));
            Assert.That(Row(vm, "The town's environment score").Value, Is.EqualTo("+5"));
            AssertWhys(sim, vm);
            LineVm spare = TreasurySheet.Build(ctx).Lines.Single(l => l.Label == "Spare solar power");
            Assert.That(spare.Value, Is.EqualTo(ctx.Fmt.Coins(TreasuryRules.Income(sim).Solar)));
            MapVm map = MapView.Build(ctx);
            Assert.That((map.SolarStage, map.SolarTiles.Count), Is.EqualTo((2, 3)));
            var rows = MarkArtTests.Rows();
            foreach (string name in new[] { "village_solar_w", "village_solar_m", "village_solar_e", "village_solar_site", "place_solar_plot" }) Assert.That(rows.ContainsKey(name), Is.True, name);

            sim.State.Treasury.Condition[5] = Sim.Core.Maths.Fixed.FromRatio(4, 10);
            SheetVm stopped = Page(sim);
            Assert.That(stopped.Lines[0].Banner, Is.True);
            Assert.That(Row(stopped, "Spare, sold at the close").Value, Is.EqualTo("0 coins to the town"));
            AssertWhys(sim, stopped);
        }

        [Test]
        public void TheHoursRow_SaysItsLight()
        {
            Simulation sim = Town();
            sim.State.Treasury.Condition[5] = Sim.Core.Maths.Fixed.One;
            Business b = Kirana(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm hours = BusinessSheet.Build(ctx, b.Id, "settings").Lines.Single(l => l.WhyKey == "businessHours");
            Assert.That(hours.Note, Does.StartWith("Light after 20:00: about ").And.EndsWith(" a season, to the town."));
            Assert.That(hours.Tabs.First(t => t.Label.EndsWith("21:00")).Detail, Does.StartWith("light "));
            Assert.That(hours.Tabs.First(t => t.Label.EndsWith("20:00")).Detail, Is.EqualTo("no light"));
            WhyVm why = WhyView.Build(ctx, hours.WhyKey, hours.WhyId);
            WhyTests.AssertWords("hours", why);
            Assert.That(why.Rows.Any(r => r.Label == "An hour of light"), Is.True);
            double Num(string v) { return double.Parse(System.Text.RegularExpressions.Regex.Match(v.Replace(",", ""), @"[\d.]+").Value, System.Globalization.CultureInfo.InvariantCulture); }
            double Of(string label) { return Num(why.Rows.Single(r => r.Label == label).Value); }
            Assert.That(Of("An hour of light") * Of("Dark hours open a day") * Of("Days in a season"), Is.EqualTo(Of("Its light a season")).Within(1), "the rows make the season's light");

            sim.State.Township.UtilitiesBuilt &= ~(1 << UtilityDef.Grid);
            hours = BusinessSheet.Build(ctx, b.Id, "settings").Lines.Single(l => l.WhyKey == "businessHours");
            Assert.That(hours.Note, Is.Null, "oil lamps where the town's power doesn't reach");
            Assert.That(hours.Tabs.All(t => t.Detail == null), Is.True);
        }

        private static Business Kirana(Simulation sim)
        {
            long t = sim.State.Clock.SimTime;
            for (int pitch = 0; pitch < 6; pitch++)
                if (sim.Execute(new FoundBusiness(t, "kirana", 0, 60_000_000, false, null, pitch)).Accepted) break;
            Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(BusinessRules.TypeOf(sim, b).Id, Is.EqualTo("kirana"));
            b.Status = BusinessStatus.Open;
            return b;
        }
    }
}
