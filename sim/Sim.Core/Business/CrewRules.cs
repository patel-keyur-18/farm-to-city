using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.People;

namespace Sim.Core.Business
{
    /// <summary>
    /// A crew (spec 038 §3.1, G1): you hire the head; the posts left go by themselves to your jobless townspeople, nearest first, and to a
    /// neighbouring village for the rest, so the business always runs full. One wage line, paid upfront each season.
    /// </summary>
    public static class CrewRules
    {
        public const int MinAge = 18;

        public static CrewSize SizeOf(Simulation sim, Business b) { return BusinessRules.TypeOf(sim, b).Crew.Sizes[b.Crewed.Size]; }

        /// <summary>Every post, the head's included.</summary>
        public static int Posts(Simulation sim, Business b) { return SizeOf(sim, b).Posts; }

        public static long PostWage(Simulation sim, BusinessTypeDef t) { return MarketRules.Indexed(sim, t.Crew.PostWage); }

        /// <summary>The crew's line a season: every post but the head's.</summary>
        /// <summary>Posts held by the crew: every post but the head's, or all of them when the business has no head.</summary>
        public static int Drivers(BusinessTypeDef t, int size) { return t.Crew.Sizes[size].Posts - (t.Headless ? 0 : 1); }

        public static long SeasonWage(Simulation sim, BusinessTypeDef t, int size) { return Drivers(t, size) * PostWage(sim, t); }

        /// <summary>The crew has been paid for this season: without it nothing runs.</summary>
        public static bool Paid(Simulation sim, Business b) { return b.Crewed.PaidPeriod >= sim.Period; }

        /// <summary>The season's crew wage from its cash or overdraft; false when neither reaches.</summary>
        internal static bool Pay(Simulation sim, Business b, long amount)
        {
            if (BusinessBooks.CanSpend(sim, b) < amount) return false;
            BusinessBooks.Draw(sim, b, amount);
            if (amount > 0)
                b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.crewWages", "business:" + b.Id, new Posting(Account.HiredLabour, amount), new Posting(Account.Cash, -amount));
            b.Crewed.PaidPeriod = sim.Period;
            return true;
        }

        /// <summary>At the close: the new season's crew upfront, or they go.</summary>
        internal static void Renew(Simulation sim, Business b)
        {
            if (b.It != null) { ItFirmRules.Renew(sim, b); return; } // its desks are for graduates (spec 051 §3.5)
            long wage = SeasonWage(sim, BusinessRules.TypeOf(sim, b), b.Crewed.Size);
            if (Pay(sim, b, wage)) return;
            Release(sim, b);
            sim.Emit(new WagesMissed(sim.State.Clock.SimTime, b.Id, wage));
        }

        /// <summary>At 6:00 and when it opens: those who left are dropped, then empty posts go to townspeople (§3.1).</summary>
        internal static void Fill(Simulation sim, Business b)
        {
            if (b.It != null) { ItFirmRules.Fill(sim, b, false); return; }
            CrewState s = b.Crewed;
            if (!Paid(sim, b))
            {
                // Opened mid-season, or a wage that went unpaid: the rest of the season, or nobody comes.
                if (!Pay(sim, b, PeopleRules.RestOfSeason(sim, SeasonWage(sim, BusinessRules.TypeOf(sim, b), s.Size)))) return;
            }
            if (sim.State.Citizens == null) return;
            int before = s.Members.Count;
            var changed = new List<Citizen>();
            Drop(sim, b, changed);
            int free = Drivers(BusinessRules.TypeOf(sim, b), s.Size) - s.Members.Count;
            if (free > 0)
                foreach (Citizen c in Candidates(sim, b.TileId, false))
                {
                    if (free-- == 0) break;
                    Seat(sim, b, c, changed);
                }
            foreach (Citizen c in changed) Budget(sim, c);
            if (changed.Count > 0 || s.Members.Count != before) sim.Emit(new CrewChanged(sim.State.Clock.SimTime, b.Id, Posts(sim, b), s.Members.Count));
        }

        /// <summary>Those who have gone leave the crew, and elders retire. Everyone whose pay changed is added to <paramref name="changed"/>, for one new budget each once all is settled.</summary>
        internal static void Drop(Simulation sim, Business b, List<Citizen> changed)
        {
            CrewState s = b.Crewed;
            if (sim.State.Citizens == null) return;
            for (int i = s.Members.Count - 1; i >= 0; i--)
            {
                Citizen c = sim.State.Citizens.Citizen(s.Members[i]);
                bool here = c != null && c.Living && c.Job == CitizenJob.Business && c.Employer == b.Id;
                if (here && !HouseholdRules.IsElder(sim, c)) continue;
                s.Members.RemoveAt(i);
                if (!here) continue;
                c.Job = CitizenJob.Retired;
                c.Story.Add(new StoryLine(StoryKind.Retired, sim.State.Clock.SimTime, 0));
                changed.Add(c);
            }
        }

        /// <summary>A townsperson takes a post.</summary>
        internal static void Seat(Simulation sim, Business b, Citizen c, List<Citizen> changed)
        {
            b.Crewed.Members.Add(c.Id);
            c.Job = CitizenJob.Business;
            c.Employer = b.Id;
            c.Story.Add(new StoryLine(StoryKind.Hired, sim.State.Clock.SimTime, 0));
            changed.Add(c);
        }

        /// <summary>One of the crew goes back to outside work.</summary>
        internal static void Unseat(Simulation sim, Business b, long id)
        {
            b.Crewed.Members.Remove(id);
            Citizen c = sim.State.Citizens.Citizen(id);
            if (c == null || c.Job != CitizenJob.Business || c.Employer != b.Id) return;
            c.Job = CitizenJob.None;
            c.Employer = 0;
            Budget(sim, c);
        }

        /// <summary>
        /// Your jobless townspeople of 18 to 59, nearest home first, then by id: not the family, the doctor's house or a mason kept by a build. The IT firm asks for graduates
        /// only; while it has a desk for them, no other crew takes one.
        /// </summary>
        internal static List<Citizen> Candidates(Simulation sim, int tile, bool graduates)
        {
            bool desk = !graduates && ItFirmRules.Wants(sim);
            var list = new List<KeyValuePair<int, Citizen>>();
            foreach (Citizen c in sim.State.Citizens.Citizens)
            {
                if (!HouseholdRules.WorksOutside(sim, c) || CitizenRules.Age(sim, c) < MinAge) continue;
                if ((graduates || desk) && ItFirmRules.IsGraduate(sim, c) != graduates) continue;
                if (sim.State.Township != null && Town.ConstructionRules.Kept(sim, c.Id)) continue;
                Household x = sim.State.Citizens.Household(c.HouseholdId);
                if (x == null || x.Away || Town.ClinicRules.IsDoctorHome(sim, x)) continue;
                Building home = sim.State.Land.FindBuilding(x.HomeId);
                list.Add(new KeyValuePair<int, Citizen>(home == null || home.TileId < 0 ? int.MaxValue : ShopRules.Between(sim, tile, home.TileId), c));
            }
            list.Sort((a, z) => a.Key != z.Key ? a.Key.CompareTo(z.Key) : a.Value.Id.CompareTo(z.Value.Id));
            return list.ConvertAll(x => x.Value);
        }

        /// <summary>The crew goes home (the business closed or their wage was missed).</summary>
        internal static void Release(Simulation sim, Business b)
        {
            if (b.Crewed == null || sim.State.Citizens == null) return;
            foreach (long id in b.Crewed.Members.ToArray()) Unseat(sim, b, id);
            if (b.It != null) b.It.Outsiders = 0;
            b.Crewed.PaidPeriod = -1;
        }

        internal static void Budget(Simulation sim, Citizen c)
        {
            Household x = sim.State.Citizens.Household(c.HouseholdId);
            if (x != null) HouseholdRules.SetBudget(sim, x);
        }
    }
}
