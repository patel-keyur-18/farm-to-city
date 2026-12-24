using System.Collections.Generic;
using System.Numerics;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.Core.People
{
    /// <summary>Hired labour, wages and huts (spec 006 §3.1–3.6).</summary>
    public static class PeopleRules
    {
        private const long Day = ClockDef.SecondsPerDay;

        /// <summary>
        /// HandHours = hours × (productivityBase + productivityPerSkill × skill ÷ 100) × Π traitHoursFactor (spec 006 §3.1), × motivation ×
        /// (1 − fatigue) (spec 015 §3.4); hours are hoursPerDay, or longDayHours more on long days; 0 while away on a course.
        /// </summary>
        public static Fixed HandHours(Simulation sim, Hand h)
        {
            if (WorkRules.Away(h)) return Fixed.Zero;
            PeopleDefs p = sim.Config.Game.People;
            Fixed day = h.LongDays ? p.Hand.HoursPerDay + Fixed.FromInt(p.Work.LongDayHours) : p.Hand.HoursPerDay;
            Fixed hours = day * (p.Hand.ProductivityBase + p.Hand.ProductivityPerSkill * h.Skill.MulRatio(1, 100));
            hours = hours * p.Traits[h.Trait1].HoursFactor * p.Traits[h.Trait2].HoursFactor;
            Fixed condition = WorkRules.Condition(sim, h);
            return condition == Fixed.One ? hours : hours * condition; // neutral: exactly spec 006's hours
        }

        /// <summary>A second trait from <paramref name="roll"/> (spec 015 §3.6): evenly among those that don't clash with the first.</summary>
        internal static int SecondTrait(Simulation sim, ulong roll, int first)
        {
            PeopleDefs p = sim.Config.Game.People;
            int n = 0;
            for (int i = 0; i < p.Traits.Count; i++) if (!p.Clash(first, i)) n++;
            int k = (int)Rng.Below(roll, (ulong)n);
            for (int i = 0; ; i++) if (!p.Clash(first, i) && k-- == 0) return i;
        }

        /// <summary>Labourers' hours a day while they're hired.</summary>
        public static Fixed DayLabourHours(Simulation sim)
        {
            PeopleState s = sim.State.People;
            if (s == null) return Fixed.Zero;
            int n = 0;
            foreach (Neighbour x in s.Roster) if (x.Hired) n++;
            foreach (Citizen c in TownLabourers(sim)) if (c.Labouring(sim.State.Clock.SimTime)) n++;
            return sim.Config.Game.People.Pool.HoursPerDay.MulRatio(n, 1);
        }

        /// <summary>Hired hours a day into the Care pool: day labourers plus hands under an active contract.</summary>
        public static Fixed HiredHours(Simulation sim)
        {
            PeopleState s = sim.State.People;
            if (s == null) return Fixed.Zero;
            Fixed hours = DayLabourHours(sim);
            foreach (Hand h in s.Hands)
            {
                if (h.Contract != ContractState.Active) continue;
                hours += FieldHoursOf(sim, h);
            }
            return hours;
        }

        /// <summary>What is left of a hand's day for the fields: his machine first (spec 044 §3.3).</summary>
        public static Fixed FieldHoursOf(Simulation sim, Hand h)
        {
            Fixed left = HandHours(sim, h) - Equipment.OperatorRules.Taken(sim, Equipment.OperatorKind.Hand, h.Id);
            return left > Fixed.Zero ? left : Fixed.Zero;
        }

        /// <summary>supplyPerDay of the Care ratio (spec 003 §3.6, spec 006 §3.1): the founder's field hours plus hired hours.</summary>
        public static Fixed CareSupply(Simulation sim)
        {
            return FounderRules.FieldHours(sim) + FamilyRules.Hours(sim) + HiredHours(sim); // the family's hours (spec 035 §3.3, §3.6)
        }

        /// <summary>
        /// The asked season wage: marketWage × (wageBase + wagePerSkill × skill ÷ 100) × the price index, in whole coins
        /// (spec 006 §3.5); 1.10 × that through an above-market post.
        /// </summary>
        public static long AskedWage(Simulation sim, Fixed skill, bool aboveMarket)
        {
            return AskedWage(sim, sim.Config.Game.People.Hand.MarketWage, skill, aboveMarket);
        }

        /// <summary>The same for a role whose market wage (year-0, skill 50) is <paramref name="marketWage"/> (spec 015 §3.3).</summary>
        public static long AskedWage(Simulation sim, long marketWage, Fixed skill, bool aboveMarket)
        {
            HandDef h = sim.Config.Game.People.Hand;
            Fixed factor = h.WageBase + h.WagePerSkill * skill.MulRatio(1, 100);
            if (aboveMarket) factor = factor * sim.Config.Game.People.JobPost.AboveMarketFactor;
            return Town.PolicyRules.WageFloor(sim, Money.RoundToCoin(MarketRules.Indexed(sim, Money.MulRate(marketWage, factor))), marketWage); // spec 022 §3.5: the minimum wage
        }

        /// <summary>The shown skill range: skill ± skillRangeHalfWidth, clamped to 0–100 (a regular's is exact).</summary>
        public static void SkillRange(Simulation sim, Applicant a, out int low, out int high)
        {
            int w = HiringRules.RangeHalfWidth(sim, a);
            low = System.Math.Max(0, a.Skill - w);
            high = System.Math.Min(100, a.Skill + w);
        }

        /// <summary>The next daily pass after t.</summary>
        public static long NextDailyPass(long t) { return (t / Day + 1) * Day; }

        /// <summary>
        /// When labourers hired now go home: the last growing crop's readyAt rounded up to the hour (ADR 0049 §3); 0 if none grows.
        /// A fodder stand never counts: it is cut each morning with the animals' work, not harvested (ADR 0066).
        /// </summary>
        public static long LabourUntil(Simulation sim)
        {
            long last = 0;
            foreach (Crop c in sim.State.Farm.Crops)
                if (c.State == CropState.Growing && c.ReadyAt > last && !sim.Config.Game.Farm.Crops[c.Def].Fodder) last = c.ReadyAt;
            return last == 0 ? 0 : (last + 3599) / 3600 * 3600;
        }

        /// <summary>Cost of <paramref name="count"/> labourers until <paramref name="until"/>: dailyWage × (until − t) ÷ 86,400 each.</summary>
        public static long LabourCost(Simulation sim, int count, long until)
        {
            long t = sim.State.Clock.SimTime;
            long wage = Town.PolicyRules.DayWageFloor(sim, MarketRules.Indexed(sim, sim.Config.Game.People.Pool.DailyWage), sim.Config.Game.People.Pool.DailyWage);
            return (long)((BigInteger)wage * count * System.Math.Max(0, until - t) / Day);
        }

        /// <summary>Labourers free today and not yet hired: the town's outside workers (spec 014 §3.6), then neighbours.</summary>
        public static int FreeNow(Simulation sim)
        {
            int n = 0;
            foreach (Citizen c in TownLabourers(sim)) if (!c.Labouring(sim.State.Clock.SimTime)) n++;
            foreach (Neighbour x in sim.State.People.Roster) if (x.FreeToday && !x.Hired) n++;
            return n;
        }

        /// <summary>The town's adults who work outside (spec 014 §3.6), in citizen id order: hired as labourers before neighbours.</summary>
        public static List<Citizen> TownLabourers(Simulation sim)
        {
            var list = new List<Citizen>();
            if (sim.State.Citizens == null) return list;
            foreach (Citizen c in sim.State.Citizens.Citizens) if (HouseholdRules.WorksOutside(sim, c)) list.Add(c);
            return list;
        }

        /// <summary>The rest of the season's wage: wage × (seasonEnd − t) ÷ S, rounded down.</summary>
        public static long RestOfSeason(Simulation sim, long wage)
        {
            long t = sim.State.Clock.SimTime, S = sim.Clock.SecondsPerSeason;
            return (long)((BigInteger)wage * ((t / S + 1) * S - t) / S);
        }

        public static bool IsHandHut(Simulation sim, Building b) { return b.Def == sim.Config.Game.People.HandHut; }

        /// <summary>The first finished hand's hut (by id) with no hand in it, or null.</summary>
        public static Building EmptyHut(Simulation sim)
        {
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (!IsHandHut(sim, b)) continue;
                if (sim.State.People.Hands.Find(h => h.HutId == b.Id) == null) return b;
            }
            return null;
        }

        /// <summary>Hands' huts on a tile, finished or being built.</summary>
        public static int HutsOn(Simulation sim, int tileId)
        {
            int n = 0;
            foreach (Building b in sim.State.Land.Buildings) if (IsHandHut(sim, b) && b.TileId == tileId) n++;
            foreach (Construction c in sim.State.People.Constructions) if (c.TileId == tileId) n++;
            return n;
        }

        /// <summary>All hands' huts, finished or being built.</summary>
        public static int HutCount(Simulation sim)
        {
            int n = sim.State.People.Constructions.Count;
            foreach (Building b in sim.State.Land.Buildings) if (IsHandHut(sim, b)) n++;
            return n;
        }

        /// <summary>
        /// Why a hut can't go on this tile now (ADR 0040), or None: the inherited labour quarters with a free hut place, under the cap.
        /// Cash isn't checked here (the command does it).
        /// </summary>
        public static Commands.RejectReason HutPlace(Simulation sim, int tileId)
        {
            if (tileId < 0 || tileId >= sim.State.Land.Tiles.Count) return Commands.RejectReason.UnknownTile;
            Tile tile = sim.State.Land.Tiles[tileId];
            if (tile.Terrain != Terrain.Quarters || !sim.State.Land.Parcels[tile.ParcelId].Protected) return Commands.RejectReason.NotQuarters;
            if (HutsOn(sim, tileId) + HouseRules.HousesOn(sim, tileId) >= sim.Config.Game.People.HutPlacesPerAcre) return Commands.RejectReason.NoRoom; // a family house takes a place (spec 014)
            if (HutCount(sim) >= sim.Config.Game.People.Hand.MaxHandHuts) return Commands.RejectReason.TooManyHuts;
            return Commands.RejectReason.None;
        }

        internal static bool HasTrait(Simulation sim, Hand h, System.Func<TraitDef, bool> test)
        {
            var traits = sim.Config.Game.People.Traits;
            return test(traits[h.Trait1]) || test(traits[h.Trait2]);
        }

        /// <summary>
        /// Seconds until the next applicant (spec 006 §3.5): applicantEveryHours ± up to applicantJitterHours, both × rateFactor
        /// while a job is posted, ÷ 0.75 at reputation 20 or below. Seeded by the applicant's id (stream Applicants, draw 0).
        /// </summary>
        internal static long ApplicantInterval(Simulation sim, long applicantId, bool posted)
        {
            PeopleDefs p = sim.Config.Game.People;
            Fixed factor = posted ? p.JobPost.RateFactor : Fixed.One;
            long baseSec = factor.MulRatio(p.Hand.ApplicantEveryHours * 3600L, 1).RoundToLong();
            long jitter = factor.MulRatio(p.Hand.ApplicantJitterHours * 3600L, 1).RoundToLong();
            ulong r = Rng.Next(sim.State.Seed, RngStream.Applicants, (ulong)applicantId, 0);
            long wait = baseSec - jitter + (long)Rng.Below(r, (ulong)(2 * jitter + 1));
            ReputationDef rep = p.Reputation;
            if (sim.State.People.Reputation > rep.Low) return wait;
            return (Fixed.FromInt(wait) / rep.LowPace).RoundToLong(); // a poor employer's name: applicants come more slowly (spec 015 §3.8)
        }
    }
}
