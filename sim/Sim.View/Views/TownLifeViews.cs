using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Commands;
using Sim.Core.Maths;
using Sim.Core.Time;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The <em>Town life</em> tab of the town hall's sheet (US-151, spec 026 §7): approval, the five scores of your town's name (each a ? with its parts), what the name
    /// does, crime and inequality. A view: it reads the state and changes nothing.
    /// </summary>
    public static class TownLifeSheet
    {
        public const string Tab = "life", PromiseKind = "Promise";

        public static void Rows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ElectionSheet.Rows(ctx, vm); // spec 041: the next election, above approval
            ConflictSheet.Rows(ctx, vm); // spec 041 §3.9: the conflict score
            if (!TownLifeRules.Known(sim))
            {
                vm.Lines.Add(new LineVm(s.Get("life.notYet"), null) { Dim = true });
                return;
            }
            TownLifeState st = TownLifeRules.State(sim);

            vm.Lines.Add(LineVm.Header(s.Get("life.approvalHeader")));
            vm.Lines.Add(new LineVm(s.Get("life.approval"), ctx.Fmt.Integer(st.Approval.RoundToLong()), "lifeApproval", 0) { Note = s.Get(ElectionRules.InOpposition(sim) ? "life.approvalNoteRival" : "life.approvalNote") });
            if (st.ApprovalHistory.Count >= 2)
            {
                var trend = new TrendVm { FirstCaption = s.Get("life.trendFirst", "n", ctx.Fmt.Integer(st.ApprovalHistory.Count)), LastCaption = s.Get("life.trendNow") };
                foreach (int a in st.ApprovalHistory) trend.Values.Add(a);
                vm.Lines.Add(new LineVm(null, null) { Trend = trend });
            }

            Petitions(ctx, vm, st);

            vm.Lines.Add(LineVm.Header(s.Get("life.nameHeader")));
            for (int i = 0; i < TownLifeDef.Scores; i++)
            {
                int score = (int)st.Reputation[i].RoundToLong();
                vm.Lines.Add(new LineVm(s.Get("life.score." + i), ctx.Fmt.Integer(score), "lifeScore", i) { Meter = score });
            }
            vm.Lines.Add(new LineVm(PullLine(ctx), null, "lifePull", 0) { Dim = true });

            RiverSheet.Rows(ctx, vm); // spec 042 §3.6, US-315
            vm.Lines.Add(LineVm.Header(s.Get("life.fairHeader")));
            int left = (int)TownLifeRules.CrimeTown(ctx.Sim).RoundToLong(), raw = (int)st.Crime.RoundToLong(); // what the police or the watchman leave, as their own sheet says it
            vm.Lines.Add(new LineVm(s.Get("life.crime"), left == raw ? ctx.Fmt.Integer(raw) : s.Get(StationRules.IsOpen(ctx.Sim, StationRules.Police) ? "life.crimePolice" : "life.crimeWatchman", "now", ctx.Fmt.Integer(left), "without", ctx.Fmt.Integer(raw)), "lifeCrime", 0) { Note = s.Get("life.crimeNote") });
            if (st.RatioKnown) vm.Lines.Add(new LineVm(s.Get("life.ratio", "n", ctx.Fmt.Decimal1(st.Ratio)), null, "lifeRatio", 0) { Note = s.Get("life.ratioNote") });
            else vm.Lines.Add(new LineVm(s.Get("life.ratioFew"), null, "lifeRatio", 0) { Dim = true });
        }

        /// <summary>"Families come about 13% faster and the district's grants are 3.6% higher": what the name does (spec 026 §3.4, §3.7).</summary>
        public static string PullLine(ViewContext ctx)
        {
            var s = ctx.Strings;
            Fixed pull = TownLifeRules.Pull(ctx.Sim);
            long diff = (pull - Fixed.FromInt(100)).RoundToLong();
            Fixed grants = (TownLifeRules.GrantFactor(ctx.Sim) - Fixed.One) * Fixed.FromInt(100);
            string families = diff == 0 ? s.Get("life.pull.same") : diff > 0 ? s.Get("life.pull.faster", "n", ctx.Fmt.Integer(diff)) : s.Get("life.pull.slower", "n", ctx.Fmt.Integer(-diff));
            return grants > Fixed.Zero ? s.Get("life.pull.withGrants", "families", families, "g", ctx.Fmt.Decimal1(grants)) : families;
        }

        // ---- petitions (US-150) ----

        /// <summary>"6 families on the east side can't reach the clinic" (spec 026 §3.2).</summary>
        public static string Text(ViewContext ctx, TownPetition p)
        {
            var s = ctx.Strings;
            return s.Plural("petition.topic." + p.Topic, p.Households, "side", s.Get("petition.side." + p.Side));
        }

        /// <summary>The name of the season that the k-th coming close ends (1 is this season's), and the time until it.</summary>
        public static string CloseName(ViewContext ctx, int k, out long inSeconds)
        {
            ClockDef clock = ctx.Sim.Clock;
            long now = ctx.Sim.State.Clock.SimTime, season = clock.SecondsPerSeason;
            long at = (now / season + k) * season;
            inSeconds = at - now;
            return ctx.Strings.Get("season." + Calendar.SeasonAt(at - 1, clock).ToString().ToLowerInvariant());
        }

        private static void Petitions(ViewContext ctx, SheetVm vm, TownLifeState st)
        {
            var s = ctx.Strings;
            int standing = 0;
            int waiting = 0;
            foreach (TownPetition p in st.Petitions) { if (!p.Ended) standing++; if (p.Status == PetitionStatus.Open) waiting++; }
            vm.Lines.Add(LineVm.Header(waiting > 0 ? s.Get("petition.headerWaiting", "n", ctx.Fmt.Integer(waiting)) : s.Get("petition.header")));
            if (standing == 0) vm.Lines.Add(new LineVm(s.Get("petition.none"), null) { Dim = true });
            foreach (TownPetition p in st.Petitions)
            {
                if (p.Ended) continue;
                int id = p.Id;
                var line = new LineVm(Text(ctx, p), null, "lifePetition", id);
                if (p.Status == PetitionStatus.Open)
                {
                    PetitionDef rules = PetitionRules.Def(ctx.Sim);
                    // Under a rival chair petitions neither add nor take (spec 041 §3.5): no cost to name.
                    line.Note = ElectionRules.InOpposition(ctx.Sim) ? s.Get("petition.raisedQuiet", "n", s.Plural("petition.families", p.Households))
                        : s.Get("petition.raised", "n", s.Plural("petition.families", p.Households), "closes", ctx.Fmt.Integer(rules.IgnoredAfter), "cost", ctx.Fmt.Integer(-rules.Ignored));
                    if (p.Protest) { line.Note = CouncilSheet.ProtestNote(ctx, p); line.NoteTone = Tone.Warn; } // spec 041 §3.10: ignored under a hostile council
                    ActionVm soonest = ActionVm.Checked(ctx, "promise:" + id, s.Get("petition.promise"), null, ActionKind.Primary, at => new AnswerPetition(at, id, 1));
                    line.Action = ElectionRules.InOpposition(ctx.Sim) ? soonest /* greyed with the reason: every choice behind it would be refused */ : ActionVm.Open("promise:" + id, s.Get("petition.promise"), new SheetRequest(PromiseKind, id));
                    line.Also = ActionVm.Checked(ctx, "decline:" + id, s.Get("petition.decline"), null, ActionKind.Secondary, at => new AnswerPetition(at, id, 0));
                }
                else
                {
                    string close = CloseName(ctx, System.Math.Max(1, p.PromisedBy - st.Closes), out long dueIn);
                    PetitionDef d = PetitionRules.Def(ctx.Sim);
                    line.Note = s.Get("petition.promised", "close", close, "time", ctx.Fmt.Duration(dueIn), "kept", Signed(ctx, d.Kept), "broken", Signed(ctx, d.Broken));
                    if (dueIn <= 2 * ClockDef.SecondsPerDay && PetitionRules.Lapsing(ctx.Sim, p)) line.NoteTone = Tone.Warn;
                    line.Badge = s.Get("petition.promisedTag");
                }
                vm.Lines.Add(line);
            }
            int shown = 0;
            for (int i = st.Petitions.Count - 1; i >= 0 && shown < 3; i--)
            {
                TownPetition p = st.Petitions[i];
                if (!p.Ended) continue;
                shown++;
                if (shown == 1) vm.Lines.Add(LineVm.Header(s.Get("petition.endedHeader")));
                vm.Lines.Add(new LineVm(Text(ctx, p), s.Get("petition.end." + p.Status, "n", Signed(ctx, Points(ctx, p.Status))), "lifePetition", p.Id) { Dim = true });
            }
        }

        internal static int Points(ViewContext ctx, PetitionStatus how)
        {
            PetitionDef d = PetitionRules.Def(ctx.Sim);
            return how == PetitionStatus.Done ? d.Done : how == PetitionStatus.Kept ? d.Kept : how == PetitionStatus.Declined ? d.Declined : how == PetitionStatus.Ignored ? d.Ignored : d.Broken;
        }

        /// <summary>"+6" or "−8" (a real minus sign).</summary>
        public static string Signed(ViewContext ctx, int n) { return n >= 0 ? "+" + ctx.Fmt.Integer(n) : "−" + ctx.Fmt.Integer(-n); }

        /// <summary>
        /// How many of the families asking would be reached by the thing that answers a topic (Preview 60): a hall, a watchman's post, a playground or the water
        /// tower, from its own plot. Null for a topic no one building answers, or with nobody asking.
        /// </summary>
        public static string Reach(ViewContext ctx, int topic) { return Reach(ctx, topic, out _); }

        /// <summary>The same, saying too whether a promise could be kept that way (the box is green if so, orange if not).</summary>
        public static string Reach(ViewContext ctx, int topic, out bool keeps)
        {
            keeps = false;
            Simulation sim = ctx.Sim;
            PetitionDef d = PetitionRules.Def(sim);
            int civic = topic == PetitionDef.Hall ? CivicDef.Hall : topic == PetitionDef.Watchman ? CivicDef.Watchman : topic == PetitionDef.Playground ? CivicDef.Playground : -1;
            bool water = topic == PetitionDef.Water;
            if (civic < 0 && !water) return null;
            if (water ? !UtilityRules.On(sim) : !CivicRules.On(sim)) return null;
            var yours = TownLifeRules.Yours(sim);
            var asking = yours.FindAll(x => PetitionRules.Needs(sim, d, topic, x));
            if (asking.Count < PetitionRules.Needed(sim, d, yours.Count)) return null; // too few now: it ends by itself at the close
            if (civic == CivicDef.Watchman && WatchPostSheet.ForPetition(ctx, asking, PetitionRules.Needed(sim, d, yours.Count), out keeps) is string another) return another; // the first stands: another beside a road (ADR 0380)
            if (water ? UtilityRules.Built(sim, UtilityDef.Tower) : CivicRules.Staffed(sim, civic))
                // Standing but underfunded serves nobody, near or far: say so instead of "outside its reach".
                return ctx.Strings.Get((water ? UtilityRules.Working(sim, UtilityDef.Tower) : CivicRules.Condition(sim) > Sim.Core.Maths.Fixed.Zero) ? "petition.reach.stands" : "petition.reach.idle");
            int near = 0;
            foreach (var x in asking)
            {
                Sim.Core.Land.Building home = sim.State.Land.FindBuilding(x.HomeId);
                if (water) { if (home != null && home.TileId >= 0 && CoverageRules.Within(sim, home.TileId, UtilityRules.Def(sim, UtilityDef.Tower).Tile, UtilityRules.Def(sim, UtilityDef.Tower).Reach)) near++; }
                else if (home == null || CivicRules.Covered(sim, civic, home.TileId)) near++;
            }
            keeps = asking.Count - near < PetitionRules.Needed(sim, d, yours.Count);
            string how = near == asking.Count ? "all" : keeps ? "enough" : near == 0 ? "none" : "short";
            return ctx.Strings.Get("petition.reach." + how, "thing", ctx.Strings.Get("petition.reach.thing." + topic), "k", ctx.Fmt.Integer(near), "n", ctx.Fmt.Integer(asking.Count));
        }

        /// <summary>What would answer a petition, with its price and the way to its plot (the Phase 3 Editor check, B31); null for a topic no one building answers (rent, work, a road).</summary>
        public static LineVm Answer(ViewContext ctx, int topic)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int civic = topic == PetitionDef.Hall ? CivicDef.Hall : topic == PetitionDef.Watchman ? CivicDef.Watchman : topic == PetitionDef.Playground ? CivicDef.Playground : -1;
            int tile;
            string price = null;
            if (civic == CivicDef.Watchman && WatchPostRules.CanBuild(sim) == RejectReason.None) // the first stands, or the police station is open: another beside a road (ADR 0380)
                return new LineVm(s.Get("petition.answer"), s.Get(StationRules.IsOpen(sim, StationRules.Police) ? "watch.anotherOutpost" : "watch.another")) { Note = s.Get("petition.answerCost", "cost", ctx.Fmt.Coins(WatchPostRules.Cost(sim))), Action = WatchPostSheet.Place(ctx, s.Get("watch.choose")) };
            if (civic >= 0 && CivicRules.On(sim)) { tile = CivicRules.Def(sim, civic).Tile; if (!CivicRules.Built(sim, civic)) price = ctx.Fmt.Coins(CivicRules.Cost(sim, civic)); }
            else if (topic == PetitionDef.Water && UtilityRules.On(sim)) { tile = UtilityRules.Def(sim, UtilityDef.Tower).Tile; if (!UtilityRules.Built(sim, UtilityDef.Tower)) price = ctx.Fmt.Coins(UtilityRules.Cost(sim, UtilityDef.Tower)); }
            else if (topic == PetitionDef.Clinic && ClinicRules.On(sim)) { tile = ClinicRules.Def(sim).Tile; if (ClinicRules.State(sim).Status == ClinicStatus.None) price = ctx.Fmt.Coins(ClinicRules.Price(sim)); }
            else if (topic == PetitionDef.School && Sim.Core.People.SchoolRules.On(sim)) { tile = Sim.Core.People.SchoolRules.Def(sim).Tile; if (Sim.Core.People.SchoolRules.State(sim).Status == Sim.Core.People.SchoolStatus.None) price = ctx.Fmt.Coins(Sim.Core.People.SchoolRules.Price(sim)); }
            else return null;
            return new LineVm(s.Get("petition.answer"), s.Get("petition.reach.thing." + topic)) { Note = price == null ? s.Get("petition.answerStands") : s.Get("petition.answerCost", "cost", price), Action = ActionVm.Open("answerPlot", s.Get("petition.seePlot"), new SheetRequest("Tile", tile)) };
        }

        /// <summary>The Promise sheet (spec 026 §3.2): the petition, and a choice of when to keep it by. Nothing is spent; a promise can't be withdrawn.</summary>
        public static SheetVm Promise(ViewContext ctx, long id)
        {
            var s = ctx.Strings;
            TownLifeState st = TownLifeRules.State(ctx.Sim);
            TownPetition p = st == null ? null : st.Petitions.Find(x => x.Id == id);
            if (p == null || p.Status != PetitionStatus.Open) return new SheetVm { Icon = "menu", Title = ctx.Reject(RejectReason.PetitionClosed) };
            PetitionDef d = PetitionRules.Def(ctx.Sim);
            var vm = new SheetVm { Icon = "menu", Title = s.Get("petition.promiseTitle"), Subtitle = Text(ctx, p) };
            string reach = Reach(ctx, p.Topic, out bool keeps);
            if (reach != null) vm.Lines.Add(new LineVm(reach, null) { Banner = true, NoteTone = keeps ? Tone.Good : Tone.Warn });
            LineVm answer = Answer(ctx, p.Topic);
            if (answer != null) vm.Lines.Add(answer);
            foreach (int k in d.PromiseCloses)
            {
                int closes = k;
                string name = CloseName(ctx, closes, out long inSeconds);
                var line = new LineVm(s.Get("petition.by", "close", name), null) { Note = s.Get("petition.byIn", "time", ctx.Fmt.Duration(inSeconds)) };
                line.Action = ActionVm.Checked(ctx, "promise:" + id + ":" + closes, s.Get("petition.promise"), null, ActionKind.Primary, at => new AnswerPetition(at, (int)id, closes));
                vm.Lines.Add(line);
            }
            vm.Lines.Add(new LineVm(s.Get("petition.promiseNote", "kept", Signed(ctx, d.Kept), "broken", Signed(ctx, d.Broken)) + (p.Topic == PetitionDef.Rent || p.Topic == PetitionDef.Work ? "" : " " + s.Get("petition.promiseEarly")), null) { Dim = true });
            return vm;
        }
    }
}
