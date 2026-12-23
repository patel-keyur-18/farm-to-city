using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The hotel's and tourism's screens (spec 043 §3.4, US-319, Preview 49).</summary>
    public class HotelViewTests
    {
        private static int Type(Simulation sim) { return sim.Config.Game.Businesses.IndexOfType("hotel"); }

        private static Sim.Core.Business.BusinessRules.Projection Projected(Simulation sim) { return Sim.Core.Business.HotelRules.Projected(sim, sim.Config.Game.Businesses.Types[Type(sim)], false, 0, 0); }

        [Test]
        public void Research_TravellersAndASizeARow()
        {
            Simulation sim = Situations.Hotel();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessResearchSheet.Build(ctx, Type(sim));
            Assert.That(vm.Lines.Single(l => l.Label == "Travellers stopping").Value, Is.EqualTo("about 912 a day"));
            Assert.That(vm.Lines.Count(l => l.Action != null && l.Action.Label == "Plan"), Is.EqualTo(3));
            Assert.That(vm.Lines.Single(l => l.Label == "8 rooms · 5 workers").Value, Is.EqualTo(ctx.Strings.Get("hotel.sizeValue", "cost", ctx.Fmt.Coins(Projected(sim).Cost), "profit", ctx.Fmt.Coins(Projected(sim).Profit))));
            Assert.That(vm.Actions, Is.Empty, "each size has its own button");
        }

        [Test]
        public void NoPavedRoad_IsSaidAndNothingIsPlanned()
        {
            Simulation sim = Situations.Hotel(paved: false);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessResearchSheet.Build(ctx, Type(sim));
            Assert.That(vm.Lines.Single(l => l.Banner).Label, Does.StartWith("No travellers"));
            Assert.That(vm.Lines.Any(l => l.Action != null), Is.False);
            SheetVm today = BusinessSheet.Build(ctx, sim.State.Businesses.Businesses.Last().Id);
            Assert.That(today.Lines.Any(l => l.Banner && l.Label.StartsWith("No travellers")), Is.True);
            Assert.That(vm.Lines.Single(l => l.Label == "Travellers stopping").Value, Is.EqualTo("0 a day"), "not \"about 0\"");
            Assert.That(today.Lines.Single(l => l.Label == "Travellers stopping").Value, Is.EqualTo("0"));
        }

        [Test]
        public void ThePlanSaysHowFullItIs()
        {
            Simulation sim = Situations.Hotel();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm plan = BusinessPlanSheet.Build(ctx, Type(sim), false);
            Assert.That(plan.Title, Is.EqualTo("A hotel: the plan"));
            Assert.That(plan.Lines.Single(l => l.Label == "Room nights").Note, Is.EqualTo("304 nights at " + ctx.Fmt.Coins(Sim.Core.Business.HotelRules.Rate(sim, sim.Config.Game.Businesses.Types[Type(sim)].Hotel, 1)) + ": 42 in 100 rooms full"));
            Assert.That(plan.Lines.Select(l => l.Label), Does.Contain("Linen, water and power").And.Contain("The hotelier's wage").And.Contain("Crew of 4").And.Not.Contain("Grinding fees"));
            Assert.That(plan.Lines.Single(l => l.Label == "Profit").Note, Does.StartWith("A new hotel starts"));
        }

        [Test]
        public void TodayAndTheRates()
        {
            Simulation sim = Situations.Hotel();
            ViewContext ctx = ViewKit2.Context(sim);
            var b = sim.State.Businesses.Businesses.Last();
            SheetVm vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That(vm.Title, Is.EqualTo("Hotel · 8 rooms"));
            Assert.That(vm.Subtitle, Is.EqualTo("Open · checkout at 12:00"), "a hotel is never shut for the night");
            Assert.That(vm.Lines.Single(l => l.Label == "Room nights sold").Value, Is.EqualTo(ctx.Fmt.Integer(b.Hotel.NightsYesterday)));
            Assert.That(vm.Lines.Single(l => l.Label == "Takings at checkout").Value, Is.EqualTo(ctx.Fmt.Coins(b.Hotel.TakingsYesterday)));
            LineVm bigger = vm.Lines.Single(l => l.Label == "Make it bigger");
            Assert.That(bigger.Note, Is.EqualTo("16 rooms · 4 more workers"));
            Assert.That(bigger.Action.Label, Is.EqualTo("Add rooms"));
            SheetVm settings = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Settings);
            Assert.That(settings.Lines.Count(l => l.Action != null && l.Action.Id.StartsWith("fee:")), Is.EqualTo(2), "the chosen rate has no button");
            ConfirmCardVm card = ConfirmCards.For(ctx, new EnlargeBusiness(ctx.Now, b.Id, 1));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("8 more rooms").And.Contain("Crew's wages a season"));
        }

        [Test]
        public void TheFoundingCard()
        {
            Simulation sim = Situations.Hotel();
            ViewContext ctx = ViewKit2.Context(sim);
            var b = sim.State.Businesses.Businesses.Last();
            Assert.That(sim.Execute(new CloseBusiness(ctx.Now, b.Id)).Accepted, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new FoundBusiness(ctx.Now, "hotel", b.TileId, 4_680_000_00L, false));
            Assert.That(card.Subtitle, Is.EqualTo("Hotel · 8 rooms"));
            Assert.That((card.Warning, card.Reassure), Is.EqualTo(("Ready in 3 days.", true)));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("Money for the first season's wages").And.Contain("Travellers stopping today"));
        }

        // Found in the Editor walk: the leaving warning was written over by the worker's skill and traits.
        [Test]
        public void AWorkerAboutToLeaveSaysSo()
        {
            Simulation sim = Situations.Hotel();
            var b = sim.State.Businesses.Businesses.Last();
            var w = sim.State.People.StaffAt(b.Id);
            w.Hr.GetType().GetProperty("Leaving").GetSetMethod(true).Invoke(w.Hr, new object[] { true });
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm line = BusinessSheet.Build(ctx, b.Id).Lines.Single(l => l.Label == "Who works here");
            Assert.That((line.Note, line.NoteTone), Is.EqualTo((ctx.Strings.Get("staff.leaving"), Tone.Warn)));
        }

        // Found in the Editor walk: "Your towns" showed a missing string for the Town.
        [Test]
        public void EveryEraHasItsName()
        {
            Simulation sim = Situations.Hotel();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Config.Game.Onboarding.Eras.Select(e => e.Id).Where(id => !ctx.Strings.Has("towns.era." + id)), Is.Empty);
        }

        [Test]
        public void TourismSaysWhatItBringsAndCosts()
        {
            Simulation sim = Situations.Hotel();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = PolicySheet.Build(ctx);
            LineVm row = vm.Lines.Single(l => l.Label == "Tourism promotion");
            Assert.That(row.Note, Does.Contain("60%"));
            Assert.That(vm.Lines.Any(l => l.Label == "What it brings"), Is.False, "nothing until it is taken");
            Assert.That(sim.Execute(new EnactPolicy(ctx.Now, PolicyId.Tourism)).Accepted, Is.True);
            vm = PolicySheet.Build(ViewKit2.Context(sim));
            Assert.That(vm.Lines.Single(l => l.Label == "What it brings").Value, Is.EqualTo("+547 travellers a day"));
            Assert.That(vm.Lines.Single(l => l.Label == "What it costs").Note, Does.Contain("2 happiness points"));
        }
    }
}
