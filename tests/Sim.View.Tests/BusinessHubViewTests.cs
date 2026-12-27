using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 030 §3.3, §7.1, §7.2 (US-267, Preview 23, redrawn as Preview 67): the Businesses hub and its HUD button.</summary>
    public class BusinessHubViewTests
    {
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        private static Business Of(Simulation sim, string type) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == type); }

        // AC-7: the totals are the sum of the rows, and each row's profit is its Books' season so far.
        [Test]
        public void Hub()
        {
            Simulation sim = Situations.Shops();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm hub = BusinessHub.Build(ctx), money = BusinessHub.Build(ctx, BusinessHub.CashTab);
            var rows = BusinessHub.Listed(sim);
            Assert.That(rows.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(hub.Tabs.Select(t => t.Label), Is.EqualTo(new[] { "Profit this season", "Cash" }));
            long profits = 0, cash = 0;
            foreach (Business b in rows)
            {
                long profit = Sim.View.Text.Formatter.WholeCoins(BusinessBooks.NetProfit(BusinessBooks.Report(b, sim.Period))), held = Sim.View.Text.Formatter.WholeCoins(b.Ledger.Cash);
                profits += profit; cash += held;
                LineVm row = hub.Lines.Single(l => l.WhyKey == "hubProfit" && l.WhyId == b.Id), take = money.Lines.Single(l => l.WhyKey == "businessCash" && l.WhyId == b.Id);
                Assert.That(row.Value, Is.EqualTo(ctx.Fmt.Integer(profit)));
                Assert.That(row.Action.Id, Is.EqualTo("see:" + b.Id));
                Assert.That(take.Value, Is.EqualTo(ctx.Fmt.Integer(held)));
                Assert.That(take.Action.Opens.Value.Kind, Is.EqualTo("BusinessCash"), "Take out opens the amounts sheet");
            }
            Assert.That(hub.Lines.Single(l => l.WhyKey == "hubProfit" && l.WhyId == 0).Value, Is.EqualTo(ctx.Fmt.Integer(profits)), "the total is the rows shown, to the coin");
            Assert.That(money.Lines.Single(l => l.WhyKey == "hubCash").Value, Is.EqualTo(ctx.Fmt.Integer(cash)));
        }

        // Finding C2 (ADR 0326, Preview 67 A): one row a business under the total, those that need you first, Start a business last; under a profit below zero, why.
        [Test]
        public void OneRowEach_NeedsYouFirst()
        {
            Simulation sim = Situations.Shops();
            Business last = BusinessHub.Listed(sim).Last(b => b.Worker != WorkerKind.None && b.Worker != WorkerKind.Founder);
            Ok(sim, new LetWorkerGo(sim.State.Clock.SimTime, last.Id));
            ViewContext ctx = ViewKit2.Context(sim);
            var rows = BusinessHub.Listed(sim);
            foreach (string tab in new[] { BusinessHub.ProfitTab, BusinessHub.CashTab })
            {
                var lines = BusinessHub.Build(ctx, tab).Lines;
                Assert.That(lines[0].Total, Is.True);
                Assert.That(lines.Skip(1).Take(rows.Count).Select(l => l.WhyId), Is.EquivalentTo(rows.Select(b => b.Id)), "one row each");
                Assert.That(lines[1].WhyId, Is.EqualTo(last.Id), "it needs you");
            }
            var profit = BusinessHub.Build(ctx).Lines;
            Assert.That(profit.Count, Is.EqualTo(rows.Count + 2));
            Assert.That(profit.Last().Action.Id, Is.EqualTo("start"));
            Assert.That(profit[0].Label, Is.EqualTo("All " + rows.Count + " businesses"));
            foreach (Business b in rows.Where(b => b != last && b.Status == BusinessStatus.Open))
            {
                BusinessReport r = BusinessBooks.Report(b, sim.Period);
                LineVm row = profit.Single(l => l.WhyId == b.Id && l.WhyKey == "hubProfit");
                if (BusinessBooks.NetProfit(r) < 0 && r.Balance(Sim.Core.Finance.Account.HiredLabour) > 0) Assert.That(row.ValueNote, Is.AnyOf("pay still to cover", "pay not covered", "losing money"), row.Label);
            }
        }

        // AC-17: every number on the hub has a Why? in words.
        [Test]
        public void HubWhys()
        {
            Simulation sim = Situations.Shops();
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in BusinessHub.Build(ctx).Lines.Concat(BusinessHub.Build(ctx, BusinessHub.CashTab).Lines).Where(l => l.WhyKey != null))
            {
                Assert.That(WhyView.Has(l.WhyKey), Is.True, l.WhyKey);
                WhyTests.AssertWords(l.WhyKey + " " + l.WhyId + " / " + l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            }
        }

        // AC-8: a business with nobody working it needs you: the ! row, the tag and the HUD badge say so; fixing it clears them.
        [Test]
        public void HubNeedsYou()
        {
            Simulation sim = Situations.Shops();
            ViewContext ctx = ViewKit2.Context(sim);
            Business tea = Of(sim, "tea_stall");
            Assert.That(BusinessHub.NeedsCount(sim), Is.EqualTo(0));
            Assert.That(HudView.Build(ctx).BusinessesBadge, Is.EqualTo(0));
            Assert.That(HudView.Build(ctx).HasBusinesses, Is.True);

            Ok(sim, new LetWorkerGo(sim.State.Clock.SimTime, tea.Id));
            Assert.That(BusinessHub.NeedsCount(sim), Is.EqualTo(1));
            Assert.That(HudView.Build(ctx).BusinessesBadge, Is.EqualTo(1));
            SheetVm hub = BusinessHub.Build(ctx);
            Assert.That(hub.Lines.Count(l => l.Tag == "Needs you"), Is.EqualTo(1));
            Assert.That(hub.Lines.Single(l => l.Tag == "Needs you").Note, Is.EqualTo("Nobody works here: hire someone"));
        }

        // Take out is closed, with its reason, for a business with nothing to take; a business being built is listed after the open ones.
        [Test]
        public void TakeOutAndOrder()
        {
            Simulation sim = Situations.Shops();
            ViewContext ctx = ViewKit2.Context(sim);
            Business tea = Of(sim, "tea_stall");
            LineVm row = BusinessHub.Build(ctx, BusinessHub.CashTab).Lines.First(l => l.Action != null && l.Action.Id == "take:" + tea.Id);
            ActionVm take = row.Action;
            Assert.That(take.Enabled, Is.EqualTo(BusinessBooks.Drawable(tea) > 0));
            Assert.That(row.Note, Is.EqualTo(take.Enabled ? null : "Nothing to take out yet."));
            var ids = BusinessHub.Listed(sim).Select(b => b.Status).ToList();
            Assert.That(ids.SkipWhile(x => x == BusinessStatus.Open).All(x => x == BusinessStatus.Building), Is.True, "open first, then being built");
        }

        // The button is not there before a first business.
        [Test]
        public void ButtonWaitsForABusiness()
        {
            Simulation sim = ViewKit.NewGame();
            Assert.That(BusinessHub.Shown(sim), Is.False);
            Assert.That(HudView.Build(ViewKit2.Context(sim)).HasBusinesses, Is.False);
        }
    }
}
