using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-302 (spec 036 §3.5, Preview 3): the industrial estate's sheet, its three cards, the plot signs and an owned plot's name.</summary>
    public class EstateViewTests
    {
        private static long T(Simulation sim) { return sim.State.Clock.SimTime; }

        private static int Id(Simulation sim, string parcel) { return sim.Config.Game.Map.IndexOfParcel(parcel); }

        private static int Tile(Simulation sim, string parcel, int i = 0) { return sim.Config.Game.Map.Parcels[Id(sim, parcel)].Tiles[i]; }

        private static string[] Buttons(LineVm l) { return new[] { l.Also, l.Action }.Where(a => a != null).Select(a => a.Label).ToArray(); }

        [Test]
        public void Sheet()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = FieldSheets.ForTile(ctx, Tile(sim, "est4"));
            Assert.That(vm.Title, Is.EqualTo("Industrial estate"));
            Assert.That(vm.Actions, Is.Empty, "no buttons at the bottom (ADR 0233)");
            // Preview 96: what can open here first, then the six plots.
            Assert.That(vm.Lines[1].Label, Is.EqualTo("What can open here"));
            var kinds = vm.Lines.Where(l => l.Buttons != null).SelectMany(l => l.Buttons).ToList();
            Assert.That(kinds.Select(a => a.Label), Is.EqualTo(new[] { "Brick kiln", "Rice and oil mill", "Construction firm", "Truck company", "Food processing plant", "Textile mill" }));
            Assert.That((kinds[0].Detail, kinds[5].Enabled, kinds[5].DisabledReason), Is.EqualTo(("You have one", false, "2 acres. Comes with the City")));
            Assert.That(kinds[4].Detail, Does.StartWith("From "));
            Assert.That(vm.Lines.Count(l => l.IsHeader), Is.EqualTo(2));
            List<LineVm> Plots(SheetVm v) { return v.Lines.SkipWhile(l => l.Label != "The six plots").ToList(); }
            var plots = Plots(vm);
            Assert.That(plots, Has.Count.EqualTo(7), "the heading, then six");

            Assert.That(plots.Select(l => l.Tag), Is.EqualTo(new[] { null, null, null, null, "This plot", null, null }), "the acre tapped (Sprint 51, B9)");
            Assert.That(plots[1].Value, Is.EqualTo("Yours · your brick kiln"));
            Assert.That(Buttons(plots[1]), Is.EqualTo(new[] { "See" }));
            Assert.That(plots[2].Value, Is.EqualTo("Leased · " + ctx.Fmt.Coins(LandUseRules.PlotRent(sim, Id(sim, "est2"))) + " a season · empty"));
            Assert.That(Buttons(plots[2]), Is.EqualTo(new[] { "End lease" }));
            Assert.That(Buttons(plots[3]), Is.EqualTo(new[] { "Sell" }), "yours and empty");
            Assert.That(plots[4].Value, Does.StartWith("Free · ").And.EndWith(" a season"));
            Assert.That(Buttons(plots[4]), Is.EqualTo(new[] { "Lease", "Buy" }));
            Assert.That((plots[2].Note, plots[3].Note, plots[1].Note), Is.EqualTo(("Tap a business above to open it here", "Tap a business above to open it here", (string)null)));
            Assert.That(plots.Skip(1).All(l => l.WhyKey == EstateViews.PlotWhy), Is.True);

            Assert.That(FieldSheets.ForTile(ctx, Tile(sim, "est1")).Title, Is.Not.EqualTo("Industrial estate"), "your business's acre opens the business");

            Assert.That(sim.Execute(new FoundBusiness(T(sim), "brick_kiln", Tile(sim, "est2"), 400_000_00, false)).Accepted, Is.True, "a branch on the leased plot");
            LineVm leased = Plots(FieldSheets.ForTile(ctx, Tile(sim, "est4")))[2];
            Assert.That(leased.Note, Is.Null, "it has its business");
            Assert.That(Buttons(leased), Is.EqualTo(new[] { "See", "End lease" }));
            Assert.That((leased.Action.Enabled, leased.Action.DisabledReason), Is.EqualTo((false, "Close the business first")));
        }

        [Test]
        public void Cards()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            string price = ctx.Fmt.Coins(Sim.Core.Land.LandRules.ParcelPrice(sim, sim.State.Land.Parcels[Id(sim, "est4")]));
            string rent = ctx.Fmt.Coins(LandUseRules.PlotRent(sim, Id(sim, "est4")));

            ConfirmCardVm buy = ConfirmCards.For(ctx, new BuyEstatePlot(T(sim), "est4"));
            Assert.That((buy.Title, buy.SafeLabel, buy.GoLabel, buy.Hold), Is.EqualTo(("Buy this plot?", "Not now", "Buy for " + price, false)));
            Assert.That(buy.Subtitle, Does.StartWith("Industrial estate · "));
            Assert.That(buy.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Price", "Cash after" }));

            ConfirmCardVm lease = ConfirmCards.For(ctx, new LeaseEstatePlot(T(sim), "est4"));
            Assert.That(lease.GoLabel, Is.EqualTo("Pay " + rent));
            Assert.That(lease.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Rent a season", "To buy instead", "Cash after" }));

            ConfirmCardVm end = ConfirmCards.For(ctx, new EndEstateLease(T(sim), "est2"));
            Assert.That((end.Title, end.Subtitle, end.SafeLabel, end.GoLabel, end.Hold), Is.EqualTo(("End this lease?", "Industrial estate", "Keep the plot", "Hold to end the lease", true)));
            Assert.That(end.Rows.Single().Label, Is.EqualTo("Rent you stop paying"));
        }

        // Your land names an estate plot as one, and says what stands on it.
        [Test]
        public void YourLand()
        {
            Simulation sim = Situations.Estate();
            LineVm[] plots = LandsSheet.Build(ViewKit2.Context(sim)).Lines.Where(l => l.Label != null && l.Label.StartsWith("Industrial estate · ")).ToArray();
            Assert.That(plots, Has.Length.EqualTo(2), "the two bought, not the one leased");
            Assert.That(plots[0].Note, Does.Contain("Brick kiln"));
            Assert.That(plots[1].Note, Does.Contain("empty"));
        }

        // A sign stands on a free plot's first acre only, and goes when the plot is taken; before the Town there is none.
        [Test]
        public void Signs()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(MapView.Build(ctx).Tiles.Where(t => t.PlotSign).Select(t => t.ParcelKey), Is.EqualTo(new[] { "est4", "est5", "est6" }));
            Assert.That(MapView.Build(ViewKit2.Context(Situations.Township())).Tiles.Any(t => t.PlotSign), Is.False);
        }
    }
}
