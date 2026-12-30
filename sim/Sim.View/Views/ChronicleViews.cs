using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.History;
using Sim.Core.Maths;

namespace Sim.View.Views
{
    /// <summary>The Chronicle's words (spec 029 §3.1): a line's sentence from its string template, its date and its icon.</summary>
    public static class ChronicleWords
    {
        public static string Date(ViewContext ctx, long at)
        {
            long period = at / ctx.Sim.Clock.SecondsPerSeason;
            return ctx.Strings.Get("report.period", "season", FieldSheets.SeasonName(ctx, period), "year", ctx.Fmt.Integer(period / 4 + 1));
        }

        public static string Year(ViewContext ctx, long at)
        {
            return ctx.Strings.Get("chronicle.year", "n", ctx.Fmt.Integer(at / ctx.Sim.Clock.SecondsPerSeason / 4 + 1));
        }

        private static string Biz(ViewContext ctx, string typeId) { return ctx.Strings.Get("business." + typeId).ToLowerInvariant(); }

        private static string Id(ChronicleKind k) { return ChronicleDefs.KindIds[(int)k]; }

        /// <summary>The line's sentence, made from the string table each time it is shown (so wording and language can change without touching a save).</summary>
        public static string Line(ViewContext ctx, ChronicleEntry e)
        {
            var s = ctx.Strings;
            string key = "chronicle." + Id(e.Kind);
            switch (e.Kind)
            {
                case ChronicleKind.Founding: return s.Get(key, "n", ctx.Fmt.Integer(e.A));
                case ChronicleKind.Hamlet:
                case ChronicleKind.Village:
                case ChronicleKind.Township:
                case ChronicleKind.Town:
                case ChronicleKind.City: return s.Get(key, "n", ctx.Fmt.Integer(e.A));
                case ChronicleKind.FamilyGraduate:
                {
                    Sim.Core.People.Citizen g = ctx.Sim.State.Citizens?.Citizen(e.B);
                    return g == null ? s.Get("chronicle.familyGraduateGone") : s.Get(key, "relation", FamilyCard.Relation(ctx, g), "name", TownWords.First(ctx, g), "subject", CollegeSheet.Trade(ctx, (Sim.Core.Town.ScholarSubject)e.A).ToLowerInvariant());
                }
                case ChronicleKind.FirstSettler:
                case ChronicleKind.FirstChild:
                case ChronicleKind.FirstLiterateChild:
                case ChronicleKind.FirstAdultReader:
                    return s.Get(key, "name", TownWords.Name(ctx, e.B, Sim.Core.People.PersonName.Unpack(e.A)));
                case ChronicleKind.FirstFestival:
                    return s.Get(key, "festival", s.Get("festival." + Sim.Core.Town.FestivalRules.Def(ctx.Sim).Kinds[(int)e.A].Id).ToLowerInvariant());
                case ChronicleKind.FirstOrchard: return s.Get(key, "tree", s.Get("tree." + e.Id).ToLowerInvariant());
                case ChronicleKind.FirstProfit:
                case ChronicleKind.BusinessFounded:
                case ChronicleKind.BusinessClosed: return s.Get(key, "business", Biz(ctx, e.Id));
                case ChronicleKind.BusinessSold: return s.Get(key, "business", Biz(ctx, e.Id), "price", ctx.Fmt.Coins(e.A));
                case ChronicleKind.RecordHarvest: return s.Get(key, "crop", s.Get("crop." + e.Id).ToLowerInvariant(), "kg", ctx.Fmt.Kg(e.A));
                case ChronicleKind.FireSurvived: return s.Get(key, "cost", ctx.Fmt.Coins(e.A));
                case ChronicleKind.EpidemicSurvived: return s.Get(key, "n", ctx.Fmt.Integer(e.A));
                case ChronicleKind.LoanCleared: return s.Get(key, "amount", ctx.Fmt.Coins(e.A), "lender", s.Get("lender." + e.Id));
                case ChronicleKind.PetitionKept: return s.Get(key, "topic", s.Get("chronicle.topic." + e.B));
                case ChronicleKind.Story: return StoryWords.Line(ctx, e.A, e.B, e.Id);
                case ChronicleKind.HomeBuilt: return s.Get(key, "home", s.Get("home.short." + (int)e.A));
                case ChronicleKind.PollHeld:
                {
                    if (e.B == Sim.Core.History.ChronicleRules.MotionResult) return s.Get(key + ".motion", "rival", System.Linq.Enumerable.First(ctx.Sim.Config.Game.Elections.Rivals, x => x.Id == e.Id).Name);
                    if (e.B == Sim.Core.History.ChronicleRules.KeptResult) return s.Get(key + ".kept", "share", ctx.Fmt.Integer(e.A), "rival", System.Linq.Enumerable.First(ctx.Sim.Config.Game.Elections.Rivals, x => x.Id == e.Id).Name);
                    var res = (Sim.Core.Town.PollResult)e.B;
                    int ri = e.Id == "" ? -1 : System.Linq.Enumerable.ToList(ctx.Sim.Config.Game.Elections.Rivals).FindIndex(x => x.Id == e.Id); // a rival's chair: lost to them or won back from them (US-310)
                    if (ri < 0) return s.Get(key + "." + res, "share", ctx.Fmt.Integer(e.A));
                    Sim.Core.Definitions.RivalChairDef rv = ctx.Sim.Config.Game.Elections.Rivals[ri];
                    return res == Sim.Core.Town.PollResult.Lost ? s.Get(key + ".lostRival", "share", ctx.Fmt.Integer(e.A), "rival", rv.Name, "style", RivalSheet.Style(ctx, rv))
                        : s.Get(key + ".back", "share", ctx.Fmt.Integer(e.A), "rival", rv.Name, "mood", s.Get("election.mood." + (res == Sim.Core.Town.PollResult.Hostile ? "hostile" : res == Sim.Core.Town.PollResult.Neutral ? "neutral" : "supportive")).ToLowerInvariant());
                }
                case ChronicleKind.TenderWon:
                    return s.Get(key, "work", TenderSheet.WorkName(ctx, e.Id).ToLowerInvariant(), "pct", ctx.Fmt.Integer(e.A), "price", ctx.Fmt.Coins(e.B));
                case ChronicleKind.FounderWedding:
                case ChronicleKind.FamilyBirth:
                case ChronicleKind.FamilyWedding:
                {
                    Sim.Core.People.Citizen c = ctx.Sim.State.Citizens?.Citizen(e.B);
                    string name = c != null ? TownWords.First(ctx, c) : e.Kind == ChronicleKind.FamilyBirth ? PeopleWords.First(ctx, Sim.Core.People.PersonName.Unpack(e.A)) : ""; // your own family, by first names
                    if (e.Kind == ChronicleKind.FamilyBirth)
                        return c == null ? s.Get("chronicle.familyBirthGone", "name", name) : s.Get(key, "relation", FamilyCard.Relation(ctx, c), "name", name);
                    if (e.Kind == ChronicleKind.FounderWedding) return s.Get(key, "name", name, "village", FamilyCard.VillageName(ctx, (int)e.A));
                    return FamilyCard.WeddingNews(ctx, e.B, (int)e.A, c?.Name ?? new Sim.Core.People.PersonName(0));
                }
                case ChronicleKind.FirstContract: return s.Get(key, "good", s.Get("good." + e.Id).ToLowerInvariant(), "city", ExportSheets.City(ctx, ctx.Sim.Config.Game.Market.IndexOf(e.Id)));
                case ChronicleKind.FullTrust: return s.Get(key, "city", s.Get("city." + e.Id));
                case ChronicleKind.Title: return s.Get(key, "title", s.Get("title.a." + e.Id));
                default: return s.Get(key);
            }
        }

        /// <summary>Whether a line carries numbers worth a ? (the rest are plain facts).</summary>
        public static bool HasWhy(ChronicleEntry e)
        {
            switch (e.Kind)
            {
                case ChronicleKind.Founding:
                case ChronicleKind.Hamlet:
                case ChronicleKind.Village:
                case ChronicleKind.Township:
                case ChronicleKind.Town:
                case ChronicleKind.City:
                case ChronicleKind.RecordHarvest:
                case ChronicleKind.BusinessSold:
                case ChronicleKind.FireSurvived:
                case ChronicleKind.EpidemicSurvived:
                case ChronicleKind.LoanCleared:
                case ChronicleKind.Story: return true;
                default: return false;
            }
        }
    }

    /// <summary>The words of a citizen's story (spec 029 §3.6): a step's sentence from its code, for the Chronicle's line, the toast and the Why?.</summary>
    public static class StoryWords
    {
        public static StoryArc ArcOf(long code) { return (StoryArc)(code / 1_000_000); }
        public static int StepOf(long code) { return (int)(code / 100_000 % 10); }
        public static int NOf(long code) { return (int)(code % 100_000); }

        public static string Name(ViewContext ctx, long citizen)
        {
            Sim.Core.People.Citizen c = ctx.Sim.State.Citizens?.Citizen(citizen);
            return c == null ? ctx.Strings.Get("story.someone") : TownWords.Name(ctx, c);
        }

        /// <summary>"{name} has put aside enough for a stall of their own.", and so on, for the arc, step and numbers a Story line keeps.</summary>
        public static string Line(ViewContext ctx, long citizen, long code, string kind)
        {
            var s = ctx.Strings;
            StoryArc arc = ArcOf(code);
            int step = StepOf(code), n = NOf(code);
            string key = "story." + arc.ToString().ToLowerInvariant() + "." + step;
            string name = Name(ctx, citizen);
            switch (arc)
            {
                case StoryArc.Stall:
                    if (step == 3) key += n > 0 ? ".open" : ".closed";
                    return s.Get(key, "name", name, "stall", s.Get("story.stall.kind." + kind));
                case StoryArc.LongLife:
                    return step == 4 ? s.Get(key, "name", name, "age", ctx.Fmt.Integer(n / 1000), "n", ctx.Fmt.Integer(n % 1000)) : s.Get(key, "name", name, "age", ctx.Fmt.Integer(n));
                case StoryArc.Migrant:
                    Sim.Core.People.Citizen c = ctx.Sim.State.Citizens?.Citizen(citizen);
                    string family = c == null ? s.Get("away.aFamily") : TownWords.FamilyOf(ctx, c.Name);
                    return s.Get(key, "family", family, "familyMid", c != null && PeopleWords.Family(ctx, c.Name) == null ? family : PeopleWords.Mid(family));
                default: return s.Get(key, "name", name);
            }
        }
    }

    /// <summary>A story step's toast (spec 029 §7, Preview 19): the person's portrait, a small green line and one sentence; a tap opens the Chronicle.</summary>
    public sealed class StoryToastVm
    {
        public string Portrait { get; internal set; }
        public string Kicker { get; internal set; }
        public string Text { get; internal set; }
        public SheetRequest Opens { get; internal set; }

        public static StoryToastVm Build(ViewContext ctx, Sim.Core.Events.StoryStepped e)
        {
            Sim.Core.People.Citizen c = ctx.Sim.State.Citizens?.Citizen(e.CitizenId);
            long code = StoriesRules.Code((StoryArc)e.Arc, e.Step, e.N);
            bool leaving = e.Arc == (int)StoryArc.Stall && e.Step == 1;
            return new StoryToastVm
            {
                Portrait = c == null ? "scroll" : TownWords.Portrait(ctx, c), // gone by now (moved away and forgotten at the same close): the Chronicle's scroll, no guessed face
                Kicker = ctx.Strings.Get(leaving ? "story.toast.leaving" : "story.toast.kicker"),
                Text = StoryWords.Line(ctx, e.CitizenId, code, e.Kind),
                Opens = new SheetRequest(ChronicleSheet.Kind, 0),
            };
        }
    }

    /// <summary>Menu → Chronicle (spec 029 §7, Preview 19): the town's history newest first by game year, and the Almanacs.</summary>
    public static class ChronicleSheet
    {
        public const string Kind = "Chronicle", Almanacs = "almanacs", Why = "chronicle";

        /// <summary>The entry's picture: its kind's, except a home step, which shows that step (US-290: one hut icon for every step read as the same house).</summary>
        internal static string Icon(ViewContext ctx, ChronicleEntry e)
        {
            var steps = ctx.Sim.Config.Game.Home?.Steps;
            if (e.Kind == ChronicleKind.HomeBuilt && steps != null && e.A >= 0 && e.A < steps.Count) return HomeView.StepPicture(steps[(int)e.A]);
            return e.Kind == ChronicleKind.Title ? TitleSheet.Icon(e.Id) : ctx.Sim.Config.Game.Chronicle.Kinds[(int)e.Kind].Icon;
        }

        public static SheetVm Build(ViewContext ctx, string tab = null)
        {
            var s = ctx.Strings;
            bool alm = tab == Almanacs;
            var vm = new SheetVm { Icon = "scroll", Title = s.Get("chronicle.title"), Subtitle = s.Get("chronicle.subtitle"), Tab = alm ? "tab:almanacs" : "tab:timeline" };
            vm.Tabs = new List<ActionVm>
            {
                ActionVm.Open("tab:timeline", s.Get("chronicle.tabTimeline"), new SheetRequest(Kind, 0)),
                ActionVm.Open("tab:almanacs", s.Get("chronicle.tabAlmanacs"), new SheetRequest(Kind, 0, Almanacs)),
            };
            if (alm) AlmanacSheet.List(ctx, vm);
            else Timeline(ctx, vm);
            return vm;
        }

        private static void Timeline(ViewContext ctx, SheetVm vm)
        {
            ChronicleState c = ctx.Sim.State.Chronicle;
            string year = null;
            for (int i = c.Entries.Count - 1; i >= 0; i--)
            {
                ChronicleEntry e = c.Entries[i];
                string y = ChronicleWords.Year(ctx, e.At);
                if (y != year) { vm.Lines.Add(LineVm.Header(y)); year = y; }
                var line = new LineVm(ChronicleWords.Line(ctx, e), null, ChronicleWords.HasWhy(e) ? Why : null, i) { Icon = Icon(ctx, e), Note = ChronicleWords.Date(ctx, e.At) };
                vm.Lines.Add(line);
            }
            if (c.Entries.Count == 0) vm.Lines.Add(new LineVm(ctx.Strings.Get("chronicle.empty"), null));
        }

        private static void StoryWhy(ViewContext ctx, WhyVm vm, ChronicleEntry e)
        {
            var s = ctx.Strings;
            StoriesDefs d = ctx.Sim.Config.Game.Stories;
            StoryArc arc = StoryWords.ArcOf(e.B);
            int step = StoryWords.StepOf(e.B);
            vm.Title = s.Get("story.why.title");
            vm.Rows.Add(new WhyRowVm(StoryWords.Line(ctx, e.A, e.B, e.Id), null));
            string key = "story.why." + arc.ToString().ToLowerInvariant() + "." + step;
            switch (arc)
            {
                case StoryArc.Stall:
                    vm.Rows.Add(new WhyRowVm(s.Get(key, "seasons", ctx.Fmt.Integer(d.StallSeasons), "savings", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(ctx.Sim, d.StallSavings)), "chance", ctx.Fmt.Percent(d.StallChance), "after", ctx.Fmt.Integer(d.StallJudgedAfter)), null));
                    break;
                case StoryArc.Migrant:
                    vm.Rows.Add(new WhyRowVm(s.Get(key, "first", ctx.Fmt.Integer(d.MigrantFirst), "second", ctx.Fmt.Integer(d.MigrantSecond)), null));
                    break;
                case StoryArc.Reader:
                    vm.Rows.Add(new WhyRowVm(s.Get(key, "age", ctx.Fmt.Integer(d.ReaderAdultAge)), null));
                    break;
                default:
                    vm.Rows.Add(new WhyRowVm(s.Get(key, "from", ctx.Fmt.Integer(d.LifeDiedFrom)), null));
                    break;
            }
            vm.Rows.Add(new WhyRowVm(s.Get("story.why.rule"), null));
        }

        /// <summary>A line's Why?: the numbers behind it, in words (never a factor).</summary>
        internal static WhyVm WhyOf(ViewContext ctx, long index)
        {
            var s = ctx.Strings;
            ChronicleState c = ctx.Sim.State.Chronicle;
            ChronicleEntry e = index >= 0 && index < c.Entries.Count ? c.Entries[(int)index] : null;
            string id = e == null ? "founding" : ChronicleDefs.KindIds[(int)e.Kind];
            var vm = new WhyVm { Title = s.Get("chronicle.title." + id), Value = null, Kicker = e == null ? null : ChronicleWords.Date(ctx, e.At) };
            if (e == null) return vm;
            ChronicleDefs d = ctx.Sim.Config.Game.Chronicle;
            void Row(string key, string value) { vm.Rows.Add(new WhyRowVm(s.Get(key), value)); }
            switch (e.Kind)
            {
                case ChronicleKind.Founding: vm.Value = ctx.Fmt.Integer(e.A); Row("chronicle.why.founding", ctx.Fmt.Integer(e.A)); break;
                case ChronicleKind.Hamlet:
                case ChronicleKind.Village:
                case ChronicleKind.Township: vm.Value = ctx.Fmt.Integer(e.A); Row("chronicle.why.era", ctx.Fmt.Integer(e.A)); break;
                case ChronicleKind.Town: vm.Value = ctx.Fmt.Integer(e.A); Row("chronicle.why.town", ctx.Fmt.Integer(e.A)); break;
                case ChronicleKind.City: vm.Value = ctx.Fmt.Integer(e.A); Row("chronicle.why.city", ctx.Fmt.Integer(e.A)); break;
                case ChronicleKind.RecordHarvest:
                    vm.Value = ctx.Fmt.Kg(e.A);
                    Row("chronicle.why.recordNow", ctx.Fmt.Kg(e.A));
                    Row("chronicle.why.recordBest", ctx.Fmt.Kg(e.B));
                    vm.Rows.Add(new WhyRowVm(s.Get("chronicle.why.recordRule", "kg", ctx.Fmt.Kg(d.RecordMinGrams), "rise", ctx.Fmt.Percent(d.RecordRise)), null));
                    break;
                case ChronicleKind.BusinessSold: vm.Value = ctx.Fmt.Coins(e.A); Row("chronicle.why.sold", ctx.Fmt.Coins(e.A)); break;
                case ChronicleKind.FireSurvived: vm.Value = ctx.Fmt.Coins(e.A); Row("chronicle.why.fire", ctx.Fmt.Coins(e.A)); break;
                case ChronicleKind.EpidemicSurvived: vm.Value = ctx.Fmt.Integer(e.A); Row("chronicle.why.epidemic", ctx.Fmt.Integer(e.A)); break;
                case ChronicleKind.LoanCleared: vm.Value = ctx.Fmt.Coins(e.A); Row("chronicle.why.loan", ctx.Fmt.Coins(e.A)); break;
                case ChronicleKind.Story: StoryWhy(ctx, vm, e); break;
            }
            vm.Footnote = s.Get("chronicle.why.foot", "keep", ctx.Fmt.Integer(ChronicleRules.Defs(ctx.Sim).Keep));
            return vm;
        }
    }

    public static partial class WhyView
    {
        private static WhyVm ChronicleLine(ViewContext ctx, long id) { return ChronicleSheet.WhyOf(ctx, id); }
    }
}
