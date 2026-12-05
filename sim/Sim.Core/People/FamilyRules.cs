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
            FamilyDefs d = Defs(sim);
            Fixed hours = Fixed.Zero;
            foreach (Citizen c in Members(sim))
            {
                if (c.FamilyWork != FamilyWork.Fields || HouseholdRules.IsChild(sim, c)) continue;
                if (c.Ageless) hours += Nursing(sim, c) ? d.NursingHours : d.WifeHours;
                else if (!HouseholdRules.IsElder(sim, c)) hours += d.GrownHours * c.Health;
            }
            return hours * FounderRules.Nutrition(sim);
        }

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
                Id = id, Name = PopulationRules.Name(sim, RngStream.Births, id, true), GivenName = bride, Female = true, Ageless = true,
                BornSeason = CitizenRules.BornFor(sim, Defs(sim).WifeAge), Health = Fixed.One, Spouse = 0, Village = village,
                Skill = CitizenRules.DrawFarming(sim, id), Crafting = CitizenRules.DrawCrafting(sim, id),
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
