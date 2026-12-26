using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// <em>Taxes and policies</em>, the Policies tab (spec 022 §7, US-141): the six policies, each with what it costs a season, where it stands,
    /// who it helps and who pays, and <em>Enact</em> or <em>Repeal</em>. At most three at a time. Nothing here is needed to keep the town running.
    /// </summary>
    public static class PolicySheet
    {
        public const string Kind = "Policies";

        private static readonly string[] Keys = { "meals", "subsidy", "grant", "minWage", "rentControl", "pollutionLimits", "tourism" };
        private static readonly string[] Icons = { "basket", "fertiliser", "savings", "population", "deed", "brick_kiln", "hotel" };

        public static string Key(int policy) { return Keys[policy]; }

        /// <summary>The figures a policy's words may name (tourism promotion's, spec 043 §3.4).</summary>
        internal static string[] Figures(ViewContext ctx)
        {
            var d = PolicyRules.Def(ctx.Sim);
            return new[] { "travellers", ctx.Fmt.Percent(d.TourismTravellers), "points", ctx.Fmt.Integer(d.TourismCrowding), "cost", ctx.Fmt.Coins(PolicyRules.Cost(ctx.Sim, PolicyId.Tourism)) };
        }
        public static string Name(ViewContext ctx, int policy) { return ctx.Strings.Get("policy." + Keys[policy] + ".name"); }

        /// <summary>Taxes and Policies, over both sheets (the Policies tab says how many of the slots are taken).</summary>
        internal static void Tabs(ViewContext ctx, SheetVm vm, string tab)
        {
            var s = ctx.Strings;
            vm.Tab = tab;
            vm.Tabs = new List<ActionVm>
            {
                ActionVm.Open("tab:taxes", s.Get("policy.tabTaxes"), new SheetRequest(TaxSheet.Kind, 0)),
                ActionVm.Open("tab:policies", s.Get("policy.tabPolicies", "used", ctx.Fmt.Integer(PolicyRules.Used(ctx.Sim)), "max", ctx.Fmt.Integer(ElectionRules.Slots(ctx.Sim))), new SheetRequest(Kind, 0)),
            };
        }

        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("tax.title"), Subtitle = ReportSheet.PeriodName(ctx, sim.Period) };
            if (!TreasuryRules.IsOpen(sim)) return vm;
            TreasuryState st = TreasuryRules.State(sim);
            Tabs(ctx, vm, "tab:policies");
            vm.Lines.Add(new LineVm(s.Get("tax.notYours"), null) { Banner = true });
            ElectionSheet.Conduct(ctx, vm);
            ElectionSheet.Slots(ctx, vm);
            if (!st.PolicyTourSeen) // the first-visit note (spec 022 §3.7): once
                vm.Lines.Add(new LineVm(s.Get("policy.tourTitle"), null) { Banner = true, Note = s.Get("policy.tour"), Action = ActionVm.Checked(ctx, "tour", s.Get("tax.tourGotIt"), null, ActionKind.Primary, at => new SeePolicyTour(at)) });

            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            long income = TreasuryRules.ExpectedIncome(sim);
            vm.Lines.Add(new LineVm(s.Get("tax.cash"), ctx.Fmt.Coins(st.Cash), "treasuryBalance", 0));
            vm.Lines.Add(new LineVm(s.Get("treasury.atClose"), TreasurySheet.CloseStatus(ctx, income, f.Due, st.Cash, out Tone tone), "treasuryDue", 0) { NoteTone = tone });

            for (int i = 0; i < PolicyState.Count; i++)
            {
                vm.Lines.Add(Row(ctx, i));
                if (i == (int)PolicyId.Pollution) PollutionLines(ctx, vm);
                if (i == (int)PolicyId.Tourism && PolicyRules.Holds(PolicyRules.Of(sim, PolicyId.Tourism))) HotelSheets.TourismLines(ctx, vm);
            }
            vm.Lines.Add(new LineVm(s.Get("policy.leftAlone"), null) { Banner = true });
            return vm;
        }

        private static LineVm Row(ViewContext ctx, int i)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var p = (PolicyId)i;
            PolicyState st = PolicyRules.Of(sim, p);
            long cost = PolicyRules.Cost(sim, p) + (p == PolicyId.MinWage ? ClerkRise(sim) : 0); // all it takes from the town a season
            string state = State(ctx, p, st, out Tone tone);
            string note = (state == null ? "" : state + "\n") + s.Get("policy.helps", "text", s.Get("policy." + Keys[i] + ".helps", Figures(ctx))) + "\n" + s.Get("policy.costs", "text", s.Get("policy." + Keys[i] + ".costs", Figures(ctx)));
            ActionVm action = PolicyRules.Holds(st)
                ? ActionVm.Checked(ctx, "repeal:" + Keys[i], s.Get("policy.repeal"), null, ActionKind.Secondary, at => new RepealPolicy(at, p))
                : st.Repealing && st.Status != PolicyStatus.None
                    ? ActionVm.Checked(ctx, "keep:" + Keys[i], s.Get("policy.keep"), null, ActionKind.Primary, at => new EnactPolicy(at, p)) // it ends at the close: change your mind, keep what was paid
                    : ActionVm.Checked(ctx, "enact:" + Keys[i], s.Get("policy.enact"), null, ActionKind.Primary, at => new EnactPolicy(at, p));
            return new LineVm(Name(ctx, i), CostText(ctx, p, cost), "policy", i) { Icon = Icons[i], Note = note, NoteTone = tone, Action = action };
        }

        /// <summary>What the minimum wage would add to the town clerk's pay a season (0 once it is in the wage already).</summary>
        public static long ClerkRise(Simulation sim)
        {
            long clerk = Sim.Core.Market.MarketRules.Indexed(sim, sim.Config.Game.Treasury.ClerkWage);
            long floor = Sim.Core.Market.MarketRules.Indexed(sim, Sim.Core.Finance.Money.MulRate(sim.Config.Game.People.Hand.MarketWage, Sim.Core.Maths.Fixed.One + PolicyRules.Def(sim).MinWageAbove));
            return System.Math.Max(0, Sim.Core.Finance.Money.RoundToCoin(floor) - clerk);
        }

        public const string PollutionWhyKey = "pollutionLimits";
        public const int Saves = 0, Costs = 1;

        /// <summary>
        /// Under the pollution limits' row (spec 042 §3.4, G18, Preview 38 screens 6 and 7): what it keeps and what it costs you, from the sources standing now, each with
        /// a ?; with no source, the honest note that it would only cost.
        /// </summary>
        private static void PollutionLines(ViewContext ctx, SheetVm vm)
        {
            var s = ctx.Strings;
            SmokeRules.LimitsEffect e = SmokeRules.Limits(ctx.Sim);
            if (e.Sources == 0)
            {
                vm.Lines.Add(new LineVm(s.Get("policy.pollution.noSource"), null) { Banner = true, Note = s.Get("policy.pollution.noSourceNote", "inspector", ctx.Fmt.Coins(e.Inspector)) });
                return;
            }
            string homes = e.Homes == 0 ? s.Get("policy.pollution.noHomes") : s.Get("policy.pollution.homes", "n", ctx.Fmt.Integer(e.Homes), "points", ctx.Fmt.Decimal1(e.HealthKept * Sim.Core.Maths.Fixed.FromInt(100)));
            vm.Lines.Add(new LineVm(s.Get("policy.pollution.saves"), ctx.Fmt.Coins(e.LandKept), PollutionWhyKey, Saves) { Note = s.Get("policy.pollution.savesNote", "acres", s.Plural("land.acres", e.YourAcres), "homes", homes) });
            var parts = new System.Collections.Generic.List<string>();
            foreach (var c in e.Compliance) parts.Add(BusinessWords.Name(ctx, Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, c.Key)) + " " + ctx.Fmt.Coins(c.Value));
            vm.Lines.Add(new LineVm(s.Get("policy.pollution.costs"), s.Get("policy.cost", "amount", ctx.Fmt.Coins(e.ComplianceTotal)), PollutionWhyKey, Costs)
                { Note = parts.Count == 0 ? s.Get("policy.pollution.costsNone", "inspector", ctx.Fmt.Coins(e.Inspector)) : s.Get("policy.pollution.costsNote", "parts", string.Join(" · ", parts), "inspector", ctx.Fmt.Coins(e.Inspector)) });
        }

        /// <summary>"28,000 a season", or what a zero cost means.</summary>
        public static string CostText(ViewContext ctx, PolicyId p, long cost)
        {
            var s = ctx.Strings;
            if (cost > 0) return s.Get("policy.cost", "amount", ctx.Fmt.Coins(cost));
            return s.Get(p == PolicyId.Meals ? "policy.noPupils" : "policy.noResidents");
        }

        /// <summary>Where a policy stands, in one line: setting up (and from when), working, paused, ending, waiting to be enacted again.</summary>
        private static string State(ViewContext ctx, PolicyId p, PolicyState st, out Tone tone)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            tone = Tone.Plain;
            if (st.Repealing) return s.Get("policy.ending");
            switch (st.Status)
            {
                case PolicyStatus.Enacted:
                case PolicyStatus.Active:
                    int left = PolicyRules.SettingUp(sim, p);
                    if (st.Status == PolicyStatus.Enacted) return s.Get("policy.firstPaid", "from", FieldSheets.SeasonName(ctx, sim.Period + left));
                    if (left > 0) return s.Get("policy.settingUp", "from", FieldSheets.SeasonName(ctx, sim.Period + left));
                    return s.Get("policy.working");
                case PolicyStatus.Paused:
                    tone = Tone.Warn;
                    return s.Get("policy.paused");
            }
            long wait = PolicyRules.Wait(sim, p);
            if (wait > 0) return s.Get("policy.waiting", "from", FieldSheets.SeasonName(ctx, sim.Period + wait));
            if (p == PolicyId.Subsidy && st.Hangover > 0) return s.Plural("policy.hangover", st.Hangover);
            return null;
        }
    }
}
