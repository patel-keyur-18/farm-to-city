using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// A hostile council on screen (spec 041 §3.10, US-311, Preview 36): the revision's strip and rows while changes wait for the vote, the vote's card and toast,
    /// a protest on the Town life tab, and the <em>Why?</em> of the chance.
    /// </summary>
    public static class CouncilSheet
    {
        public const string Why = "councilChance";

        /// <summary>"55 in 100" for a chance.</summary>
        public static string In100(ViewContext ctx, int chance) { return ctx.Strings.Get("council.in100", "n", ctx.Fmt.Integer(chance)); }

        /// <summary>The Budget strip while a hostile council votes on the revision: <em>Accept</em> with nothing waiting, <em>Put to the council</em> with changes waiting.</summary>
        public static LineVm Strip(ViewContext ctx, string title)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            int waiting = CouncilRules.StagedCount(sim), chance = CouncilRules.Chance(sim);
            if (waiting == 0)
            {
                var none = new LineVm(title, null, Why, 0) { Banner = true, Note = s.Get("council.stripNone", "chance", In100(ctx, chance)), NoteTone = Tone.Warn };
                none.Action = ActionVm.Checked(ctx, "accept", s.Get("budget.accept"), null, ActionKind.Primary, at => new AcceptBudget(at));
                return none;
            }
            var strip = new LineVm(s.Plural("council.stripWait", waiting), null, Why, 0) { Banner = true, Note = s.Get("council.stripNote", "chance", In100(ctx, chance)), NoteTone = Tone.Warn };
            strip.Action = ActionVm.Checked(ctx, "put", s.Get("council.put"), null, ActionKind.Primary, at => new PutRevision(at));
            return strip;
        }

        /// <summary>A department's row note while its change waits, or null.</summary>
        public static string RowNote(ViewContext ctx, int department)
        {
            long wanted = ElectionRules.State(ctx.Sim) == null ? -1 : ElectionRules.State(ctx.Sim).Staged[department];
            return wanted < 0 ? null : ctx.Strings.Get("council.wanted", "amount", ctx.Fmt.Coins(wanted));
        }

        /// <summary>The note under the budget slider when the council votes: this waits, or this sets the change back.</summary>
        public static string PickNote(ViewContext ctx, int department, long amount)
        {
            if (!CouncilRules.NeedsVote(ctx.Sim)) return null;
            if (amount != TreasuryRules.State(ctx.Sim).Budget[department]) return ctx.Strings.Get("council.pickWaits");
            return CouncilRules.Shown(ctx.Sim, department) != amount ? ctx.Strings.Get("council.pickBack") : null; // back to what is in force: a waiting change is dropped
        }

        /// <summary>The vote's confirm card: each change with what is in force beside it, your approval, and the chance. The result is never shown: the draw is made on the press.</summary>
        public static void VoteCard(ViewContext ctx, ConfirmCardVm vm)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            PoliticsState p = ElectionRules.State(sim);
            TreasuryState t = TreasuryRules.State(sim);
            int n = 0;
            for (int d = 0; d < p.Staged.Length; d++)
            {
                if (p.Staged[d] < 0) continue;
                n++;
                vm.Rows.Add(new ConfirmRowVm(TreasurySheet.Department(ctx, d), s.Get("council.cardChange", "from", ctx.Fmt.Amount(t.Budget[d]), "to", ctx.Fmt.Amount(p.Staged[d]))));
            }
            vm.Title = s.Plural("council.cardTitle", n);
            vm.Rows.Add(new ConfirmRowVm(s.Get("council.cardApproval"), ctx.Fmt.Integer(CouncilRules.Chance(sim))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("council.cardChance"), In100(ctx, CouncilRules.Chance(sim)), true));
        }

        /// <summary>The toast after the vote: the result and the chance it had.</summary>
        public static string Toast(ViewContext ctx, CouncilVoted e)
        {
            var s = ctx.Strings;
            return s.Get(e.Passed ? "council.toastPass" : "council.toastNo", "changes", s.Plural("council.changes", e.Changes), "chance", In100(ctx, e.Chance));
        }

        /// <summary>A petition in words for a line about its protest ("5 families on the east side have no community hall to go to").</summary>
        public static string PetitionText(ViewContext ctx, int id)
        {
            TownPetition p = TownLifeRules.State(ctx.Sim)?.Petitions.Find(x => x.Id == id);
            return p == null ? ctx.Strings.Get("council.aPetition") : TownLifeSheet.Text(ctx, p);
        }

        /// <summary>A protest's line on a petition's row: what it is, how long is left, what it costs and how it ends.</summary>
        public static string ProtestNote(ViewContext ctx, TownPetition p)
        {
            var s = ctx.Strings;
            ElectionDef e = ElectionRules.Def(ctx.Sim);
            TownLifeState st = TownLifeRules.State(ctx.Sim);
            int left = System.Math.Max(1, e.ProtestCloses - (st.Closes - p.ProtestClose));
            return s.Get("petition.protest", "left", s.Plural("petition.closesLeft", left), "n", ctx.Fmt.Integer(e.ProtestHappiness), "ignored", TownLifeSheet.Signed(ctx, PetitionRules.Def(ctx.Sim).Ignored));
        }

    }

    public static partial class WhyView
    {
        /// <summary>The <em>Why?</em> of the chance: your approval, the mood and where it came from.</summary>
        private static WhyVm CouncilChance(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.councilChance.title", CouncilSheet.In100(ctx, CouncilRules.Chance(sim)));
            Row(vm, ctx, "why.councilChance.approval", ctx.Fmt.Integer(CouncilRules.Chance(sim)));
            Row(vm, ctx, "why.councilChance.mood", ElectionSheet.MoodWord(ctx, ElectionRules.Mood(sim)));
            Text(vm, ctx, "why.councilChance.text");
            return vm;
        }
    }
}
