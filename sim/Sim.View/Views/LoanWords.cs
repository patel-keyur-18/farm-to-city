using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Events;
using Sim.Core.Finance;

namespace Sim.View.Views
{
    /// <summary>A loan in default, in words (spec 005 §3.9, ADR 0330): the notice on the bell, what was taken from your cash, and what a foreclosure sold.</summary>
    public static class LoanWords
    {
        /// <summary>The bell's final notice: the play left, what is overdue, and what the lender takes if it stays unpaid.</summary>
        public static string FinalNotice(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            CreditState credit = sim.State.Credit;
            long due = 0, yours = 0; // all that is overdue, and what of it falls on your own cash
            foreach (Loan l in credit.Loans)
            {
                if (l.State != LoanState.Defaulted) continue;
                due += CreditRules.OverdueNow(sim, l);
                yours += CreditRules.OverdueYours(sim, l);
            }
            string time = ctx.Fmt.Duration(System.Math.Max(3600, sim.Config.Game.Credit.Score.FinalNoticeLiveHours * 3600L - credit.NoticeLiveSeconds));
            long rest = yours - sim.State.Ledger.Cash, reach = CreditRules.Reachable(sim);
            return rest <= 0 ? ctx.Strings.Get("alert.finalNotice", "time", time, "due", ctx.Fmt.Coins(due))
                : rest <= reach ? ctx.Strings.Get("alert.finalNoticeReach", "time", time, "due", ctx.Fmt.Coins(due), "rest", ctx.Fmt.Coins(rest))
                : ctx.Strings.Get("alert.finalNoticeShort", "time", time, "due", ctx.Fmt.Coins(due), "short", ctx.Fmt.Coins(rest - reach));
        }

        public static string Taken(ViewContext ctx, OverdueTaken e) { return ctx.Strings.Get(e.Reached > 0 ? "toast.overdueReached" : "toast.overdueTaken", "amount", ctx.Fmt.Coins(e.Amount), "moved", ctx.Fmt.Coins(e.Reached)); }

        /// <summary>What a foreclosure sold and what it leaves you, told as it happens.</summary>
        public static CardVm Foreclosed(ViewContext ctx, ForeclosureCompleted e)
        {
            var s = ctx.Strings;
            var c = new CardVm { Title = s.Get("card.foreclosedTitle"), Text = s.Get("card.foreclosedWhy") };
            if (e.Businesses.Count > 0)
            {
                var names = new List<string>();
                foreach (Sim.Core.Definitions.BusinessTypeDef t in ctx.Sim.Config.Game.Businesses.Types)
                    for (int i = 0; i < e.Businesses.Count; i++) if (e.Businesses[i] == t.Id) names.Add(BusinessWords.InSentence(ctx, t));
                c.Text += " " + s.Get("card.foreclosedClosed", "names", AdvisorWords.And(ctx, names));
            }
            if (Money.RoundToCoin(e.Proceeds) > 0) c.Text += " " + s.Get("card.foreclosedSold", "amount", ctx.Fmt.Coins(e.Proceeds));
            if (e.Parcels.Count > 0) c.Text += " " + s.Plural("card.foreclosedLand", e.Parcels.Count);
            c.Text += " " + (e.WrittenOff > 0 ? s.Get("card.foreclosedOff", "off", ctx.Fmt.Coins(e.WrittenOff)) : s.Get("card.foreclosedPaid"));
            c.Text += " " + s.Get("card.foreclosedAfter", "score", ctx.Fmt.Integer(e.NewScore));
            c.Buttons.Add(new CardButton(SettingsIds.Ok, s.Get("card.ok"), ActionKind.Primary));
            return c;
        }
    }
}
