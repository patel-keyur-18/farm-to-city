using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>Your people's sources (spec 014 §7): the town's happiness and work, a household's money and needs, a citizen's age and health.</summary>
    public static partial class WhyView
    {
        private static WhyVm TownHappiness(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.townHappiness.title", Num(ctx, HappinessRules.Town(sim)));
            foreach (Household x in sim.State.Citizens.Households)
                vm.Rows.Add(new WhyRowVm(TownWords.Household(ctx, x, sim.State.Citizens.Households), Num(ctx, x.Happiness)));
            if (Sim.Core.Town.TitleRules.Happiness(sim) > 0) vm.Rows.Add(new WhyRowVm(ctx.Strings.Get("why.title.inEvery", "title", TitleSheet.HeldName(ctx)), "+" + ctx.Fmt.Integer(Sim.Core.Town.TitleRules.Happiness(sim)))); // spec 053 §3.4
            if (Sim.Core.Town.CouncilRules.Loss(sim) > 0) Row(vm, ctx, "why.townHappiness.protest", "−" + ctx.Fmt.Integer(Sim.Core.Town.CouncilRules.Loss(sim)), "n", ctx.Fmt.Integer(Sim.Core.Town.CouncilRules.Loss(sim))); // spec 041 §3.10: counted in every family's figure above
            Text(vm, ctx, "why.townHappiness.mean");
            vm.Footnote = ctx.Strings.Get("why.townHappiness.lesson");
            return vm;
        }

        private static WhyVm Employment(ViewContext ctx, long id)
        {
            WhyVm vm = New(ctx, "why.employment.title", Pct(ctx, HouseholdRules.EmploymentRate(ctx.Sim)));
            Text(vm, ctx, "why.employment.what");
            Row(vm, ctx, "why.employment.outside", Money(ctx, HouseholdRules.OutsideDayPay(ctx.Sim)));
            vm.Footnote = ctx.Strings.Get("why.employment.lesson");
            return vm;
        }

        private static Household HouseholdOf(ViewContext ctx, long id) { return ctx.Sim.State.Citizens.Household(id); }

        private static WhyVm HouseholdIncome(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Household x = HouseholdOf(ctx, id);
            WhyVm vm = New(ctx, "why.householdIncome.title", Money(ctx, x.Income));
            bool hut = HouseholdRules.InHut(sim, x);
            foreach (long m in x.Members)
            {
                Citizen c = sim.State.Citizens.Citizen(m);
                if (c.Job == CitizenJob.Hand && sim.State.People.Hand(c.HandId) is Hand h && h.Contract == ContractState.Active)
                {
                    Row(vm, ctx, "why.householdIncome.wage", Money(ctx, h.Wage), "name", TownWords.First(ctx, c));
                    if (hut) Row(vm, ctx, "why.householdIncome.remit", "−" + Money(ctx, Sim.Core.Finance.Money.MulRate(h.Wage, sim.Config.Game.Population.RemitShare)));
                }
                else if (c.Job == CitizenJob.Business && c.Employer == HiringRules.HoldingPlace && sim.State.Businesses?.Holding is Sim.Core.Business.Holding boss)
                    Row(vm, ctx, "why.householdIncome.general", Money(ctx, boss.Wage), "name", TownWords.First(ctx, c));
                else if (c.Job == CitizenJob.Business && sim.State.Businesses?.Find(c.Employer) is Sim.Core.Business.Business b)
                {
                    Sim.Core.Definitions.BusinessTypeDef t = Sim.Core.Business.BusinessRules.TypeOf(sim, b);
                    long topUp = Sim.Core.Town.ScholarshipRules.TopUp(sim, c, b);
                    long trained = Sim.Core.Town.ScholarshipRules.ScholarPay(sim, c, b) - topUp;
                    Row(vm, ctx, "why.householdIncome.business", Money(ctx, b.Crewed != null && b.Crewed.Members.Contains(c.Id) ? Sim.Core.Business.CrewRules.PostWage(sim, t) : trained > 0 ? trained : Sim.Core.Business.BusinessRules.Wage(sim, t)), "name", TownWords.First(ctx, c),
                        "business", BusinessWords.InSentence(ctx, t));
                    if (topUp > 0) Row(vm, ctx, "why.householdIncome.topUp", Money(ctx, topUp), "name", TownWords.First(ctx, c));
                }
                else if (c.Job == CitizenJob.Machine && sim.State.People.Workers.Find(w => w.CitizenId == c.Id && Sim.Core.Equipment.OperatorRules.IsPlace(w.Place)) is Worker op)
                    Row(vm, ctx, "why.householdIncome.operator", Money(ctx, op.Wage), "name", TownWords.First(ctx, c));
                else if (Sim.Core.Town.ScholarshipRules.IsNurse(sim, c))
                    Row(vm, ctx, "why.householdIncome.nurse", Money(ctx, Sim.Core.Town.ScholarshipRules.NurseWage(sim)), "name", TownWords.First(ctx, c));
                else if (HouseholdRules.WorksOutside(sim, c))
                    Row(vm, ctx, c.Literate && SchoolRules.On(sim) ? "why.householdIncome.outsideLiterate" : "why.householdIncome.outside",
                        Money(ctx, SchoolRules.WithPremium(sim, c, HouseholdRules.OutsideSeasonPay(sim))), "name", TownWords.First(ctx, c));
            }
            vm.Footnote = ctx.Strings.Get("why.householdIncome.lesson");
            return vm;
        }

        private static WhyVm HouseholdBudget(ViewContext ctx, long id)
        {
            Household x = HouseholdOf(ctx, id);
            WhyVm vm = New(ctx, "why.householdBudget.title", Money(ctx, x.Income));
            Text(vm, ctx, "why.householdBudget.engel");
            foreach (PieSliceVm p in HouseholdSheet.Pie(ctx, x)) vm.Rows.Add(new WhyRowVm(p.Label + " · " + ctx.Fmt.Integer(p.Percent) + "%", p.Value));
            if (x.Food < x.FoodNeed) Row(vm, ctx, "why.householdBudget.short", Money(ctx, x.FoodNeed));
            vm.Footnote = ctx.Strings.Get("why.householdBudget.lesson");
            return vm;
        }

        private static WhyVm HouseholdSavings(ViewContext ctx, long id)
        {
            Household x = HouseholdOf(ctx, id);
            WhyVm vm = New(ctx, "why.householdSavings.title", Money(ctx, x.Savings));
            Row(vm, ctx, "why.householdSavings.saved", Money(ctx, x.Saved));
            Text(vm, ctx, "why.householdSavings.first");
            vm.Footnote = ctx.Strings.Get("why.householdSavings.lesson");
            return vm;
        }

        private static WhyVm HouseholdRent(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Household x = HouseholdOf(ctx, id);
            WhyVm vm = New(ctx, "why.householdRent.title", HouseholdSheet.RentText(ctx, x));
            if (HouseholdRules.InHut(sim, x)) Text(vm, ctx, "why.householdRent.hut");
            else if (x.Rent == 0) Text(vm, ctx, "why.householdRent.inKind");
            else
            {
                Row(vm, ctx, "why.householdRent.season", Money(ctx, x.LeaseRent));
                Row(vm, ctx, "why.householdRent.market", Money(ctx, LeaseRules.MarketRentFor(sim, x)));
                Text(vm, ctx, "why.householdRent.parts", "parts", LeaseViews.Parts(ctx, x));
                if (x.Flat == 0 && sim.State.Land.FindBuilding(x.HomeId)?.Pucca == true) Text(vm, ctx, "why.householdRent.pucca"); // US-152
                int floor = sim.State.Land.FindBuilding(x.HomeId) is Sim.Core.Land.Building let ? Sim.Core.Town.FlatRules.Floor(let, x.Flat) : 0;
                if (floor == 1) Text(vm, ctx, "why.householdRent.first"); // US-303: the first floor's row
                if (floor == 3) Text(vm, ctx, "why.householdRent.third"); // spec 047 §3.3: under the roof
                if (x.RentCut > 0) Row(vm, ctx, "why.householdRent.cut", Money(ctx, x.RentCut));
                Text(vm, ctx, LeaseRules.SeasonsLeft(sim, x) <= 1 ? "why.householdRent.lease" : "why.householdRent.leaseMany", "n", ctx.Fmt.Integer(LeaseRules.SeasonsLeft(sim, x)),
                    "cap", ctx.Fmt.Integer(sim.Config.Game.Population.MaxRise.MulRatio(100, 1).RoundToLong()), "pct", ctx.Fmt.Integer(sim.Config.Game.Population.BurdenLimit.MulRatio(100, 1).RoundToLong()));
                Text(vm, ctx, "why.householdRent.how");
                Text(vm, ctx, "why.householdRent.leave", "n", ctx.Fmt.Integer(sim.Config.Game.Population.RentBehindSeasons));
            }
            vm.Footnote = ctx.Strings.Get("why.householdRent.lesson");
            return vm;
        }

        private static WhyVm HouseholdHome(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Household x = HouseholdOf(ctx, id);
            WhyVm vm = New(ctx, "why.householdHome.title", FlatViews.Where(ctx, x));
            Row(vm, ctx, "why.householdHome.room", ctx.Strings.Get("why.householdHome.roomValue", "n", ctx.Fmt.Integer(x.Members.Count), "cap", ctx.Fmt.Integer(HappinessRules.Capacity(sim, x))));
            Row(vm, ctx, "household.rent", HouseholdSheet.RentText(ctx, x));
            vm.Footnote = ctx.Strings.Get("why.householdHome.lesson");
            return vm;
        }

        private static WhyVm HouseholdHappiness(ViewContext ctx, long id)
        {
            PopulationDefs p = ctx.Sim.Config.Game.Population;
            Household x = HouseholdOf(ctx, id);
            WhyVm vm = New(ctx, "why.householdHappiness.title", Num(ctx, x.Happiness));
            Row(vm, ctx, "needs.survival", Pct(ctx, x.Survival));
            Row(vm, ctx, "needs.security", Pct(ctx, x.Security));
            Row(vm, ctx, "needs.belonging", Pct(ctx, x.Belonging));
            Row(vm, ctx, "needs.growth", Pct(ctx, x.Growth));
            Text(vm, ctx, "why.householdHappiness.weights", "a", Pct(ctx, p.SurvivalWeight), "b", Pct(ctx, p.SecurityWeight), "c", Pct(ctx, p.BelongingWeight), "d", Pct(ctx, p.GrowthWeight));
            Text(vm, ctx, "why.householdHappiness.gate", "gate", Pct(ctx, p.Gate));
            if (Sim.Core.Town.TitleRules.Happiness(ctx.Sim) > 0) vm.Rows.Add(new WhyRowVm(TitleSheet.HeldName(ctx), "+" + ctx.Fmt.Integer(Sim.Core.Town.TitleRules.Happiness(ctx.Sim)))); // spec 053 §3.4
            if (Sim.Core.Town.CouncilRules.Loss(ctx.Sim) > 0) Row(vm, ctx, "why.householdHappiness.protest", "−" + ctx.Fmt.Integer(Sim.Core.Town.CouncilRules.Loss(ctx.Sim))); // a protest under a hostile council
            // Moving out (§3.10): what keeps a family here, and how close this one is to leaving.
            if (x.LowSeasons > 0) Row(vm, ctx, "why.householdHappiness.low", ctx.Strings.Get("why.householdHappiness.lowValue", "n", ctx.Fmt.Integer(x.LowSeasons), "of", ctx.Fmt.Integer(p.LeaveSeasons)), "below", ctx.Fmt.Integer(p.LeaveBelow));
            Text(vm, ctx, "why.householdHappiness.leave", "below", ctx.Fmt.Integer(p.LeaveBelow), "n", ctx.Fmt.Integer(p.LeaveSeasons));
            vm.Footnote = ctx.Strings.Get("why.householdHappiness.lesson");
            return vm;
        }

        private static WhyVm CitizenAge(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            PopulationDefs p = sim.Config.Game.Population;
            Citizen c = sim.State.Citizens.Citizen(id);
            WhyVm vm = New(ctx, "why.citizenAge.title", ctx.Fmt.Integer(CitizenRules.Age(sim, c)));
            Text(vm, ctx, "why.citizenAge.season", "n", ctx.Fmt.Integer(p.LifeYearsPerSeason));
            Text(vm, ctx, "why.citizenAge.stages", "adult", ctx.Fmt.Integer(p.AdultFrom), "elder", ctx.Fmt.Integer(p.ElderFrom));
            Text(vm, ctx, "why.citizenAge.retire", "age", ctx.Fmt.Integer(p.RetireAge));
            vm.Footnote = ctx.Strings.Get("why.citizenAge.lesson");
            return vm;
        }

        private static WhyVm CitizenHealth(ViewContext ctx, long id)
        {
            Citizen c = ctx.Sim.State.Citizens.Citizen(id);
            WhyVm vm = New(ctx, "why.citizenHealth.title", ctx.Rating(c.Health));
            Text(vm, ctx, "why.citizenHealth.food");
            Text(vm, ctx, "why.citizenHealth.later");
            return vm;
        }

        private static WhyVm CitizenWork(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Citizen c = sim.State.Citizens.Citizen(id);
            WhyVm vm = New(ctx, "why.citizenJob.title", TownWords.Job(ctx, c));
            if (c.Job == CitizenJob.Business)
            {
                Sim.Core.Business.Business b = sim.State.Businesses?.Find(c.Employer);
                Worker w = b == null ? null : sim.State.People.Workers.Find(x => x.CitizenId == c.Id && x.Place == b.Id);
                if (w != null) Row(vm, ctx, "why.citizenJob.wage", Money(ctx, w.Wage));
                else if (c.Employer == HiringRules.HoldingPlace && sim.State.Businesses?.Holding is Sim.Core.Business.Holding head) Row(vm, ctx, "why.citizenJob.wage", Money(ctx, head.Wage));
                Text(vm, ctx, "why.citizenJob.business");
            }
            else if (Sim.Core.Town.ScholarshipRules.Of(sim, c.Id) != null) Text(vm, ctx, "why.citizenJob.scholar");
            else if (Sim.Core.Town.CollegeRules.Studying(c)) Text(vm, ctx, "why.citizenJob.college");
            else if (HouseholdRules.WorksOutside(sim, c))
            {
                Row(vm, ctx, "why.citizenJob.outside", Money(ctx, SchoolRules.WithPremium(sim, c, HouseholdRules.OutsideDayPay(sim))));
                if (c.Literate && SchoolRules.On(sim)) Text(vm, ctx, "why.citizenJob.literate", "pct", ctx.Fmt.Percent(SchoolRules.Def(sim).LiteratePremium));
                Text(vm, ctx, "why.citizenJob.hire");
            }
            else Text(vm, ctx, HouseholdRules.IsChild(sim, c) ? "why.citizenJob.child" : "why.citizenJob.elder");
            return vm;
        }

        private static WhyVm HandHome(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Citizen me = sim.State.Citizens.OfHand(id);
            Household x = sim.State.Citizens.Household(me.HouseholdId);
            WhyVm vm = New(ctx, "why.handHome.title", TownWords.Home(ctx, x.HomeId));
            if (HouseholdRules.InHut(sim, x)) Row(vm, ctx, "why.handHome.remit", Pct(ctx, sim.Config.Game.Population.RemitShare), "village", TownWords.Village(ctx, me) ?? "");
            else
            {
                Text(vm, ctx, "why.handHome.family");
                Hand h = sim.State.People.Hand(id);
                if (h != null) Row(vm, ctx, "why.handHome.house", Money(ctx, MigrationRules.HousingInKind(sim, h)));
            }
            return vm;
        }
    }
}
