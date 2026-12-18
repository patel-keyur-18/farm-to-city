using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Your lots in the town's bonds on screen (spec 040 §3.7, US-163, Preview 32; AC-10, AC-12, AC-15): the issue row's choice, the cards, the Debt tab, Your wealth, the lots sheet, the Whys and the away rows.</summary>
    public class YourBondViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static ViewContext Ctx(Simulation sim, int lots = 0)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            ctx.PayLots = lots;
            return ctx;
        }

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("bond."));
        }

        // The issue row: the junction's sheet offers lots, the chosen lots ride on the Issue action, and the card says what they cost.
        [Test]
        public void IssueChoiceAndCard()
        {
            Simulation sim = Situations.Estate();
            sim.State.Township.Road.Status = RoadStatus.Built;
            RoadWayRules.Mend(sim);
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 600_000_00), new Posting(Account.GiftsFromFounder, -600_000_00));
            sim.State.Treasury.Reports.Clear();
            for (int i = 0; i < 4; i++)
                sim.State.Treasury.Reports.Add(new TreasuryReport { Period = i, Balances = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Account, long>> { new System.Collections.Generic.KeyValuePair<Account, long>(Account.GrantUntied, -300_000_00) }, Rows = Enumerable.Range(0, TreasuryState.Departments).Select(d => new DepartmentRow()).ToList() });
            sim.State.Treasury.RatingPoints = 6;
            int tile = HighwayRules.Def(sim).Tile;
            SheetVm none = FieldSheets.ForTile(Ctx(sim), tile);
            LineVm tabs = none.Lines.Single(l => l.Tabs != null && l.Tabs[0].Label == "None");
            Assert.That(tabs.Tabs.Select(t => t.Label), Is.EqualTo(new[] { "None", "2 lots", "4 lots" }.Concat(tabs.Tabs.Skip(3).Select(t => t.Label))));
            Assert.That(tabs.TabOn, Is.EqualTo("replace:lots:0"));
            Assert.That(tabs.Tabs.All(t => t.Opens.Value.Kind == "Tile" && t.Opens.Value.Id == tile), Is.True, "each chip reopens the junction's sheet with lots:N");
            Assert.That(YourBondSheet.LotsIn(tabs.Tabs[1].Opens.Value.Arg), Is.EqualTo(2));
            Assert.That(YourBondSheet.LotsIn("lots:max"), Is.EqualTo(int.MaxValue));

            ViewContext ctx = Ctx(sim, 4);
            SheetVm four = FieldSheets.ForTile(ctx, tile);
            Assert.That(four.Lines.Single(l => l.Tabs != null && l.Tabs[0].Label == "None").TabOn, Is.EqualTo("replace:lots:4"));
            ActionVm issue = four.Lines.Where(l => l.Action != null && l.Action.Id == "bond:24").Select(l => l.Action).Single();
            Command c = issue.Create(Now(sim));
            Assert.That(((CommissionWorks)c).Lots, Is.EqualTo(4));
            ConfirmCardVm card = ConfirmCards.For(ctx, c);
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("You buy").And.Contain("Your coupon").And.Contain("Your cash after"));
            Assert.That(card.GoLabel, Is.EqualTo("Borrow and buy 4 lots"));
            Assert.That(card.Warning, Does.Contain("95%"));
            // Without lots the card and the label are the town's own.
            ConfirmCardVm plain = ConfirmCards.For(Ctx(sim), ((CommissionWorks)FieldSheets.ForTile(Ctx(sim), tile).Lines.Where(l => l.Action != null && l.Action.Id == "bond:24").Select(l => l.Action).Single().Create(Now(sim))));
            Assert.That(plain.Rows.Select(r => r.Label), Does.Not.Contain("You buy"));
            Assert.That(plain.GoLabel, Does.StartWith("Borrow "));
        }

        // The Debt tab, Your wealth and the lots sheet once lots are held.
        [Test]
        public void HeldLots()
        {
            Simulation sim = Situations.Bonds();
            ViewContext ctx = Ctx(sim);
            TownDebt d = sim.State.Treasury.Debts.Single();
            Assert.That(YourBondRules.Held(sim, d.Id), Is.EqualTo(4));

            SheetVm debt = TreasurySheet.Build(ctx, TreasurySheet.DebtTab);
            Assert.That(debt.Lines.Select(l => l.Label), Does.Contain("You hold 4 lots · 40,000 coins"));
            LineVm row = debt.Lines.Single(l => (l.Label ?? "").StartsWith("You hold"));
            Assert.That(row.Action.Label, Is.EqualTo("Your lots"));
            Assert.That(row.Note, Does.StartWith("lots open"));
            Words(ctx, debt);

            SheetVm wealth = MoneySheet.Build(ctx, MoneySheet.Wealth);
            Assert.That(wealth.Lines.Select(l => l.Label), Does.Contain("Town bonds you hold"));
            Assert.That(wealth.Lines.Select(l => l.Label), Does.Contain("Town bonds you hold"), string.Join(" | ", wealth.Lines.Select(l => l.Label)));
            LineVm held = wealth.Lines.Single(l => (l.Label ?? "").StartsWith("Highway junction bond · 4 lots"));
            Assert.That(held.Value, Is.EqualTo("40,000 coins"));
            Words(ctx, wealth);
            Assert.That(HubSheet.Classes(Reporting.NetWorth(sim)).Any(c => c.Key == "bonds" && c.Value == 40_000_00), Is.True);

            int most = YourBondRules.CanBuyMost(sim, d.Borrowed, 4);
            Assert.That(most, Is.GreaterThan(1));
            SheetVm lots = YourBondSheet.Build(ctx, d.Id, null);
            Assert.That(lots.Title, Is.EqualTo("Your lots · Highway junction bond"));
            Assert.That(lots.Lines.Select(l => l.Label), Does.Contain("The most you can hold").And.Contain("Buy " + most + " lots").And.Contain("Sell 4 lots"));
            Words(ctx, lots);
            ActionVm buy = lots.Lines.Single(l => l.Label == "Buy " + most + " lots").Action;
            ConfirmCardVm buyCard = ConfirmCards.For(ctx, buy.Create(Now(sim)));
            Assert.That((buyCard.Title, buyCard.Hold), Is.EqualTo(("Buy " + most + " lots?", false)));
            Assert.That(buyCard.GoLabel, Is.EqualTo("Buy " + most + " lots for " + ctx.Fmt.Coins(most * 10_000_00)));
            Assert.That(buyCard.Rows.Select(r => r.Label), Does.Contain("You will hold").And.Contain("Your coupon"));
            ActionVm sell = lots.Lines.Single(l => l.Label == "Sell 4 lots").Action;
            ConfirmCardVm sellCard = ConfirmCards.For(ctx, sell.Create(Now(sim)));
            Assert.That((sellCard.Title, sellCard.Hold), Is.EqualTo(("Sell 4 lots?", true)));
            Assert.That(sellCard.Rows.Select(r => r.Label), Does.Contain("You get").And.Contain("You lose against face value").And.Contain("Your coupon stops"));
            Assert.That(sellCard.GoLabel, Does.StartWith("Hold to sell"));
            // A chip changes the sell row in place.
            SheetVm one = YourBondSheet.Build(ctx, d.Id, "max:1");
            Assert.That(lots.Lines.Where(l => l.Tabs != null).SelectMany(l => l.Tabs).All(t => t.Opens.Value.Kind == YourBondSheet.Kind && t.Opens.Value.Id == d.Id), Is.True, "a chip reopens this bond's sheet");
            Assert.That(one.Lines.Select(l => l.Label), Does.Contain("Sell 1 lot"));
            // After the first season lots can only be sold.
            sim.AdvanceTo(Now(sim) + 4 * 86_400);
            SheetVm later = YourBondSheet.Build(Ctx(sim), d.Id, null);
            Assert.That(later.Lines.Select(l => l.Label), Does.Not.Contain("Buy " + most + " lots"));
            Assert.That(later.Lines.Any(l => (l.Label ?? "").StartsWith("Sell ")), Is.True);
            Assert.That(TreasurySheet.Build(Ctx(sim), TreasurySheet.DebtTab).Lines.Single(l => (l.Label ?? "").StartsWith("You hold")).Action.Label, Is.EqualTo("Lots"));
        }

        // The close's away card names the coupon, and the season page lists it with the savings' interest.
        [Test]
        public void AwayAndSeasonPage()
        {
            Simulation sim = Situations.Bonds();
            sim.DrainEvents();
            sim.AdvanceTo(Now(sim) + 4 * 86_400);
            var events = sim.DrainEvents();
            Assert.That(events.OfType<Sim.Core.Events.YourBondPaid>().Count(), Is.EqualTo(1));
            long coupon = events.OfType<Sim.Core.Events.YourBondPaid>().Single().Coupon;
            Assert.That(coupon, Is.GreaterThan(0));
            ViewContext ctx = Ctx(sim);
            long now = Now(sim);
            var away = new System.Collections.Generic.List<Sim.Core.Events.SimEvent>
            {
                new Sim.Core.Events.YourBondPaid(now, coupon, 20_000_00),
                new Sim.Core.Events.AwayAdvanceCompleted(now, now - 72 * 3600, now, 72 * 3600, 72 * 3600, false),
            };
            AwayCard.Vm card = AwayCard.Build(ctx, away);
            Assert.That(card.Lines.Select(l => l.Label), Does.Contain("Your town bonds paid you").And.Contain("A town bond ended: your lots came back"));
            Assert.That(card.Lines.Single(l => l.Label == "A town bond ended: your lots came back").Value, Is.EqualTo("20,000 coins"));
            Assert.That(sim.State.Finance.Reports.Last().ByAccount.Any(a => a.Key == Account.InterestOnTownBonds && a.Value == coupon), Is.True, "in the season's other income");
            Assert.That(Sim.Core.Finance.Hub.Passive(sim, out _, out long interest, out _), Is.GreaterThanOrEqualTo(coupon));
            Assert.That(interest, Is.GreaterThanOrEqualTo(coupon), "your coupons count like savings interest");
            WhyTests.AssertWords("away", WhyView.Build(ctx, "away", (long)AwayRow.Bonds));
        }
    }
}
