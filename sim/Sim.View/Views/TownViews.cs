using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>Names of your people and their homes (spec 014 §7): "Manoj's family", "Family house 2", a portrait, an age and stage.</summary>
    public static class TownWords
    {
        public static string Name(ViewContext ctx, Citizen c) { return PeopleWords.WithFamily(ctx, First(ctx, c), c.Name); }

        /// <summary>The first name alone (spec 048 §3.4): a name the player gave (spec 035 §3.7), else the drawn one.</summary>
        public static string First(ViewContext ctx, Citizen c) { return c.GivenName ?? PeopleWords.First(ctx, c.Name); }

        /// <summary>A citizen named by an event (its id and drawn name): the name the player gave, if they are still on record, else the drawn one.</summary>
        public static string Name(ViewContext ctx, long citizenId, PersonName drawn) { return PeopleWords.WithFamily(ctx, First(ctx, citizenId, drawn), drawn); }

        public static string First(ViewContext ctx, long citizenId, PersonName drawn) { return ctx.Sim.State.Citizens?.Citizen(citizenId)?.GivenName ?? PeopleWords.First(ctx, drawn); }

        /// <summary>
        /// "Manoj Negi" for one person, "The Negi family" for more. On a page that shows several, two of one name also say whose they are, "The Negi family (Manoj)" (spec 048 §3.4):
        /// <paramref name="beside"/> are the households shown there.
        /// </summary>
        public static string Household(ViewContext ctx, Household x, IEnumerable<Household> beside = null)
        {
            CitizensState town = ctx.Sim.State.Citizens;
            Citizen head = town.Citizen(x.Members[0]);
            if (x.Members.Count == 1) return Name(ctx, head);
            string family = PeopleWords.Family(ctx, head.Name);
            if (family == null) return x == town.Family ? ctx.Strings.Get("family.title") : ctx.Strings.Get("town.familyOf", "name", First(ctx, head));
            if (beside != null)
                foreach (Household y in beside)
                    if (y != x && y.Members.Count > 1 && town.Citizen(y.Members[0]).Name.Family == head.Name.Family) return ctx.Strings.Get("town.familyHead", "family", family, "name", First(ctx, head));
            return ctx.Strings.Get("town.family", "family", family);
        }

        /// <summary>"The Negi family" by a name: a family that has gone, or a person's.</summary>
        public static string FamilyOf(ViewContext ctx, PersonName name)
        {
            string family = PeopleWords.Family(ctx, name);
            return family != null ? ctx.Strings.Get("town.family", "family", family) : ctx.Strings.Get("town.familyOf", "name", PeopleWords.First(ctx, name));
        }

        /// <summary>The same inside a sentence or after a comma: "the Negi family".</summary>
        public static string HouseholdMid(ViewContext ctx, Household x, IEnumerable<Household> beside = null)
        {
            string name = Household(ctx, x, beside);
            return x.Members.Count > 1 && (x == ctx.Sim.State.Citizens.Family || PeopleWords.Family(ctx, ctx.Sim.State.Citizens.Citizen(x.Members[0]).Name) != null) ? PeopleWords.Mid(name) : name; // never a person's own name
        }

        /// <summary>Who a home's people are, for a *Lives in* row: "alone" for one person, else the household's name.</summary>
        public static string LivesWith(ViewContext ctx, Household x)
        {
            return x.Members.Count == 1 ? ctx.Strings.Get("hand.homeAlone") : HouseholdMid(ctx, x);
        }

        /// <summary>"Hut 1", "Family house 2" or "Pucca house 2": numbered as the People sheet numbers them, in building order.</summary>
        public static string Home(ViewContext ctx, long buildingId)
        {
            Simulation sim = ctx.Sim;
            Building home = sim.State.Land.FindBuilding(buildingId);
            if (home == null) return ctx.Strings.Get("town.noHome");
            bool house = HouseRules.IsHouse(sim, home);
            int n = 0;
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (house ? !HouseRules.IsHouse(sim, b) : !PeopleRules.IsHandHut(sim, b)) continue;
                n++;
                if (b.Id == buildingId) break;
            }
            return ctx.Strings.Get(house ? home.Layout == HouseLayout.BigBuilding ? "town.bigN" : home.Pucca ? "town.puccaN" : "town.houseN" : "people.hutN", "n", ctx.Fmt.Integer(n));
        }

        /// <summary>A card portrait: a hand's own, else by stage and gender (the map's looks, ADR 0067).</summary>
        public static string Portrait(ViewContext ctx, Citizen c)
        {
            if (c.Job == CitizenJob.Hand) return c.Female ? "portrait_hand_f" : "portrait_hand_m";
            return "portrait_" + MapView.Look(ctx.Sim, c);
        }

        /// <summary>"child", "adult" or "elder".</summary>
        public static string Stage(ViewContext ctx, Citizen c)
        {
            return ctx.Strings.Get(HouseholdRules.IsChild(ctx.Sim, c) ? "town.child" : HouseholdRules.IsElder(ctx.Sim, c) ? "town.elder" : "town.adult");
        }

        /// <summary>"Your hand", "Works outside", "Retired", "At home" (a child or an elder).</summary>
        public static string Job(ViewContext ctx, Citizen c)
        {
            Simulation sim = ctx.Sim;
            if (c.Living && sim.State.Citizens.InFamily(c)) return FamilyView.Doing(ctx, c); // your family (spec 035 §7)
            if (c.Job == CitizenJob.Hand) return ctx.Strings.Get("town.job.hand");
            if (c.Job == CitizenJob.Retired) return ctx.Strings.Get("town.job.retired");
            if (c.Job == CitizenJob.Business) return Employment(ctx, c);
            if (c.Job == CitizenJob.Machine && sim.State.People.Workers.Find(x => x.CitizenId == c.Id && Sim.Core.Equipment.OperatorRules.IsPlace(x.Place)) is Worker op) // spec 044 §3.2
                return ctx.Strings.Get("town.job.machine." + sim.Config.Game.Equipment.Machines[Sim.Core.Equipment.OperatorRules.KindOf(op.Place)].Id);
            if (c.Living && Sim.Core.Town.ScholarshipRules.Of(sim, c.Id) is Sim.Core.Town.Scholarship sch) // spec 043 §3.7: away, the clinic's nurse, or waiting
            {
                string subject = ctx.Strings.Get("scholar.subject." + (int)sch.Subject);
                if (sch.StudyLeft > 0) return ctx.Strings.Get("town.job.studying", "subject", subject);
                if (sch.Subject == Sim.Core.Town.ScholarSubject.Nurse) return ctx.Strings.Get("town.job.nurse");
                if (sch.BondLeft > 0) return ctx.Strings.Get("town.job.waiting", "subject", subject);
            }
            if (Sim.Core.Town.CollegeRules.Studying(c)) return ctx.Strings.Get("town.job.college", "subject", CollegeSheet.Trade(ctx, c.Subject).ToLowerInvariant()); // spec 049 §3.2
            if (HouseholdRules.WorksOutside(sim, c)) return ctx.Strings.Get(c.Labouring(ctx.Now) ? "town.job.labouring" : "town.job.outside");
            return ctx.Strings.Get(HouseholdRules.IsChild(sim, c) ? "town.job.child" : "town.job.home");
        }

        /// <summary>
        /// "Works at your mill", or "Runs your mill" for the business's manager (spec 016 §3.6, spec 028 §3.2): a townsperson hired into one of your
        /// businesses has the town job <see cref="CitizenJob.Business"/> (<see cref="Citizen.Employer"/>), which is neither "At home" nor outside work.
        /// </summary>
        public static string Employment(ViewContext ctx, Citizen c)
        {
            Simulation sim = ctx.Sim;
            if (c.Employer == HiringRules.HoldingPlace) return ctx.Strings.Get("town.job.generalManager"); // spec 043 §3.6
            Sim.Core.Business.Business b = sim.State.Businesses?.Find(c.Employer);
            if (b == null) return ctx.Strings.Get("town.job.business", "business", ctx.Strings.Get("town.job.aBusiness"));
            Worker w = sim.State.People.Workers.Find(x => x.CitizenId == c.Id && x.Place == b.Id);
            return ctx.Strings.Get(w != null && w.IsManager ? "town.job.manager" : "town.job.business",
                "business", BusinessWords.InSentence(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, b)));
        }

        /// <summary>"Manoj (38)".</summary>
        public static string NameAge(ViewContext ctx, Citizen c)
        {
            return ctx.Strings.Get("town.nameAge", "name", First(ctx, c), "age", ctx.Fmt.Integer(CitizenRules.Age(ctx.Sim, c)));
        }

        /// <summary>A bride who married into the town (spec 014 §3.3, ADR 0070): her parents are unknown, her home village is shown.</summary>
        public static bool MarriedIn(Citizen c) { return c.Village >= 0 && c.Father == 0 && c.Mother == 0 && c.Story.Exists(l => l.Kind == StoryKind.Married); }

        /// <summary>"Usha (35, from Sitapur)" for a bride who married in, else "Usha (35)".</summary>
        public static string NameAgeFrom(ViewContext ctx, Citizen c)
        {
            if (!MarriedIn(c)) return NameAge(ctx, c);
            return ctx.Strings.Get("town.nameAgeFrom", "name", First(ctx, c), "age", ctx.Fmt.Integer(CitizenRules.Age(ctx.Sim, c)), "village", Village(ctx, c));
        }

        public static string Village(ViewContext ctx, Citizen c)
        {
            return c.Village < 0 ? null : ctx.Strings.Get("village." + ctx.Sim.Config.Game.Population.Villages[c.Village]);
        }
    }

    /// <summary>
    /// Births, marriages and deaths in words (spec 014 §3.9, ADR 0070): gentle, as information, for the away card and the Town tab's
    /// "This season". Never a push or a sound.
    /// </summary>
    public static class TownNews
    {
        /// <summary>"A baby girl, Asha, was born to the Negi family".</summary>
        public static string Born(ViewContext ctx, PersonName name, bool female, long householdId, long motherId)
        {
            Household x = ctx.Sim.State.Citizens.Household(householdId);
            Citizen wife = FamilyRules.Wife(ctx.Sim);
            if (x != null && x == ctx.Sim.State.Citizens.Family && wife != null && motherId == wife.Id) // the founder's own child (spec 035 §3.5): named on its card
                return ctx.Strings.Get(female ? "news.bornDaughter" : "news.bornSon", "wife", TownWords.First(ctx, wife));
            if (x != null && x == ctx.Sim.State.Citizens.Family) // a grandchild (§3.6): named by the draw
                return ctx.Strings.Get(female ? "news.bornGranddaughter" : "news.bornGrandson", "name", PeopleWords.First(ctx, name));
            return ctx.Strings.Get(female ? "news.bornGirl" : "news.bornBoy", "name", PeopleWords.First(ctx, name),
                "family", x == null ? PeopleWords.Mid(ctx.Strings.Get("away.aFamily")) : TownWords.HouseholdMid(ctx, x));
        }

        /// <summary>"Ravi married Sita from Sitapur" (and where they live, when they moved into a house of their own), or "Asha married and moved to Rampur".</summary>
        public static string Married(ViewContext ctx, long citizenId, PersonName name, bool movedAway, long spouseId, int village, long newHouseholdId)
        {
            var s = ctx.Strings;
            string place = s.Get("village." + ctx.Sim.Config.Game.Population.Villages[village]);
            if (movedAway) return s.Get("news.marriedAway", "name", TownWords.Name(ctx, citizenId, name), "village", place);
            Citizen spouse = ctx.Sim.State.Citizens.Citizen(spouseId);
            Household home = newHouseholdId == 0 ? null : ctx.Sim.State.Citizens.Household(newHouseholdId);
            return s.Get(home == null ? "news.married" : "news.marriedHouse", "name", TownWords.Name(ctx, citizenId, name),
                "spouse", spouse == null ? "" : TownWords.First(ctx, spouse), "village", place, "home", home == null ? "" : TownWords.Home(ctx, home.HomeId));
        }

        /// <summary>"Kamla (77), Manoj's mother, passed away peacefully. Her family mourns this season."</summary>
        public static string Died(ViewContext ctx, long citizenId, PersonName name, bool female, int age)
        {
            var s = ctx.Strings;
            Citizen child = ctx.Sim.State.Citizens.Citizens.Find(c => c.Living && (c.Father == citizenId || c.Mother == citizenId));
            string who = TownWords.Name(ctx, citizenId, name) + " (" + ctx.Fmt.Integer(age) + ")";
            if (child != null) who = s.Get("news.relation", "who", who, "name", TownWords.First(ctx, child), "relation", s.Get(female ? "kin.mother" : "kin.father"));
            return s.Get(female ? "news.diedF" : "news.diedM", "who", who);
        }

        /// <summary>This season's births, marriages and deaths, from the story lines of those still on record (the Town tab).</summary>
        public static List<string> ThisSeason(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            long season = CitizenRules.SeasonOf(sim, ctx.Now);
            var lines = new List<string>();
            foreach (Citizen c in sim.State.Citizens.Citizens)
                foreach (StoryLine l in c.Story)
                {
                    if (CitizenRules.SeasonOf(sim, l.At) != season) continue;
                    if (l.Kind == StoryKind.Born) lines.Add(Born(ctx, c.Name, c.Female, c.HouseholdId, c.Mother));
                    else if (l.Kind == StoryKind.MarriedAway) lines.Add(Married(ctx, c.Id, c.Name.With((sim.State.Citizens.Citizen(c.Father) ?? sim.State.Citizens.Citizen(c.Mother) ?? c).Name.Family), true, 0, c.Village, 0)); // the news calls her by her own family's name
                    else if (l.Kind == StoryKind.Married && !c.Female)
                    {
                        Citizen bride = sim.State.Citizens.Citizen(l.Other);
                        if (bride != null && bride.Village >= 0) lines.Add(Married(ctx, c.Id, c.Name, false, bride.Id, bride.Village, 0));
                    }
                    else if (l.Kind == StoryKind.Died) lines.Add(Died(ctx, c.Id, c.Name, c.Female, CitizenRules.Age(sim, c)));
                }
            return lines;
        }
    }

    /// <summary>
    /// Who is family to whom (spec 014 §7): parents, spouse, siblings, children and grandchildren, found from the parents' and spouse's
    /// ids. Never a whole-town tree.
    /// </summary>
    public static class Kin
    {
        public static bool IsChildOf(Citizen child, long parent) { return parent != 0 && (child.Father == parent || child.Mother == parent); }

        public static bool Siblings(Citizen a, Citizen b)
        {
            return a.Id != b.Id && ((a.Father != 0 && a.Father == b.Father) || (a.Mother != 0 && a.Mother == b.Mother));
        }

        /// <summary>Close family in the order the card shows them, each with its relation key ("father", "son"…).</summary>
        public static List<KeyValuePair<string, Citizen>> Close(Simulation sim, Citizen c)
        {
            var list = new List<KeyValuePair<string, Citizen>>();
            List<Citizen> all = sim.State.Citizens.Citizens;
            void Add(string relation, Citizen x) { if (x != null && x.Id != c.Id && !list.Exists(p => p.Value.Id == x.Id)) list.Add(new KeyValuePair<string, Citizen>(relation, x)); }
            Add("father", sim.State.Citizens.Citizen(c.Father));
            Add("mother", sim.State.Citizens.Citizen(c.Mother));
            Citizen spouse = sim.State.Citizens.Citizen(c.Spouse);
            if (spouse != null) Add(spouse.Female ? "wife" : "husband", spouse);
            foreach (Citizen x in all) if (Siblings(c, x)) Add(x.Female ? "sister" : "brother", x);
            var children = new HashSet<long>(); // only asked "is this id in it": a grandchild's parent is one of them (US-343)
            foreach (Citizen x in all) if (IsChildOf(x, c.Id)) { children.Add(x.Id); Add(x.Female ? "daughter" : "son", x); }
            if (children.Count > 0)
                foreach (Citizen x in all)
                    if (children.Contains(x.Father) || children.Contains(x.Mother))
                        Add(x.Female ? "granddaughter" : "grandson", x);
            return list;
        }

        /// <summary>Other households a household is family to, by marriage or birth (the Town tab's "related").</summary>
        public static List<Household> Related(Simulation sim, Household x)
        {
            var related = new List<Household>();
            foreach (long id in x.Members)
                foreach (KeyValuePair<string, Citizen> k in Close(sim, sim.State.Citizens.Citizen(id)))
                {
                    if (!k.Value.Living || k.Value.HouseholdId == x.Id) continue;
                    Household other = sim.State.Citizens.Household(k.Value.HouseholdId);
                    if (other != null && !related.Contains(other)) related.Add(other);
                }
            return related;
        }
    }

    /// <summary>
    /// The People sheet's Town tab (spec 014 §7): how many live here and how happy, who works in town, one row per household (sortable),
    /// and Build a family house.
    /// </summary>
    public static class TownSheet
    {
        public const string ByHappiness = "happiness", BySize = "size", ByJob = "job";

        /// <summary>Workers and Town, over both tabs of the People sheet.</summary>
        internal static void Tabs(ViewContext ctx, SheetVm vm, string tab)
        {
            if (ctx.Sim.State.Citizens == null || ctx.Sim.Config.Game.Population == null) return;
            vm.Tab = tab;
            vm.Tabs = new List<ActionVm>
            {
                ActionVm.Open("tab:workers", ctx.Strings.Get("town.tabWorkers"), new SheetRequest("People", 0)),
                ActionVm.Open("tab:town", ctx.Strings.Get("town.tabTown"), new SheetRequest("Town", 0)),
            };
        }

        /// <summary>The old village as one section (spec 023 §3.5): its households and people, happiness, the children at your school, who can read, the house tax it paid.</summary>
        private static void OldVillage(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!Sim.Core.Town.CohortRules.Joined(sim)) return;
            var s = ctx.Strings;
            Sim.Core.Town.CohortState c = Sim.Core.Town.CohortRules.State(sim);
            int people = Sim.Core.Town.CohortRules.People(sim);
            vm.Lines.Add(LineVm.Header(s.Get("cohort.header")));
            vm.Lines.Add(new LineVm(s.Get("cohort.village"), s.Get("cohort.villageValue", "households", ctx.Fmt.Integer(c.Households), "people", ctx.Fmt.Integer(people)), "cohort", CohortWhy.Village) { Icon = "population" });
            vm.Lines.Add(new LineVm(s.Get("cohort.happiness"), ctx.Fmt.Integer(c.Happiness.RoundToLong()), "cohort", CohortWhy.Happiness) { Icon = "happiness" });
            if (SchoolRules.IsOpen(sim))
                vm.Lines.Add(new LineVm(s.Get("cohort.pupils"), s.Get("cohort.pupilsValue", "n", ctx.Fmt.Integer(Sim.Core.Town.CohortRules.Pupils(sim)), "people", ctx.Fmt.Integer(people)), "cohort", CohortWhy.Pupils) { Icon = "school" });
            vm.Lines.Add(new LineVm(s.Get("cohort.literacy"), ctx.Fmt.Percent(Sim.Core.Town.CohortRules.Literacy(sim)), "cohort", CohortWhy.Literacy));
            vm.Lines.Add(new LineVm(s.Get("cohort.tax"), ctx.Fmt.Coins(c.TaxThis), "cohort", CohortWhy.Tax) { Icon = "coin" });
        }

        /// <summary>Families a time, and the season's news before its button (US-343, Preview 75): a town of 780 families opens as fast as one of 20.</summary>
        public const int PageSize = 20, NewsLines = 5;

        private const string AllNews = "+news";

        /// <summary>The page again in place with other choices: how many families are shown, their order, the whole season's news.</summary>
        private static SheetRequest Again(int shown, string sort, bool news) { return new SheetRequest("Town", shown, news ? sort + AllNews : sort); }

        /// <summary><paramref name="arg"/> is the order, with "+news" when all the season's news shows; <paramref name="shown"/> the families shown (0: the first page).</summary>
        public static SheetVm Build(ViewContext ctx, string arg = null, int shown = 0)
        {
            Simulation sim = ctx.Sim;
            CitizensState town = sim.State.Citizens;
            var s = ctx.Strings;
            bool allNews = arg != null && arg.EndsWith(AllNews, System.StringComparison.Ordinal);
            string sort = string.IsNullOrEmpty(arg) ? ByHappiness : allNews ? arg.Substring(0, arg.Length - AllNews.Length) : arg;
            shown = System.Math.Max(PageSize, shown);
            var vm = new SheetVm { Icon = "population", Title = Mayor.On(sim) ? Mayor.Heading(ctx) : s.Get("people.title") };
            Tabs(ctx, vm, "tab:town");
            int households = town.Households.Count;
            vm.Subtitle = s.Get(town.Family != null ? "town.subtitleFamily" : "town.subtitle", "people", s.Plural("town.people", town.Population), "households", s.Plural("town.households", households));
            if (Sim.Core.Town.TownshipRules.CityReached(sim)) vm.Subtitle = s.Get("town.subtitleCity", "line", vm.Subtitle); // spec 049 §3.7
            if (TitleSheet.Row(ctx) is LineVm title) vm.Lines.Add(title); // spec 053 §3.4: a City's title before all
            LineVm growth = GrowthLine.Row(ctx); // spec 047 §3.2: what holds growth back
            if (growth != null) vm.Lines.Add(growth);
            if (households > 0)
            {
                vm.Lines.Add(new LineVm(s.Get("town.happiness"), ctx.Fmt.Integer(HappinessRules.Town(sim).RoundToLong()), "townHappiness") { Icon = "happiness" });
                HouseholdRules.Jobs(sim, out int inTown, out int adults); // with your family, as its Why? counts them
                if (Sim.Core.Town.TownshipRules.TownReached(sim) && Sim.Core.Town.ElectionRules.Def(sim) != null) // spec 036 §3.7: from the Town the employment rate is Jobs in town
                {
                    JobsCount jobs = JobsInTownRules.Count(sim);
                    vm.Lines.Add(new LineVm(s.Get("town.jobs"), s.Get("election.pct", "n", ctx.Fmt.Integer(jobs.Percent)), ElectionSheet.JobsWhy) { Note = s.Get("town.jobsNote", "jobs", ctx.Fmt.Integer(jobs.Jobs), "force", ctx.Fmt.Integer(jobs.Force)) });
                }
                else vm.Lines.Add(new LineVm(s.Get("town.work"), s.Get("town.workValue", "n", ctx.Fmt.Integer(inTown), "of", ctx.Fmt.Integer(adults)), "employment"));
                if (SchoolRules.On(sim))
                    vm.Lines.Add(new LineVm(s.Get("town.literacy"), s.Get("town.literacyValue", "pct", ctx.Fmt.Integer(SchoolRules.LiteracyRate(sim))), "literacy") { Icon = "school" });
            }
            if (sim.Config.Game.Codex != null && sim.State.Guidance != null) // spec 018 §7: the Codex beside literacy
                vm.Lines.Add(new LineVm(s.Get("town.codex"), s.Get("codex.subtitle", "n", ctx.Fmt.Integer(CodexSheet.Found(sim)), "of", ctx.Fmt.Integer(sim.Config.Game.Codex.Cards.Count)), "codex")
                    { Icon = "codex", Action = ActionVm.Open("codex", s.Get("action.open"), new SheetRequest(CodexSheet.Kind, 0)) });

            vm.Lines.Add(new LineVm(null, null) { Buttons = new List<ActionVm> { BuildButton(ctx) } });
            OldVillage(ctx, vm); // spec 023 §3.5
            ZoningViews.TownRows(ctx, vm); // spec 024 §3.3
            UtilitySheet.TownRows(ctx, vm); // spec 025 §3.1

            List<string> news = TownNews.ThisSeason(ctx);
            if (news.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("town.thisSeason")));
                int lines = allNews || news.Count <= NewsLines + 1 ? news.Count : NewsLines; // never a button for one line more
                for (int i = 0; i < lines; i++) vm.Lines.Add(new LineVm(news[i], null) { Icon = "population" });
                if (lines < news.Count)
                    vm.Lines.Add(new LineVm(null, null) { Wide = ActionVm.Open("replace:news", s.Get("town.newsAll", "n", ctx.Fmt.Integer(news.Count)), Again(shown, sort, true)) });
            }

            // Households, then the empty houses and the ones being built.
            vm.Lines.Add(LineVm.Header(s.Get("town.householdsHeader")));
            if (households == 0) vm.Lines.Add(new LineVm(s.Get("town.nobody"), s.Get("town.nobodyValue")));
            else
            {
                if (households > PageSize)
                    vm.Lines.Add(new LineVm(s.Get("town.find"), s.Get("town.findNote")) { Action = ActionVm.Open("find", s.Get("action.find"), new SheetRequest(FindFamilySheet.Kind, 0)) });
                string next = sort == ByHappiness ? BySize : sort == BySize ? ByJob : ByHappiness;
                var order = new LineVm(s.Get("town.sorted." + sort), null);
                order.Action = ActionVm.Open("sort:" + next, s.Get("town.sortBy." + next), new SheetRequest("Town", 0, next));
                vm.Lines.Add(order);
            }
            List<Household> sorted = Sorted(sim, sort);
            List<Household> page = sorted.GetRange(0, System.Math.Min(shown, sorted.Count));
            for (int i = 0; i < page.Count; i++) vm.Lines.Add(Row(ctx, sorted[i], page));
            if (sorted.Count > shown)
                vm.Lines.Add(new LineVm(s.Get("town.shown", "n", ctx.Fmt.Integer(shown), "all", ctx.Fmt.Integer(sorted.Count)), null)
                    { Wide = ActionVm.Open("replace:more", s.Get("town.showMore", "n", ctx.Fmt.Integer(System.Math.Min(PageSize, sorted.Count - shown))), Again(shown + PageSize, sort, allNews)) });
            HashSet<long> taken = Sim.Core.Town.FlatRules.AllTaken(sim);
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (!HouseRules.IsHouse(sim, b)) continue;
                int free = Sim.Core.Town.FlatRules.Empty(b, taken);
                if (free == 0 || Sim.Core.Town.UpgradeRules.Underway(sim, b.Id) != null) continue;
                vm.Lines.Add(new LineVm(TownWords.Home(ctx, b.Id), Sim.Core.Town.FlatRules.Divided(b) ? s.Plural("town.flatsEmpty", free) : s.Get("town.houseEmpty"), FlatViews.HouseWhy, b.Id) { Icon = "family_house", Note = s.Get("town.houseEmptyNote") });
            }
            foreach (Construction c in town.Constructions)
                vm.Lines.Add(new LineVm(s.Get(c.Pucca ? "town.puccaBuilding" : "town.houseBuilding"), BuildingSheet.HouseValue(ctx, c)) { Icon = "family_house_building" });
            return vm;
        }

        /// <summary>The picture button: Build a family house (60,000), greyed with the reason before the Hamlet or without the money.</summary>
        internal static ActionVm BuildButton(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long cost = HouseCost(sim);
            bool unlocked = HouseRules.Unlocked(sim), cash = sim.State.Ledger.CanAfford(cost - HouseLoanSheet.Loan(sim, cost)); // a home loan may cover the rest (ADR 0071)
            string reason = !unlocked ? s.Get("town.houseLocked") : !cash ? ctx.Reject(RejectReason.InsufficientFunds) : null;
            var a = new ActionVm("buildHouse", s.Get("town.buildHouse"), s.Get("town.buildHouseDetail", "cost", ctx.Fmt.Coins(cost), "rent", ctx.Fmt.Coins(LeaseRules.TypicalRent(sim))),
                ActionKind.Open, reason == null, reason, null, new SheetRequest("HousePlacement", 0));
            a.Icon = "family_house";
            return a;
        }

        public static long HouseCost(Simulation sim)
        {
            if (Sim.Core.Town.ConstructionRules.On(sim)) return Sim.Core.Town.ConstructionRules.Quote(sim, "family_house", Sim.Core.Town.BuildProject.Yours, 1).Total; // spec 025 §3.2: materials and masons
            return MarketRules.Indexed(sim, sim.Config.Game.Buildings[sim.Config.Game.Population.House].Value);
        }

        private static List<Household> Sorted(Simulation sim, string sort)
        {
            var list = new List<Household>(sim.State.Citizens.Households);
            // Least happy first (who needs you), the biggest first, or the most at work in town first; ties by id.
            System.Comparison<Household> by = sort == BySize ? (a, b) => b.Members.Count.CompareTo(a.Members.Count)
                : sort == ByJob ? (a, b) => HappinessRules.Job(sim, b).CompareTo(HappinessRules.Job(sim, a))
                : (System.Comparison<Household>)((a, b) => a.Happiness.CompareTo(b.Happiness));
            list.Sort((a, b) => by(a, b) != 0 ? by(a, b) : a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>A family's row; <paramref name="page"/>: the families shown with it, so that two of one name also say whose they are.</summary>
        internal static LineVm Row(ViewContext ctx, Household x, List<Household> page)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Citizen head = sim.State.Citizens.Citizen(x.Members[0]);
            var note = new List<string> { s.Get("town.rowHappiness", "n", ctx.Fmt.Integer(x.Happiness.RoundToLong())) };
            if (x.RentBehind > 0) note.Add(s.Plural("needs.rentBehind", x.RentBehind));
            if (HouseholdRules.InBuildersHome(sim, x)) note.Add(s.Get("town.builderHome")); // a resident, not one of yours (spec 024 §3.3)
            var related = new List<string>();
            foreach (Household r in Kin.Related(sim, x)) related.Add(TownWords.HouseholdMid(ctx, r, new[] { x })); // of the same name, so by its head
            if (related.Count > 0) note.Add(s.Get("town.related", "list", string.Join(", ", related)));
            var line = new LineVm(TownWords.Household(ctx, x, page), s.Get("town.rowValue", "people", s.Plural("town.people", x.Members.Count), "home", TownWords.Home(ctx, x.HomeId), "income", ctx.Fmt.Coins(x.Income)), "household.income", x.Id)
            {
                Icon = TownWords.Portrait(ctx, head), Note = string.Join(" · ", note),
                NoteTone = x.Happiness >= Fixed.FromInt(ctx.Ui.HappyAbove) && x.RentBehind == 0 ? Tone.Good : Tone.Warn,
                Opens = new SheetRequest("Household", x.Id),
            };
            line.Action = ActionVm.Open("household:" + x.Id, s.Get("action.see"), new SheetRequest("Household", x.Id));
            return line;
        }
    }

    /// <summary>Find a family (US-343, Preview 75): the families with somebody whose name starts with what is typed, its head's first; at most 20.</summary>
    public static class FindFamilySheet
    {
        public const string Kind = "FindFamily";
        public const int Most = 20;

        public static SheetVm Build(ViewContext ctx, string text = null)
        {
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "population", Title = s.Get("town.find"), Subtitle = s.Plural("find.subtitle", ctx.Sim.State.Citizens.Households.Count) };
            vm.Search = new SearchVm { Text = text ?? "", Hint = s.Get("find.hint"), ClearLabel = s.Get("find.clear"), Find = t => Rows(ctx, t) };
            vm.Lines.AddRange(Rows(ctx, text));
            return vm;
        }

        /// <summary>The families for a text: those whose head's name fits first, then those with another member's; in the order they came.</summary>
        public static List<Household> Find(ViewContext ctx, string text)
        {
            var heads = new List<Household>();
            var others = new List<Household>();
            text = (text ?? "").Trim();
            if (text.Length == 0) return heads;
            CitizensState town = ctx.Sim.State.Citizens;
            foreach (Household x in town.Households)
                for (int i = 0; i < x.Members.Count; i++)
                {
                    if (!Fits(TownWords.Name(ctx, town.Citizen(x.Members[i])), text)) continue;
                    (i == 0 ? heads : others).Add(x);
                    break;
                }
            heads.AddRange(others);
            return heads;
        }

        /// <summary>The name, or a later word of it, starts with the text, whatever the capitals.</summary>
        private static bool Fits(string name, string text)
        {
            for (int at = 0; at >= 0 && at < name.Length; )
            {
                if (string.Compare(name, at, text, 0, text.Length, System.StringComparison.OrdinalIgnoreCase) == 0) return true;
                at = name.IndexOf(' ', at);
                if (at >= 0) at++;
            }
            return false;
        }

        private static List<LineVm> Rows(ViewContext ctx, string text)
        {
            var s = ctx.Strings;
            var lines = new List<LineVm>();
            if (string.IsNullOrWhiteSpace(text)) return lines;
            List<Household> found = Find(ctx, text);
            if (found.Count == 0)
            {
                lines.Add(new LineVm(s.Get("find.none"), s.Get("find.noneNote")));
                return lines;
            }
            lines.Add(new LineVm(found.Count > Most ? s.Get("find.first", "n", ctx.Fmt.Integer(Most), "all", ctx.Fmt.Integer(found.Count)) : s.Plural("find.found", found.Count), null));
            CitizensState town = ctx.Sim.State.Citizens;
            found = found.GetRange(0, System.Math.Min(Most, found.Count));
            for (int i = 0; i < found.Count; i++)
            {
                LineVm row = TownSheet.Row(ctx, found[i], found);
                if (!Fits(TownWords.Name(ctx, town.Citizen(found[i].Members[0])), text.Trim())) // why this family: somebody else in it has the name
                    foreach (long id in found[i].Members)
                    {
                        if (!Fits(TownWords.Name(ctx, town.Citizen(id)), text.Trim())) continue;
                        row.Note = s.Get("find.livesHere", "name", TownWords.First(ctx, town.Citizen(id))) + " · " + row.Note;
                        break;
                    }
                lines.Add(row);
            }
            return lines;
        }
    }

    /// <summary>
    /// A household's card (spec 014 §7): its family as a small tree, each member, the season's budget as a pie with Engel's Why?, savings,
    /// rent, and its needs with what would help.
    /// </summary>
    public static class HouseholdSheet
    {
        public static SheetVm Build(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Household x = sim.State.Citizens?.Household(id);
            var s = ctx.Strings;
            if (x == null) return new SheetVm { Icon = "population", Title = s.Get("town.gone") };
            var vm = new SheetVm
            {
                Icon = TownWords.Portrait(ctx, sim.State.Citizens.Citizen(x.Members[0])), Title = TownWords.Household(ctx, x),
                Subtitle = s.Get("household.subtitle", "home", FlatViews.Where(ctx, x), "people", s.Plural("town.people", x.Members.Count)),
            };
            bool answerFirst = Sim.Core.People.LeaseRules.Applies(sim, x) && Sim.Core.People.LeaseRules.InLastSeason(sim, x) && Sim.Core.People.LeaseRules.Options(sim, x).CardDue;
            if (answerFirst) { vm.Lines.Add(LineVm.Header(s.Get("household.leaseHeader"))); LeaseViews.SheetRows(ctx, x, vm.Lines); } // a lease to answer comes first: the bell brought you here for it
            if (x.Members.Count > 1) vm.Lines.Add(new LineVm(null, null) { Tree = Tree(ctx, x) });

            vm.Lines.Add(LineVm.Header(s.Get("household.members")));
            foreach (long m in x.Members)
            {
                Citizen c = sim.State.Citizens.Citizen(m);
                var line = new LineVm(TownWords.First(ctx, c), s.Get("household.memberValue", "age", ctx.Fmt.Integer(CitizenRules.Age(sim, c)), "stage", TownWords.Stage(ctx, c)), "citizen.age", c.Id)
                    { Icon = TownWords.Portrait(ctx, c), Note = TownWords.Job(ctx, c), Opens = new SheetRequest("Citizen", c.Id) };
                line.Action = ActionVm.Open("citizen:" + c.Id, s.Get("action.see"), new SheetRequest("Citizen", c.Id));
                vm.Lines.Add(line);
            }

            if (x.Away) vm.Lines.Add(new LineVm(s.Get("away.now"), s.Get(x.AwayHomeId == 0 ? "away.nowRelatives" : "away.nowYours"), FlatViews.AwayWhy, x.Id));

            vm.Lines.Add(LineVm.Header(s.Get("household.money")));
            vm.Lines.Add(new LineVm(s.Get("household.income"), ctx.Fmt.Coins(x.Income), "household.income", x.Id));
            vm.Lines.Add(new LineVm(s.Get("household.budget"), s.Get("household.budgetValue", "pct", ctx.Fmt.Percent(Share(x.Food, x.Income))), "household.budget", x.Id) { Pie = Pie(ctx, x) });
            vm.Lines.Add(new LineVm(s.Get("household.savings"), ctx.Fmt.Coins(x.Savings), "household.savings", x.Id));
            vm.Lines.Add(new LineVm(s.Get("household.rent"), RentText(ctx, x), "household.rent", x.Id));
            BillViews.Family(ctx, x, vm.Lines); // spec 045 §7
            if (!answerFirst) LeaseViews.SheetRows(ctx, x, vm.Lines); // the lease: when it ends and, in its last season, your answer (US-240)

            vm.Lines.Add(LineVm.Header(s.Get("household.needs")));
            vm.Lines.Add(new LineVm(s.Get("household.happiness"), ctx.Fmt.Integer(x.Happiness.RoundToLong()), "household.happiness", x.Id) { Icon = "happiness" });
            vm.Lines.AddRange(NeedsView.Rows(ctx, x));
            return vm;
        }

        private static Fixed Share(long part, long whole) { return whole <= 0 ? Fixed.Zero : Fixed.FromRatio(part, whole); }

        internal static string RentText(ViewContext ctx, Household x)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (HouseholdRules.InHut(sim, x)) return s.Get("household.rentHut");
            if (x.Rent == 0) return s.Get("household.rentInKind");
            if (HouseholdRules.InBuildersHome(sim, x) && x.RentBehind == 0) return s.Get("household.rentBuilder", "rent", ctx.Fmt.Coins(x.Rent)); // paid to the builder
            return x.RentBehind > 0 ? s.Plural("needs.rentBehind", x.RentBehind) : s.Get("household.rentPaid", "rent", ctx.Fmt.Coins(x.Rent));
        }

        /// <summary>The season's budget (§3.5) as slices: food, rent, clothing, health, schooling, leisure, saved; empty ones left out.</summary>
        internal static List<PieSliceVm> Pie(ViewContext ctx, Household x)
        {
            var slices = new List<PieSliceVm>();
            long total = x.Food + x.Rent + x.Clothing + x.HealthCare + x.Schooling + x.PowerBill + x.WaterBill + x.Leisure + x.Saved;
            // Household goods (spec 043 §3.8): what the split set aside for them, never more than the income has left.
            long goods = System.Math.Max(0, System.Math.Min(Sim.Core.Business.BazaarRules.GoodsBudget(ctx.Sim, x.Income), x.Income - total));
            total += goods;
            void Add(string key, long amount)
            {
                if (amount <= 0 || total <= 0) return;
                slices.Add(new PieSliceVm(ctx.Strings.Get("budget." + key), (int)((amount * 200 + total) / (total * 2)), ctx.Fmt.Coins(amount), key)); // rounded, as the Budget row
            }
            Add("food", x.Food);
            Add("rent", x.Rent);
            Add("clothing", x.Clothing);
            Add("health", x.HealthCare);
            Add("schooling", x.Schooling);
            Add("household", goods);
            Add("bills", x.PowerBill + x.WaterBill);
            Add("leisure", x.Leisure);
            Add("saved", x.Saved);
            return slices;
        }

        /// <summary>The family by generation: whoever has a parent here sits below them, a spouse beside, oldest first in a row.</summary>
        internal static FamilyTreeVm Tree(ViewContext ctx, Household x)
        {
            Simulation sim = ctx.Sim;
            var members = new List<Citizen>();
            foreach (long m in x.Members) members.Add(sim.State.Citizens.Citizen(m));
            var depth = new Dictionary<long, int>(); // keyed lookups only
            int Depth(Citizen c)
            {
                if (depth.TryGetValue(c.Id, out int d)) return d;
                depth[c.Id] = 0; // a guard against a loop in bad data
                Citizen parent = members.Find(p => Kin.IsChildOf(c, p.Id));
                Citizen spouse = parent == null ? members.Find(p => p.Id == c.Spouse) : null;
                d = parent != null ? Depth(parent) + 1 : spouse != null && members.Exists(p => Kin.IsChildOf(spouse, p.Id)) ? Depth(spouse) : 0;
                depth[c.Id] = d;
                return d;
            }
            var tree = new FamilyTreeVm();
            var sorted = new List<Citizen>(members);
            sorted.Sort((a, b) => a.BornSeason != b.BornSeason ? a.BornSeason.CompareTo(b.BornSeason) : a.Id.CompareTo(b.Id));
            foreach (Citizen c in sorted)
            {
                int d = Depth(c);
                while (tree.Generations.Count <= d) tree.Generations.Add(new List<TreePersonVm>());
                List<TreePersonVm> row = tree.Generations[d];
                if (row.Exists(p => p.CitizenId == c.Id)) continue;
                row.Add(new TreePersonVm(TownWords.NameAgeFrom(ctx, c), TownWords.Portrait(ctx, c), c.Id));
                Citizen spouse = members.Find(p => p.Id == c.Spouse);
                if (spouse != null && !row.Exists(p => p.CitizenId == spouse.Id))
                    row.Add(new TreePersonVm(TownWords.NameAgeFrom(ctx, spouse), TownWords.Portrait(ctx, spouse), spouse.Id) { SpouseOfPrevious = true });
            }
            tree.Generations.RemoveAll(g => g.Count == 0);
            return tree;
        }
    }

    /// <summary>
    /// A citizen's card (spec 014 §7): portrait, age and stage, job, skill, traits, health, story, and close family with links; the
    /// departed fold into one line.
    /// </summary>
    public static class CitizenSheet
    {
        /// <summary>
        /// Offer work as a hand (ADR 0083 §3), only for an adult who works outside: for anyone else the Work line beside it already says
        /// why not (too young, retired, a job in town), so a greyed button would only repeat it (Editor review, 2026-10-30).
        /// </summary>
        private static ActionVm OfferWork(ViewContext ctx, Citizen c)
        {
            if (!HouseholdRules.WorksOutside(ctx.Sim, c)) return null;
            return ActionVm.Open("offerWork:" + c.Id, ctx.Strings.Get("citizen.offerWork"), new SheetRequest("TownOffer", c.Id));
        }

        /// <summary>
        /// Where a citizen is with reading (spec 018 §3.2): primary (arrived with it, or finished at the village school), an adult
        /// class, in the class now, at school, not yet of school age, no school yet, or none.
        /// </summary>
        public static string SchoolingKey(Simulation sim, Citizen c)
        {
            bool school = SchoolRules.On(sim);
            if (Sim.Core.Town.CollegeRules.IsGraduate(c)) return "graduate";
            if (Sim.Core.Town.CollegeRules.Studying(c)) return "college";
            if (c.Education == Sim.Core.Town.SecondarySchoolRules.Level) return "secondary";
            if (Sim.Core.Town.SecondarySchoolRules.On(sim) && Sim.Core.Town.SecondarySchoolRules.IsPupil(sim, c)) return "secondaryPupil";
            if (c.Education == 2) return "adultClass";
            if (c.Literate) return school && c.SchoolYears >= SchoolRules.Def(sim).PrimaryYears ? "villagePrimary" : "primary";
            if (!school || !c.Living) return "none";
            if (SchoolRules.ClassRunning(sim) && SchoolRules.State(sim).Class.Contains(c.Id)) return "inClass";
            int age = CitizenRules.Age(sim, c);
            SchoolDef d = SchoolRules.Def(sim);
            if (age < d.PupilAgeMin) return "notYet";
            if (age <= d.PupilAgeMax) return SchoolRules.IsOpen(sim) ? "pupil" : "noSchool";
            return "none";
        }

        public static string Schooling(ViewContext ctx, Citizen c)
        {
            string key = SchoolingKey(ctx.Sim, c);
            if (key == "secondaryPupil") return ctx.Strings.Get("citizen.school.secondaryPupil", "year", ctx.Fmt.Integer(c.SecondaryYears + 1), "years", ctx.Fmt.Integer(Sim.Core.Town.SecondarySchoolRules.Def(ctx.Sim).Years));
            if (key == "college") return ctx.Strings.Get("citizen.school.college", "n", ctx.Fmt.Integer(CollegeSheet.SeasonOf(ctx.Sim, c)), "of", ctx.Fmt.Integer(Sim.Core.Town.CollegeRules.Def(ctx.Sim).Years));
            if (key == "graduate") return ctx.Strings.Get("citizen.school.graduate", "subject", CollegeSheet.Trade(ctx, c.Subject));
            return key == "pupil" ? ctx.Strings.Get("citizen.schoolPupil", "year", ctx.Fmt.Integer(c.SchoolYears + 1), "years", ctx.Fmt.Integer(SchoolRules.Def(ctx.Sim).PrimaryYears))
                : ctx.Strings.Get("citizen.school." + key);
        }

        public static SheetVm Build(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Citizen c = sim.State.Citizens?.Citizen(id);
            if (c == null) return new SheetVm { Icon = "population", Title = s.Get("town.gone") };
            int age = CitizenRules.Age(sim, c);
            bool mine = c.Living && sim.State.Citizens.InFamily(c); // one of your family (spec 035 §7, Preview 48)
            var vm = new SheetVm { Icon = TownWords.Portrait(ctx, c), Title = TownWords.Name(ctx, c), Subtitle = Gone(ctx, c) ?? (mine ? FamilyCard.Subtitle(ctx, c) : TownWords.Job(ctx, c)) };
            vm.Lines.Add(new LineVm(s.Get("citizen.age"), s.Get("citizen.ageValue", "age", ctx.Fmt.Integer(age), "stage", TownWords.Stage(ctx, c)), "citizen.age", c.Id));
            if (c.Living)
            {
                Household home = sim.State.Citizens.Household(c.HouseholdId);
                if (mine)
                    vm.Lines.Add(new LineVm(s.Get("citizen.home"), FamilyCard.LivesWith(ctx), "home", sim.State.Farm.Founder.HomeStep) { Opens = new SheetRequest("Founder", 0) });
                else if (home != null)
                    vm.Lines.Add(new LineVm(s.Get("citizen.home"), FlatViews.Where(ctx, home) + " · " + TownWords.LivesWith(ctx, home), "household.home", home.Id)
                        { Opens = new SheetRequest("Household", home.Id) });
                if (!mine) // your family's work is its own section below
                {
                    var job = new LineVm(s.Get("citizen.job"), TownWords.Job(ctx, c), c.Job == CitizenJob.Hand ? null : "citizen.job", c.Id);
                    if (c.Job == CitizenJob.Hand) job.Action = ActionVm.Open("hand:" + c.HandId, s.Get("action.see"), new SheetRequest("Hand", c.HandId));
                    else job.Action = OfferWork(ctx, c);
                    if (Sim.Core.Town.ScholarshipRules.Of(sim, c.Id) is Sim.Core.Town.Scholarship gone && gone.StudyLeft > 0) job.Note = s.Plural("town.job.awayBack", gone.StudyLeft);
                    if (Sim.Core.Town.CollegeRules.Studying(c)) job.Note = s.Get("college.jobNote", "n", ctx.Fmt.Integer(CollegeSheet.SeasonOf(sim, c)), "of", ctx.Fmt.Integer(Sim.Core.Town.CollegeRules.Def(sim).Years));
                    if (c.Job == CitizenJob.Machine && sim.State.People.Workers.Find(x => x.CitizenId == c.Id && Sim.Core.Equipment.OperatorRules.IsPlace(x.Place)) is Worker op
                        && Sim.Core.Equipment.EquipmentRules.OfKind(sim, Sim.Core.Equipment.OperatorRules.KindOf(op.Place)) is Sim.Core.Equipment.Machine worked) // spec 044 §3.9
                        job.Note = s.Get("town.job.machinePay", "wage", ctx.Fmt.Coins(op.Wage),
                            "saves", WhyView.Hours(ctx, Sim.Core.Equipment.OperatorRules.SavedHours(sim, worked, Sim.Core.Equipment.EquipmentRules.Cover(sim))));
                    vm.Lines.Add(job);
                }
            }
            string from = TownWords.Village(ctx, c);
            if (from != null) vm.Lines.Add(new LineVm(s.Get("citizen.from"), from));
            if (!HouseholdRules.IsChild(sim, c))
            {
                // A hand's skill grows on the hand (owner finding, 2026-11-14): while they work for you the card shows that, not the one they came with.
                Sim.Core.People.Hand job = c.Job == CitizenJob.Hand ? sim.State.People?.Hand(c.HandId) : null;
                int skill = (int)(job != null ? job.Skill : c.Skill).RoundToLong();
                vm.Lines.Add(new LineVm(s.Get("hand.skill"), PeopleWords.Band(ctx, skill)) { Stars = PeopleWords.Stars(ctx, skill, skill) });
                foreach (int t in new[] { c.Trait1, c.Trait2 })
                    vm.Lines.Add(new LineVm(PeopleWords.Trait(ctx, t), s.Get(sim.Config.Game.People.Traits[t].NameKey + ".why")));
            }
            vm.Lines.Add(new LineVm(s.Get("citizen.health"), ctx.Rating(c.Health), "citizen.health", c.Id));
            vm.Lines.Add(new LineVm(s.Get("citizen.school"), Schooling(ctx, c), "citizen.school", c.Id));
            if (c.TuitionSeasons > 0) // US-244: seasons sat at a tuition centre
                vm.Lines.Add(new LineVm(s.Get("citizen.tuition"), s.Plural("citizen.tuitionValue", c.TuitionSeasons), "citizen.tuition", c.Id) { Icon = "school" });
            if (mine) FamilyCard.Work(ctx, vm, c);

            if (c.Story.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("citizen.story")));
                foreach (StoryLine l in c.Story)
                    vm.Lines.Add(new LineVm(s.Get("story." + l.Kind, "name", TownWords.First(ctx, c), "other", Other(ctx, l)), ReportSheet.PeriodName(ctx, CitizenRules.SeasonOf(sim, l.At)), "calendar"));
            }

            List<KeyValuePair<string, Citizen>> family = Kin.Close(sim, c);
            Household own = c.Living ? sim.State.Citizens.Household(c.HouseholdId) : null;
            bool away = c.Job == CitizenJob.Hand && own != null && HouseholdRules.InHut(sim, own); // §3.3: a hand's family stays home
            if (family.Count > 0 || away || mine)
            {
                vm.Lines.Add(LineVm.Header(s.Get("citizen.family")));
                if (mine) vm.Lines.Add(FamilyCard.Founder(ctx, c)); // you, at the head of the family
                if (away) vm.Lines.Add(new LineVm(s.Get("citizen.familyHome"), TownWords.Village(ctx, c) ?? s.Get("citizen.elsewhere"), "hand.home", c.HandId));
                int departed = 0;
                foreach (KeyValuePair<string, Citizen> k in family)
                {
                    if (!k.Value.Living) { departed++; continue; }
                    vm.Lines.Add(Relative(ctx, c, k.Key, k.Value));
                }
                if (departed > 0)
                {
                    var fold = new LineVm(s.Plural("citizen.departed", departed), null) { Opens = new SheetRequest("Departed", c.Id) };
                    fold.Action = ActionVm.Open("departed", s.Get("action.see"), new SheetRequest("Departed", c.Id));
                    vm.Lines.Add(fold);
                }
            }
            return vm;
        }

        /// <summary>Those of a citizen's close family who have passed away or moved away, greyed (opened from the folded line).</summary>
        public static SheetVm Departed(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Citizen c = sim.State.Citizens?.Citizen(id);
            var vm = new SheetVm { Icon = "population", Title = ctx.Strings.Get("citizen.departedTitle", "family", c == null ? "" : TownWords.FamilyOf(ctx, c.Name)) };
            if (c == null) return vm;
            foreach (KeyValuePair<string, Citizen> k in Kin.Close(sim, c))
                if (!k.Value.Living)
                    vm.Lines.Add(new LineVm(TownWords.Name(ctx, k.Value) + " · " + ctx.Strings.Get("kin." + k.Key), Gone(ctx, k.Value), "citizen.age", k.Value.Id) { Icon = TownWords.Portrait(ctx, k.Value), NoteTone = Tone.Plain });
            return vm;
        }

        /// <summary>"passed away at 70", "moved to Rampur" or "married, lives in Rampur"; null while here.</summary>
        private static string Gone(ViewContext ctx, Citizen c)
        {
            if (c.Living) return null;
            if (c.Gone == CitizenGone.Died) return ctx.Strings.Get("citizen.died", "age", ctx.Fmt.Integer(CitizenRules.Age(ctx.Sim, c)));
            return ctx.Strings.Get(c.Gone == CitizenGone.MarriedAway ? "citizen.marriedAway" : "citizen.left", "village", TownWords.Village(ctx, c) ?? ctx.Strings.Get("citizen.elsewhere"));
        }

        private static LineVm Relative(ViewContext ctx, Citizen me, string relation, Citizen k)
        {
            var s = ctx.Strings;
            string where = k.HouseholdId == me.HouseholdId ? s.Get("kin.livesHere")
                : s.Get("kin.livesIn", "home", TownWords.Home(ctx, ctx.Sim.State.Citizens.Household(k.HouseholdId)?.HomeId ?? 0));
            string value = s.Get("kin.value", "relation", s.Get("kin." + relation), "age", ctx.Fmt.Integer(CitizenRules.Age(ctx.Sim, k)));
            if (TownWords.MarriedIn(k)) value = s.Get("kin.from", "value", value, "village", TownWords.Village(ctx, k));
            var line = new LineVm(TownWords.Name(ctx, k), value, "citizen.age", k.Id)
                { Icon = TownWords.Portrait(ctx, k), Note = TownWords.Job(ctx, k) + " · " + where, Opens = new SheetRequest("Citizen", k.Id) };
            line.Action = ActionVm.Open("citizen:" + k.Id, s.Get("action.see"), new SheetRequest("Citizen", k.Id));
            return line;
        }

        private static string Other(ViewContext ctx, StoryLine l)
        {
            Citizen o = l.Other == 0 ? null : ctx.Sim.State.Citizens.Citizen(l.Other);
            return o == null ? "" : TownWords.First(ctx, o);
        }
    }

    /// <summary>Where a family house can go (spec 014 §3.13): every owned farm acre and the quarters, lit where it may, the reason where not.</summary>
    public static class HousePlacement
    {
        public static List<HutPlaceVm> Places(ViewContext ctx)
        {
            var list = new List<HutPlaceVm>();
            Simulation sim = ctx.Sim;
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (t.Terrain != Terrain.Farm && t.Terrain != Terrain.Quarters || !sim.State.Land.Parcels[t.ParcelId].Owned) continue;
                RejectReason r = HouseRules.Place(sim, t.Id); // where it may stand; the money is the build buttons' (cash or a home loan)
                list.Add(new HutPlaceVm { TileId = t.Id, Allowed = r == RejectReason.None, Reason = r == RejectReason.None ? null : Reason(ctx, t.Id, r) });
            }
            return list;
        }

        public static string ReasonFor(ViewContext ctx, int tileId)
        {
            RejectReason r = HouseRules.Place(ctx.Sim, tileId);
            return r == RejectReason.None ? null : Reason(ctx, tileId, r);
        }

        /// <summary>The refusal in words: "Something is growing here", "This acre has 2 houses".</summary>
        private static string Reason(ViewContext ctx, int tileId, RejectReason r)
        {
            if (r == RejectReason.TileOccupied) return ctx.Strings.Get("house.growing");
            if (r == RejectReason.NoRoom && ctx.Sim.State.Land.Tiles[tileId].Terrain == Terrain.Farm)
                return ctx.Strings.Get("house.full", "n", ctx.Fmt.Integer(ctx.Sim.Config.Game.Population.HousesPerAcre));
            return ctx.Reject(r);
        }

        public static ActionVm Confirm(ViewContext ctx, int tileId)
        {
            if (FlatViews.Chooses(ctx.Sim)) // a family house or a pucca one: the sheet asks (US-303)
            {
                string reason = ReasonFor(ctx, tileId);
                return new ActionVm("buildHere", ctx.Strings.Get("action.buildHere"), null, ActionKind.Primary, reason == null, reason, null, new SheetRequest(FlatViews.BuildKind, tileId));
            }
            return ActionVm.Checked(ctx, "buildHere", ctx.Strings.Get("action.buildHere"), ctx.Fmt.Coins(TownSheet.HouseCost(ctx.Sim)), ActionKind.Primary, at => new BuildFamilyHouse(at, tileId));
        }

        /// <summary>"With a home loan": opens the loan's terms for this acre, greyed with the reason when the bank won't lend or the place won't do.</summary>
        public static ActionVm WithLoan(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            long cost = TownSheet.HouseCost(sim), loan = HouseLoanSheet.Loan(sim, cost);
            string reason = ReasonFor(ctx, tileId);
            if (reason == null && loan == 0) reason = ctx.Strings.Get("houseLoan.none");
            if (reason == null && !sim.State.Ledger.CanAfford(cost - loan)) reason = ctx.Reject(RejectReason.InsufficientFunds);
            return new ActionVm("houseLoan", ctx.Strings.Get("houseLoan.button"), ctx.Strings.Get("houseLoan.down", "amount", ctx.Fmt.Coins(cost - loan)),
                ActionKind.Open, reason == null, reason, null, new SheetRequest("HouseLoan", tileId));
        }
    }

    /// <summary>Building a family house with the bank's home loan (ADR 0071, as the dairy loan): what it lends, the down payment, one row per term.</summary>
    public static class HouseLoanSheet
    {
        /// <summary>The most the bank lends toward a house (its limit with the house counted at houseLtv), in whole thousands; 0 below its minimum.</summary>
        public static long Loan(Simulation sim, long cost)
        {
            if (sim.State.Credit == null) return 0;
            int bank = LandLoanSheet.Bank(sim);
            if (bank < 0 || sim.Config.Game.Credit.Lenders[bank].HouseLtv <= Fixed.Zero) return 0;
            long loan = System.Math.Min(cost, CreditRules.Limit(sim, bank, 0, 0, cost).Limit) / (1000 * Money.Coin) * (1000 * Money.Coin);
            return loan < sim.Config.Game.Credit.Lenders[bank].MinAmount ? 0 : loan;
        }

        public static SheetVm Build(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long cost = TownSheet.HouseCost(sim), loan = Loan(sim, cost);
            int bank = LandLoanSheet.Bank(sim);
            var vm = new SheetVm
            {
                Icon = "family_house", Title = s.Get("houseLoan.title"),
                Subtitle = s.Get("landLoan.subtitle", "price", ctx.Fmt.Coins(cost), "loan", ctx.Fmt.Coins(loan), "down", ctx.Fmt.Coins(cost - loan)),
            };
            vm.Lines.Add(new LineVm(s.Get("houseLoan.why"), null));
            if (loan == 0)
            {
                vm.Lines.Add(new LineVm(s.Get("houseLoan.none"), null));
                return vm;
            }
            LenderDef l = sim.Config.Game.Credit.Lenders[bank];
            foreach (int term in BorrowSheet.Terms(l))
            {
                int tm = term;
                LoanPlanVm plan = BorrowSheet.Plan(sim, bank, loan, term);
                vm.Lines.Add(new LineVm(s.Plural("borrow.over", term), s.Get("borrow.termValue", "first", ctx.Fmt.Coins(plan.Payments[0]),
                    "last", ctx.Fmt.Coins(plan.Payments[plan.Payments.Count - 1]), "interest", ctx.Fmt.Coins(plan.TotalInterest)), "borrow", bank * 1000 + term)
                {
                    Action = ActionVm.Checked(ctx, "houseLoan:" + term, s.Get("action.buildHere"), ctx.Fmt.Coins(cost - loan), ActionKind.Primary,
                        at => new BuildFamilyHouse(at, tileId, new Financing(l.Id, loan, tm))),
                });
            }
            return vm;
        }
    }

    /// <summary>An acre with family houses (spec 014 §7): its houses and who lives in each, and a place for another.</summary>
    public static class HomesteadSheet
    {
        public static SheetVm Build(ViewContext ctx, Tile tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "family_house", Title = s.Get("homestead.title"), Subtitle = s.Plural("homestead.subtitle", HouseRules.HousesOn(sim, tile.Id)) };
            bool rising = Sim.Core.Town.BigBuildingRules.Underway(sim, tile.Id) != null, big = rising || Sim.Core.Town.BigBuildingRules.Standing(sim, tile.Id).Exists(b => b.Layout == HouseLayout.BigBuilding);
            if (big) vm.Subtitle = s.Get(rising ? "big.subtitleWorks" : "big.subtitle"); // spec 047 §3.3, Preview 76
            LineVm offer = BigBuildingSheet.Offer(ctx, tile.Id);
            if (offer != null) vm.Lines.Add(offer);
            AddHouses(ctx, vm, tile.Id);
            if (!big && Sim.Core.Town.UpgradeRules.On(sim) && HouseRules.HousesOn(sim, tile.Id) > 0) vm.Lines.Add(new LineVm(s.Get("upgrade.note"), null));
            LineVm value = LandValueViews.AcreRow(ctx, tile.Id); // from the Township (spec 024 §3.1)
            if (value != null) vm.Lines.Add(value);
            int free = sim.Config.Game.Population.HousesPerAcre - HouseRules.HousesOn(sim, tile.Id);
            if (free > 0) vm.Lines.Add(new LineVm(s.Plural("homestead.free", free), null));
            if (free > 0) vm.Actions.Add(BuildHere(ctx, tile.Id));
            return vm;
        }

        /// <summary>One row per house on the tile: who lives there (opens the household), empty, or being built.</summary>
        internal static void AddHouses(ViewContext ctx, SheetVm vm, int tileId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (Sim.Core.Town.BigBuildingRules.Underway(sim, tileId) is Sim.Core.Town.BuildProject rising && rising.Owner == Sim.Core.Town.BuildProject.Yours)
            {
                BigBuildingSheet.Works(ctx, vm, tileId, rising);
                return;
            }
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (!HouseRules.IsHouse(sim, b) || b.TileId != tileId) continue;
                if (Sim.Core.Town.FlatRules.Divided(b))
                {
                    FlatViews.HouseRows(ctx, vm, b); // let by the floor (US-303)
                    continue;
                }
                Household x = sim.State.Citizens.Households.Find(h => h.HomeId == b.Id);
                var line = new LineVm(TownWords.Home(ctx, b.Id), x == null ? s.Get("town.houseEmpty") : TownWords.Household(ctx, x)) { Icon = "family_house" };
                if (x != null) line.Action = ActionVm.Open("household:" + x.Id, s.Get("action.see"), new SheetRequest("Household", x.Id));
                else if (b.ForSale) BuildToSellSheets.HouseRow(ctx, line, b); // built to sell: waiting for a family
                else if (Sim.Core.Town.UpgradeRules.Underway(sim, b.Id) == null) line.Note = s.Get("town.houseEmptyNote"); // nobody moves into a home under works
                if (x == null || !x.Away) vm.Lines.Add(line);
                UpgradeSheet.Rows(ctx, vm, b); // pucca: the offer, why not, or the work under way (US-152)
                FlatViews.AwayRows(ctx, vm, b); // who is away from it while it is worked on, or lodging in it
                if (!b.Builders && !b.ForSale && Sim.Core.Town.UpgradeRules.Underway(sim, b.Id) == null)
                    ShopHouseRows.Convert(ctx, vm, b); // straight to a shop-house, no need to divide first (spec 037 §3.3)
            }
            foreach (Construction c in sim.State.Citizens.Constructions)
                if (c.TileId == tileId)
                {
                    vm.Lines.Add(new LineVm(s.Get(c.Pucca ? "town.puccaBuilding" : "town.houseBuilding"), BuildingSheet.HouseValue(ctx, c)) { Icon = "family_house_building" });
                    Sim.Core.Town.BuildProject site = BuildingSheet.Of(sim, c);
                    if (site != null) BuildingSheet.Site(ctx, vm, site);
                }
        }

        public const string CostWhy = "familyHouse";

        /// <summary>The Why? of a family house on an acre: what it costs and what it would let for there.</summary>
        internal static WhyVm WhyCost(ViewContext ctx, long tileId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new WhyVm { Title = s.Get("why.familyHouse.title"), Value = ctx.Fmt.Coins(TownSheet.HouseCost(sim)) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.familyHouse.rent"), ctx.Fmt.Coins(Sim.Core.People.LeaseRules.MarketRent(sim, (int)tileId))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.familyHouse.text"), null));
            vm.Footnote = s.Get("why.householdRent.lesson");
            return vm;
        }

        /// <summary>
        /// Family house as a row with its own button on an empty field (ADR 0233): from the Hamlet, on any field you own, bought or inherited. From the
        /// Township homes go on Homes land, so a bought field says the next step and the inherited acres, which never change use, show no row.
        /// </summary>
        public static LineVm Row(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            if (sim.State.Citizens == null || sim.Config.Game.Population == null || !HouseRules.Unlocked(sim)) return null;
            int parcelId = sim.State.Land.Tiles[tileId].ParcelId;
            Parcel parcel = sim.State.Land.Parcels[parcelId];
            string next = null;
            if (Sim.Core.Town.LandUseRules.On(sim) && Sim.Core.Town.LandUseRules.UseOf(sim, parcelId) != Sim.Core.Town.Zone.Residential)
            {
                if (parcel.Protected) return null;
                next = ctx.Strings.Get(parcel.InPlan ? "house.needsHomes" : "house.needsPlan");
            }
            ActionVm build = BuildHere(ctx, tileId);
            return new LineVm(ctx.Strings.Get("house.row"), build.Detail, CostWhy, tileId) { Action = build.As(ctx.Strings.Get("action.build"), next) };
        }

        /// <summary>
        /// Build a family house on this acre (an empty field's sheet and the homestead's): the cost, or the sim's reason; short of
        /// the price but not the down payment, "With a home loan" in its place (ADR 0071, as the placement bar).
        /// </summary>
        internal static ActionVm BuildHere(ViewContext ctx, int tileId)
        {
            if (FlatViews.Chooses(ctx.Sim)) // the kind is chosen first (US-303)
            {
                string reason = HousePlacement.ReasonFor(ctx, tileId);
                return new ActionVm("buildHome", ctx.Strings.Get("buildHome.title"), ctx.Strings.Get("buildHome.from", "cost", ctx.Fmt.Coins(TownSheet.HouseCost(ctx.Sim))), ActionKind.Secondary, reason == null, reason, null,
                    new SheetRequest(FlatViews.BuildKind, tileId));
            }
            return BuildKutcha(ctx, tileId);
        }

        /// <summary>A family house for cash, or with the home loan when cash is short.</summary>
        internal static ActionVm BuildKutcha(ViewContext ctx, int tileId)
        {
            ActionVm cash = ActionVm.Checked(ctx, "buildHouse", ctx.Strings.Get("town.buildHouse"), ctx.Fmt.Coins(TownSheet.HouseCost(ctx.Sim)), ActionKind.Secondary,
                at => new BuildFamilyHouse(at, tileId));
            if (cash.Enabled) return cash;
            ActionVm loan = HousePlacement.WithLoan(ctx, tileId);
            if (!loan.Enabled) return cash;
            return new ActionVm(loan.Id, cash.Label, ctx.Strings.Get("houseLoan.fieldDetail", "amount", loan.Detail), ActionKind.Secondary, true, null, null, loan.Opens);
        }
    }
}
