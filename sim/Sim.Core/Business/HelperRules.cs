using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Business
{
    /// <summary>A shop's or kitchen's helpers (ADR 0387; save schema 49): those beside its first worker, you or its manager. Null until the first is hired.</summary>
    public sealed class HelpersState
    {
        public int Count { get; internal set; }

        /// <summary>Of them, hired today after it opened: they start tomorrow.</summary>
        public int New { get; internal set; }

        /// <summary>Of them, going at the season's end.</summary>
        public int Leaving { get; internal set; }

        /// <summary>Your townspeople among them; the rest come from a neighbouring village.</summary>
        public List<long> Members { get; internal set; } = new List<long>();

        internal HelpersState Clone() { return new HelpersState { Count = Count, New = New, Leaving = Leaving, Members = new List<long>(Members) }; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Count); h.WriteInt(New); h.WriteInt(Leaving); h.WriteInt(Members.Count);
            foreach (long id in Members) h.WriteLong(id);
        }

        internal static HelpersState ReadFrom(Saves.SaveReader r)
        {
            var s = new HelpersState { Count = r.ReadInt(), New = r.ReadInt(), Leaving = r.ReadInt() };
            for (int n = r.ReadInt(); n > 0; n--) s.Members.Add(r.ReadLong());
            return s;
        }
    }

    /// <summary>
    /// More workers in a shop or a restaurant (ADR 0387): up to five helpers beside its first worker, each serving and making as much as a worker of usual skill. They come by themselves,
    /// your jobless townspeople first, for the usual wage paid ahead each season, and each needs a place to work, half the shop's equipment once. A manager never hires or lets one go.
    /// </summary>
    public static class HelperRules
    {
        public static HelpersDef Def(Simulation sim) { return BusinessRules.Defs(sim).Helpers; }

        public static bool Can(Simulation sim, BusinessTypeDef t) { return Def(sim) != null && t.IsShop; }

        public static int Count(Business b) { return b.Helpers?.Count ?? 0; }

        /// <summary>Those at work today: one hired after it opened starts tomorrow.</summary>
        public static int AtWork(Business b) { return b.Helpers == null ? 0 : b.Helpers.Count - b.Helpers.New; }

        /// <summary>Everybody working there with them, and the most there can be.</summary>
        public static int Team(Business b) { return Count(b) + 1; }
        public static int MostTeam(Simulation sim) { return Def(sim).Max + 1; }

        /// <summary>One helper's wage a season: the trade's usual, never under the minimum wage.</summary>
        public static long Wage(Simulation sim, BusinessTypeDef t)
        {
            long usual = BusinessRules.Wage(sim, t);
            return Town.PolicyRules.WageFloor(sim, usual, usual);
        }

        /// <summary>The stove and tables, the counter, the machine: what one more needs to work at, once.</summary>
        public static long PlaceCost(Simulation sim, BusinessTypeDef t) { return Money.RoundToCoin(Money.MulRate(MarketRules.Indexed(sim, t.EquipmentValue), Def(sim).EquipmentShare)); }

        public static RejectReason CanHire(Simulation sim, Business b)
        {
            if (b == null) return RejectReason.UnknownBusiness;
            if (b.Status == BusinessStatus.Closed) return RejectReason.BusinessClosed;
            if (b.Status != BusinessStatus.Open) return RejectReason.NotOpen;
            if (!Can(sim, BusinessRules.TypeOf(sim, b))) return RejectReason.InvalidArgument;
            if (b.Worker == WorkerKind.None) return RejectReason.NoWorker;
            return Count(b) >= Def(sim).Max ? RejectReason.TeamFull : RejectReason.None;
        }

        /// <summary>What hiring one costs now: the rest of the season's wage and their place.</summary>
        public static long CostNow(Simulation sim, BusinessTypeDef t) { return PeopleRules.RestOfSeason(sim, Wage(sim, t)) + PlaceCost(sim, t); }

        /// <summary>Hires one: paid from the shop's cash, then yours; they start at once before it opens, else tomorrow.</summary>
        internal static CommandResult Hire(Simulation sim, long businessId)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            RejectReason r = CanHire(sim, b);
            if (r != RejectReason.None) return CommandResult.Reject(r);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long wage = PeopleRules.RestOfSeason(sim, Wage(sim, t)), place = PlaceCost(sim, t), now = sim.State.Clock.SimTime;
            if (!BusinessBooks.PutIn(sim, b, wage + place)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            string reference = "business:" + b.Id;
            Pay(sim, b, wage);
            if (place > 0) b.Ledger.Post(now, sim.Period, "ledger.helperPlace", reference, new Posting(Account.Equipment, place), new Posting(Account.Cash, -place));
            if (b.Helpers == null) b.Helpers = new HelpersState();
            b.Helpers.Count++;
            if (MarketRules.HourOfDay(sim) >= b.OpenHour) b.Helpers.New++;
            Fill(sim, b);
            ShopRules.PutOutFor(sim, b);
            sim.Emit(new HelpersChanged(now, b.Id, Team(b), HelperChange.Hired));
            return CommandResult.Ok;
        }

        /// <summary>How many go at the season's end; 0 keeps them all. They have been paid to the end of it.</summary>
        internal static CommandResult SetLeaving(Simulation sim, long businessId, int n)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b == null || b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Helpers == null || n < 0 || n > b.Helpers.Count) return CommandResult.Reject(RejectReason.InvalidArgument);
            b.Helpers.Leaving = n;
            return CommandResult.Ok;
        }

        private static void Pay(Simulation sim, Business b, long amount)
        {
            if (amount > 0)
                b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.helperWages", "business:" + b.Id, new Posting(Account.HiredLabour, amount), new Posting(Account.Cash, -amount));
        }

        /// <summary>The next season's wages for those who stay.</summary>
        public static long NextWages(Simulation sim, Business b) { return b.Helpers == null ? 0 : (b.Helpers.Count - b.Helpers.Leaving) * Wage(sim, BusinessRules.TypeOf(sim, b)); }

        /// <summary>At the close: those let go leave, the rest are paid ahead, as many as the shop's cash and overdraft reach.</summary>
        internal static void Renew(Simulation sim, Business b)
        {
            HelpersState s = b.Helpers;
            if (s == null || s.Count == 0) return;
            int before = s.Count;
            s.Count -= s.Leaving;
            s.Leaving = 0;
            long wage = Wage(sim, BusinessRules.TypeOf(sim, b));
            int kept = s.Count;
            while (s.Count > 0 && BusinessBooks.CanSpend(sim, b) < s.Count * wage) s.Count--;
            bool unpaid = s.Count < kept;
            if (s.Count > 0)
            {
                BusinessBooks.Draw(sim, b, s.Count * wage);
                Pay(sim, b, s.Count * wage);
            }
            if (s.Count == before) return;
            s.New = System.Math.Min(s.New, s.Count);
            Trim(sim, b);
            ShopRules.PutOutFor(sim, b);
            sim.Emit(new HelpersChanged(sim.State.Clock.SimTime, b.Id, Team(b), unpaid ? HelperChange.Unpaid : HelperChange.LetGo));
        }

        /// <summary>A new day: everybody hired yesterday works.</summary>
        internal static void NewDay(Business b) { if (b.Helpers != null) b.Helpers.New = 0; }

        /// <summary>When one is hired and at 6:00: who has gone is dropped, then the posts go to your jobless townspeople, nearest first (spec 038 §3.1's rule).</summary>
        internal static void Fill(Simulation sim, Business b)
        {
            HelpersState s = b.Helpers;
            if (s == null || sim.State.Citizens == null) return;
            for (int i = s.Members.Count - 1; i >= 0; i--)
            {
                Citizen c = sim.State.Citizens.Citizen(s.Members[i]);
                bool here = c != null && c.Living && c.Job == CitizenJob.Business && c.Employer == b.Id;
                if (here && !HouseholdRules.IsElder(sim, c)) continue;
                s.Members.RemoveAt(i);
                if (!here) continue;
                c.Job = CitizenJob.Retired;
                c.Story.Add(new StoryLine(StoryKind.Retired, sim.State.Clock.SimTime, 0));
                CrewRules.Budget(sim, c);
            }
            if (s.Members.Count >= s.Count) return;
            foreach (Citizen c in CrewRules.Candidates(sim, b.TileId, false))
            {
                s.Members.Add(c.Id);
                c.Job = CitizenJob.Business;
                c.Employer = b.Id;
                c.Story.Add(new StoryLine(StoryKind.Hired, sim.State.Clock.SimTime, 0));
                CrewRules.Budget(sim, c);
                if (s.Members.Count >= s.Count) return;
            }
        }

        private static void Trim(Simulation sim, Business b)
        {
            while (b.Helpers.Members.Count > b.Helpers.Count)
            {
                long id = b.Helpers.Members[b.Helpers.Members.Count - 1];
                b.Helpers.Members.RemoveAt(b.Helpers.Members.Count - 1);
                Citizen c = sim.State.Citizens?.Citizen(id);
                if (c == null || c.Job != CitizenJob.Business || c.Employer != b.Id) continue;
                c.Job = CitizenJob.None;
                c.Employer = 0;
                CrewRules.Budget(sim, c);
            }
        }

        /// <summary>The shop closed or was sold: they go home.</summary>
        internal static void Release(Simulation sim, Business b)
        {
            if (b.Helpers == null) return;
            b.Helpers.Count = b.Helpers.New = b.Helpers.Leaving = 0;
            Trim(sim, b);
        }

        // ---- is one more worth it? ----

        /// <summary>What customers ask of it in a usual day (cups, portions, pieces or grams), and what the team can serve.</summary>
        public static long Wanted(Simulation sim, Business b) { return ManagerChoices.Asked(sim, b, BusinessRules.TypeOf(sim, b)); }

        public static long Serves(Simulation sim, Business b, int team) { return ShopRules.DayCapacity(sim, b, BusinessRules.TypeOf(sim, b), team - 1); }

        /// <summary>What one more would leave a season: the customers they'd serve at today's prices less the goods, less their wage.</summary>
        public static long OneMore(Simulation sim, Business b, out long sales, out long goods, out long wage)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            ManagerChoices.Outcome now = ManagerChoices.ShopDay(sim, b, t, b.PriceFactor, b.Quality, new long[sim.Config.Game.Market.Goods.Count], out _, Count(b));
            ManagerChoices.Outcome more = ManagerChoices.ShopDay(sim, b, t, b.PriceFactor, b.Quality, new long[sim.Config.Game.Market.Goods.Count], out _, Count(b) + 1);
            int days = sim.Clock.DaysPerSeason;
            sales = (more.Sales - now.Sales) * days;
            goods = sales - (more.Left - now.Left) * days;
            wage = Wage(sim, t);
            return sales - goods - wage;
        }
    }
}
