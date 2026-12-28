using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town42Fixture { get { return Path.Combine(Dir, "schema42-town.ftc"); } }

        /// <summary>US-344 (spec 047): a Town that has had its morning's reading; US-347 (spec 048): its founder with a family name, and everyone else with theirs. Written while schema 42 is current (<c>FTC_UPDATE_SAVES=1</c>).</summary>
        private static void WriteTown42Fixture()
        {
            Simulation sim = Uses.City(800);
            PeopleKit.Ok(sim, new Commands.NameTown(sim.State.Clock.SimTime, "Ravi", "Kesarpur", "Patel"));
            sim.AdvanceTo(sim.State.Clock.SimTime + 86400);
            sim.DrainEvents();
            File.WriteAllBytes(Town42Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        // Spec 047 AC-10: the day's reading loads as it was, and the town carries on.
        [Test]
        public void Growth42()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = PoliceTests.Start().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town42Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            int people = GrowthRules.People(sim);
            Assert.That(people, Is.GreaterThan(800));
            Assert.That(GrowthRules.Factor(sim), Is.GreaterThan(Maths.Fixed.One));
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");
            sim.AdvanceTo(sim.State.Clock.SimTime + 86400);
            Assert.That(GrowthRules.People(sim), Is.InRange(people - 50, people + 100));
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That((sim.State.Farm.Founder.Name, sim.State.Farm.Founder.FamilyName, sim.State.Farm.Founder.FamilyNameAsked), Is.EqualTo(("Ravi", "Patel", true)));
            Assert.That(NameTests.Everyone(sim).All(n => n.Family >= 0), Is.True);
            NameTests.NoneAlike(sim);
        }

        // A schema 41 town has no reading: it grows as the Township did until 6:00, then by its residents once it is a Town.
        [Test]
        public void Schema41_ReadsAtSix()
        {
            SimConfig config = PoliceTests.Start().Config;
            Simulation sim = Simulation.FromState(config, SaveCodec.Read(File.ReadAllBytes(Town41Fixture), config, MinSchema).State);
            Assert.That(GrowthRules.People(sim), Is.Zero);
            Assert.That(GrowthRules.Factor(sim), Is.EqualTo(Maths.Fixed.One));
            sim.AdvanceTo(sim.State.Clock.SimTime + 86400);
            Assert.That(GrowthRules.People(sim), GrowthRules.On(sim) ? Is.GreaterThan(0) : Is.Zero);
        }

        // Spec 048 AC-7 (§3.5): a schema 41 town keeps its first names; everyone gets a family name when it is opened, and its founder is asked for his.
        [Test]
        public void Names42()
        {
            SimConfig config = PoliceTests.Start().Config;
            foreach (string file in new[] { Town41Fixture, Town40Fixture, BotFixture(41), BotFixture(24) })
            {
                LoadResult r = SaveCodec.Read(File.ReadAllBytes(file), config, MinSchema);
                Assert.That(r.Error, Is.EqualTo(SaveError.None), file + r.Detail);
                Simulation sim = Simulation.FromState(config, r.State);
                Assert.That(NameTests.Everyone(sim).All(n => n.Family >= 0), Is.True, file);
                NameTests.NoneAlike(sim);
                foreach (Hand h in sim.State.People.Hands) if (sim.State.Citizens.OfHand(h.Id) is Citizen c) Assert.That(h.Name.Packed, Is.EqualTo(c.Name.Packed), "a hand is one person");
                Assert.That(sim.State.Farm.Founder.FamilyNameAsked, Is.False);
                Assert.That(sim.State.CommandLog.Base, Is.Not.Null, "an older history gave other names: the town is its own replay base");
                ulong hash = sim.State.ComputeHash();
                Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");
                Assert.That(SaveCodec.Read(File.ReadAllBytes(file), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "the same names every time it is opened");
            }
        }

        // N2 (§3.5): of two alike in the founder's family it is the drawn name that changes, whatever the ages; one the player typed never does.
        [Test]
        public void Names42_ATypedNameStays()
        {
            Simulation sim = PeopleKit.Start();
            PeopleKit.Ok(sim, new Commands.NameTown(sim.State.Clock.SimTime, "Ravi", "Kesarpur"));
            EquipmentTests.Era(sim, "hamlet");
            PeopleKit.CashTo(sim, 10_000_000);
            PeopleKit.Ok(sim, new Commands.Marry(sim.State.Clock.SimTime, "Sita"));
            CitizensState town = sim.State.Citizens;
            int arjun = sim.Config.Game.People.Names.ToList().FindIndex(n => n.Id == "arjun"), mohan = sim.Config.Game.People.Names.ToList().FindIndex(n => n.Id == "mohan");
            Citizen Child(int name, string given, int born)
            {
                var c = new Citizen { Id = town.NextCitizenId++, Name = new PersonName(name), GivenName = given, BornSeason = born, HouseholdId = town.Family.Id, Health = Maths.Fixed.One, Father = Citizen.FounderId, Mother = FamilyRules.Wife(sim).Id };
                town.Citizens.Add(c);
                town.Family.Members.Add(c.Id);
                return c;
            }
            Citizen drawn = Child(arjun, null, -5), typed = Child(mohan, "Arjun", -2);
            FamilyRules.Wife(sim).Name = FamilyRules.Wife(sim).Name.With(PersonName.NoFamily);
            NameRules.NameEveryone(sim);
            Assert.That((typed.GivenName, typed.Name.First), Is.EqualTo(("Arjun", mohan)));
            Assert.That(drawn.Name.First, Is.Not.EqualTo(arjun), "the elder's drawn name gave way");
            Assert.That(new[] { drawn, typed, FamilyRules.Wife(sim) }.Select(c => c.Name.Family), Is.All.EqualTo(PersonName.Founders));
        }

        /// <summary>A state's hash with nobody's family name: a save written at an older schema leaves them out, and its load gives them anew.</summary>
        private static ulong HashButNames(GameState state)
        {
            GameState s = state.Clone();
            s.Farm.Founder.FamilyNameAsked = false;
            if (s.Citizens != null) foreach (Citizen c in s.Citizens.Citizens) c.Name = c.Name.With(PersonName.NoFamily);
            foreach (Hand h in s.People.Hands) h.Name = h.Name.With(PersonName.NoFamily);
            foreach (Neighbour n in s.People.Roster) n.Name = n.Name.With(PersonName.NoFamily);
            foreach (Applicant a in s.People.Applicants) a.Name = a.Name.With(PersonName.NoFamily);
            foreach (Worker w in s.People.Workers) w.Name = w.Name.With(PersonName.NoFamily);
            if (s.Chronicle != null) foreach (History.ChronicleEntry e in s.Chronicle.Entries) if (History.ChronicleRules.KeepsName(e.Kind)) e.A = PersonName.Unpack(e.A).First;
            return s.ComputeHash();
        }

        // The same for a large town as it was: forty first names, brothers alike, related households, the Chronicle's lines.
        [Test]
        public void Names42_ALargeTown()
        {
            Simulation sim = Uses.City(1100);
            sim.AdvanceTo(sim.State.Clock.SimTime + 14 * sim.Clock.SecondsPerSeason);
            CitizensState town = sim.State.Citizens;
            var names = sim.Config.Game.People.Names;
            int[] men = Enumerable.Range(0, 40).Where(i => !names[i].Female).ToArray(), women = Enumerable.Range(0, 40).Where(i => names[i].Female).ToArray();
            PersonName Old(bool female, long id) { int[] of = female ? women : men; return new PersonName(of[(int)(id * 7 % of.Length)]); }
            foreach (Citizen c in town.Citizens) c.Name = Old(c.Female, c.Id);
            foreach (Neighbour n in sim.State.People.Roster) n.Name = Old(names[n.Name.First].Female, n.Id);
            Citizen child = town.Citizens.First(c => c.Living && c.Father != 0);
            sim.State.Chronicle.Entries.Add(new History.ChronicleEntry { Kind = Definitions.ChronicleKind.FirstChild, A = child.Name.First, B = child.Id });
            var before = town.Citizens.ToDictionary(c => c.Id, c => c.Name.First);

            Assert.That(NameRules.NameEveryone(sim), Is.True);
            NameRules.NameTheChronicle(sim);

            Assert.That(town.Citizens.All(c => c.Name.Family >= 0), Is.True, "the gone too");
            NameTests.NoneAlike(sim);
            foreach (Household x in town.Households) Assert.That(x.Members.Select(m => town.Citizen(m).Name.Family).Distinct().Count(), Is.EqualTo(1));
            int related = 0, renamed = 0;
            foreach (Citizen c in town.Citizens)
            {
                if (!c.Living) continue;
                if (town.Citizen(c.Father) is Citizen f && !c.Female) { Assert.That(c.Name.Family, Is.EqualTo(f.Name.Family), "a son has his father's, wherever he lives"); if (f.HouseholdId != c.HouseholdId) related++; }
                if (c.Name.First == before[c.Id]) continue;
                renamed++;
                Assert.That(town.Citizens.Any(o => o.Living && o != c && o.Name.Family == c.Name.Family && o.Name.First == before[c.Id] && (o.BornSeason < c.BornSeason || o.BornSeason == c.BornSeason && o.Id < c.Id)), Is.True, "only the younger of two alike in a family");
            }
            Assert.That(new[] { related, renamed }, Has.All.GreaterThan(0));
            Assert.That(sim.State.Chronicle.Entries.Last().A, Is.EqualTo(child.Name.Packed));
        }
    }
}
