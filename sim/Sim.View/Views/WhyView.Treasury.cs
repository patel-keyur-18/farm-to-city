using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The town treasury's <em>Why?</em>s (spec 021 §3.2): every number, with the movements or figures behind it. Never an "other" row.</summary>
    public static partial class WhyView
    {
        private static TreasuryState Town(ViewContext ctx) { return ctx.Sim.State.Treasury; }

        private static WhyVm TreasuryBalance(ViewContext ctx, long id)
        {
            TreasuryState st = Town(ctx);
            WhyVm vm = New(ctx, "why.treasury.balance.title", Money(ctx, st.Cash));
            foreach (JournalEntry e in st.Ledger.Entries)
            {
                if (e.Period < ctx.Sim.Period - 1) continue; // this season and the one before: the book of what moved the balance lately
                long cash = 0;
                foreach (Posting p in e.Postings) if (p.Account == Account.Cash) cash += p.Amount;
                if (cash != 0) vm.Rows.Add(new WhyRowVm(EntryLine(ctx, e), Signed(ctx, cash)));
            }
            Text(vm, ctx, "why.treasury.balance.text");
            return vm;
        }

        private static string Signed(ViewContext ctx, long v) { return v > 0 ? "+" + Money(ctx, v) : v < 0 ? "−" + Money(ctx, -v) : Money(ctx, 0); }

        /// <summary>"Day 12 · District grant, untied": when, what and from or to whom.</summary>
        private static string EntryLine(ViewContext ctx, JournalEntry e)
        {
            long day = e.SimTime % ctx.Sim.Clock.SecondsPerSeason / Sim.Core.Definitions.ClockDef.SecondsPerDay + 1;
            return ctx.Strings.Get("why.treasury.entry", "season", FieldSheets.SeasonName(ctx, e.Period), "day", ctx.Fmt.Integer(day), "what", EntryName(ctx, e));
        }

        private static string EntryName(ViewContext ctx, JournalEntry e)
        {
            var s = ctx.Strings;
            string r = e.Reference ?? "";
            int colon = r.IndexOf(':');
            string kind = colon < 0 ? r : r.Substring(0, colon);
            switch (kind)
            {
                case "line": return s.Get("treasury.line." + r.Substring(5).Replace(":2", ""));
                case "business": return s.Get("why.treasury.fromShop", "n", r.Substring(9));
                case "works": return WorkEntry(ctx, r.Substring(6));
                case "tax": return s.Get("why.treasury.tax", "who", Payer(ctx, r.Substring(4)));
                case "fee": return s.Get("why.treasury.fee." + r.Substring(4));
                case "founder": return s.Get("why.treasury.gift");
                default: return s.Get(e.DescriptionKey.StartsWith("ledger.townGrantUntied") ? "account.GrantUntied" : e.DescriptionKey.StartsWith("ledger.townGrantTied") ? "account.GrantTied" : "account.StartUpGrant");
            }
        }

        /// <summary>A work the town built or wears down, by its name: a road, a lane section, or the building.</summary>
        private static string WorkEntry(ViewContext ctx, string id)
        {
            var s = ctx.Strings;
            if (id.StartsWith("lane_", System.StringComparison.Ordinal)) return s.Get("why.treasury.workLane");
            if (id.StartsWith("avenue_", System.StringComparison.Ordinal)) return s.Get("why.treasury.workAvenue", "road", s.Get("road." + id.Substring(7)).ToLowerInvariant());
            if (id.StartsWith("road_", System.StringComparison.Ordinal)) return s.Get("why.treasury.workRoad", "road", s.Has("road." + id.Substring(5)) ? s.Get("road." + id.Substring(5)) : s.Get("tender.road"));
            return Sim.Core.Town.UtilityRules.OfWork(ctx.Sim, id) >= 0 || s.Has("build.kind." + id) ? DebtSheet.Work(ctx, id) : s.Get("why.treasury.workOther");
        }

        /// <summary>A tax's or fee's payer in words: you, the old village, a business of yours or a village shop.</summary>
        private static string Payer(ViewContext ctx, string payer)
        {
            Simulation sim = ctx.Sim;
            if (payer == "you") return ctx.Strings.Get("why.treasury.payerYou");
            if (payer == "cohort") return ctx.Strings.Get("why.treasury.payerCohort");
            if (payer.StartsWith("business:") && long.TryParse(payer.Substring(9), out long id) && sim.State.Businesses?.Find(id) is Sim.Core.Business.Business b)
                return BusinessWords.Name(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, b));
            if (payer.StartsWith("shop:") && sim.State.Shops != null)
                foreach (Sim.Core.Business.Rival r in sim.State.Shops.All())
                    if ((r.Newcomer ? "shop:newcomer:" + r.OpenedAt : "shop:" + r.Id) == payer) return ShopWords.Rival(ctx, r);
            return ctx.Strings.Get("why.treasury.payerShop");
        }

        private static WhyVm TreasuryUntied(ViewContext ctx, long id)
        {
            Simulation_(ctx, out TreasuryDef d);
            TreasuryRules.GrantsNow(ctx.Sim, out long untied, out _, out _);
            WhyVm vm = New(ctx, "why.treasury.untied.title", Money(ctx, untied));
            Row(vm, ctx, "why.treasury.residents", ctx.Fmt.Integer(TreasuryRules.Residents(ctx.Sim)));
            Row(vm, ctx, "why.treasury.perResident", Money(ctx, Sim.Core.Market.MarketRules.Indexed(ctx.Sim, d.GrantUntied)));
            Text(vm, ctx, "why.treasury.untied.text");
            return vm;
        }

        private static WhyVm TreasuryTied(ViewContext ctx, long id)
        {
            Simulation_(ctx, out TreasuryDef d);
            TreasuryRules.GrantsNow(ctx.Sim, out _, out long tied, out long withheld);
            WhyVm vm = New(ctx, "why.treasury.tied.title", Money(ctx, tied));
            Row(vm, ctx, "why.treasury.residents", ctx.Fmt.Integer(TreasuryRules.Residents(ctx.Sim)));
            Row(vm, ctx, "why.treasury.perResident", Money(ctx, Sim.Core.Market.MarketRules.Indexed(ctx.Sim, d.GrantTied)));
            Row(vm, ctx, "why.treasury.clinic", ctx.Strings.Get(TreasuryRules.ClinicStaffed(ctx.Sim) ? "why.treasury.clinicYes" : "why.treasury.clinicNo"));
            if (withheld > 0) Row(vm, ctx, "why.treasury.withheld", Money(ctx, withheld));
            Text(vm, ctx, "why.treasury.tied.text");
            return vm;
        }

        private static void Simulation_(ViewContext ctx, out TreasuryDef d) { d = ctx.Sim.Config.Game.Treasury; }

        private static WhyVm TreasuryRents(ViewContext ctx, long id)
        {
            TreasuryState st = Town(ctx);
            WhyVm vm = New(ctx, "why.treasury.rents.title", Money(ctx, -st.Ledger.Balance(Account.PitchRents)));
            AccountRows(ctx, vm, st.Ledger, ctx.Sim.Period, Account.PitchRents);
            Text(vm, ctx, "why.treasury.rents.text");
            return vm;
        }

        private static WhyVm TreasuryGifts(ViewContext ctx, long id)
        {
            TreasuryState st = Town(ctx);
            if (id != 0) // another source that comes once
            {
                WhyVm once = New(ctx, "treasury.once." + (Account)id, Money(ctx, -st.Ledger.Balance((Account)id)));
                AccountRows(ctx, once, st.Ledger, ctx.Sim.Period, (Account)id);
                Text(once, ctx, "why.treasury.once." + (Account)id);
                return once;
            }
            WhyVm vm = New(ctx, "why.treasury.gifts.title", Money(ctx, -st.Ledger.Balance(Account.GiftsFromFounder)));
            AccountRows(ctx, vm, st.Ledger, ctx.Sim.Period, Account.GiftsFromFounder);
            if (vm.Rows.Count == 0) Text(vm, ctx, "why.treasury.noGifts");
            Text(vm, ctx, "why.treasury.gifts.text");
            return vm;
        }

        private static WhyVm TreasuryDept(ViewContext ctx, long id)
        {
            int dept = (int)id;
            TreasuryState st = Town(ctx);
            TreasuryDef d = ctx.Sim.Config.Game.Treasury;
            long needs = TreasuryRules.Needs(ctx.Sim, dept);
            WhyVm vm = New(ctx, "why.treasury.dept.title", Money(ctx, needs), "dept", TreasurySheet.Department(ctx, dept));
            foreach (LineDef l in d.Lines)
                if (l.Department == dept && TreasuryRules.LineActive(ctx.Sim, l))
                    vm.Rows.Add(new WhyRowVm(TreasurySheet.LineName(ctx, l), Money(ctx, TreasuryRules.LineAmount(ctx.Sim, l))));
            Row(vm, ctx, "why.treasury.budget", Money(ctx, st.Budget[dept]));
            Row(vm, ctx, "why.treasury.service", ctx.Fmt.Percent(st.Condition[dept]));
            if (st.Reports.Count > 0 && st.Reports[st.Reports.Count - 1].Rows[dept].Needs > 0) // last close: what it was paid against its budget
            {
                DepartmentRow last = st.Reports[st.Reports.Count - 1].Rows[dept];
                Row(vm, ctx, "why.treasury.lastBudget", Money(ctx, last.Budget));
                Row(vm, ctx, "why.treasury.lastNeeded", Money(ctx, last.Needs));
                Row(vm, ctx, "why.treasury.lastPaid", Money(ctx, last.Paid));
                vm.Rows.Add(new WhyRowVm(TreasurySheet.Variance(ctx, last, out _), ""));
            }
            Text(vm, ctx, "why.treasury.dept." + d.Departments[dept].Id);
            Text(vm, ctx, "why.treasury.dept.text");
            return vm;
        }

        /// <summary>The budget window (spec 021 §3.6): when it opens and what ignoring it does.</summary>
        private static WhyVm TreasuryWindow(ViewContext ctx, long id)
        {
            TreasuryState st = Town(ctx);
            WhyVm vm = New(ctx, "why.treasury.window.title", ctx.Strings.Get(st.Window == BudgetWindow.None ? "budget.stateLocked" : "budget.stateOpen"));
            Row(vm, ctx, "why.treasury.window.opens", ctx.Strings.Get("why.treasury.window.opensValue"));
            Row(vm, ctx, "why.treasury.window.revision", ctx.Strings.Get("why.treasury.window.revisionValue"));
            Row(vm, ctx, "why.treasury.window.until", ctx.Strings.Get("why.treasury.window.untilValue"));
            Row(vm, ctx, "why.treasury.window.ignore", ctx.Strings.Get("why.treasury.window.ignoreValue"));
            Text(vm, ctx, "why.treasury.window.text");
            return vm;
        }

        /// <summary>One policy (spec 022 §3.5): its cost and how it is worked out, its lag, who it helps, who pays and what it never does.</summary>
        private static WhyVm PolicyWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var p = (PolicyId)id;
            string key = PolicySheet.Key((int)id);
            WhyVm vm = New(ctx, "why.policy.title", PolicySheet.Name(ctx, (int)id));
            Row(vm, ctx, "why.policy.cost", PolicySheet.CostText(ctx, p, PolicyRules.Cost(sim, p)));
            Row(vm, ctx, "why.policy.how", s.Get("policy." + key + ".how", "n", ctx.Fmt.Integer(HowMany(sim, p))));
            Row(vm, ctx, "why.policy.lag", s.Plural("why.policy.lagValue", sim.Config.Game.Treasury.Policies.Lag[(int)id] + 1));
            Row(vm, ctx, "why.policy.helps", s.Get("policy." + key + ".helps", PolicySheet.Figures(ctx)));
            Row(vm, ctx, "why.policy.costs", s.Get("policy." + key + ".costs", PolicySheet.Figures(ctx)));
            Text(vm, ctx, "policy." + key + ".why", PolicySheet.Figures(ctx));
            return vm;
        }

        /// <summary>The pollution limits' two lines on the Policies tab (spec 042 §3.4, G18): what they keep and what they cost you, from the sources standing.</summary>
        private static WhyVm WhyPollutionLimits(ViewContext ctx, long id)
        {
            var s = ctx.Strings;
            SmokeRules.LimitsEffect e = SmokeRules.Limits(ctx.Sim);
            bool saves = id == PolicySheet.Saves;
            WhyVm vm = New(ctx, saves ? "why.pollutionLimits.savesTitle" : "why.pollutionLimits.costsTitle", saves ? Money(ctx, e.LandKept) : Money(ctx, e.ComplianceTotal));
            if (saves)
            {
                Row(vm, ctx, "why.pollutionLimits.acres", s.Plural("land.acres", e.YourAcres));
                Row(vm, ctx, "why.pollutionLimits.homes", ctx.Fmt.Integer(e.Homes));
                Row(vm, ctx, "why.pollutionLimits.cut", ctx.Fmt.Percent(ctx.Sim.Config.Game.Treasury.Policies.PollutionCut));
                Text(vm, ctx, "why.pollutionLimits.savesText");
            }
            else
            {
                foreach (var c in e.Compliance) Row(vm, ctx, "why.pollutionLimits.firm", Money(ctx, c.Value), "name", BusinessWords.Name(ctx, Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, c.Key)));
                Row(vm, ctx, "why.pollutionLimits.inspector", Money(ctx, e.Inspector));
                Text(vm, ctx, "why.pollutionLimits.costsText", "share", ctx.Fmt.Percent(ctx.Sim.Config.Game.Treasury.Policies.PollutionCompliance));
            }
            return vm;
        }

        /// <summary>What a policy's cost is counted on: pupils, neighbours' acres, residents, or nothing.</summary>
        private static long HowMany(Simulation sim, PolicyId p)
        {
            return p == PolicyId.Meals ? PolicyRules.Pupils(sim) : p == PolicyId.Subsidy ? PolicyRules.NeighbourAcres(sim) : 0;
        }

        private static WhyVm TaxHouseWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Fixed rate = TaxRules.Rate(sim, TaxKind.House);
            long bill = TaxRules.YourHouseBill(sim, rate, out int houses);
            WhyVm vm = New(ctx, "why.tax.house.title", ctx.Strings.Get("tax.houseRate", "rate", ctx.Fmt.Decimal1(rate * Fixed.FromInt(100))));
            Row(vm, ctx, "why.tax.house.yours", ctx.Strings.Plural("why.tax.house.yoursValue", houses, "amount", Money(ctx, bill)));
            long theirs = TaxRules.BuildersBill(sim, rate, out int built), village = CohortRules.TaxBill(sim, rate);
            if (built > 0) Row(vm, ctx, "why.tax.house.builders", ctx.Strings.Plural("why.tax.house.yoursValue", built, "amount", Money(ctx, theirs)));
            if (village > 0) Row(vm, ctx, "why.tax.house.village", ctx.Strings.Plural("why.tax.house.yoursValue", CohortRules.Households(sim), "amount", Money(ctx, village)));
            Row(vm, ctx, "why.tax.house.rule", ctx.Strings.Get("why.tax.house.ruleValue", "pct", ctx.Fmt.Percent(sim.Config.Game.Treasury.Taxes.MaxShareOfRent)));
            Row(vm, ctx, "why.tax.house.office", Money(ctx, TaxRules.Collected(sim, bill) + TaxRules.BuildersPay(sim, rate) + CohortRules.TaxCollected(sim, rate)));
            vm.Footnote = ctx.Strings.Get("why.tax.house.text");
            return vm;
        }

        private static WhyVm TaxBusinessWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Fixed rate = TaxRules.Rate(sim, TaxKind.Business);
            TaxRules.Expected(sim, TaxRules.Rate(sim, TaxKind.House), rate, out _, out long shops, out _, out long yours);
            WhyVm vm = New(ctx, "why.tax.business.title", ctx.Strings.Get("tax.businessRate", "rate", ctx.Fmt.Integer((rate * Fixed.FromInt(100)).RoundToLong())));
            Row(vm, ctx, "why.tax.business.yours", Money(ctx, yours));
            Row(vm, ctx, "why.tax.business.shops", Money(ctx, shops));
            Text(vm, ctx, "why.tax.business.text");
            return vm;
        }

        private static WhyVm TaxMarketWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Fixed rate = TaxRules.Next(sim, TaxKind.Market);
            TaxRules.ExpectedFees(sim, rate, out long yours, out long shops);
            TaxDef d = TaxRules.Def(sim);
            WhyVm vm = New(ctx, "why.tax.market.title", TaxSheet.Percent(ctx, TaxKind.Market, TaxSheet.Units(TaxKind.Market, rate)));
            Row(vm, ctx, "why.tax.market.yours", Money(ctx, yours));
            Row(vm, ctx, "why.tax.market.shops", Money(ctx, shops));
            Row(vm, ctx, "why.tax.market.free", s.Get("why.tax.market.freeValue"));
            Row(vm, ctx, "why.tax.market.limit", ctx.Fmt.Percent(TaxRules.Bound(sim, TaxKind.Market)));
            Text(vm, ctx, "why.tax.market.text");
            Text(vm, ctx, "why.tax.market.moods", "hostile", ctx.Fmt.Percent(d.Ceiling(CouncilMood.Hostile, TaxKind.Market)), "supportive", ctx.Fmt.Percent(d.Ceiling(CouncilMood.Supportive, TaxKind.Market)));
            return vm;
        }

        private static WhyVm TaxCollectedWhy(ViewContext ctx, long id)
        {
            TreasuryState st = Town(ctx);
            TreasuryReport last = st.Reports.Count == 0 ? null : st.Reports[st.Reports.Count - 1];
            long house = last == null ? 0 : -last.Balance(Account.HouseTaxIncome), biz = last == null ? 0 : -last.Balance(Account.BusinessTaxIncome);
            long fees = last == null ? 0 : -last.Balance(Account.MarketFeeIncome);
            WhyVm vm = New(ctx, "why.tax.collected.title", Money(ctx, house + biz + fees));
            Row(vm, ctx, "why.tax.collected.house", Money(ctx, house));
            Row(vm, ctx, "why.tax.collected.business", Money(ctx, biz));
            if (fees != 0) Row(vm, ctx, "why.tax.collected.market", Money(ctx, fees));
            Text(vm, ctx, "why.tax.collected.text");
            return vm;
        }

        /// <summary>The next close: the town's cash and the money certain to come, against what is due; then the departments (Phase 3 Editor check, A2 and B5).</summary>
        private static WhyVm TreasuryDue(ViewContext ctx, long id)
        {
            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(ctx.Sim);
            WhyVm vm = New(ctx, "why.treasury.due.title", Money(ctx, TreasurySheet.Goes(ctx.Sim, f)));
            Row(vm, ctx, "why.treasury.due.cash", Money(ctx, f.Cash));
            Row(vm, ctx, "why.treasury.due.income", Money(ctx, f.Income));
            Row(vm, ctx, "why.treasury.due.all", Signed(ctx, -TreasurySheet.Goes(ctx.Sim, f)));
            Row(vm, ctx, f.Short > 0 ? "why.treasury.due.short" : "why.treasury.due.covered", Money(ctx, f.Short > 0 ? f.Short : f.Cash + f.Income - f.Due));
            vm.Rows.Add(new WhyRowVm(ctx.Strings.Get("why.treasury.due.which"), "") { Heading = true });
            long debts = TownDebtRules.On(ctx.Sim) ? TownDebtRules.DebtCost(ctx.Sim) : 0;
            if (debts > 0) Row(vm, ctx, "treasury.debts", Money(ctx, debts));
            for (int i = 0; i < f.Needs.Length; i++)
                if (f.Needs[i] > 0) vm.Rows.Add(new WhyRowVm(TreasurySheet.Department(ctx, i), Money(ctx, f.Needs[i])));
            Text(vm, ctx, "why.treasury.due.text");
            return vm;
        }

        /// <summary>What a season brings, by source.</summary>
        private static WhyVm TreasuryIn(ViewContext ctx, long id)
        {
            TreasuryRules.SeasonIncome r = TreasuryRules.Income(ctx.Sim);
            WhyVm vm = New(ctx, "why.treasury.in.title", Money(ctx, TreasurySheet.Comes(r)));
            foreach ((string key, long v) in new[]
            {
                ("treasury.untied", r.Untied), ("treasury.tied", r.Tied), ("treasury.heldNow", r.Held), ("treasury.advanceTaken", -r.AdvanceTaken), ("tax.house", r.House), ("tax.business", r.Business),
                ("tax.market", r.Market), ("treasury.rents", r.Rents), ("treasury.highway", r.Highway), ("treasury.waste", r.Waste), ("bill.townPower", r.Bills.Power + r.Light), ("solar.treasury", r.Solar), ("bill.townWater", r.Bills.Water),
            })
                if (v != 0) Row(vm, ctx, key, Money(ctx, v));
            Text(vm, ctx, "why.treasury.in.text");
            return vm;
        }

        /// <summary>What a season leaves, or loses: in less out. The town's cash is a different thing, and says so.</summary>
        private static WhyVm TreasuryLeft(ViewContext ctx, long id)
        {
            long income = TreasurySheet.Comes(TreasuryRules.Income(ctx.Sim)), due = TreasurySheet.Goes(ctx.Sim, TreasuryRules.Forecast(ctx.Sim));
            WhyVm vm = New(ctx, income >= due ? "why.treasury.left.title" : "why.treasury.loses.title", Money(ctx, System.Math.Abs(income - due)));
            Row(vm, ctx, "treasury.comesIn", Money(ctx, income));
            Row(vm, ctx, "treasury.goesOut", Signed(ctx, -due));
            Row(vm, ctx, "why.treasury.due.cash", Money(ctx, Town(ctx).Cash));
            Text(vm, ctx, income >= due ? "why.treasury.left.text" : "why.treasury.loses.text");
            return vm;
        }

        /// <summary>One account of one closed season (<paramref name="id"/> = period × 10,000 + account): every movement behind it, by day.</summary>
        private static WhyVm TreasuryAccount(ViewContext ctx, long id)
        {
            long period = id / 10000;
            var account = (Account)(int)(id % 10000);
            TreasuryState st = Town(ctx);
            long value = 0;
            TreasuryReport r = TreasurySheet.Find(ctx.Sim, period);
            if (r != null) value = System.Math.Abs(r.Balance(account));
            WhyVm vm = New(ctx, "why.treasury.account.title", Money(ctx, value), "name", AccountName(ctx, account));
            AccountRows(ctx, vm, st.Ledger, period, account);
            if (vm.Rows.Count == 0) Text(vm, ctx, "why.treasury.noMoves");
            return vm;
        }

        private static string AccountName(ViewContext ctx, Account a)
        {
            if (a >= Account.DeptOffice && a <= Account.DeptPolicies) return TreasurySheet.Department(ctx, (int)(a - Account.DeptOffice) / 10);
            return ctx.Strings.Get("account." + a);
        }

        private static void AccountRows(ViewContext ctx, WhyVm vm, Ledger ledger, long period, Account account)
        {
            var order = new System.Collections.Generic.List<string>();
            var sums = new System.Collections.Generic.Dictionary<string, long>();
            foreach (JournalEntry e in ledger.Entries)
            {
                if (e.Period != period || e.DescriptionKey == "ledger.closeSeason") continue; // the sweep to the fund balance isn't a movement
                foreach (Posting p in e.Postings)
                    if (p.Account == account)
                    {
                        string line = EntryLine(ctx, e);
                        sums.TryGetValue(line, out long so); // one bill paid in two passes (the clerk's wage) is one line
                        if (so == 0) order.Add(line);
                        sums[line] = so + System.Math.Abs(p.Amount);
                    }
            }
            foreach (string line in order) vm.Rows.Add(new WhyRowVm(line, Money(ctx, sums[line])));
        }

        /// <summary>A season's result and what the town has (<paramref name="id"/> = the period).</summary>
        private static WhyVm TreasuryFund(ViewContext ctx, long id)
        {
            TreasuryReport r = TreasurySheet.Find(ctx.Sim, id);
            WhyVm vm = New(ctx, "why.treasury.fund.title", Money(ctx, r == null ? 0 : TreasurySheet.FundBalance(r)));
            if (r != null)
            {
                Row(vm, ctx, "why.treasury.fund.opening", Money(ctx, r.Opening));
                Row(vm, ctx, "why.treasury.fund.in", Money(ctx, r.Inflows));
                Row(vm, ctx, "why.treasury.fund.out", Money(ctx, r.Outflows));
                Row(vm, ctx, "why.treasury.fund.closing", Money(ctx, r.Closing));
            }
            Text(vm, ctx, "why.treasury.fund.text");
            return vm;
        }
    }
}
