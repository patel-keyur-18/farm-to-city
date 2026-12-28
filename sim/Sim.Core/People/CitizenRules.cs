using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;

namespace Sim.Core.People
{
    /// <summary>Citizens and households (spec 014 §3.1–3.4, §3.11): ages, a hand becoming a citizen, leaving.</summary>
    public static class CitizenRules
    {
        // Keys of the Citizens stream: one per kind of draw, the counter is the citizen, applicant or hand id.
        private const ulong ApplicantAgeKey = 1, EducationKey = 2, VillageKey = 3, MigratedAgeKey = 4, CraftingKey = 5, FarmingKey = 6;

        /// <summary>The season index of a time (t ÷ S).</summary>
        public static long SeasonOf(Simulation sim, long t) { return t / sim.Clock.SecondsPerSeason; }

        /// <summary>Whole years of age now (§3.2): one a season by default.</summary>
        public static int Age(Simulation sim, Citizen c)
        {
            if (c.Ageless) return sim.Config.Game.Family.WifeAge; // the founder's wife never ages (spec 035 §3.3)
            long at = c.Living ? sim.State.Clock.SimTime : c.GoneAt;
            return (int)((SeasonOf(sim, at) - c.BornSeason) * sim.Config.Game.Population.LifeYearsPerSeason);
        }

        /// <summary>The born season for someone <paramref name="age"/> now.</summary>
        internal static long BornFor(Simulation sim, int age)
        {
            int perSeason = sim.Config.Game.Population.LifeYearsPerSeason;
            return SeasonOf(sim, sim.State.Clock.SimTime) - (age + perSeason - 1) / perSeason;
        }

        /// <summary>An applicant's age (§3.11): a seeded draw in the applicant range, the same for the applicant and the hand he becomes.</summary>
        public static int ApplicantAge(Simulation sim, Applicant a)
        {
            PopulationDefs p = sim.Config.Game.Population;
            return Draw(sim, ApplicantAgeKey, (ulong)a.Id, p.ApplicantAgeMin, p.ApplicantAgeMax);
        }

        private static int Draw(Simulation sim, ulong key, ulong counter, int min, int max)
        {
            return min + (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Citizens, key, counter), (ulong)(max - min + 1));
        }

        /// <summary>A new adult (§3.3): education drawn (primary or none), health 1, a home village; not yet in a household.</summary>
        private static Citizen NewAdult(Simulation sim, PersonName name, int age, int trait1, int trait2, Fixed skill)
        {
            CitizensState s = sim.State.Citizens;
            PopulationDefs p = sim.Config.Game.Population;
            long id = s.NextCitizenId++;
            var c = new Citizen
            {
                Id = id, Name = name, Female = sim.Config.Game.People.Names[name.First].Female, BornSeason = BornFor(sim, age),
                Education = Rng.Chance(Rng.Next(sim.State.Seed, RngStream.Citizens, EducationKey, (ulong)id), p.PrimaryEducationShare) ? 1 : 0,
                Skill = skill, Crafting = DrawCrafting(sim, id), Trait1 = trait1, Trait2 = trait2, Health = Fixed.One,
                Village = Draw(sim, VillageKey, (ulong)id, 0, p.Villages.Count - 1),
            };
            c.Story.Add(new StoryLine(StoryKind.Arrived, sim.State.Clock.SimTime, 0));
            s.Citizens.Add(c);
            History.ChronicleRules.Arrived(sim, c); // spec 029 §3.2: the first settler
            return c;
        }

        /// <summary>
        /// A citizen's crafting skill (spec 015 §3.4): drawn as farming is, skillMin–skillMax, from their id (stream Citizens), for every
        /// citizen, children too (it counts once they're grown), and for those already living at the schema-11 migration.
        /// </summary>
        internal static Fixed DrawCrafting(Simulation sim, long id) { return DrawSkill(sim, CraftingKey, id); }

        /// <summary>
        /// A child's farming skill (ADR 0081): drawn at birth as an adult's is, so a grown child applies as a hand like anyone else; for
        /// those at 0 at the schema-11 migration too.
        /// </summary>
        internal static Fixed DrawFarming(Simulation sim, long id) { return DrawSkill(sim, FarmingKey, id); }

        private static Fixed DrawSkill(Simulation sim, ulong key, long id)
        {
            HandDef h = sim.Config.Game.People.Hand;
            return Fixed.FromInt(h.SkillMin + (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Citizens, key, (ulong)id), (ulong)(h.SkillMax - h.SkillMin + 1)));
        }

        /// <summary>A household of one in a hand's hut (§3.4): his family stays in his home village for now.</summary>
        private static void HouseAlone(Simulation sim, Citizen c, long homeId)
        {
            CitizensState s = sim.State.Citizens;
            var x = new Household { Id = s.NextHouseholdId++, HomeId = homeId };
            x.Members.Add(c.Id);
            c.HouseholdId = x.Id;
            s.Households.Add(x);
        }

        /// <summary>A hired applicant becomes a citizen with a household of one in his hut (spec 014 §3.4, §3.11).</summary>
        internal static void HandHired(Simulation sim, Hand h, Applicant a)
        {
            if (sim.State.Citizens == null) return;
            Citizen c = NewAdult(sim, h.Name, ApplicantAge(sim, a), h.Trait1, h.Trait2, h.Skill);
            Hire(sim, c, h);
            HouseAlone(sim, c, h.HutId);
            HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId)); // his first season's budget (§3.5)
            Progress.EraRules.OnTown(sim); // a household formed: the Village's gate (spec 018 §3.6)
        }

        /// <summary>One of your townspeople becomes your hand (spec 015 §3.1): they stay in their home, their household's budget gets the wage.</summary>
        internal static void TownHandHired(Simulation sim, Hand h, Citizen c)
        {
            Hire(sim, c, h);
            // This season's rent stands and his wage is all cash; the house is part of his pay from his first renewal (ADR 0083 §1).
            HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId), keepRent: true);
        }

        private static void Hire(Simulation sim, Citizen c, Hand h)
        {
            c.Job = CitizenJob.Hand;
            c.HandId = h.Id;
            c.Story.Add(new StoryLine(StoryKind.Hired, sim.State.Clock.SimTime, 0));
        }

        /// <summary>
        /// A hand leaves the job (spec 006). Living alone in his hut, he goes home to his village: his household leaves (§3.13). A hand whose
        /// family lives in a family house stays on as a tenant, the household's budget set again without his wage.
        /// </summary>
        internal static void HandLeft(Simulation sim, Hand h)
        {
            CitizensState s = sim.State.Citizens;
            if (s == null) return;
            Citizen c = s.OfHand(h.Id);
            if (c == null) return;
            c.Job = CitizenJob.None;
            c.HandId = 0;
            c.Skill = h.Skill; // the skill he grew stays his
            Household x = s.Household(c.HouseholdId);
            if (x == null) return;
            if (x.HomeId == h.HutId) Leave(sim, x);
            else HouseholdRules.SetBudget(sim, x); // tenants now (§3.13): no wage, rent from the next close
        }

        /// <summary>A hand under contract who is <c>retireAge</c> or older at this close (spec 014 §3.2); false without citizens.</summary>
        internal static bool Retiring(Simulation sim, Hand h)
        {
            Citizen c = sim.State.Citizens?.OfHand(h.Id);
            return c != null && Age(sim, c) >= sim.Config.Game.Population.RetireAge;
        }

        /// <summary>
        /// The hand retires (spec 014 §3.2, §3.13): his contract isn't renewed and his orders end. Alone in his hut he goes home to his
        /// village and the hut is free for a new hand; with his family in a family house he stays on as its elder. Emits CitizenRetired.
        /// </summary>
        internal static void Retire(Simulation sim, Hand h)
        {
            CitizensState s = sim.State.Citizens;
            long t = sim.State.Clock.SimTime;
            Citizen c = s.OfHand(h.Id);
            int age = Age(sim, c);
            bool home = s.Household(c.HouseholdId).HomeId == h.HutId;
            c.Story.Add(new StoryLine(StoryKind.Retired, t, 0));
            PeopleSystem.Leave(sim, h);
            if (!home) c.Job = CitizenJob.Retired;
            sim.Emit(new CitizenRetired(t, c.Id, h.Id, c.Name, age, home));
        }

        /// <summary>A household moves away: its members leave the town, kept until the close only while a living citizen links to them (§3.3).</summary>
        internal static void Leave(Simulation sim, Household x)
        {
            CitizensState s = sim.State.Citizens;
            long t = sim.State.Clock.SimTime;
            foreach (long id in x.Members)
            {
                Citizen c = s.Citizen(id);
                s.Depart(c, CitizenGone.Left);
                c.GoneAt = t;
                c.Job = CitizenJob.None;
                c.HandId = 0;
                c.Story.Add(new StoryLine(StoryKind.Left, t, 0));
                Town.ScholarshipRules.FamilyLeft(sim, c);
            }
            s.Households.Remove(x);
        }

        /// <summary>
        /// Drops the departed no living citizen links to as a spouse, child or grandchild (§3.3), or, for a daughter who married away,
        /// as a parent (ADR 0070): never a count cap, so the tree stays about two generations deep.
        /// </summary>
        internal static void Prune(Simulation sim)
        {
            CitizensState s = sim.State.Citizens;
            HashSet<long> kept = Linked(s); // before the list is touched: it is read by id
            s.Citizens.RemoveAll(c => !c.Living && !kept.Contains(c.Id));
        }

        /// <summary>Everyone a living citizen links to, in one pass over the town (US-343). Only asked "is this id in it", never walked.</summary>
        private static HashSet<long> Linked(CitizensState s)
        {
            var kept = new HashSet<long>();
            foreach (Citizen c in s.Citizens)
            {
                if (!c.Living)
                {
                    if (c.Gone == CitizenGone.MarriedAway && (Alive(s, c.Father) || Alive(s, c.Mother))) kept.Add(c.Id);
                    continue;
                }
                kept.Add(c.Spouse);
                kept.Add(c.Father);
                kept.Add(c.Mother);
                Citizen father = c.Father != 0 ? s.Citizen(c.Father) : null, mother = c.Mother != 0 ? s.Citizen(c.Mother) : null;
                if (father != null) { kept.Add(father.Father); kept.Add(father.Mother); }
                if (mother != null) { kept.Add(mother.Father); kept.Add(mother.Mother); }
            }
            return kept;
        }

        private static bool Alive(CitizensState s, long id) { return id != 0 && s.Citizen(id)?.Living == true; }

        /// <summary>
        /// Save schema 9 (§3.11): each hand of an older town becomes a citizen, age drawn 22–45, the gender his name has, a household of
        /// one in his hut, education drawn, health 1. True if the town gained the citizens section.
        /// </summary>
        internal static bool Migrate(Simulation sim)
        {
            if (sim.Config.Game?.Population == null || sim.State.People == null) return false;
            PopulationDefs p = sim.Config.Game.Population;
            sim.State.Citizens = new CitizensState();
            foreach (Hand h in sim.State.People.Hands)
            {
                Citizen c = NewAdult(sim, h.Name, Draw(sim, MigratedAgeKey, (ulong)h.Id, p.MigratedHandAgeMin, p.MigratedHandAgeMax), h.Trait1, h.Trait2, h.Skill);
                Hire(sim, c, h);
                HouseAlone(sim, c, h.HutId);
                HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
            }
            return true;
        }
    }
}
