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
    /// The secondary school's sheet on its plot (spec 036 §3.6, US-313, Preview 39, ADR 0262): the plan and the two ways to pay the council's share
    /// before it is commissioned, what is happening while the district builds it, then its teachers, pupils, what it gives and who is at school. Every
    /// number has a *Why?* (source <c>secondary</c>; a pupil's row is 1000 + the citizen's id).
    /// </summary>
    public static class SecondarySheet
    {
        public const string Why = "secondary";

        /// <summary>A row's *Why?* id.</summary>
        public const int Builds = 0, Share = 1, Teach = 2, Goes = 3, Upkeep = 4, Pay = 5, Land = 6, Cash = 7, Ready = 8, Teachers = 9, Pupils = 10, Old = 11, Finishing = 12,
            Graduates = 13, Reach = 14, Service = 15, Paid = 16, Pupil = 1000;

        private static LineVm Row(ViewContext ctx, string key, string value, int id) { return new LineVm(ctx.Strings.Get(key), value, Why, id); }

        internal static void Fill(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!SecondarySchoolRules.On(sim) || !TownshipRules.Reached(sim)) return; // before the Township it is the spare plot it always was
            var s = ctx.Strings;
            DistrictBuildStatus status = SecondarySchoolRules.Status(sim);
            vm.Icon = "school";
            if (status == DistrictBuildStatus.None) { Plot(ctx, vm); return; }
            vm.Title = s.Get("secondary.title");
            if (status == DistrictBuildStatus.Building) { Building(ctx, vm); return; }
            Open(ctx, vm);
        }

        /// <summary>A share as a whole per cent, "6%", as the land value parts are shown.</summary>
        internal static string Whole(ViewContext ctx, Fixed share) { return ctx.Fmt.Integer((share * Fixed.FromInt(100)).RoundToLong()) + "%"; }

        private static string Plan(ViewContext ctx, string key)
        {
            SecondaryDef d = SecondarySchoolRules.Def(ctx.Sim);
            return ctx.Strings.Get(key, "cost", ctx.Fmt.Coins(SecondarySchoolRules.Cost(ctx.Sim)), "pct", Whole(ctx, d.Share), "amount", ctx.Fmt.Coins(SecondarySchoolRules.Share(ctx.Sim)),
                "n", ctx.Fmt.Integer(d.MinTeachers), "min", ctx.Fmt.Integer(d.AgeMin), "max", ctx.Fmt.Integer(d.AgeMax), "upkeep", ctx.Fmt.Coins(SecondarySchoolRules.Upkeep(ctx.Sim)),
                "boost", Whole(ctx, d.OutsideBoost), "lit", Whole(ctx, SchoolRules.Def(ctx.Sim).LiteratePremium), "land", Whole(ctx, d.LandValue), "m", ctx.Fmt.Integer(d.Reach));
        }

        // ---- the plot, before it is commissioned ----

        private static void Plot(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long share = SecondarySchoolRules.Share(sim);
            vm.Title = s.Get("secondary.plotTitle");
            vm.Subtitle = s.Get("secondary.plotLine");
            vm.Lines.Add(LineVm.Header(s.Get("secondary.hdrPlan")));
            vm.Lines.Add(Row(ctx, "secondary.builds", Plan(ctx, "secondary.buildsValue"), Builds));
            vm.Lines.Add(Row(ctx, "secondary.share", Plan(ctx, "secondary.shareValue"), Share));
            vm.Lines.Add(Row(ctx, "secondary.teach", Plan(ctx, "secondary.teachValue"), Teach));
            vm.Lines.Add(Row(ctx, "secondary.goes", Plan(ctx, "secondary.goesValue"), Goes));
            vm.Lines.Add(Row(ctx, "secondary.upkeep", Plan(ctx, "secondary.upkeepValue"), Upkeep));
            vm.Lines.Add(LineVm.Header(s.Get("secondary.hdrGives")));
            vm.Lines.Add(Row(ctx, "secondary.pay", Plan(ctx, "secondary.payValue"), Pay));
            vm.Lines.Add(Row(ctx, "secondary.land", Plan(ctx, "secondary.landValue"), Land));
            long cash = TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0;
            bool poor = cash < share;
            if (poor)
            {
                LineVm town = Row(ctx, "civic.cash", ctx.Fmt.Coins(cash), Cash);
                town.NoteTone = Tone.Warn;
                vm.Lines.Add(town);
                vm.Lines.Add(new LineVm(s.Get("civic.poorNote"), null));
            }
            string work = SecondarySchoolRules.Def(sim).Work;
            if (poor)
                vm.Actions.Add(new ActionVm("commission", s.Get("secondary.commission"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(share)), ActionKind.Primary, false,
                    s.Get("civic.poorReason", "cash", ctx.Fmt.Coins(cash), "cost", ctx.Fmt.Coins(share)), at => new CommissionWorks(at, work)));
            else
                vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get("secondary.commission"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(share)), ActionKind.Primary, at => new CommissionWorks(at, work)));
            vm.Actions.Add(ActionVm.Checked(ctx, "give", s.Get("secondary.give"), s.Get("secondary.giveDetail", "amount", ctx.Fmt.Coins(share)), ActionKind.Secondary, at => new GiftSecondarySchool(at)));
        }

        // ---- while the district builds it ----

        private static void Building(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            DistrictBuildState st = SecondarySchoolRules.State(sim);
            vm.Subtitle = s.Get("secondary.buildingLine");
            vm.Lines.Add(LineVm.Header(s.Get("secondary.hdrBuilding")));
            vm.Lines.Add(Row(ctx, "secondary.readyIn", ctx.Fmt.Duration(st.ReadyAt - ctx.Now), Ready));
            vm.Lines.Add(Row(ctx, "secondary.paidBy", s.Get(st.Gifted ? "secondary.paidByYou" : "secondary.paidByTown", "amount", ctx.Fmt.Coins(st.Share)), Paid));
            vm.Lines.Add(Row(ctx, "secondary.willTeach", Plan(ctx, "secondary.teachValue"), Teach));
            vm.Lines.Add(Row(ctx, "secondary.willGo", s.Get("secondary.willGoValue", "yours", ctx.Fmt.Integer(Wanting(sim)), "old", ctx.Fmt.Integer(SecondarySchoolRules.CohortTeens(sim))), Goes));
            vm.Lines.Add(Row(ctx, "secondary.upkeepOnce", Plan(ctx, "secondary.upkeepValue"), Upkeep));
        }

        /// <summary>Teenagers of yours who would go once it is open (who can read, aged 14 to 17, in reach).</summary>
        private static int Wanting(Simulation sim)
        {
            long season = CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime);
            int n = 0;
            SecondaryDef d = SecondarySchoolRules.Def(sim);
            int per = sim.Config.Game.Population.LifeYearsPerSeason;
            foreach (Citizen c in sim.State.Citizens.Citizens)
            {
                int age = c.Ageless ? sim.Config.Game.Family.WifeAge : (int)((season - c.BornSeason) * per);
                if (c.Living && c.Education > 0 && c.Education < SecondarySchoolRules.Level && age >= d.AgeMin && age <= d.AgeMax && SecondarySchoolRules.Covered(sim, c)) n++;
            }
            return n;
        }

        // ---- the open school ----

        private static void Open(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            SecondaryDef d = SecondarySchoolRules.Def(sim);
            vm.Subtitle = s.Get("secondary.openLine");
            List<Citizen> enrolled = SecondarySchoolRules.Enrolled(sim);
            int old = SecondarySchoolRules.CohortTeens(sim);
            vm.Lines.Add(LineVm.Header(s.Get("secondary.hdrSchool")));
            vm.Lines.Add(Row(ctx, "secondary.teachers", s.Get("secondary.teachersValue", "n", ctx.Fmt.Integer(SecondarySchoolRules.Teachers(sim))), Teachers));
            vm.Lines.Add(Row(ctx, "secondary.pupils", s.Get("secondary.pupilsValue", "n", ctx.Fmt.Integer(enrolled.Count + old), "cap", ctx.Fmt.Integer(d.Capacity)), Pupils));
            vm.Lines.Add(Row(ctx, "secondary.old", s.Plural("secondary.oldValue", old), Old));
            vm.Lines.Add(Row(ctx, "secondary.finishing", ctx.Fmt.Integer(SecondarySchoolRules.FinishingThisSeason(sim)), Finishing));
            vm.Lines.Add(Row(ctx, "secondary.graduates", s.Plural("secondary.graduatesValue", SecondarySchoolRules.Graduates(sim)), Graduates));
            LineVm up = Row(ctx, "secondary.upkeep", s.Get("secondary.upkeepNow", "amount", ctx.Fmt.Coins(SecondarySchoolRules.Upkeep(sim))), Upkeep);
            Fixed condition = TreasuryRules.IsOpen(sim) ? TreasuryRules.State(sim).Condition[2] : Fixed.One;
            if (condition < TreasuryRules.Def(sim).EducationMinCondition) { up.Note = s.Get("secondary.unfunded"); up.NoteTone = Tone.Warn; }
            vm.Lines.Add(up);
            vm.Lines.Add(Row(ctx, "secondary.reach", s.Get("secondary.reachValue", "m", ctx.Fmt.Integer(d.Reach), "in", ctx.Fmt.Integer(HomesInReach(sim)), "of", ctx.Fmt.Integer(sim.State.Citizens.Households.Count)), Reach));
            vm.Lines.Add(LineVm.Header(s.Get("secondary.hdrGives")));
            long day = HouseholdRules.OutsideDayPay(sim), literate = day + Money.MulRate(day, SchoolRules.Def(sim).LiteratePremium), secondary = literate + Money.MulRate(literate, d.OutsideBoost);
            vm.Lines.Add(Row(ctx, "secondary.dayPay", s.Get("secondary.dayPayValue", "with", ctx.Fmt.Coins(secondary), "reading", ctx.Fmt.Coins(literate)), Pay));
            vm.Lines.Add(Row(ctx, "secondary.land", Plan(ctx, "secondary.landValue"), Land));
            ScholarSheet.AddStudents(ctx, vm); // spec 043 §3.7: above the roll, which is long
            if (enrolled.Count > 0) vm.Lines.Add(LineVm.Header(s.Get("secondary.hdrNow")));
            foreach (Citizen c in enrolled)
                vm.Lines.Add(new LineVm(TownWords.Name(ctx, c), null, Why, Pupil + c.Id) { Icon = TownWords.Portrait(ctx, c), Note = PupilNote(ctx, c), Opens = new SheetRequest("Citizen", c.Id) });
        }

        private static string PupilNote(ViewContext ctx, Citizen c)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            SecondaryDef d = SecondarySchoolRules.Def(sim);
            int to = SecondarySchoolRules.SeasonsToFinish(sim, c);
            string year = s.Get("secondary.pupilYear", "year", ctx.Fmt.Integer(c.SecondaryYears), "years", ctx.Fmt.Integer(d.Years));
            string age = ctx.Fmt.Integer(CitizenRules.Age(sim, c));
            return to < 0 ? s.Get("secondary.pupilTooOld", "age", age, "year", year) : s.Get("secondary.pupilNote", "age", age, "year", year, "left", s.Plural("secondary.finishIn", to));
        }

        private static int HomesInReach(Simulation sim)
        {
            int n = 0;
            foreach (Household x in sim.State.Citizens.Households) if (SecondarySchoolRules.HomeCovered(sim, x)) n++;
            return n;
        }

        /// <summary>The commission card's budget guard (spec 023 §3.7): what the school adds a season to Education and whether the town would be short.</summary>
        internal static void Guard(ViewContext ctx, ConfirmCardVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long added = SecondarySchoolRules.Upkeep(sim), needs = 0;
            for (int d = 0; d < TreasuryState.Departments; d++) needs += TreasuryRules.Needs(sim, d);
            long shortBy = System.Math.Max(0, needs + added - TreasuryRules.ExpectedIncome(sim));
            vm.Warning = s.Get("secondary.guardAdds", "amount", ctx.Fmt.Coins(added)) + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", ctx.Fmt.Coins(shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after)
        {
            var s = ctx.Strings;
            vm.Title = s.Get("secondary.cardTitle");
            vm.Subtitle = s.Get("civic.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), ctx.Fmt.Coins(sim.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("secondary.cardRow"), "− " + ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
        }
    }

    public static partial class WhyView
    {
        private static WhyVm SecondaryWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            SecondaryDef d = SecondarySchoolRules.Def(sim);
            if (id >= SecondarySheet.Pupil) return SecondaryPupilWhy(ctx, id - SecondarySheet.Pupil);
            WhyVm vm;
            switch ((int)id)
            {
                case SecondarySheet.Builds:
                    vm = New(ctx, "why.secondary.builds.title", Money(ctx, SecondarySchoolRules.Cost(sim)));
                    Row(vm, ctx, "why.secondary.builds.base", Money(ctx, d.Cost));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.secondary.builds.text");
                    return vm;
                case SecondarySheet.Share:
                    vm = New(ctx, "why.secondary.share.title", Money(ctx, SecondarySchoolRules.Share(sim)));
                    Row(vm, ctx, "why.secondary.share.whole", Money(ctx, SecondarySchoolRules.Cost(sim)));
                    Row(vm, ctx, "why.secondary.share.part", SecondarySheet.Whole(ctx, d.Share));
                    Text(vm, ctx, "why.secondary.share.text");
                    return vm;
                case SecondarySheet.Teach:
                case SecondarySheet.Teachers:
                    vm = New(ctx, "why.secondary.teachers.title", ctx.Fmt.Integer(SecondarySchoolRules.Teachers(sim)));
                    Row(vm, ctx, "why.secondary.teachers.per", ctx.Fmt.Integer(d.PupilsPerTeacher));
                    Row(vm, ctx, "why.secondary.teachers.min", ctx.Fmt.Integer(d.MinTeachers));
                    Text(vm, ctx, "why.secondary.teachers.text");
                    return vm;
                case SecondarySheet.Goes:
                    vm = New(ctx, "why.secondary.goes.title", s.Get("secondary.goesValue", "min", ctx.Fmt.Integer(d.AgeMin), "max", ctx.Fmt.Integer(d.AgeMax)));
                    Text(vm, ctx, "why.secondary.goes.text", "min", ctx.Fmt.Integer(d.AgeMin), "max", ctx.Fmt.Integer(d.AgeMax));
                    return vm;
                case SecondarySheet.Upkeep:
                    vm = New(ctx, "why.secondary.upkeep.title", Money(ctx, SecondarySchoolRules.Upkeep(sim)));
                    Row(vm, ctx, "why.secondary.upkeep.base", Money(ctx, d.Upkeep));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.secondary.upkeep.text");
                    return vm;
                case SecondarySheet.Pay:
                    long day = Sim.Core.People.HouseholdRules.OutsideDayPay(sim), lit = day + Sim.Core.Finance.Money.MulRate(day, SchoolRules.Def(sim).LiteratePremium);
                    vm = New(ctx, "why.secondary.pay.title", Money(ctx, lit + Sim.Core.Finance.Money.MulRate(lit, d.OutsideBoost)));
                    Row(vm, ctx, "why.secondary.pay.plain", Money(ctx, day));
                    Row(vm, ctx, "why.secondary.pay.literate", Money(ctx, lit));
                    Row(vm, ctx, "why.secondary.pay.secondary", Money(ctx, lit + Sim.Core.Finance.Money.MulRate(lit, d.OutsideBoost)));
                    Text(vm, ctx, "why.secondary.pay.text", "boost", SecondarySheet.Whole(ctx, d.OutsideBoost));
                    return vm;
                case SecondarySheet.Land:
                    vm = New(ctx, "why.secondary.land.title", "+" + SecondarySheet.Whole(ctx, d.LandValue));
                    Text(vm, ctx, "why.secondary.land.text", "m", ctx.Fmt.Integer(d.Reach), "land", SecondarySheet.Whole(ctx, d.LandValue));
                    return vm;
                case SecondarySheet.Cash:
                    vm = New(ctx, "why.civic.cash.title", Money(ctx, sim.State.Treasury.Cash));
                    Text(vm, ctx, "why.civic.cash.text");
                    return vm;
                case SecondarySheet.Ready:
                    vm = New(ctx, "why.secondary.ready.title", ctx.Fmt.Duration(SecondarySchoolRules.State(sim).ReadyAt - ctx.Now));
                    Row(vm, ctx, "why.secondary.ready.hours", ctx.Fmt.Integer(d.BuildHours));
                    Text(vm, ctx, "why.secondary.ready.text");
                    return vm;
                case SecondarySheet.Paid:
                    vm = New(ctx, "why.secondary.paid.title", Money(ctx, SecondarySchoolRules.State(sim).Share));
                    Text(vm, ctx, SecondarySchoolRules.State(sim).Gifted ? "why.secondary.paid.you" : "why.secondary.paid.town");
                    return vm;
                case SecondarySheet.Pupils:
                    return SecondaryPupilsWhy(ctx);
                case SecondarySheet.Old:
                    vm = New(ctx, "why.secondary.old.title", ctx.Fmt.Integer(SecondarySchoolRules.CohortTeens(sim)));
                    Row(vm, ctx, "why.secondary.old.people", ctx.Fmt.Integer(Sim.Core.Town.CohortRules.People(sim)));
                    Row(vm, ctx, "why.secondary.old.share", SecondarySheet.Whole(ctx, sim.Config.Game.Township.Cohort.TeenShare));
                    Text(vm, ctx, "why.secondary.old.text");
                    return vm;
                case SecondarySheet.Finishing:
                    vm = New(ctx, "why.secondary.finishing.title", ctx.Fmt.Integer(SecondarySchoolRules.FinishingThisSeason(sim)));
                    Text(vm, ctx, "why.secondary.finishing.text", "years", ctx.Fmt.Integer(d.Years));
                    return vm;
                case SecondarySheet.Graduates:
                    vm = New(ctx, "why.secondary.graduates.title", ctx.Fmt.Integer(SecondarySchoolRules.Graduates(sim)));
                    Text(vm, ctx, "why.secondary.graduates.text");
                    return vm;
                case SecondarySheet.Reach:
                    vm = New(ctx, "why.secondary.reach.title", s.Get("civic.reachShort", "m", ctx.Fmt.Integer(d.Reach)));
                    Text(vm, ctx, "why.secondary.reach.text");
                    return vm;
                default:
                    vm = New(ctx, "why.secondary.status.title", s.Get("secondary.title"));
                    Text(vm, ctx, "why.secondary.status.text");
                    return vm;
            }
        }

        private static WhyVm SecondaryPupilsWhy(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            SecondaryDef d = SecondarySchoolRules.Def(sim);
            int yours = SecondarySchoolRules.Wanting(sim, CitizenRules.SeasonOf(sim, ctx.Now)).Count, taken = SecondarySchoolRules.Enrolled(sim).Count, old = SecondarySchoolRules.CohortTeens(sim);
            WhyVm vm = New(ctx, "why.secondary.pupils.title", ctx.Fmt.Integer(taken + old));
            Row(vm, ctx, "why.secondary.pupils.yours", ctx.Fmt.Integer(yours));
            Row(vm, ctx, "why.secondary.pupils.old", ctx.Fmt.Integer(old));
            Row(vm, ctx, "why.secondary.pupils.places", ctx.Fmt.Integer(d.Capacity));
            Text(vm, ctx, "why.secondary.pupils.text", "min", ctx.Fmt.Integer(d.AgeMin), "max", ctx.Fmt.Integer(d.AgeMax));
            Text(vm, ctx, "why.secondary.pupils.full");
            Text(vm, ctx, "why.secondary.pupils.whole", "years", ctx.Fmt.Integer(d.Years));
            return vm;
        }

        private static WhyVm SecondaryPupilWhy(ViewContext ctx, long citizenId)
        {
            Simulation sim = ctx.Sim;
            SecondaryDef d = SecondarySchoolRules.Def(sim);
            Citizen c = sim.State.Citizens.Citizen(citizenId);
            if (c == null) return New(ctx, "why.secondary.status.title", ctx.Strings.Get("secondary.title"));
            int to = SecondarySchoolRules.SeasonsToFinish(sim, c);
            WhyVm vm = New(ctx, "why.secondary.pupil.title", ctx.Strings.Get("secondary.pupilYear", "year", ctx.Fmt.Integer(c.SecondaryYears), "years", ctx.Fmt.Integer(d.Years)), "name", TownWords.Name(ctx, c));
            Row(vm, ctx, "why.secondary.pupil.age", ctx.Fmt.Integer(CitizenRules.Age(sim, c)));
            Row(vm, ctx, "why.secondary.pupil.years", ctx.Strings.Get("secondary.pupilYear", "year", ctx.Fmt.Integer(c.SecondaryYears), "years", ctx.Fmt.Integer(d.Years)));
            Text(vm, ctx, to < 0 ? "why.secondary.pupil.tooOld" : "why.secondary.pupil.text", "years", ctx.Fmt.Integer(d.Years), "left", ctx.Strings.Plural("secondary.finishIn", System.Math.Max(0, to)));
            return vm;
        }
    }
}
