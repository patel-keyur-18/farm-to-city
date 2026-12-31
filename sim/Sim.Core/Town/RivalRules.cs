using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// The rival chair (spec 041 §3.5 to §3.7, US-310, ADR 0251): who takes the chair from your weakest line, what they do at each close (the budget at its needs, their rates and policies, public posts, at most
    /// one plan item a game year, a festival for the populist), the share you can pay, and the way back (the next poll, or a motion of no confidence). They act through the same rules as your commands.
    /// </summary>
    public static class RivalRules
    {
        public static ElectionDef Def(Simulation sim) { return ElectionRules.Def(sim); }

        /// <summary>The rival chair now, or null while you hold it.</summary>
        public static RivalChairDef Holder(Simulation sim)
        {
            int i = ElectionRules.Holder(sim);
            return i < 0 ? null : Def(sim).Rivals[i];
        }

        /// <summary>The content id of the rival the last count was about: who took (or kept) the chair, or who you won it back from; empty when you held it and won.</summary>
        public static string NamedBy(Simulation sim)
        {
            PollRecord last = ElectionRules.State(sim)?.Last;
            if (last == null) return "";
            int i = last.Result == PollResult.Lost ? last.Rival : last.Chair;
            return i < 0 ? "" : Def(sim).Rivals[i].Id;
        }

        // ---- who ----

        /// <summary>
        /// Your weakest line picks the rival (§3.5): taxes (house, business and fee points together), services or jobs (jobs and departments), approval or scandals (approval's shortfall under the bar and scandals).
        /// The most negative wins; a tie goes in that order.
        /// </summary>
        public static int Choose(Simulation sim, PollRecord card)
        {
            ElectionDef d = Def(sim);
            int taxes = card.House + card.Business + card.Fee, services = card.Jobs + card.Depts, approval = Math.Min(0, card.Approval - d.WinAt) + card.Scandals;
            int best = 0, worst = taxes;
            if (services < worst) { best = 1; worst = services; }
            if (approval < worst) best = 2;
            return best;
        }

        // ---- the plan ----

        public static bool InPlan(Simulation sim, string work)
        {
            return Items(sim).Contains(work);
        }

        /// <summary>The published plan, with the clean water and the grid the City's buildings need just before them while the town has none (spec 049 §3.8, ADR 0358), and after it the next step of each public building that is too small, the fullest first (spec 047 §3.5).</summary>
        public static List<string> Items(Simulation sim)
        {
            var items = new List<string>(Def(sim).Plan);
            int at = items.FindIndex(w => SolarRules.IsWork(sim, w) || HospitalRules.IsWork(sim, w));
            if (at >= 0 && UtilityRules.On(sim))
            {
                if (!UtilityRules.Built(sim, UtilityDef.Grid)) items.Insert(at, UtilityRules.Def(sim, UtilityDef.Grid).Work);
                if (!UtilityRules.Built(sim, UtilityDef.Tower) && !UtilityRules.Built(sim, UtilityDef.Treatment)) items.Insert(at, UtilityRules.Def(sim, UtilityDef.Tower).Work);
            }
            foreach (int b in EnlargeRules.Crowded(sim)) if (EnlargeRules.TooSmall(sim, b)) items.Add(EnlargeRules.Next(sim, b));
            return items;
        }

        public static bool Done(Simulation sim, string work) { return TreasuryRules.State(sim).Works.Exists(w => w.WorkId == work); }

        /// <summary>The next plan item the rival could start: not built, and open to commission (a plot, a paved road). Null when there is none.</summary>
        public static string NextItem(Simulation sim)
        {
            foreach (string id in Items(sim))
                if (!Done(sim, id) && TreasuryRules.CanCommission(sim, id) == RejectReason.None) return id;
            return null;
        }

        /// <summary>The rival may start an item: a game year since their last (§3.6).</summary>
        public static bool StartDue(Simulation sim)
        {
            PoliticsState s = ElectionRules.State(sim);
            return s.LastStart < 0 || sim.State.Clock.SimTime - s.LastStart >= Def(sim).PlanEverySeasons * sim.Clock.SecondsPerSeason;
        }

        /// <summary>What the rival keeps in hand before a festival: their style's seasons of what the last close spent (a plan item needs only its cost, ADR 0253).</summary>
        public static long Reserve(Simulation sim, RivalChairDef r)
        {
            var reports = TreasuryRules.State(sim).Reports;
            return reports.Count == 0 ? 0 : reports[reports.Count - 1].Outflows * r.ReserveSeasons;
        }

        // ---- at each close ----

        /// <summary>The rival's close (system Treasury, after the poll): a motion takes the chair back; else the budget, rates, policies, posts, a plan item and a festival.</summary>
        internal static void AtClose(Simulation sim)
        {
            if (!ElectionRules.On(sim)) return;
            PoliticsState s = ElectionRules.State(sim);
            if (s.Rival < 0) return;
            if (s.Motion)
            {
                int was = s.Rival, share = s.Shares.Count == 0 ? 0 : s.Shares[s.Shares.Count - 1];
                ElectionRules.SetChair(sim, -1, share);
                sim.Emit(new MotionCarried(sim.State.Clock.SimTime, was, share));
                return;
            }
            RivalChairDef r = Def(sim).Rivals[s.Rival];
            long now = sim.State.Clock.SimTime;
            TreasuryState t = TreasuryRules.State(sim);

            if (t.Window != BudgetWindow.None) // every department at its needs
            {
                for (int dept = 0; dept < TreasuryState.Departments; dept++) TreasuryRules.SetBudget(sim, dept, Math.Min(TreasuryRules.Needs(sim, dept), TreasuryRules.MaxBudget(sim, dept)));
                TreasuryRules.AcceptBudget(sim);
            }

            bool rates = false;
            if (r.HasRates)
            {
                rates |= SetRate(sim, TaxKind.House, r.House);
                rates |= SetRate(sim, TaxKind.Business, r.Business);
                rates |= SetRate(sim, TaxKind.Market, r.Fee);
            }

            int ended = 0, added = 0;
            foreach (int p in r.EndPolicies)
                if (PolicyRules.Holds(PolicyRules.Of(sim, (PolicyId)p)) && PolicyRules.Repeal(sim, (PolicyId)p) == RejectReason.None) ended++;
            foreach (int p in r.AddPolicies)
                if (PolicyRules.CanEnact(sim, (PolicyId)p) == RejectReason.None && PolicyRules.Enact(sim, (PolicyId)p) == RejectReason.None) added++;

            if (CivicRules.On(sim))
                for (int i = 0; i < CivicRules.End(sim); i++) if (CivicRules.CanPost(sim, i) == RejectReason.None) CivicRules.PostJob(sim, i); // public posts kept filled

            string work = StartDue(sim) ? StartItem(sim, r) : null;
            if (work != null) s.LastStart = now;

            bool festival = r.Festivals && !FestivalRules.DoneThisSeason(sim) && Festival(sim, r);

            if (rates || ended > 0 || added > 0 || work != null || festival) sim.Emit(new RivalActed(now, s.Rival, rates, ended, added, work, festival));
        }

        private static bool SetRate(Simulation sim, TaxKind kind, Fixed rate)
        {
            Fixed before = TaxRules.Next(sim, kind);
            if (before == rate) return false;
            return TaxRules.SetRate(sim, kind, rate) == RejectReason.None && TaxRules.Next(sim, kind) == rate;
        }

        /// <summary>Starts the first startable plan item the treasury can pay (no reserve: ADR 0253, the reserve is for festivals); the builder may borrow up to half the debt limit (ADR 0251 G23).</summary>
        private static string StartItem(Simulation sim, RivalChairDef r)
        {
            TreasuryState t = TreasuryRules.State(sim);
            foreach (string id in Items(sim))
            {
                if (Done(sim, id) || TreasuryRules.CanCommission(sim, id) != RejectReason.None) continue;
                long cost = TreasuryRules.WorkCost(sim, id), spare = Math.Max(0, t.Cash);
                if (spare >= cost) return TreasuryRules.Commission(sim, id) == RejectReason.None ? id : null;
                if (!r.Borrows || !TownDebtRules.On(sim)) return null; // waiting for cash
                long amount = cost - spare;
                BorrowingDef b = TownDebtRules.Def(sim);
                foreach (bool bond in new[] { true, false })
                {
                    int seasons = bond ? b.BondMaxSeasons : b.LoanMaxSeasons;
                    if (cost < MarketRules.Indexed(sim, bond ? b.BondMinWork : b.LoanMinWork)) continue;
                    if (TownDebtRules.Check(sim, cost, bond, amount, seasons) != RejectReason.None) continue;
                    if (TownDebtRules.DebtCost(sim) + TownDebtRules.NewCost(sim, bond, amount, seasons) > Finance.Money.MulRate(TownDebtRules.Limit(sim), Def(sim).BorrowShare)) continue;
                    return TreasuryRules.Commission(sim, id, 0, bond, amount, seasons) == RejectReason.None ? id : null;
                }
                return null;
            }
            return null;
        }

        private static bool Festival(Simulation sim, RivalChairDef r)
        {
            int venue = FestivalRules.VenueReady(sim, FestivalDef.Hall) ? FestivalDef.Hall : FestivalDef.Square;
            if (TreasuryRules.State(sim).Cash - FestivalRules.Cost(sim, FestivalRules.KindNow(sim)) < Reserve(sim, r)) return false;
            return FestivalRules.Schedule(sim, venue, FestivalDef.Town, 1) == RejectReason.None;
        }

        // ---- your share of a work ----

        /// <summary>
        /// You pay the council's share of a plan item yourself (§3.6): the work's cost goes to the treasury as your gift and the work starts at once. It does not use the rival's start for the year (ADR 0251 G22).
        /// Tried on a copy first, so a refusal leaves everything as it was.
        /// </summary>
        internal static RejectReason PayShare(Simulation sim, string workId)
        {
            if (!ElectionRules.InOpposition(sim)) return RejectReason.NotActive;
            if (!InPlan(sim, workId)) return RejectReason.UnknownWork;
            if (Done(sim, workId)) return RejectReason.AlreadyBuilt;
            long cost = TreasuryRules.WorkCost(sim, workId);
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
            RejectReason r = TreasuryRules.Give(copy, cost);
            if (r == RejectReason.None) r = TreasuryRules.Commission(copy, workId);
            if (r != RejectReason.None) return r;
            TreasuryRules.Give(sim, cost);
            return TreasuryRules.Commission(sim, workId);
        }

        // ---- the way back ----

        /// <summary>Seasons left before a motion can be filed (0 once 8 seasons are out).</summary>
        public static int SeasonsUntilMotion(Simulation sim)
        {
            PoliticsState s = ElectionRules.State(sim);
            long out_ = (sim.State.Clock.SimTime - s.OutSince) / sim.Clock.SecondsPerSeason;
            return (int)Math.Max(0, Def(sim).MotionAfterSeasons - out_);
        }

        /// <summary>Your employer reputation, 0 to 100.</summary>
        public static int Reputation(Simulation sim) { return sim.State.People?.Reputation ?? 0; }

        /// <summary>Why the motion can't be filed now, or None: 8 seasons out, the rival's share under 45 at 2 closes in a row, your name as an employer 55 or more; never in the season of a poll (the poll decides then).</summary>
        public static RejectReason CanFile(Simulation sim)
        {
            if (!ElectionRules.InOpposition(sim)) return RejectReason.NotActive;
            PoliticsState s = ElectionRules.State(sim);
            ElectionDef d = Def(sim);
            if (s.Motion || (s.NextPoll > 0 && s.NextPoll - sim.State.Clock.SimTime <= sim.Clock.SecondsPerSeason) || SeasonsUntilMotion(sim) > 0 || s.Shares.Count < d.MotionCloses || Reputation(sim) < d.MotionReputation) return RejectReason.MotionNotDue;
            for (int i = s.Shares.Count - d.MotionCloses; i < s.Shares.Count; i++) if (s.Shares[i] >= d.MotionUnder) return RejectReason.MotionNotDue;
            return RejectReason.None;
        }

        internal static RejectReason File(Simulation sim)
        {
            RejectReason r = CanFile(sim);
            if (r != RejectReason.None) return r;
            ElectionRules.State(sim).Motion = true;
            sim.Emit(new MotionFiled(sim.State.Clock.SimTime));
            return RejectReason.None;
        }
    }
}
