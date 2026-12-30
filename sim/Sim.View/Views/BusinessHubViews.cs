using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>
    /// The Businesses hub (spec 030 §3.3, US-267; Preview 67 A, ADR 0326): every business you own, one row each. <i>Profit this season</i> says how
    /// each is doing and opens it; <i>Cash</i> says what is in each and takes it out; from the Town a third page has your general manager. View
    /// only: it reads the books and the ledger and changes nothing.
    /// </summary>
    public static class BusinessHub
    {
        public const string Kind = "BusinessHub", ProfitTab = "profit", CashTab = "cash", GroupTab = "group";

        /// <summary>The businesses the hub lists: open first, then being built, each by id. Closed ones are not listed.</summary>
        public static List<Business> Listed(Simulation sim)
        {
            var list = new List<Business>();
            if (sim.State.Businesses == null) return list;
            foreach (Business b in sim.State.Businesses.Businesses) if (b.Status == BusinessStatus.Open) list.Add(b);
            foreach (Business b in sim.State.Businesses.Businesses) if (b.Status == BusinessStatus.Building) list.Add(b);
            return list;
        }

        /// <summary>Whether it needs you: open with nobody working it, or its overdraft used to the limit so its inputs stop (<see cref="BusinessBooks.Short"/>).</summary>
        public static bool NeedsYou(Simulation sim, Business b) { return BusinessBooks.Short(sim, b); }

        /// <summary>How many of your businesses need you: the HUD button's badge.</summary>
        public static int NeedsCount(Simulation sim)
        {
            int n = 0;
            foreach (Business b in Listed(sim)) if (NeedsYou(sim, b)) n++;
            return n;
        }

        /// <summary>The button shows once a business is open or being built.</summary>
        public static bool Shown(Simulation sim) { return Listed(sim).Count > 0; }

        /// <summary>Its profit this season so far: the figure its Books tab shows.</summary>
        public static long Profit(Simulation sim, Business b) { return BusinessBooks.NetProfit(BusinessBooks.Report(b, sim.Period)); }

        /// <summary>The total of the rows as they are shown, in whole coins, so the page adds up.</summary>
        public static long TotalProfit(Simulation sim)
        {
            long sum = 0;
            foreach (Business b in Listed(sim)) sum += Formatter.Whole(Profit(sim, b));
            return sum;
        }

        public static long TotalCash(Simulation sim)
        {
            long sum = 0;
            foreach (Business b in Listed(sim)) sum += Formatter.Whole(b.Ledger.Cash);
            return sum;
        }

        /// <summary>As listed, but those that need you first.</summary>
        private static List<Business> Rows(Simulation sim)
        {
            List<Business> all = Listed(sim), rows = all.FindAll(b => NeedsYou(sim, b));
            rows.AddRange(all.FindAll(b => !NeedsYou(sim, b)));
            return rows;
        }

        public static SheetVm Build(ViewContext ctx, string tab = null)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            bool group = HoldingRules.On(sim);
            if (tab != CashTab && !(tab == GroupTab && group)) tab = ProfitTab;
            var vm = new SheetVm { Icon = "business", Title = s.Get("bhub.title"), Subtitle = s.Get("bhub.subtitle"), Tab = "tab:" + tab };
            vm.Tabs = new List<ActionVm>
            {
                ActionVm.Open("tab:" + ProfitTab, s.Get("bhub.tabProfit"), new SheetRequest(Kind, 0, ProfitTab)),
                ActionVm.Open("tab:" + CashTab, s.Get("bhub.tabCash"), new SheetRequest(Kind, 0, CashTab)),
            };
            if (group) vm.Tabs.Add(ActionVm.Open("tab:" + GroupTab, s.Get("hold.section"), new SheetRequest(Kind, 0, GroupTab))); // spec 043 §3.6
            List<Business> rows = Rows(sim);
            if (tab == GroupTab) { HoldingSheet.AddHub(ctx, vm, rows); return vm; }
            if (rows.Count == 0) vm.Lines.Add(new LineVm(s.Get("bhub.none"), s.Get("bhub.noneNote")));
            else if (tab == CashTab)
            {
                vm.Lines.Add(new LineVm(s.Plural("bhub.allCash", rows.Count, "n", ctx.Fmt.Integer(rows.Count)), ctx.Fmt.Integer(Formatter.WholeCoins(TotalCash(sim))), "hubCash", 0) { Total = true, ValueNote = s.Get("bhub.coins") });
                foreach (Business b in rows) AddCash(ctx, vm, b);
            }
            else
            {
                vm.Lines.Add(AllProfit(ctx, rows));
                foreach (Business b in rows) AddProfit(ctx, vm, b);
            }
            if (tab == ProfitTab)
                vm.Lines.Add(new LineVm(s.Get("bhub.start"), null) { Note = s.Get("bhub.startNote"), Action = ActionVm.Open("start", s.Get("bhub.startButton"), new SheetRequest("Businesses", 0)) });
            return vm;
        }

        /// <summary>What all of them made this season, and whether it covers the pay that went out ahead.</summary>
        private static LineVm AllProfit(ViewContext ctx, List<Business> rows)
        {
            long earned = 0, ahead = 0, profit = 0;
            foreach (Business b in rows)
            {
                BusinessEarnings.Season(BusinessBooks.Report(b, ctx.Sim.Period), out long e, out long a, out long p);
                earned += e; ahead += a; profit += p;
            }
            var line = new LineVm(ctx.Strings.Plural("bhub.allProfit", rows.Count, "n", ctx.Fmt.Integer(rows.Count)), ctx.Fmt.Integer(profit), "hubProfit", 0) { Total = true };
            Stand(ctx, line, BusinessEarnings.StandingOf(ctx, false, false, earned, ahead, profit), profit);
            return line;
        }

        /// <summary>The words and colour under a profit: why it is below zero, or that pay is covered (ADR 0323's rule).</summary>
        private static void Stand(ViewContext ctx, LineVm line, Standing how, long profit)
        {
            if (how == Standing.Losing || how == Standing.LastDay || how == Standing.ToCover || how == Standing.Covered) line.ValueNote = ctx.Strings.Get("bhub.stand." + how.ToString().ToLowerInvariant());
            line.ValueTone = how == Standing.Losing || how == Standing.LastDay || (how == Standing.Nobody && profit < 0) ? Tone.Warn : profit > 0 && how != Standing.Nobody ? Tone.Good : Tone.Plain;
        }

        private static LineVm Row(ViewContext ctx, Business b, string value, string why)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            bool building = b.Status == BusinessStatus.Building;
            return new LineVm(BusinessWords.Name(ctx, t), value, why, b.Id)
            {
                ValueRight = true,
                Icon = building ? t.Id + "_building" : t.Id,
                Aside = !building && ShopRules.Rated(t) && ShopRules.Defs(ctx.Sim) != null ? "★ " + ctx.Fmt.Decimal1(b.Stars) : null,
            };
        }

        private static void AddProfit(ViewContext ctx, SheetVm vm, Business b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            BusinessEarnings.Season(BusinessBooks.Report(b, sim.Period), out long earned, out long ahead, out long profit);
            LineVm row = Row(ctx, b, ctx.Fmt.Integer(profit), "hubProfit");
            row.Action = ActionVm.Open("see:" + b.Id, s.Get("action.see"), new SheetRequest("Business", b.Id));
            if (b.Listed) row.Tag = s.Get("earn.forSale");
            if (NeedsYou(sim, b))
            {
                row.Tag = s.Get("bhub.needsYou");
                row.Note = b.Worker == WorkerKind.None ? t.Crew == null ? s.Get("bhub.nobody") : BusinessWords.Needs(ctx, b, false) : s.Get("bhub.overdraft");
                row.NoteTone = Tone.Warn;
            }
            else row.Note = b.Status == BusinessStatus.Building ? BusinessSheet.StatusText(ctx, b) : s.Get("bhub.status", "status", BusinessSheet.StatusText(ctx, b), "who", BusinessWords.Worker(ctx, b));
            if (b.Status == BusinessStatus.Open) Stand(ctx, row, BusinessEarnings.StandingOf(ctx, !t.Headless && b.Worker == WorkerKind.None, b.Worker == WorkerKind.Founder, earned, ahead, profit), profit);
            if ((t.IsMall || t.IsIt) && b.Status == BusinessStatus.Open) row.ValueNote = s.Get(t.IsIt ? "it.hubLater" : "mall.hubLater"); // its rents come at the season's end
            vm.Lines.Add(row);
        }

        private static void AddCash(ViewContext ctx, SheetVm vm, Business b)
        {
            var s = ctx.Strings;
            LineVm row = Row(ctx, b, ctx.Fmt.Integer(Formatter.WholeCoins(b.Ledger.Cash)), "businessCash");
            var opens = new SheetRequest("BusinessCash", b.Id, BusinessCashSheet.Take);
            bool any = BusinessBooks.Drawable(b) > 0;
            row.Action = new ActionVm("take:" + b.Id, s.Get("business.takeCash"), null, ActionKind.Open, any, null, null, new SheetRequest("BusinessCash", b.Id, BusinessCashSheet.Take));
            if (!any) row.Note = s.Get("bhub.nothingOut"); // under the name: the button is too narrow for its reason
            vm.Lines.Add(row);
        }
    }
}
