using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>
    /// The general manager (spec 043 §3.6, ADR 0294, Preview 53): the board's page and offer, their section and each business's row on the Businesses
    /// sheet, the report at a close and the card that lets them go.
    /// </summary>
    public static class HoldingSheet
    {
        public const string OfferKind = "HoldingOffer", ReportKind = "HoldingReport";

        private static HoldingDef Def(ViewContext ctx) { return ctx.Sim.Config.Game.Managers.Holding; }

        private static string Name(ViewContext ctx) { return PeopleWords.Name(ctx, HoldingRules.Of(ctx.Sim).Name); }

        private static string Face(ViewContext ctx, PersonName name) { return PeopleWords.Female(ctx, name) ? "person_hand_f" : "person_hand_m"; }

        private static string Lowest(ViewContext ctx) { return ctx.Fmt.Percent(Def(ctx).Discount[0]); }

        private static string Highest(ViewContext ctx) { return ctx.Fmt.Percent(Def(ctx).Discount[Def(ctx).Discount.Count - 1]); }

        // ---- the board's page ----

        internal static void AddJob(ViewContext ctx, SheetVm vm)
        {
            var s = ctx.Strings;
            HoldingDef d = Def(ctx);
            long usual = HoldingRules.Asked(ctx.Sim, Fixed.FromInt(50));
            vm.Lines.Add(new LineVm(s.Get("board.generalManager"), s.Get("hold.usual", "wage", ctx.Fmt.Coins(usual), "pct", ctx.Fmt.Percent(d.ProfitShare)), "holdingWage", 0)
                { Icon = "person_hand_m", Note = s.Get("hold.boardNote", "min", ctx.Fmt.Integer(d.Minimum), "max", ctx.Fmt.Integer(d.Span)) });
            Holding h = HoldingRules.Of(ctx.Sim);
            if (h != null)
                vm.Lines.Add(new LineVm(s.Get("board.worksHere"), PeopleWords.Name(ctx, h.Name), "holdingWage", 0)
                    { Icon = Face(ctx, h.Name), Action = ActionVm.Open("holdingHub", s.Get("action.see"), new SheetRequest(BusinessHub.Kind, 0)) });
        }

        /// <summary>What an applicant of this skill range would save: one figure when the skill is known.</summary>
        internal static string ApplicantSaves(ViewContext ctx, int lo, int hi)
        {
            HoldingDef d = Def(ctx);
            string low = ctx.Fmt.Percent(d.Discount[ManagerWords.Defs(ctx).Stars(Fixed.FromInt(lo)) - 1]), high = ctx.Fmt.Percent(d.Discount[ManagerWords.Defs(ctx).Stars(Fixed.FromInt(hi)) - 1]);
            return low == high ? ctx.Strings.Get("hold.applicantSaves", "pct", low) : ctx.Strings.Get("hold.applicantSavesRange", "lo", low, "hi", high);
        }

        /// <summary>The offer: the asked wage, 10% less or 10% more, with how likely each is taken and what is paid now from your cash.</summary>
        public static SheetVm Offer(ViewContext ctx, long applicantId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Applicant a = sim.State.People?.Applicant(applicantId);
            if (a == null) return new SheetVm { Icon = "letter", Title = s.Get("reject.UnknownApplicant") };
            var vm = new SheetVm { Icon = Face(ctx, a.Name), Title = s.Get("board.offerTitle", "name", PeopleWords.First(ctx, a.Name)), Subtitle = s.Get("hold.offerSubtitle") };
            vm.Lines.Add(LineVm.Header(s.Get("hold.terms")));
            if (a.Countered)
                vm.Lines.Add(new LineVm(s.Get("board.counterLine"), ctx.Fmt.Coins(HiringRules.OfferWage(sim, a, OfferLevel.Asked)), "holdingWage", 0) { Note = s.Get("board.counterNote"), NoteTone = Tone.Warn });
            foreach (OfferLevel level in new[] { OfferLevel.Asked, OfferLevel.Low, OfferLevel.High })
            {
                OfferLevel l = level;
                long wage = HiringRules.OfferWage(sim, a, level);
                string at = level == OfferLevel.Asked ? "hold.atAsked" : level == OfferLevel.Low ? "hold.atLow" : "hold.atHigh";
                string note = level == OfferLevel.Asked ? s.Get("hold.noteAsked", "pct", ctx.Fmt.Percent(Def(ctx).ProfitShare)) : s.Get(level == OfferLevel.Low ? "hold.noteLow" : "hold.noteHigh");
                var line = new LineVm(s.Get(at, "wage", ctx.Fmt.Coins(wage)), ManagerSheet.ChanceWord(ctx, HiringRules.AcceptChance(sim, a, level)), "holdingWage", 0) { Note = note };
                line.Action = ActionVm.Checked(ctx, "offerGm" + level + ":" + a.Id, s.Get("action.offer"), s.Get("hold.now", "amount", ctx.Fmt.Coins(PeopleRules.RestOfSeason(sim, wage))),
                    level == OfferLevel.Asked ? ActionKind.Primary : ActionKind.Secondary, t => new HireGeneralManager(t, applicantId, l));
                vm.Lines.Add(line);
            }
            return vm;
        }

        // ---- the Businesses sheet ----

        /// <summary>Their section: who, what they save, what they are judged on, and the way to let them go; or the way to find one.</summary>
        internal static void AddHub(ViewContext ctx, SheetVm vm, List<Business> businesses)
        {
            Simulation sim = ctx.Sim;
            if (!HoldingRules.On(sim)) return;
            var s = ctx.Strings;
            HoldingDef d = Def(ctx);
            Holding h = HoldingRules.Of(sim);
            if (h == null)
            {
                vm.Lines.Add(new LineVm(s.Get("hold.none"), null, "holdingApplicant", 0)
                {
                    Icon = "person_hand_m", Note = s.Get("hold.noneNote", "min", ctx.Fmt.Integer(d.Minimum), "max", ctx.Fmt.Integer(d.Span), "lo", Lowest(ctx), "hi", Highest(ctx)),
                    Action = ActionVm.Open("findGm", s.Get("hold.find"), new SheetRequest("Word", HiringRules.HoldingPlace)),
                });
                return;
            }
            int skill = (int)h.Skill.RoundToLong();
            var shares = new List<string>();
            foreach (Fixed e in d.Effect) shares.Add(ctx.Fmt.Percent(HoldingRules.Discount(sim) * e));
            var who = new LineVm(Name(ctx), null, "holdingWage", 0)
            {
                Icon = Face(ctx, h.Name), Stars = PeopleWords.Stars(ctx, skill, skill),
                Note = s.Get("hold.saves", "first", shares[0], "rest", Listed(ctx, shares.GetRange(1, shares.Count - 1))) + ". " + s.Get("hold.pay", "wage", ctx.Fmt.Coins(h.Wage), "pct", ctx.Fmt.Percent(d.ProfitShare)),
            };
            if (h.ReportPeriod != 0) who.Action = ActionVm.Open("holdingReport", s.Get("manager.report"), new SheetRequest(ReportKind, 0));
            vm.Lines.Add(who);
            ManagerTarget next = h.Target == ManagerTarget.Profit ? ManagerTarget.Growth : ManagerTarget.Profit;
            var target = new LineVm(s.Get("hold.judged"), ManagerWords.Target(ctx, h.Target), "holdingTarget", 0) { Note = TargetWords(ctx, h.Target) };
            target.Action = ActionVm.Checked(ctx, "holdingTarget", s.Get("business.change"), ManagerWords.Target(ctx, next), ActionKind.Secondary, at => new SetHoldingTarget(at, next));
            vm.Lines.Add(target);
            long severance = Severance(ctx);
            var go = new LineVm(s.Get("hold.letGoRow"), null) { Note = s.Get("hold.letGoNote") };
            go.Action = ActionVm.Checked(ctx, "letGoGm", s.Get("action.letGo"), severance > 0 ? s.Get("business.letGoSeverance", "amount", ctx.Fmt.Coins(severance)) : s.Get("business.letGoDetail"),
                ActionKind.Danger, at => new DismissGeneralManager(at));
            foreach (Business b in businesses) AddBusiness(ctx, vm, b);
            vm.Lines.Add(go);
        }

        private static string Listed(ViewContext ctx, List<string> items)
        {
            string text = items[0];
            for (int i = 1; i < items.Count - 1; i++) text += ", " + items[i];
            return items.Count == 1 ? text : ctx.Strings.Get("hold.and", "a", text, "b", items[items.Count - 1]);
        }

        private static string TargetWords(ViewContext ctx, ManagerTarget t)
        {
            ManagersDef d = ManagerWords.Defs(ctx);
            bool growth = t == ManagerTarget.Growth;
            return ctx.Strings.Get(growth ? "hold.judgedSales" : "hold.judgedProfit", "pct", ctx.Fmt.Percent((growth ? d.GrowthGoalRise : d.ProfitGoalRise) - Fixed.One));
        }

        private static long Severance(ViewContext ctx)
        {
            Holding h = HoldingRules.Of(ctx.Sim);
            return h.SeasonsWorked > 0 ? Money.MulRate(h.Wage, ctx.Sim.Config.Game.People.Hand.SeveranceShare) : 0;
        }

        /// <summary>A business's row on the general manager's page: in the group and what it gets back, or not in it, with the button.</summary>
        internal static void AddBusiness(ViewContext ctx, SheetVm vm, Business b)
        {
            Simulation sim = ctx.Sim;
            if (!HoldingRules.On(sim) || HoldingRules.Of(sim) == null || b.Mall != null) return; // nobody of yours works in the mall and it buys nothing
            var s = ctx.Strings;
            long id = b.Id;
            string name = Name(ctx), own = BusinessWords.Name(ctx, BusinessRules.TypeOf(sim, b)), icon = BusinessRules.TypeOf(sim, b).Id + (b.Status == BusinessStatus.Building ? "_building" : "");
            if (b.HoldingSince == 0)
            {
                var add = new LineVm(own, null, "holdingSave", id) { Icon = icon, Note = s.Get("hold.notIn", "name", name) };
                add.Action = ActionVm.Checked(ctx, "joinGm:" + id, s.Get("hold.add"), null, ActionKind.Secondary, at => new JoinHolding(at, id));
                vm.Lines.Add(add);
                return;
            }
            List<Business> members = HoldingRules.Members(sim);
            string label = !members.Contains(b) ? s.Get("hold.idle", "name", name)
                : members.Count < Def(ctx).Minimum ? s.Get("hold.alone", "name", name)
                : s.Get("hold.inGroup", "name", name, "pct", ctx.Fmt.Percent(HoldingRules.Share(sim, b)));
            var line = new LineVm(own, null, "holdingSave", id) { Icon = icon, Note = label };
            line.Action = ActionVm.Checked(ctx, "leaveGm:" + id, s.Get("hold.takeOut"), null, ActionKind.Secondary, at => new LeaveHolding(at, id));
            vm.Lines.Add(line);
        }

        /// <summary>On a grouped business's card: who sets it and buys for it.</summary>
        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b)
        {
            Holding h = HoldingRules.Of(ctx.Sim);
            if (h == null || b.HoldingSince == 0) return;
            vm.Lines.Add(new LineVm(ctx.Strings.Get("hold.section"), PeopleWords.Name(ctx, h.Name), "holdingSave", b.Id)
                { Icon = Face(ctx, h.Name), Note = ctx.Strings.Get("hold.todayNote", "style", ManagerWords.Style(ctx, h.Style)) });
        }

        // ---- the report ----

        /// <summary>Their report at the last close: what buying together saved, their share, and each business against the target.</summary>
        public static SheetVm Report(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Holding h = HoldingRules.Of(sim);
            if (h == null || h.ReportPeriod == 0) return new SheetVm { Icon = "chart", Title = s.Get("hold.reportNone") };
            var vm = new SheetVm { Icon = "chart", Title = s.Get("hold.reportTitle", "name", Name(ctx)), Subtitle = FieldSheets.SeasonName(ctx, h.ReportPeriod - 1) };
            vm.Lines.Add(new LineVm(s.Get("hold.saved"), ctx.Fmt.Coins(h.ReportSaved), "holdingReport", 0));
            vm.Lines.Add(new LineVm(s.Get("hold.share", "pct", ctx.Fmt.Percent(Def(ctx).ProfitShare)), ctx.Fmt.Coins(h.ReportShare), "holdingReport", 0));
            vm.Lines.Add(new LineVm(s.Get("hold.profit"), ctx.Fmt.Coins(h.ReportProfit), "holdingReport", 0));
            vm.Lines.Add(LineVm.Header(s.Get("hold.each")));
            bool growth = h.Target == ManagerTarget.Growth;
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                if (b.HoldingReported != h.ReportPeriod) continue; // those the close counted, whatever has changed since
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                vm.Lines.Add(new LineVm(BusinessWords.Name(ctx, t), s.Get(b.HoldingMet ? "manager.met" : "manager.missed"), "holdingTarget", b.Id)
                {
                    Icon = t.Id, NoteTone = b.HoldingMet ? Tone.Good : Tone.Warn,
                    Note = s.Get("hold.line", "bought", ctx.Fmt.Coins(b.HoldingPurchases), "saved", ctx.Fmt.Coins(b.HoldingSaved)) + ". "
                        + s.Get(growth ? "hold.lineSales" : "hold.lineProfit", "result", ctx.Fmt.Coins(b.HoldingResult), "goal", ctx.Fmt.Coins(b.HoldingGoal)),
                });
            }
            return vm;
        }

        // ---- the cards ----

        internal static void DismissCard(ViewContext ctx, ConfirmCardVm vm, long cash)
        {
            var s = ctx.Strings;
            long severance = -cash;
            if (severance > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("hold.severance", "pct", ctx.Fmt.Percent(ctx.Sim.Config.Game.People.Hand.SeveranceShare)), "−" + ctx.Fmt.Coins(severance)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(ctx.Sim.State.Ledger.Cash + cash), true));
        }
    }

    public static partial class WhyView
    {
        private static WhyVm HoldingWage(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            HoldingDef d = sim.Config.Game.Managers.Holding;
            Holding h = HoldingRules.Of(sim);
            long usual = HoldingRules.Asked(sim, Fixed.FromInt(50));
            WhyVm vm = New(ctx, "why.holdingWage.title", Money(ctx, h == null ? usual : h.Wage));
            Row(vm, ctx, "why.holdingWage.base", Money(ctx, usual));
            Text(vm, ctx, "why.holdingWage.skill");
            Row(vm, ctx, "why.holdingWage.share", Pct(ctx, d.ProfitShare));
            Text(vm, ctx, "why.holdingWage.cash");
            vm.Footnote = ctx.Strings.Get("why.holdingSave.foot");
            return vm;
        }

        private static WhyVm HoldingSave(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            HoldingDef d = sim.Config.Game.Managers.Holding;
            Holding h = HoldingRules.Of(sim);
            Business b = sim.State.Businesses?.Find(id);
            Fixed share = h == null || b == null ? Fixed.Zero : HoldingRules.Share(sim, b);
            WhyVm vm = New(ctx, "why.holdingSave.title", ctx.Strings.Get("why.holdingSave.value", "pct", Pct(ctx, share)));
            if (h != null && b != null)
            {
                Row(vm, ctx, "why.holdingSave.stars", Pct(ctx, HoldingRules.Discount(sim)), "n", ctx.Fmt.Integer(HoldingRules.Stars(sim)));
                int rank = HoldingRules.Members(sim).IndexOf(b);
                if (share > Fixed.Zero) Row(vm, ctx, "why.holdingSave.rank", Pct(ctx, d.Effect[rank]), "n", ctx.Fmt.Integer(rank + 1));
                long bought = HoldingRules.BoughtSince(sim, b, sim.Period, b.HoldingSince);
                if (b.HoldingSince > 0)
                {
                    Row(vm, ctx, "why.holdingSave.bought", Money(ctx, bought));
                    Row(vm, ctx, "why.holdingSave.back", Money(ctx, Sim.Core.Finance.Money.RoundToCoin(Sim.Core.Finance.Money.MulRate(bought, share))));
                }
                else Text(vm, ctx, "why.holdingSave.join", "pct", Pct(ctx, HoldingRules.Discount(sim)), "min", ctx.Fmt.Integer(d.Minimum));
            }
            Text(vm, ctx, "why.holdingSave.text");
            vm.Footnote = ctx.Strings.Get("why.holdingSave.foot");
            return vm;
        }

        private static WhyVm HoldingTarget(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ManagersDef d = sim.Config.Game.Managers;
            Holding h = HoldingRules.Of(sim);
            bool growth = h != null && h.Target == ManagerTarget.Growth;
            Business b = sim.State.Businesses?.Find(id);
            WhyVm vm = New(ctx, "why.holdingTarget.title", h == null ? "" : ManagerWords.Target(ctx, h.Target));
            if (b != null && b.HoldingSince > 0 && h != null && h.ReportPeriod != 0)
            {
                Row(vm, ctx, "why.holdingTarget.goal", Money(ctx, b.HoldingGoal));
                Row(vm, ctx, growth ? "why.holdingTarget.sales" : "why.holdingTarget.profit", Money(ctx, b.HoldingResult));
            }
            Text(vm, ctx, growth ? "why.holdingTarget.growthText" : "why.holdingTarget.profitText", "pct", Pct(ctx, (growth ? d.GrowthGoalRise : d.ProfitGoalRise) - Fixed.One));
            vm.Footnote = ctx.Strings.Get("why.holdingTarget.foot");
            return vm;
        }

        private static WhyVm HoldingReport(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Holding h = HoldingRules.Of(sim);
            WhyVm vm = New(ctx, "why.holdingReport.title", h == null ? "" : Money(ctx, h.ReportSaved));
            if (h != null)
            {
                Row(vm, ctx, "hold.saved", Money(ctx, h.ReportSaved));
                Row(vm, ctx, "hold.profit", Money(ctx, h.ReportProfit));
                Row(vm, ctx, "hold.share", Money(ctx, h.ReportShare), "pct", Pct(ctx, sim.Config.Game.Managers.Holding.ProfitShare));
            }
            Text(vm, ctx, "why.holdingReport.text");
            vm.Footnote = ctx.Strings.Get("why.holdingSave.foot");
            return vm;
        }

        private static WhyVm HoldingApplicant(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            HoldingDef d = sim.Config.Game.Managers.Holding;
            WhyVm vm = New(ctx, "why.holdingApplicant.title", ctx.Strings.Get("why.holdingApplicant.value", "lo", Pct(ctx, d.Discount[0]), "hi", Pct(ctx, d.Discount[d.Discount.Count - 1])));
            for (int i = 0; i < d.Discount.Count; i++) vm.Rows.Add(new WhyRowVm(ctx.Strings.Plural("why.holdingApplicant.row", i + 1), Pct(ctx, d.Discount[i])));
            Text(vm, ctx, "why.holdingSave.text");
            Applicant a = id > 0 ? sim.State.People.Applicant(id) : null;
            if (a != null) Text(vm, ctx, "manager.styleLine." + sim.Config.Game.Managers.Styles[ManagerRules.StyleOf(sim, a)].Id);
            vm.Footnote = ctx.Strings.Get("why.holdingSave.foot");
            return vm;
        }
    }
}
