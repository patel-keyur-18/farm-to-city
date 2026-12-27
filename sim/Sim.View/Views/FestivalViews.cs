using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Time;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Festivals (US-149, spec 026 §3.1, §7, Preview 14): this season's festival on the community hall's and the banyan square's sheets, and the sheet where you choose
    /// where, who pays and which day. A view: it reads the state and changes nothing; the choices ride in the sheet's argument (<c>venue:payer:days</c>).
    /// </summary>
    public static class FestivalSheet
    {
        public const string Kind = "Festival";

        internal static string Name(ViewContext ctx, int kind) { return ctx.Strings.Get("festival." + FestivalRules.Def(ctx.Sim).Kinds[kind].Id); }

        private static string SeasonName(ViewContext ctx, int kind) { return ctx.Strings.Get("season." + ((Season)kind).ToString().ToLowerInvariant()); }

        public static string VenueName(ViewContext ctx, int venue) { return ctx.Strings.Get(venue == FestivalDef.Hall ? "festival.venue.hall" : "festival.venue.square"); }

        public static string DayName(ViewContext ctx, long daysAhead) { return daysAhead == 1 ? ctx.Strings.Get("festival.day.1") : ctx.Strings.Get("festival.dayN", "n", ctx.Fmt.Integer(daysAhead)); }

        /// <summary>The choices from a sheet argument "venue:payer:days"; the hall if it has its caretaker (else the square), the town paying, tomorrow.</summary>
        public static void Choices(Simulation sim, string arg, out int venue, out int payer, out int days)
        {
            venue = FestivalRules.VenueReady(sim, FestivalDef.Hall) ? FestivalDef.Hall : FestivalDef.Square;
            payer = FestivalDef.Town;
            days = 1;
            if (string.IsNullOrEmpty(arg)) return;
            string[] p = arg.Split(':');
            if (p.Length == 3 && int.TryParse(p[0], out int v) && int.TryParse(p[1], out int y) && int.TryParse(p[2], out int d)) { venue = v; payer = y; days = d; }
        }

        private static string Arg(int venue, int payer, int days) { return venue + ":" + payer + ":" + days; }

        private static string VenueShort(ViewContext ctx, int venue) { return ctx.Strings.Get(venue == FestivalDef.Hall ? "festival.nearHall" : "festival.nearSquare"); }

        /// <summary>The "Hold a festival" part of a venue's sheet: this season's festival, and a way in; or what is already booked, with a way to its page.</summary>
        public static void Section(ViewContext ctx, SheetVm vm, int venue)
        {
            Simulation sim = ctx.Sim;
            if (!FestivalRules.On(sim)) return;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("festival.header")));
            TownLifeState st = TownLifeRules.State(sim);
            if (st.FestivalOn || FestivalRules.DoneThisSeason(sim))
            {
                long ahead = st.FestivalDay - FestivalRules.Today(sim);
                string when = !st.FestivalOn ? s.Get("festival.over") : ahead > 0 ? DayName(ctx, ahead) : s.Get("festival.today");
                vm.Lines.Add(new LineVm(Name(ctx, st.FestivalKind), null) { Note = s.Get("festival.planned", "when", when, "venue", PeopleWords.Mid(VenueName(ctx, st.FestivalVenue))), Action = ActionVm.Open("festival", s.Get("action.see"), new SheetRequest(Kind, 0)) });
            }
            else
            {
                int kind = FestivalRules.KindNow(sim);
                vm.Lines.Add(new LineVm(Name(ctx, kind), null) { Note = s.Get("festival.seasonOne", "season", SeasonName(ctx, kind)) });
                vm.Actions.Add(ActionVm.Open("festival", s.Get("festival.hold"), new SheetRequest(Kind, 0, Arg(venue, FestivalDef.Town, 1))));
            }
            LastFestivals(ctx, vm, st);
        }

        private static void LastFestivals(ViewContext ctx, SheetVm vm, TownLifeState st)
        {
            var s = ctx.Strings;
            FestivalDef d = FestivalRules.Def(ctx.Sim);
            int shown = 0;
            for (int i = st.Festivals.Count - 1; i >= 0 && shown < 4; i--)
            {
                FestivalRecord f = st.Festivals[i];
                if (shown++ == 0) vm.Lines.Add(LineVm.Header(s.Get("festival.last")));
                CalendarDate date = Calendar.From(f.Day * ClockDef.SecondsPerDay, ctx.Sim.Clock);
                string when = s.Get("festival.when", "season", s.Get("season." + date.Season.ToString().ToLowerInvariant()), "year", ctx.Fmt.Integer(date.Year));
                string paid = s.Get(f.Payer == FestivalDef.Town ? "festival.paidTown" : "festival.paidYou", "amount", ctx.Fmt.Coins(f.Cost));
                vm.Lines.Add(new LineVm(s.Get("festival.lastRow", "name", Name(ctx, f.Kind), "when", when), null) { Note = s.Get("festival.lastNote", "venue", VenueName(ctx, f.Venue), "paid", paid) });
            }
        }

        /// <summary>The festival's page (Preview 63, ADR 0321): planning one; the one booked, before and on its day; or, once held, that it is over and when the next can be.</summary>
        public static SheetVm Build(ViewContext ctx, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "community_hall" };
            if (!FestivalRules.On(sim)) { vm.Title = ctx.Reject(RejectReason.NoTownship); return vm; }
            TownLifeState st = TownLifeRules.State(sim);
            bool settled = st.FestivalOn || FestivalRules.DoneThisSeason(sim);
            int kind = settled ? st.FestivalKind : FestivalRules.KindNow(sim);
            vm.Title = Name(ctx, kind);
            vm.Subtitle = s.Get("festival.seasonsOne", "season", SeasonName(ctx, kind));
            vm.Page = st.FestivalOn ? "booked" : settled ? "over" : "planning";
            if (st.FestivalOn) Booked(ctx, vm, st);
            else if (settled) Over(ctx, vm, st);
            else Planning(ctx, vm, kind, arg);
            return vm;
        }

        private static void Planning(ViewContext ctx, SheetVm vm, int kind, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            FestivalDef d = FestivalRules.Def(sim);
            Choices(sim, arg, out int venue, out int payer, out int days);
            long cost = FestivalRules.Cost(sim, kind);
            vm.Lines.Add(Figures(ctx, new FigureVm { Label = s.Get("festival.cost"), Value = ctx.Fmt.Amount(cost), WhyKey = "festival", WhyId = kind }));
            vm.Lines.Add(Strip(ctx, s.Get("festival.where"), venue, "v", new[] { FestivalDef.Hall, FestivalDef.Square }, i => VenueName(ctx, i), i => Arg(i, payer, days)));
            vm.Lines.Add(Strip(ctx, s.Get("festival.who"), payer, "p", new[] { FestivalDef.Town, FestivalDef.You }, i => s.Get(i == FestivalDef.Town ? "festival.townPays" : "festival.youPay"), i => Arg(venue, i, days)));
            var dayIds = new int[d.DaysAhead];
            for (int i = 0; i < dayIds.Length; i++) dayIds[i] = i + 1;
            vm.Lines.Add(Strip(ctx, s.Get("festival.which"), days, "d", dayIds, i => DayName(ctx, i), i => Arg(venue, payer, i)));
            int reach = FestivalRules.Reach(sim, venue);
            vm.Lines.Add(new LineVm((reach >= UtilityDef.Whole ? s.Get("festival.liftAll", "in", ctx.Fmt.Integer(d.InReach)) : s.Get("festival.lift", "in", ctx.Fmt.Integer(d.InReach), "out", ctx.Fmt.Integer(d.Outside), "m", ctx.Fmt.Integer(reach), "venue", VenueShort(ctx, venue)))
                + " " + s.Get(payer == FestivalDef.Town ? "festival.treasuryHas" : "festival.youHave", "amount", ctx.Fmt.Coins(payer == FestivalDef.Town ? sim.State.Treasury.Cash : sim.State.Ledger.Cash)), null));
            OnTheDay(ctx, vm);
            vm.WideActions = true;
            vm.Actions.Add(ActionVm.Checked(ctx, "holdFestival", s.Get("festival.holdIt", "day", PeopleWords.Mid(DayName(ctx, days)), "cost", ctx.Fmt.Coins(cost)), null, ActionKind.Primary, at => new ScheduleFestival(at, venue, payer, days)));
        }

        private static void Booked(ViewContext ctx, SheetVm vm, TownLifeState st)
        {
            var s = ctx.Strings;
            long ahead = st.FestivalDay - FestivalRules.Today(ctx.Sim), starts = st.FestivalDay * ClockDef.SecondsPerDay;
            string where = PeopleWords.Mid(VenueName(ctx, st.FestivalVenue)), paid = Paid(ctx, st.FestivalPayer, st.FestivalCost);
            vm.Lines.Add(new LineVm(ahead > 0 ? s.Get("festival.booked", "day", PeopleWords.Mid(DayName(ctx, ahead)), "venue", where, "paid", paid) : s.Get("festival.isOn", "venue", where, "paid", paid), null) { Banner = true });
            vm.Lines.Add(Figures(ctx, ahead > 0
                ? new FigureVm { Label = s.Get("festival.startsIn"), Value = ctx.Fmt.Duration(starts - ctx.Now), WhyKey = "festivalDay" }
                : new FigureVm { Label = s.Get("festival.endsIn"), Value = ctx.Fmt.Duration(starts + ClockDef.SecondsPerDay - ctx.Now), WhyKey = "festivalDay" }));
            OnTheDay(ctx, vm);
        }

        private static void Over(ViewContext ctx, SheetVm vm, TownLifeState st)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            FestivalDef d = FestivalRules.Def(sim);
            long ago = FestivalRules.Today(sim) - st.FestivalDay;
            vm.Lines.Add(new LineVm(s.Get("festival.wasOn", "name", Name(ctx, st.FestivalKind), "when", ago <= 1 ? s.Get("festival.yesterday") : s.Get("festival.daysAgo", "n", ctx.Fmt.Integer(ago)), "venue", PeopleWords.Mid(VenueName(ctx, st.FestivalVenue))), null) { Banner = true });
            vm.Lines.Add(new LineVm(s.Get("festival.gave", "in", ctx.Fmt.Integer(d.InReach), "out", ctx.Fmt.Integer(d.Outside), "venue", VenueShort(ctx, st.FestivalVenue)) + " " + Paid(ctx, st.FestivalPayer, st.FestivalCost), null));
            int next = (FestivalRules.KindNow(sim) + 1) % d.Kinds.Count;
            long left = sim.Clock.SecondsPerSeason - ctx.Now % sim.Clock.SecondsPerSeason;
            vm.Lines.Add(new LineVm(s.Get("festival.next", "name", Name(ctx, next)), s.Get("festival.nextIn", "season", SeasonName(ctx, next), "time", ctx.Fmt.Duration(left))) { Note = s.Get("festival.nextNote", "season", SeasonName(ctx, next)), ValueRight = true });
        }

        private static string Paid(ViewContext ctx, int payer, long cost) { return ctx.Strings.Get(payer == FestivalDef.Town ? "festival.townPaid" : "festival.youPaid", "amount", ctx.Fmt.Coins(cost)); }

        /// <summary>Three figures: the page's own first (what it costs, or when it starts), the happiness and the hours.</summary>
        private static LineVm Figures(ViewContext ctx, FigureVm first)
        {
            var s = ctx.Strings;
            return new LineVm(null, null)
            {
                Figures = new List<FigureVm>
                {
                    first,
                    new FigureVm { Label = s.Get("festival.happiness"), Value = "+" + ctx.Fmt.Integer(FestivalRules.Def(ctx.Sim).InReach), Tone = Tone.Good, WhyKey = "festivalLift" },
                    new FigureVm { Label = s.Get("festival.restDay"), Value = s.Get("festival.allDay"), WhyKey = "festivalDay" },
                },
            };
        }

        /// <summary>Your staffed businesses by name: those that rest on a festival's day, and those that stay open.</summary>
        internal static void Businesses(ViewContext ctx, List<string> resting, List<string> open)
        {
            Simulation sim = ctx.Sim;
            if (sim.State.Businesses == null) return;
            foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status != Sim.Core.Business.BusinessStatus.Open || !Sim.Core.Business.BusinessRules.Staffed(sim, b)) continue;
                BusinessTypeDef type = Sim.Core.Business.BusinessRules.TypeOf(sim, b);
                (FestivalRules.StaysOpen(type) ? open : resting).Add(BusinessWords.InSentence(ctx, type));
            }
        }

        /// <summary>"Flour mill, bakery and dairy": each name once, however many you have of it.</summary>
        private static string List(ViewContext ctx, List<string> names)
        {
            var once = new List<string>();
            foreach (string n in names) if (!once.Contains(n)) once.Add(n);
            string list = ProgressSheet.And(ctx, once);
            return char.ToUpperInvariant(list[0]) + list.Substring(1);
        }

        /// <summary><em>On the day</em>: who rests, what stays open and what sells more, by your own businesses' names.</summary>
        private static void OnTheDay(ViewContext ctx, SheetVm vm)
        {
            var s = ctx.Strings;
            FestivalDef d = FestivalRules.Def(ctx.Sim);
            var resting = new List<string>();
            var open = new List<string>();
            Businesses(ctx, resting, open);
            vm.Lines.Add(LineVm.Header(s.Get("festival.onTheDay")));
            vm.Lines.Add(new LineVm(s.Get("festival.rest"), resting.Count == 0 ? s.Get("festival.restHands") : s.Get("festival.restValue", "n", s.Plural("festival.businesses", resting.Count)), "festivalDay")
                { Note = (resting.Count == 0 ? "" : List(ctx, resting) + ". ") + s.Get("festival.restNote"), ValueRight = true });
            bool few = open.Count > 0 && open.Count <= 2;
            vm.Lines.Add(new LineVm(s.Get("festival.stay"), open.Count == 0 ? s.Get("festival.stayVillage") : few ? List(ctx, open) : s.Get("festival.stayN", "n", ctx.Fmt.Integer(open.Count)), "festivalDay")
                { Note = (open.Count > 2 ? List(ctx, open) + ". " : "") + s.Get("festival.stayNote"), ValueRight = true });
            vm.Lines.Add(new LineVm(s.Get("festival.sell"), s.Get("festival.sellValue", "chai", ctx.Fmt.Percent(d.ShopChai), "veg", ctx.Fmt.Percent(d.ShopVeg)), "festivalShops")
                { Note = s.Get("festival.sellNote", "chai", ctx.Fmt.Percent(d.ShopChai), "veg", ctx.Fmt.Percent(d.ShopVeg)), ValueRight = true });
        }

        /// <summary>What you give up, for the confirm card: "A day's work: hands and 5 businesses rest".</summary>
        internal static string GiveUp(ViewContext ctx)
        {
            var resting = new List<string>();
            Businesses(ctx, resting, new List<string>());
            return resting.Count == 0 ? ctx.Strings.Get("confirm.ScheduleFestival.giveUpHands") : ctx.Strings.Get("confirm.ScheduleFestival.giveUpValue", "n", ctx.Strings.Plural("festival.businesses", resting.Count));
        }

        internal static string Gain(ViewContext ctx, int venue)
        {
            FestivalDef d = FestivalRules.Def(ctx.Sim);
            return ctx.Strings.Get("confirm.ScheduleFestival.gainValue", "in", ctx.Fmt.Integer(d.InReach), "out", ctx.Fmt.Integer(d.Outside), "venue", VenueShort(ctx, venue));
        }

        private static LineVm Strip(ViewContext ctx, string name, int current, string group, int[] values, System.Func<int, string> label, System.Func<int, string> arg)
        {
            var tabs = new List<ActionVm>();
            foreach (int v in values) tabs.Add(ActionVm.Open("replace:fest:" + group + v, label(v), new SheetRequest(Kind, 0, arg(v))));
            return new LineVm(name, null) { Tabs = tabs, TabOn = "replace:fest:" + group + current };
        }

        /// <summary>The bell: a festival tomorrow or today with its hours and what it does, that yesterday's is over, and on a season's first day that one can be held; each opens the festival's page.</summary>
        public static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!FestivalRules.On(sim)) return;
            TownLifeState st = TownLifeRules.State(sim);
            var s = ctx.Strings;
            long today = FestivalRules.Today(sim), ahead = st.FestivalDay - today;
            FestivalDef d = FestivalRules.Def(sim);
            string text = null;
            if (st.FestivalOn) text = ahead == 1 || ahead == 0 ? s.Get(ahead == 0 ? "alert.festivalToday" : "alert.festivalTomorrow", "name", Name(ctx, st.FestivalKind), "in", ctx.Fmt.Integer(d.InReach), "venue", VenueShort(ctx, st.FestivalVenue)) : null;
            else if (st.Festivals.Count > 0 && ahead == -1) text = s.Get("alert.festivalOver", "name", Name(ctx, st.FestivalKind));
            else if (!FestivalRules.DoneThisSeason(sim) && ctx.Now % sim.Clock.SecondsPerSeason < ClockDef.SecondsPerDay) text = s.Get("alert.festivalOpen", "name", Name(ctx, FestivalRules.KindNow(sim)));
            if (text != null) list.Add(new AlertVm { Level = AlertLevel.Info, Text = text, Action = ActionVm.Open("festival", s.Get("action.see"), new SheetRequest(Kind, 0)) });
        }

        /// <summary>The note beside the clock on the day: "Mango Mela today · the banyan square", or null.</summary>
        internal static string TodayName(ViewContext ctx) { return Name(ctx, TownLifeRules.State(ctx.Sim).FestivalKind); }

        public static string TodayNote(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (!FestivalRules.IsDay(sim)) return null;
            TownLifeState st = TownLifeRules.State(sim);
            return ctx.Strings.Get("festival.banner", "name", Name(ctx, st.FestivalKind), "venue", VenueName(ctx, st.FestivalVenue));
        }
    }
}
