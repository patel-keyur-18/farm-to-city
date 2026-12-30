using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-125 (spec 028 §3.3, §7, Preview 17): the worth in Settings, the Sell or expand sheet, the sale's card and its alert.</summary>
    public class ExitViewTests
    {
        private static Business Of(Simulation sim, string type) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == type); }

        // Preview 17, screen 1: Settings has a Worth section with its ? and the way to Sell or expand.
        [Test]
        public void Settings_Has_The_Worth()
        {
            Simulation sim = Situations.Managed();
            ViewContext ctx = ViewKit2.Context(sim);
            Business bakery = Of(sim, "bakery");
            SheetVm set = BusinessSheet.Build(ctx, bakery.Id, BusinessSheet.Settings);
            Assert.That(set.Lines.Any(l => l.WhyKey == "businessWorth"), Is.True);
            LineVm sell = set.Lines.Single(l => l.Action != null && l.Action.Id == "sellExpand");
            Assert.That(sell.Action.Opens.Value, Is.EqualTo(new SheetRequest(ExitSheet.Kind, bakery.Id)));
        }

        // Preview 17, screen 2: worth and what it holds, List it and Rush it (each a hold), a branch with its count; listed, the days left and Cancel the sale.
        [Test]
        public void Sell_Or_Expand()
        {
            Simulation sim = Situations.Managed();
            ViewContext ctx = ViewKit2.Context(sim);
            Business mill = Of(sim, "flour_mill");
            SheetVm vm = ExitSheet.Build(ctx, mill.Id);
            Assert.That(vm.Lines.Any(l => l.WhyKey == "businessWorth") && vm.Lines.Any(l => l.WhyKey == "businessHolds"), Is.True);
            LineVm list = vm.Lines.Single(l => l.Action != null && l.Action.Id == "list"), rush = vm.Lines.Single(l => l.Action != null && l.Action.Id == "rush");
            Assert.That(ConfirmRules.Of(list.Action.Create(0)), Is.EqualTo(ConfirmKind.Hold), "selling is a hold: a tap can never sell your business");
            LineVm branch = vm.Lines.Single(l => l.WhyKey == "businessBranch");
            Assert.That(branch.Action.Opens.Value.Kind, Is.EqualTo("BusinessResearch"));
            Assert.That(branch.Value, Does.Contain("0 of 2 branches"));
            ConfirmCardVm card = ConfirmCards.For(ctx, list.Action.Create(sim.State.Clock.SimTime));
            Assert.That(card.Hold && card.Rows.Count == 3, Is.True);

            Assert.That(sim.Execute(list.Action.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            SheetVm listed = ExitSheet.Build(ViewKit2.Context(sim), mill.Id);
            Assert.That(listed.Lines.Any(l => l.Action != null && l.Action.Id == "cancelSale"), Is.True);
            Assert.That(listed.Lines.Any(l => l.Action != null && l.Action.Id == "list"), Is.False);
            Assert.That(sim.Execute(listed.Lines.Single(l => l.Action != null && l.Action.Id == "cancelSale").Action.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(rush.Action.Enabled, Is.True);
        }

        // Preview 17, screen 3: the day it sells, a bell alert opens the card with the price, the tax and what you receive.
        [Test]
        public void Sale_Card_And_Alert()
        {
            Simulation sim = Situations.Managed();
            Business mill = Of(sim, "flour_mill");
            Assert.That(sim.Execute(new ListBusiness(sim.State.Clock.SimTime, mill.Id, true)).Accepted, Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + 26 * 3600);
            Assert.That(mill.Status, Is.EqualTo(BusinessStatus.Closed));
            ViewContext ctx = ViewKit2.Context(sim);
            AlertVm alert = Alerts.Build(ctx).First(a => a.Action != null && a.Action.Opens.HasValue && a.Action.Opens.Value.Kind == ExitSheet.ReceiptKind);
            Assert.That(alert.Text, Does.Contain("flour mill").And.Contain("sold for"));
            SheetVm card = ExitSheet.Receipt(ctx, alert.Action.Opens.Value.Id);
            Assert.That(card.Title, Is.EqualTo("Your flour mill is sold"));
            Assert.That(card.Lines.Any(l => l.Label == "You receive"), Is.True);
            Assert.That(card.Lines.Count(l => l.WhyKey == "businessSale"), Is.GreaterThanOrEqualTo(3));
        }

        // ADR 0373, Preview 93: before a sale the page and the card say what it asks of you.
        [Test]
        public void ASaleSaysWhatItAsks()
        {
            Simulation sim = Situations.Managed();
            ViewContext ctx = ViewKit2.Context(sim);
            Business bakery = Of(sim, "bakery");
            SheetVm vm = ExitSheet.Build(ctx, bakery.Id);
            int at = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "Sell it");
            LineVm after = vm.Lines[at + 1];
            Assert.That((after.Label, after.Value, after.Note), Is.EqualTo(("After the sale", "You can't open another bakery for a year (16 days).", "The buyer asks this of you, so that you don't take the customers back.")));
            WhyVm why = WhyView.Build(ctx, after.WhyKey, after.WhyId);
            WhyTests.AssertWords(after.Label, why);
            Assert.That((why.Title, why.Value, why.Rows[0].Value), Is.EqualTo(("Why a year?", "16 days", "3 to 6 times a year's profit")));
            foreach (bool rushed in new[] { false, true })
                Assert.That(ConfirmCards.For(ctx, new ListBusiness(sim.State.Clock.SimTime, bakery.Id, rushed)).Warning, Is.EqualTo("After the sale you can't open another bakery for a year (16 days). You can cancel until a buyer completes."));
            Assert.That(sim.Config.Game.Exit.WaitSeasons, Is.EqualTo(4), "the words say a year");
        }

        // While you wait: the receipt, the list, the kind's page and a branch each say how long; the page still opens; other kinds are as they were.
        [Test]
        public void WhileYouWait()
        {
            Simulation sim = Situations.Managed();
            sim.State.Township.Exit.HasSold("bakery", sim.State.Clock.SimTime - (3 * 24 + 20) * 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            int type = sim.Config.Game.Businesses.IndexOfType("bakery");
            var tiles = BusinessesSheet.Build(ctx).Lines.Where(l => l.Buttons != null).SelectMany(l => l.Buttons).ToList();
            ActionVm tile = tiles.Single(a => a.Id == "start:bakery");
            Assert.That((tile.Detail, tile.LooksLocked, tile.Enabled, tile.Opens?.Kind), Is.EqualTo(("You sold one. Again in 12 d 4 h", true, true, "BusinessResearch")));
            Assert.That(tiles.Count(a => a.LooksLocked), Is.EqualTo(1));
            SheetVm page = BusinessResearchSheet.Build(ctx, type);
            Assert.That((page.Lines[0].Label, page.Lines[0].Banner), Is.EqualTo(("You sold one 3 d 20 h ago. You can open another in 12 d 4 h.", true)));
            ActionVm plan = page.Actions.Single(a => a.Id == "plan");
            Assert.That((plan.Enabled, plan.DisabledReason), Is.EqualTo((false, "In 12 d 4 h")));
            ActionVm branch = ExitSheet.Build(ctx, Of(sim, "bakery").Id).Lines.Single(l => l.WhyKey == "businessBranch").Action;
            Assert.That((branch.Enabled, branch.DisabledReason), Is.EqualTo((false, "You sold one 3 d 20 h ago. You can open another in 12 d 4 h.")));
            // Every kind's page, whatever its shape: the line stands and no plan can be had.
            for (int i = 0; i < sim.Config.Game.Businesses.Types.Count; i++)
            {
                sim.State.Township.Exit.HasSold(sim.Config.Game.Businesses.Types[i].Id, sim.State.Clock.SimTime - 3600);
                SheetVm any = BusinessResearchSheet.Build(ctx, i);
                Assert.That(any.Lines[0].Banner && any.Lines[0].Label.StartsWith("You sold "), Is.True, sim.Config.Game.Businesses.Types[i].Id);
                Assert.That(any.Lines.Select(l => l.Action).Concat(any.Actions).Any(a => a != null && a.Enabled && (a.Id.StartsWith("plan") || a.Id.StartsWith("build") || a.Id.StartsWith("found"))), Is.False, sim.Config.Game.Businesses.Types[i].Id + ": nothing to build yet");
            }
        }

        [Test]
        public void TheReceiptSaysWhen()
        {
            Simulation sim = Situations.Managed();
            Business mill = Of(sim, "flour_mill");
            Assert.That(sim.Execute(new ListBusiness(sim.State.Clock.SimTime, mill.Id, true)).Accepted, Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + 26 * 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            long id = sim.State.Township.Exit.Sales.Last().Id;
            LineVm again = ExitSheet.Receipt(ctx, id).Lines.Single(l => l.Label == "Another flour mill");
            Assert.That((again.Value, again.Note), Is.EqualTo(("in " + ctx.Fmt.Duration(ExitRules.WaitLeft(sim, "flour_mill")), "The buyer asks a year of you. Any other kind you can open today.")));
            sim.State.Township.Exit.HasSold("flour_mill", sim.State.Clock.SimTime - 17 * 86400);
            Assert.That(ExitSheet.Receipt(ctx, id).Lines.Any(l => l.Label == "Another flour mill"), Is.False, "the year is over");
        }
    }
}
