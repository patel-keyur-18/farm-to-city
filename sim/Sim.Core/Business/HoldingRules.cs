using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;

namespace Sim.Core.Business
{
    /// <summary>
    /// A general manager over two to four of your businesses (spec 043 §3.6, ADR 0294). Each keeps its own worker or crew. He sets their days
    /// as a manager does (<see cref="ManagerChoices"/>) and buys for all of them together: at the close each gets back a share of what it bought from outside since it joined
    /// (by his stars, less for the second, third and fourth). You pay him: a base upfront each season and a share of the group's profit.
    /// </summary>
    public static class HoldingRules
    {
        /// <summary>
        /// The ledger lines that are buying from outside: the market, neighbours, the commission agent, fuel, supplies, repairs, the district.
        /// What one of your own farm or businesses sells another is left out, or money could be made from buying from yourself.
        /// </summary>
        public static readonly IReadOnlyList<string> Bought = new[]
        {
            "ledger.boughtAtMarket", "ledger.boughtFromNeighbours", "ledger.millGrainPaid", "ledger.fuel", "ledger.busDiesel", "ledger.power",
            "ledger.supplies", "ledger.roomSupplies", "ledger.repairs", "ledger.truckLoad", "ledger.legCost", "ledger.costOfGoods",
            "ledger.farmFeed", "ledger.vaccine", "ledger.tuitionSupplies", "ledger.cloth", "ledger.timber",
        };

        private static HoldingDef Def(Simulation sim) { return sim.Config.Game?.Managers?.Holding; }

        /// <summary>A holding is on from the Town, with managers.</summary>
        public static bool On(Simulation sim) { return Def(sim) != null && ManagerRules.On(sim) && Town.TownshipRules.TownReached(sim); }

        public static Holding Of(Simulation sim) { return sim.State.Businesses?.Holding; }

        public static int Stars(Simulation sim) { return ManagerRules.Defs(sim).Stars(Of(sim).Skill); }

        /// <summary>What buying together saves the first business, at his stars.</summary>
        public static Fixed Discount(Simulation sim) { return Def(sim).Discount[Stars(sim) - 1]; }

        private static bool Staffed(Business b) { return b.Worker == WorkerKind.Citizen || b.Worker == WorkerKind.Neighbour || b.Crewed != null && b.Mall == null; } // the mall buys nothing and nobody of yours works there

        /// <summary>The businesses he works with now, in the order they joined: open, with their own people and no manager of their own.</summary>
        public static List<Business> Members(Simulation sim)
        {
            var list = new List<Business>();
            if (Of(sim) == null) return list;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.HoldingSince > 0 && b.Status == BusinessStatus.Open && ManagerRules.Of(sim, b.Id) == null && Staffed(b)) list.Add(b);
            list.Sort((x, y) => x.HoldingSince != y.HoldingSince ? x.HoldingSince.CompareTo(y.HoldingSince) : x.Id.CompareTo(y.Id));
            return list;
        }

        /// <summary>The share of its outside buying a business gets back (0 outside the group, or when the group is too small).</summary>
        public static Fixed Share(Simulation sim, Business b)
        {
            List<Business> members = Members(sim);
            int rank = members.IndexOf(b);
            if (rank < 0 || members.Count < Def(sim).Minimum) return Fixed.Zero;
            return Discount(sim) * Def(sim).Effect[System.Math.Min(rank, Def(sim).Effect.Count - 1)];
        }

        /// <summary>What he asks a season at this skill, at today's prices.</summary>
        public static long Asked(Simulation sim, Fixed skill) { return PeopleRules.AskedWage(sim, Def(sim).BaseWage, skill, false); }

        // ---- joining and leaving ----

        public static RejectReason CanJoin(Simulation sim, long businessId)
        {
            if (Of(sim) == null) return RejectReason.NoGeneralManager;
            Business b = sim.State.Businesses.Find(businessId);
            if (b == null || b.Status == BusinessStatus.Closed) return RejectReason.UnknownBusiness;
            if (b.HoldingSince > 0) return RejectReason.AlreadyInHolding;
            if (ManagerRules.Of(sim, b.Id) != null) return RejectReason.HasManager;
            if (!Staffed(b)) return RejectReason.CannotJoinHolding;
            int n = 0;
            foreach (Business x in sim.State.Businesses.Businesses) if (x.HoldingSince > 0 && x.Status != BusinessStatus.Closed) n++;
            return n >= Def(sim).Span ? RejectReason.HoldingFull : RejectReason.None;
        }

        internal static CommandResult Join(Simulation sim, long businessId)
        {
            RejectReason why = CanJoin(sim, businessId);
            if (why != RejectReason.None) return CommandResult.Reject(why);
            sim.State.Businesses.Find(businessId).HoldingSince = System.Math.Max(1, sim.State.Clock.SimTime);
            return CommandResult.Ok;
        }

        internal static CommandResult Leave(Simulation sim, long businessId)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b == null || b.HoldingSince == 0) return CommandResult.Reject(RejectReason.UnknownBusiness);
            b.HoldingSince = 0; // its line in the last report stays
            return CommandResult.Ok;
        }

        private static void Forget(Business b)
        {
            b.HoldingSince = b.HoldingSaved = b.HoldingPurchases = b.HoldingGoal = b.HoldingResult = b.HoldingReported = 0;
            b.HoldingMet = false;
        }

        // ---- hiring and letting go ----

        /// <summary>He starts: the base for the rest of the season from your own cash (checked by the command).</summary>
        internal static void Hire(Simulation sim, Applicant a, long wage)
        {
            PeopleState s = sim.State.People;
            long t = sim.State.Clock.SimTime;
            Citizen c = a.CitizenId == 0 ? null : sim.State.Citizens.Citizen(a.CitizenId);
            sim.State.Businesses.Holding = new Holding
            {
                CitizenId = a.CitizenId, Name = a.Name, Skill = c == null ? Fixed.FromInt(a.Skill) : c.Crafting, Trait1 = a.Trait1, Trait2 = a.Trait2,
                Style = ManagerRules.StyleOf(sim, a), Wage = wage, HiredAt = t,
            };
            long prepay = PeopleRules.RestOfSeason(sim, wage);
            Pay(sim, "ledger.generalManager", prepay);
            s.Applicants.RemoveAll(x => x.Place == HiringRules.HoldingPlace);
            s.Posts.RemoveAll(x => x.Place == HiringRules.HoldingPlace);
            if (c != null)
            {
                c.Job = CitizenJob.Business;
                c.Employer = HiringRules.HoldingPlace;
                c.Story.Add(new StoryLine(StoryKind.Hired, t, 0));
                HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
            }
            sim.Emit(new GeneralManagerHired(t, wage, prepay));
        }

        private static void Pay(Simulation sim, string memo, long amount)
        {
            if (amount > 0) sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, memo, "holding", new Posting(Account.HiredLabour, amount), new Posting(Account.Cash, -amount));
        }

        // He goes: the group goes with him, and a townsperson is back to outside work with their skill kept.
        private static void Remove(Simulation sim, long severance)
        {
            Holding h = Of(sim);
            foreach (Business b in sim.State.Businesses.Businesses) if (b.HoldingSince > 0 || b.HoldingReported > 0) Forget(b);
            sim.State.Businesses.Holding = null;
            Citizen c = h.CitizenId == 0 ? null : sim.State.Citizens?.Citizen(h.CitizenId);
            if (c != null)
            {
                c.Crafting = h.Skill;
                if (c.Job == CitizenJob.Business && c.Employer == HiringRules.HoldingPlace)
                {
                    c.Job = CitizenJob.None;
                    c.Employer = 0;
                    HouseholdRules.SetBudget(sim, sim.State.Citizens.Household(c.HouseholdId));
                }
            }
            sim.Emit(new GeneralManagerLeft(sim.State.Clock.SimTime, severance));
        }

        /// <summary>Lets him go: he keeps the season's pay; after his first season, severance of 10% of the wage, as any worker's.</summary>
        internal static CommandResult Dismiss(Simulation sim)
        {
            Holding h = Of(sim);
            if (h == null) return CommandResult.Reject(RejectReason.NoGeneralManager);
            long severance = h.SeasonsWorked == 0 ? 0 : System.Math.Min(Money.MulRate(h.Wage, sim.Config.Game.People.Hand.SeveranceShare), System.Math.Max(0, sim.State.Ledger.Cash));
            Pay(sim, "ledger.severance", severance);
            HrRules.Repute(sim, h.SeasonsWorked == 0 ? sim.Config.Game.People.Reputation.ProbationLetGo : severance > 0 ? sim.Config.Game.People.Reputation.Severance : 0);
            Remove(sim, severance);
            return CommandResult.Ok;
        }

        // ---- the morning and the close ----

        /// <summary>Once a day, before the stalls fill and the makers start: each business in the group is set as a manager of its own would set it, by the goal you gave him.</summary>
        internal static void Morning(Simulation sim)
        {
            if (!On(sim) || Of(sim) == null) return;
            Holding h = Of(sim);
            long day = sim.State.Clock.SimTime / ClockDef.SecondsPerDay;
            if (h.SetDay == day) return;
            h.SetDay = day;
            Citizen c = h.CitizenId == 0 ? null : sim.State.Citizens.Citizen(h.CitizenId);
            if (h.CitizenId != 0 && (c == null || !c.Living || HouseholdRules.IsElder(sim, c))) { Remove(sim, 0); return; }
            List<Business> members = Members(sim);
            if (members.Count < Def(sim).Minimum) return;
            foreach (Business b in members) ManagerChoices.Set(sim, b, ManagerRules.Defs(sim).Styles[h.Style], h.Target);
        }

        /// <summary>At the close, before the manager's share and the tax: what this business gets back for having bought with the others.</summary>
        internal static void Rebate(Simulation sim, Business b, long closing)
        {
            if (Of(sim) == null || b.HoldingSince == 0) return;
            long bought = BoughtSince(sim, b, closing, b.HoldingSince);
            long saved = Money.RoundToCoin(Money.MulRate(bought, Share(sim, b)));
            b.HoldingPurchases = bought;
            b.HoldingSaved = saved;
            if (saved > 0) b.Ledger.Post(sim.State.Clock.SimTime, closing, "ledger.bulkBuying", "business:" + b.Id, new Posting(Account.Cash, saved), new Posting(Account.CostOfGoodsSold, -saved));
        }

        /// <summary>What a business paid to outsiders in <paramref name="period"/> from <paramref name="since"/> on.</summary>
        public static long BoughtSince(Simulation sim, Business b, long period, long since)
        {
            long bought = 0;
            foreach (JournalEntry e in b.Ledger.Entries)
            {
                if (e.Period != period || e.SimTime < since || !Contains(e.DescriptionKey)) continue;
                foreach (Posting p in e.Postings) if (p.Account == Account.Cash && p.Amount < 0) bought -= p.Amount;
            }
            return bought;
        }

        private static bool Contains(string key)
        {
            for (int i = 0; i < Bought.Count; i++) if (Bought[i] == key) return true;
            return false;
        }

        /// <summary>After every business's books are closed: his share of the group's profit, and each business against the target.</summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            Holding h = Of(sim);
            if (h == null) return;
            ManagersDef d = ManagerRules.Defs(sim);
            long profit = 0, saved = 0;
            foreach (Business b in Members(sim))
            {
                if (b.Reports.Count == 0) continue;
                BusinessReport now = b.Reports[b.Reports.Count - 1]; // the books as they closed (a live report reads the new season's balances)
                BusinessReport last = b.Reports.Count < 2 ? null : b.Reports[b.Reports.Count - 2];
                bool growth = h.Target == ManagerTarget.Growth;
                long result = growth ? ManagerRules.Sales(now) : BusinessBooks.NetProfit(now);
                long before = last == null ? (growth ? b.Plan.Revenue : b.Plan.Profit) : growth ? ManagerRules.Sales(last) : BusinessBooks.NetProfit(last);
                b.HoldingGoal = before > 0 ? Money.MulRate(before, growth ? d.GrowthGoalRise : d.ProfitGoalRise) : 0;
                b.HoldingResult = result;
                b.HoldingMet = result >= b.HoldingGoal;
                b.HoldingReported = closing + 1;
                profit += BusinessBooks.NetProfit(now);
                saved += b.HoldingSaved;
            }
            long share = profit > 0 ? Money.MulRate(profit, Def(sim).ProfitShare) : 0;
            share = System.Math.Min(share, System.Math.Max(0, sim.State.Ledger.Cash));
            Pay(sim, "ledger.generalManagerShare", share);
            h.ReportPeriod = closing + 1;
            h.ReportShare = share;
            h.ReportSaved = saved;
            h.ReportProfit = profit;
            sim.Emit(new HoldingReported(sim.State.Clock.SimTime, share, saved));
        }

        /// <summary>After the loans: the new season's base from your cash, at what his skill now asks, or he goes.</summary>
        internal static void Renew(Simulation sim)
        {
            Holding h = Of(sim);
            if (h == null) return;
            long wage = System.Math.Max(h.Wage, Asked(sim, h.Skill));
            if (!sim.State.Ledger.CanAfford(wage))
            {
                HrRules.Repute(sim, sim.Config.Game.People.Reputation.Lapse);
                Remove(sim, 0);
                return;
            }
            h.Wage = wage;
            Pay(sim, "ledger.generalManager", wage);
            h.SeasonsWorked++;
            var traits = sim.Config.Game.People.Traits;
            Fixed skill = h.Skill + sim.Config.Game.People.Hand.SkillGainPerSeason * traits[h.Trait1].SkillGainFactor * traits[h.Trait2].SkillGainFactor;
            h.Skill = skill > Fixed.FromInt(100) ? Fixed.FromInt(100) : skill;
        }
    }

    /// <summary>The general manager of your holding (spec 043 §3.6, schema 39): one at most; its businesses say since when they are in it.</summary>
    public sealed class Holding
    {
        /// <summary>The townsperson, or 0 for a commuter.</summary>
        public long CitizenId { get; internal set; }
        public PersonName Name { get; internal set; }
        public Fixed Skill { get; internal set; }
        public int Trait1 { get; internal set; }
        public int Trait2 { get; internal set; }

        /// <summary>Index into the managers' styles.</summary>
        public int Style { get; internal set; }
        public long Wage { get; internal set; }
        public long HiredAt { get; internal set; }
        public int SeasonsWorked { get; internal set; }
        public ManagerTarget Target { get; internal set; }

        /// <summary>The day he last set the businesses.</summary>
        public long SetDay { get; internal set; }

        /// <summary>The last close he reported (period + 1; 0 before the first), his share then, what buying together saved and the group's profit.</summary>
        public long ReportPeriod { get; internal set; }
        public long ReportShare { get; internal set; }
        public long ReportSaved { get; internal set; }
        public long ReportProfit { get; internal set; }

        internal Holding Clone() { return (Holding)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(CitizenId); h.WriteInt(Name.First); h.WriteFixed(Skill); h.WriteInt(Trait1); h.WriteInt(Trait2); h.WriteInt(Style);
            h.WriteLong(Wage); h.WriteLong(HiredAt); h.WriteInt(SeasonsWorked); h.WriteInt((int)Target); h.WriteLong(SetDay);
            h.WriteLong(ReportPeriod); h.WriteLong(ReportShare); h.WriteLong(ReportSaved); h.WriteLong(ReportProfit);
            Name.WriteFamily(h);
        }

        internal static Holding ReadFrom(Saves.SaveReader r)
        {
            var m = new Holding
            {
                CitizenId = r.ReadLong(), Name = new PersonName(r.ReadInt()), Skill = r.ReadFixed(), Trait1 = r.ReadInt(), Trait2 = r.ReadInt(), Style = r.ReadInt(),
                Wage = r.ReadLong(), HiredAt = r.ReadLong(), SeasonsWorked = r.ReadInt(), Target = (ManagerTarget)r.ReadInt(), SetDay = r.ReadLong(),
                ReportPeriod = r.ReadLong(), ReportShare = r.ReadLong(), ReportSaved = r.ReadLong(), ReportProfit = r.ReadLong(),
            };
            m.Name = m.Name.With(PersonName.ReadFamily(r));
            return m;
        }
    }
}
