using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Progress;
using Sim.Core.Time;

namespace Sim.View.Views
{
    /// <summary>The letter page's buttons: the platform runs them (Continue and Skip send the guide's commands).</summary>
    public static class LetterIds
    {
        public const string Continue = "letter:continue";
        public const string ShowMe = "letter:showMe";
        public const string Skip = "letter:skip";
        public const string Yes = SettingsIds.Yes;
        public const string NotNow = SettingsIds.NotNow;
    }

    /// <summary>One page of the letter (spec 009 §3.1, §7, AC-11).</summary>
    public sealed class LetterVm
    {
        public string ChapterId { get; internal set; }
        public string Title { get; internal set; }
        public string Text { get; internal set; }
        public string Signature { get; internal set; }

        /// <summary>"Page 2 of 5 · read it again from the Menu".</summary>
        public string Footer { get; internal set; }

        /// <summary>What <see cref="LetterIds.ShowMe"/> opens, or null (no Show me).</summary>
        public SheetRequest? ShowMe { get; internal set; }

        /// <summary>The page asks about notifications (<c>comeBack</c>, ADR 0045 §2): Yes, nudge me / Not now.</summary>
        public bool Asks { get; internal set; }

        public List<CardButton> Buttons { get; } = new List<CardButton>();
    }

    /// <summary>The first session's nudge pill (ADR 0045 §1, AC-13): one line, or the tour lines to rotate, and the highlight.</summary>
    public sealed class NudgeVm
    {
        public List<string> Lines { get; } = new List<string>();

        /// <summary>What a tap on each line opens (null: replay the highlight).</summary>
        public List<SheetRequest?> Opens { get; } = new List<SheetRequest?>();

        /// <summary>What glows: <c>bed:&lt;id&gt;</c>, <c>tile:&lt;id&gt;</c>, <c>hut</c> or <c>store</c>; null for nothing.</summary>
        public string Highlight { get; internal set; }
    }

    /// <summary>
    /// The guide (spec 009 §3.2–3.3, §3.7): watches the state and the events after every command and Sync, works out which
    /// first-session steps are done (it returns <c>CompleteStep</c> commands for the host to send) and which letter chapters
    /// are due, in priority order, each once. Seeing a chapter is the <c>SeeChapter</c> command sent when the page is closed, so
    /// "seen" saves and replays with the town. What happened since launch (events, sheets visited, hours of low Care) is kept
    /// here in memory only: it starts again after a relaunch, and a chapter whose moment passed comes the next time.
    /// </summary>
    public sealed class Guide
    {
        private readonly List<int> _queue = new List<int>(); // due chapters, by index (= priority)
        private readonly HashSet<string> _happened = new HashSet<string>(StringComparer.Ordinal); // membership only
        private readonly HashSet<string> _sheets = new HashSet<string>(StringComparer.Ordinal);
        private long _longestSown;
        private int _careLowHours;

        private static OnboardingDefs Defs(Simulation sim) { return sim.Config.Game?.Onboarding; }

        /// <summary>True while the first session's steps run: not skipped and not finished.</summary>
        public static bool FirstSessionActive(Simulation sim)
        {
            GuidanceState g = sim.State.Guidance;
            return g != null && !g.Skipped && g.Step < Defs(sim).Steps.Count;
        }

        /// <summary>Reads a batch of events (a command's, a live Sync's, or an away advance's).</summary>
        public void Observe(Simulation sim, IReadOnlyList<SimEvent> events)
        {
            OnboardingDefs d = Defs(sim);
            if (d == null) return;
            bool away = false;
            int hours = 0;
            foreach (SimEvent e in events)
            {
                _happened.Add(Name(e));
                if (e is AwayAdvanceCompleted) away = true;
                if (e is HourStarted) hours++;
                if (e is CropSown c) _longestSown = Math.Max(_longestSown, c.ReadyAt - c.SimTime);
            }
            // Care below 1.0 with crops to tend, counted in live hours only (spec 009 §3.3, "labour").
            if (!away && hours > 0) _careLowHours = FarmRules.LabourDemand(sim) > Fixed.Zero && sim.State.Farm.CareRatio < Fixed.One ? _careLowHours + hours : 0;

            GuidanceState g = sim.State.Guidance;
            for (int i = 0; i < d.Chapters.Count; i++)
            {
                if (g.HasSeen(i) || _queue.Contains(i)) continue;
                foreach (ConditionDef t in d.Chapters[i].Triggers)
                    if (Fires(sim, t, events)) { Enqueue(i); break; }
            }
        }

        /// <summary>A rejected command (the <c>rejection</c> trigger: money short for a sowing, a hut or a hire).</summary>
        public void Rejected(Simulation sim, Command command, RejectReason reason)
        {
            OnboardingDefs d = Defs(sim);
            if (d == null) return;
            for (int i = 0; i < d.Chapters.Count; i++)
            {
                if (sim.State.Guidance.HasSeen(i) || _queue.Contains(i)) continue;
                foreach (ConditionDef t in d.Chapters[i].Triggers)
                    if (t.Trigger == TriggerKind.Rejection && t.Value == reason.ToString() && Contains(t.Names, command.GetType().Name)) { Enqueue(i); break; }
            }
        }

        /// <summary>The host showed the While you were away card (the <c>awayCard</c> trigger: "Welcome back" follows it).</summary>
        public void AwayCardShown(Simulation sim) { EnqueueKind(sim, TriggerKind.AwayCard); }

        private void EnqueueKind(Simulation sim, TriggerKind kind)
        {
            OnboardingDefs d = Defs(sim);
            if (d == null) return;
            for (int i = 0; i < d.Chapters.Count; i++)
            {
                if (sim.State.Guidance.HasSeen(i) || _queue.Contains(i)) continue;
                foreach (ConditionDef t in d.Chapters[i].Triggers)
                    if (t.Trigger == kind) { Enqueue(i); break; }
            }
        }

        /// <summary>A sheet the player opened (the <c>sheetVisited</c> goal): "Founder", "Store"...</summary>
        public void SheetVisited(string kind, Simulation sim = null, long id = -1)
        {
            _sheets.Add(kind);
            // The cattle chapter opens on the first visit to the cattle acre once cattle unlock (spec 012 §3.13).
            if (kind == "Tile" && sim?.Config.Game?.Onboarding != null && sim.Config.Game.Livestock != null && id == sim.Config.Game.Livestock.Livestock.ShedTile
                && Sim.Core.Livestock.LivestockRules.Unlocked(sim)) EnqueueKind(sim, TriggerKind.CattleAcre);
            if (kind != "Store" || sim?.Config.Game?.Onboarding == null || MarketRules.TraderBuys(sim)) return;
            var goods = sim.Config.Game.Market.Goods;
            for (int g = 0; g < goods.Count; g++)
                if (goods[g].Kind == GoodKind.Produce && sim.State.Market.InStore(g) > sim.State.Market.OnOffer(g)) { EnqueueKind(sim, TriggerKind.StoreTruckAway); return; }
        }

        /// <summary>The steps whose goals hold now, in order, as commands to send (a goal reached early skips its step, AC-3).</summary>
        public List<Command> StepCommands(Simulation sim, long at)
        {
            var list = new List<Command>();
            if (!FirstSessionActive(sim)) return list;
            OnboardingDefs d = Defs(sim);
            for (int s = sim.State.Guidance.Step; s < d.Steps.Count && GoalHolds(sim, d.Steps[s]); s++) list.Add(new CompleteStep(at, d.Steps[s].Id));
            return list;
        }

        /// <summary>
        /// The chapter to open now, or null: a finished step's page that reacts to it, then the current step's page, then the due
        /// pages in priority order.
        /// </summary>
        public string Next(Simulation sim)
        {
            OnboardingDefs d = Defs(sim);
            if (d == null) return null;
            GuidanceState g = sim.State.Guidance;
            if (!g.Skipped)
                for (int s = 0; s < g.Step && s < d.Steps.Count; s++)
                    if (d.Steps[s].PageAfter && !g.HasSeen(d.Steps[s].Chapter)) return d.Chapters[d.Steps[s].Chapter].Id;
            if (FirstSessionActive(sim) && !d.Steps[g.Step].PageAfter)
            {
                int ch = d.Steps[g.Step].Chapter;
                if (!g.HasSeen(ch)) return d.Chapters[ch].Id;
            }
            _queue.RemoveAll(g.HasSeen);
            return _queue.Count == 0 ? null : d.Chapters[_queue[0]].Id;
        }

        /// <summary>The page was closed (Continue, Show me, Yes or Not now): it's seen.</summary>
        public Command Close(string chapterId, long at) { return new SeeChapter(at, chapterId); }

        /// <summary>"I'll find my own way": the page is seen and the first session ends (spec 009 §3.2).</summary>
        public Command[] Skip(string chapterId, long at) { return new Command[] { new SeeChapter(at, chapterId), new SkipFirstSession(at) }; }

        /// <summary>The nudge pill now, or null (no step, its page not read yet, or a step that waits only on a page).</summary>
        public NudgeVm Nudge(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (!FirstSessionActive(sim)) return null;
            StepDef st = Defs(sim).Steps[sim.State.Guidance.Step];
            if (!(st.PageAfter || sim.State.Guidance.HasSeen(st.Chapter)) || st.Goal.Goal == GoalKind.ChapterClosed) return null;
            // The sale nudge never points at an empty store or a trader who's bought his fill today (ADR 0046 §3).
            if (st.Highlight == "store" && !TraderWouldBuy(sim)) return null;
            var vm = new NudgeVm { Highlight = Highlight(sim, st.Highlight) };
            vm.Lines.Add(ctx.Strings.Get("nudge." + st.Id));
            vm.Opens.Add(null);
            bool waiting = false, ready = false;
            foreach (GardenBed b in sim.State.Farm.Beds)
            {
                if (b.State == BedState.Growing) waiting = true;
                if (b.State == BedState.Ready) ready = true;
            }
            if (waiting && !ready)
                foreach (string sheet in st.Tour)
                {
                    vm.Lines.Add(ctx.Strings.Get("tour." + sheet.Split(':')[0]));
                    vm.Opens.Add(Letter.Sheet(sim, sheet));
                }
            return vm;
        }

        private static bool TraderWouldBuy(Simulation sim)
        {
            var goods = sim.Config.Game.Market.Goods;
            MarketState m = sim.State.Market;
            for (int g = 0; g < goods.Count; g++)
                if (goods[g].Kind == GoodKind.Produce && m.InStore(g) > m.OnOffer(g) && MarketRules.TraderCapacityLeft(sim, g) > 0) return true;
            return false;
        }

        private void Enqueue(int chapter)
        {
            int at = _queue.BinarySearch(chapter);
            if (at < 0) _queue.Insert(~at, chapter);
        }

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            foreach (string n in names) if (n == name) return true;
            return false;
        }

        private bool AnyHappened(IReadOnlyList<string> names)
        {
            foreach (string n in names) if (_happened.Contains(n)) return true;
            return false;
        }

        /// <summary>An event's name in the content: its type, and for an era its id too ("EraUnlocked(hamlet)"), so each era has its own page.</summary>
        private static string Name(SimEvent e) { return e is EraUnlocked u ? "EraUnlocked(" + u.EraId + ")" : e.GetType().Name; }

        private bool Fires(Simulation sim, ConditionDef t, IReadOnlyList<SimEvent> events)
        {
            switch (t.Trigger)
            {
                case TriggerKind.Event:
                    foreach (SimEvent e in events) if (Contains(t.Names, Name(e))) return true;
                    return false;
                case TriggerKind.SeasonStart:
                    foreach (SimEvent e in events) if (e is SeasonStarted s && s.Season.ToString().ToLowerInvariant() == t.Value) return true;
                    return false;
                case TriggerKind.StoreAbovePercent:
                    long cap = Store.CapacityGrams(sim);
                    return cap > 0 && Store.UsedGrams(sim) * 100 > cap * t.Number;
                case TriggerKind.TraderFull:
                    if (!MarketRules.TraderBuys(sim)) return false; // the truck away isn't "full" (spec 011: truckAway)
                    var goods = sim.Config.Game.Market.Goods;
                    for (int g = 0; g < goods.Count; g++)
                        if (goods[g].Kind == GoodKind.Produce && sim.Config.Game.Market.Region.TraderBuyPerDay(g) > 0 && MarketRules.TraderCapacityLeft(sim, g) == 0) return true;
                    return false;
                case TriggerKind.CareBelowForHours:
                    return _careLowHours >= t.Number;
                case TriggerKind.CashBelowHutCost:
                    GameDefs game = sim.Config.Game;
                    if (game.People == null || !sim.State.Guidance.HasSeen(t.AfterChapter) || EraRules.Huts(sim) > 0 || sim.State.People.Constructions.Count > 0) return false;
                    return sim.State.Ledger.Cash < MarketRules.Indexed(sim, game.Buildings[game.People.HandHut].Value);
                default: return false; // Step: opened by its step; Rejection: see Rejected; AwayCard: see AwayCardShown
            }
        }

        private bool GoalHolds(Simulation sim, StepDef st)
        {
            ConditionDef goal = st.Goal;
            switch (goal.Goal)
            {
                case GoalKind.ChapterClosed: return sim.State.Guidance.HasSeen(st.Chapter);
                case GoalKind.BedGrowing:
                    foreach (GardenBed b in sim.State.Farm.Beds) if (b.State != BedState.Empty) return true;
                    return _happened.Contains("GardenPicked");
                case GoalKind.SheetVisited: return _sheets.Contains(goal.Value);
                case GoalKind.Event: return AnyHappened(goal.Names);
                case GoalKind.CropSown:
                    long need = goal.Number * 3600L;
                    if (_longestSown >= need) return true;
                    foreach (Crop c in sim.State.Farm.Crops) if (c.ReadyAt - c.SownAt >= need) return true;
                    return false;
                default: return false;
            }
        }

        /// <summary>The step's highlight with <c>readyBed</c> resolved to the bed that's ready (or the first bed).</summary>
        private static string Highlight(Simulation sim, string highlight)
        {
            if (highlight != "readyBed") return highlight;
            foreach (GardenBed b in sim.State.Farm.Beds) if (b.State == BedState.Ready) return "bed:" + b.Id;
            return sim.State.Farm.Beds.Count == 0 ? null : "bed:" + sim.State.Farm.Beds[0].Id;
        }
    }

    /// <summary>The letter: a page (AC-11), the list to read again (AC-12), and where Show me goes.</summary>
    public static class Letter
    {
        /// <summary>
        /// A page. <paramref name="reading"/>: opened again from the list (Continue only, no command). The <c>comeBack</c> page asks
        /// about notifications while they are off and nothing has asked yet (ADR 0045 §2).
        /// </summary>
        public static LetterVm Page(ViewContext ctx, string chapterId, bool reading, SettingsInfo info, int notifyAsked)
        {
            Simulation sim = ctx.Sim;
            OnboardingDefs d = sim.Config.Game.Onboarding;
            int index = d.IndexOfChapter(chapterId);
            ChapterDef ch = d.Chapters[index];
            var s = ctx.Strings;
            GuidanceState g = sim.State.Guidance;
            int seen = g.Seen.Count + (g.HasSeen(index) ? 0 : 1);
            int page = g.HasSeen(index) ? g.Seen.IndexOf(index) + 1 : seen;
            var vm = new LetterVm
            {
                ChapterId = chapterId,
                Title = s.Get("letterTitle." + chapterId),
                Text = Text(ctx, chapterId, info, out bool asks),
                Signature = s.Get("letter.signature"),
                Footer = s.Get("letter.footer", "page", ctx.Fmt.Integer(page), "count", ctx.Fmt.Integer(seen)),
                ShowMe = Sheet(sim, ch.Action),
            };
            vm.Asks = asks && !reading && notifyAsked == 0 && !info.NotificationsOn;
            if (!vm.Asks && asks) vm.Text = s.Get("letter.comeBack.on", "crop", LongCropName(ctx), "time", LongCropTime(ctx, info), "quick", QuickLine(ctx, info));
            if (vm.Asks)
            {
                vm.Buttons.Add(new CardButton(LetterIds.Yes, s.Get("card.yesNudge"), ActionKind.Primary));
                vm.Buttons.Add(new CardButton(LetterIds.NotNow, s.Get("card.notNow"), ActionKind.Secondary));
                return vm;
            }
            if (vm.ShowMe != null) vm.Buttons.Add(new CardButton(LetterIds.ShowMe, s.Get("letter.showMe"), ActionKind.Secondary));
            vm.Buttons.Add(new CardButton(LetterIds.Continue, s.Get("letter.continue"), ActionKind.Primary));
            if (!reading && Guide.FirstSessionActive(sim) && d.Steps[g.Step].Chapter == index && g.Step > 0 && g.Step < d.Steps.Count - 1)
                vm.Buttons.Add(new CardButton(LetterIds.Skip, s.Get("letter.skip"), ActionKind.Secondary));
            return vm;
        }

        /// <summary>Menu → Letter: the pages seen, in the order seen, then the next era's progress, "Becoming a Hamlet" (AC-12) or a Village. Reading sends nothing.</summary>
        public static SheetVm List(ViewContext ctx)
        {
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "letter", Title = s.Get("letter.listTitle"), Subtitle = s.Get("letter.listSubtitle") };
            OnboardingDefs d = ctx.Sim.Config.Game.Onboarding;
            vm.Lines.Add(new LineVm(ProgressSheet.Title(ctx), s.Get(ProgressSheet.Last(ctx) ? "letter.reachedNote" : "letter.progressNote")) { Action = ActionVm.Open("progress", s.Get("action.open"), new SheetRequest("Progress", 0)) }); // first: it is what the player looks for here (Sprint 51, B11)
            foreach (int c in ctx.Sim.State.Guidance.Seen)
            {
                string id = d.Chapters[c].Id;
                vm.Lines.Add(new LineVm(s.Get("letterTitle." + id), null) { Action = ActionVm.Open("read:" + id, s.Get("letter.read"), new SheetRequest("LetterPage", c)) });
            }
            return vm;
        }

        /// <summary>
        /// The string keys the onboarding content needs, each with the field that needs it (spec 009 AC-1, AC-10): a page's title
        /// and text (a season page's opening line), a step's nudge, a tour line. Missing ones are returned as "field: key".
        /// </summary>
        public static List<string> MissingStrings(OnboardingDefs d, Text.StringTable t)
        {
            var missing = new List<string>();
            void Need(string field, string key) { if (!t.Has(key)) missing.Add(field + ": " + key); }
            for (int i = 0; i < d.Chapters.Count; i++)
            {
                string id = d.Chapters[i].Id, f = "onboarding.chapters[" + i + "]";
                Need(f, "letterTitle." + id);
                Need(f, id.StartsWith("season.", StringComparison.Ordinal) ? "hint.intro." + id.Substring(7) : "letter." + id);
                if (id == "comeBack") Need(f, "letter.comeBack.on");
                if (d.Chapters[i].Action != null && !KnownAction(d.Chapters[i].Action)) missing.Add(f + ".action: unknown sheet " + d.Chapters[i].Action);
            }
            for (int i = 0; i < d.Steps.Count; i++)
            {
                StepDef st = d.Steps[i];
                string f = "onboarding.steps[" + i + "]";
                if (st.Goal.Goal != GoalKind.ChapterClosed) Need(f, "nudge." + st.Id);
                foreach (string sheet in st.Tour)
                {
                    Need(f + ".tour", "tour." + sheet.Split(':')[0]);
                    if (!KnownAction(sheet)) missing.Add(f + ".tour: unknown sheet " + sheet);
                }
            }
            return missing;
        }

        private static bool KnownAction(string action)
        {
            switch (action.Split(':')[0])
            {
                case "bed": case "field": case "founder": case "store": case "alerts": case "report": case "people": case "money": case "progress": case "orders": case "shed": return true;
                default: return false;
            }
        }

        /// <summary>A content action ("store", "bed:1", "field:20") as the sheet it opens.</summary>
        public static SheetRequest? Sheet(Simulation sim, string action)
        {
            if (action == null) return null;
            string[] p = action.Split(':');
            long id = p.Length > 1 ? long.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 0;
            switch (p[0])
            {
                case "bed": return new SheetRequest("Bed", id);
                case "field": return new SheetRequest("Tile", id);
                case "founder": return new SheetRequest("Founder", 0);
                case "store": return new SheetRequest("Store", 0);
                case "alerts": return new SheetRequest("Alerts", 0);
                case "report":
                    var reports = sim.State.Finance.Reports;
                    return reports.Count == 0 ? (SheetRequest?)new SheetRequest("Money", 0) : new SheetRequest("Report", reports[reports.Count - 1].Period);
                case "people": return new SheetRequest("People", 0);
                case "money": return new SheetRequest("Money", 0, MoneySheet.Wealth); // the borrowing letter: the lenders are on Your wealth
                case "progress": return new SheetRequest("Progress", 0);
                case "orders": return new SheetRequest("Orders", 0);
                case "shed": return new SheetRequest("Tile", sim.Config.Game.Livestock.Livestock.ShedTile);
                default: throw new ArgumentException("unknown letter action '" + action + "'");
            }
        }

        private static string Text(ViewContext ctx, string id, SettingsInfo info, out bool asks)
        {
            asks = id == "comeBack";
            var s = ctx.Strings;
            if (asks) return s.Get("letter.comeBack", "crop", LongCropName(ctx), "time", LongCropTime(ctx, info), "quick", QuickLine(ctx, info));
            if (id.StartsWith("season.", StringComparison.Ordinal)) return Hints.Season(ctx, id.Substring(7));
            if (id == "village") return s.Get("letter.village", "business", VillageBusiness(ctx));
            if (id == "welcome") return s.Get("letter.welcome", "name", ctx.Sim.State.Farm?.Founder.Name ?? s.Get("letter.beta")); // "My dear Ravi" (spec 034 §3.1)
            return s.Get("letter." + id);
        }

        /// <summary>The business whose seasons met the Village's gate ("flour mill"), or "business" (the developer panel's Next era).</summary>
        private static string VillageBusiness(ViewContext ctx)
        {
            Business b = EraRules.Business(ctx.Sim);
            return b == null ? ctx.Strings.Get("letter.yourBusiness") : BusinessWords.InSentence(ctx, BusinessRules.TypeOf(ctx.Sim, b));
        }

        private static Crop LongCrop(ViewContext ctx)
        {
            Crop best = null;
            foreach (Crop c in ctx.Sim.State.Farm.Crops) if (best == null || c.ReadyAt - c.SownAt > best.ReadyAt - best.SownAt) best = c;
            return best;
        }

        private static string LongCropName(ViewContext ctx)
        {
            Crop c = LongCrop(ctx);
            return c == null ? ctx.Strings.Get("letter.yourCrop") : ctx.Strings.Get(ctx.Sim.Config.Game.Farm.Crops[c.Def].NameKey).ToLowerInvariant();
        }

        /// <summary>
        /// The quicker crops (spec 020 G20): " Your other acres needn't wait: sown now, okra would be ready today at 19:00 and maize tonight at
        /// 21:00." The two quickest in-season field crops on the ladder's middle rungs (<see cref="Content.UiDef.ComeBackQuickMinMinutes"/>),
        /// other than the long crop, each with when it would be ready if sown now; empty when there are none.
        /// </summary>
        public static string QuickLine(ViewContext ctx, SettingsInfo info)
        {
            Simulation sim = ctx.Sim;
            Season season = Calendar.SeasonAt(ctx.Now, sim.Clock);
            Crop longCrop = LongCrop(ctx);
            var picked = new List<CropDef>();
            foreach (CropDef c in System.Linq.Enumerable.OrderBy(sim.Config.Game.Farm.Crops, x => x.GrowthSeconds)) // quickest first, ties in content order
            {
                if (c.Fodder || !c.SowSeasons[(int)season] || (longCrop != null && sim.Config.Game.Farm.Crops[longCrop.Def] == c)) continue;
                if (c.GrowthMinutes < ctx.Ui.ComeBackQuickMinMinutes || c.GrowthMinutes > ctx.Ui.ComeBackQuickMaxMinutes) continue;
                picked.Add(c);
                if (picked.Count == 2) break;
            }
            if (picked.Count == 0) return "";
            var s = ctx.Strings;
            var parts = new List<string>();
            foreach (CropDef c in picked)
                parts.Add(s.Get(parts.Count == 0 ? "letter.comeBack.quickFirst" : "letter.comeBack.quickMore",
                    "crop", s.Get(c.NameKey).ToLowerInvariant(), "time", WallTime.Ready(ctx, info.NowWallUtc + c.GrowthSeconds, info)));
            return " " + s.Get("letter.comeBack.quick", "crops", string.Join(" " + s.Get("list.and") + " ", parts));
        }

        private static string LongCropTime(ViewContext ctx, SettingsInfo info)
        {
            Crop c = LongCrop(ctx);
            long readyIn = c == null ? 0 : Math.Max(0, c.ReadyAt - ctx.Now);
            return WallTime.Ready(ctx, info.NowWallUtc + readyIn, info);
        }
    }

    /// <summary>
    /// The seasonal crop hints (spec 009 §3.4, AC-6) and the seed-keeping hint (§3.5, AC-7), built from content: the crops sown in
    /// the season, the field good at its highest seasonal price, and the seeds that cost more next season.
    /// </summary>
    public static class Hints
    {
        public static string Season(ViewContext ctx, string seasonId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            FarmDefs farm = sim.Config.Game.Farm;
            MarketDefs market = sim.Config.Game.Market;
            int season = SeasonIndex(seasonId), next = (season + 1) % 4;
            var crops = new List<string>();
            int best = -1;
            Fixed bestFactor = Fixed.One;
            var dearer = new List<string>();
            foreach (CropDef c in System.Linq.Enumerable.OrderBy(farm.Crops, x => x.GrowthSeconds)) // quickest first, ties in content order (spec 020 §3.7)
            {
                if (c.Fodder || !FarmRules.Opened(sim, c)) continue; // fodder has its own place on the sow sheet once cattle unlock (spec 012 §3.8b); cotton from the Village (spec 050 §3.1)
                string name = s.Get(c.NameKey).ToLowerInvariant();
                if (c.SowSeasons[season]) crops.Add(name);
                int good = c.OutputGood;
                Fixed f = market.Region.SeasonalFactor(good, season);
                // Only what the player can have: a crop sowable now or a good that keeps (spec 020 §3.7, G17).
                bool within = c.SowSeasons[season] || market.Goods[good].SpoilagePerDay <= ctx.Ui.HintKeepsSpoilagePerDay;
                if (within && f > bestFactor) { best = good; bestFactor = f; }
                int seed = c.SeedGood;
                if (market.Region.SeasonalFactor(seed, next) > market.Region.SeasonalFactor(seed, season)) dearer.Add(name);
            }
            var parts = new List<string> { s.Get("hint.intro." + seasonId), s.Get("hint.sow", "crops", AtMostFive(ctx, crops)) };
            if (best >= 0) parts.Add(s.Get("hint.best", "good", Cap(s.Get(market.Goods[best].NameKey))));
            if (dearer.Count > 0) parts.Add(s.Get("hint.dearer", "seeds", AtMostFive(ctx, dearer)));
            if (seasonId == "winter" && SeedKeeping(sim)) parts.Add(s.Get("hint.seedKeeping"));
            return string.Join(" ", parts);
        }

        /// <summary>The seed-keeping hint applies: wheat or lentils in store and the household eating from it (§3.5).</summary>
        public static bool SeedKeeping(Simulation sim)
        {
            if (!sim.State.Farm.Founder.EatFromStore) return false;
            MarketDefs m = sim.Config.Game.Market;
            foreach (string g in new[] { "wheat", "lentils" })
            {
                int i = m.IndexOf(g);
                if (i >= 0 && sim.State.Market.InStore(i) > 0) return true;
            }
            return false;
        }

        private static int SeasonIndex(string id)
        {
            switch (id)
            {
                case "spring": return 0;
                case "summer": return 1;
                case "monsoon": return 2;
                case "winter": return 3;
                default: throw new ArgumentException("unknown season '" + id + "'");
            }
        }

        private static string Cap(string word) { return word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word.Substring(1); }

        /// <summary>"a", "a and b", "a, b and c".</summary>
        /// <summary>Up to five names, then "and N more" (spec 020 §3.7).</summary>
        private static string AtMostFive(ViewContext ctx, List<string> items)
        {
            if (items.Count <= 6) return And(ctx, items); // "and 1 more" is as long as its name
            return ctx.Strings.Get("hint.sowMore", "crops", string.Join(", ", items.GetRange(0, 5)), "n", (items.Count - 5).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        private static string And(ViewContext ctx, List<string> items)
        {
            if (items.Count == 0) return "";
            if (items.Count == 1) return items[0];
            return string.Join(", ", items.GetRange(0, items.Count - 1)) + " " + ctx.Strings.Get("list.and") + " " + items[items.Count - 1];
        }
    }

    /// <summary>"Becoming a Hamlet" (spec 009 §3.6, §7, AC-9): this season's acres and their Care, the hut, the profitable seasons.</summary>
    public static class ProgressSheet
    {
        /// <summary>"Becoming a Village", or once the last era is reached "Your Village".</summary>
        public static string Title(ViewContext ctx)
        {
            var eras = ctx.Sim.Config.Game.Onboarding.Eras;
            int e = ctx.Sim.State.Era.Current;
            return Last(ctx) ? ctx.Strings.Get("progress.reached." + eras[e].Id) : ctx.Strings.Get("progress.title." + eras[e + 1].Id);
        }

        /// <summary>No era follows this one: the page shows what it opened, not what the next needs.</summary>
        public static bool Last(ViewContext ctx)
        {
            var eras = ctx.Sim.Config.Game.Onboarding.Eras;
            int e = ctx.Sim.State.Era.Current;
            return e + 1 >= eras.Count || eras[e + 1].DeveloperOnly;
        }

        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            OnboardingDefs d = sim.Config.Game.Onboarding;
            EraState e = sim.State.Era;
            bool city = d.Eras[Math.Min(e.Current + 1, d.Eras.Count - 1)].CityGate;
            var vm = new SheetVm { Icon = city ? "place_council_hall" : "hut", Title = Title(ctx) };
            if (e.Current + 1 >= d.Eras.Count || d.Eras[e.Current + 1].DeveloperOnly) // an era with no gate yet is not a goal (the Town until US-104)
            {
                vm.Subtitle = s.Get("progress.done." + d.Eras[e.Current].Id);
                Rewards(ctx, vm, e.Current);
                return vm;
            }
            EraDef next = d.Eras[e.Current + 1];
            vm.Subtitle = s.Get("progress.subtitle." + next.Id);
            long period = sim.Period;
            if (next.AcresHarvestedInSeason > 0)
            {
                vm.Lines.Add(new LineVm(s.Get("progress.acres"), s.Get("progress.acresValue", "n", ctx.Fmt.Integer(EraRules.Acres(sim, period)),
                    "need", ctx.Fmt.Integer(next.AcresHarvestedInSeason)), "era", 1));
                if (EraRules.Acres(sim, period) > 0)
                    vm.Lines.Add(new LineVm(s.Get("progress.care"), s.Get("progress.careValue", "pct", Percent(ctx, EraRules.MeanCare(sim, period)),
                        "need", Percent(ctx, next.MeanCareAtLeast)), "era", 2));
            }
            if (next.HandHutsAtLeast > 0) vm.Lines.Add(new LineVm(s.Get("progress.hut"), HutText(ctx), "era", 3));
            if (next.ProfitableSeasonsAtLeast > 0) vm.Lines.Add(new LineVm(s.Get("progress.profit"), ProfitText(ctx), "era", 4));
            if (next.HouseholdsAtLeast > 0)
                vm.Lines.Add(new LineVm(s.Get("progress.households"), s.Get("progress.acresValue", "n", ctx.Fmt.Integer(EraRules.Households(sim)),
                    "need", ctx.Fmt.Integer(next.HouseholdsAtLeast)), "era", 5) { Icon = "population" });
            if (next.BusinessSeasonsAtLeast > 0) vm.Lines.Add(BusinessLine(ctx, next));
            if (next.School) vm.Lines.Add(new LineVm(s.Get("progress.school"), SchoolText(ctx), "era", 7) { Icon = "school" });
            if (next.TownshipGate && Sim.Core.Town.TownshipRules.On(sim)) TownshipGoals(ctx, vm);
            if (next.TownGate && Sim.Core.Town.TownGateRules.On(sim)) TownGoals(ctx, vm);
            if (next.CityGate && Sim.Core.Town.CityGateRules.On(sim)) CityGoals(ctx, vm);
            Rewards(ctx, vm, e.Current + 1);
            return vm;
        }

        /// <summary>
        /// The Township's five goals (spec 023 §3.4): what you have and what is needed, a green Done once a goal is met for good, and the usual
        /// order. Each row's *Why?* names its next step (<c>era</c> ids 8 to 12).
        /// </summary>
        private static void TownshipGoals(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Sim.Core.Definitions.GateDef g = Sim.Core.Town.TownshipRules.Def(sim);
            Sim.Core.Town.ClinicState clinic = Sim.Core.Town.ClinicRules.State(sim);
            LineVm Goal(int bit, string key, string value, int why, string icon)
            {
                var line = new LineVm(s.Get(key), value, "era", why) { Icon = icon };
                if (Sim.Core.Town.TownshipRules.IsMet(sim, bit)) line.Badge = s.Get("progress.doneTag");
                return line;
            }
            string n(int have, int need) { return s.Get("progress.acresValue", "n", ctx.Fmt.Integer(have), "need", ctx.Fmt.Integer(need)); }
            vm.Lines.Add(Goal(Sim.Core.Town.TownshipGoal.Households, "progress.householdsYours", n(Sim.Core.Town.TownshipRules.Households(sim), g.Households), 8, "population"));
            string clinicText = clinic.Doctor == Sim.Core.Town.DoctorStatus.InPost && Sim.Core.Town.ClinicRules.Doctor(sim) != null
                ? s.Get("progress.clinicDoctor", "name", TownWords.Name(ctx, Sim.Core.Town.ClinicRules.Doctor(sim)))
                : clinic.Status == Sim.Core.Town.ClinicStatus.Building ? s.Get("progress.hutBuilding", "time", ctx.Fmt.Duration(Math.Max(0, clinic.ReadyAt - ctx.Now)))
                : clinic.Status == Sim.Core.Town.ClinicStatus.Open ? s.Get("progress.clinicNoDoctor") : s.Get("progress.hutNone");
            vm.Lines.Add(Goal(Sim.Core.Town.TownshipGoal.Clinic, "progress.clinic", clinicText, 9, "clinic"));
            Sim.Core.Town.RoadState road = Sim.Core.Town.RoadRules.State(sim);
            string roadText = road.Status == Sim.Core.Town.RoadStatus.Built ? s.Get("road.linkBuilt") : road.Status == Sim.Core.Town.RoadStatus.Building
                ? s.Get("progress.hutBuilding", "time", ctx.Fmt.Duration(Math.Max(0, road.ReadyAt - ctx.Now))) : s.Get("progress.hutNone");
            vm.Lines.Add(Goal(Sim.Core.Town.TownshipGoal.Road, "progress.road", roadText, 10, "place_council_hall"));
            vm.Lines.Add(Goal(Sim.Core.Town.TownshipGoal.Businesses, "progress.businesses", n(Sim.Core.Town.TownshipRules.Businesses(sim), g.Businesses), 11, "business"));
            vm.Lines.Add(Goal(Sim.Core.Town.TownshipGoal.Literacy, "progress.literacy", s.Get("progress.literacyValue", "n", ctx.Fmt.Integer(Sim.Core.Town.TownshipRules.Literacy(sim)), "need", ctx.Fmt.Integer(Sim.Core.Town.TownshipRules.LiteracyNeed(sim))), 12, "school"));
            vm.Lines.Add(new LineVm(s.Get("progress.townshipOrder"), null));
        }

        /// <summary>
        /// The Town's four goals (spec 036 §3.8, ADR 0264): residents, the secondary school, <i>Jobs in town</i> and a budget in surplus two closes in a row,
        /// each with a green Done once met for good (<c>era</c> ids 13 to 16).
        /// </summary>
        private static void TownGoals(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Sim.Core.Definitions.TownGateDef g = Sim.Core.Town.TownGateRules.Def(sim);
            LineVm Goal(int bit, string key, string value, int why, string icon)
            {
                var line = new LineVm(s.Get(key), value, "era", why) { Icon = icon };
                if (Sim.Core.Town.TownGateRules.IsMet(sim, bit)) line.Badge = s.Get("progress.doneTag");
                return line;
            }
            string n(int have, int need) { return s.Get("progress.acresValue", "n", ctx.Fmt.Integer(have), "need", ctx.Fmt.Integer(need)); }
            vm.Lines.Add(Goal(Sim.Core.Town.TownGateRules.Population, "progress.townPeople", n(Sim.Core.Town.TownGateRules.Residents(sim), g.Population), 13, "population"));
            Sim.Core.Town.DistrictBuildStatus st = Sim.Core.Town.SecondarySchoolRules.Status(sim);
            string school = st == Sim.Core.Town.DistrictBuildStatus.Open
                ? (Sim.Core.Town.SecondarySchoolRules.Teachers(sim) >= 1 ? s.Plural("progress.secondaryOpen", Sim.Core.Town.SecondarySchoolRules.Teachers(sim)) : s.Get("progress.secondaryNoTeacher"))
                : st == Sim.Core.Town.DistrictBuildStatus.Building ? s.Get("progress.hutBuilding", "time", ctx.Fmt.Duration(Math.Max(0, Sim.Core.Town.SecondarySchoolRules.State(sim).ReadyAt - ctx.Now)))
                : s.Get("progress.hutNone");
            vm.Lines.Add(Goal(Sim.Core.Town.TownGateRules.School, "progress.secondary", school, 14, "school"));
            string jobsText = s.Get(Sim.Core.Town.TownGateRules.IsMet(sim, Sim.Core.Town.TownGateRules.Population) ? "progress.jobsValue" : "progress.jobsWait", // counted only once the town has its people (ADR 0265)
                "n", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.JobsNow(sim)), "need", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.JobsNeed(sim)), "people", ctx.Fmt.Integer(g.Population));
            vm.Lines.Add(Goal(Sim.Core.Town.TownGateRules.Jobs, "town.jobs", jobsText, 15, "business"));
            vm.Lines.Add(Goal(Sim.Core.Town.TownGateRules.Surplus, "progress.surplus", s.Get("progress.surplusValue", "n", ctx.Fmt.Integer(System.Math.Min(Sim.Core.Town.TownGateRules.State(sim).SurplusRun, g.SurplusCloses)), "need", ctx.Fmt.Integer(g.SurplusCloses)), 16, "coin"));
            vm.Lines.Add(new LineVm(s.Get("progress.townOrder"), null));
        }

        /// <summary>The City's four goals (spec 049 §3.6, Preview 82): what the town has, a green Done once met for good, else a button to where you act on it (<c>era</c> ids 17 to 20).</summary>
        private static void CityGoals(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Sim.Core.Definitions.TownDefs d = sim.Config.Game.Town;
            void Goal(int bit, string key, string value, int why, string icon, SheetRequest see)
            {
                var line = new LineVm(s.Get(key), value, "era", why) { Icon = icon };
                if (Sim.Core.Town.CityGateRules.IsMet(sim, bit)) line.Badge = s.Get("progress.doneTag");
                else line.Action = new ActionVm("see" + bit, s.Get("action.see"), null, ActionKind.Secondary, true, null, null, see);
                vm.Lines.Add(line);
            }
            string Built(Sim.Core.Town.DistrictBuildState b, string work)
            {
                return b.Status == Sim.Core.Town.DistrictBuildStatus.Building ? s.Get("progress.hutBuilding", "time", ctx.Fmt.Duration(Math.Max(0, b.ReadyAt - ctx.Now)))
                    : b.Status == Sim.Core.Town.DistrictBuildStatus.None ? s.Get("progress.cityShare", "amount", ctx.Fmt.Coins(Sim.Core.Town.TreasuryRules.WorkCost(sim, work)))
                    : s.Get(work == d.SolarPark.Work && !Sim.Core.Town.SolarRules.Working(sim) ? "progress.cityStopped" : "progress.schoolOpen");
            }
            Goal(Sim.Core.Town.CityGateRules.Population, "progress.townPeople", s.Get("progress.cityPeople", "n", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.Residents(sim)), "need", ctx.Fmt.Integer(d.CityPopulation),
                "old", ctx.Fmt.Integer(Sim.Core.Town.CohortRules.People(sim))), 17, "population", new SheetRequest("Town", 0));
            Goal(Sim.Core.Town.CityGateRules.College, "college.title", Built(sim.State.Township.College, d.College.Work), 18, "village_college", new SheetRequest("Tile", d.College.Tile));
            Goal(Sim.Core.Town.CityGateRules.Hospital, "hospital.title", Built(sim.State.Township.Hospital, d.Hospital.Work), 19, "village_hospital", new SheetRequest("Tile", d.Hospital.Tile));
            Goal(Sim.Core.Town.CityGateRules.Solar, "build.kind.solar_park", Built(sim.State.Township.Solar, d.SolarPark.Work), 20, "village_solar_e", new SheetRequest("Tile", d.SolarPark.Tile));
            vm.Lines.Add(new LineVm(s.Get("progress.cityOrder", "need", ctx.Fmt.Integer(d.CityPopulation)), null));
        }

        private static LineVm BusinessLine(ViewContext ctx, EraDef next)
        {
            Business b = EraRules.Business(ctx.Sim);
            string n = ctx.Strings.Get("progress.acresValue", "n", ctx.Fmt.Integer(EraRules.BusinessSeasons(ctx.Sim)), "need", ctx.Fmt.Integer(next.BusinessSeasonsAtLeast));
            if (b == null) return new LineVm(ctx.Strings.Get("progress.business"), n, "era", 6) { Icon = "business" };
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            return new LineVm(ctx.Strings.Get("progress.business"), ctx.Strings.Get("progress.businessValue", "n", n, "name", BusinessWords.Name(ctx, t)), "era", 6) { Icon = t.Id };
        }

        private static string SchoolText(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (!SchoolRules.On(sim)) return ctx.Strings.Get("progress.hutNone");
            SchoolState sc = sim.State.Citizens.School;
            switch (sc.Status)
            {
                case SchoolStatus.Open: return ctx.Strings.Get("progress.schoolOpen");
                case SchoolStatus.Building: return ctx.Strings.Get("progress.hutBuilding", "time", ctx.Fmt.Duration(Math.Max(0, sc.ReadyAt - ctx.Now)));
                default: return ctx.Strings.Get("progress.hutNone");
            }
        }

        /// <summary>
        /// What an era brings (spec 012 §3.13, spec 018 §3.6), read from the content: cattle with the Hamlet (once there, the way to the
        /// cattle yard); the businesses, the shops, water, machines and lenders' larger loans that come with it.
        /// </summary>
        private static void Rewards(ViewContext ctx, SheetVm vm, int era)
        {
            Simulation sim = ctx.Sim;
            GameDefs g = sim.Config.Game;
            var s = ctx.Strings;
            bool open = sim.State.Era.Current >= era;
            var lines = new List<LineVm>();
            if (g.Livestock != null && g.Livestock.UnlockEra == era)
            {
                var cattle = new LineVm(s.Get("progress.cattle"), null) { Icon = "animal_buffalo" };
                if (open) cattle.Action = ActionVm.Open("shed", s.Get("progress.toYard"), new SheetRequest("Tile", g.Livestock.Livestock.ShedTile));
                lines.Add(cattle);
            }
            var trades = new List<string>();
            var shops = new List<string>();
            string tradeIcon = null, shopIcon = null;
            if (g.Businesses != null)
                foreach (BusinessTypeDef t in g.Businesses.Types)
                {
                    if (t.Era != era) continue;
                    (t.IsShop ? shops : trades).Add(s.Get("unlock." + t.Id));
                    if (t.IsShop) shopIcon = shopIcon ?? t.Id; else tradeIcon = tradeIcon ?? t.Id;
                }
            Add(lines, ctx, "progress.open.trades", trades, tradeIcon);
            Add(lines, ctx, "progress.open.shops", shops, shopIcon);
            var water = new List<string>();
            IrrigationDef w = g.Irrigation;
            if (w != null)
            {
                if (w.Pump != null && w.Pump.UnlockEra == era) water.Add(s.Get("unlock.pump"));
                if (w.Canal != null && w.Canal.UnlockEra == era) water.Add(s.Get("unlock.canal"));
                if (w.Drip != null && w.Drip.UnlockEra == era) water.Add(s.Get("unlock.drip"));
                if (w.Borewell != null && w.Borewell.UnlockEra == era) water.Add(s.Get("unlock.borewell"));
            }
            Add(lines, ctx, "progress.open.water", water, "drip");
            var machines = new List<string>();
            string machineIcon = null;
            if (g.Equipment != null)
                foreach (MachineDef m in g.Equipment.Machines)
                    if (m.UnlockEra == era && era > 0) { machines.Add(s.Get("unlock." + m.Id)); machineIcon = machineIcon ?? EquipmentSheet.Icon(m); }
            Add(lines, ctx, "progress.open.machines", machines, machineIcon);
            if (g.Population?.HouseUnlockEra != null && era > 0 && g.Onboarding.Eras[era].Id == g.Population.HouseUnlockEra) One(lines, ctx, "progress.open.houses", "family_house");
            if (g.School != null && g.School.UnlockEra == era && era > 0) One(lines, ctx, "progress.open.school", "school");
            if (g.Orchard != null && g.Orchard.UnlockEra == era && era > 0) One(lines, ctx, "progress.open.orchards", "mango");
            if (g.Godown != null && g.Godown.UnlockEra == era && era > 0) One(lines, ctx, "progress.open.godown", "granary");
            if (g.Treasury != null && g.Treasury.Era == era)
            {
                One(lines, ctx, "progress.open.treasury", "place_council_hall"); // spec 021 §3.1
                One(lines, ctx, "progress.open.taxes", "coin"); // spec 022
                if (g.Township != null && g.Township.Cohort.Households > 0) lines.Add(new LineVm(s.Get("progress.open.cohort", "n", ctx.Fmt.Integer(g.Township.Cohort.Households), "people", ctx.Fmt.Integer(g.Township.Cohort.Households * g.Township.Cohort.PeoplePerHousehold)), null) { Icon = "population" }); // spec 023 §3.5
            }
            if (g.Treasury != null && g.Treasury.Era == era && Sim.Core.Town.TownLifeRules.Def(sim)?.Festival != null)
            {
                One(lines, ctx, "progress.open.festivals", "community_hall");
                One(lines, ctx, "progress.open.works", "place_council_hall");
                One(lines, ctx, "progress.open.townLife", "menu");
                One(lines, ctx, "progress.open.insurance", "coin");
                One(lines, ctx, "progress.open.growth", "business");
                One(lines, ctx, "progress.open.builders", "deed");
            } // spec 026 §3.1
            if (g.Treasury?.Borrowing != null && g.Treasury.Borrowing.Era == era) One(lines, ctx, "progress.open.borrowing", "coin"); // spec 040
            if (g.Treasury?.Taxes != null && g.Treasury.Taxes.MarketEra == era) One(lines, ctx, "progress.open.marketFee", "veg_stall");
            if (g.Town != null && era > 0 && g.Onboarding.Eras[era].Id == "town") { One(lines, ctx, "progress.open.townLand", "place_council_hall"); One(lines, ctx, "progress.open.townVote", "place_council_hall"); } // spec 036: the estate, land uses, flats and the ring; the first poll and the title
            if (g.Town != null && g.Onboarding.Eras[era].CityGate) lines.Add(new LineVm(s.Get("progress.open.cityGrows", "n", ctx.Fmt.Integer(g.Town.Growth.Limit)), null) { Icon = "population" }); // spec 049 §3.7: nothing else opens until the City's businesses are built
            if (g.Credit != null && g.Onboarding != null)
                foreach (LenderDef l in g.Credit.Lenders)
                    if (l.EraCaps.TryGetValue(g.Onboarding.Eras[era].Id, out long cap) && era > 0)
                        lines.Add(new LineVm(s.Get("progress.open.loan", "lender", s.Get(l.NameKey).ToLowerInvariant(), "cap", ctx.Fmt.Coins(cap)), null) { Icon = "coin" });
            if (lines.Count == 0) return;
            vm.Lines.Add(LineVm.Header(s.Get(open ? "progress.unlocked" : "progress.rewards." + g.Onboarding.Eras[era].Id)));
            vm.Lines.AddRange(lines);
        }

        private static void One(List<LineVm> lines, ViewContext ctx, string key, string icon) { lines.Add(new LineVm(ctx.Strings.Get(key), null) { Icon = icon }); }

        private static void Add(List<LineVm> lines, ViewContext ctx, string key, List<string> names, string icon)
        {
            if (names.Count == 0) return;
            string text = ctx.Strings.Get(key, "names", And(ctx, names));
            lines.Add(new LineVm(char.ToUpperInvariant(text[0]) + text.Substring(1), null) { Icon = icon });
        }

        /// <summary>"a, b and c".</summary>
        internal static string And(ViewContext ctx, List<string> items)
        {
            if (items.Count == 1) return items[0];
            return string.Join(", ", items.GetRange(0, items.Count - 1)) + " " + ctx.Strings.Get("list.and") + " " + items[items.Count - 1];
        }

        internal static string Percent(ViewContext ctx, Fixed f) { return ctx.Fmt.Integer(f.MulRatio(100, 1).RoundToLong()) + "%"; }

        private static string HutText(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (EraRules.Huts(sim) > 0) return ctx.Strings.Get("progress.hutDone");
            var cs = sim.State.People?.Constructions;
            if (cs != null && cs.Count > 0)
                return ctx.Strings.Get("progress.hutBuilding", "time", ctx.Fmt.Duration(Math.Max(0, cs[0].ReadyAt - ctx.Now)));
            return ctx.Strings.Get("progress.hutNone");
        }

        private static string ProfitText(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            foreach (Sim.Core.Finance.SeasonReport r in sim.State.Finance.Reports)
                if (r.FarmProfit > 0) return ctx.Strings.Get("progress.profitYes", "season", ReportSheet.PeriodName(ctx, r.Period), "profit", ctx.Fmt.Coins(r.FarmProfit));
            return ctx.Strings.Get("progress.profitNo");
        }
    }

    public static partial class WhyView
    {
        /// <summary>The Town's goals (<c>era</c> 13 to 16): what each counts, with today's numbers, and the next step.</summary>
        private static WhyVm TownGoalWhy(ViewContext ctx, int id)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.Definitions.TownGateDef g = Sim.Core.Town.TownGateRules.Def(sim);
            if (id == 15) // the Town sheet's jobs Why?, against the gate's number (spec 036 §3.7)
            {
                WhyVm jobs = JobsWhy(ctx, 0);
                jobs.Value = ctx.Strings.Get("why.town.jobs.value", "jobs", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.JobsNow(sim)), "need", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.JobsNeed(sim)));
                if (!Sim.Core.Town.TownGateRules.IsMet(sim, Sim.Core.Town.TownGateRules.Population))
                    Text(jobs, ctx, "why.town.jobs.wait", "people", ctx.Fmt.Integer(g.Population));
                jobs.Footnote = ctx.Strings.Get("why.town.jobs.next", "need", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.JobsNeed(sim)));
                return jobs;
            }
            string key = id == 13 ? "people" : id == 14 ? "secondary" : "surplus";
            WhyVm vm = New(ctx, "why.town." + key + ".title", null);
            Text(vm, ctx, "why.town." + key + ".text", "need", ctx.Fmt.Integer(g.Population), "closes", ctx.Fmt.Integer(g.SurplusCloses));
            if (id == 13)
                Row(vm, ctx, "why.town.people.row", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.Residents(sim)), "old", ctx.Fmt.Integer(Sim.Core.Town.CohortRules.People(sim)));
            if (id == 16)
            {
                var reports = Sim.Core.Town.TreasuryRules.State(sim).Reports;
                if (reports.Count > 0)
                {
                    Sim.Core.Town.TreasuryReport r = reports[reports.Count - 1];
                    long income = Sim.Core.Town.TownDebtRules.Regular(r), needs = Sim.Core.Town.TownDebtRules.Needs(r);
                    Text(vm, ctx, "why.town.surplus.last", "income", ctx.Fmt.Coins(income), "needs", ctx.Fmt.Coins(needs), "debt", ctx.Fmt.Coins(r.DebtService),
                        "result", ctx.Strings.Get(Sim.Core.Town.TownDebtRules.IsSurplus(r) ? "why.town.surplus.yes" : "why.town.surplus.no", "gap", ctx.Fmt.Coins(Math.Abs(income - needs - r.DebtService))));
                }
            }
            Text(vm, ctx, "why.town." + key + ".next");
            return vm;
        }

        /// <summary>The City's goals (<c>era</c> 17 to 20): what each asks, with today's numbers, and the next step.</summary>
        private static WhyVm CityGoalWhy(ViewContext ctx, int id)
        {
            Simulation sim = ctx.Sim;
            string key = id == 17 ? "people" : id == 18 ? "college" : id == 19 ? "hospital" : "solar";
            WhyVm vm = New(ctx, "why.city." + key + ".title", null);
            Text(vm, ctx, "why.city." + key + ".text", "need", ctx.Fmt.Integer(Sim.Core.Town.CityGateRules.Need(sim)));
            if (id == 17) Row(vm, ctx, "why.town.people.row", ctx.Fmt.Integer(Sim.Core.Town.TownGateRules.Residents(sim)), "old", ctx.Fmt.Integer(Sim.Core.Town.CohortRules.People(sim)));
            if (!Sim.Core.Town.CityGateRules.IsMet(sim, Sim.Core.Town.CityGateRules.Goals[id - 17])) Text(vm, ctx, "why.city." + key + ".next");
            return vm;
        }

        /// <summary>A row of the progress sheet: 1 acres, 2 Care, 3 the hut, 4 the profitable season; the Village's 5 households, 6 a business, 7 the school.</summary>
        private static WhyVm EraWhy(ViewContext ctx, long id)
        {
            if (id >= 17) return CityGoalWhy(ctx, (int)id);
            if (id >= 13) return TownGoalWhy(ctx, (int)id);
            if (id >= 8) // the Township's goals (spec 023 §3.4)
            {
                string key = id == 8 ? "households" : id == 9 ? "clinic" : id == 10 ? "road" : id == 11 ? "businesses" : "literacy";
                WhyVm t = New(ctx, "why.township." + key + ".title", null);
                Text(t, ctx, "why.township." + key + ".text");
                Text(t, ctx, "why.township." + key + ".next");
                Text(t, ctx, "why.township.lesson");
                return t;
            }
            if (id >= 5)
            {
                WhyVm v = New(ctx, "why.village.title", null);
                Text(v, ctx, id == 5 ? "why.village.households" : id == 6 ? "why.village.business" : "why.village.school");
                Text(v, ctx, "why.village.lesson");
                return v;
            }
            WhyVm vm = New(ctx, "why.era.title", null);
            Text(vm, ctx, id == 1 ? "why.era.acres" : id == 2 ? "why.era.care" : id == 3 ? "why.era.hut" : "why.era.profit");
            Text(vm, ctx, "why.era.lesson");
            return vm;
        }
    }
}
