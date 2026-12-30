using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-349 (spec 049 §3.3, Preview 81): the hospital's page in each state, its card, the clinic's page beside it, the private clinic's line, the map.</summary>
    public class HospitalViewTests
    {
        private static Simulation Town(bool water = true, bool grid = true)
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 500_000_000_00), new Posting(Account.GiftsFromFounder, -500_000_000_00));
            sim.State.Treasury.Condition[1] = Fixed.One;
            sim.State.Township.UtilitiesBuilt = (water ? 1 << UtilityDef.Tower : 0) | (grid ? 1 << UtilityDef.Grid : 0);
            sim.DrainEvents();
            return sim;
        }

        private static SheetVm Page(Simulation sim, int acre = 0) { return FieldSheets.ForTile(ViewKit2.Context(sim), HospitalRules.Def(sim).Tiles[acre]); }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.First(l => l.Label == label); }

        private static void AssertWhys(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
        }

        [Test]
        public void WhatItNeeds_ThenThePlan_ThenTheWork()
        {
            Assert.That(Page(Situations.Township()).Actions, Is.Empty, "a kept plot before the Town");
            Simulation dry = Town(water: false), dark = Town(grid: false);
            Assert.That((Row(Page(dry), "Needs").Value, Page(dry).Actions.Single().Label), Is.EqualTo(("The grid · there. Clean water · not built yet", "See the water tower")));
            Assert.That((Row(Page(dark), "Needs").Value, Page(dark).Actions.Single().Label), Is.EqualTo(("Clean water · there. The grid · not built yet", "See the grid")));

            Simulation stopped = Town();
            stopped.State.Treasury.Condition[5] = Fixed.FromRatio(3, 10); // the tower stands, but Utilities is paid too little (the independent review)
            Assert.That((Row(Page(stopped), "Needs").Value, Page(stopped).Actions.Single().Label), Is.EqualTo(("The grid · there. Clean water · built, but not working", "Open the budget")));

            Simulation sim = Town();
            for (int acre = 0; acre < 2; acre++) Assert.That(Page(sim, acre).Title, Is.EqualTo("The hospital"));
            SheetVm vm = Page(sim);
            Assert.That(Row(vm, "Sick days").Value, Does.Match(@"^65% fewer, not \d+%$"));
            Assert.That(Row(vm, "An epidemic lasts").Value, Is.EqualTo("4 days, not 6"));
            sim.State.Treasury.Condition[1] = Fixed.FromRatio(8, 10);
            Assert.That(Row(Page(sim), "Sick days").Value, Does.StartWith("52% fewer, not "), "at today's Health service, like the clinic's");
            sim.State.Treasury.Condition[1] = Fixed.One;
            Assert.That(vm.Lines.Any(l => l.IsHeader && l.Label == "How to pay"), Is.True);
            AssertWhys(sim, vm);
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new CommissionWorks(sim.State.Clock.SimTime, "hospital"));
            Assert.That((card.Title, card.Warning), Is.EqualTo(("Build the hospital?", card.Warning)));
            Assert.That(card.Warning, Does.StartWith("This adds ").And.Contain(" a season to Health."));
            Assert.That(sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "hospital")).Accepted, Is.True);
            SheetVm building = Page(sim);
            Assert.That(Row(building, "Once it opens").Value, Does.StartWith("Room for all of your "));
            AssertWhys(sim, building);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).HospitalStage, Is.EqualTo(1));
        }

        [Test]
        public void Open_WithTheClinic_AndAlone()
        {
            Simulation sim = Town();
            HospitalRules.State(sim).Status = DistrictBuildStatus.Open;
            ClinicRules.State(sim).Status = ClinicStatus.Open;
            ClinicRules.State(sim).Doctor = DoctorStatus.InPost;
            ClinicRules.State(sim).SickAvoidedThis = 7;
            SheetVm vm = Page(sim);
            Assert.That(Row(vm, "The town's people").Value, Does.EndWith(", all of them"));
            Assert.That(Row(vm, "Room for").Value, Is.EqualTo("2,100: hospital 1,700, clinics 400"));
            Assert.That((Row(vm, "Sick days").Value, Row(vm, "Recovery after a good season").Value, Row(vm, "Sick days avoided").Value), Is.EqualTo(("65% fewer", "75% faster", "7")));
            Assert.That(vm.Lines.Any(l => l.Label == "Condition"), Is.False, "its repair clock starts within the hour");
            AssertWhys(sim, vm);

            SheetVm clinic = FieldSheets.ForTile(ViewKit2.Context(sim), ClinicRules.Def(sim).Tile);
            Assert.That(clinic.Lines.Any(l => l.Label == "Sick days avoided"), Is.False, "not in two places");
            Assert.That(Row(clinic, "The hospital").Action.Opens.Value.Id, Is.EqualTo(HospitalRules.Def(sim).Tile));
            AssertWhys(sim, clinic);

            ClinicRules.State(sim).Doctor = DoctorStatus.None;
            Assert.That(Row(Page(sim), "Room for").Value, Is.EqualTo("1,700: hospital 1,700, clinics 0"));
            sim.State.Treasury.Condition[1] = Fixed.FromRatio(4, 10);
            SheetVm stopped = Page(sim);
            Assert.That((stopped.Lines[0].Banner, stopped.Subtitle), Is.EqualTo((true, "Closed until Health is paid")));
            Assert.That(Row(stopped, "Sick days").Value, Is.EqualTo("0% fewer"));
            AssertWhys(sim, stopped);
        }

        // AC-6: the private clinic's plan says what a hospital would leave it, until there is one.
        [Test]
        public void ThePrivateClinicsPlan()
        {
            Simulation sim = Town();
            int type = BusinessRules.Defs(sim).Types.ToList().FindIndex(t => t.Id == "private_clinic");
            LineVm line = BusinessPlanSheet.Build(ViewKit2.Context(sim), type, false).Lines.Single(l => l.Label == "When the town has a hospital");
            Assert.That(line.Value, Does.StartWith("About ").And.Contain(" visits a season"));
            WhyTests.AssertWords(line.Label, WhyView.Build(ViewKit2.Context(sim), line.WhyKey, line.WhyId));
            HospitalRules.State(sim).Status = DistrictBuildStatus.Open;
            Assert.That(BusinessPlanSheet.Build(ViewKit2.Context(sim), type, false).Lines.Any(l => l.Label == "When the town has a hospital"), Is.False);
        }

        [Test]
        public void ItsPictures()
        {
            var rows = MarkArtTests.Rows();
            foreach (string name in new[] { "village_hospital", "village_hospital_site", "place_hospital_plot" }) Assert.That(rows.ContainsKey(name), Is.True, name);
        }
    }
}
