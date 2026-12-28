using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-347 (spec 048): who gets which name, how a family name passes on, and that two living people never share a full name.</summary>
    public class NameTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static PeopleDefs Defs(Simulation sim) { return sim.Config.Game.People; }

        /// <summary>Everybody with a name of their own: the living, and those who are no citizens.</summary>
        internal static List<PersonName> Everyone(Simulation sim)
        {
            var all = sim.State.Citizens.Citizens.Where(c => c.Living && c.GivenName == null).Select(c => c.Name).ToList();
            PeopleState s = sim.State.People;
            all.AddRange(s.Roster.Select(n => n.Name));
            all.AddRange(s.Applicants.Where(a => a.CitizenId == 0 && a.FromRosterId == 0).Select(a => a.Name));
            all.AddRange(s.Hands.Where(h => sim.State.Citizens.OfHand(h.Id) == null).Select(h => h.Name));
            all.AddRange(s.Workers.Where(w => w.CitizenId == 0).Select(w => w.Name));
            if (sim.State.Township != null) all.AddRange(sim.State.Township.Civic.Where(p => p.Status == PostStatus.InPost).Select(p => p.StaffName));
            return all;
        }

        internal static void NoneAlike(Simulation sim)
        {
            var twice = Everyone(sim).GroupBy(n => (n.First, n.Family)).Where(g => g.Count() > 1).ToList();
            Assert.That(twice, Is.Empty, "a full name twice: " + string.Join(", ", twice.Select(g => Say(sim, g.First()))));
        }

        private static string Say(Simulation sim, PersonName n) { return Defs(sim).Names[n.First].Id + " " + (n.Family < 0 ? n.Family.ToString() : Defs(sim).FamilyNames[n.Family].Id); }

        private static List<Citizen> Members(Simulation sim, Household x) { return x.Members.Select(sim.State.Citizens.Citizen).ToList(); }

        // AC-2, AC-3, AC-4 and AC-5 in the largest City.
        [Test]
        public void NoneTwice()
        {
            Simulation sim = Uses.City(2500);
            PeopleDefs p = Defs(sim);
            NoneAlike(sim);
            List<PersonName> all = Everyone(sim);
            Assert.That(all.All(n => n.Family >= 0), Is.True, "everyone has a family name");
            Assert.That(all.GroupBy(n => n.First).Max(g => g.Count()), Is.LessThanOrEqualTo(8), "a first name comes back in at most 8 families");
            foreach (Household x in sim.State.Citizens.Households) Assert.That(Members(sim, x).Select(c => c.Name.Family).Distinct().Count(), Is.EqualTo(1), "one family, one name");
            foreach (PersonName n in all)
            {
                Assert.That(p.NameGroups[p.FamilyNames[n.Family].Group].Uses[p.Names[n.First].Group], Is.True, Say(sim, n) + ": names that belong together");
                Assert.That(p.KeptApart.Contains(NameRules.PairKey(n.First, n.Family)), Is.False, Say(sim, n) + " is somebody everyone knows");
            }
            foreach (Citizen c in sim.State.Citizens.Citizens) Assert.That(p.Names[c.Name.First].Female, Is.EqualTo(c.Female));
            // The shares of §3.1, near enough over some 700 families.
            int families = sim.State.Citizens.Households.Count;
            for (int g = 0; g < p.NameGroups.Count; g++)
                Assert.That(sim.State.Citizens.Households.Count(x => p.FamilyNames[Members(sim, x)[0].Name.Family].Group == g) * 100.0 / families, Is.EqualTo(p.NameGroups[g].Share).Within(5), p.NameGroups[g].Id);
        }

        // AC-3: births, brides, daughters and sons' households over years of a large town.
        [Test]
        public void Families()
        {
            Simulation sim = Uses.City(700);
            var before = sim.State.Citizens.Citizens.ToDictionary(c => c.Id, c => c.Name);
            sim.AdvanceTo(Now(sim) + 14 * sim.Clock.SecondsPerSeason);
            CitizensState town = sim.State.Citizens;
            int born = 0, brides = 0, away = 0, own = 0;
            foreach (Citizen c in town.Citizens)
            {
                Citizen father = town.Citizen(c.Father), husband = c.Female ? town.Citizen(c.Spouse) : null;
                if (c.Gone == CitizenGone.MarriedAway) { away++; Assert.That(before.TryGetValue(c.Id, out PersonName was) && was.Family == c.Name.Family, Is.False, "a daughter who marries away takes her husband's name"); continue; }
                if (!before.ContainsKey(c.Id) && father != null && c.Living) { born++; Assert.That(c.Name.Family, Is.EqualTo(father.Name.Family), "a child has the father's"); }
                if (!before.ContainsKey(c.Id) && husband != null && c.Living && husband.Father != 0) { brides++; Assert.That(c.Name.Family, Is.EqualTo(husband.Name.Family), "a bride takes her husband's"); }
                if (before.TryGetValue(c.Id, out PersonName old) && c.Living) { Assert.That((c.Name.First, c.Name.Family), Is.EqualTo((old.First, old.Family)), "nobody else's changes"); if (father != null && father.Living && father.HouseholdId != c.HouseholdId) own++; }
            }
            Assert.That(new[] { born, brides, away }, Has.All.GreaterThan(3));
            Assert.That(own, Is.GreaterThan(0), "a son with a household of his own keeps his father's");
            NoneAlike(sim);
        }

        // AC-6.
        [Test]
        public void SameSeed()
        {
            List<PersonName> a = Everyone(Uses.City(500)), b = Everyone(Uses.City(500)), other = Everyone(Uses.City(500, 7));
            Assert.That(a.Select(n => n.Packed), Is.EqualTo(b.Select(n => n.Packed)));
            Assert.That(a.Take(200).Select(n => n.Packed), Is.Not.EqualTo(other.Take(200).Select(n => n.Packed)));
        }

        // §3.2: a man or a woman first, half and half; the name follows.
        [Test]
        public void HalfAndHalf()
        {
            Simulation sim = Start();
            int women = Enumerable.Range(1, 2000).Count(i => NameRules.Female(sim, NameRules.OfApplicant + (ulong)i));
            Assert.That(women, Is.EqualTo(1000).Within(80));
            Assert.That(sim.State.People.Roster.Select(n => n.Name.Packed).Distinct().Count(), Is.EqualTo(sim.State.People.Roster.Count));
        }

        // AC-10: the first card, an older town's, the row later, and the paid rename.
        [Test]
        public void Founder()
        {
            // A new town: a neighbour who had just been given his name gets another; nobody new is given it.
            Simulation sim = Start();
            PeopleDefs p = Defs(sim);
            int taken = sim.State.People.Roster[0].Name.Family, first = sim.State.People.Roster[0].Name.First;
            Ok(sim, new NameTown(Now(sim), "Ravi", "Kesarpur", p.FamilyNames[taken].Id));
            FounderState f = sim.State.Farm.Founder;
            Assert.That((f.Name, f.FamilyName.ToLowerInvariant(), f.FamilyNameAsked), Is.EqualTo(("Ravi", p.FamilyNames[taken].Id, true)));
            Assert.That(sim.State.People.Roster.Any(n => n.Name.Family == taken || n.Name.Family == PersonName.NoFamily), Is.False, "his alone");
            Assert.That(sim.State.People.Roster[0].Name.First, Is.EqualTo(first), "the neighbour keeps the first name");
            Assert.That(Enumerable.Range(1, 400).Any(i => NameRules.Draw(sim, NameRules.OfApplicant + (ulong)i, i % 2 == 0).Family == taken), Is.False);

            // His wife and children carry it, and its change; one payment changes both names, then never again.
            EquipmentTests.Era(sim, "hamlet");
            CashTo(sim, 10_000_000);
            Ok(sim, new Marry(Now(sim), "Sita"));
            Assert.That(FamilyRules.Wife(sim).Name.Family, Is.EqualTo(PersonName.Founders));
            Assert.That(sim.Execute(new SetFamilyName(Now(sim), "Shah")).Reason, Is.EqualTo(RejectReason.AlreadyNamed));
            long cash = sim.State.Ledger.Cash, cost = NamingRules.RenameCost(sim, false);
            Assert.That(sim.Execute(new Rename(Now(sim), false, "Ravi", "X")).Reason, Is.EqualTo(RejectReason.InvalidName));
            Ok(sim, new Rename(Now(sim), false, "Ravi", "shah"));
            Assert.That((f.Name, f.FamilyName, cash - sim.State.Ledger.Cash), Is.EqualTo(("Ravi", "Shah", cost)));
            Assert.That(sim.Execute(new Rename(Now(sim), false, "Mohan", "Patel")).Reason, Is.EqualTo(RejectReason.RenameUsed));

            // Left empty: not asked again, added later for nothing, and that is not the rename; a family that has it by then keeps it.
            sim = Start();
            Ok(sim, new NameTown(Now(sim), "Ravi", "Kesarpur"));
            f = sim.State.Farm.Founder;
            Assert.That((f.FamilyName, NamingRules.AskFamily(sim)), Is.EqualTo(((string)null, false)));
            Assert.That(sim.Execute(new Rename(Now(sim), false, "Ravi", "Patel")).Reason, Is.EqualTo(RejectReason.InvalidName), "the first one is free, from its own row");
            taken = sim.State.People.Roster[0].Name.Family;
            cash = sim.State.Ledger.Cash;
            Ok(sim, new SetFamilyName(Now(sim), p.FamilyNames[taken].Id));
            Assert.That((sim.State.Ledger.Cash, f.RenameUsed, sim.State.People.Roster[0].Name.Family), Is.EqualTo((cash, false, taken)));

            // A town from before: asked once; a name of two words gives up its last one; Not now is an answer.
            sim = Start();
            Ok(sim, new NameTown(Now(sim), "Ravi Kumar", "Kesarpur"));
            f = sim.State.Farm.Founder;
            f.FamilyNameAsked = false;
            Assert.That(NamingRules.AskFamily(sim), Is.True);
            Simulation no = Simulation.FromState(sim.Config, sim.State.Clone());
            Ok(sim, new SetFamilyName(Now(sim), "Kumar"));
            Assert.That((f.Name, f.FamilyName), Is.EqualTo(("Ravi", "Kumar")));
            Simulation other = Simulation.FromState(no.Config, no.State.Clone());
            Ok(other, new SetFamilyName(Now(other), "Shah"));
            Assert.That((other.State.Farm.Founder.Name, other.State.Farm.Founder.FamilyName), Is.EqualTo(("Ravi", "Shah")), "the card called him Ravi: another family name takes the place of his last word");
            Ok(no, new SetFamilyName(Now(no), ""));
            Assert.That((no.State.Farm.Founder.Name, no.State.Farm.Founder.FamilyName, NamingRules.AskFamily(no)), Is.EqualTo(("Ravi Kumar", (string)null, false)));
            Assert.That(no.Execute(new SetFamilyName(Now(no), "")).Accepted, Is.False);
        }

        // AC-8 (§3.6): names are read where they are given, kept and shown, and by no rule.
        [Test]
        public void NothingReadsIt()
        {
            var gives = new[] { "NameRules.cs", "PersonName.cs", "PeopleDefs.cs", "ContentTables.cs", "NotificationPlanner.cs", "NamingRules.cs", "NamingCommands.cs", "FarmState.cs" };
            var reads = new Regex(@"FamilyNames\b|NameGroups\b|NameGroupDef|FamilyNameDef|\.FamilyName\b|Name\.Family\b");
            foreach (string file in Directory.GetFiles(Path.Combine(TestContent.RepoRoot, "sim", "Sim.Core"), "*.cs", SearchOption.AllDirectories))
            {
                if (gives.Contains(Path.GetFileName(file))) continue;
                foreach (string line in File.ReadAllLines(file))
                    if (reads.IsMatch(line)) Assert.That(line, Does.Match(@"NameRules\.Draw\(|Person\(sim, x, |village, \w+\.Name\.Family\)"), Path.GetFileName(file) + " reads a family name");
            }
        }
    }

    /// <summary>US-347, spec 048 AC-1: the lists.</summary>
    public class NamesContentTests
    {
        [Test]
        public void Lists()
        {
            PeopleDefs p = Start().Config.Game.People;
            Assert.That((p.Names.Count(n => !n.Female), p.Names.Count(n => n.Female), p.FamilyNames.Count), Is.EqualTo((300, 300, 150)));
            Assert.That(p.NameGroups.Sum(g => g.Share), Is.EqualTo(100));
            Assert.That(p.KeptApart, Has.Count.EqualTo(124));
            string strings = TestContent.ReadContent("strings/en.json");
            var texts = new List<string>();
            foreach (string key in p.Names.Select(n => n.NameKey).Concat(p.FamilyNames.Select(n => n.NameKey)))
            {
                Match m = Regex.Match(strings, "\"" + Regex.Escape(key) + "\": \"([^\"]*)\"");
                Assert.That(m.Success, Is.True, key + " has its text");
                Assert.That(m.Groups[1].Value, Does.Match("^[A-Z][A-Za-z']{1,12}$"));
                Assert.That(m.Groups[1].Value.Replace("'", ""), Has.Length.LessThanOrEqualTo(12));
                texts.Add(key.Split('.')[0] + m.Groups[1].Value);
            }
            Assert.That(texts, Is.Unique);
        }

        // §3.2: no townsperson is called what one of the game's own characters is (an advisor, an investor, a rival); a new one in any text or content file is caught here.
        [Test]
        public void CharactersKeptApart()
        {
            PeopleDefs p = Start().Config.Game.People;
            string strings = TestContent.ReadContent("strings/en.json");
            string Text(string key) { return Regex.Match(strings, "\"" + Regex.Escape(key) + "\": \"([^\"]*)\"").Groups[1].Value; }
            var first = new Dictionary<string, int>();
            var family = new Dictionary<string, int>();
            for (int i = 0; i < p.Names.Count; i++) first[Text(p.Names[i].NameKey)] = i;
            for (int i = 0; i < p.FamilyNames.Count; i++) family[Text(p.FamilyNames[i].NameKey)] = i;
            int found = 0;
            foreach (string file in Directory.GetFiles(Path.Combine(TestContent.RepoRoot, "content"), "*.json", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\b([A-Z][a-z']+) (?=([A-Z][A-Za-z']+))"))
                    if (first.TryGetValue(m.Groups[1].Value, out int a) && family.TryGetValue(m.Groups[2].Value, out int b))
                    {
                        found++;
                        Assert.That(p.KeptApart.Contains(NameRules.PairKey(a, b)), Is.True, m.Groups[1].Value + " " + m.Groups[2].Value + " in " + Path.GetFileName(file));
                    }
            Assert.That(found, Is.GreaterThanOrEqualTo(5));
        }

        [TestCase("\"share\": 32", "\"share\": 31", "shares")]
        [TestCase("\"aditya roy\"", "\"aditya nobody\"", "family name's id")]
        [TestCase("{ \"id\": \"patil\", \"group\": \"west\" }", "{ \"id\": \"patil\", \"group\": \"north\" }", "group")]
        public void Refused(string from, string to, string why)
        {
            Assert.That(() => Game((f, j) => f == "people.json" ? j.Replace(from, to) : j), Throws.Exception.With.Message.Contains(why));
        }
    }
}
