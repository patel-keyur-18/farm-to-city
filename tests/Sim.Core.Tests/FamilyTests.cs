using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Progress;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-292 (spec 035, ADR 0213): Dadi's match, the wedding, the ageless wife, her hours and the living-cost scale.</summary>
    public class FamilyTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static long Season(Simulation sim) { return CitizenRules.SeasonOf(sim, Now(sim)); }

        private static Simulation Hamlet()
        {
            Simulation sim = Start();
            Ok(sim, new NameTown(Now(sim), "Ravi", "Kesarpur"));
            EquipmentTests.Era(sim, "hamlet");
            return sim;
        }

        private static Simulation Married(string bride = "Sita")
        {
            Simulation sim = Hamlet();
            Ok(sim, new Marry(Now(sim), bride));
            return sim;
        }

        private static void Burn(Simulation sim, long keep)
        {
            long burn = sim.State.Ledger.Cash - keep;
            sim.State.Ledger.Post(Now(sim), sim.Period, "test.burn", null, new Posting(Account.SeedsAndPlanting, burn), new Posting(Account.Cash, -burn));
        }

        /// <summary>A baby of hers, born this season, in the founder's household (US-293 makes them by births).</summary>
        private static Citizen Baby(Simulation sim, Citizen mother)
        {
            CitizensState s = sim.State.Citizens;
            var c = new Citizen { Id = s.NextCitizenId++, Female = false, BornSeason = Season(sim), Health = Fixed.One, Mother = mother.Id, HouseholdId = s.Family.Id };
            s.Citizens.Add(c);
            s.Family.Members.Add(c.Id);
            return c;
        }

        // AC-1: refused in the Homestead; in the Hamlet the match is due, Not yet pays nothing and brings it back 4 closes later, and Hold pays
        // 30,000 × the index to 5295 and makes an ageless wife in the founder's household.
        [Test]
        public void Wedding()
        {
            Simulation sim = Start();
            Ok(sim, new NameTown(Now(sim), "Ravi", "Kesarpur"));
            Assert.That(FamilyRules.MatchDue(sim), Is.False, "the Homestead");
            Assert.That(sim.Execute(new Marry(Now(sim), "Sita")).Reason, Is.EqualTo(RejectReason.EraLocked));
            Assert.That(sim.Execute(new NotYet(Now(sim))).Reason, Is.EqualTo(RejectReason.NotOffered));
            EquipmentTests.Era(sim, "hamlet");
            Assert.That(FamilyRules.MatchDue(sim), Is.True, "Dadi's page and the card, once the Hamlet comes");

            long cash = sim.State.Ledger.Cash, season = Season(sim);
            Ok(sim, new NotYet(Now(sim)));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash), "Not yet pays nothing");
            Assert.That(FamilyRules.MatchDue(sim), Is.False);
            Assert.That(sim.State.Farm.Founder.MatchAgainSeason, Is.EqualTo(season + 4), "a game year later");
            Assert.That(sim.Execute(new NotYet(Now(sim))).Reason, Is.EqualTo(RejectReason.NotOffered), "nothing to put off");
            long S = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((season + 4) * S - 60);
            Assert.That(FamilyRules.MatchDue(sim), Is.False, "not before the fourth close");
            sim.AdvanceTo((season + 4) * S + 60);
            Assert.That(FamilyRules.MatchDue(sim), Is.True, "again after four closes");

            Assert.That(sim.Execute(new Marry(Now(sim), "S")).Reason, Is.EqualTo(RejectReason.InvalidName), "spec 034's name rules");
            long cost = MarketRules.Indexed(sim, 30_000 * Coin);
            Burn(sim, cost - 1);
            Assert.That(sim.Execute(new Marry(Now(sim), "Sita")).Reason, Is.EqualTo(RejectReason.InsufficientFunds), "a coin short: no loan, no overdraft");
            CreditKit.AddCash(sim, 1);
            long weddings = sim.State.Ledger.Balance(Account.Weddings);
            cash = sim.State.Ledger.Cash;
            Ok(sim, new Marry(Now(sim), " Sita "));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - cost));
            Assert.That(sim.State.Ledger.Balance(Account.Weddings) - weddings, Is.EqualTo(cost), "5295 Weddings");
            Citizen wife = FamilyRules.Wife(sim);
            Assert.That((wife.GivenName, wife.Female, wife.Ageless, wife.FamilyWork), Is.EqualTo(("Sita", true, true, FamilyWork.Fields)));
            Assert.That(sim.State.Citizens.Family.Members, Is.EqualTo(new[] { wife.Id }));
            Assert.That(sim.State.Citizens.InFamily(wife), Is.True);
            Assert.That(sim.State.Farm.Founder.WantChild, Is.True, "the wish on (§3.5)");
            FounderMarried e = sim.PendingEvents.OfType<FounderMarried>().Single();
            Assert.That((e.Wife, e.Cost, e.Village), Is.EqualTo((wife.Id, cost, wife.Village)));
            Assert.That(FamilyRules.MatchDue(sim), Is.False);
            Assert.That(sim.Execute(new Marry(Now(sim), "Gita")).Reason, Is.EqualTo(RejectReason.AlreadyMarried));
            Assert.That(sim.Execute(new NotYet(Now(sim))).Reason, Is.EqualTo(RejectReason.AlreadyMarried));
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-9: the family is in the population and literacy, never in the era gates' households, town happiness, the basket, the hiring
        // board or the labourer draw; the employment rate counts her work on your fields.
        [Test]
        public void Counting()
        {
            Simulation sim = Hamlet();
            int people = sim.State.Citizens.Population, households = EraRules.Households(sim);
            SchoolRules.Literacy(sim, out int literate, out int counted);
            Fixed happiness = HappinessRules.Town(sim), eaters = HouseholdRules.Eaters(sim);
            int labourers = PeopleRules.TownLabourers(sim).Count, candidates = HiringRules.TownCandidates(sim, 0).Count;
            Ok(sim, new Marry(Now(sim), "Sita"));
            Citizen wife = FamilyRules.Wife(sim);
            Assert.That(sim.State.Citizens.Population, Is.EqualTo(people + 1), "Your people");
            SchoolRules.Literacy(sim, out int literate2, out int counted2);
            Assert.That((literate2, counted2), Is.EqualTo((literate, counted + 1)), "counted in literacy");
            Assert.That(EraRules.Households(sim), Is.EqualTo(households), "not one of the gates' households");
            Assert.That(sim.State.Citizens.Households.Contains(sim.State.Citizens.Family), Is.False);
            Assert.That(HappinessRules.Town(sim), Is.EqualTo(happiness), "not in town happiness");
            Assert.That(HouseholdRules.Eaters(sim), Is.EqualTo(eaters), "eats through your living costs, not the basket");
            Assert.That(HouseholdRules.WorksOutside(sim, wife), Is.False);
            Assert.That(PeopleRules.TownLabourers(sim).Count, Is.EqualTo(labourers), "not in the labourer draw");
            Assert.That(HiringRules.TownCandidates(sim, 0).Count, Is.EqualTo(candidates), "not on the hiring board");
            Assert.That(HouseholdRules.EmploymentRate(sim), Is.EqualTo(Fixed.One), "her work on your fields is a town job");
            wife.FamilyWork = FamilyWork.Home;
            Assert.That(HouseholdRules.EmploymentRate(sim), Is.EqualTo(Fixed.Zero), "at home: no job");
        }

        // AC-10: the wife never ages or dies; the founder stays outside the citizens.
        [Test]
        public void Ageless()
        {
            Simulation sim = Married();
            Citizen wife = FamilyRules.Wife(sim);
            int wifeAge = sim.Config.Game.Family.WifeAge;
            Assert.That(CitizenRules.Age(sim, wife), Is.EqualTo(wifeAge));
            sim.AdvanceTo(Now(sim) + 3 * sim.Clock.SecondsPerSeason);
            Assert.That(CitizenRules.Age(sim, wife), Is.EqualTo(wifeAge), "three closes later, the same age");
            Assert.That(PopulationRules.DeathChance(sim, wife), Is.EqualTo(Fixed.Zero));
            Assert.That(wife.Living, Is.True);
            Assert.That(sim.State.Citizens.Citizens.Any(c => c.Id == Citizen.FounderId), Is.False, "the founder is not a citizen (ADR 0003)");
        }

        // AC-11: an unmarried town hashes as schema 27's code hashed it (the schema-27 fixture's pin, computed then), and the family's content
        // changes nothing until it is used; Not yet and the wedding are part of the state.
        [Test]
        public void OldTownHashUnchanged()
        {
            string file = TestContent.TestFile("saves") + "/schema27-home.ftc";
            Saves.LoadResult old = Saves.SaveCodec.Read(System.IO.File.ReadAllBytes(file), SaveTests.Config(), 3);
            string pin = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.ChangeExtension(file, ".json"))).RootElement.GetProperty("Hash").GetString();
            Assert.That("0x" + old.State.ComputeHash().ToString("X16"), Is.EqualTo(pin), "the hash schema 27 gave this town");

            GameDefs without = Game();
            without.Family = null;
            Simulation a = Start(), b = Start(without);
            foreach (Simulation x in new[] { a, b })
            {
                Ok(x, new NameTown(Now(x), "Ravi", "Kesarpur"));
                EquipmentTests.Era(x, "hamlet");
                x.AdvanceTo(Now(x) + 6 * 3600);
            }
            Assert.That(a.State.ComputeHash(), Is.EqualTo(b.State.ComputeHash()), "the family's content alone changes nothing");
            ulong before = a.State.ComputeHash();
            Ok(a, new NotYet(Now(a)));
            Assert.That(a.State.ComputeHash(), Is.Not.EqualTo(before), "Not yet is part of the state");
            before = a.State.ComputeHash();
            Ok(a, new Marry(Now(a), "Sita"));
            Assert.That(a.State.ComputeHash(), Is.Not.EqualTo(before), "so is the wedding");
        }

        // AC-2: on our fields she adds 4 h × nutrition to Care's supply (2 h with a baby under 1), at home none; the day-labour share takes
        // the founder's hours only.
        [Test]
        public void WifeHours()
        {
            Simulation sim = Hamlet();
            Ok(sim, new SetLabourSplit(Now(sim), 50));
            Fixed founder = FounderRules.FieldHours(sim), care = PeopleRules.CareSupply(sim), n = FounderRules.Nutrition(sim);
            Ok(sim, new Marry(Now(sim), "Sita"));
            Citizen wife = FamilyRules.Wife(sim);
            Assert.That(FounderRules.FieldHours(sim), Is.EqualTo(founder), "the day-labour share takes his hours only");
            Assert.That(PeopleRules.CareSupply(sim), Is.EqualTo(care + Fixed.FromInt(4) * n));
            Baby(sim, wife);
            Assert.That(FamilyRules.Nursing(sim, wife), Is.True);
            Assert.That(PeopleRules.CareSupply(sim), Is.EqualTo(care + Fixed.FromInt(2) * n), "2 h while her youngest is under 1");
            wife.FamilyWork = FamilyWork.Home;
            Assert.That(PeopleRules.CareSupply(sim), Is.EqualTo(care), "Home only: none");
        }

        // AC-3: living costs at a close are the plan's cost × the scale (1 + 0.5 an adult + 0.3 a child) × the index; the food allowance follows.
        [Test]
        public void LivingScale()
        {
            Simulation sim = Hamlet();
            FounderState f = sim.State.Farm.Founder;
            DietPlanDef plan = sim.Config.Game.Farm.DietPlans[f.DietPlan];
            Fixed allowance = FounderRules.AllowanceRate(sim, plan);
            Assert.That(FamilyRules.LivingCost(sim, f.DietPlan), Is.EqualTo(MarketRules.Indexed(sim, plan.CostPerSeason)), "no family: as before");
            Ok(sim, new Marry(Now(sim), "Sita"));
            Assert.That(FamilyRules.ScalePct(sim), Is.EqualTo(150));
            Assert.That(FamilyRules.LivingCost(sim, f.DietPlan), Is.EqualTo(MarketRules.Indexed(sim, plan.CostPerSeason * 150 / 100)));
            Assert.That(FounderRules.AllowanceRate(sim, plan), Is.EqualTo(allowance.MulRatio(150, 100)));
            Baby(sim, FamilyRules.Wife(sim));
            Assert.That(FamilyRules.ScalePct(sim), Is.EqualTo(180), "1 + 0.5 + 0.3");

            long expect = FamilyRules.LivingCost(sim, f.DietPlan);
            sim.AdvanceTo((Season(sim) + 1) * sim.Clock.SecondsPerSeason + 60);
            ObligationPaid paid = sim.PendingEvents.OfType<ObligationPaid>().Single(o => o.Kind == "Living");
            Assert.That(paid.Amount, Is.EqualTo(expect), "the next season's living paid at the close, at the scale");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
