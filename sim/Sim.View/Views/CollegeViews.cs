using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The college's page on its two acres and its commission card (spec 049 §3.2, US-348, Preview 80): what it does, the plan and its ways to pay; then its students, its graduates and where they work, and
    /// who is studying. A row's *Why?* is the <see cref="Why"/> source.
    /// </summary>
    public static class CollegeSheet
    {
        public const string Why = "college", ShowPrefix = "students:";
        public const int Page = 20;
        public const int Goes = 1, Becomes = 2, Long = 3, ReadyNow = 4, Pay = 5, Land = 6, Scholars = 7, Whole = 8, Share = 9, Built = 10, Upkeep = 11, Paid = 12, First = 13, FirstOut = 14,
            Now = 15, Study = 16, Finish = 17, Start = 18, Alumni = 19, Yours = 20, Outside = 21, Asking = 22, Student = 1000;

        private static readonly ScholarSubject[] Trades = { ScholarSubject.Teacher, ScholarSubject.Engineer, ScholarSubject.Doctor };

        private static LineVm Row(ViewContext ctx, string key, string value, int row) { return new LineVm(ctx.Strings.Get(key), value, Why, row); }

        private static string Coins(ViewContext ctx, long n) { return ctx.Fmt.Coins(n); }

        private static string Int(ViewContext ctx, int n) { return ctx.Fmt.Integer(n); }

        /// <summary>"students:40" from a page opened again with more of its students, else one page.</summary>
        public static int ShownIn(string arg)
        {
            return arg != null && arg.StartsWith(ShowPrefix, StringComparison.Ordinal) && int.TryParse(arg.Substring(ShowPrefix.Length), out int n) ? n : Page;
        }

        internal static string Trade(ViewContext ctx, ScholarSubject s) { return ctx.Strings.Get("scholar.subject." + (int)s); }

        /// <summary>"2" of 4: the season a student is in.</summary>
        internal static int SeasonOf(Simulation sim, Citizen c) { return CollegeRules.Def(sim).Years - c.CollegeLeft + 1; }

        /// <summary>A season's pay outside for somebody at this level of schooling.</summary>
        internal static long SeasonPay(Simulation sim, int education) { return SchoolRules.WithPremium(sim, education, HouseholdRules.OutsideSeasonPay(sim)); }

        /// <summary>Who can start at the next close, a year older by then, and how many of them there is room for.</summary>
        internal static int Starting(Simulation sim, out int ready)
        {
            List<Citizen> next = CollegeRules.Ready(sim, seasonsOn: 1);
            ready = next.Count;
            int spared = 0, stay = 0;
            foreach (Citizen c in next) if (CollegeRules.CanSpare(sim, c)) spared++;
            foreach (Citizen c in CollegeRules.Students(sim)) if (c.CollegeLeft > 1) stay++;
            return Math.Max(0, Math.Min(spared, Math.Min(CollegeRules.Def(sim).Intake, CollegeRules.Places(sim) - stay)));
        }

        internal static void Fill(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!CollegeRules.On(sim) || !TownshipRules.TownReached(sim)) return; // before the Town it is a kept plot
            var s = ctx.Strings;
            DistrictBuildStatus status = CollegeRules.State(sim).Status;
            vm.Title = s.Get("college.title");
            vm.Subtitle = s.Get(status == DistrictBuildStatus.None ? "college.plotLine" : status == DistrictBuildStatus.Building ? "college.buildingLine" : CollegeRules.Working(sim) ? "college.openLine" : "college.stoppedLine");
            vm.Icon = status == DistrictBuildStatus.Building ? "village_college_site" : "village_college";
            if (status == DistrictBuildStatus.None) Plan(ctx, vm);
            else if (status == DistrictBuildStatus.Building) Building(ctx, vm);
            else Open(ctx, vm);
        }

        private static string UpkeepText(ViewContext ctx) { return ctx.Strings.Get("college.upkeepValue", "amount", Coins(ctx, CollegeRules.Upkeep(ctx.Sim))); }

        private static LineVm PayRow(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            return Row(ctx, "college.pay", ctx.Strings.Get("college.payValue", "pay", Coins(ctx, SeasonPay(sim, CollegeRules.Level)), "not", ctx.Fmt.Amount(SeasonPay(sim, SecondarySchoolRules.Level))), Pay);
        }

        private static LineVm LandRow(ViewContext ctx)
        {
            CollegeDef d = CollegeRules.Def(ctx.Sim);
            return Row(ctx, "secondary.land", ctx.Strings.Get("secondary.landValue", "land", SecondarySheet.Whole(ctx, d.LandValue), "m", Int(ctx, d.LandReach)), Land);
        }

        private static void Plan(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            CollegeDef d = CollegeRules.Def(sim);
            long share = CollegeRules.Share(sim), cash = TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0, net = ElectionSheet.Net(sim, share);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrDoes")));
            LineVm goes = Row(ctx, "college.goes", s.Get("college.goesValue", "n", Int(ctx, d.Places)), Goes);
            goes.Note = s.Get("college.goesNote", "min", Int(ctx, d.AgeMin), "max", Int(ctx, d.AgeMax));
            vm.Lines.Add(goes);
            vm.Lines.Add(Row(ctx, "college.becomes", s.Get("college.becomesValue"), Becomes));
            vm.Lines.Add(Row(ctx, "college.long", s.Get("college.longValue", "n", Int(ctx, d.Years)), Long));
            vm.Lines.Add(Row(ctx, "college.ready", s.Get("college.readyValue", "n", Int(ctx, CollegeRules.Ready(sim).Count), "each", Int(ctx, d.Intake)), ReadyNow));
            vm.Lines.Add(PayRow(ctx));
            vm.Lines.Add(LandRow(ctx));
            LineVm scholars = Row(ctx, "college.scholars", s.Get("college.scholarsValue"), Scholars);
            scholars.Note = s.Get("college.scholarsNote");
            vm.Lines.Add(scholars);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrPlan")));
            vm.Lines.Add(Row(ctx, "solar.whole", Coins(ctx, CollegeRules.Cost(sim)), Whole));
            vm.Lines.Add(Row(ctx, "station.share", s.Get("station.shareValue", "pct", SecondarySheet.Whole(ctx, d.Share), "amount", Coins(ctx, share)), Share));
            vm.Lines.Add(Row(ctx, "enlarge.ready", ctx.Fmt.Duration(d.BuildHours * 3600L), Built));
            vm.Lines.Add(Row(ctx, "enlarge.upkeep", UpkeepText(ctx), Upkeep));
            foreach (LineVm l in vm.Lines) l.ValueRight = l.Note == null;
            ElectionSheet.Conduct(ctx, vm);
            DebtSheet.AddPayRows(ctx, vm, d.Work, share, cash < net ? UtilityRules.TopUp(sim, net) : 0);
        }

        private static void Building(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrBuilding")));
            vm.Lines.Add(Row(ctx, "station.readyIn", ctx.Fmt.Duration(CollegeRules.State(sim).ReadyAt - ctx.Now), Built));
            vm.Lines.Add(Row(ctx, "solar.paid", Coins(ctx, CollegeRules.State(sim).Share), Paid));
            vm.Lines.Add(Row(ctx, "college.first", s.Get("college.firstValue", "n", Int(ctx, Starting(sim, out _))), First));
            vm.Lines.Add(Row(ctx, "college.firstOut", s.Get("college.firstOutValue", "n", Int(ctx, CollegeRules.Def(sim).Years)), FirstOut));
            vm.Lines.Add(Row(ctx, "college.upkeepOnce", UpkeepText(ctx), Upkeep));
            foreach (LineVm l in vm.Lines) l.ValueRight = true;
        }

        private static void Open(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!CollegeRules.Working(sim)) vm.Lines.Add(new LineVm(s.Get("college.stoppedNote"), null) { Banner = true, NoteTone = Tone.Warn });
            List<Citizen> students = CollegeRules.Students(sim), graduates = CollegeRules.Graduates(sim);
            int finish = 0, mine = 0, outside = 0;
            foreach (Citizen c in students) if (c.CollegeLeft == 1) finish++;
            foreach (Citizen c in graduates)
                if (HouseholdRules.WorksOutside(sim, c)) outside++;
                else if (c.Job == CitizenJob.Business || c.Job == CitizenJob.Hand || c.Job == CitizenJob.Machine) mine++;
            int start = Starting(sim, out int ready);
            vm.Lines.Add(LineVm.Header(s.Get("college.hdrStudents")));
            vm.Lines.Add(Row(ctx, "college.now", s.Get("college.nowValue", "n", Int(ctx, students.Count), "of", Int(ctx, CollegeRules.Places(sim))), Now));
            if (students.Count > 0) vm.Lines.Add(Row(ctx, "college.study", Split(ctx, students), Study));
            int own = FamilyCollegeRules.Students(sim).Count; // seats beyond the places (spec 049 §3.5)
            if (own > 0) vm.Lines.Add(Row(ctx, "college.own", s.Plural("college.ownValue", own), Now));
            vm.Lines.Add(Row(ctx, "college.finish", Int(ctx, finish), Finish));
            vm.Lines.Add(Row(ctx, "college.start", s.Get("college.startValue", "n", Int(ctx, start), "of", Int(ctx, ready)), Start));
            vm.Lines.Add(LineVm.Header(s.Get("college.hdrGraduates")));
            vm.Lines.Add(Row(ctx, "college.alumni", Int(ctx, graduates.Count), Alumni));
            if (graduates.Count > 0)
            {
                vm.Lines.Add(Row(ctx, "college.yours", Int(ctx, mine), Yours));
                vm.Lines.Add(Row(ctx, "college.outside", Int(ctx, outside), Outside));
            }
            AddAsking(ctx, vm, graduates.Count);
            vm.Lines.Add(LineVm.Header(s.Get("secondary.hdrGives")));
            vm.Lines.Add(PayRow(ctx));
            vm.Lines.Add(LandRow(ctx));
            vm.Lines.Add(LineVm.Header(s.Get("college.title")));
            vm.Lines.Add(Row(ctx, "enlarge.upkeep", UpkeepText(ctx), Upkeep));
            foreach (LineVm l in vm.Lines) l.ValueRight = l.Note == null && l.Action == null;
            vm.Actions.Add(ActionVm.Open("budget", s.Get("civic.openBudget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)));
        }

        /// <summary>The graduates asking for a job at one of your businesses, a row a job; with none, how they come to ask.</summary>
        private static void AddAsking(ViewContext ctx, SheetVm vm, int graduates)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var places = new List<long>();
            foreach (Applicant a in sim.State.People.Applicants)
                if (a.CitizenId != 0 && !places.Contains(a.Place) && Asks(sim, a)) places.Add(a.Place);
            foreach (long place in places)
            {
                int n = 0;
                ScholarSubject trade = 0;
                foreach (Applicant a in sim.State.People.ApplicantsFor(place)) if (a.CitizenId != 0 && Asks(sim, a)) { n++; trade = sim.State.Citizens.Citizen(a.CitizenId).Subject; }
                Sim.Core.Business.Business b = sim.State.Businesses.Find(place);
                vm.Lines.Add(new LineVm(s.Get("college.asking"), s.Get("college.askingValue", "who", s.Plural("college.trade." + (int)trade, n), "where", BusinessWords.InSentence(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, b))), Why, Asking)
                    { Action = ActionVm.Open("see:" + place, s.Get("action.see"), new SheetRequest("Word", place)) });
            }
            if (places.Count == 0 && graduates > 0) vm.Lines.Add(new LineVm(s.Get("college.asking"), s.Get("college.askingNone"), Why, Asking) { Note = s.Get("college.askingHow") });
        }

        /// <summary>A graduate asking at the business their trade is for.</summary>
        internal static bool Asks(Simulation sim, Applicant a)
        {
            Citizen c = sim.State.Citizens.Citizen(a.CitizenId);
            return CollegeRules.IsGraduate(c) && ScholarshipRules.CanTake(sim, c, a.Place);
        }

        private static string Split(ViewContext ctx, List<Citizen> who)
        {
            var parts = new List<string>();
            foreach (ScholarSubject t in Trades)
            {
                int n = 0;
                foreach (Citizen c in who) if (c.Subject == t) n++;
                if (n > 0) parts.Add(Int(ctx, n) + " " + Trade(ctx, t).ToLowerInvariant());
            }
            return string.Join(" · ", parts);
        }

        /// <summary>Who is studying, a page at a time, below everything else.</summary>
        internal static void AddRoll(ViewContext ctx, SheetVm vm, int tile)
        {
            Simulation sim = ctx.Sim;
            if (!CollegeRules.IsOpen(sim) || !TownshipRules.TownReached(sim)) return;
            var s = ctx.Strings;
            List<Citizen> students = CollegeRules.Students(sim);
            if (students.Count == 0) return;
            students.Sort((a, b) => { int k = a.CollegeLeft.CompareTo(b.CollegeLeft); return k != 0 ? k : a.Id.CompareTo(b.Id); }); // the first to finish on top
            int shown = Math.Min(Math.Max(Page, ctx.StudentsShown), students.Count);
            vm.Lines.Add(LineVm.Header(s.Get("college.now")));
            for (int i = 0; i < shown; i++)
            {
                Citizen c = students[i];
                vm.Lines.Add(new LineVm(TownWords.Name(ctx, c), Trade(ctx, c.Subject), Why, Student + c.Id)
                {
                    Icon = TownWords.Portrait(ctx, c), Opens = new SheetRequest("Citizen", c.Id),
                    Note = s.Get("college.studentNote", "age", Int(ctx, CitizenRules.Age(sim, c)), "n", Int(ctx, SeasonOf(sim, c)), "of", Int(ctx, CollegeRules.Def(sim).Years)),
                });
            }
            if (students.Count > shown)
                vm.Lines.Add(new LineVm(s.Get("college.shown", "n", Int(ctx, shown), "all", Int(ctx, students.Count)), null)
                    { Wide = ActionVm.Open("replace:more", s.Get("town.showMore", "n", Int(ctx, Math.Min(Page, students.Count - shown))), new SheetRequest("Tile", tile, ShowPrefix + (shown + Page))) });
        }

        /// <summary>What a graduate asking for a post brings, and their price: "An engineer from the college: the firm does 10% more work. …".</summary>
        public static string BoardNote(ViewContext ctx, Citizen c, long asked)
        {
            Simulation sim = ctx.Sim;
            ScholarshipDef d = ScholarshipRules.Def(sim);
            long top = Math.Max(0, Sim.Core.Market.MarketRules.Indexed(sim, d.TeacherFamilyPay) - asked);
            return ctx.Strings.Get("college.board." + (int)c.Subject, "wage", Coins(ctx, asked), "more", Coins(ctx, top), "gain", Int(ctx, d.TuitionGain), "work", ctx.Fmt.Percent(d.MasonDaysBoost), "boost", ctx.Fmt.Percent(d.EngineerWageBoost),
                "share", ctx.Fmt.Percent(d.DoctorShareBoost));
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after)
        {
            var s = ctx.Strings;
            vm.Title = s.Get("college.cardTitle");
            vm.Subtitle = s.Get("civic.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), Coins(ctx, sim.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("station.cardRow"), "− " + Coins(ctx, sim.State.Treasury.Cash - after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), Coins(ctx, after.State.Treasury.Cash), total: true));
            vm.Note = s.Get("college.cardNote", "days", Int(ctx, (CollegeRules.Def(sim).BuildHours + 23) / 24));
        }

        internal static void Guard(ViewContext ctx, ConfirmCardVm vm)
        {
            var s = ctx.Strings;
            long added = CollegeRules.Upkeep(ctx.Sim), shortBy = TreasuryRules.ShortBy(ctx.Sim, added);
            vm.Warning = s.Get("secondary.guardAdds", "amount", Coins(ctx, added)) + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", Coins(ctx, shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }
    }

    public static partial class WhyView
    {
        private static WhyVm CollegeWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            CollegeDef d = CollegeRules.Def(sim);
            string Int(int n) { return ctx.Fmt.Integer(n); }
            WhyVm vm;
            if (id >= CollegeSheet.Student)
            {
                Citizen c = sim.State.Citizens.Citizen(id - CollegeSheet.Student);
                if (!CollegeRules.Studying(c)) return New(ctx, "why.college.study.title", "");
                vm = New(ctx, "why.college.study.title", CollegeSheet.Trade(ctx, c.Subject));
                Row(vm, ctx, "why.college.left", s.Plural("scholar.seasons", c.CollegeLeft));
                Text(vm, ctx, "why.college.student", "name", TownWords.First(ctx, c));
                return vm;
            }
            switch ((int)id)
            {
                case CollegeSheet.Goes:
                    vm = New(ctx, "why.college.goes.title", s.Get("college.goesValue", "n", Int(d.Places)));
                    Text(vm, ctx, "why.college.goes.text");
                    Text(vm, ctx, "why.college.goes.spare");
                    return vm;
                case CollegeSheet.Becomes:
                case CollegeSheet.Study:
                    vm = New(ctx, "why.college.study.title", "");
                    vm.Rows.Add(new WhyRowVm(CollegeSheet.Trade(ctx, ScholarSubject.Teacher), s.Get("why.college.ofHundred", "n", Int(d.TeacherShare))));
                    vm.Rows.Add(new WhyRowVm(CollegeSheet.Trade(ctx, ScholarSubject.Engineer), s.Get("why.college.ofHundred", "n", Int(d.EngineerShare))));
                    vm.Rows.Add(new WhyRowVm(CollegeSheet.Trade(ctx, ScholarSubject.Doctor), s.Get("why.college.ofHundred", "n", Int(d.DoctorShare))));
                    Text(vm, ctx, "why.college.trades");
                    return vm;
                case CollegeSheet.Long:
                case CollegeSheet.FirstOut:
                    vm = New(ctx, "why.college.long.title", s.Plural("scholar.seasons", d.Years));
                    Text(vm, ctx, "why.college.long.text");
                    return vm;
                case CollegeSheet.ReadyNow:
                    vm = New(ctx, "why.college.ready.title", Int(CollegeRules.Ready(sim).Count));
                    Text(vm, ctx, "why.college.ready.text", "min", Int(d.AgeMin), "max", Int(d.AgeMax));
                    Text(vm, ctx, "why.college.goes.spare");
                    return vm;
                case CollegeSheet.Pay:
                    vm = New(ctx, "why.college.pay.title", Money(ctx, CollegeSheet.SeasonPay(sim, CollegeRules.Level)));
                    Row(vm, ctx, "why.college.pay.reads", Money(ctx, CollegeSheet.SeasonPay(sim, 1)));
                    Row(vm, ctx, "why.college.pay.secondary", Money(ctx, CollegeSheet.SeasonPay(sim, SecondarySchoolRules.Level)));
                    Row(vm, ctx, "why.college.pay.more", "+" + ctx.Fmt.Percent(d.OutsideBoost));
                    Text(vm, ctx, "why.college.pay.text");
                    return vm;
                case CollegeSheet.Land:
                    vm = New(ctx, "why.college.land.title", "+" + SecondarySheet.Whole(ctx, d.LandValue));
                    Text(vm, ctx, "why.college.land.text", "m", Int(d.LandReach));
                    return vm;
                case CollegeSheet.Scholars:
                    vm = New(ctx, "why.college.scholars.title", s.Get("college.scholarsValue"));
                    Text(vm, ctx, "why.college.scholars.text");
                    return vm;
                case CollegeSheet.Whole:
                    vm = New(ctx, "why.solar.whole.title", Money(ctx, CollegeRules.Cost(sim)));
                    Text(vm, ctx, "why.solar.whole.text");
                    return vm;
                case CollegeSheet.Share:
                case CollegeSheet.Paid:
                    vm = New(ctx, "why.solar.share.title", Money(ctx, id == CollegeSheet.Paid ? CollegeRules.State(sim).Share : CollegeRules.Share(sim)));
                    Row(vm, ctx, "why.station.share.whole", Money(ctx, CollegeRules.Cost(sim)));
                    Row(vm, ctx, "why.station.share.part", SecondarySheet.Whole(ctx, d.Share));
                    Text(vm, ctx, "why.solar.share.text");
                    return vm;
                case CollegeSheet.Built:
                    vm = New(ctx, "why.solar.ready.title", ctx.Fmt.Duration(CollegeRules.State(sim).Status == DistrictBuildStatus.Building ? CollegeRules.State(sim).ReadyAt - ctx.Now : d.BuildHours * 3600L));
                    Text(vm, ctx, "why.enlarge.ready.district");
                    return vm;
                case CollegeSheet.Now:
                    vm = New(ctx, "why.college.now.title", Int(CollegeRules.Students(sim).Count));
                    Row(vm, ctx, "why.college.places", Int(CollegeRules.Places(sim)));
                    Text(vm, ctx, "why.college.now.text", "each", Int(d.Intake));
                    return vm;
                case CollegeSheet.Finish:
                    vm = New(ctx, "why.college.finish.title", "");
                    Text(vm, ctx, "why.college.long.text");
                    return vm;
                case CollegeSheet.Start:
                case CollegeSheet.First:
                    vm = New(ctx, "why.college.start.title", Int(CollegeSheet.Starting(sim, out int ready)));
                    Row(vm, ctx, "why.college.start.ready", Int(ready));
                    Row(vm, ctx, "why.college.start.most", Int(d.Intake));
                    Row(vm, ctx, "why.college.places", Int(CollegeRules.Places(sim)));
                    Text(vm, ctx, "why.college.goes.spare");
                    return vm;
                case CollegeSheet.Alumni:
                case CollegeSheet.Yours:
                case CollegeSheet.Outside:
                    vm = New(ctx, "why.college.alumni.title", Int(CollegeRules.Graduates(sim).Count));
                    Text(vm, ctx, "why.college.alumni.text");
                    return vm;
                case CollegeSheet.Asking:
                    vm = New(ctx, "why.college.asking.title", "");
                    Text(vm, ctx, "why.college.asking.text");
                    Text(vm, ctx, "why.college.trades");
                    return vm;
                default:
                    vm = New(ctx, "why.solar.upkeep.title", Money(ctx, CollegeRules.Upkeep(sim)));
                    Row(vm, ctx, "why.civic.upkeep.base", Money(ctx, d.Upkeep));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.college.upkeep.text");
                    return vm;
            }
        }
    }
}
