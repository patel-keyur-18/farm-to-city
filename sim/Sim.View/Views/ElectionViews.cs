using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The election's screens (spec 041 §3.1–§3.4, US-164, Preview 33): the three rows on the Town life tab, the count's sheet, the code of conduct's banner and the bell alerts.
    /// Views: they read the state; only <see cref="SeeCount"/> changes anything.
    /// </summary>
    public static class ElectionSheet
    {
        public const string Kind = "Count", Why = "election", CouncilWhy = "council", JobsWhy = "jobs", GrantWhy = "grant";
        public const int Today = 0, TheCount = 1;

        /// <summary>The share's reading: safe from 55, close from 45, else behind (spec 041 §3.1).</summary>
        public static string Band(ViewContext ctx, int share)
        {
            ElectionDef d = ElectionRules.Def(ctx.Sim);
            return ctx.Strings.Get(share >= d.NeutralAt ? "election.band.safe" : share >= d.NeutralAt - 10 ? "election.band.close" : "election.band.behind");
        }

        /// <summary>What a work costs the town's own money: the cost less the regional grant that would pay part of it (spec 041 §3.4).</summary>
        public static long Net(Simulation sim, long cost) { return cost - ElectionRules.GrantFor(sim, cost); }

        public static string MoodWord(ViewContext ctx, CouncilMood mood) { return ctx.Strings.Get("election.mood." + mood.ToString().ToLowerInvariant()); }

        public static string Signed(ViewContext ctx, int n) { return n == 0 ? "0" : TownLifeSheet.Signed(ctx, n); }

        private static string SeasonOf(ViewContext ctx, long closeAt) { return ctx.Strings.Get("season." + Calendar.SeasonAt(closeAt - 1, ctx.Sim.Clock).ToString().ToLowerInvariant()); }

        // ---- the Town life tab's section ----

        /// <summary>The section on top of the tab: the share if the poll were today, the next poll, the council (and a waiting count).</summary>
        public static void Rows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!ElectionRules.On(sim)) return;
            var s = ctx.Strings;
            PoliticsState st = ElectionRules.State(sim);
            ElectionDef d = ElectionRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("election.header")));
            if (st.Pending != null)
                vm.Lines.Add(new LineVm(s.Get("election.countRow"), null) { Note = s.Get("election.countNote"), Action = ActionVm.Open("count", s.Get("election.see"), new SheetRequest(Kind, 0)) });
            int share = ElectionRules.ShareToday(sim);
            string swing = ctx.Fmt.Integer(d.Swing);
            bool rival = ElectionRules.InOpposition(sim);
            vm.Lines.Add(new LineVm(s.Get("election.today"), s.Get("election.todayValue", "share", ctx.Fmt.Integer(share), "band", Band(ctx, share)), Why, Today)
                { Note = rival ? s.Get("rival.todayNote", "his", ctx.Fmt.Integer(ElectionRules.ShareOf(ElectionRules.Card(sim), 0)), "rep", ctx.Fmt.Integer(ElectionRules.EmployerPoints(sim))) : st.History.Count == 0 ? s.Get("election.todayNone", "swing", swing) : s.Plural("election.todayNote", st.History.Count, "swing", swing) });
            long left = st.NextPoll - ctx.Now;
            var poll = new LineVm(s.Get("election.next"), st.NextPoll == 0 ? s.Get("election.nextNone") : s.Get("election.nextValue", "season", SeasonOf(ctx, st.NextPoll)), Why, Today);
            if (st.NextPoll > 0) poll.Note = ElectionRules.Conduct(sim) ? s.Get("election.nextConduct", "time", ctx.Fmt.Duration(left)) : s.Get("election.nextNote", "time", ctx.Fmt.Duration(left));
            vm.Lines.Add(poll);
            if (rival) { RivalSheet.Rows(ctx, vm); return; } // a rival holds the chair: their rows, not a council mood
            string tax = s.Get("election.tax." + ElectionRules.Mood(sim).ToString().ToLowerInvariant());
            string note = s.Get("election.councilNote", "n", ctx.Fmt.Integer(ElectionRules.Slots(sim)), "tax", tax);
            if (st.GrantLeft > 0) note += " · " + s.Get("election.grantLeft", "amount", ctx.Fmt.Coins(st.GrantLeft));
            vm.Lines.Add(new LineVm(s.Get("election.council"), MoodWord(ctx, ElectionRules.Mood(sim)), CouncilWhy, 0) { Note = note });
        }

        // ---- the code of conduct ----

        /// <summary>A banner on the sheets whose buttons the code of conduct refuses, or nothing outside poll day.</summary>
        public static void Conduct(ViewContext ctx, SheetVm vm)
        {
            RivalSheet.Banner(ctx, vm);
            if (ElectionRules.Conduct(ctx.Sim)) vm.Lines.Add(new LineVm(ctx.Strings.Get("election.conduct"), null) { Banner = true, NoteTone = Tone.Warn });
        }

        /// <summary>On the Policies sheet: the council allows fewer policies than run, and what happens at the close.</summary>
        public static void Slots(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            int used = PolicyRules.Used(sim), slots = ElectionRules.Slots(sim);
            if (used > slots) vm.Lines.Add(new LineVm(ctx.Strings.Get("election.tooMany", "slots", ctx.Fmt.Integer(slots), "used", ctx.Fmt.Integer(used)), null) { Banner = true, NoteTone = Tone.Warn });
        }

        // ---- the count ----

        public static SheetVm Count(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("election.countTitle") };
            PollRecord r = ElectionRules.State(sim)?.Pending;
            if (r == null) { vm.Subtitle = s.Get("election.countNone"); return vm; }
            ElectionDef d = ElectionRules.Def(sim);
            TaxDef tax = TaxRules.Def(sim);
            vm.Subtitle = s.Get("election.countSub", "season", SeasonOf(ctx, r.Close));
            void Row(string label, string value) { vm.Lines.Add(new LineVm(label, value, Why, TheCount)); } // each line is the count's *Why?*
            if (r.Chair >= 0) // the town judged the rival: 100 − their share + your name as an employer (spec 041 §3.7)
            {
                Row(s.Get("rival.row.his", "his", ctx.Fmt.Integer(r.RivalShare)), ctx.Fmt.Integer(100 - r.RivalShare));
                Row(s.Get("rival.row.rep", "rep", ctx.Fmt.Integer(sim.State.People?.Reputation ?? 0)), Signed(ctx, r.Reputation));
                Row(s.Get("election.row.swing"), Signed(ctx, r.Swing));
                Row(s.Get("election.row.share"), s.Get("election.row.shareValue", "share", ctx.Fmt.Integer(r.Share), "result", s.Get(r.Result == PollResult.Lost ? "election.lost" : "election.won")));
                vm.Lines.Add(new LineVm(RivalCountText(ctx, r, d), null) { Banner = true, NoteTone = r.Result == PollResult.Lost ? Tone.Warn : Tone.Plain });
                vm.Actions.Add(ActionVm.Checked(ctx, "see", s.Get(r.Result == PollResult.Hostile || r.Result == PollResult.Lost ? "election.understood" : "election.thanks"), null, ActionKind.Primary, at => new SeeCount(at)));
                return vm;
            }
            Row(s.Get("election.row.approval"), ctx.Fmt.Integer(r.Approval));
            Row(r.JobsPercent < 0 ? s.Get("election.row.jobsNone") : s.Get("election.row.jobs", "pct", ctx.Fmt.Integer(r.JobsPercent)), Signed(ctx, r.Jobs));
            if (r.House != 0) Row(s.Get("election.row.house", "avg", ctx.Fmt.Percent(r.HouseAverage)), Signed(ctx, r.House));
            if (r.Business != 0) Row(s.Get("election.row.business", "avg", ctx.Fmt.Percent(r.BusinessAverage)), Signed(ctx, r.Business));
            if (r.Fee != 0) Row(s.Get("election.row.fee", "avg", ctx.Fmt.Percent(r.MarketAverage)), Signed(ctx, r.Fee));
            if (r.Bonus != 0) Row(s.Get("election.row.bonus"), Signed(ctx, r.Bonus));
            if (r.Depts != 0) Row(s.Get(r.Depts > 0 ? "election.row.deptsPaid" : "election.row.deptsUnpaid", "n", ctx.Fmt.Integer(d.DeptsBadCloses)), Signed(ctx, r.Depts));
            if (r.Scandals != 0) Row(s.Get("election.row.scandals"), Signed(ctx, r.Scandals));
            Row(s.Get("election.row.swing"), Signed(ctx, r.Swing));
            Row(s.Get("election.row.share"), s.Get("election.row.shareValue", "share", ctx.Fmt.Integer(r.Share), "result", s.Get(r.Result == PollResult.Lost ? "election.lost" : "election.won")));
            string text;
            switch (r.Result)
            {
                case PollResult.Hostile:
                    text = s.Get("election.give.hostile", "n", ctx.Fmt.Integer(d.Slots[(int)CouncilMood.Hostile]));
                    if (PolicyRules.Used(sim) > d.Slots[(int)CouncilMood.Hostile]) text += " " + s.Get("election.give.hostileEnd", "used", ctx.Fmt.Integer(PolicyRules.Used(sim)));
                    break;
                case PollResult.Neutral: text = s.Get("election.give.neutral", "n", ctx.Fmt.Integer(d.Slots[(int)CouncilMood.Neutral])); break;
                case PollResult.Supportive: text = s.Get("election.give.supportive", "n", ctx.Fmt.Integer(d.Slots[(int)CouncilMood.Supportive]), "grant", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.Grant))); break;
                default: text = s.Get(r.Rival < 0 ? "election.give.lostNoRival" : "election.give.lost", "rival", r.Rival < 0 ? "" : d.Rivals[r.Rival].Name, "style", r.Rival < 0 ? "" : s.Get("rival.style." + d.Rivals[r.Rival].Id), "weak", r.Rival < 0 ? "" : s.Get("rival.weak." + d.Rivals[r.Rival].Id)); break;
            }
            vm.Lines.Add(new LineVm(text, null) { Banner = true, NoteTone = r.Result == PollResult.Lost || r.Result == PollResult.Hostile ? Tone.Warn : Tone.Plain });
            vm.Actions.Add(ActionVm.Checked(ctx, "see", s.Get(r.Result == PollResult.Hostile || r.Result == PollResult.Lost ? "election.understood" : "election.thanks"), null, ActionKind.Primary, at => new SeeCount(at)));
            return vm;
        }

        /// <summary>What a poll held under a rival says: you won the chair back (with the council's mood your share gives), or they keep it, or another takes it.</summary>
        private static string RivalCountText(ViewContext ctx, PollRecord r, ElectionDef d)
        {
            var s = ctx.Strings;
            string old = d.Rivals[r.Chair].Name;
            if (r.Result == PollResult.Lost)
                return r.Rival == r.Chair ? s.Get("rival.give.kept", "rival", old) : s.Get("election.give.lost", "rival", d.Rivals[r.Rival].Name, "style", s.Get("rival.style." + d.Rivals[r.Rival].Id), "weak", s.Get("rival.weak." + d.Rivals[r.Rival].Id));
            string mood = s.Get("election.mood." + (r.Result == PollResult.Hostile ? "hostile" : r.Result == PollResult.Neutral ? "neutral" : "supportive")).ToLowerInvariant();
            return s.Get("rival.give.back", "rival", old, "mood", mood, "start", ctx.Fmt.Integer(TownLifeRules.Def(ctx.Sim).ApprovalStart));
        }

        // ---- the bell ----

        /// <summary>"Poll day is tomorrow" the day before the code of conduct; "The count is in" once a poll is held and not yet seen.</summary>
        public static void Alerts(ViewContext ctx, System.Collections.Generic.List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!ElectionRules.On(sim)) return;
            var s = ctx.Strings;
            PoliticsState st = ElectionRules.State(sim);
            long day = ClockDef.SecondsPerDay;
            if (st.NextPoll > 0 && ctx.Now >= st.NextPoll - 2 * day && ctx.Now < st.NextPoll - day)
            {
                int share = ElectionRules.ShareToday(sim);
                list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get(ElectionRules.InOpposition(sim) ? "rival.alertTomorrow" : "election.alertTomorrow", "share", ctx.Fmt.Integer(share), "band", Band(ctx, share)), Action = ActionVm.Open("election", s.Get("action.open"), new SheetRequest(TreasurySheet.Kind, 0, TownLifeSheet.Tab)) });
            }
            RivalSheet.Alerts(ctx, list);
            if (st.Pending != null)
                list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("election.alertCount"), Action = ActionVm.Open("count", s.Get("election.see"), new SheetRequest(Kind, 0)) });
        }
    }

    public static partial class WhyView
    {
        /// <summary>The share's <em>Why?</em>: approval, each report-card line in points over the closes since the Town, the share before the swing, and what would raise it.</summary>
        private static WhyVm ElectionWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ElectionDef d = ElectionRules.Def(sim);
            PoliticsState st = ElectionRules.State(sim);
            bool count = id == ElectionSheet.TheCount && (st.Pending ?? st.Last) != null; // the count waiting or the last one, else today
            PollRecord r = count ? st.Pending ?? st.Last : ElectionRules.Card(sim);
            TaxDef tax = TaxRules.Def(sim);
            bool rival = count ? r.Chair >= 0 : ElectionRules.InOpposition(sim); // a poll under a rival: the town judges them (spec 041 §3.7)
            int share = count ? r.Share : ElectionRules.ShareToday(sim);
            WhyVm vm = count ? New(ctx, "why.election.countTitle", ctx.Strings.Get("election.row.shareValue", "share", ctx.Fmt.Integer(share), "result", ctx.Strings.Get(r.Result == PollResult.Lost ? "election.lost" : "election.won")))
                : New(ctx, "why.election.title", ctx.Strings.Get("election.todayValue", "share", ctx.Fmt.Integer(share), "band", ElectionSheet.Band(ctx, share)));
            string S(int n) { return ElectionSheet.Signed(ctx, n); }
            Row(vm, ctx, "why.election.approval", ctx.Fmt.Integer(r.Approval));
            Row(vm, ctx, r.JobsPercent < 0 ? "why.election.jobsNone" : "why.election.jobs", S(r.Jobs), "pct", ctx.Fmt.Integer(r.JobsPercent));
            Row(vm, ctx, "why.election.house", S(r.House), "avg", Pct(ctx, r.HouseAverage), "usual", Pct(ctx, tax.HouseRate));
            Row(vm, ctx, "why.election.business", S(r.Business), "avg", Pct(ctx, r.BusinessAverage), "usual", Pct(ctx, tax.BusinessRate));
            Row(vm, ctx, "why.election.fee", S(r.Fee), "avg", Pct(ctx, r.MarketAverage), "usual", Pct(ctx, tax.MarketRate));
            if (r.Bonus != 0) Row(vm, ctx, "why.election.bonus", S(r.Bonus));
            Row(vm, ctx, r.Depts > 0 ? "why.election.deptsPaid" : r.Depts < 0 ? "why.election.deptsUnpaid" : "why.election.depts", S(r.Depts), "closes", ctx.Fmt.Integer(r.Closes), "n", ctx.Fmt.Integer(d.DeptsBadCloses));
            Row(vm, ctx, "why.election.scandals", S(r.Scandals));
            Row(vm, ctx, rival ? "why.election.beforeRival" : "why.election.before", ctx.Fmt.Integer(r.Before < 0 ? 0 : System.Math.Min(100, r.Before)));
            if (rival)
            {
                Row(vm, ctx, "why.election.rivalMinus", ctx.Fmt.Integer(100 - System.Math.Max(0, System.Math.Min(100, r.Before))));
                Row(vm, ctx, "why.election.employer", S(count ? r.Reputation : ElectionRules.EmployerPoints(ctx.Sim)), "rep", ctx.Fmt.Integer(RivalRules.Reputation(ctx.Sim)), "divisor", ctx.Fmt.Integer(d.ReturnReputationDivisor));
            }
            if (count) Row(vm, ctx, "why.election.swing", S(r.Swing), "swing", ctx.Fmt.Integer(d.Swing));
            if (rival) { Text(vm, ctx, "why.election.rivalText", "swing", ctx.Fmt.Integer(d.Swing), "win", ctx.Fmt.Integer(d.WinAt), "neutral", ctx.Fmt.Integer(d.NeutralAt), "supportive", ctx.Fmt.Integer(d.SupportiveAt)); return vm; }
            Text(vm, ctx, "why.election.text", "closes", ctx.Fmt.Integer(r.Closes), "max", ctx.Fmt.Integer(d.History), "swing", ctx.Fmt.Integer(d.Swing), "win", ctx.Fmt.Integer(d.WinAt), "neutral", ctx.Fmt.Integer(d.NeutralAt), "supportive", ctx.Fmt.Integer(d.SupportiveAt));
            Text(vm, ctx, "why.election.raise");
            return vm;
        }

        /// <summary>The council's <em>Why?</em>: what set the mood, what it gives now and what each mood would give.</summary>
        private static WhyVm CouncilWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ElectionDef d = ElectionRules.Def(sim);
            PoliticsState st = ElectionRules.State(sim);
            CouncilMood mood = ElectionRules.Mood(sim);
            WhyVm vm = New(ctx, "why.council.title", ElectionSheet.MoodWord(ctx, mood));
            Row(vm, ctx, "why.council.setBy", st.Last == null ? ctx.Strings.Get("why.council.noPoll") : ctx.Strings.Get("why.council.lastPoll", "share", ctx.Fmt.Integer(st.Last.Share)));
            Row(vm, ctx, "why.council.slots", ctx.Fmt.Integer(ElectionRules.Slots(sim)));
            Row(vm, ctx, "why.council.house", ctx.Strings.Get("why.council.perYear", "rate", Pct(ctx, TaxRules.Bound(sim, TaxKind.House))));
            Row(vm, ctx, "why.council.business", Pct(ctx, TaxRules.Bound(sim, TaxKind.Business)));
            Row(vm, ctx, "why.council.fee", Pct(ctx, TaxRules.Bound(sim, TaxKind.Market)));
            Row(vm, ctx, "why.council.grant", st.GrantLeft > 0 ? ctx.Strings.Get("why.council.grantLeft", "amount", Money(ctx, st.GrantLeft)) : ctx.Strings.Get("why.council.grantNone"));
            Text(vm, ctx, "why.council.text", "win", ctx.Fmt.Integer(d.WinAt), "neutral", ctx.Fmt.Integer(d.NeutralAt), "supportive", ctx.Fmt.Integer(d.SupportiveAt),
                "hostile", ctx.Fmt.Integer(d.Slots[0]), "n", ctx.Fmt.Integer(d.Slots[1]), "supportiveSlots", ctx.Fmt.Integer(d.Slots[2]), "grant", Money(ctx, Sim.Core.Market.MarketRules.Indexed(sim, d.Grant)), "poll", st.NextPoll == 0 ? ctx.Strings.Get("election.nextNone") : ctx.Strings.Get("election.nextValue", "season", ctx.Strings.Get("season." + Calendar.SeasonAt(st.NextPoll - 1, sim.Clock).ToString().ToLowerInvariant())));
            return vm;
        }

        /// <summary>The regional grant's <em>Why?</em>: what a supportive council gave, what is left, and what it pays.</summary>
        private static WhyVm GrantWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ElectionDef d = ElectionRules.Def(sim);
            PoliticsState st = ElectionRules.State(sim);
            WhyVm vm = New(ctx, "why.grant.title", Money(ctx, st.GrantLeft));
            Row(vm, ctx, "why.grant.term", Money(ctx, Sim.Core.Market.MarketRules.Indexed(sim, d.Grant)));
            Row(vm, ctx, "why.grant.left", Money(ctx, st.GrantLeft));
            Row(vm, ctx, "why.grant.min", Money(ctx, Sim.Core.Market.MarketRules.Indexed(sim, TownDebtRules.Def(sim).LoanMinWork)));
            Text(vm, ctx, "why.grant.text");
            return vm;
        }

        /// <summary><em>Jobs in town</em>: jobs by kind, the labour force, who is still looking and what an employer not yet open would add (spec 036 §3.7).</summary>
        private static WhyVm JobsWhy(ViewContext ctx, long id)
        {
            JobsCount c = JobsInTownRules.Count(ctx.Sim);
            WhyVm vm = New(ctx, "why.jobs.title", ctx.Strings.Get("election.pct", "n", ctx.Fmt.Integer(c.Percent)));
            Row(vm, ctx, "why.jobs.hands", ctx.Fmt.Integer(c.Hands));
            Row(vm, ctx, "why.jobs.fields", ctx.Fmt.Integer(c.Fields));
            Row(vm, ctx, "why.jobs.business", ctx.Fmt.Integer(c.Business));
            Row(vm, ctx, "why.jobs.doctor", ctx.Fmt.Integer(c.Doctor));
            if (c.Nurses > 0) Row(vm, ctx, "why.jobs.nurses", ctx.Fmt.Integer(c.Nurses));
            Row(vm, ctx, "why.jobs.jobs", ctx.Fmt.Integer(c.Jobs));
            Row(vm, ctx, "why.jobs.force", ctx.Fmt.Integer(c.Force));
            Row(vm, ctx, "why.jobs.looking", ctx.Fmt.Integer(System.Math.Max(0, c.Force - c.Jobs)));
            Simulation sim = ctx.Sim;
            if (sim.State.Businesses != null)
                foreach (Sim.Core.Definitions.BusinessTypeDef t in Sim.Core.Business.BusinessRules.Defs(sim).Types)
                    if (t.Crew != null && t.Era <= sim.State.Era.Current
                        && !sim.State.Businesses.Businesses.Exists(b => b.Status != Sim.Core.Business.BusinessStatus.Closed && Sim.Core.Business.BusinessRules.TypeOf(sim, b).Id == t.Id))
                    {
                        Sim.Core.Definitions.CrewSize least = t.Crew.Sizes[0], most = t.Crew.Sizes[t.Crew.Sizes.Count - 1];
                        long Jobs(Sim.Core.Definitions.CrewSize z) { return t.IsMall ? z.Capacity * t.Mall.JobsPerUnit : z.Posts; } // a mall's jobs are its shops'
                        Row(vm, ctx, BusinessWords.Key(ctx, "why.jobs.would", t), ctx.Strings.Get("why.jobs.range", "min", ctx.Fmt.Integer(Jobs(least)), "max", ctx.Fmt.Integer(Jobs(most))), "name", BusinessWords.InSentence(ctx, t));
                    }
            Text(vm, ctx, "why.jobs.text");
            return vm;
        }
    }
}
