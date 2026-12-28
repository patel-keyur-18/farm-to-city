using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Maths;

namespace Sim.Core.People
{
    /// <summary>
    /// The founder's family (spec 035, ADR 0213): Dadi's match and the wedding, the ageless wife, the family's hours on the fields and the living
    /// cost scale. The family are citizens in the founder's household (<see cref="CitizensState.Family"/>), outside the town's households.
    /// </summary>
    public static class FamilyRules
    {
        // Seeded draws for the founder (citizen id 0 is never used): (0 × 16 + key) beside PopulationRules' keys 1–11.
        internal const ulong MatchVillageKey = 12, FamilyBirthKey = 13;

        public static FamilyDefs Defs(Simulation sim) { return sim.Config.Game?.Family; }

        /// <summary>The family's content and the citizens it joins are there.</summary>
        public static bool On(Simulation sim) { return Defs(sim) != null && sim.State.Citizens != null && sim.State.Farm != null; }

        public static bool Married(Simulation sim) { return sim.State.Farm != null && sim.State.Farm.Founder.WifeId != 0; }

        public static Citizen Wife(Simulation sim) { return Married(sim) ? sim.State.Citizens.Citizen(sim.State.Farm.Founder.WifeId) : null; }

        /// <summary>Living members of the founder's household, in id order (the founder himself is not a citizen).</summary>
        public static List<Citizen> Members(Simulation sim)
        {
            var list = new List<Citizen>();
            Household x = sim.State.Citizens?.Family;
            if (x == null) return list;
            foreach (long id in x.Members)
            {
                Citizen c = sim.State.Citizens.Citizen(id);
                if (c != null && c.Living) list.Add(c);
            }
            return list;
        }

        /// <summary>Unmarried, in the match's era or later, and the season Dadi's match comes again has come (§3.2, G1).</summary>
        public static bool MatchDue(Simulation sim)
        {
            if (!On(sim) || Married(sim) || sim.State.Era == null || sim.State.Era.Current < Defs(sim).UnlockEra) return false;
            return CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime) >= sim.State.Farm.Founder.MatchAgainSeason;
        }

        /// <summary>The bride's home village (index into the villages): seeded by the season the match was offered, so the card and the wedding agree.</summary>
        public static int MatchVillage(Simulation sim)
        {
            IReadOnlyList<string> villages = sim.Config.Game.Population.Villages;
            ulong roll = PopulationRules.Roll(sim, RngStream.Births, 0, MatchVillageKey, sim.State.Farm.Founder.MatchAgainSeason);
            return (int)Rng.Below(roll, (ulong)villages.Count);
        }

        /// <summary>A wedding's cost today: <c>weddingCost</c> × the price index (§3.2, G2).</summary>
        public static long WeddingCost(Simulation sim) { return Market.MarketRules.Indexed(sim, Defs(sim).WeddingCost); }

        /// <summary>
        /// The living-cost scale in hundredths (§3.4, G4): 100 for the founder, + <c>adultWeight</c> for each other adult at home, + <c>childWeight</c>
        /// for each child. 100 with no family.
        /// </summary>
        public static int ScalePct(Simulation sim)
        {
            int pct = 100;
            if (!On(sim)) return pct;
            foreach (Citizen c in Members(sim))
                pct += HouseholdRules.IsChild(sim, c) ? Defs(sim).ChildWeightPct : Defs(sim).AdultWeightPct;
            return pct;
        }

        /// <summary>A diet plan's living cost for the season, the family counted: cost × scale ÷ 100 (rounded down), × the price index.</summary>
        public static long LivingCost(Simulation sim, int plan) { return LivingCostAt(sim, plan, ScalePct(sim)); }

        /// <summary>A diet plan's living cost at a given scale (the wedding card's "rise to"): cost × pct ÷ 100 (rounded down), × the price index.</summary>
        public static long LivingCostAt(Simulation sim, int plan, int pct)
        {
            long cost = sim.Config.Game.Farm.DietPlans[plan].CostPerSeason * pct / 100;
            return Market.MarketRules.Indexed(sim, cost);
        }

        /// <summary>
        /// The family's hours a day on your own fields (§3.3, §3.6): the wife on our fields <c>wifeHours</c> (<c>nursingHours</c> while her youngest is
        /// under <c>nursingYears</c>), a grown member on our fields <c>grownHours</c> × their health; all × the founder's nutrition.
        /// </summary>
        public static Fixed Hours(Simulation sim)
        {
            if (!On(sim)) return Fixed.Zero;
            Fixed hours = Fixed.Zero;
            foreach (Citizen c in Members(sim)) hours += MemberHours(sim, c);
            return hours * FounderRules.Nutrition(sim);
        }

        /// <summary>One member's hours a day on your fields before the founder's nutrition (Care's *Why?* shows each, × nutrition): 0 off the fields.</summary>
        public static Fixed MemberHours(Simulation sim, Citizen c)
        {
            if (c.FamilyWork != FamilyWork.Fields || HouseholdRules.IsChild(sim, c) || Elsewhere(c)) return Fixed.Zero;
            FamilyDefs d = Defs(sim);
            if (c.Ageless) return Nursing(sim, c) ? d.NursingHours : d.WifeHours;
            return HouseholdRules.IsElder(sim, c) ? Fixed.Zero : d.GrownHours * c.Health;
        }

        /// <summary>At the college, or in a post in a business of yours (spec 049 §3.5): no hours for the fields and no outside work.</summary>
        public static bool Elsewhere(Citizen c) { return Town.CollegeRules.Studying(c) || c.Job == CitizenJob.Business; }

        /// <summary>Her youngest child is under <c>nursingYears</c>.</summary>
        public static bool Nursing(Simulation sim, Citizen mother)
        {
            int years = Defs(sim).NursingYears;
            foreach (Citizen c in sim.State.Citizens.Citizens)
                if (c.Living && c.Mother == mother.Id && CitizenRules.Age(sim, c) < years) return true;
            return false;
        }

        /// <summary>Why the founder can't marry now, or None (§3.2): the cash is checked last.</summary>
        internal static RejectReason CanMarry(Simulation sim)
        {
            if (!On(sim)) return RejectReason.InvalidArgument;
            if (Married(sim)) return RejectReason.AlreadyMarried;
            if (sim.State.Era == null || sim.State.Era.Current < Defs(sim).UnlockEra) return RejectReason.EraLocked;
            return RejectReason.None;
        }

        /// <summary>
        /// The wedding (§3.2, §3.3): the cost to 5295 Weddings, the ageless wife from the match's village, the founder's household in his home, the
        /// wish for a child on.
        /// </summary>
        internal static CommandResult Marry(Simulation sim, string name)
        {
            RejectReason why = CanMarry(sim);
            if (why != RejectReason.None) return CommandResult.Reject(why);
            string bride = NamingRules.Tidy(name);
            if (sim.Config.Game.Naming == null || NamingRules.Check(sim.Config.Game.Naming, bride) != NameProblem.None) return CommandResult.Reject(RejectReason.InvalidName);
            long cost = WeddingCost(sim);
            if (!sim.State.Ledger.CanAfford(cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            long t = sim.State.Clock.SimTime;
            if (cost > 0)
                sim.State.Ledger.Post(t, sim.Period, "ledger.wedding", "founder", new Posting(Account.Weddings, cost), new Posting(Account.Cash, -cost));

            CitizensState s = sim.State.Citizens;
            int village = MatchVillage(sim);
            long id = s.NextCitizenId++;
            var wife = new Citizen
            {
                Id = id, Name = NameRules.Draw(sim, NameRules.OfCitizen | (ulong)id, true, PersonName.Founders), GivenName = bride, Female = true, Ageless = true,
                BornSeason = CitizenRules.BornFor(sim, Defs(sim).WifeAge), Health = Fixed.One, Spouse = 0, Village = village,
                Skill = CitizenRules.DrawFarming(sim, id), Crafting = CitizenRules.DrawCrafting(sim, id),
                // Her schooling as a son's bride's (spec 014's share, ADR 0220): her own draw, so no other roll moves.
                Education = Rng.Chance(PopulationRules.Roll(sim, RngStream.Births, id, PopulationRules.EducationKey, 0), sim.Config.Game.Population.PrimaryEducationShare) ? 1 : 0,
            };
            PopulationRules.Traits(sim, RngStream.Births, wife);
            wife.Story.Add(new StoryLine(StoryKind.Married, t, Citizen.FounderId));
            s.Citizens.Add(wife);
            Land.Building home = HomeRules.Hut(sim);
            var family = new Household { Id = s.NextHouseholdId++, HomeId = home?.Id ?? 0, SinceSeason = CitizenRules.SeasonOf(sim, t) };
            family.Members.Add(id);
            wife.HouseholdId = family.Id;
            s.Family = family;
            FounderState f = sim.State.Farm.Founder;
            f.WifeId = id;
            f.WantChild = true;
            sim.Emit(new Events.FounderMarried(t, id, cost, village));
            return CommandResult.Ok;
        }

        /// <summary>The home's family room (§3.5): the founder's home step's <c>familyRoom</c> (hut 4).</summary>
        public static int Room(Simulation sim) { return HomeRules.Step(sim)?.FamilyRoom ?? 4; }

        /// <summary>People living at home: the founder and his household's members.</summary>
        public static int AtHome(Simulation sim) { return Members(sim).Count + 1; }

        public static bool HasRoom(Simulation sim) { return AtHome(sim) < Room(sim); }

        /// <summary>The founder's children on record (living, or kept in the tree while their mother lives).</summary>
        public static int Children(Simulation sim) { Citizen w = Wife(sim); return w == null ? 0 : PopulationRules.Children(sim, w.Id); }

        /// <summary>Seasons until another birth can come (0 when it can now): <c>birthSpacingSeasons</c> after the last.</summary>
        public static long SpacingLeft(Simulation sim)
        {
            long last = sim.State.Farm.Founder.LastBirthSeason;
            if (last < 0) return 0;
            long left = last + Defs(sim).BirthSpacingSeasons - CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime);
            return left > 0 ? left : 0;
        }

        /// <summary>
        /// The chance of a birth at this close (§3.5): <c>birthChance</c> with the wish on, room at home, the spacing passed and fewer than
        /// <c>maxChildren</c>; else 0.
        /// </summary>
        public static Fixed BirthChance(Simulation sim)
        {
            if (!On(sim) || !Married(sim)) return Fixed.Zero;
            FamilyDefs d = Defs(sim);
            if (!sim.State.Farm.Founder.WantChild || !HasRoom(sim) || SpacingLeft(sim) > 0 || Children(sim) >= d.MaxChildren) return Fixed.Zero;
            return d.BirthChance;
        }

        /// <summary>
        /// Births at the season close (§3.5, §3.6, §3.9, after the town's): the founder's wife by the wish, then each son's wife by spec 014's
        /// ages and cap at <c>birthChance</c>, each within the home's room, in id order. Seeded by the mother's id and the season.
        /// </summary>
        internal static void Births(Simulation sim)
        {
            if (!On(sim) || !Married(sim)) return;
            CitizensState s = sim.State.Citizens;
            long season = CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime);
            Fixed chance = BirthChance(sim);
            Citizen wife = Wife(sim);
            if (chance != Fixed.Zero && Rng.Chance(PopulationRules.Roll(sim, RngStream.Births, wife.Id, FamilyBirthKey, season), chance))
            {
                Born(sim, wife, Citizen.FounderId, season);
                sim.State.Farm.Founder.LastBirthSeason = season;
            }
            foreach (Citizen woman in Members(sim))
            {
                if (GrandchildChance(sim, woman) == Fixed.Zero) continue;
                if (Rng.Chance(PopulationRules.Roll(sim, RngStream.Births, woman.Id, PopulationRules.BirthRoll, season), Defs(sim).BirthChance))
                    Born(sim, woman, woman.Spouse, season);
            }
        }

        /// <summary>A son's wife's chance of a child this close (§3.6): married to a man at home, aged <c>birthAge</c>, under spec 014's cap, room at home.</summary>
        public static Fixed GrandchildChance(Simulation sim, Citizen woman)
        {
            PopulationDefs p = sim.Config.Game.Population;
            if (woman.Ageless || !woman.Female || woman.Spouse == 0 || !sim.State.Citizens.Family.Members.Contains(woman.Spouse)) return Fixed.Zero;
            int age = CitizenRules.Age(sim, woman);
            if (age < p.BirthAgeMin || age > p.BirthAgeMax || PopulationRules.Children(sim, woman.Id) >= p.MaxChildren || !HasRoom(sim)) return Fixed.Zero;
            return Defs(sim).BirthChance;
        }

        /// <summary>
        /// A child born in the founder's household: a citizen whose father is the founder (<see cref="Citizen.FounderId"/>, named by the player)
        /// or a son (named by the draw).
        /// </summary>
        private static void Born(Simulation sim, Citizen mother, long fatherId, long season)
        {
            CitizensState s = sim.State.Citizens;
            long t = sim.State.Clock.SimTime, id = s.NextCitizenId++;
            bool female = Rng.Chance(PopulationRules.Roll(sim, RngStream.Births, id, PopulationRules.GenderKey, 0), Fixed.FromRatio(1, 2));
            var child = new Citizen
            {
                Id = id, Name = NameRules.Draw(sim, NameRules.OfCitizen | (ulong)id, female, PersonName.Founders), Female = female, BornSeason = season, HouseholdId = s.Family.Id,
                Health = Fixed.One, Father = fatherId, Mother = mother.Id, Village = -1, Crafting = CitizenRules.DrawCrafting(sim, id),
                Skill = CitizenRules.DrawFarming(sim, id),
            };
            PopulationRules.Traits(sim, RngStream.Births, child);
            child.Story.Add(new StoryLine(StoryKind.Born, t, 0));
            s.Citizens.Add(child);
            PopulationRules.InsertMember(s.Family, id);
            mother.Story.Add(new StoryLine(StoryKind.ChildBorn, t, id));
            if (s.Citizen(fatherId) is Citizen father) father.Story.Add(new StoryLine(StoryKind.ChildBorn, t, id));
            sim.Emit(new Events.CitizenBorn(t, id, child.Name, female, s.Family.Id, mother.Id));
        }

        /// <summary>A grown member at home (§3.6): a son, a daughter or a son's wife, 18 or over, not the founder's wife.</summary>
        public static bool Grown(Simulation sim, Citizen c)
        {
            return c != null && c.Living && !c.Ageless && sim.State.Citizens.InFamily(c) && !HouseholdRules.IsChild(sim, c);
        }

        /// <summary>
        /// Matches at the season close (§3.6): each unmarried grown member aged <c>marriageAge</c> with no match waiting gets one with
        /// <c>marriageChance</c> (stream Births). The match waits on its card until answered.
        /// </summary>
        internal static void Matches(Simulation sim)
        {
            if (!On(sim) || !Married(sim)) return;
            PopulationDefs p = sim.Config.Game.Population;
            long t = sim.State.Clock.SimTime, season = CitizenRules.SeasonOf(sim, t);
            foreach (Citizen c in Members(sim))
            {
                if (!Grown(sim, c) || c.Spouse != 0 || c.Match >= 0 || !Kin(c) || Town.CollegeRules.Studying(c)) continue;
                int age = CitizenRules.Age(sim, c);
                if (age < p.MarriageAgeMin || age > p.MarriageAgeMax) continue;
                if (!Rng.Chance(PopulationRules.Roll(sim, RngStream.Births, c.Id, PopulationRules.MarriageRoll, season), p.MarriageChance)) continue;
                c.Match = season;
                sim.Emit(new Events.MatchOffered(t, c.Id, MatchVillageOf(sim, c)));
            }
        }

        /// <summary>Born to the family (a child or grandchild), not married into it.</summary>
        internal static bool Kin(Citizen c) { return c.Father != 0 || c.Mother != 0; }

        /// <summary>The village a waiting match comes from: drawn from the citizen and the season it was offered.</summary>
        public static int MatchVillageOf(Simulation sim, Citizen c)
        {
            int n = sim.Config.Game.Population.Villages.Count;
            return (int)Rng.Below(PopulationRules.Roll(sim, RngStream.Births, c.Id, PopulationRules.VillageKey, c.Match), (ulong)n);
        }

        /// <summary>The first member (by id) whose match waits for an answer, or null.</summary>
        public static Citizen PendingMatch(Simulation sim)
        {
            if (!On(sim) || !Married(sim)) return null;
            foreach (Citizen c in Members(sim)) if (c.Match >= 0) return c;
            return null;
        }

        /// <summary>Why a match's wedding can't be held now, or None: a son's bride needs room at home; the cash last.</summary>
        public static RejectReason CanHoldMatch(Simulation sim, Citizen c)
        {
            if (!On(sim) || c == null || !c.Living || !sim.State.Citizens.InFamily(c) || c.Match < 0) return RejectReason.NoMatch;
            if (!c.Female && !HasRoom(sim)) return RejectReason.NoRoom;
            if (!sim.State.Ledger.CanAfford(WeddingCost(sim) + (c.Female ? Town.FamilyCollegeRules.DaysNotWorked(sim, c) : 0))) return RejectReason.InsufficientFunds; // a daughter's post: the days she won't work go back
            return RejectReason.None;
        }

        /// <summary>
        /// A grown child's match answered (§3.6): no lets it lapse (another may come at a later close); yes pays <c>weddingCost</c> to 5295 and
        /// holds the wedding: a son's bride (drawn, as spec 014's) joins your household, a daughter moves to her husband's village.
        /// </summary>
        internal static CommandResult AnswerMatch(Simulation sim, long citizenId, bool yes)
        {
            if (!On(sim)) return CommandResult.Reject(RejectReason.InvalidArgument);
            Citizen c = sim.State.Citizens.Citizen(citizenId);
            if (c == null || !c.Living || !sim.State.Citizens.InFamily(c) || c.Match < 0) return CommandResult.Reject(RejectReason.NoMatch);
            if (!yes)
            {
                c.Match = -1;
                return CommandResult.Ok;
            }
            RejectReason why = CanHoldMatch(sim, c);
            if (why != RejectReason.None) return CommandResult.Reject(why);
            long cost = WeddingCost(sim);
            if (cost > 0)
                sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.wedding", "founder", new Posting(Account.Weddings, cost), new Posting(Account.Cash, -cost));
            int village = MatchVillageOf(sim, c);
            c.Match = -1;
            if (c.Female) Town.FamilyCollegeRules.Release(sim, c); // she leaves her post in your business (spec 049 §3.5)
            if (c.Female) PopulationRules.MarryOut(sim, sim.State.Citizens.Family, c, village);
            else PopulationRules.BringBride(sim, sim.State.Citizens.Family, c, CitizenRules.Age(sim, c), village, false);
            return CommandResult.Ok;
        }

        /// <summary>
        /// A member's work (§3.3, §3.6): the wife on our fields or at home; a grown member on our fields or outside. From the next daily pass.
        /// </summary>
        internal static CommandResult SetFamilyWork(Simulation sim, long citizenId, FamilyWork work)
        {
            if (!On(sim)) return CommandResult.Reject(RejectReason.InvalidArgument);
            Citizen c = sim.State.Citizens.Citizen(citizenId);
            if (c == null || !c.Living || !sim.State.Citizens.InFamily(c)) return CommandResult.Reject(RejectReason.NotFamily);
            if (!c.Ageless && HouseholdRules.IsChild(sim, c)) return CommandResult.Reject(RejectReason.NotAdult);
            if (!c.Ageless && HouseholdRules.IsElder(sim, c)) return CommandResult.Reject(RejectReason.NotOffered); // elders retire (ADR 0216 §1)
            if (c.Ageless ? work == FamilyWork.Outside : work == FamilyWork.Home) return CommandResult.Reject(RejectReason.NotOffered);
            if (Town.CollegeRules.Studying(c)) return CommandResult.Reject(RejectReason.AtCollege); // bring them home first
            long back = Town.FamilyCollegeRules.DaysNotWorked(sim, c);
            if (back > 0 && !sim.State.Ledger.CanAfford(back)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            Town.FamilyCollegeRules.Release(sim, c); // a post is given up for other work
            c.FamilyWork = work;
            return CommandResult.Ok;
        }

        /// <summary>Works outside today: a grown member of working age who chose it.</summary>
        public static bool WorksOutside(Simulation sim, Citizen c)
        {
            return Grown(sim, c) && c.FamilyWork == FamilyWork.Outside && !HouseholdRules.IsElder(sim, c) && !Elsewhere(c);
        }

        /// <summary>
        /// The daily pass (§3.6): each grown member working outside earns the town's outside day pay (literate +10%), paid into your wallet as
        /// 4100 Day-labour earnings.
        /// </summary>
        internal static void PayOutside(Simulation sim, long pay)
        {
            if (!On(sim) || !Married(sim)) return;
            long total = 0;
            foreach (Citizen c in Members(sim)) if (WorksOutside(sim, c)) total += SchoolRules.WithPremium(sim, c, pay);
            if (total <= 0) return;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.AccrualPeriod, "ledger.familyOutside", "founder",
                new Posting(Account.Cash, total), new Posting(Account.DayLabourEarnings, -total));
        }

        /// <summary>
        /// The family's food met for health (§3.4): the plan's nutrition over the basic plan's, at most 1 (subsistence 0.80 ÷ 0.90), so the
        /// family's health follows spec 014 §3.3 like the town's.
        /// </summary>
        public static Fixed FoodMet(Simulation sim)
        {
            FounderState f = sim.State.Farm.Founder;
            FarmDefs farm = sim.Config.Game.Farm;
            int b = farm.IndexOfDietPlan("basic");
            if (b < 0) return Fixed.One;
            Fixed basic = farm.DietPlans[b].Nutrition, n = farm.DietPlans[f.DietPlan].Nutrition;
            return n >= basic ? Fixed.One : n / basic;
        }

        /// <summary>One of the founder's own children who hasn't been named yet (the naming card, §3.7), the first by id; or null.</summary>
        public static Citizen Unnamed(Simulation sim)
        {
            foreach (Citizen c in Members(sim)) if (Named(c) == false) return c;
            return null;
        }

        /// <summary>Whether the player has named this child (null: not one the player names).</summary>
        public static bool? Named(Citizen c) { return c.Father != Citizen.FounderId ? (bool?)null : c.GivenName != null; }

        /// <summary>The wish for a child (§3.5): needs a wife.</summary>
        internal static CommandResult SetWantChild(Simulation sim, bool on)
        {
            if (!On(sim)) return CommandResult.Reject(RejectReason.InvalidArgument);
            if (!Married(sim)) return CommandResult.Reject(RejectReason.NotMarried);
            sim.State.Farm.Founder.WantChild = on;
            return CommandResult.Ok;
        }

        /// <summary>Names one of the founder's own children (§3.7): free, once, spec 034's rules.</summary>
        internal static CommandResult NameChild(Simulation sim, long childId, string name)
        {
            if (!On(sim)) return CommandResult.Reject(RejectReason.InvalidArgument);
            Citizen c = sim.State.Citizens.Citizen(childId);
            if (c == null || !c.Living || Named(c) == null) return CommandResult.Reject(RejectReason.InvalidArgument);
            if (c.GivenName != null) return CommandResult.Reject(RejectReason.AlreadyNamed);
            string tidy = NamingRules.Tidy(name);
            if (sim.Config.Game.Naming == null || NamingRules.Check(sim.Config.Game.Naming, tidy) != NameProblem.None) return CommandResult.Reject(RejectReason.InvalidName);
            c.GivenName = tidy;
            return CommandResult.Ok;
        }

        /// <summary>Not yet (§3.2, G1): nothing paid; Dadi's match comes again <c>matchAgainSeasons</c> later.</summary>
        internal static CommandResult NotYet(Simulation sim)
        {
            if (!On(sim)) return CommandResult.Reject(RejectReason.InvalidArgument);
            if (Married(sim)) return CommandResult.Reject(RejectReason.AlreadyMarried);
            if (!MatchDue(sim)) return CommandResult.Reject(RejectReason.NotOffered);
            sim.State.Farm.Founder.MatchAgainSeason = CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime) + Defs(sim).MatchAgainSeasons;
            return CommandResult.Ok;
        }
    }
}
