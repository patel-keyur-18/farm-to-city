using System;
using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Town
{
    /// <summary>
    /// Elections (spec 041 §3.1–§3.4, US-164): from the Town a poll falls at the first close a season after it forms, then every 20 seasons. The share is approval plus a report card
    /// on the closes since the Town (up to 4) plus a swing; it is fixed at the close and takes effect when you see the count. Poll day is the season's last day: the code of
    /// conduct holds from its 00:00, and everyone who works takes the morning to vote (owner, G20).
    /// </summary>
    public static class ElectionRules
    {
        public static ElectionDef Def(Simulation sim) { return sim.Config.Game?.Elections; }

        public static PoliticsState State(Simulation sim) { return sim.State.Township?.Politics; }

        /// <summary>Elections run from the Town, once the treasury is open and the content has them.</summary>
        public static bool On(Simulation sim)
        {
            return Def(sim) != null && State(sim) != null && TownshipRules.TownReached(sim) && TreasuryRules.IsOpen(sim);
        }

        /// <summary>Who holds the chair: −1 you, else the rival's style (an index of the content's rivals).</summary>
        public static int Holder(Simulation sim) { return On(sim) ? State(sim).Rival : -1; }

        /// <summary>A rival holds the chair: you play in opposition (spec 041 §3.6).</summary>
        public static bool InOpposition(Simulation sim) { return Holder(sim) >= 0; }

        /// <summary>The council's mood: neutral until the first count is seen.</summary>
        public static CouncilMood Mood(Simulation sim) { return State(sim)?.Mood ?? CouncilMood.Neutral; }

        /// <summary>The policies the council allows at once: by its mood from the Town, the content's number before.</summary>
        public static int Slots(Simulation sim)
        {
            ElectionDef d = Def(sim);
            return d != null && On(sim) ? d.Slots[(int)Mood(sim)] : PolicyRules.Def(sim).MaxActive;
        }

        // ---- poll day and the code of conduct ----

        /// <summary>The next poll's close (sim time), or 0 before it is set.</summary>
        public static long NextPoll(Simulation sim) { return On(sim) ? State(sim).NextPoll : 0; }

        /// <summary>The code of conduct holds: from 00:00 of poll day (the season's last day) until the close (spec 041 §3.3).</summary>
        public static bool Conduct(Simulation sim)
        {
            if (!On(sim)) return false;
            long next = State(sim).NextPoll, now = sim.State.Clock.SimTime;
            return next > 0 && now >= next - Definitions.ClockDef.SecondsPerDay && now < next;
        }

        /// <summary>The voting morning: poll day's first 13 hours, to the pass that works the hour before 13:00 (G20).</summary>
        public static bool Voting(Simulation sim)
        {
            return Conduct(sim) && sim.State.Clock.SimTime % Definitions.ClockDef.SecondsPerDay <= Def(sim).VoteUntilHour * 3600L;
        }

        /// <summary>Whether the day with this index (a day count) is, or was, poll day.</summary>
        public static bool IsPollDay(Simulation sim, long day)
        {
            if (!On(sim)) return false;
            PoliticsState s = State(sim);
            return day == s.LastPollDay || (s.NextPoll > 0 && day == s.NextPoll / Definitions.ClockDef.SecondsPerDay - 1);
        }

        /// <summary>A business that is not a stall doesn't work in the hour that began at <paramref name="hourStart"/> because it fell in poll day's voting morning.</summary>
        public static bool ClosedForVote(Simulation sim, BusinessTypeDef type, long hourStart)
        {
            if (type.Kind != ShopKind.None || !IsPollDay(sim, hourStart / Definitions.ClockDef.SecondsPerDay)) return false;
            return hourStart % Definitions.ClockDef.SecondsPerDay < Def(sim).VoteUntilHour * 3600L;
        }

        /// <summary>The seconds of [from, to) that fall on poll day: your own day labour earns half of them (the morning went to the vote, G20).</summary>
        public static long PollDaySeconds(Simulation sim, long from, long to)
        {
            if (!On(sim) || to <= from) return 0;
            long day = Definitions.ClockDef.SecondsPerDay, n = 0;
            for (long d = from / day; d <= (to - 1) / day; d++)
                if (IsPollDay(sim, d)) n += Math.Min(to, (d + 1) * day) - Math.Max(from, d * day);
            return n;
        }

        /// <summary>The refusal under the code of conduct, or None: new works, policies, tax changes and a town-paid festival wait for the close.</summary>
        internal static RejectReason Guard(Simulation sim, Command command)
        {
            if (InOpposition(sim) && IsChairCommand(command)) return RejectReason.NotTheChair; // the chair's powers are the rival's (spec 041 §3.6, ADR 0251 G25)
            if (!Conduct(sim)) return RejectReason.None;
            if (command is PayPlanShare || command is CommissionWorks || command is BuildWatchPost || command is PaveRoad || command is WidenRoad || command is RepairRoad || command is EnactPolicy || command is RepealPolicy || command is SetTaxRate || command is UndoTaxRate) return RejectReason.CodeOfConduct;
            if (command is ScheduleFestival f && f.Payer == 0) return RejectReason.CodeOfConduct;
            return RejectReason.None;
        }

        /// <summary>The budget, taxes, policies, commissioning and borrowing, roads from the treasury, the town plan, public posts, a treasury-paid festival and answering a petition.</summary>
        private static bool IsChairCommand(Command c)
        {
            return c is SetBudget || c is AcceptBudget || c is PutRevision || c is SetTaxRate || c is UndoTaxRate || c is EnactPolicy || c is RepealPolicy || c is CommissionWorks || c is PaveRoad || c is WidenRoad || c is RepairRoad || (c is RepairBuilding r && !r.Gift)
                || c is WidenTownPlan || c is NarrowTownPlan || c is PostCivicJob || c is DismissStaff || c is BuildWatchPost || c is TakeDownWatchPost || c is PostTrafficPolice || c is StopTrafficPolice || c is AnswerPetition || (c is ScheduleFestival f && f.Payer == 0);
        }

        // ---- the clock: the Town's date, the conduct's first hour ----

        /// <summary>Hourly: sets the date of the first poll once the Town stands, and says when the code of conduct begins.</summary>
        internal static void Hourly(Simulation sim)
        {
            if (!On(sim)) return;
            PoliticsState s = State(sim);
            ElectionDef d = Def(sim);
            long now = sim.State.Clock.SimTime, season = sim.Clock.SecondsPerSeason;
            if (s.TownFormedAt < 0) s.TownFormedAt = now;
            if (s.NextPoll == 0)
            {
                long target = s.TownFormedAt + d.FirstAfterSeasons * season;
                s.NextPoll = (target + season - 1) / season * season;
            }
            if (Conduct(sim) && !s.ConductAnnounced)
            {
                s.ConductAnnounced = true;
                sim.Emit(new ConductStarted(now, s.NextPoll));
            }
        }

        // ---- the report card ----

        /// <summary>Records the close about to be made: the rates it bills at and <em>Jobs in town</em> (called first in the close, before a rate set for the next season rolls in).</summary>
        internal static void RecordClose(Simulation sim)
        {
            if (!On(sim)) return;
            PoliticsState s = State(sim);
            if (s.TownFormedAt < 0) return;
            s.History.Add(Point(sim, sim.Period - 1));
            while (s.History.Count > Def(sim).History) s.History.RemoveAt(0);
        }

        private static ClosePoint Point(Simulation sim, long period)
        {
            return new ClosePoint { Period = period, House = TaxRules.Rate(sim, TaxKind.House), Business = TaxRules.Rate(sim, TaxKind.Business), Market = TaxRules.Rate(sim, TaxKind.Market), JobsPercent = Jobs(sim) };
        }

        /// <summary><em>Jobs in town</em> in whole per cent, or −1 while nobody is of working age (nothing to read, so no points).</summary>
        private static int Jobs(Simulation sim)
        {
            JobsCount c = JobsInTownRules.Count(sim);
            return c.Force > 0 ? c.Percent : -1;
        }

        /// <summary>
        /// The report card as it stands, before the swing: approval and each line in points over the closes since the Town (up to 4); with none yet, today stands for one close.
        /// </summary>
        public static PollRecord Card(Simulation sim)
        {
            ElectionDef d = Def(sim);
            PoliticsState s = State(sim);
            var points = new List<ClosePoint>(s.History);
            if (points.Count == 0) points.Add(Point(sim, sim.Period));
            int n = points.Count;
            long jobs = 0;
            int jobsN = 0;
            Fixed house = Fixed.Zero, business = Fixed.Zero, market = Fixed.Zero;
            foreach (ClosePoint p in points) { if (p.JobsPercent >= 0) { jobs += p.JobsPercent; jobsN++; } house += p.House; business += p.Business; market += p.Market; }
            TaxDef tax = TaxRules.Def(sim);
            var r = new PollRecord { Closes = n, JobsPercent = jobsN == 0 ? -1 : (int)(jobs / jobsN), HouseAverage = house.MulRatio(1, n), BusinessAverage = business.MulRatio(1, n), MarketAverage = market.MulRatio(1, n) };
            TownLifeState life = TownLifeRules.State(sim);
            r.Approval = life == null ? 50 : TownLifeRules.Known(sim) ? (int)life.Approval.RoundToLong() : TownLifeRules.Def(sim).ApprovalStart; // before the first reading it stands at its start
            r.Jobs = r.JobsPercent < 0 ? 0 : r.JobsPercent >= d.JobsGood ? d.JobsPoints : r.JobsPercent < d.JobsBad ? -d.JobsPoints : 0;
            r.House = house > tax.HouseRate.MulRatio(n, 1) ? -d.TaxPoints : 0;
            r.Business = business > tax.BusinessRate.MulRatio(n, 1) ? -d.TaxPoints : 0;
            r.Fee = market > tax.MarketRate.MulRatio(n, 1) ? -d.TaxPoints : 0;
            bool feeAtAny = false;
            foreach (ClosePoint p in points) if (p.Market > Fixed.Zero) feeAtAny = true;
            r.Bonus = house < tax.HouseRate.MulRatio(n, 1) && business < tax.BusinessRate.MulRatio(n, 1) && !feeAtAny ? d.TaxBonusPoints : 0;
            int unpaidCloses = 0, seen = 0;
            List<TreasuryReport> reports = TreasuryRules.State(sim).Reports;
            for (int i = Math.Max(0, reports.Count - n); i < reports.Count; i++)
            {
                seen++;
                bool unpaid = false;
                foreach (DepartmentRow row in reports[i].Rows) if (row.Unpaid > 0) unpaid = true;
                if (unpaid) unpaidCloses++;
            }
            r.Depts = unpaidCloses >= d.DeptsBadCloses ? -d.DeptsPoints : unpaidCloses == 0 && seen > 0 ? d.DeptsPoints : 0;
            r.Scandals = -d.ScandalPoints * s.TermScandals; // each scandal this term costs the card (spec 041 §3.9)
            return r;
        }

        /// <summary>The share a card and a swing make: clamped to 0–100.</summary>
        public static int ShareOf(PollRecord card, int swing) { return Math.Max(0, Math.Min(100, card.Before + swing)); }

        /// <summary>The result of a share (spec 041 §3.2).</summary>
        public static PollResult Band(ElectionDef d, int share)
        {
            return share < d.WinAt ? PollResult.Lost : share < d.NeutralAt ? PollResult.Hostile : share < d.SupportiveAt ? PollResult.Neutral : PollResult.Supportive;
        }

        /// <summary>The share if the election were today, without the swing.</summary>
        public static int ShareToday(Simulation sim)
        {
            int own = ShareOf(Card(sim), 0);
            return InOpposition(sim) ? Math.Max(0, Math.Min(100, 100 - own + EmployerPoints(sim))) : own; // in opposition the town judges the rival (spec 041 §3.7)
        }

        /// <summary>What your name as an employer adds to a way-back share: half the reputation above 50.</summary>
        public static int EmployerPoints(Simulation sim) { return Math.Max(0, RivalRules.Reputation(sim) - 50) / Def(sim).ReturnReputationDivisor; }

        /// <summary>The swing drawn for poll number <paramref name="poll"/>: a pure function of the seed and the poll, so a reload draws the same.</summary>
        public static int Swing(Simulation sim, int poll)
        {
            int w = Def(sim).Swing;
            return (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Polls, (ulong)poll, 1), (ulong)(2 * w + 1)) - w;
        }

        // ---- the poll at the close ----

        /// <summary>The poll, held after the close (system Treasury): the share is fixed and waits to be seen. Nothing is applied until it is.</summary>
        internal static void AtClose(Simulation sim)
        {
            if (!On(sim)) return;
            PoliticsState s = State(sim);
            long now = sim.State.Clock.SimTime;
            ElectionDef d = Def(sim);
            if (s.Rival >= 0) // the rival's share at each close, for the motion (spec 041 §3.7)
            {
                s.Shares.Add(ShareOf(Card(sim), 0));
                while (s.Shares.Count > d.MotionCloses) s.Shares.RemoveAt(0);
            }
            if (s.NextPoll == 0 || now < s.NextPoll) return;
            if (s.Pending != null) See(sim); // a count nobody opened is applied at the next poll at the latest: ignoring the bell never dodges a loss (review B1)
            PollRecord r = Card(sim);
            r.Close = s.NextPoll;
            r.Swing = Swing(sim, s.Polls);
            r.Chair = s.Rival;
            if (s.Rival < 0) r.Share = ShareOf(r, r.Swing);
            else // the town judges the rival: 100 − their share + half your employer reputation above 50 + the swing
            {
                r.RivalShare = ShareOf(r, 0);
                r.Reputation = EmployerPoints(sim);
                r.Share = Math.Max(0, Math.Min(100, 100 - r.RivalShare + r.Reputation + r.Swing));
            }
            r.Result = Band(d, r.Share);
            r.Rival = r.Result == PollResult.Lost ? RivalRules.Choose(sim, r) : -1;
            s.Pending = r;
            s.TermScandals = 0; // a new term
            s.GrantLeft = 0; // a grant lapses at the next poll
            s.LastPollDay = s.NextPoll / Definitions.ClockDef.SecondsPerDay - 1;
            s.Polls++;
            s.NextPoll += d.EverySeasons * sim.Clock.SecondsPerSeason;
            s.ConductAnnounced = false;
            sim.Emit(new VoteCounted(now, r.Share, (int)r.Result, s.Polls));
        }

        /// <summary>Sees the count: the result takes effect (spec 041 §3.3).</summary>
        internal static RejectReason See(Simulation sim)
        {
            if (!On(sim)) return RejectReason.NoTreasury;
            PoliticsState s = State(sim);
            if (s.Pending == null) return RejectReason.NoCount;
            PollRecord r = s.Pending;
            s.Pending = null;
            s.Last = r;
            if (r.Result == PollResult.Lost) // you lose the chair, or a rival keeps it (maybe a different one: chosen again from their own weakest line)
            {
                if (r.Rival != s.Rival) SetChair(sim, r.Rival, r.Share);
            }
            else
            {
                if (s.Rival >= 0) SetChair(sim, -1, r.Share); // the way back: the chair is yours again, with the mood of your share
                s.Mood = r.Result == PollResult.Hostile ? CouncilMood.Hostile : r.Result == PollResult.Neutral ? CouncilMood.Neutral : CouncilMood.Supportive;
                s.GrantLeft = s.Mood == CouncilMood.Supportive ? MarketRules.Indexed(sim, Def(sim).Grant) : 0;
                TaxRules.Cap(sim, s.Mood);
            }
            sim.Emit(new MoodSet(sim.State.Clock.SimTime, (int)s.Mood, (int)r.Result, r.Share));
            return RejectReason.None;
        }

        /// <summary>
        /// The chair changes hands (spec 041 §3.5, §3.7): to a rival's style, or back to you with −1. Approval resets to its start, the mood is neutral, the regional grant lapses, a motion and the rival's shares are cleared.
        /// </summary>
        internal static void SetChair(Simulation sim, int rival, int share)
        {
            PoliticsState s = State(sim);
            int from = s.Rival;
            if (from == rival) return;
            long now = sim.State.Clock.SimTime;
            s.Rival = rival;
            if (from < 0) s.OutSince = now; else if (rival < 0) s.OutSince = 0;
            s.Mood = CouncilMood.Neutral;
            s.GrantLeft = 0;
            s.Shares.Clear();
            s.Motion = false;
            TownLifeState life = TownLifeRules.State(sim);
            if (life != null && life.Read)
            {
                life.Approval = Fixed.FromInt(TownLifeRules.Def(sim).ApprovalStart);
                life.ApprovalHistory.Add(TownLifeRules.Def(sim).ApprovalStart);
            }
            sim.Emit(new ChairChanged(now, from, rival, share));
        }

        /// <summary>
        /// At the close, policies over the mood's slots end, the newest first (spec 041 §3.4, Preview 33): the count gave a season to end one yourself. A policy you repealed no longer counts.
        /// </summary>
        internal static void EndExcessPolicies(Simulation sim)
        {
            while (PolicyRules.Used(sim) > Slots(sim))
            {
                PolicyId newest = PolicyId.Meals;
                long best = long.MinValue;
                for (int i = 0; i < PolicyState.Count; i++)
                {
                    PolicyState p = PolicyRules.Of(sim, (PolicyId)i);
                    if (!PolicyRules.Holds(p)) continue;
                    if (p.EnactedPeriod >= best) { best = p.EnactedPeriod; newest = (PolicyId)i; }
                }
                PolicyRules.Repeal(sim, newest);
            }
        }

        // ---- the regional grant ----

        /// <summary>What the district's regional grant pays of a work costing <paramref name="cost"/> now: only a big work (the loan's minimum), what is left of the term's grant (spec 041 §3.4, G14).</summary>
        public static long GrantFor(Simulation sim, long cost)
        {
            PoliticsState s = State(sim);
            BorrowingDef b = TownDebtRules.Def(sim);
            if (s == null || b == null || !On(sim) || s.GrantLeft <= 0 || cost < MarketRules.Indexed(sim, b.LoanMinWork)) return 0;
            return Math.Min(s.GrantLeft, cost);
        }
    }
}
