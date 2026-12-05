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

        private static Simulation Hamlet(GameDefs game = null)
        {
            Simulation sim = Start(game);
            Ok(sim, new NameTown(Now(sim), "Ravi", "Kesarpur"));
            EquipmentTests.Era(sim, "hamlet");
            return sim;
        }

        private static Simulation Married(string bride = "Sita", GameDefs game = null)
        {
            Simulation sim = Hamlet(game);
            Ok(sim, new Marry(Now(sim), bride));
            return sim;
        }

        private static void Burn(Simulation sim, long keep)
        {
            long burn = sim.State.Ledger.Cash - keep;
            sim.State.Ledger.Post(Now(sim), sim.Period, "test.burn", null, new Posting(Account.SeedsAndPlanting, burn), new Posting(Account.Cash, -burn));
        }

        /// <summary>Content with <c>birthChance</c> set (and, if given, every home's <c>familyRoom</c>).</summary>
        private static GameDefs Births(string chance, int room = 0)
        {
            return Game((f, j) =>
            {
                if (f == "founder.json") j = j.Replace("\"birthChance\": 0.35", "\"birthChance\": " + chance);
                if (f == "buildings.json" && room > 0) j = j.Replace("\"familyRoom\": 4,", "\"familyRoom\": " + room + ",");
                return j;
            });
        }

        /// <summary>Content with the family's <c>birthChance</c>, every home's room and spec 014's <c>marriageChance</c> set.</summary>
        private static GameDefs Family(string birth, int room, string marriage)
        {
            return Game((f, j) =>
            {
                if (f == "founder.json") j = j.Replace("\"birthChance\": 0.35", "\"birthChance\": " + birth);
                if (f == "buildings.json" && room > 0) j = j.Replace("\"familyRoom\": 4,", "\"familyRoom\": " + room + ",");
                if (f == "population.json") j = j.Replace("\"marriageChance\": 0.25", "\"marriageChance\": " + marriage);
                return j;
            });
        }

        /// <summary>A grown child of the founder and his wife, <paramref name="age"/> now, at home.</summary>
        private static Citizen Grown(Simulation sim, bool female, int age)
        {
            CitizensState s = sim.State.Citizens;
            Citizen wife = FamilyRules.Wife(sim);
            var c = new Citizen
            {
                Id = s.NextCitizenId++, Female = female, BornSeason = CitizenRules.BornFor(sim, age), Health = Fixed.One, Father = Citizen.FounderId,
                Mother = wife.Id, HouseholdId = s.Family.Id, Village = -1, GivenName = female ? "Meera" : "Arjun",
            };
            s.Citizens.Add(c);
            s.Family.Members.Add(c.Id);
            return c;
        }

        /// <summary>Weddings paid so far (5295 closes each season, so count its entries).</summary>
        private static int Weddings(Simulation sim) { return sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.wedding"); }

        /// <summary>To a minute past the next season close.</summary>
        private static void Close(Simulation sim) { sim.AdvanceTo((Season(sim) + 1) * sim.Clock.SecondsPerSeason + 60); }

        private static Citizen[] Kids(Simulation sim)
        {
            return sim.State.Citizens.Citizens.Where(c => c.Father == Citizen.FounderId).ToArray();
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
            Assert.That((literate2, counted2), Is.EqualTo((literate + (wife.Literate ? 1 : 0), counted + 1)), "counted in literacy, as she can read or not");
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

        // ADR 0220: the wife's schooling is drawn as a son's bride's (spec 014's primaryEducationShare, 0.60), so some wives can read and
        // some can't; the same seed gives the same wife.
        [Test]
        public void WifeSchooling()
        {
            int literate = 0, towns = 40;
            for (ulong seed = 1; seed <= (ulong)towns; seed++)
            {
                Simulation sim = Start(seed: seed);
                Ok(sim, new NameTown(Now(sim), "Ravi", "Kesarpur"));
                EquipmentTests.Era(sim, "hamlet");
                Ok(sim, new Marry(Now(sim), "Sita"));
                if (FamilyRules.Wife(sim).Literate) literate++;
            }
            Assert.That(literate, Is.InRange(towns * 4 / 10, towns * 8 / 10), "about 60% of wives can read");
            Simulation again = Married();
            Assert.That(FamilyRules.Wife(again).Education, Is.EqualTo(FamilyRules.Wife(Married()).Education), "same seed, same wife");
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

            // Grown children age a year a season and, as elders, may pass (here with the death chance forced to 1); the household stays.
            sim = Married(game: Game((f, j) => f == "population.json" ? j.Replace("\"deathBase\": 0.015", "\"deathBase\": 1").Replace("\"deathCap\": 0.50", "\"deathCap\": 1") : j));
            Citizen son = Grown(sim, false, 40), elder = Grown(sim, true, 70);
            Household family = sim.State.Citizens.Family;
            sim.AdvanceTo(Now(sim) + sim.Clock.SecondsPerSeason);
            Assert.That(CitizenRules.Age(sim, son), Is.EqualTo(41), "a grown child ages");
            Assert.That((elder.Living, elder.Gone), Is.EqualTo((false, CitizenGone.Died)), "an elder may pass");
            Assert.That(family.Members, Does.Not.Contain(elder.Id).And.Contain(son.Id));
            Assert.That((sim.State.Citizens.Family, FamilyRules.Wife(sim).Living, CitizenRules.Age(sim, FamilyRules.Wife(sim))), Is.EqualTo((family, true, sim.Config.Game.Family.WifeAge)), "the wife, ageless, and the household stay");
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
            // AC-4: with the switch on and room a birth comes at the close, at least 2 seasons apart; a full home (the hut: 4) stops them, the
        // switch off stops them, at most 3 children; seeded, so the same seed gives the same family.
        [Test]
        public void Births()
        {
            Simulation sim = Married(game: Births("1"));
            Citizen wife = FamilyRules.Wife(sim);
            Assert.That(FamilyRules.BirthChance(sim), Is.EqualTo(Fixed.One));
            Close(sim);
            Citizen first = Kids(sim).Single();
            Assert.That((first.Mother, first.HouseholdId, first.BornSeason, first.GivenName), Is.EqualTo((wife.Id, sim.State.Citizens.Family.Id, Season(sim), (string)null)));
            Assert.That(sim.State.Citizens.Family.Members, Does.Contain(first.Id));
            Assert.That(sim.State.Citizens.Households.Any(x => x.Members.Contains(first.Id)), Is.False, "in your household only");
            Assert.That(sim.State.Farm.Founder.LastBirthSeason, Is.EqualTo(Season(sim)));
            Assert.That(FamilyRules.SpacingLeft(sim), Is.EqualTo(2));
            Close(sim);
            Assert.That(Kids(sim).Length, Is.EqualTo(1), "not the next season: 2 apart");
            Close(sim);
            Assert.That(Kids(sim).Length, Is.EqualTo(2), "two seasons on");
            Assert.That(FamilyRules.AtHome(sim), Is.EqualTo(4));
            Assert.That((FamilyRules.HasRoom(sim), FamilyRules.BirthChance(sim)), Is.EqualTo((false, Fixed.Zero)), "the hut holds 4");
            for (int i = 0; i < 3; i++) Close(sim);
            Assert.That(Kids(sim).Length, Is.EqualTo(2), "no room: none");

            sim = Married(game: Births("1", 12));
            Ok(sim, new SetWantChild(Now(sim), false));
            for (int i = 0; i < 3; i++) Close(sim);
            Assert.That(Kids(sim), Is.Empty, "the switch off: none");
            Ok(sim, new SetWantChild(Now(sim), true));
            for (int i = 0; i < 9; i++) Close(sim);
            Assert.That(Kids(sim).Length, Is.EqualTo(3), "at most 3");
            Assert.That(FamilyRules.BirthChance(sim), Is.EqualTo(Fixed.Zero));
            Assert.That(Hamlet().Execute(new SetWantChild(0, true)).Reason, Is.EqualTo(RejectReason.NotMarried));

            Simulation a = Married(game: Births("0.35", 12)), b = Married(game: Births("0.35", 12));
            for (int i = 0; i < 16; i++) { Close(a); Close(b); }
            Assert.That(Kids(a).Select(c => (c.Id, c.Name, c.Female, c.BornSeason)), Is.EqualTo(Kids(b).Select(c => (c.Id, c.Name, c.Female, c.BornSeason))));
            Assert.That(Kids(a), Is.Not.Empty, "0.35 a season over 16 seasons");
            Assert.That(a.State.ComputeHash(), Is.EqualTo(b.State.ComputeHash()));
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-5: the typed name is kept (tidied), spec 034's refusals, once only, only the founder's own children; unanswered the drawn name stands.
        [Test]
        public void NameChild()
        {
            Simulation sim = Married(game: Births("1"));
            Close(sim);
            Citizen child = FamilyRules.Unnamed(sim);
            Assert.That(child, Is.SameAs(Kids(sim).Single()));
            int drawn = child.Name;
            Assert.That(sim.Execute(new NameChild(Now(sim), child.Id, "A")).Reason, Is.EqualTo(RejectReason.InvalidName));
            Assert.That(sim.Execute(new NameChild(Now(sim), child.Id, "Arjun9")).Reason, Is.EqualTo(RejectReason.InvalidName));
            Assert.That(sim.Execute(new NameChild(Now(sim), FamilyRules.Wife(sim).Id, "Arjun")).Reason, Is.EqualTo(RejectReason.InvalidArgument), "not a child of yours");
            Assert.That(sim.Execute(new NameChild(Now(sim), 999_999, "Arjun")).Reason, Is.EqualTo(RejectReason.InvalidArgument));
            Assert.That(child.GivenName, Is.Null, "unanswered: the drawn name stands");
            ulong before = sim.State.ComputeHash();
            long cash = sim.State.Ledger.Cash;
            Ok(sim, new NameChild(Now(sim), child.Id, " Arjun "));
            Assert.That((child.GivenName, child.Name), Is.EqualTo(("Arjun", drawn)));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash), "free");
            Assert.That(sim.State.ComputeHash(), Is.Not.EqualTo(before));
            Assert.That(FamilyRules.Unnamed(sim), Is.Null);
            Assert.That(sim.Execute(new NameChild(Now(sim), child.Id, "Rohan")).Reason, Is.EqualTo(RejectReason.AlreadyNamed));
        }

        // AC-6: a child ages a year a season, is a pupil of the village school from 6 and reads after 4 years there; a child never works.
        [Test]
        public void GrowingUp()
        {
            Simulation sim = Married(game: Births("1"));
            Ok(sim, new SetWantChild(Now(sim), true));
            sim.State.Citizens.School.Status = SchoolStatus.Open;
            Close(sim);
            Citizen child = Kids(sim).Single();
            Ok(sim, new SetWantChild(Now(sim), false));
            Fixed hours = FamilyRules.Hours(sim);
            for (int i = 0; i < 5; i++) Close(sim);
            Assert.That(CitizenRules.Age(sim, child), Is.EqualTo(5), "a life-year a season");
            Assert.That(SchoolRules.IsPupil(sim, child), Is.False);
            Close(sim);
            Assert.That(CitizenRules.Age(sim, child), Is.EqualTo(6));
            Assert.That(SchoolRules.IsPupil(sim, child), Is.True, "at the village school from 6");
            Assert.That(SchoolRules.Pupils(sim), Does.Contain(child));
            for (int i = 0; i < 3; i++) Close(sim);
            Assert.That((child.SchoolYears, child.Literate), Is.EqualTo((3, false)));
            Close(sim);
            Assert.That((child.SchoolYears, child.Literate), Is.EqualTo((4, true)), "literate after primaryYears");
            Assert.That(HouseholdRules.WorksOutside(sim, child), Is.False);
            Assert.That(PeopleRules.TownLabourers(sim).Contains(child), Is.False);
            Assert.That(HiringRules.TownCandidates(sim, 0).Contains(child), Is.False);
            Assert.That(FamilyRules.Hours(sim), Is.EqualTo(hours.MulRatio(2, 1)), "her hours back to 4 once the baby is 1; the child adds none");
        }
            // AC-7: a grown child on our fields adds 8 h × nutrition × health to the founder's own-fields labour; outside, the town's day pay
        // (literate +10%) into 4100 each day; the choices each member has.
        [Test]
        public void GrownWork()
        {
            Simulation sim = Married();
            Citizen wife = FamilyRules.Wife(sim);
            Fixed care = PeopleRules.CareSupply(sim), n = FounderRules.Nutrition(sim);
            Citizen son = Grown(sim, false, 19);
            son.Health = Fixed.FromRatio(9, 10);
            Assert.That(son.FamilyWork, Is.EqualTo(FamilyWork.Fields), "our fields by default");
            Assert.That(PeopleRules.CareSupply(sim), Is.EqualTo(care + Fixed.FromInt(8) * son.Health * n));

            Assert.That(sim.Execute(new SetFamilyWork(Now(sim), son.Id, FamilyWork.Home)).Reason, Is.EqualTo(RejectReason.NotOffered), "a grown child: fields or outside");
            Assert.That(sim.Execute(new SetFamilyWork(Now(sim), wife.Id, FamilyWork.Outside)).Reason, Is.EqualTo(RejectReason.NotOffered), "the wife: fields or home");
            Citizen baby = Baby(sim, wife);
            Assert.That(sim.Execute(new SetFamilyWork(Now(sim), baby.Id, FamilyWork.Fields)).Reason, Is.EqualTo(RejectReason.NotAdult));
            Citizen elder = Grown(sim, false, sim.Config.Game.Population.ElderFrom + 1);
            Assert.That(sim.Execute(new SetFamilyWork(Now(sim), elder.Id, FamilyWork.Outside)).Reason, Is.EqualTo(RejectReason.NotOffered), "an elder retires, with no choice (ADR 0216 §1)");
            Assert.That(sim.Execute(new SetFamilyWork(Now(sim), 999_999, FamilyWork.Fields)).Reason, Is.EqualTo(RejectReason.NotFamily));
            Ok(sim, new SetFamilyWork(Now(sim), wife.Id, FamilyWork.Home));
            Assert.That(wife.FamilyWork, Is.EqualTo(FamilyWork.Home));

            Simulation other = Married();
            Citizen twin = Grown(other, false, 19);
            twin.Health = son.Health;
            Ok(other, new SetFamilyWork(Now(other), twin.Id, FamilyWork.Outside));
            Ok(other, new SetFamilyWork(Now(other), FamilyRules.Wife(other).Id, FamilyWork.Home));
            Baby(other, FamilyRules.Wife(other));
            Assert.That(FamilyRules.Hours(other), Is.EqualTo(Fixed.Zero), "outside: no hours on your fields");
            Assert.That(HouseholdRules.WorksOutside(other, twin), Is.False, "never on the town's hiring board or labourer draw");
            const long day = 86_400;
            long end = (Now(sim) / day + 2) * day + 60;
            long Earned(Simulation x) { return x.State.Ledger.Balance(Account.DayLabourEarnings); }
            long gap0 = Earned(other) - Earned(sim);
            sim.AdvanceTo(end);
            other.AdvanceTo(end);
            long pay = HouseholdRules.OutsideDayPay(other);
            Assert.That(System.Math.Abs(Earned(other) - Earned(sim) - gap0), Is.EqualTo(2 * pay), "two days' outside pay, into 4100 (his father's own day labour the same in both)");
            twin.Education = 1;
            long gap = Earned(other) - Earned(sim);
            sim.AdvanceTo(end + day);
            other.AdvanceTo(end + day);
            Assert.That(System.Math.Abs(Earned(other) - Earned(sim) - gap), Is.EqualTo(SchoolRules.WithPremium(other, twin, pay)), "literate: 10% more");
            Assert.That(SchoolRules.WithPremium(other, twin, pay), Is.GreaterThan(pay));
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(other.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-8: a grown child's match asks a card; Not yet lets it lapse; a son's bride joins the household (locked with no room), a daughter
        // marries away and stays in the tree; each wedding costs 30,000 × index only on Hold; a son and his wife have children by the draw.
        [Test]
        public void Matches()
        {
            Simulation sim = Married(game: Family("0", 0, "1"));
            Ok(sim, new SetWantChild(Now(sim), false));
            Citizen son = Grown(sim, false, 26), daughter = Grown(sim, true, 24);
            Assert.That(sim.Execute(new AnswerMatch(Now(sim), son.Id, true)).Reason, Is.EqualTo(RejectReason.NoMatch));
            int weddings = Weddings(sim);
            Close(sim);
            Assert.That((son.Match, daughter.Match), Is.EqualTo((Season(sim), Season(sim))), "both offered at the close");
            Assert.That(sim.PendingEvents.OfType<MatchOffered>().Select(e => (e.CitizenId, e.Village)), Is.EquivalentTo(new[] { (son.Id, FamilyRules.MatchVillageOf(sim, son)), (daughter.Id, FamilyRules.MatchVillageOf(sim, daughter)) }));
            Assert.That(FamilyRules.PendingMatch(sim), Is.SameAs(son), "the first by id");
            Assert.That(Weddings(sim), Is.EqualTo(weddings), "nothing paid without a tap");

            Assert.That(FamilyRules.AtHome(sim), Is.EqualTo(4));
            Assert.That(sim.Execute(new AnswerMatch(Now(sim), son.Id, true)).Reason, Is.EqualTo(RejectReason.NoRoom), "the hut is full: his bride has no room");
            long cost = MarketRules.Indexed(sim, 30_000 * Coin), cash = sim.State.Ledger.Cash;
            Ok(sim, new AnswerMatch(Now(sim), daughter.Id, false));
            Assert.That((daughter.Match, sim.State.Ledger.Cash), Is.EqualTo((-1L, cash)), "Not yet: it lapses, nothing paid");
            Close(sim);
            Assert.That(daughter.Match, Is.EqualTo(Season(sim)), "another match at a later close");
            Assert.That(son.Match, Is.LessThan(Season(sim)), "his still waits");
            int pct = FamilyRules.ScalePct(sim);
            cash = sim.State.Ledger.Cash;
            Ok(sim, new AnswerMatch(Now(sim), daughter.Id, true));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - cost));
            Assert.That((daughter.Gone, daughter.Living, sim.State.Citizens.Family.Members.Contains(daughter.Id)), Is.EqualTo((CitizenGone.MarriedAway, false, false)), "moves to his village");
            Assert.That(sim.State.Citizens.Citizen(daughter.Id), Is.Not.Null, "kept in the tree");
            Assert.That(FamilyRules.ScalePct(sim), Is.EqualTo(pct - 50));

            Burn(sim, cost - 1);
            Assert.That(sim.Execute(new AnswerMatch(Now(sim), son.Id, true)).Reason, Is.EqualTo(RejectReason.InsufficientFunds), "room now, but a coin short");
            CreditKit.AddCash(sim, 1);
            cash = sim.State.Ledger.Cash;
            Ok(sim, new AnswerMatch(Now(sim), son.Id, true));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - cost));
            Citizen bride = sim.State.Citizens.Citizen(son.Spouse);
            Assert.That((bride.Female, bride.Ageless, bride.HouseholdId, bride.FamilyWork, son.Match), Is.EqualTo((true, false, sim.State.Citizens.Family.Id, FamilyWork.Fields, -1L)), "she joins your household");
            Assert.That(sim.State.Citizens.Households.Any(x => x.Members.Contains(son.Id)), Is.False, "they stay home");
            Assert.That(Weddings(sim) - weddings, Is.EqualTo(2), "two weddings held");
            Assert.That(sim.Execute(new AnswerMatch(Now(sim), son.Id, true)).Reason, Is.EqualTo(RejectReason.NoMatch));

            Simulation g = Married(game: Family("1", 12, "1"));
            Ok(g, new SetWantChild(Now(g), false));
            Citizen s2 = Grown(g, false, 26);
            Close(g);
            Ok(g, new AnswerMatch(Now(g), s2.Id, true));
            Citizen b2 = g.State.Citizens.Citizen(s2.Spouse);
            if (CitizenRules.Age(g, b2) < g.Config.Game.Population.BirthAgeMin) b2.BornSeason = CitizenRules.BornFor(g, g.Config.Game.Population.BirthAgeMin);
            Close(g);
            Citizen grandchild = g.State.Citizens.Citizens.Single(c => c.Mother == b2.Id);
            Assert.That((grandchild.Father, grandchild.HouseholdId, FamilyRules.Named(grandchild)), Is.EqualTo((s2.Id, g.State.Citizens.Family.Id, (bool?)null)), "a grandchild, named by the draw");
            Assert.That(FamilyRules.Unnamed(g), Is.Null, "no naming card");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-14: every path of §3.8: closes with matches waiting pay nothing; a full home stops births and a son's wedding and says so; a town
        // that never marries plays a year as before.
        [Test]
        public void EveryPath()
        {
            Simulation sim = Married(game: Family("1", 0, "1"));
            Grown(sim, false, 23);
            int weddings = Weddings(sim);
            for (int i = 0; i < 4; i++) Close(sim);
            Assert.That(FamilyRules.PendingMatch(sim), Is.Not.Null);
            Assert.That(Weddings(sim), Is.EqualTo(weddings), "a year of closes with a match waiting: nothing paid");
            Assert.That((FamilyRules.HasRoom(sim), FamilyRules.BirthChance(sim)), Is.EqualTo((false, Fixed.Zero)), "full: no births");
            Assert.That(FamilyRules.CanHoldMatch(sim, FamilyRules.PendingMatch(sim)), Is.EqualTo(RejectReason.NoRoom), "full: his wedding waits");
            Assert.That(FamilyRules.AtHome(sim), Is.LessThanOrEqualTo(FamilyRules.Room(sim)), "never crowded");

            GameDefs without = Game();
            without.Family = null;
            Simulation a = Start(), b = Start(without);
            foreach (Simulation x in new[] { a, b })
            {
                Ok(x, new NameTown(Now(x), "Ravi", "Kesarpur"));
                EquipmentTests.Era(x, "hamlet");
                for (int i = 0; i < 4; i++) Close(x);
            }
            Assert.That(a.State.ComputeHash(), Is.EqualTo(b.State.ComputeHash()), "never married: a year as without the family");
            Assert.That(a.State.Citizens.Family, Is.Null);
        }
    }
}
