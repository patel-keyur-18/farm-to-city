using System;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Town
{
    /// <summary>
    /// A hostile council's two powers (spec 041 §3.10, US-311, ADR 0004, 0255): the Monsoon revision's changes are staged and put to one vote that passes with a chance equal to your approval,
    /// and a petition nobody answers becomes a protest that lowers every household's happiness while any runs.
    /// </summary>
    public static class CouncilRules
    {
        private static ElectionDef Def(Simulation sim) { return sim.Config.Game?.Elections; }

        /// <summary>The council is hostile and you hold the chair.</summary>
        public static bool Hostile(Simulation sim)
        {
            return ElectionRules.On(sim) && !ElectionRules.InOpposition(sim) && ElectionRules.Mood(sim) == CouncilMood.Hostile;
        }

        // ---- the revision vote ----

        /// <summary>The window open now is a revision put to the council: a hostile council, the Monsoon window.</summary>
        public static bool NeedsVote(Simulation sim)
        {
            return Hostile(sim) && TreasuryRules.State(sim).Window == BudgetWindow.Revise;
        }

        /// <summary>The chance (per cent) the council agrees: your approval today.</summary>
        public static int Chance(Simulation sim)
        {
            TownLifeState life = TownLifeRules.State(sim);
            int approval = life == null ? 50 : TownLifeRules.Known(sim) ? (int)life.Approval.RoundToLong() : TownLifeRules.Def(sim).ApprovalStart;
            return Math.Max(0, Math.Min(100, approval));
        }

        /// <summary>The budget a department would have if the vote passed: the staged amount, else the one in force.</summary>
        public static long Shown(Simulation sim, int department)
        {
            long staged = ElectionRules.State(sim)?.Staged[department] ?? -1;
            return staged >= 0 ? staged : TreasuryRules.State(sim).Budget[department];
        }

        public static int StagedCount(Simulation sim)
        {
            int n = 0;
            PoliticsState p = ElectionRules.State(sim);
            if (p != null) foreach (long v in p.Staged) if (v >= 0) n++;
            return n;
        }

        /// <summary>A change in a revision window under a hostile council: kept aside until the vote; set back to what is in force and it is no change.</summary>
        internal static void Stage(Simulation sim, int department, long amount)
        {
            PoliticsState p = ElectionRules.State(sim);
            p.Staged[department] = amount == TreasuryRules.State(sim).Budget[department] ? -1 : amount;
        }

        /// <summary>Makes the staged changes the budget (a pass, or a council that turned friendly before the window closed).</summary>
        internal static int Apply(Simulation sim)
        {
            PoliticsState p = ElectionRules.State(sim);
            TreasuryState s = TreasuryRules.State(sim);
            int n = 0;
            for (int d = 0; d < p.Staged.Length; d++)
            {
                if (p.Staged[d] < 0) continue;
                s.Budget[d] = p.Staged[d];
                s.BudgetNeeds[d] = TreasuryRules.Needs(sim, d);
                sim.Emit(new BudgetSet(sim.State.Clock.SimTime, d, p.Staged[d]));
                p.Staged[d] = -1;
                n++;
            }
            return n;
        }

        internal static void Clear(Simulation sim)
        {
            PoliticsState p = ElectionRules.State(sim);
            if (p == null) return;
            for (int d = 0; d < p.Staged.Length; d++) p.Staged[d] = -1;
        }

        /// <summary>Puts the staged changes to the vote (spec 041 §3.10): one draw, a pass applies them, a failure drops them, the window closes either way.</summary>
        internal static RejectReason Put(Simulation sim)
        {
            if (!NeedsVote(sim) || StagedCount(sim) == 0) return RejectReason.NoVote;
            if (sim.Previewing) return RejectReason.None; // a card's preview never shows the result
            long now = sim.State.Clock.SimTime;
            int chance = Chance(sim), changes = StagedCount(sim);
            bool passed = (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Votes, (ulong)now, 1), 100) < chance;
            if (passed) Apply(sim); else Clear(sim);
            TreasuryState s = TreasuryRules.State(sim);
            s.WindowSeen = true;
            s.Window = BudgetWindow.None;
            sim.Emit(new CouncilVoted(now, chance, passed, changes));
            return RejectReason.None;
        }

        // ---- protests ----

        /// <summary>Some petition stands as a protest now.</summary>
        public static bool ProtestRunning(Simulation sim)
        {
            TownLifeState s = TownLifeRules.State(sim);
            if (s == null) return false;
            foreach (TownPetition p in s.Petitions) if (p.Protest && !p.Ended) return true;
            return false;
        }

        /// <summary>The happiness every household loses while any protest runs, once however many (G32).</summary>
        public static int Loss(Simulation sim)
        {
            return Def(sim) != null && ProtestRunning(sim) ? Def(sim).ProtestHappiness : 0;
        }
    }
}
