using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.People
{
    /// <summary>
    /// Who gets which name (spec 048, US-347): a new family the least used family name of a naming custom drawn by its share, a new person the least used first name that nobody
    /// of the same family name has, so that two living people in the town never share a full name. Nothing else reads a family name or its group (§3.6).
    /// </summary>
    public static class NameRules
    {
        // Whose name is drawn: the key's top byte, over their id.
        internal const ulong OfCitizen = 1UL << 56, OfNeighbour = 2UL << 56, OfApplicant = 3UL << 56, OfNightWorker = 4UL << 56, OfPost = 5UL << 56, OfStaff = 6UL << 56;

        // What is drawn: the counter.
        private const ulong Custom = 0, FamilyTie = 1, FirstTie = 2, Gender = 3, Husband = 4;

        public static int PairKey(int first, int family) { return first * 10_000 + family; }

        private static PeopleDefs Defs(Simulation sim) { return sim.Config.Game.People; }

        private static ulong Roll(Simulation sim, ulong key, ulong counter) { return Rng.Next(sim.State.Seed, RngStream.Names, key, counter); }

        /// <summary>A man or a woman, half and half, rolled before the name (§3.2).</summary>
        internal static bool Female(Simulation sim, ulong key) { return Rng.Chance(Roll(sim, key, Gender), Fixed.FromRatio(1, 2)); }

        // ---- who has which name now ----

        /// <summary>Everyone who lives or works in the town by name (§3.2): how many have each first name, how many families each family name, and the full names taken.</summary>
        private sealed class Census
        {
            private readonly HashSet<int> _taken = new HashSet<int>(); // only ever asked
            public readonly int[] Firsts, Families;

            /// <summary>The founder's typed names among the content's, or −1.</summary>
            public readonly int FounderFirst = -1, FounderFamily = -1;

            public Census(Simulation sim)
            {
                PeopleDefs p = Defs(sim);
                Firsts = new int[p.Names.Count];
                Families = new int[p.FamilyNames.Count];
                FounderState f = sim.State.Farm?.Founder;
                FounderFamily = FamilyLike(p, f?.FamilyName);
                FounderFirst = FirstLike(p, f?.Name);
                if (FounderFirst >= 0) Person(new PersonName(FounderFirst, PersonName.Founders));

                CitizensState town = sim.State.Citizens;
                if (town != null)
                {
                    foreach (Citizen c in town.Citizens) if (c.Living) Person(Known(p, c));
                    foreach (Household x in town.Households) if (x.Members.Count > 0) Family(town.Citizen(x.Members[0]).Name);
                }
                foreach (PersonName n in Others(sim)) { Person(n); Family(n); }
            }

            public void Person(PersonName n)
            {
                if (n.First < 0) return;
                Firsts[n.First]++;
                if (n.Family >= 0) _taken.Add(PairKey(n.First, n.Family));
                else if (n.Family == PersonName.Founders)
                {
                    _taken.Add(-1 - n.First);
                    if (FounderFamily >= 0) _taken.Add(PairKey(n.First, FounderFamily)); // a family that had his name before he chose it keeps it (§3.7)
                }
            }

            public void Family(PersonName n) { if (n.Family >= 0) Families[n.Family]++; }

            public bool Taken(int first, int family) { return _taken.Contains(family == PersonName.Founders ? -1 - first : PairKey(first, family)); }

            /// <summary>Whether a new person may be called that.</summary>
            public bool Free(PeopleDefs p, int first, int family) { return !Taken(first, family) && (family < 0 || !p.KeptApart.Contains(PairKey(first, family))); }
        }

        /// <summary>A citizen's name as people know them: a typed one counts as the content's that reads the same, if there is one.</summary>
        private static PersonName Known(PeopleDefs p, Citizen c) { return c.GivenName == null ? c.Name : new PersonName(FirstLike(p, c.GivenName), c.Name.Family); }

        private static int FirstLike(PeopleDefs p, string typed)
        {
            string id = IdOf(typed);
            if (id.Length > 0) for (int i = 0; i < p.Names.Count; i++) if (p.Names[i].Id == id) return i;
            return -1;
        }

        private static int FamilyLike(PeopleDefs p, string typed)
        {
            string id = IdOf(typed);
            if (id.Length > 0) for (int i = 0; i < p.FamilyNames.Count; i++) if (p.FamilyNames[i].Id == id) return i;
            return -1;
        }

        /// <summary>The naming custom of the founder's household: his family name's, else his first name's, else the first; so his children's names belong with his.</summary>
        public static int FounderGroup(Simulation sim)
        {
            FounderState f = sim.State.Farm?.Founder;
            return Group(sim, f?.Name, f?.FamilyName);
        }

        /// <summary>How many families, and people alone, have each family name now.</summary>
        public static int[] FamiliesNow(Simulation sim) { return new Census(sim).Families; }

        /// <summary>The custom a typed family name or, without one on the list, a typed first name is of.</summary>
        public static int Group(Simulation sim, string first, string family)
        {
            PeopleDefs p = Defs(sim);
            int f = FamilyLike(p, family), n = FirstLike(p, first);
            return f >= 0 ? p.FamilyNames[f].Group : n >= 0 ? p.Names[n].Group : 0;
        }

        /// <summary>Whether a typed first and a family name belong together; true when either isn't on the lists.</summary>
        public static bool BelongTogether(Simulation sim, string first, string family)
        {
            PeopleDefs p = Defs(sim);
            int f = FamilyLike(p, family), n = FirstLike(p, first);
            return f < 0 || n < 0 || p.NameGroups[p.FamilyNames[f].Group].Uses[p.Names[n].Group] && !p.KeptApart.Contains(PairKey(n, f));
        }

        /// <summary>A typed name as the content's ids are written: "D'Souza" is dsouza.</summary>
        private static string IdOf(string typed)
        {
            if (typed == null) return "";
            var b = new System.Text.StringBuilder(typed.Length);
            foreach (char c in typed) if (char.IsLetter(c)) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }

        /// <summary>Those with a name of their own who are no citizens: neighbours, people asking for work, hands, workers and the town's posts.</summary>
        private static IEnumerable<PersonName> Others(Simulation sim)
        {
            PeopleState s = sim.State.People;
            if (s != null)
            {
                foreach (Neighbour n in s.Roster) yield return n.Name;
                foreach (Applicant a in s.Applicants) if (a.CitizenId == 0 && a.FromRosterId == 0) yield return a.Name;
                foreach (Hand h in s.Hands) if (sim.State.Citizens?.OfHand(h.Id) == null) yield return h.Name;
                foreach (Worker w in s.Workers) if (w.CitizenId == 0) yield return w.Name;
                if (s.Workplace?.Supervisor != null) yield return s.Workplace.Supervisor.Name;
            }
            Holding m = HoldingRules.Of(sim);
            if (m != null && m.CitizenId == 0) yield return m.Name;
            if (sim.State.Township != null)
                for (int i = 0; i < CivicRules.End(sim); i++) if (CivicRules.Post(sim, i).Status == PostStatus.InPost) yield return CivicRules.Post(sim, i).StaffName;
        }

        // ---- drawing ----

        /// <summary>A newcomer with a family name of their own.</summary>
        internal static PersonName Draw(Simulation sim, ulong key, bool female)
        {
            var town = new Census(sim);
            int family = Family(sim, key, town);
            return new PersonName(First(sim, key, female, family, town), family);
        }

        /// <summary>A new family's name (§3.2).</summary>
        internal static int Family(Simulation sim, ulong key) { return Family(sim, key, new Census(sim)); }

        /// <summary>Somebody of a family that has its name: a child, a bride, a family coming together.</summary>
        internal static PersonName Draw(Simulation sim, ulong key, bool female, int family) { return new PersonName(First(sim, key, female, family, new Census(sim)), family); }

        /// <summary>A daughter who marries away takes her husband's name, drawn as for a new family (§3.3).</summary>
        internal static PersonName Married(Simulation sim, Citizen daughter) { return daughter.Name.With(Family(sim, OfCitizen | (ulong)daughter.Id, new Census(sim), Husband)); }

        private static int Family(Simulation sim, ulong key, Census town, ulong counter = Custom)
        {
            PeopleDefs p = Defs(sim);
            int roll = (int)Rng.Below(Roll(sim, key, counter), 100UL), group = 0;
            while (roll >= p.NameGroups[group].Share) roll -= p.NameGroups[group++].Share;
            var tried = new bool[p.FamilyNames.Count];
            for (int tries = 0; tries < tried.Length; tries++)
            {
                int f = LeastUsed(sim, key, town, tried, group);
                if (f < 0) f = LeastUsed(sim, key, town, tried, -1); // the group's list has run out: any family's
                if (f < 0) break;
                if (HasFree(p, town, f, false) && HasFree(p, town, f, true)) return f;
                tried[f] = true;
            }
            return LeastUsed(sim, key, town, new bool[tried.Length], group);
        }

        /// <summary>The group's family name fewest families have (any group's for −1), never the founder's, ties by a seeded roll; −1 when all are <paramref name="tried"/>.</summary>
        private static int LeastUsed(Simulation sim, ulong key, Census town, bool[] tried, int group)
        {
            PeopleDefs p = Defs(sim);
            var least = new List<int>();
            for (int i = 0; i < p.FamilyNames.Count; i++)
            {
                if (tried[i] || i == town.FounderFamily || group >= 0 && p.FamilyNames[i].Group != group) continue;
                if (least.Count > 0 && town.Families[i] > town.Families[least[0]]) continue;
                if (least.Count > 0 && town.Families[i] < town.Families[least[0]]) least.Clear();
                least.Add(i);
            }
            return least.Count == 0 ? -1 : least[(int)Rng.Below(Roll(sim, key, FamilyTie), (ulong)least.Count)];
        }

        private static bool Fits(PeopleDefs p, int first, int family, bool female)
        {
            return p.Names[first].Female == female && p.NameGroups[p.FamilyNames[family].Group].Uses[p.Names[first].Group];
        }

        private static bool HasFree(PeopleDefs p, Census town, int family, bool female)
        {
            for (int i = 0; i < p.Names.Count; i++) if (Fits(p, i, family, female) && town.Free(p, i, family)) return true;
            return false;
        }

        /// <summary>The first name fewest people have, of those the family's group may use, that nobody of the family name has (§3.2).</summary>
        private static int First(Simulation sim, ulong key, bool female, int family, Census town)
        {
            PeopleDefs p = Defs(sim);
            int group = family >= 0 ? p.FamilyNames[family].Group : FounderGroup(sim);
            var least = new List<int>();
            for (int pass = 0; pass < 3 && least.Count == 0; pass++) // the group's free names; anybody's free names; anybody's
                for (int i = 0; i < p.Names.Count; i++)
                {
                    if (p.Names[i].Female != female) continue;
                    if (pass == 0 && !p.NameGroups[group].Uses[p.Names[i].Group]) continue;
                    if (pass < 2 && !town.Free(p, i, family)) continue;
                    if (least.Count > 0 && town.Firsts[i] > town.Firsts[least[0]]) continue;
                    if (least.Count > 0 && town.Firsts[i] < town.Firsts[least[0]]) least.Clear();
                    least.Add(i);
                }
            return least[(int)Rng.Below(Roll(sim, key, FirstTie), (ulong)least.Count)];
        }

        // ---- a town whose people have no family names yet (§3.5) ----

        /// <summary>
        /// Everyone without a family name gets one: related households in the order they came, then the gone, then those who are no citizens; whoever is known twice (a hand
        /// who is a citizen) keeps one name. True if anybody was named.
        /// </summary>
        internal static bool NameEveryone(Simulation sim)
        {
            if (sim.State.People == null) return false;
            CitizensState town = sim.State.Citizens;
            if (town != null)
            {
                if (town.Family != null) NameFounders(sim);
                foreach (List<Citizen> kin in Families(town)) NameFamily(sim, kin);
                foreach (Citizen c in town.Citizens) if (!c.Living && c.Name.Family == PersonName.NoFamily) c.Name = c.Name.With(OfTheGone(sim, c));
            }
            NameOthers(sim);
            return true;
        }

        /// <summary>The founder's household carries his name; a grandchild drawn the same first name as somebody the player named gets another.</summary>
        private static void NameFounders(Simulation sim)
        {
            var kin = new List<Citizen>();
            foreach (long id in sim.State.Citizens.Family.Members)
                if (sim.State.Citizens.Citizen(id).Name.Family == PersonName.NoFamily) kin.Add(sim.State.Citizens.Citizen(id));
            Give(sim, kin, PersonName.Founders);
        }

        /// <summary>Each family still to be named: the living of one household, and of the households of a father's sons (§3.5), in the order they came.</summary>
        private static List<List<Citizen>> Families(CitizensState town)
        {
            var families = new List<List<Citizen>>();
            var ofFather = new Dictionary<long, List<Citizen>>(); // by a father's id, his own or his child's; only ever asked
            foreach (Household x in town.Households)
            {
                List<Citizen> kin = null;
                foreach (long id in x.Members)
                {
                    Citizen c = town.Citizen(id);
                    if (kin == null && c.Father != 0) ofFather.TryGetValue(c.Father, out kin);
                    if (kin == null) ofFather.TryGetValue(c.Id, out kin);
                }
                if (x.Members.Count == 0 || town.Citizen(x.Members[0]).Name.Family != PersonName.NoFamily) continue;
                if (kin == null) families.Add(kin = new List<Citizen>());
                foreach (long id in x.Members)
                {
                    Citizen c = town.Citizen(id);
                    kin.Add(c);
                    if (!c.Female) ofFather[c.Id] = kin;
                    if (c.Father != 0) ofFather[c.Father] = kin;
                }
            }
            return families;
        }

        /// <summary>A family's name: of a custom its first names fit, the least used one that makes no full name twice; when there is none, the one that makes the fewest.</summary>
        private static void NameFamily(Simulation sim, List<Citizen> kin)
        {
            PeopleDefs p = Defs(sim);
            var town = new Census(sim);
            ulong key = OfCitizen | (ulong)kin[0].Id;
            int family = Choose(sim, key, town, kin.ConvertAll(c => c.Name.First));
            Give(sim, kin, family);
        }

        /// <summary>Gives a family its name. Of two alike the younger gets a new first name, once; a name the player typed never changes (N2).</summary>
        private static void Give(Simulation sim, List<Citizen> kin, int family)
        {
            PeopleDefs p = Defs(sim);
            kin.Sort((a, b) => (a.GivenName == null) != (b.GivenName == null) ? (a.GivenName == null ? 1 : -1) : a.BornSeason != b.BornSeason ? a.BornSeason.CompareTo(b.BornSeason) : a.Id.CompareTo(b.Id));
            var town = new Census(sim); // none of them is counted in the family yet
            foreach (Citizen c in kin)
            {
                PersonName n = Known(p, c).With(family);
                if (c.GivenName == null && n.First >= 0 && !town.Free(p, n.First, family)) n = new PersonName(First(sim, OfCitizen | (ulong)c.Id, c.Female, family, town), family);
                c.Name = c.GivenName == null ? n : c.Name.With(family);
                town.Person(n);
            }
        }

        private static int Choose(Simulation sim, ulong key, Census town, List<int> firsts)
        {
            PeopleDefs p = Defs(sim);
            int total = 0, group = -1;
            var fits = new bool[p.NameGroups.Count];
            for (int g = 0; g < fits.Length; g++)
            {
                fits[g] = firsts.TrueForAll(n => p.NameGroups[g].Uses[p.Names[n].Group]);
                if (fits[g]) total += p.NameGroups[g].Share;
            }
            if (total > 0)
            {
                int roll = (int)Rng.Below(Roll(sim, key, Custom), (ulong)total);
                for (group = 0; !fits[group] || roll >= p.NameGroups[group].Share; group++) if (fits[group]) roll -= p.NameGroups[group].Share;
            }
            var tried = new bool[p.FamilyNames.Count];
            int best = -1, fewest = int.MaxValue;
            for (int tries = 0; tries < tried.Length; tries++)
            {
                int f = LeastUsed(sim, key, town, tried, group);
                if (f < 0 && group >= 0) f = LeastUsed(sim, key, town, tried, group = -1);
                if (f < 0) break;
                tried[f] = true;
                if (total > 0 && !fits[p.FamilyNames[f].Group]) continue;
                int twice = 0;
                foreach (int n in firsts) if (!town.Free(p, n, f)) twice++;
                if (twice == 0) return f;
                if (twice < fewest) { fewest = twice; best = f; }
            }
            return best;
        }

        /// <summary>Somebody kept in a family's tree: their children's, parents' or husband's name; a daughter who married away has her husband's.</summary>
        private static int OfTheGone(Simulation sim, Citizen c)
        {
            CitizensState town = sim.State.Citizens;
            if (c.Gone == CitizenGone.MarriedAway) return Married(sim, c).Family;
            if (c.Father == Citizen.FounderId) return PersonName.Founders;
            foreach (Citizen k in town.Citizens)
                if (k.Name.Family != PersonName.NoFamily && k.Gone != CitizenGone.MarriedAway && (k.Father == c.Id || k.Mother == c.Id || k.Spouse == c.Id || c.Father == k.Id || c.Mother == k.Id || c.Spouse == k.Id))
                    return k.Name.Family;
            return Family(sim, OfCitizen | (ulong)c.Id);
        }

        private static void NameOthers(Simulation sim)
        {
            PeopleState s = sim.State.People;
            CitizensState town = sim.State.Citizens;
            PersonName Own(PersonName n, ulong key) { return n.Family != PersonName.NoFamily || n.First < 0 ? n : n.With(Choose(sim, key, new Census(sim), new List<int> { n.First })); }
            PersonName Of(long citizen, PersonName n, ulong key) { Citizen c = citizen == 0 ? null : town?.Citizen(citizen); return c != null ? c.Name : Own(n, key); }

            foreach (Hand h in s.Hands) { Citizen c = town?.OfHand(h.Id); h.Name = c != null ? c.Name : Own(h.Name, OfStaff | (ulong)h.Id); }
            foreach (Neighbour n in s.Roster) n.Name = Own(n.Name, OfNeighbour | (ulong)n.Id);
            foreach (Applicant a in s.Applicants)
            {
                Neighbour from = a.FromRosterId == 0 ? null : s.Roster.Find(n => n.Id == a.FromRosterId);
                a.Name = from != null ? from.Name : Of(a.CitizenId, a.Name, OfApplicant | (ulong)a.Id);
            }
            foreach (Worker w in s.Workers) w.Name = Of(w.CitizenId, w.Name, OfStaff | 1UL << 40 | (ulong)w.Id);
            if (s.Workplace?.Supervisor != null) s.Workplace.Supervisor.Name = Own(s.Workplace.Supervisor.Name, OfStaff | 2UL << 40);
            Holding m = HoldingRules.Of(sim);
            if (m != null) m.Name = Of(m.CitizenId, m.Name, OfStaff | 3UL << 40);
            if (sim.State.Township == null) return;
            for (int i = 0; i < CivicRules.End(sim); i++)
            {
                CivicPost p = CivicRules.Post(sim, i);
                if (p.Status == PostStatus.InPost) p.StaffName = Own(p.StaffName, OfPost | (ulong)i << 32 | (uint)p.Hired);
            }
        }

        /// <summary>The Chronicle keeps a name with its line, for people no longer on record: each line about one who is gets the name they have now (§3.5).</summary>
        internal static void NameTheChronicle(Simulation sim)
        {
            if (sim.State.Chronicle == null || sim.State.Citizens == null) return;
            foreach (History.ChronicleEntry e in sim.State.Chronicle.Entries)
                if (History.ChronicleRules.KeepsName(e.Kind) && sim.State.Citizens.Citizen(e.B) is Citizen c)
                {
                    // A daughter who has married away is in the line by the name she had then: her parents', one of whom keeps her on record.
                    Citizen parent = c.Gone == CitizenGone.MarriedAway ? sim.State.Citizens.Citizen(c.Father) ?? sim.State.Citizens.Citizen(c.Mother) : null;
                    e.A = c.Name.With(parent != null ? parent.Name.Family : c.Name.Family).Packed;
                }
        }

        // ---- the founder's family name (§3.7) ----

        /// <summary>
        /// The founder's family name chosen on the first card: his alone, so a townsman's family that had just been given the same one gets another before anyone sees it. Chosen
        /// later, a family that already has it keeps it.
        /// </summary>
        internal static void FounderNamed(Simulation sim, bool first)
        {
            if (!first || sim.State.People == null) return;
            int his = FamilyLike(Defs(sim), sim.State.Farm.Founder.FamilyName);
            if (his < 0) return;
            PersonName Freed(PersonName n) { return n.Family == his ? n.With(PersonName.NoFamily) : n; }
            if (sim.State.Citizens != null) foreach (Citizen c in sim.State.Citizens.Citizens) c.Name = Freed(c.Name);
            PeopleState s = sim.State.People;
            foreach (Hand h in s.Hands) h.Name = Freed(h.Name);
            foreach (Neighbour n in s.Roster) n.Name = Freed(n.Name);
            foreach (Applicant a in s.Applicants) a.Name = Freed(a.Name);
            foreach (Worker w in s.Workers) w.Name = Freed(w.Name);
            if (s.Workplace?.Supervisor != null) s.Workplace.Supervisor.Name = Freed(s.Workplace.Supervisor.Name);
            Holding m = HoldingRules.Of(sim);
            if (m != null) m.Name = Freed(m.Name);
            if (sim.State.Township != null) for (int i = 0; i < CivicRules.End(sim); i++) CivicRules.Post(sim, i).StaffName = Freed(CivicRules.Post(sim, i).StaffName);
            NameEveryone(sim);
            NameTheChronicle(sim);
        }
    }
}
