using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Time;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>How a business stands this season: nobody works it, it loses money before its pay, its pay is still to cover (or was not by the last day), covered, you run it yourself, or there is no pay to cover.</summary>
    public enum Standing { None, Nobody, Losing, LastDay, ToCover, Covered, You }

    /// <summary>
    /// The top of a business's first page (Preview 64, ADR 0323): what it earned this season after its daily costs, the season's pay and pitch rent that went out ahead, and
    /// what is left, its profit so far on the Books; then one line saying how it stands.
    /// </summary>
    public static class BusinessEarnings
    {
        public const string Earned = "businessEarned", Pay = "businessPay", Profit = "hubProfit";

        /// <summary>The figures in whole coins, each rounded as shown, so earned less pay and rent is the profit to the coin.</summary>
        internal static void Season(BusinessReport r, out long earned, out long ahead, out long profit)
        {
            profit = Formatter.WholeCoins(BusinessBooks.NetProfit(r));
            ahead = Formatter.WholeCoins(r.Balance(Account.HiredLabour) + r.Balance(Account.Rent));
            earned = profit + ahead;
        }

        /// <summary>The one rule for the page's line and the hub's rows (ADR 0323).</summary>
        internal static Standing StandingOf(ViewContext ctx, bool nobody, bool you, long earned, long ahead, long profit)
        {
            if (nobody) return Standing.Nobody;
            int day = Calendar.From(ctx.Now, ctx.Sim.Clock).DayOfSeason;
            if (earned < 0 && day > 1) return Standing.Losing; // past the first day: a morning's costs come before its sales
            if (profit < 0 && ahead > 0) return ctx.Sim.Clock.DaysPerSeason - day <= 0 ? Standing.LastDay : Standing.ToCover;
            if (profit >= 0 && ahead > 0) return Standing.Covered;
            return you ? Standing.You : Standing.None;
        }

        /// <summary>What today's work brought in, less its costs, without the pay and rent paid for the whole season.</summary>
        private static long Today(Simulation sim, Business b)
        {
            long from = sim.State.Clock.SimTime / ClockDef.SecondsPerDay * ClockDef.SecondsPerDay, sum = 0;
            for (int i = b.Ledger.Entries.Count - 1; i >= 0; i--)
            {
                JournalEntry e = b.Ledger.Entries[i];
                if (e.SimTime <= from) break; // midnight's settle the day before
                if (e.Period != sim.Period) continue;
                foreach (Posting p in e.Postings)
                {
                    AccountGroup g = Accounts.GroupOf(p.Account);
                    if ((g == AccountGroup.Income || g == AccountGroup.Expenses) && p.Account != Account.HiredLabour && p.Account != Account.Rent) sum -= p.Amount;
                }
            }
            return Formatter.WholeCoins(sum);
        }

        private static string Signed(ViewContext ctx, long coins) { return (coins > 0 ? "+" : "") + ctx.Fmt.Integer(coins); }

        public static void Add(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            if (b.Status != BusinessStatus.Open) return;
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessReport r = BusinessBooks.Report(b, sim.Period);
            Season(r, out long earned, out long ahead, out long profit);
            bool pay = r.Balance(Account.HiredLabour) != 0, rent = r.Balance(Account.Rent) != 0;
            string text = Line(ctx, b, t, earned, ahead, profit, pay, rent, out Tone tone);
            vm.Lines.Add(new LineVm(null, null)
            {
                Figures = new List<FigureVm>
                {
                    new FigureVm { Label = s.Get("earn.earned"), Value = ctx.Fmt.Integer(earned), WhyKey = Earned, WhyId = b.Id },
                    new FigureVm { Label = s.Get(rent ? pay ? "earn.payRent" : "earn.rent" : "earn.pay"), Value = ctx.Fmt.Integer(ahead), WhyKey = Pay, WhyId = b.Id },
                    new FigureVm { Label = s.Get("earn.profit"), Value = Signed(ctx, profit), Tone = profit > 0 ? Tone.Good : profit < 0 && tone == Tone.Warn ? Tone.Warn : Tone.Plain, WhyKey = Profit, WhyId = b.Id },
                },
            });
            if (b.Listed) // for sale: its first page says so, and leads to the sale
                vm.Lines.Add(new LineVm(s.Get("earn.forSale"), s.Get(b.Rushed ? "exit.listedRushed" : "exit.listedWait", "left", ctx.Fmt.Duration(System.Math.Max(0, b.CompletesAt - ctx.Now))), "businessSale", b.Id)
                    { Icon = "coin", Action = ActionVm.Open("sellExpand", s.Get("action.see"), new SheetRequest(ExitSheet.Kind, b.Id)) });
            if (text.Length > 0) vm.Lines.Add(new LineVm(text, null) { Banner = true, NoteTone = tone, Dim = tone == Tone.Plain });
        }

        private static string Line(ViewContext ctx, Business b, BusinessTypeDef t, long earned, long ahead, long profit, bool pay, bool rent, out Tone tone)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var parts = new List<string>();
            tone = Tone.Plain;
            string what = s.Get(rent ? pay ? "earn.what.both" : "earn.what.rent" : "earn.what.pay");
            int day = Calendar.From(ctx.Now, sim.Clock).DayOfSeason, left = sim.Clock.DaysPerSeason - day;
            Standing how = StandingOf(ctx, false, b.Worker == WorkerKind.Founder, earned, ahead, profit);
            long today = Today(sim, b);
            bool nobody = !t.Headless && b.Worker == WorkerKind.None;
            if (nobody) { parts.Add(t.Crew != null && pay ? s.Get("earn.noHead", "role", s.Get("business.role." + t.Worker)) : s.Get("earn.nobody")); tone = Tone.Warn; }
            if (today != 0) parts.Add(s.Get(today > 0 ? "earn.today" : "earn.todayLost", "amount", ctx.Fmt.Integer(System.Math.Abs(today))));
            if (how == Standing.Losing && !nobody) { parts.Add(s.Get(BusinessWords.Key(ctx, ahead > 0 ? "earn.losing" : "earn.losingOnly", t), "what", what)); tone = Tone.Warn; }
            else if ((how == Standing.ToCover || how == Standing.LastDay) && !nobody)
            {
                string more = ctx.Fmt.Integer(-profit);
                if (day <= 1 && earned == 0) parts.Add(s.Get("earn.new", "what", what));
                else if (how == Standing.LastDay) { parts.Add(s.Get("earn.toCoverLast", "what", what, "more", more)); tone = Tone.Warn; }
                else parts.Add(s.Plural("earn.toCover", left, "what", what, "more", more));
            }
            else if (how == Standing.Covered && !nobody) { parts.Add(s.Get("earn.covered", "what", what)); if (profit > 0) tone = Tone.Good; }
            else if (how == Standing.You) { parts.Add(s.Get("earn.you")); if (profit > 0) tone = Tone.Good; }
            if (b.Reports.Count > 0) parts.Add(s.Get("earn.last", "amount", Signed(ctx, Formatter.WholeCoins(BusinessBooks.NetProfit(b.Reports[b.Reports.Count - 1])))));
            else if (b.Plan != null && b.Plan.Profit != 0) parts.Add(s.Get("earn.plan", "amount", Signed(ctx, Formatter.WholeCoins(b.Plan.Profit))));
            return string.Join(" ", parts);
        }
    }
}
