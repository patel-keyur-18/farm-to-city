using Sim.Core.Business;

namespace Sim.View.Views
{
    /// <summary>The Businesses hub's numbers (spec 030 §3.3): a total adds its rows; a row's profit is its Books line, season so far.</summary>
    public static partial class WhyView
    {
        /// <summary>Profit this season: id 0 the total with a row for each business, otherwise one business's lines.</summary>
        private static WhyVm HubProfit(ViewContext ctx, long id)
        {
            var sim = ctx.Sim;
            if (id == 0)
            {
                WhyVm all = New(ctx, "why.hubProfit.title", Money(ctx, BusinessHub.TotalProfit(sim)));
                foreach (Business b in BusinessHub.Listed(sim))
                    all.Rows.Add(new WhyRowVm(BusinessWords.Name(ctx, BusinessRules.TypeOf(sim, b)), Money(ctx, BusinessHub.Profit(sim, b))));
                Text(all, ctx, "why.hubProfit.each");
                all.Footnote = ctx.Strings.Get("why.hubProfit.lesson");
                return all;
            }
            Business one = BusinessOf(ctx, id);
            WhyVm vm = New(ctx, "why.hubProfit.rowTitle", Money(ctx, BusinessHub.Profit(sim, one)), "name", BusinessWords.Name(ctx, BusinessRules.TypeOf(sim, one)));
            BusinessReport r = BusinessBooks.Report(one, sim.Period);
            long Line(int l) { return BusinessBooksSheet.Amount(r, l); }
            var type = BusinessRules.TypeOf(sim, one);
            Row(vm, ctx, BusinessWords.Key(ctx, "why.books.rowIncome", type), Money(ctx, Line(BusinessBooksSheet.Fees) + Line(BusinessBooksSheet.Sales) + Line(BusinessBooksSheet.MilkSales)));
            Row(vm, ctx, BusinessWords.Key(ctx, "why.books.rowGoods", type), "−" + Money(ctx, Line(BusinessBooksSheet.Goods) + Line(BusinessBooksSheet.Feed) + Line(BusinessBooksSheet.Vet)));
            long running = Line(BusinessBooksSheet.Wages) + Line(BusinessBooksSheet.Power) + Line(BusinessBooksSheet.Repairs)
                + Line(BusinessBooksSheet.Depreciation) + Line(BusinessBooksSheet.Interest) + Line(BusinessBooksSheet.Rent) + Line(BusinessBooksSheet.Selling);
            Row(vm, ctx, "why.books.rowRunning", "−" + Money(ctx, running));
            // Marketing, bad debt, tax and losses on sales are in the profit too: one more row so the rows add up to the headline (review, 2026-11-26).
            long other = Line(BusinessBooksSheet.Margin) - running - BusinessHub.Profit(sim, one);
            if (other != 0) Row(vm, ctx, "why.hubProfit.rowOther", (other > 0 ? "−" : "") + Money(ctx, System.Math.Abs(other)));
            Text(vm, ctx, "why.hubProfit.row");
            vm.Footnote = ctx.Strings.Get("why.hubProfit.lesson");
            return vm;
        }

        /// <summary>What a business earned this season: what came in and each daily cost, by name; the pay and rent paid ahead are the next figure.</summary>
        private static WhyVm BusinessEarned(ViewContext ctx, long id)
        {
            Business b = BusinessOf(ctx, id);
            BusinessReport r = BusinessBooks.Report(b, ctx.Sim.Period);
            BusinessEarnings.Season(r, out long earned, out long _, out long _);
            WhyVm vm = New(ctx, "why.businessEarned.title", Money(ctx, earned * Sim.Core.Finance.Money.Coin));
            foreach (var kv in r.Balances)
            {
                var g = Sim.Core.Finance.Accounts.GroupOf(kv.Key);
                if (g != Sim.Core.Finance.AccountGroup.Income && g != Sim.Core.Finance.AccountGroup.Expenses || kv.Key == Sim.Core.Finance.Account.HiredLabour || kv.Key == Sim.Core.Finance.Account.Rent) continue;
                vm.Rows.Add(new WhyRowVm(kv.Key == Sim.Core.Finance.Account.TransportAndSelling ? BusinessBooksSheet.Label(ctx, b, BusinessBooksSheet.Selling) : ctx.Strings.Get("account." + kv.Key), Signed(ctx, -kv.Value)));
            }
            Text(vm, ctx, "why.businessEarned.text");
            return vm;
        }

        /// <summary>The season's pay and pitch rent: paid ahead, so a season starts below zero.</summary>
        private static WhyVm BusinessPay(ViewContext ctx, long id)
        {
            Business b = BusinessOf(ctx, id);
            BusinessReport r = BusinessBooks.Report(b, ctx.Sim.Period);
            long pay = r.Balance(Sim.Core.Finance.Account.HiredLabour), rent = r.Balance(Sim.Core.Finance.Account.Rent);
            WhyVm vm = New(ctx, "why.businessPay.title", Money(ctx, pay + rent));
            Row(vm, ctx, "why.businessPay.pay", Money(ctx, pay));
            if (rent != 0) Row(vm, ctx, "why.businessPay.rent", Money(ctx, rent));
            Text(vm, ctx, "why.businessPay.text");
            return vm;
        }

        /// <summary>Cash in your businesses: the total, a row for each business's own cash.</summary>
        private static WhyVm HubCash(ViewContext ctx, long id)
        {
            var sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.hubCash.title", Money(ctx, BusinessHub.TotalCash(sim)));
            foreach (Business b in BusinessHub.Listed(sim))
                vm.Rows.Add(new WhyRowVm(BusinessWords.Name(ctx, BusinessRules.TypeOf(sim, b)), Money(ctx, b.Ledger.Cash)));
            Text(vm, ctx, "why.hubCash.own");
            vm.Footnote = ctx.Strings.Get("why.hubCash.lesson");
            return vm;
        }
    }
}
