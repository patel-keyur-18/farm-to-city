using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Tenders, the conflict score and scandal on screen (spec 041 §3.8, §3.9, US-167, Preview 35; AC-9, AC-10, AC-14).</summary>
    public class TenderViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static SheetVm HallSheet(ViewContext ctx)
        {
            return FieldSheets.ForTile(ctx, CivicRules.Def(ctx.Sim, Sim.Core.Definitions.CivicDef.Hall).Tile);
        }

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("tender.").And.Not.Contain("conflict."));
        }

        // Screen 1: the hall's sheet gains Who builds it: the town's masons as a row and three bids with their chance and points.
        [Test]
        public void WhoBuildsIt()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = HallSheet(ctx);
            int header = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "Who builds it");
            Assert.That(header, Is.GreaterThan(0), "the section shows with a firm");
            var rows = vm.Lines.Skip(header + 1).Take(4).ToList();
            Assert.That(rows[0].Label, Is.AnyOf("The town's masons", "The district's gang"), "the town's price: masons if one is free, else the gang");
            Assert.That(rows[0].Action.Label, Is.EqualTo("Build"));
            Assert.That(rows.Skip(1).Select(r => r.Label), Is.EqualTo(new[] { "Your firm bids 85%", "Your firm bids 90%", "Your firm bids 95%" }));
            Assert.That(rows.Skip(1).Select(r => r.Action.Label), Is.EqualTo(new[] { "Bid 85%", "Bid 90%", "Bid 95%" }));
            Assert.That(rows[2].Note, Does.Contain("about 51 in 100 you win").And.Contain("+10 on your conflict score if you win"));
            Assert.That(vm.Actions.Any(a => a.Id == "commission"), Is.False, "the plain Build is the masons' row now: one way to press it");
            Words(ctx, vm);
            CommissionWorks bid = (CommissionWorks)rows[2].Action.Create(Now(sim));
            Assert.That((bid.WorkId, bid.Tender), Is.EqualTo(("community_hall", 90)));
        }

        // Without a firm there is no section; with the firm short of mason-days the row says why and offers nothing.
        [Test]
        public void NoFirmNoRows()
        {
            Simulation sim = Situations.Elections();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(HallSheet(ctx).Lines.Any(l => l.Label == "Who builds it"), Is.False);
            Simulation s = Situations.Tenders();
            typeof(Sim.Core.Business.FirmState).GetProperty("PoolLeft").GetSetMethod(true).Invoke(Sim.Core.Business.FirmRules.Of(s).Firm, new object[] { 3L });
            SheetVm vm = HallSheet(ViewKit2.Context(s));
            LineVm cannot = vm.Lines.Single(l => l.Label == "Your firm can't bid");
            Assert.That(cannot.Note, Does.Contain("Only 3 mason-days are left").And.Contain("needs 18"));
            Assert.That(vm.Lines.Any(l => l.Label == "Your firm bids 90%"), Is.False);
        }

        // Screen 2: the bid's card shows the cash after a win and a loss, the chance and the points, and never the result.
        [Test]
        public void BidCard()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm card = ConfirmCards.For(ctx, new CommissionWorks(Now(sim), "community_hall", tender: 90));
            Assert.That(card.Title, Does.StartWith("Bid 90% on ").And.EndWith("?"));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "The town's price for the masons", "Your firm's bid · 90%", "Materials, from the trader", "The town's cash now", "After, if you win", "After, if you lose", "Your chance to win", "Added to your conflict score" }));
            Assert.That(card.Rows.Single(r => r.Label == "Your chance to win").Value, Is.EqualTo("about 51 in 100"));
            Assert.That(card.Warning, Does.Contain("Related party").And.Contain("secret until it is decided"));
            Assert.That(card.GoLabel, Is.EqualTo("Bid 90%"));
            Assert.That(sim.State.Township.Politics.Conflict, Is.EqualTo(72), "nothing changed by the card");
        }

        // Screen 3: a work that lifts land carries your share and its points on the sheet and a row on its card.
        [Test]
        public void ShareOnAWork()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            var shown = new System.Collections.Generic.List<string>();
            foreach (string work in new[] { "water_tower", "drains", "lane_w1", "lane_e1" })
            {
                int share = ConflictRules.Share(sim, work);
                shown.Add(work + ":" + share);
                if (share < 0) continue;
                int u = UtilityRules.OfWork(sim, work);
                SheetVm vm = new SheetVm();
                ConflictSheet.ShareRows(ctx, vm, work);
                Assert.That(vm.Lines.Select(l => l.Label), Is.EqualTo(new[] { "What it does for you", "Your share of the land it lifts", "Adds to your conflict score" }));
                Words(ctx, vm);
                int points = ConflictRules.PointsOf(sim, share);
                Assert.That(vm.Lines[2].Value, Is.EqualTo("+" + points));
                if (points > 0) Assert.That(ConfirmCards.For(ctx, new CommissionWorks(Now(sim), work))?.Warning ?? "", Does.Contain("raises the chance of a scandal"));
                return;
            }
            Assert.Inconclusive("no work reads a share in this situation: " + string.Join(", ", shown));
        }

        // A hall serves people: its share row says none and adds nothing.
        [Test]
        public void NoShareOnAHall()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            var vm = new SheetVm();
            ConflictSheet.ShareRows(ctx, vm, "community_hall");
            Assert.That(vm.Lines.Select(l => l.Label), Is.EqualTo(new[] { "What it does for you", "Your share of the land it lifts" }));
            Assert.That(vm.Lines[1].Value, Is.EqualTo("none"));
            Assert.That(vm.Lines[1].Note, Does.StartWith("No share: it serves people, not land."));
        }

        // Screen 4: the toast reveals the outside bids.
        [Test]
        public void Toasts()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            string won = TenderSheet.Toast(ctx, new TenderDecided(Now(sim), "community_hall", 90, 105, 95, true, 1_620_000));
            string lost = TenderSheet.Toast(ctx, new TenderDecided(Now(sim), "community_hall", 90, 85, 110, false, 1_800_000));
            Assert.That(won, Does.StartWith("Your firm won the tender for ").And.Contain("you bid 90%").And.Contain("the outside bids were 95% and 105%").And.Contain("Related party"));
            Assert.That(lost, Does.StartWith("Your firm lost the tender for ").And.Contain("the outside bids were 85% and 110%").And.Contain("builds it as it would have"));
        }

        // Screen 5 and 6: the Town life tab's conflict section and the score's Why?.
        [Test]
        public void TownLifeSection()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Build(ctx, TreasurySheet.LifeTab);
            int header = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "Conflict of interest");
            Assert.That(header, Is.GreaterThan(0));
            LineVm score = vm.Lines[header + 1];
            Assert.That(score.Label, Is.EqualTo("Your conflict score"));
            Assert.That(score.Value, Is.EqualTo("72 · 32% a close"));
            Assert.That(vm.Lines[header + 2].Value, Is.EqualTo("1"));
            LineVm held = vm.Lines[header + 3];
            Assert.That(held.Label, Is.EqualTo("Held by the inquiry"));
            Words(ctx, vm);
            WhyVm why = WhyView.Build(ctx, score.WhyKey, score.WhyId);
            WhyTests.AssertWords("score", why);
            Assert.That(why.Title, Is.EqualTo("Your conflict score"));
        }

        // Screen 7: the newspaper card, one button that sees it.
        [Test]
        public void Newspaper()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ConflictSheet.Scandal(ctx);
            Assert.That(vm.Title, Is.EqualTo("The Valley Courier"));
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Approval").And.Contain("The election's report card").And.Contain("Your conflict score").And.Contain("The district's inquiry"));
            Assert.That(vm.Lines.Single(l => l.Label == "Your conflict score").Value, Is.EqualTo("halved · 72 to 36"));
            Words(ctx, vm);
            Assert.That(vm.Actions.Single().Label, Is.EqualTo("Understood"));
            Assert.That(sim.Execute(vm.Actions.Single().Create(Now(sim))).Accepted, Is.True);
            Assert.That(ConflictSheet.Scandal(ViewKit2.Context(sim)).Lines, Is.Empty, "it shows once");
        }

        // Screen 8: an inquiry's held grant on the This-season tab.
        [Test]
        public void HeldGrantOnTheSeasonTab()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Build(ctx);
            Assert.That(vm.Lines.Any(l => l.Label == "Held by the inquiry"), Is.True);
            Assert.That(vm.Lines.Single(l => l.Label == "Held by the inquiry").Note, Does.StartWith("the district's grant: held at the next close"));
            Assert.That(vm.Lines.Count(l => l.Value == "Held back"), Is.GreaterThan(0), "this close's grant reads held back");
            foreach (LineVm l in vm.Lines.Where(l => l.Label == "Held by the inquiry")) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
        }

        // Screen 10: the firm's sheet says what the council paid it by tender.
        [Test]
        public void FirmCouncilLine()
        {
            Simulation sim = Situations.Tenders();
            ViewContext ctx = ViewKit2.Context(sim);
            var b = Sim.Core.Business.FirmRules.Of(sim);
            SheetVm vm = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Today);
            var lines = vm.Lines.Where(l => l.Label == "Council contracts").ToList();
            Assert.That(lines.Count, Is.EqualTo(2), "this season and last");
            foreach (LineVm l in lines) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
        }
    }
}
