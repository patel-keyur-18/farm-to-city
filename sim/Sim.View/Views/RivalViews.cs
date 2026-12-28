using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The rival chair's screens (spec 041 §3.5 to §3.7, US-310, Preview 34): the chair banner on the chair's sheets, the Town life rows, the council hall's section with the plan and the motion,
    /// the pay-the-share and file-motion cards, the away row and the bell. Views: they read the state; only the two commands change anything.
    /// </summary>
    public static class RivalSheet
    {
        public const string Why = "chair";

        public static string Style(ViewContext ctx, RivalChairDef r) { return ctx.Strings.Get("rival.style." + r.Id); }

        private static string SeasonOf(ViewContext ctx, long at) { return ctx.Strings.Get("season." + Sim.Core.Time.Calendar.SeasonAt(at, ctx.Sim.Clock).ToString().ToLowerInvariant()); }

        private static string Year(ViewContext ctx, long at) { return ctx.Strings.Get("chronicle.year", "n", ctx.Fmt.Integer(at / ctx.Sim.Clock.SecondsPerSeason / 4 + 1)); }

        /// <summary>"in 17 seasons", whole seasons left before <paramref name="at"/>.</summary>
        private static string Seasons(ViewContext ctx, long at)
        {
            long n = System.Math.Max(0, (at - ctx.Now + ctx.Sim.Clock.SecondsPerSeason - 1) / ctx.Sim.Clock.SecondsPerSeason);
            return ctx.Strings.Plural("rival.inSeasons", (int)n, "n", ctx.Fmt.Integer(n));
        }

        /// <summary>"since Winter, year 8 · a neutral council".</summary>
        private static string Since(ViewContext ctx, PoliticsState st)
        {
            return ctx.Strings.Get("rival.since", "season", SeasonOf(ctx, st.OutSince), "year", Year(ctx, st.OutSince), "mood", ElectionSheet.MoodWord(ctx, st.Mood).ToLowerInvariant());
        }

        // ---- the banner ----

        /// <summary>On the sheets the chair's powers fill (taxes, policies, the budget, works): who holds the chair and until when.</summary>
        public static void Banner(ViewContext ctx, SheetVm vm)
        {
            RivalChairDef r = RivalRules.Holder(ctx.Sim);
            if (r == null) return;
            vm.Lines.Add(new LineVm(ctx.Strings.Get("rival.banner", "rival", r.Name, "time", Seasons(ctx, ElectionRules.State(ctx.Sim).NextPoll)), null) { Banner = true, NoteTone = Tone.Warn });
        }

        // ---- the Town life tab ----

        /// <summary>The chair and the motion, under the next poll on the Town life tab.</summary>
        public static void Rows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            RivalChairDef r = RivalRules.Holder(sim);
            if (r == null) return;
            var s = ctx.Strings;
            PoliticsState st = ElectionRules.State(sim);
            vm.Lines.Add(new LineVm(s.Get("rival.chair"), r.Name, Why, 0) { Icon = r.Portrait, Note = s.Get("rival.chairNote", "style", Style(ctx, r), "since", Since(ctx, st)) });
            vm.Lines.Add(MotionRow(ctx));
        }

        /// <summary>The motion's row: when it can be filed (the seasons left, or what is still missing), or that it is filed.</summary>
        public static LineVm MotionRow(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            PoliticsState st = ElectionRules.State(sim);
            ElectionDef d = ElectionRules.Def(sim);
            string value;
            if (st.Motion) value = s.Get("rival.motionFiled");
            else if (RivalRules.SeasonsUntilMotion(sim) > 0) value = s.Plural("rival.inSeasons", RivalRules.SeasonsUntilMotion(sim), "n", ctx.Fmt.Integer(RivalRules.SeasonsUntilMotion(sim)));
            else value = RivalRules.CanFile(sim) == RejectReason.None ? s.Get("rival.motionOpen") : Blocked(ctx);
            return new LineVm(s.Get("rival.motion"), value, Why, 1) { Note = s.Get("rival.motionNote", "under", ctx.Fmt.Integer(d.MotionUnder), "closes", ctx.Fmt.Integer(d.MotionCloses), "rep", ctx.Fmt.Integer(d.MotionReputation)) };
        }

        /// <summary>Once 8 seasons have passed, what still keeps the motion from being filed: a poll so near it decides first, his share, or your name as an employer.</summary>
        private static string Blocked(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            PoliticsState st = ElectionRules.State(sim);
            ElectionDef d = ElectionRules.Def(sim);
            if (st.NextPoll > 0 && st.NextPoll - sim.State.Clock.SimTime <= sim.Clock.SecondsPerSeason) return ctx.Strings.Get("rival.motionPoll");
            if (RivalRules.Reputation(sim) < d.MotionReputation) return ctx.Strings.Get("rival.motionRepLow", "rep", ctx.Fmt.Integer(RivalRules.Reputation(sim)), "need", ctx.Fmt.Integer(d.MotionReputation));
            return st.Shares.Count == 0 ? ctx.Strings.Get("rival.motionWaiting") : ctx.Strings.Get("rival.motionStrong", "share", ctx.Fmt.Integer(st.Shares[st.Shares.Count - 1]), "under", ctx.Fmt.Integer(d.MotionUnder), "closes", ctx.Fmt.Integer(d.MotionCloses));
        }

        // ---- the council hall ----

        /// <summary>The council hall's place sheet in opposition: the rival, their rates and budget, the council's plan with a <em>Pay the share</em> for each item, and the motion's button.</summary>
        public static void HallSection(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            RivalChairDef r = RivalRules.Holder(sim);
            if (r == null) return;
            var s = ctx.Strings;
            PoliticsState st = ElectionRules.State(sim);
            vm.Lines.Add(LineVm.Header(s.Get("rival.hallHeader", "rival", r.Name)));
            vm.Lines.Add(new LineVm(s.Get("rival.holds", "rival", r.Name), null, Why, 0) { Icon = r.Portrait, Note = s.Get("rival.holdsNote", "style", Style(ctx, r), "since", Since(ctx, st)) });
            vm.Lines.Add(new LineVm(s.Get("rival.rates"), r.HasRates ? s.Get("rival.ratesValue", "house", ctx.Fmt.Percent(TaxRules.Next(sim, TaxKind.House)), "business", ctx.Fmt.Percent(TaxRules.Next(sim, TaxKind.Business)), "fee", ctx.Fmt.Percent(TaxRules.Next(sim, TaxKind.Market))) : s.Get("rival.ratesKept"), Why, 0) { Note = s.Get("rival.ratesNote") });
            vm.Lines.Add(new LineVm(s.Get("rival.budget"), s.Get("rival.budgetValue"), Why, 0) { Note = s.Plural("rival.budgetNote", r.ReserveSeasons, "n", ctx.Fmt.Integer(r.ReserveSeasons)) });
            vm.Lines.Add(LineVm.Header(s.Get("rival.plan")));
            string next = RivalRules.NextItem(sim);
            bool afterNext = false;
            foreach (string id in RivalRules.Items(sim)) // the published plan, then the public buildings that are too small
            {
                var line = new LineVm(s.Get("build.kind." + id), null, Why, 0) { Icon = EnlargeRules.OfWork(sim, id, out _) is int b && b >= 0 ? EnlargeSheet.Picture(sim, b) : id == "watchman_post" ? "watchman_post" : SolarRules.IsWork(sim, id) ? "village_solar_e" : CollegeRules.IsWork(sim, id) ? "village_college" : HospitalRules.IsWork(sim, id) ? "village_hospital" : UtilityRules.OfWork(sim, id) == UtilityDef.Tower ? "village_tower_e" : UtilityRules.OfWork(sim, id) == UtilityDef.Grid ? "village_grid_e" : "highway_gantry" };
                long cost = TreasuryRules.WorkCost(sim, id);
                if (RivalRules.Done(sim, id)) line.Note = s.Get("rival.planDone");
                else
                {
                    line.Note = id == next ? s.Get("rival.planNext", "cost", ctx.Fmt.Coins(cost), "rival", r.Name) : afterNext || next != null ? s.Get("rival.planLater", "cost", ctx.Fmt.Coins(cost)) : s.Get("rival.planWaits", "cost", ctx.Fmt.Coins(cost));
                    line.Action = ActionVm.Checked(ctx, "share:" + id, s.Get("rival.payShare"), null, ActionKind.Secondary, at => new PayPlanShare(at, id));
                    RejectReason no = line.Action.Enabled ? RejectReason.None : sim.Preview(new PayPlanShare(ctx.Now, id)).Reason;
                    if (no == RejectReason.NoGrid || no == RejectReason.NoTownWater) // said for this work, not for a night shift (ADR 0358)
                        line.Action = new ActionVm(line.Action.Id, line.Action.Label, null, line.Action.Kind, false, s.Get(no == RejectReason.NoGrid ? "rival.planNeedsGrid" : "rival.planNeedsWater"), at => new PayPlanShare(at, id));
                    if (id == next) afterNext = true;
                }
                vm.Lines.Add(line);
            }
            string wait = RivalRules.SeasonsUntilMotion(sim) > 0 ? s.Plural("rival.inSeasons", RivalRules.SeasonsUntilMotion(sim), "n", ctx.Fmt.Integer(RivalRules.SeasonsUntilMotion(sim))) : null;
            ActionVm motion = ActionVm.Checked(ctx, "motion", s.Get("rival.fileMotion"), wait, ActionKind.Secondary, at => new FileMotion(at));
            if (!motion.Enabled && wait == null && !st.Motion) motion = new ActionVm(motion.Id, motion.Label, null, motion.Kind, false, Blocked(ctx), at => new FileMotion(at));
            vm.Actions.Add(motion);
        }

        /// <summary>A work's ways to pay in opposition: the town's money is the chair's, so only your own gift of the council's share is left (a plan item).</summary>
        public static void PayRows(ViewContext ctx, SheetVm vm, string workId, long cost)
        {
            var s = ctx.Strings;
            RivalChairDef r = RivalRules.Holder(ctx.Sim);
            vm.Lines.Add(LineVm.Header(s.Get("debt.howToPay")));
            vm.Lines.Add(new LineVm(s.Get("debt.townMoney"), null) { Icon = "coin", Note = ctx.Reject(RejectReason.NotTheChair), Dim = true, Action = new ActionVm("commission", s.Get("debt.build"), null, ActionKind.Primary, false, null, null, null) });
            if (!RivalRules.InPlan(ctx.Sim, workId) || RivalRules.Done(ctx.Sim, workId)) return;
            vm.Lines.Add(new LineVm(s.Get("rival.payRow"), null) { Icon = "coin", Note = s.Get("rival.payRowNote", "cost", ctx.Fmt.Coins(cost)), Action = ActionVm.Checked(ctx, "share:" + workId, s.Get("rival.payShare"), null, ActionKind.Secondary, at => new PayPlanShare(at, workId)) });
        }

        // ---- the cards ----

        /// <summary>Pay the council's share: what you give, your cash after, that the district starts at once, and that the rival's own start for the year stays theirs.</summary>
        internal static void ShareCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, PayPlanShare c)
        {
            var s = ctx.Strings;
            RivalChairDef r = RivalRules.Holder(sim);
            long cost = TreasuryRules.WorkCost(sim, c.WorkId);
            vm.Title = s.Get("confirm.PayPlanShare.title");
            vm.Subtitle = s.Get("rival.cardSub", "work", s.Get("build.kind." + c.WorkId).ToLowerInvariant());
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.cardGive"), ctx.Fmt.Coins(cost)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.cardCash"), ctx.Fmt.Coins(after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.cardStarts"), s.Get("rival.cardStartsValue")));
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.cardTheirStart", "rival", r.Name), s.Get(RivalRules.StartDue(sim) ? "rival.cardStillTheirs" : "rival.cardUsed"), total: true));
            vm.Reassure = false;
        }

        /// <summary>File the motion: his last two shares and the bar, your name as an employer, and what happens if it carries.</summary>
        internal static void MotionCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim)
        {
            var s = ctx.Strings;
            ElectionDef d = ElectionRules.Def(sim);
            PoliticsState st = ElectionRules.State(sim);
            var shares = new List<string>();
            for (int i = System.Math.Max(0, st.Shares.Count - d.MotionCloses); i < st.Shares.Count; i++) shares.Add(ctx.Fmt.Integer(st.Shares[i]));
            vm.Title = s.Get("confirm.FileMotion.title");
            vm.Subtitle = s.Plural("rival.motionCardSub", d.MotionAfterSeasons, "n", ctx.Fmt.Integer(d.MotionAfterSeasons));
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.motionShares", "n", ctx.Fmt.Integer(d.MotionCloses)), string.Join(s.Get("rival.and"), shares)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.motionBar"), s.Get("rival.motionBarValue", "under", ctx.Fmt.Integer(d.MotionUnder))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.motionRep"), s.Get("rival.motionRepValue", "rep", ctx.Fmt.Integer(RivalRules.Reputation(sim)), "need", ctx.Fmt.Integer(d.MotionReputation))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("rival.motionIf"), s.Get("rival.motionIfValue"), total: true));
            vm.Reassure = true;
        }

        // ---- the away card and the bell ----

        /// <summary>What the rival did at the closes you were away for, as one row: their name, then each thing.</summary>
        public static string Acted(ViewContext ctx, RivalActed e)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var parts = new List<string>();
            if (e.Rates) parts.Add(s.Get("rival.actRates", "house", ctx.Fmt.Percent(TaxRules.Next(sim, TaxKind.House)), "business", ctx.Fmt.Percent(TaxRules.Next(sim, TaxKind.Business)), "fee", ctx.Fmt.Percent(TaxRules.Next(sim, TaxKind.Market))));
            if (e.Ended > 0) parts.Add(s.Plural("rival.actEnded", e.Ended, "n", ctx.Fmt.Integer(e.Ended)));
            if (e.Added > 0) parts.Add(s.Plural("rival.actAdded", e.Added, "n", ctx.Fmt.Integer(e.Added)));
            if (e.Work != null) parts.Add(s.Get("rival.actWork", "work", s.Get("build.kind." + e.Work).ToLowerInvariant(), "cost", ctx.Fmt.Coins(TreasuryRules.WorkCost(sim, e.Work))));
            if (e.Festival) parts.Add(s.Get("rival.actFestival"));
            string what = string.Join(", ", parts);
            return char.ToUpperInvariant(what[0]) + what.Substring(1) + ".";
        }

        /// <summary>The bell: a motion you can file; poll day tomorrow in opposition.</summary>
        public static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            RivalChairDef r = RivalRules.Holder(sim);
            if (r == null) return;
            var s = ctx.Strings;
            if (RivalRules.CanFile(sim) != RejectReason.None) return;
            ElectionDef d = ElectionRules.Def(sim);
            PoliticsState st = ElectionRules.State(sim);
            int hall = HallTile(sim);
            list.Add(new AlertVm
            {
                Level = AlertLevel.Decision,
                Text = s.Get("rival.alertMotion", "rival", r.Name, "under", ctx.Fmt.Integer(d.MotionUnder), "rep", ctx.Fmt.Integer(RivalRules.Reputation(sim))),
                Action = hall < 0 ? null : ActionVm.Open("hall", s.Get("action.open"), new SheetRequest("Tile", hall)),
            });
        }

        public static int HallTile(Simulation sim)
        {
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Kind == "council_hall") return p.Tile;
            return -1;
        }
    }

    public static partial class WhyView
    {
        /// <summary>The chair's <em>Why?</em> (Preview 34): who holds it, the line that lost it, the rival's share so far, your name as an employer and the share if the poll were today.</summary>
        private static WhyVm ChairWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            RivalChairDef r = RivalRules.Holder(sim);
            ElectionDef d = ElectionRules.Def(sim);
            PoliticsState st = ElectionRules.State(sim);
            if (r == null) return New(ctx, "why.chair.none", null);
            var s = ctx.Strings;
            if (id == 1) // the motion
            {
                WhyVm m = New(ctx, "why.motion.title", RivalSheet.MotionRow(ctx).Value);
                Row(m, ctx, "why.motion.out", s.Plural("rival.outFor", (int)((sim.State.Clock.SimTime - st.OutSince) / sim.Clock.SecondsPerSeason), "n", ctx.Fmt.Integer((sim.State.Clock.SimTime - st.OutSince) / sim.Clock.SecondsPerSeason)), "need", ctx.Fmt.Integer(d.MotionAfterSeasons));
                var shares = new List<string>();
                foreach (int x in st.Shares) shares.Add(ctx.Fmt.Integer(x));
                Row(m, ctx, "why.motion.shares", shares.Count == 0 ? s.Get("rival.none") : string.Join(s.Get("rival.and"), shares), "under", ctx.Fmt.Integer(d.MotionUnder), "closes", ctx.Fmt.Integer(d.MotionCloses));
                Row(m, ctx, "why.motion.rep", ctx.Fmt.Integer(RivalRules.Reputation(sim)), "need", ctx.Fmt.Integer(d.MotionReputation));
                Text(m, ctx, "why.motion.text", "start", ctx.Fmt.Integer(TownLifeRules.Def(sim).ApprovalStart));
                return m;
            }
            PollRecord last = st.Last;
            PollRecord card = ElectionRules.Card(sim);
            int today = ElectionRules.ShareToday(sim), his = ElectionRules.ShareOf(card, 0), rep = ElectionRules.EmployerPoints(sim);
            WhyVm vm = New(ctx, "why.chair.title", r.Name);
            Row(vm, ctx, "why.chair.holds", RivalSheet.Style(ctx, r), "rival", r.Name);
            if (last != null && last.Rival == ElectionRules.Holder(sim) && last.Result == PollResult.Lost)
            {
                Row(vm, ctx, "why.chair.lost", ctx.Fmt.Integer(last.Share));
                Row(vm, ctx, "why.chair.weakest", s.Get("rival.weak." + r.Id), "points", ElectionSheet.Signed(ctx, Weakest(last, ElectionRules.Holder(sim), d.WinAt)));
                Row(vm, ctx, "why.chair.wentTo", RivalSheet.Style(ctx, r));
            }
            Row(vm, ctx, "why.chair.his", s.Get("why.chair.hisValue", "n", ctx.Fmt.Integer(his)), "rival", r.Name);
            Row(vm, ctx, "why.chair.rep", s.Get("why.chair.repValue", "rep", ctx.Fmt.Integer(RivalRules.Reputation(sim)), "pts", ElectionSheet.Signed(ctx, rep)));
            Row(vm, ctx, "why.chair.today", s.Get("why.chair.todayValue", "n", ctx.Fmt.Integer(today), "word", s.Get(today >= d.WinAt ? "rival.wouldWin" : "rival.wouldLose")));
            Text(vm, ctx, "why.chair.text", "divisor", ctx.Fmt.Integer(d.ReturnReputationDivisor), "under", ctx.Fmt.Integer(d.MotionUnder), "closes", ctx.Fmt.Integer(d.MotionCloses), "rep", ctx.Fmt.Integer(d.MotionReputation));
            return vm;
        }

        /// <summary>Your points in the style's category of a card (taxes, services and jobs, approval and scandals).</summary>
        internal static int Weakest(PollRecord card, int style, int winAt)
        {
            return style == 0 ? card.House + card.Business + card.Fee : style == 1 ? card.Jobs + card.Depts : System.Math.Min(0, card.Approval - winAt) + card.Scandals;
        }
    }
}
