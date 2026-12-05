using Sim.Core;
using Sim.Core.Farm;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>The founder's family on screen (spec 035 §7): Dadi's page about the match and the *Your family* rows of *You and your family*.</summary>
    public static class FamilyView
    {
        public const string MatchChapter = "match";

        /// <summary>Dadi's page "A match for you" (§3.2, Preview 47): not a chapter of the guide; due while <see cref="FamilyRules.MatchDue"/>, its card answers it.</summary>
        public static LetterVm MatchLetter(ViewContext ctx)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            var vm = new LetterVm
            {
                ChapterId = MatchChapter,
                Title = s.Get("family.match.title"),
                Text = s.Get("family.match.letter", "name", sim.State.Farm.Founder.Name ?? "", "village", Village(ctx),
                    "cost", ctx.Fmt.Amount((FamilyRules.WeddingCost(sim) + 50_000) / 100_000 * 100_000)), // "about": to the nearest thousand
                Signature = s.Get("letter.signature"),
                Footer = s.Get("family.match.footer"),
            };
            vm.Buttons.Add(new CardButton(LetterIds.Continue, s.Get("letter.continue"), ActionKind.Primary));
            return vm;
        }

        /// <summary>The wedding's toast: "You married Sita of Rampur."</summary>
        public static string Married(ViewContext ctx, Sim.Core.Events.FounderMarried e)
        {
            Citizen wife = ctx.Sim.State.Citizens.Citizen(e.Wife);
            return ctx.Strings.Get("family.married", "name", wife == null ? "" : TownWords.Name(ctx, wife),
                "village", ctx.Strings.Get("village." + ctx.Sim.Config.Game.Population.Villages[e.Village]));
        }

        /// <summary>The village of the match on offer now.</summary>
        public static string Village(ViewContext ctx)
        {
            return ctx.Strings.Get("village." + ctx.Sim.Config.Game.Population.Villages[FamilyRules.MatchVillage(ctx.Sim)]);
        }

        /// <summary>
        /// *Your family* (§7), after *Your home*: from the match's era, <b>Find a match</b> while unmarried (the card at any time, G1), else
        /// each member with what they do.
        /// </summary>
        public static void Lines(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!FamilyRules.On(sim)) return;
            var s = ctx.Strings;
            if (!FamilyRules.Married(sim))
            {
                if (sim.State.Era == null || sim.State.Era.Current < FamilyRules.Defs(sim).UnlockEra) return;
                vm.Lines.Add(LineVm.Header(s.Get("family.title")));
                vm.Lines.Add(new LineVm(s.Get("family.match.title"), s.Get("family.findValue", "village", Village(ctx)))
                {
                    Action = new ActionVm(NamingCard.MatchId, s.Get("family.find"), ctx.Fmt.Coins(FamilyRules.WeddingCost(sim)), ActionKind.Primary, true, null, null),
                });
                return;
            }
            vm.Lines.Add(LineVm.Header(s.Get("family.title")));
            foreach (Citizen c in FamilyRules.Members(sim))
                if (c.Ageless) vm.Lines.Add(new LineVm(s.Get("family.wife", "name", TownWords.Name(ctx, c)), Work(ctx, c)));
        }

        /// <summary>What a member does today: hours on your fields, or at home.</summary>
        public static string Work(ViewContext ctx, Citizen c)
        {
            var d = FamilyRules.Defs(ctx.Sim);
            if (c.FamilyWork != FamilyWork.Fields) return ctx.Strings.Get("family.work.home");
            var hours = c.Ageless ? (FamilyRules.Nursing(ctx.Sim, c) ? d.NursingHours : d.WifeHours) : d.GrownHours;
            return ctx.Strings.Get("family.work.fields", "hours", Hours(ctx, hours));
        }

        /// <summary>"4" for whole hours, "4.5" otherwise.</summary>
        public static string Hours(ViewContext ctx, Sim.Core.Maths.Fixed hours)
        {
            string h = ctx.Fmt.Decimal1(hours);
            return h.EndsWith(".0", System.StringComparison.Ordinal) ? h.Substring(0, h.Length - 2) : h;
        }
    }
}
