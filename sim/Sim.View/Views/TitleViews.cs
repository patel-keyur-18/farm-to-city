using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The City's title (spec 053 §3.4, US-165; Preview 92): its line on the Town page, its page all year, the choice between several, the bell, the banner and the <em>Why?</em>s.</summary>
    public static class TitleSheet
    {
        public const string Kind = "CityTitle", Why = "title";

        /// <summary>A <em>Why?</em>'s id is the title's place; and past them all, how titles are given, then the choice's rows.</summary>
        private const int How = 50, Chosen = 100;

        private const string Hall = "place_council_hall", Dot = " \u00b7 ";

        // ---- words ----

        private static string S(ViewContext ctx, string key, string id, params string[] args) { return ctx.Strings.Get("title." + key + "." + id, args); }

        public static string Name(ViewContext ctx, string id) { return S(ctx, "name", id); }

        /// <summary>"a City of Weavers".</summary>
        private static string A(ViewContext ctx, string id) { return S(ctx, "a", id); }

        /// <summary>The title the City holds, for a row of what it gives.</summary>
        internal static string HeldName(ViewContext ctx) { TitleDef d = TitleRules.Held(ctx.Sim); return d == null ? null : Name(ctx, d.Id); }

        public static string Icon(string id) { return "title_" + id; }

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        private static string Pct(ViewContext ctx, Fixed f)
        {
            long tenths = f.MulRatio(1000, 1).RoundToLong();
            return tenths % 10 == 0 ? Int(ctx, tenths / 10) + "%" : ctx.Fmt.Percent(f);
        }

        private static string[] Gifts(ViewContext ctx, TitleDef d)
        {
            Fixed price = d.ClothPrice > Fixed.Zero ? d.ClothPrice : d.CropPrice > Fixed.Zero ? d.CropPrice : d.ContractPrice;
            return new[] { "pct", Pct(ctx, price), "n", Int(ctx, d.Happiness) };
        }

        /// <summary>"your cloth sells for 0.5% more".</summary>
        private static string Gives(ViewContext ctx, TitleDef d) { return S(ctx, "gives", Said(ctx, d), Gifts(ctx, d)); }

        // A full City (2,500 people) draws no more families, so that half of its gift is not promised there.
        private static string Said(ViewContext ctx, TitleDef d) { return d.Pull > Fixed.Zero && GrowthRules.Full(ctx.Sim) ? d.Id + ".full" : d.Id; }

        /// <summary>The same as a sentence, while it is held: "Your cloth sells for 0.5% more."</summary>
        public static string Now(ViewContext ctx, TitleDef d) { return S(ctx, "now", Said(ctx, d), Gifts(ctx, d)); }

        private static bool Coins(TitleDef d) { return d.Read == TitleRead.Crops || d.Read == TitleRead.Trade; }

        /// <summary>A figure in the goal's own unit; money at today's prices, as it is kept in the first year's coins.</summary>
        private static string Figure(ViewContext ctx, TitleDef d, long n) { return Coins(d) ? ctx.Fmt.Amount(MarketRules.Indexed(ctx.Sim, n)) : Int(ctx, n); }

        private static string When(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            int winters = (Calendar.SeasonAt(ctx.Now, sim.Clock) == Season.Winter ? 0 : 1) + (TitleRules.Counting(sim) ? 0 : 1);
            return ctx.Strings.Get("title.when." + winters, "time", ctx.Fmt.Duration(TitleRules.NextReading(sim) - ctx.Now));
        }

        private static string Until(ViewContext ctx) { return ctx.Strings.Get("title.until", "when", When(ctx)); }

        private static long SeasonLeft(ViewContext ctx) { long s = ctx.Sim.Clock.SecondsPerSeason; return (ctx.Now / s + 1) * s - ctx.Now; }

        // ---- the Town page's line ----

        /// <summary>From the City: its title, the choice that waits, or that it has none yet; null before.</summary>
        public static LineVm Row(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (!TitleRules.On(sim)) return null;
            var s = ctx.Strings;
            TitleState t = TitleRules.State(sim);
            TitleDef held = TitleRules.Held(sim);
            var see = new SheetRequest(Kind, 0);
            if (t.Choice.Count > 0)
                return new LineVm(s.Get("title.earned", "count", s.Get("title.count." + t.Choice.Count)), s.Get("title.chooseBefore", "time", ctx.Fmt.Duration(SeasonLeft(ctx))), Why, How)
                    { Icon = Icon(t.Choice[0].Id), NoteTone = Tone.Good, Action = ActionVm.Open("title", s.Get("title.choose"), see) };
            var row = held != null ? new LineVm(Name(ctx, held.Id), Until(ctx), Why, How) { Icon = Icon(held.Id), Note = Now(ctx, held), NoteTone = Tone.Good }
                : t.Nearest != null ? new LineVm(s.Get("title.noneThisYear"), Nearest(ctx, t), Why, How) { Icon = Hall }
                : new LineVm(s.Get("title.noneYet"), s.Get("title.firstWhen", "when", When(ctx)), Why, How) { Icon = Hall };
            row.Action = ActionVm.Open("title", s.Get("action.see"), see);
            return row;
        }

        private static string Nearest(ViewContext ctx, TitleState t) { return ctx.Strings.Get("title.nearest", "title", Name(ctx, t.Nearest), "pct", Int(ctx, t.NearestPercent)); }

        // ---- its page ----

        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!TitleRules.On(sim))
            {
                var before = new SheetVm { Icon = Hall, Title = s.Get("title.page") };
                before.Lines.Add(new LineVm(s.Get("title.fromCity"), null) { Banner = true, Dim = true });
                return before;
            }
            TitleState t = TitleRules.State(sim);
            if (t.Choice.Count > 0) return Choose(ctx, t);
            TitleDef held = TitleRules.Held(sim);
            string town = ctx.TownName == null ? "" : ctx.TownName + Dot;
            var vm = held != null ? new SheetVm { Icon = Icon(held.Id), Title = Name(ctx, held.Id), Subtitle = town + Until(ctx) }
                : new SheetVm { Icon = Hall, Title = s.Get("title.page"), Subtitle = town + s.Get(t.Nearest != null ? "title.subNoneThisYear" : "title.subNone") };
            vm.Lines.Add(new LineVm(held != null ? Now(ctx, held) : t.Nearest != null ? s.Get("title.noneBanner", "nearest", Nearest(ctx, t), "when", When(ctx)) : s.Get("title.firstBanner", "when", When(ctx)), null)
                { Banner = true, NoteTone = held != null ? Tone.Good : Tone.Plain });
            bool counts = TitleRules.Counting(sim);
            vm.Lines.Add(LineVm.Header(s.Get(!counts ? "title.notYet" : held != null ? "title.forNext" : "title.soFar")));
            IReadOnlyList<TitleDef> all = TitleRules.Defs(sim).Titles;
            for (int i = 0; i < all.Count; i++)
            {
                TitleRules.Reading r = TitleRules.Read(sim, all[i]);
                string value = s.Get("title.row", "pct", Int(ctx, r.Percent), "got", Got(ctx, all[i], r));
                vm.Lines.Add(new LineVm(Name(ctx, all[i].Id), r.Reached && counts ? value + Dot + s.Get("title.reached") : value, Why, i)
                    { Icon = Icon(all[i].Id), Note = s.Get("title.givesNote", "gives", Gives(ctx, all[i])), NoteTone = r.Reached && counts ? Tone.Good : Tone.Plain });
            }
            return vm;
        }

        // "172 graduates live here, of 220"; Learning says what holds it back.
        private static string Got(ViewContext ctx, TitleDef d, TitleRules.Reading r)
        {
            if (d.Read == TitleRead.Learning && r.Reads < r.Graduates) return ctx.Strings.Get("title.got.readers", "n", Int(ctx, r.Readers), "goal", Pct(ctx, d.Readers));
            return S(ctx, "got", d.Id, "n", Figure(ctx, d, r.Got), "goal", Figure(ctx, d, d.Goal));
        }

        // Several were reached: each with what it gives, and what is taken if you say nothing.
        private static SheetVm Choose(ViewContext ctx, TitleState t)
        {
            var s = ctx.Strings;
            TitleDefs all = TitleRules.Defs(ctx.Sim);
            var vm = new SheetVm { Icon = Icon(t.Choice[0].Id), Title = s.Get("title.earned", "count", s.Get("title.count." + t.Choice.Count)), Subtitle = s.Get("title.which") };
            for (int i = 0; i < t.Choice.Count; i++)
            {
                TitleEarned e = t.Choice[i];
                TitleDef d = all.Of(e.Id);
                string gives = Gives(ctx, d);
                vm.Lines.Add(new LineVm(Name(ctx, e.Id), s.Get("title.pastGoal", "pct", Int(ctx, e.Percent), "got", S(ctx, "had", e.Id, "n", Figure(ctx, d, e.Got))), Why, Chosen + i)
                    { Icon = Icon(e.Id), Note = char.ToUpperInvariant(gives[0]) + gives.Substring(1), Action = ActionVm.Checked(ctx, "title:" + e.Id, s.Get("title.choose"), null, ActionKind.Primary, at => new ChooseTitle(at, e.Id)) });
            }
            bool stays = t.Held == t.Choice[0].Id;
            vm.Lines.Add(new LineVm(s.Get(stays ? "title.notChosenStays" : "title.notChosen", "time", ctx.Fmt.Duration(SeasonLeft(ctx)), "title", A(ctx, t.Choice[0].Id)), null) { Dim = true });
            return vm;
        }

        // ---- the bell, the away card, the banner, the Chronicle ----

        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!TitleRules.On(sim)) return;
            var s = ctx.Strings;
            TitleState t = TitleRules.State(sim);
            if (t.Choice.Count > 0)
                list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("title.alertChoose", "count", s.Get("title.count." + t.Choice.Count)), Action = ActionVm.Open("title", s.Get("title.choose"), new SheetRequest(Kind, 0)) });
            else if (t.Held == null && t.Nearest != null && ctx.Now / ClockDef.SecondsPerDay == t.ReadDay)
                list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get("title.noTitle", "nearest", Nearest(ctx, t)), Action = ActionVm.Open("title", s.Get("action.see"), new SheetRequest(Kind, 0)) });
        }

        /// <summary>One line of the away card, or null.</summary>
        public static string News(ViewContext ctx, SimEvent e)
        {
            var s = ctx.Strings;
            switch (e)
            {
                case TitleGiven g: return s.Get(g.Again ? "title.newsAgain" : "title.newsGiven", "title", A(ctx, g.Title));
                case TitleLost l: return s.Get("title.noTitle", "nearest", s.Get("title.nearest", "title", Name(ctx, l.Nearest), "pct", Int(ctx, l.Percent)));
                case TitleToChoose c: return s.Get("title.newsChoose", "count", s.Get("title.count." + c.Count));
                default: return null;
            }
        }

        /// <summary>The picture beside that line.</summary>
        internal static string NewsIcon(SimEvent e) { return e is TitleGiven g ? Icon(g.Title) : e is TitleLost l ? Icon(l.Nearest) : Hall; }

        /// <summary>The banner's words: "City of Learning!" and what earned it.</summary>
        public static string BannerTitle(ViewContext ctx, TitleGiven g) { return ctx.Strings.Get(g.Again ? "title.bannerAgain" : "title.banner", "title", Name(ctx, g.Title)); }

        public static string BannerText(ViewContext ctx, TitleGiven g) { TitleDef d = TitleRules.Defs(ctx.Sim).Of(g.Title); return S(ctx, "earnedBy", g.Title, "n", Figure(ctx, d, g.Got)); }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TitleState t = TitleRules.State(sim);
            var vm = new WhyVm { Footnote = s.Get("why.title.lesson") };
            void Add(string label, string value = null, string note = null) { vm.Rows.Add(new WhyRowVm(label, value, note)); }
            if (id == How)
            {
                vm.Title = s.Get("title.page");
                vm.Footnote = s.Get("why.title.known");
                Add(s.Get("why.title.how1"));
                Add(s.Get("why.title.how2"));
                Add(s.Get("why.title.how3"));
                return vm;
            }
            IReadOnlyList<TitleDef> all = TitleRules.Defs(sim).Titles;
            if (id >= Chosen)
            {
                TitleEarned e = t.Choice[(int)id - Chosen];
                TitleDef c = TitleRules.Defs(sim).Of(e.Id);
                vm.Title = Name(ctx, e.Id);
                vm.Value = Int(ctx, e.Percent) + "%";
                Add(S(ctx, "part", c.Id), Unit(ctx, c, e.Got));
                Add(s.Get("why.title.needed"), Unit(ctx, c, c.Goal), s.Get(Coins(c) ? "why.title.coinsNote" : "why.title.read"));
                return vm;
            }
            TitleDef d = all[(int)id];
            TitleRules.Reading r = TitleRules.Read(sim, d);
            vm.Title = Name(ctx, d.Id);
            vm.Value = Int(ctx, r.Percent) + "%";
            if (d.Read == TitleRead.Learning)
            {
                Add(s.Get("why.title.graduates"), s.Get("why.title.andNeeded", "n", Int(ctx, r.Got), "goal", Int(ctx, d.Goal)), Of(ctx, r.Graduates));
                Add(s.Get("why.title.readers"), s.Get("why.title.andNeeded", "n", Int(ctx, r.Readers) + "%", "goal", Pct(ctx, d.Readers)), Of(ctx, r.Reads));
                Add(s.Get("why.title.lower"), Int(ctx, r.Percent) + "%");
                return vm;
            }
            Add(S(ctx, "part", d.Id), Unit(ctx, d, r.Got), d.Read != TitleRead.Environment ? null : t.Closes == 0 ? s.Get("why.title.scoreNow") : s.Plural("why.title.scoreMean", t.Closes));
            Add(s.Get("why.title.needed"), Unit(ctx, d, d.Goal), Coins(d) ? s.Get("why.title.coinsNote") : null);
            Add(S(ctx, "helps", d.Id));
            return vm;
        }

        private static string Unit(ViewContext ctx, TitleDef d, long n) { return ctx.Strings.Get("title.unit." + d.Id, "n", Figure(ctx, d, n)); }

        private static string Of(ViewContext ctx, Fixed part) { return ctx.Strings.Get("why.title.ofNeeded", "pct", Int(ctx, (part.MulRatio(100, 1) + Fixed.FromRatio(1, 100_000)).FloorToLong())); }
    }
}
