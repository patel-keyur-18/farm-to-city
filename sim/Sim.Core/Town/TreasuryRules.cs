using System;
using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>Which tax an intake is for (spec 021 §3.3; the rates are spec 022's).</summary>
    public enum TaxKind
    {
        House = 0,
        Business = 1,

        /// <summary>The market fee on shop sales (spec 040 §3.6, from the Town).</summary>
        Market = 2,
    }

    /// <summary>
    /// The town treasury (spec 021, ADR 0108): a second wallet with its own books, fed by grants, pitch rents, taxes and gifts, paying
    /// seven departments in the order they are listed, and never paying the founder or his businesses.
    /// </summary>
    public static class TreasuryRules
    {
        public static TreasuryDef Def(Simulation sim) { return sim.Config.Game?.Treasury; }

        /// <summary>The treasury's state, or null in a town whose content has none.</summary>
        public static TreasuryState State(Simulation sim) { return sim.State.Treasury; }

        public static bool IsOpen(Simulation sim) { return sim.State.Treasury != null && sim.State.Treasury.Opened; }

        /// <summary>
        /// The treasury has taken over from the founder (spec 021 §3.1): from the first close after it opened, the school's upkeep is its
        /// Education line and the shops' pitch rent is its income. Nothing earlier changes.
        /// </summary>
        public static bool TakenOver(Simulation sim)
        {
            if (!IsOpen(sim)) return false;
            long season = sim.Clock.SecondsPerSeason;
            return sim.State.Clock.SimTime >= (State(sim).OpenedAt / season + 1) * season;
        }

        /// <summary>The Township arrived (spec 021 §3.1): the treasury opens once, with the district's start-up grant and nothing from your wallet.</summary>
        internal static void OnEra(Simulation sim)
        {
            TreasuryDef d = Def(sim);
            TreasuryState s = State(sim);
            if (d == null || s == null || s.Opened || sim.State.Era == null || sim.State.Era.Current < d.Era) return;
            long now = sim.State.Clock.SimTime;
            s.OpenedAt = now;
            long grant = MarketRules.Indexed(sim, d.StartUpGrant);
            if (grant > 0) s.Ledger.Post(now, sim.Period, "ledger.townStartUpGrant", "district", new Posting(Account.Cash, grant), new Posting(Account.StartUpGrant, -grant));
            s.SeasonOpeningCash = 0; // the grant is the first season's first income
            for (int i = 0; i < d.Lines.Count; i++)
                if (LineActive(sim, d.Lines[i])) { s.SetSeen(d.Lines[i].Id, true); AddToBudget(sim, d.Lines[i]); } // the first year's budget is its needs (spec 021 §3.6)
            s.HouseRate = d.Taxes.HouseRate; s.BusinessRate = d.Taxes.BusinessRate; s.MarketRate = d.Taxes.MarketRate; // spec 022 §3.4: the defaults at the opening
            s.Window = BudgetWindow.Set;
            s.WindowPeriod = sim.Period;
            s.YearBudgeted = (int)(sim.Period / ClockYear(sim));
            sim.Emit(new TreasuryOpened(now, grant));
            sim.Emit(new BudgetWindowOpened(now, false));
        }

        private static long ClockYear(Simulation sim) { return Definitions.ClockDef.SeasonsPerYear; }

        /// <summary>A new line joins its department's budget at its needs at once (spec 021 §3.6), and its needs count as known when the budget was set.</summary>
        private static void AddToBudget(Simulation sim, LineDef line)
        {
            TreasuryState s = State(sim);
            long amount = LineAmount(sim, line);
            s.Budget[line.Department] += amount;
            s.BudgetNeeds[line.Department] += amount;
        }

        /// <summary>A line that has joined its budget costs more from now (a building enlarged, spec 047 §3.5): the budget and its known needs take the growth.</summary>
        internal static void Grow(Simulation sim, LineDef line, long more)
        {
            TreasuryState s = State(sim);
            if (!IsOpen(sim) || !s.Seen(line.Id)) return; // not in the budget yet: it joins whole at the close
            s.Budget[line.Department] += more;
            s.BudgetNeeds[line.Department] += more;
        }

        // ---- the budget (spec 021 §3.6) ----

        /// <summary>The most a department's budget may be: <c>budgetMaxOfNeeds</c> of its needs now (spec 021 §3.6).</summary>
        public static long MaxBudget(Simulation sim, int department)
        {
            return Money.MulRate(Needs(sim, department), Def(sim).BudgetMaxOfNeeds); // money × rate stays a long (ADR 0228)
        }

        /// <summary>
        /// The proposal filled in for the player (spec 021 §3.6): last year's actuals at today's prices. A department's needs now, times the
        /// share of its needs it was paid over the last four closes; with no closes yet, its needs.
        /// </summary>
        public static long Proposal(Simulation sim, int department)
        {
            TreasuryState s = State(sim);
            long needs = Needs(sim, department), sumPaid = 0, sumNeeds = 0;
            for (int i = Math.Max(0, s.Reports.Count - Definitions.ClockDef.SeasonsPerYear); i < s.Reports.Count; i++)
            {
                DepartmentRow row = s.Reports[i].Rows[department];
                sumPaid += row.Paid;
                sumNeeds += row.Needs;
            }
            if (needs <= 0 || sumNeeds <= 0) return needs;
            return Math.Min(needs, needs * sumPaid / sumNeeds);
        }

        /// <summary>
        /// A window opens after a close (spec 021 §3.6): at each Spring close the year's proposal is in force at once and the set window opens;
        /// at the Monsoon close, if a budget was set earlier this year and not yet revised, the revision window opens. A window lasts until it
        /// is accepted or the next close.
        /// </summary>
        private static void OpenWindows(Simulation sim)
        {
            TreasuryState s = State(sim);
            long now = sim.State.Clock.SimTime;
            int seasons = Definitions.ClockDef.SeasonsPerYear;
            int season = (int)(sim.Period % seasons), year = (int)(sim.Period / seasons);
            s.Window = BudgetWindow.None;
            CouncilRules.Clear(sim); // changes a window left unvoted don't carry into the next
            if (season == 0)
            {
                for (int dept = 0; dept < TreasuryState.Departments; dept++)
                {
                    s.Budget[dept] = Proposal(sim, dept);
                    s.BudgetNeeds[dept] = Needs(sim, dept);
                }
                s.Window = BudgetWindow.Set;
                s.WindowPeriod = sim.Period;
                s.WindowSeen = false;
                s.YearBudgeted = year;
                s.Revised = false;
                sim.Emit(new BudgetWindowOpened(now, false));
            }
            else if (season == 2 && s.YearBudgeted == year && !s.Revised)
            {
                s.Window = BudgetWindow.Revise;
                s.WindowPeriod = sim.Period;
                s.WindowSeen = false;
                s.Revised = true;
                sim.Emit(new BudgetWindowOpened(now, true));
            }
        }

        /// <summary>One department's budget changed in an open window (spec 021 §3.6): 0 to <see cref="MaxBudget"/>.</summary>
        internal static Commands.RejectReason SetBudget(Simulation sim, int department, long amount)
        {
            if (!IsOpen(sim)) return Commands.RejectReason.NoTreasury;
            TreasuryState s = State(sim);
            if (s.Window == BudgetWindow.None) return Commands.RejectReason.NoWindow;
            if (department < 0 || department >= TreasuryState.Departments || amount < 0 || amount > MaxBudget(sim, department)) return Commands.RejectReason.OutOfRange;
            if (CouncilRules.NeedsVote(sim)) { CouncilRules.Stage(sim, department, amount); s.WindowSeen = true; return Commands.RejectReason.None; } // a hostile council votes on a revision (spec 041 §3.10)
            s.Budget[department] = amount;
            s.BudgetNeeds[department] = Needs(sim, department);
            s.WindowSeen = true;
            sim.Emit(new BudgetSet(sim.State.Clock.SimTime, department, amount));
            return Commands.RejectReason.None;
        }

        /// <summary>The budget taken as it stands (spec 021 §3.6): the window is marked seen and closes until the next one.</summary>
        internal static Commands.RejectReason AcceptBudget(Simulation sim)
        {
            if (!IsOpen(sim)) return Commands.RejectReason.NoTreasury;
            TreasuryState s = State(sim);
            if (s.Window == BudgetWindow.None) return Commands.RejectReason.NoWindow;
            if (CouncilRules.StagedCount(sim) > 0) // changes wait for a vote: put them, or set them back; a council that turned friendly lets them stand
            {
                if (CouncilRules.NeedsVote(sim)) return Commands.RejectReason.VoteNeeded;
                CouncilRules.Apply(sim);
            }
            s.WindowSeen = true;
            s.Window = BudgetWindow.None;
            sim.Emit(new BudgetAccepted(sim.State.Clock.SimTime));
            return Commands.RejectReason.None;
        }

        // ---- what the departments need ----

        /// <summary>A line's amount a season at today's prices (spec 021 §3.4); the watchman's lines pay for every post that stands and every watchman in one (ADR 0380).</summary>
        public static long LineAmount(Simulation sim, LineDef line)
        {
            long one = OneAmount(sim, line);
            if (line.Requires == LineRequires.TrafficPolice) return TrafficPoliceRules.For(sim, TrafficPoliceRules.DaysDue(sim));
            if (line.Civic != CivicDef.Watchman) return one;
            int n = line.Requires == LineRequires.CivicBuilt ? WatchPostRules.Built(sim) : line.Requires == LineRequires.CivicStaffed ? WatchPostRules.Staffed(sim) : 1;
            return one * Math.Max(1, n);
        }

        /// <summary>The line's amount for one building or one person.</summary>
        internal static long OneAmount(Simulation sim, LineDef line)
        {
            TreasuryDef d = Def(sim);
            long baseAmount;
            switch (line.Source)
            {
                case Definitions.LineAmount.ClerkWage: baseAmount = d.ClerkWage; break;
                case Definitions.LineAmount.DoctorAllowance: baseAmount = d.DoctorAllowance; break;
                case Definitions.LineAmount.SchoolUpkeep: return SchoolRules.Upkeep(sim);
                case Definitions.LineAmount.Policy: return PolicyRules.Cost(sim, (PolicyId)line.Policy);
                case Definitions.LineAmount.RoadUpkeep: return RoadWayRules.Upkeep(sim, RoadWayRules.WayOf(sim, line));
                case Definitions.LineAmount.RoadRenewal: return RoadWayRules.RenewalCost(sim, RoadWayRules.WayOf(sim, line));
                case Definitions.LineAmount.PerHome: return MarketRules.Indexed(sim, line.Amount) * TaxRules.Homes(sim);
                default: baseAmount = line.Amount; break;
            }
            long amount = EnlargeRules.OnLine(sim, line, MarketRules.Indexed(sim, baseAmount));
            if (line.Requires == LineRequires.Road) amount *= RoadWayRules.UpkeepTimes(sim, 0); // the main road as an avenue (spec 053 §3.6)
            // spec 022 §3.5: the minimum wage binds the town's own clerk too
            return line.Source == Definitions.LineAmount.ClerkWage ? PolicyRules.WageFloor(sim, amount, sim.Config.Game.People.Hand.MarketWage) : amount;
        }

        /// <summary>Whether a line exists now (spec 021 §3.4's "Opens with").</summary>
        public static bool LineActive(Simulation sim, LineDef line)
        {
            switch (line.Requires)
            {
                case LineRequires.School: return SchoolRules.IsOpen(sim);
                case LineRequires.Secondary: return SecondarySchoolRules.IsOpen(sim);
                case LineRequires.Police: return StationRules.IsOpen(sim, StationRules.Police);
                case LineRequires.Fire: return StationRules.IsOpen(sim, StationRules.Fire);
                case LineRequires.Embankment: return FloodRules.IsOpen(sim);
                case LineRequires.SolarPark: return SolarRules.IsOpen(sim);
                case LineRequires.College: return CollegeRules.IsOpen(sim);
                case LineRequires.Hospital: return HospitalRules.IsOpen(sim);
                case LineRequires.TrafficPolice: return TrafficPoliceRules.DaysDue(sim) > 0;
                case LineRequires.Clinic: return ClinicStaffed(sim);
                case LineRequires.ClinicOpen: return ClinicRules.IsOpen(sim);
                case LineRequires.Road: return RoadRules.IsBuilt(sim);
                case LineRequires.Policy: return PolicyRules.LineActive(sim, line.Policy);
                case LineRequires.CivicBuilt: return line.Civic == CivicDef.Watchman ? WatchPostRules.Built(sim) > 0 : CivicRules.Built(sim, line.Civic);
                case LineRequires.UtilityBuilt: return UtilityRules.LineOn(sim, line.Utility);
                case LineRequires.CivicStaffed: return line.Civic == CivicDef.Watchman ? WatchPostRules.Staffed(sim) > 0 : CivicRules.Staffed(sim, line.Civic) && CivicRules.Post(sim, line.Civic).Status == PostStatus.InPost;
                case LineRequires.RoadPaved: return RoadWayRules.UpkeepOn(sim, RoadWayRules.WayOf(sim, line));
                case LineRequires.RoadRenewal: return RoadWayRules.RenewalOn(sim, RoadWayRules.WayOf(sim, line));
                default: return true;
            }
        }

        /// <summary>A doctor is in post at an open clinic (spec 021 §3.3, spec 023 §3.1): without one the town gets the untied grant only and the doctor's line is closed.</summary>
        public static bool ClinicStaffed(Simulation sim) { return ClinicRules.InPost(sim); }

        /// <summary>A department's needs now: the sum of its active lines (spec 021 §3.4).</summary>
        public static long Needs(Simulation sim, int department)
        {
            TreasuryDef d = Def(sim);
            long sum = 0;
            foreach (LineDef l in d.Lines) if (l.Department == department && LineActive(sim, l)) sum += LineAmount(sim, l);
            return sum;
        }

        private const int RoadsDepartment = 3;
        private const int HealthDept = 1;
        private const int EducationDept = 2; // the third department, in payment order (spec 021 §3.4)

        /// <summary>The Education service is at or above its minimum (or there is no treasury): a school year counts (spec 021 §3.5).</summary>
        public static bool EducationServes(Simulation sim)
        {
            return !IsOpen(sim) || State(sim).Condition[EducationDept] >= Def(sim).EducationMinCondition;
        }

        /// <summary>The treasury's residents: your citizens, and the old village's cohort once it has joined (spec 023).</summary>
        public static int Residents(Simulation sim) { return (sim.State.Citizens?.Population ?? 0) + CohortRules.People(sim) - ScholarshipRules.StudyingNow(sim); } // a student away is not a resident (spec 043 §3.7)

        // ---- income ----

        /// <summary>
        /// A tax bill's intake (spec 021 §3.3, for spec 022): the office collects <c>officeBase + officeWeight × condition</c> of what is
        /// billed, rounded down; the payer pays only what is collected. Returns the amount collected, which the caller charges its payer.
        /// </summary>
        public static long CollectTax(Simulation sim, TaxKind kind, string payer, long billed)
        {
            if (!IsOpen(sim) || billed <= 0) return 0;
            long collected = TaxRules.Collected(sim, billed);
            ReceiveTax(sim, kind, payer, collected);
            return collected;
        }

        /// <summary>Tax money the treasury is paid (spec 021 §3.3): income of the season that ended, posted as it comes in.</summary>
        internal static void ReceiveTax(Simulation sim, TaxKind kind, string payer, long amount)
        {
            if (!IsOpen(sim) || amount <= 0) return;
            State(sim).Ledger.Post(sim.State.Clock.SimTime, sim.AccrualPeriod, "ledger.townTax", "tax:" + payer,
                new Posting(Account.Cash, amount), new Posting(kind == TaxKind.House ? Account.HouseTaxIncome : kind == TaxKind.Business ? Account.BusinessTaxIncome : Account.MarketFeeIncome, -amount));
        }

        /// <summary>A permit fee (spec 021 §3.3, for spec 024): straight to Fees. The payer is a builder or a townsperson, never the treasury's own.</summary>
        public static void CollectFee(Simulation sim, string payer, long amount, Account account = Account.Fees)
        {
            if (!IsOpen(sim) || amount <= 0) return;
            State(sim).Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.townFee", "fee:" + payer, new Posting(Account.Cash, amount), new Posting(account, -amount));
        }

        /// <summary>
        /// A shop's pitch rent really paid (spec 021 §3.3), credited in the same step as the shop's own entry. Before the first close after
        /// the opening, and for a shop that couldn't pay, nothing is credited.
        /// </summary>
        internal static void CreditPitchRent(Simulation sim, long businessId, long rent, long period)
        {
            if (!TakenOver(sim) || rent <= 0) return;
            if (State(sim).Closing) { State(sim).PendingRents.Add(new KeyValuePair<long, long>(businessId, rent)); return; } // the new season's: after the old one is shut
            State(sim).Ledger.Post(sim.State.Clock.SimTime, period, "ledger.townPitchRent", "business:" + businessId, new Posting(Account.Cash, rent), new Posting(Account.PitchRents, -rent));
        }

        // ---- gifts and works (commands) ----

        /// <summary>A gift to the town (spec 021 §3.8): yours Dr 5260 Gifts to the village, Cr Cash; the town's Dr Cash, Cr 4670, one movement.</summary>
        internal static Commands.RejectReason Give(Simulation sim, long amount)
        {
            if (!IsOpen(sim)) return Commands.RejectReason.NoTreasury;
            if (amount < Def(sim).GiftMinimum) return Commands.RejectReason.BelowGiftMinimum;
            if (!sim.State.Ledger.CanAfford(amount)) return Commands.RejectReason.InsufficientFunds;
            long now = sim.State.Clock.SimTime;
            sim.State.Ledger.Post(now, sim.Period, "ledger.giftToTown", "treasury", new Posting(Account.GiftsToVillage, amount), new Posting(Account.Cash, -amount));
            State(sim).Ledger.Post(now, sim.Period, "ledger.townGift", "founder", new Posting(Account.Cash, amount), new Posting(Account.GiftsFromFounder, -amount));
            sim.Emit(new GiftGiven(now, amount));
            return Commands.RejectReason.None;
        }

        /// <summary>Whether the work can be commissioned at all now (its plot, its era, its road), apart from the money: spec 023 to 040's own rules.</summary>
        public static Commands.RejectReason CanCommission(Simulation sim, string workId)
        {
            int lane = LaneRules.OfWork(sim, workId);
            if (lane >= 0) return LaneRules.CanCommission(sim, lane);
            if (EnlargeRules.OfWork(sim, workId, out _) >= 0) return EnlargeRules.CanCommission(sim, workId);
            if (UtilityRules.OfWork(sim, workId) >= 0) return UtilityRules.CanCommission(sim, workId);
            if (HighwayRules.IsWork(sim, workId)) return HighwayRules.CanCommission(sim);
            if (SecondarySchoolRules.IsWork(sim, workId)) return SecondarySchoolRules.CanCommission(sim);
            if (StationRules.OfWork(sim, workId) >= 0) return StationRules.CanCommission(sim, StationRules.OfWork(sim, workId));
            if (FloodRules.On(sim) && workId == FloodRules.Embankment(sim).Work) return FloodRules.CanCommission(sim);
            if (SolarRules.IsWork(sim, workId)) return SolarRules.CanCommission(sim);
            if (CollegeRules.IsWork(sim, workId)) return CollegeRules.CanCommission(sim);
            if (HospitalRules.IsWork(sim, workId)) return HospitalRules.CanCommission(sim);
            return CivicRules.CanCommission(sim, workId) != Commands.RejectReason.None ? Commands.RejectReason.PlotTaken : Commands.RejectReason.None;
        }

        /// <summary>What a work costs the town at today's prices: a civic building from the Township takes materials and masons (spec 025 §3.2), the rest the content's price indexed.</summary>
        public static long WorkCost(Simulation sim, string workId)
        {
            BuildKindDef made = ConstructionRules.On(sim) && LaneRules.OfWork(sim, workId) < 0 ? ConstructionRules.Def(sim).KindOfWork(workId) : null;
            if (made != null) return ConstructionRules.Quote(sim, made.Id, BuildProject.Town, 1).Total;
            foreach (TownWorkDef w in Def(sim).Works) if (w.Id == workId) return MarketRules.Indexed(sim, w.Cost);
            return 0;
        }

        /// <summary>Capital works (spec 021 §3.7): paid from the town's cash to a supplier, kept at cost at 1600 and depreciated at each close.</summary>
        internal static Commands.RejectReason Commission(Simulation sim, string workId, long gift = 0, bool bond = false, long borrow = 0, int seasons = 0, int lots = 0, int tender = 0, int site = -1)
        {
            if (!IsOpen(sim)) return Commands.RejectReason.NoTreasury;
            TownWorkDef work = null;
            foreach (TownWorkDef w in Def(sim).Works) if (w.Id == workId) work = w;
            if (work == null) return Commands.RejectReason.UnknownWork;
            int lane = LaneRules.OfWork(sim, workId);
            Commands.RejectReason structural = site >= 0 ? Commands.RejectReason.None : CanCommission(sim, workId); // a watchman's further post has its own rules and its own place (ADR 0380)
            if (structural != Commands.RejectReason.None) return structural;
            int utility = UtilityRules.OfWork(sim, workId), enlarging = EnlargeRules.OfWork(sim, workId, out _);
            BuildKindDef made = lane < 0 && ConstructionRules.On(sim) ? ConstructionRules.Def(sim).KindOfWork(workId) : null; // from the Township a civic building takes materials and masons (spec 025 §3.2)
            BuildQuote quote = made == null ? null : ConstructionRules.Quote(sim, made.Id, BuildProject.Town, 1);
            TenderResult tendered = null;
            if (tender != 0) // spec 041 §3.8: your firm bids; the draw is made here, once, when the command applies
            {
                if (quote == null) return Commands.RejectReason.NoTender;
                Commands.RejectReason bid = TenderRules.Check(sim, TenderRules.Offer(sim, workId), tender);
                if (bid != Commands.RejectReason.None) return bid;
                tendered = TenderRules.Decide(sim, workId, quote, tender);
                quote = tendered.Quote;
            }
            int conflict = ConflictRules.WorkPoints(sim, workId); // spec 041 §3.9: read before the work stands
            long cost = quote != null ? quote.Total : MarketRules.Indexed(sim, work.Cost), now = sim.State.Clock.SimTime;
            TreasuryState s = State(sim);
            long grant = ElectionRules.GrantFor(sim, cost); // spec 041 §3.4: a supportive council's regional grant pays first, before cash and borrowing
            if (borrow != 0) // spec 040 §3.1: borrowed for this work, the rest from the town's cash
            {
                Commands.RejectReason why = TownDebtRules.Check(sim, cost, bond, borrow, seasons);
                if (why != Commands.RejectReason.None) return why;
                if (gift != 0 || borrow > cost - grant) return Commands.RejectReason.InvalidArgument;
                if (!s.Ledger.CanAfford(cost - grant - borrow)) return Commands.RejectReason.InsufficientFunds;
                if (lots != 0) // your own lots in the same tap (spec 040 §3.7): all or nothing
                {
                    if (!bond) return Commands.RejectReason.InvalidArgument;
                    why = YourBondRules.CheckBuy(sim, borrow, 0, lots, true);
                    if (why != Commands.RejectReason.None) return why;
                }
                TownDebtRules.Borrow(sim, workId, bond, borrow, seasons);
                if (lots != 0) YourBondRules.Take(sim, s.Debts[s.Debts.Count - 1], lots);
            }
            if (lots != 0 && borrow == 0) return Commands.RejectReason.InvalidArgument;
            if (gift > 0) // the one-tap top-up: no gift unless the work goes ahead
            {
                if (gift < Def(sim).GiftMinimum) return Commands.RejectReason.BelowGiftMinimum;
                if (!sim.State.Ledger.CanAfford(gift) || !s.Ledger.CanAfford(cost - grant - gift)) return Commands.RejectReason.InsufficientFunds;
                Give(sim, gift);
            }
            if (!s.Ledger.CanAfford(cost - grant)) return Commands.RejectReason.InsufficientFunds;
            if (grant > 0)
            {
                s.Ledger.Post(now, sim.Period, "ledger.townRegionalGrant", "works:" + workId, new Posting(Account.Cash, grant), new Posting(Account.RegionalGrants, -grant));
                ElectionRules.State(sim).GrantLeft -= grant;
                sim.Emit(new WorksGrantPaid(now, workId, grant));
            }
            bool won = tendered != null && tendered.Won;
            s.Ledger.Post(now, sim.Period, won ? "ledger.townWorksTender" : "ledger.townWorks", (won ? "tender:" : "works:") + workId, new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));
            s.Works.Add(new WorkRecord { WorkId = workId, Cost = cost, LifeSeasons = work.LifeSeasons, At = now });
            sim.Emit(new WorksCommissioned(now, workId, cost));
            ConflictRules.Add(sim, conflict, workId);
            if (tendered != null) TenderRules.Announce(sim, workId, tendered);
            if (lane >= 0) LaneRules.OnCommissioned(sim, lane);
            else if (quote != null) ConstructionRules.Start(sim, made.Id, BuildProject.Town, site >= 0 ? site : enlarging >= 0 ? EnlargeRules.Tile(sim, enlarging) : utility >= 0 ? UtilityRules.Def(sim, utility).Tile : CivicRules.Def(sim, CivicRules.OfWork(sim, workId)).Tile, 1, -1, quote, cost, 0);
            else if (enlarging >= 0) EnlargeRules.OnCommissioned(sim, enlarging);
            else if (utility >= 0) UtilityRules.OnBuilt(sim, workId);
            else if (HighwayRules.IsWork(sim, workId)) HighwayRules.OnCommissioned(sim, cost);
            else if (SecondarySchoolRules.IsWork(sim, workId)) SecondarySchoolRules.OnCommissioned(sim, cost, false);
            else if (StationRules.OfWork(sim, workId) >= 0) StationRules.OnCommissioned(sim, StationRules.OfWork(sim, workId), cost);
            else if (FloodRules.On(sim) && workId == FloodRules.Embankment(sim).Work) FloodRules.OnCommissioned(sim, cost);
            else if (SolarRules.IsWork(sim, workId)) SolarRules.OnCommissioned(sim, cost);
            else if (CollegeRules.IsWork(sim, workId)) CollegeRules.OnCommissioned(sim, cost);
            else if (HospitalRules.IsWork(sim, workId)) HospitalRules.OnCommissioned(sim, cost);
            else CivicRules.OnCommissioned(sim, workId, cost);
            return Commands.RejectReason.None;
        }

        // ---- what the next close will do (spec 021 §3.11) ----

        /// <summary>The next close as the sheet and the warning see it: what is due, what the town will have, and who would go unpaid.</summary>
        public sealed class CloseForecast
        {
            public long Due { get; internal set; }
            public long Cash { get; internal set; }

            /// <summary>The grants and the tax bills certain by the close (spec 021 §3.11).</summary>
            public long Income { get; internal set; }

            /// <summary>What is missing to pay it all: what is due (debts first, then the departments) less the cash and the certain income, never below 0.</summary>
            public long Short { get; internal set; }

            /// <summary>The first department, in payment order, that would go unpaid, or -1.</summary>
            public int FirstUnpaid { get; internal set; } = -1;
            public long[] Needs { get; internal set; }
            public long[] Paid { get; internal set; }
        }

        /// <summary>The grants the town will really get: none while it is rich (spec 040 G10), less what the district first takes back of its advance.</summary>
        private static long GrantsToCome(Simulation sim, long grants)
        {
            if (TownDebtRules.GrantsWait(sim)) return 0;
            PoliticsState pol = ElectionRules.State(sim);
            if (pol != null && pol.HoldNextGrant) return 0; // an inquiry holds this close's grant (spec 041 §3.9, ADR 0253)
            if (pol != null) grants += pol.HeldGrant; // and pays what it held before
            return TownDebtRules.On(sim) ? grants - Math.Min(TownDebtRules.Advance(sim), grants) : grants;
        }

        /// <summary>The two passes of the close, run on the departments' needs and budgets with the cash and income the town will have.</summary>
        public static CloseForecast Forecast(Simulation sim)
        {
            TreasuryState s = State(sim);
            var f = new CloseForecast { Needs = new long[TreasuryState.Departments], Paid = new long[TreasuryState.Departments] };
            GrantsNow(sim, out long untied, out long tied, out _);
            f.Cash = s.Cash;
            f.Income = GrantsToCome(sim, untied + tied) + TaxRules.Certain(sim) + BillRules.Expected(sim).Total; // spec 021 §3.11: the grants, the tax bills and the families' bills certain by the close
            long debts = TownDebtRules.On(sim) ? TownDebtRules.DebtCost(sim) : 0; // paid before the departments (spec 040 §3.4)
            f.Due += debts;
            long remaining = Math.Max(0, f.Cash + f.Income - debts);
            for (int d = 0; d < f.Needs.Length; d++) { f.Needs[d] = Needs(sim, d); f.Due += f.Needs[d]; }
            for (int pass = 1; pass <= 2; pass++)
                for (int d = 0; d < f.Needs.Length; d++)
                {
                    long room = pass == 1 ? Math.Min(f.Needs[d], s.Budget[d]) : f.Needs[d] - f.Paid[d];
                    long pay = Math.Min(Math.Max(0, room), remaining);
                    f.Paid[d] += pay;
                    remaining -= pay;
                }
            for (int d = 0; d < f.Needs.Length; d++)
            {
                if (f.FirstUnpaid < 0 && f.Paid[d] < f.Needs[d]) f.FirstUnpaid = d;
            }
            f.Short = Math.Max(0, f.Due - f.Cash - f.Income);
            return f;
        }

        /// <summary>What a season brings the town, by source: the rows of the treasury's <em>Money in</em>, which add up to <see cref="Total"/> (Phase 3 Editor check, A1).</summary>
        public sealed class SeasonIncome
        {
            /// <summary>The district's grants as the close will pay them: nothing while they wait or an inquiry holds them.</summary>
            public long Untied { get; internal set; }
            public long Tied { get; internal set; }

            /// <summary>A grant an inquiry held before, paid now; and what the district first takes back of its advance (a cost).</summary>
            public long Held { get; internal set; }
            public long AdvanceTaken { get; internal set; }
            public long HouseYou { get; internal set; }
            public long HouseVillage { get; internal set; }

            /// <summary>The builders' house tax (ADR 0388).</summary>
            public long HouseBuilders { get; internal set; }
            public long BusinessYou { get; internal set; }
            public long BusinessShops { get; internal set; }
            public long MarketYou { get; internal set; }
            public long MarketShops { get; internal set; }
            public long Highway { get; internal set; }

            /// <summary>The pitch rents already paid this season: they are in the town's cash.</summary>
            public long Rents { get; internal set; }
            public long Waste { get; internal set; }

            /// <summary>The solar park's spare power (spec 049 §3.4), and your businesses' evening light (§3.10).</summary>
            public long Solar { get; internal set; }
            public long Light { get; internal set; }

            /// <summary>The families' electricity and water bills (spec 045).</summary>
            public BillRules.Bills Bills { get; internal set; }
            public long House { get { return HouseYou + HouseVillage + HouseBuilders; } }
            public long Business { get { return BusinessYou + BusinessShops; } }
            public long Market { get { return MarketYou + MarketShops; } }
            public long Total { get { return Untied + Tied + Held - AdvanceTaken + House + Business + Market + Highway + Rents + Waste + Solar + Light + Bills.Total; } }
        }

        /// <summary>
        /// What a season is expected to bring in (not the warning, which uses only what is certain): the grants, the pitch rents already paid this season, the market
        /// fees and the taxes at the rates that will bill it (your businesses' on last season's profit).
        /// </summary>
        public static SeasonIncome Income(Simulation sim, Fixed? houseRate = null, Fixed? businessRate = null, Fixed? marketRate = null)
        {
            TreasuryState s = State(sim);
            var r = new SeasonIncome();
            GrantsNow(sim, out long untied, out long tied, out _);
            PoliticsState pol = ElectionRules.State(sim);
            if (!TownDebtRules.GrantsWait(sim) && !(pol != null && pol.HoldNextGrant)) // spec 040 G10, spec 041 §3.9
            {
                r.Untied = untied;
                r.Tied = tied;
                r.Held = pol?.HeldGrant ?? 0;
                if (TownDebtRules.On(sim)) r.AdvanceTaken = Math.Min(TownDebtRules.Advance(sim), untied + tied + r.Held);
            }
            r.Rents = -s.Ledger.Balance(Account.PitchRents);
            long taxes = TaxRules.Expected(sim, houseRate ?? s.HouseRate, businessRate ?? s.BusinessRate, out _, out long shops, out long houseYou, out long bizYou);
            r.HouseYou = houseYou;
            r.BusinessYou = bizYou;
            r.BusinessShops = shops;
            r.HouseBuilders = TaxRules.BuildersPay(sim, houseRate ?? s.HouseRate);
            r.HouseVillage = taxes - houseYou - bizYou - shops - r.HouseBuilders;
            TaxRules.ExpectedFees(sim, marketRate ?? s.MarketRate, out long feeYours, out long feeShops);
            r.MarketYou = feeYours;
            r.MarketShops = feeShops;
            r.Highway = HighwayRules.IsBuilt(sim) ? HighwayRules.Fee(sim) : 0;
            r.Waste = UtilityRules.SortedWaste(sim);
            r.Solar = SolarRules.On(sim) ? SolarRules.SpareAhead(sim) : 0;
            r.Light = Business.LightRules.Expected(sim);
            r.Bills = BillRules.Expected(sim);
            return r;
        }

        /// <summary><see cref="Income"/>'s total.</summary>
        public static long ExpectedIncome(Simulation sim, Fixed? houseRate = null, Fixed? businessRate = null, Fixed? marketRate = null)
        {
            return Income(sim, houseRate, businessRate, marketRate).Total;
        }

        /// <summary>
        /// The budget guard of every work's card: by how much a season's income would fall short of the departments' needs with <paramref name="added"/> more a season (0: it
        /// is covered). A grant the district holds back only because the town is rich counts: it pays again once the town has spent (Sprint 51, A11); so does one an inquiry holds for a single close.
        /// </summary>
        public static long ShortBy(Simulation sim, long added)
        {
            long needs = 0;
            for (int d = 0; d < TreasuryState.Departments; d++) needs += Needs(sim, d);
            long income = Income(sim, TaxRules.Next(sim, TaxKind.House), TaxRules.Next(sim, TaxKind.Business), TaxRules.Next(sim, TaxKind.Market)).Total; // at the rates that will bill the seasons it runs in
            PoliticsState pol = ElectionRules.State(sim);
            if (TownDebtRules.GrantsWait(sim) || (pol != null && pol.HoldNextGrant)) { GrantsNow(sim, out long untied, out long tied, out _); income += untied + tied; }
            return Math.Max(0, needs + added - income);
        }

        // ---- the close (spec 021 §3.10) ----

        /// <summary>The season's close begins (the founder's books run first): pitch rents paid now are for the new season.</summary>
        internal static void BeginClose(Simulation sim)
        {
            if (IsOpen(sim)) State(sim).Closing = true;
        }

        /// <summary>Money in a season as the close will have it: the grants (spec 021 §3.3), for the sheet and the warning.</summary>
        public static long GrantsNow(Simulation sim, out long untied, out long tied, out long tiedWithheld)
        {
            TreasuryDef d = Def(sim);
            int residents = Residents(sim);
            Fixed bonus = TownLifeRules.GrantFactor(sim); // spec 026 §3.4: a good name adds up to 10%, never lowers
            untied = MarketRules.Indexed(sim, Finance.Money.MulRate(d.GrantUntied * residents, bonus));
            long fullTied = MarketRules.Indexed(sim, Finance.Money.MulRate(d.GrantTied * residents, bonus));
            tied = ClinicStaffed(sim) ? fullTied : 0;
            tiedWithheld = fullTied - tied;
            return untied + tied;
        }

        /// <summary>The season's close (spec 021 §3.10, system Treasury): income, depreciation, the two passes, conditions, the report.</summary>
        internal static void Close(Simulation sim)
        {
            if (!IsOpen(sim)) return;
            TreasuryDef d = Def(sim);
            TreasuryState s = State(sim);
            long now = sim.State.Clock.SimTime, closing = sim.Period - 1;
            Ledger ledger = s.Ledger;
            long opening = s.SeasonOpeningCash;
            ElectionRules.RecordClose(sim); // spec 041 §3.1: the rates this close bills at and Jobs in town, for the report card
            TaxRules.RollRates(sim); // the bills were made at the rate in force; a rate set for the next season takes effect now (spec 022 §3.4)

            // 1. Income: the grants (rents and taxes were posted as they were paid; gifts when given). From the Town they wait while it is rich (spec 040 G10).
            bool wait = TownDebtRules.GrantsWait(sim);
            GrantsNow(sim, out long untied, out long tied, out long withheld);
            long paused = wait ? untied + tied : 0;
            if (wait) { untied = 0; tied = 0; sim.Emit(new GrantWaited(now, paused)); }
            PoliticsState pol = ElectionRules.State(sim);
            if (pol != null) // spec 041 §3.9, ADR 0253: an inquiry holds this close's grant and pays it at the close after; a rich town's grant already waits (nothing to hold)
            {
                if (pol.HoldNextGrant)
                {
                    pol.HoldNextGrant = false;
                    long hold = untied + tied;
                    if (hold > 0) { pol.HeldGrant += hold; untied = 0; tied = 0; sim.Emit(new GrantHeld(now, hold)); }
                }
                else if (pol.HeldGrant > 0 && !wait) { untied += pol.HeldGrant; pol.HeldGrant = 0; }
            }
            if (untied > 0) ledger.Post(now, closing, "ledger.townGrantUntied", "district", new Posting(Account.Cash, untied), new Posting(Account.GrantUntied, -untied));
            if (tied > 0) ledger.Post(now, closing, "ledger.townGrantTied", "district", new Posting(Account.Cash, tied), new Posting(Account.GrantTied, -tied));
            sim.Emit(new GrantPaid(now, untied, tied, withheld));
            HighwayRules.AtClose(sim, closing); // the junction's terminal fees (spec 040 §3.5)
            UtilityRules.AtClose(sim, closing); // sorted waste (spec 042 §3.5)
            SolarRules.AtClose(sim, closing); // the solar park's spare power (spec 049 §3.4)
            if (TownDebtRules.On(sim)) TownDebtRules.RepayAdvance(sim, closing, untied + tied);

            // 2. Depreciation of the works.
            foreach (WorkRecord w in s.Works)
            {
                if (w.SeasonsDepreciated >= w.LifeSeasons) continue;
                long amount = w.SeasonsDepreciated + 1 == w.LifeSeasons ? w.Cost - w.Depreciated : w.Cost / w.LifeSeasons;
                w.SeasonsDepreciated++;
                if (amount == 0) continue;
                w.Depreciated += amount;
                ledger.Post(now, closing, "ledger.townDepreciation", "works:" + w.WorkId, new Posting(Account.Depreciation, amount), new Posting(Account.AccumulatedDepreciation, -amount));
            }

            // 3. The town's debts, before the departments (spec 040 §3.4).
            long debtService = TownDebtRules.On(sim) ? TownDebtRules.PayDebts(sim, closing) : 0;

            // 4. Spending: a new line joins its department's budget at its needs, then the two passes.
            var newLine = new bool[TreasuryState.Departments];
            for (int i = 0; i < d.Lines.Count; i++)
                if (!s.Seen(d.Lines[i].Id) && LineActive(sim, d.Lines[i])) { s.SetSeen(d.Lines[i].Id, true); AddToBudget(sim, d.Lines[i]); newLine[d.Lines[i].Department] = true; }
            int n = d.Lines.Count;
            var amounts = new long[n];
            var paid = new long[n];
            var needs = new long[TreasuryState.Departments];
            for (int i = 0; i < n; i++)
            {
                if (!LineActive(sim, d.Lines[i])) continue;
                amounts[i] = LineAmount(sim, d.Lines[i]);
                needs[d.Lines[i].Department] += amounts[i];
            }
            var paid2 = new long[TreasuryState.Departments];
            for (int pass = 1; pass <= 2; pass++)
                for (int dept = 0; dept < TreasuryState.Departments; dept++)
                {
                    long room = pass == 1 ? Math.Min(needs[dept], s.Budget[dept]) : long.MaxValue;
                    IEnumerable<int> order = InPayOrder(d, dept);
                    if (dept == RoadsDepartment) order = RoadWayRules.InPayOrder(sim, d, order); // a renewal overdue longest is paid first (spec 039 §3.2)
                    foreach (int i in order)
                    {
                        if (room <= 0 || ledger.Cash <= 0) break;
                        long want = amounts[i] - paid[i];
                        long pay = Math.Min(Math.Min(want, room), ledger.Cash);
                        if (pay <= 0 || (d.Lines[i].Policy >= 0 && pay < want)) continue; // a policy is paid in full or not at all (spec 022 §3.6)
                        ledger.Post(now, closing, "ledger.townLine", "line:" + d.Lines[i].Id + (pass == 2 ? ":2" : ""), new Posting(d.Departments[dept].Account, pay), new Posting(Account.Cash, -pay));
                        paid[i] += pay;
                        if (pass == 2) paid2[dept] += pay;
                        if (pass == 1) room -= pay;
                    }
                }

            CivicRules.NotePaid(sim, amounts, paid); // spec 023 §3.7: the wages reach the old village; an unpaid post falls vacant
            UtilityRules.NotePaid(sim, paid); // spec 025 §3.1: the collector's wage
            TrafficPoliceRules.NotePaid(sim, amounts, paid); // ADR 0381: unpaid, they go back to the station before the roads are read
            TrafficRules.AtClose(sim); // spec 053 §3.5: how full each road was, a step at most
            RoadWayRules.AtClose(sim, amounts, paid); // spec 039 §3.2: a road whose upkeep or renewal went unpaid wears a step; a paid renewal resurfaces it

            RepairRules.AtClose(sim, closing); // spec 046 §3.3: the big repairs, from what the departments left

            // The policies move on: paid ones start or go on, unpaid ones pause, repealed ones end (spec 022 §3.6); an ended one leaves its budget.
            var fullyPaid = new bool[PolicyState.Count];
            for (int i = 0; i < n; i++) if (d.Lines[i].Policy >= 0) fullyPaid[d.Lines[i].Policy] = LineActive(sim, d.Lines[i]) && paid[i] >= amounts[i];
            ElectionRules.EndExcessPolicies(sim); // spec 041 §3.4: a council that allows fewer policies ends the newest, a season after the count
            PolicyRules.AtClose(sim, fullyPaid);
            for (int i = 0; i < n; i++)
                if ((d.Lines[i].Policy >= 0 || d.Lines[i].Utility >= 0 || d.Lines[i].RoadId != null) && s.Seen(d.Lines[i].Id) && !LineActive(sim, d.Lines[i]))
                {
                    s.SetSeen(d.Lines[i].Id, false);
                    int dp = d.Lines[i].Department;
                    long gone = LineAmount(sim, d.Lines[i]);
                    s.Budget[dp] = Math.Max(0, s.Budget[dp] - gone);
                    s.BudgetNeeds[dp] = Math.Max(0, s.BudgetNeeds[dp] - gone);
                }

            // 5. The conditions move halfway toward each department's funding; the report records the row.
            var rows = new List<DepartmentRow>();
            for (int dept = 0; dept < TreasuryState.Departments; dept++)
            {
                long deptPaid = 0;
                for (int i = 0; i < n; i++) if (d.Lines[i].Department == dept) deptPaid += paid[i];
                var row = new DepartmentRow { Budget = s.Budget[dept], Needs = needs[dept], Paid = deptPaid, PaidInPass2 = paid2[dept] };
                row.Sentence = (int)Sentence(row, s.BudgetNeeds[dept], newLine[dept]);
                Fixed from = s.Condition[dept];
                Fixed to = from + (row.Funding - from) * d.ConditionStep;
                if (to > Fixed.One) to = Fixed.One;
                if (dept == HealthDept && to > UtilityRules.HealthCap(sim)) to = UtilityRules.HealthCap(sim); // no drains in a big town (spec 025 §3.1)
                if (to < Fixed.Zero) to = Fixed.Zero;
                s.Condition[dept] = to;
                row.Condition = to;
                s.Unpaid[dept] = row.Unpaid > 0 ? s.Unpaid[dept] + 1 : 0;
                s.OverBudget[dept] = needs[dept] > s.Budget[dept] ? s.OverBudget[dept] + 1 : 0;
                rows.Add(row);
                if (needs[dept] > 0) sim.Emit(new DepartmentPaid(now, dept, deptPaid, needs[dept], paid2[dept] > 0));
                if (row.Unpaid > 0) sim.Emit(new DepartmentUnpaid(now, dept, row.Unpaid));
                if (to != from) sim.Emit(new ConditionChanged(now, dept, from, to));
            }

            // 6. The report, then income and expenses to the Fund balance, checked.
            var balances = new List<KeyValuePair<Account, long>>();
            foreach (Account a in Accounts.All)
                if (ledger.Balance(a) != 0) balances.Add(new KeyValuePair<Account, long>(a, ledger.Balance(a)));
            long inflows = 0, outflows = 0;
            foreach (JournalEntry e in ledger.Entries)
            {
                if (e.Period != closing) continue;
                foreach (Posting p in e.Postings)
                {
                    if (p.Account != Account.Cash) continue;
                    if (p.Amount > 0) inflows += p.Amount; else outflows -= p.Amount;
                }
            }
            var report = new TreasuryReport { Period = closing, Balances = balances.AsReadOnly(), Opening = opening, Inflows = inflows, Outflows = outflows, TiedWithheld = withheld, Rows = rows.AsReadOnly(), PausedGrant = paused, DebtService = debtService };
            FinanceSystem.CloseToRetainedEarnings(ledger, now, closing);
            string failure = ledger.Reconcile();
            if (failure != null)
            {
                if (sim.Config.Options.StrictChecks) throw new InvalidOperationException("The town's books failed to reconcile: " + failure);
                sim.Emit(new LedgerReconciliationFailed(now, "treasury: " + failure));
            }
            s.Reports.Add(report);
            if (s.Reports.Count > d.RetainSeasons) s.Reports.RemoveAt(0);
            if (TownDebtRules.On(sim)) TownDebtRules.ReadAtClose(sim); // the rating, on the season just shut (spec 040 §3.3)
            OpenWindows(sim);
            s.Closing = false;
            s.SeasonOpeningCash = ledger.Cash; // the new season opens with what the old one left; its pitch rents are its first income
            foreach (KeyValuePair<long, long> r in s.PendingRents) // the new season's pitch rents, now that the old season is shut
                ledger.Post(now, sim.Period, "ledger.townPitchRent", "business:" + r.Key, new Posting(Account.Cash, r.Value), new Posting(Account.PitchRents, -r.Value));
            s.PendingRents.Clear();
            ledger.DropEntriesBefore(closing - d.RetainSeasons + 1);
            TownGateRules.AtClose(sim); // spec 036 §3.10: the Town's gate, on the season just shut
        }

        /// <summary>
        /// The one sentence that explains a department's variance (spec 021 §3.6), first that holds: a line joined this season, cash ran out, its needs
        /// passed its budget (the budget was set below its needs, else prices rose since), money was left over.
        /// </summary>
        public static VarianceSentence Sentence(DepartmentRow row, long needsWhenSet, bool newLine)
        {
            if (newLine) return VarianceSentence.NewLine;
            if (row.Unpaid > 0) return VarianceSentence.CashRanOut;
            if (row.Needs > row.Budget) return needsWhenSet > row.Budget ? VarianceSentence.BudgetBelowNeeds : VarianceSentence.PricesRose;
            if (row.Budget > row.Paid) return VarianceSentence.Unspent;
            return VarianceSentence.None;
        }

        /// <summary>
        /// Hourly, from 00:00 of a season's last day (spec 021 §3.11): once the close would leave a department unpaid, one warning; a change in
        /// the shortfall later that day warns again.
        /// </summary>
        internal static void Hourly(Simulation sim)
        {
            if (!IsOpen(sim)) return;
            RoadWayRules.Mend(sim); // the main road's clock starts when the link road is built, the estate road comes paved with the Town (spec 039 §3.1)
            TreasuryState s = State(sim);
            long season = sim.Clock.SecondsPerSeason;
            if (season - sim.State.Clock.SimTime % season > Definitions.ClockDef.SecondsPerDay) return;
            CloseForecast f = Forecast(sim);
            if (f.Short <= 0) { s.ShortWarnedAmount = 0; return; }
            if (s.ShortWarnedPeriod == sim.Period && s.ShortWarnedAmount == f.Short) return;
            s.ShortWarnedPeriod = sim.Period;
            s.ShortWarnedAmount = f.Short;
            sim.Emit(new TreasuryShortAhead(sim.State.Clock.SimTime, f.Short, f.FirstUnpaid));
        }

        /// <summary>A department's lines in payment order: wages before upkeep, each in content order (spec 021 §3.4).</summary>
        private static IEnumerable<int> InPayOrder(TreasuryDef d, int dept)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < d.Lines.Count; i++)
                    if (d.Lines[i].Department == dept && d.Lines[i].Wage == (pass == 0)) yield return i;
        }
    }

    /// <summary>The treasury's place in the processing order (spec 021 §3.10): after the civic systems, before events.</summary>
    internal sealed class TreasurySystem : ISimSystem
    {
        public SystemOrder Order { get { return SystemOrder.Treasury; } }

        public void OnPass(Simulation sim, ItemClass pass)
        {
            if (pass == ItemClass.Hourly) { GrowthRules.Hourly(sim); TreasuryRules.Hourly(sim); RepairRules.Hourly(sim); EnlargeRules.Hourly(sim); ConstructionRules.Hourly(sim); ElectionRules.Hourly(sim); PetitionRules.Hourly(sim); ConflictRules.Hourly(sim); TownGateRules.Hourly(sim); CityGateRules.Hourly(sim); }
            if (pass != ItemClass.Seasonal) return;
            TreasuryRules.Close(sim);
            ClinicRules.Close(sim); // spec 023 §3.10: after the treasury's close, the doctor's leaving and return
            CohortRules.AtClose(sim); // the old village's happiness and leaving
            RiverRules.AtClose(sim); // spec 042 §3.6: the river moves before the town is read
            TownLifeRules.AtClose(sim); // spec 026: the town read once (reputation, crime, inequality)
            TitleRules.AtClose(sim); // spec 053 §3.4: the City's title, on the scores just read
            ConflictRules.AtClose(sim); // spec 041 §3.9: a roll is owed at your first live moment
            ElectionRules.AtClose(sim); // spec 041 §3.3: the poll, once approval is read; the share is fixed, the count waits to be seen
            RivalRules.AtClose(sim); // spec 041 §3.5: the rival chair's close, or the motion taking the chair back
        }
    }
}
