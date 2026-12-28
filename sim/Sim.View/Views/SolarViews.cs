using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The solar park's page on its three acres and its commission card (spec 049 §3.4, US-350, Preview 79): what it does for you and the town, the plan and its ways to pay; then its power, what each of
    /// your businesses saves and what it brings the town. A row's *Why?* is the <see cref="Why"/> source.
    /// </summary>
    public static class SolarSheet
    {
        public const string Why = "solar";
        public const int Cheaper = 1, Saves = 2, Spare = 3, Bills = 4, Whole = 5, Share = 6, Ready = 7, Upkeep = 8, Needs = 9, Makes = 10, Used = 11, HomeBill = 12, Environment = 13, Paid = 14;

        /// <summary>What one user saves: <see cref="User"/> + its place in <see cref="SolarRules.Uses"/>.</summary>
        public const int User = 100;

        private static LineVm Row(ViewContext ctx, string key, string value, int row) { return new LineVm(ctx.Strings.Get(key), value, Why, row); }

        private static string Coins(ViewContext ctx, long n) { return ctx.Fmt.Coins(n); }

        internal static string Cut(ViewContext ctx) { return ctx.Fmt.Percent(SolarRules.Cut(ctx.Sim)); }

        /// <summary>Its environment points: "5", or what a worn park still gives.</summary>
        internal static string EnvironmentText(ViewContext ctx) { Fixed n = SolarRules.Environment(ctx.Sim); return n == Fixed.FromInt((int)n.FloorToLong()) ? ctx.Fmt.Integer(n.FloorToLong()) : ctx.Fmt.Decimal1(n); }

        internal static long Saving(Simulation sim, long full) { return Money.RoundToCoin(Money.MulRate(full, SolarRules.Cut(sim))); }

        internal static long SavedAll(Simulation sim)
        {
            long sum = 0;
            foreach (SolarRules.Use u in SolarRules.Uses(sim)) sum += Saving(sim, u.Full);
            return sum;
        }

        /// <summary>What the homes' bills bring the town less, a season.</summary>
        internal static long BillsLess(Simulation sim)
        {
            long now = BillRules.Expected(sim).Power;
            Fixed cut = SolarRules.Cut(sim);
            return Money.RoundToCoin(Money.MulRate(now, SolarRules.Working(sim) ? cut / (Fixed.One - cut) : cut));
        }

        /// <summary>A home's full bill, before the park.</summary>
        internal static long HomeFull(Simulation sim) { return Sim.Core.Market.MarketRules.Indexed(sim, UtilityRules.Defs(sim).ElectricityBill); }

        internal static string Name(ViewContext ctx, SolarRules.Use u)
        {
            var s = ctx.Strings;
            if (u.Pump > 0) return s.Get(u.Pump == 1 ? "solar.pump" : "solar.borewell");
            Sim.Core.Business.Business b = ctx.Sim.State.Businesses.Find(u.BusinessId);
            string name = BusinessWords.Name(ctx, Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, b));
            return u.Light ? s.Get("solar.light", "what", name) : name;
        }

        internal static void Fill(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!SolarRules.On(sim) || !TownshipRules.TownReached(sim)) return; // before the Town it is a kept plot
            var s = ctx.Strings;
            DistrictBuildStatus status = SolarRules.State(sim).Status;
            bool works = SolarRules.Working(sim);
            vm.Title = s.Get("solar.title");
            vm.Subtitle = status == DistrictBuildStatus.None ? s.Get("solar.plotLine") : status == DistrictBuildStatus.Building ? s.Get("solar.buildingLine") : works ? s.Get("solar.openLine", "pct", Cut(ctx)) : s.Get("solar.stoppedLine");
            vm.Icon = status == DistrictBuildStatus.Building ? "village_solar_site" : "village_solar_e";
            if (status == DistrictBuildStatus.None) Plan(ctx, vm);
            else if (status == DistrictBuildStatus.Building)
            {
                vm.Lines.Add(LineVm.Header(s.Get("station.hdrBuilding")));
                vm.Lines.Add(Row(ctx, "station.readyIn", ctx.Fmt.Duration(SolarRules.State(sim).ReadyAt - ctx.Now), Ready));
                vm.Lines.Add(Row(ctx, "solar.paid", Coins(ctx, SolarRules.State(sim).Share), Paid));
                vm.Lines.Add(Row(ctx, "solar.once", s.Get("solar.onceValue", "pct", Cut(ctx)), Cheaper));
                vm.Lines.Add(Row(ctx, "enlarge.upkeep", s.Get("solar.upkeepValue", "amount", Coins(ctx, SolarRules.Upkeep(sim))), Upkeep));
            }
            else Open(ctx, vm, works);
        }

        private static void Plan(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            SolarParkDef d = SolarRules.Def(sim);
            long share = SolarRules.Share(sim), cash = TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0, net = ElectionSheet.Net(sim, share);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrDoes")));
            LineVm cheaper = Row(ctx, "solar.cheaper", s.Get("solar.cheaperValue", "pct", Cut(ctx)), Cheaper);
            cheaper.Note = s.Get("solar.cheaperNote");
            vm.Lines.Add(cheaper);
            vm.Lines.Add(Row(ctx, "solar.youSave", s.Get("solar.aSeason", "amount", Coins(ctx, SavedAll(sim))), Saves));
            vm.Lines.Add(Row(ctx, "solar.spareFor", s.Get("solar.aSeason", "amount", Coins(ctx, Money.RoundToCoin(SolarRules.SpareOf(sim, SolarRules.SeasonUse(sim))))), Spare));
            vm.Lines.Add(Row(ctx, "solar.billsBring", s.Get("solar.less", "amount", Coins(ctx, BillsLess(sim))), Bills));
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrPlan")));
            vm.Lines.Add(Row(ctx, "solar.whole", Coins(ctx, SolarRules.Cost(sim)), Whole));
            vm.Lines.Add(Row(ctx, "station.share", s.Get("station.shareValue", "pct", SecondarySheet.Whole(ctx, d.Share), "amount", Coins(ctx, share)), Share));
            vm.Lines.Add(Row(ctx, "enlarge.ready", ctx.Fmt.Duration(d.BuildHours * 3600L), Ready));
            vm.Lines.Add(Row(ctx, "enlarge.upkeep", s.Get("solar.upkeepValue", "amount", Coins(ctx, SolarRules.Upkeep(sim))), Upkeep));
            bool grid = UtilityRules.Built(sim, UtilityDef.Grid);
            LineVm needs = Row(ctx, "solar.needs", s.Get(grid ? "solar.gridHave" : "solar.gridMissing"), Needs);
            if (!grid) { needs.Note = s.Get("solar.gridNote"); needs.NoteTone = Tone.Warn; }
            vm.Lines.Add(needs);
            foreach (LineVm l in vm.Lines) l.ValueRight = l.Note == null;
            if (!grid) { vm.Actions.Add(ActionVm.Open("grid", s.Get("solar.seeGrid"), new SheetRequest("Tile", UtilityRules.Def(sim, UtilityDef.Grid).Tile))); return; }
            ElectionSheet.Conduct(ctx, vm);
            DebtSheet.AddPayRows(ctx, vm, d.Work, share, cash < net ? UtilityRules.TopUp(sim, net) : 0); // from the Town a work this dear always offers its ways to pay
        }

        private static void Open(ViewContext ctx, SheetVm vm, bool works)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            SolarParkDef d = SolarRules.Def(sim);
            long spare = Money.RoundToCoin(SolarRules.SpareAhead(sim));
            if (!works) vm.Lines.Add(new LineVm(s.Get(UtilityRules.Condition(sim) < UtilityRules.Defs(sim).MinCondition ? "solar.stoppedUpkeep" : "solar.stoppedGrid"), null) { Banner = true, NoteTone = Tone.Warn });
            vm.Lines.Add(LineVm.Header(s.Get("solar.hdrPower")));
            vm.Lines.Add(Row(ctx, "solar.makes", s.Get("solar.worth", "amount", Coins(ctx, works ? SolarRules.Makes(sim) : 0)), Makes));
            long use = SolarRules.SeasonUse(sim);
            bool more = works && use > SolarRules.Makes(sim);
            LineVm used = Row(ctx, "solar.used", s.Get("solar.worth", "amount", Coins(ctx, Money.RoundToCoin(use))), Used);
            if (more) used.Note = s.Get("solar.usedMore");
            vm.Lines.Add(used);
            LineVm sold = Row(ctx, "solar.spare", s.Get("solar.toTown", "amount", Coins(ctx, spare)), Spare);
            sold.Note = more ? s.Get("solar.noSpare") : s.Get("solar.spareNote", "share", ctx.Fmt.Percent(d.SellShare));
            vm.Lines.Add(sold);
            vm.Lines.Add(LineVm.Header(s.Get("solar.hdrSaves")));
            List<SolarRules.Use> uses = SolarRules.Uses(sim);
            for (int i = 0; i < uses.Count; i++) vm.Lines.Add(new LineVm(Name(ctx, uses[i]), Coins(ctx, works ? Saving(sim, uses[i].Full) : 0), Why, User + i));
            vm.Lines.Add(new LineVm(s.Get(uses.Count == 0 ? "solar.nobody" : "solar.others"), null));
            vm.Lines.Add(LineVm.Header(s.Get("solar.hdrTown")));
            if (works) vm.Lines.Add(Row(ctx, "solar.homeBill", s.Get("solar.homeBillValue", "now", ctx.Fmt.Amount(BillRules.PowerPrice(sim)), "was", ctx.Fmt.Amount(HomeFull(sim))), HomeBill));
            vm.Lines.Add(Row(ctx, "solar.bills", s.Get("solar.less", "amount", Coins(ctx, works ? BillsLess(sim) : 0)), Bills));
            vm.Lines.Add(Row(ctx, "solar.spareBrings", s.Get("solar.more", "amount", Coins(ctx, spare)), Spare));
            vm.Lines.Add(Row(ctx, "solar.environment", works ? "+" + EnvironmentText(ctx) : "0", Environment));
            vm.Lines.Add(LineVm.Header(s.Get("solar.hdrPark")));
            vm.Lines.Add(Row(ctx, "enlarge.upkeep", s.Get("solar.upkeepValue", "amount", Coins(ctx, SolarRules.Upkeep(sim))), Upkeep));
            foreach (LineVm l in vm.Lines) l.ValueRight = l.Note == null;
            vm.Actions.Add(ActionVm.Open("budget", s.Get("civic.openBudget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)));
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after)
        {
            var s = ctx.Strings;
            vm.Title = s.Get("solar.cardTitle");
            vm.Subtitle = s.Get("civic.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), Coins(ctx, sim.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("station.cardRow"), "− " + Coins(ctx, sim.State.Treasury.Cash - after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), Coins(ctx, after.State.Treasury.Cash), total: true));
            vm.Note = s.Get("solar.cardNote", "days", ctx.Fmt.Integer((SolarRules.Def(sim).BuildHours + 23) / 24), "pct", Cut(ctx));
        }

        internal static void Guard(ViewContext ctx, ConfirmCardVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long added = SolarRules.Upkeep(sim), shortBy = TreasuryRules.ShortBy(sim, added + BillsLess(sim) - SolarRules.SpareOf(sim, SolarRules.SeasonUse(sim)));
            vm.Warning = s.Get("utility.guardAdds", "amount", Coins(ctx, added)) + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", Coins(ctx, shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }

        /// <summary>The treasury's row for the spare power, while it brings anything.</summary>
        internal static void Treasury(ViewContext ctx, List<LineVm> lines, long spare)
        {
            if (spare > 0) lines.Add(new LineVm(ctx.Strings.Get("solar.treasury"), Coins(ctx, spare), Why, Spare) { ValueRight = true, Note = ctx.Strings.Get("solar.treasuryNote") });
        }

        // ---- light after 20:00 (US-362, spec 049 §3.10) ----

        /// <summary>"Light after 20:00: about 200 coins a season, to the town", or null when these hours need none (or the town's power doesn't reach).</summary>
        internal static string LightNote(ViewContext ctx, Sim.Core.Business.Business b)
        {
            long light = Money.RoundToCoin(Sim.Core.Business.LightRules.Season(ctx.Sim, b));
            return light <= 0 ? null : ctx.Strings.Get("light.note", "amount", Coins(ctx, light));
        }

        /// <summary>What a night shift's light would add a season: its dark hours outside the business's own.</summary>
        internal static long NightLight(ViewContext ctx, Sim.Core.Business.Business b) { return Money.RoundToCoin(Sim.Core.Business.LightRules.NightSeason(ctx.Sim, b)); }

        /// <summary>A choice of hours says what its light costs a season; null for every choice where none of them would pay any.</summary>
        internal static string LightChoice(ViewContext ctx, Sim.Core.Business.Business b, int open, int close)
        {
            BusinessTypeDef t = Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, b);
            if (Sim.Core.Business.LightRules.PerHour(ctx.Sim, t, b.TileId) <= 0 || (Sim.Core.Business.LightRules.DarkHours(t, t.OpenHour, t.CloseHour) == 0 && Sim.Core.Business.LightRules.DarkHours(t, b.OpenHour, b.CloseHour) == 0)) return null;
            long light = Money.RoundToCoin(Sim.Core.Business.LightRules.Season(ctx.Sim, b, open, close));
            return light <= 0 ? ctx.Strings.Get("light.none") : ctx.Strings.Get("light.choice", "amount", ctx.Fmt.Amount(light));
        }
    }

    public static partial class WhyView
    {
        /// <summary>The title of a figure that is nothing while the park is stopped, or null for one that stays.</summary>
        private static string StoppedTitle(long id)
        {
            if (id >= SolarSheet.User) return "why.solar.saves.title";
            switch ((int)id)
            {
                case SolarSheet.Saves: return "why.solar.saves.title";
                case SolarSheet.Spare: return "why.solar.spare.title";
                case SolarSheet.Bills: return "why.solar.bills.title";
                case SolarSheet.Makes: return "why.solar.makes.title";
                case SolarSheet.Environment: return "why.solar.environment.title";
                default: return null;
            }
        }

        private static WhyVm SolarWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            SolarParkDef d = SolarRules.Def(sim);
            string cut = SolarSheet.Cut(ctx), sell = ctx.Fmt.Percent(d.SellShare);
            WhyVm vm;
            if (SolarRules.IsOpen(sim) && !SolarRules.Working(sim) && StoppedTitle(id) is string title) // stopped: nothing until it works again, as its row says
            {
                vm = New(ctx, title, id == SolarSheet.Environment ? "0" : Money(ctx, 0));
                Text(vm, ctx, "why.solar.stopped");
                return vm;
            }
            if (id >= SolarSheet.User)
            {
                List<SolarRules.Use> uses = SolarRules.Uses(sim);
                int at = (int)id - SolarSheet.User;
                if (at >= uses.Count) return New(ctx, "why.solar.saves.title", Money(ctx, 0));
                vm = New(ctx, "why.solar.saves.title", Money(ctx, SolarSheet.Saving(sim, uses[at].Full)));
                Row(vm, ctx, "why.solar.full", Money(ctx, uses[at].Full));
                Row(vm, ctx, "why.solar.cut", cut);
                Text(vm, ctx, uses[at].Light ? "why.solar.lightText" : uses[at].Pump > 0 ? "why.solar.pumpText" : "why.solar.machineText");
                return vm;
            }
            switch ((int)id)
            {
                case SolarSheet.Cheaper:
                    vm = New(ctx, "why.solar.cheaper.title", s.Get("solar.cheaperValue", "pct", cut));
                    Text(vm, ctx, "why.solar.cheaper.text");
                    return vm;
                case SolarSheet.Saves:
                    vm = New(ctx, "why.solar.saves.title", Money(ctx, SolarSheet.SavedAll(sim)));
                    foreach (SolarRules.Use u in SolarRules.Uses(sim)) vm.Rows.Add(new WhyRowVm(SolarSheet.Name(ctx, u), Money(ctx, SolarSheet.Saving(sim, u.Full))));
                    Text(vm, ctx, "why.solar.saves.text", "pct", cut);
                    return vm;
                case SolarSheet.Spare:
                    vm = New(ctx, "why.solar.spare.title", Money(ctx, SolarRules.SpareOf(sim, SolarRules.SeasonUse(sim))));
                    Row(vm, ctx, "solar.makes", Money(ctx, SolarRules.Makes(sim)));
                    Row(vm, ctx, "solar.used", Money(ctx, SolarRules.SeasonUse(sim)));
                    Row(vm, ctx, "why.solar.sells", sell);
                    Text(vm, ctx, "why.solar.spare.text");
                    return vm;
                case SolarSheet.Bills:
                    vm = New(ctx, "why.solar.bills.title", Money(ctx, SolarSheet.BillsLess(sim)));
                    Row(vm, ctx, "bill.townPower", Money(ctx, BillRules.Expected(sim).Power));
                    Row(vm, ctx, "why.solar.cut", cut);
                    Text(vm, ctx, "why.solar.bills.text");
                    return vm;
                case SolarSheet.Makes:
                    vm = New(ctx, "why.solar.makes.title", Money(ctx, SolarRules.Makes(sim)));
                    Text(vm, ctx, "why.solar.makes.text");
                    return vm;
                case SolarSheet.Used:
                    vm = New(ctx, "why.solar.used.title", Money(ctx, SolarRules.SeasonUse(sim)));
                    Row(vm, ctx, "why.solar.soFar", Money(ctx, sim.State.Township.PowerUsed));
                    foreach (SolarRules.Use u in SolarRules.Uses(sim)) vm.Rows.Add(new WhyRowVm(SolarSheet.Name(ctx, u), Money(ctx, u.Full)));
                    Text(vm, ctx, "why.solar.used.text");
                    return vm;
                case SolarSheet.HomeBill:
                    vm = New(ctx, "why.solar.home.title", Money(ctx, BillRules.PowerPrice(sim)));
                    Row(vm, ctx, "why.solar.fullBill", Money(ctx, SolarSheet.HomeFull(sim)));
                    Row(vm, ctx, "why.solar.cut", cut);
                    Text(vm, ctx, "why.solar.home.text");
                    return vm;
                case SolarSheet.Environment:
                    vm = New(ctx, "why.solar.environment.title", "+" + SolarSheet.EnvironmentText(ctx));
                    Text(vm, ctx, "why.solar.environment.text");
                    return vm;
                case SolarSheet.Whole:
                    vm = New(ctx, "why.solar.whole.title", Money(ctx, SolarRules.Cost(sim)));
                    Text(vm, ctx, "why.solar.whole.text");
                    return vm;
                case SolarSheet.Share:
                case SolarSheet.Paid:
                    vm = New(ctx, "why.solar.share.title", Money(ctx, id == SolarSheet.Paid ? SolarRules.State(sim).Share : SolarRules.Share(sim)));
                    Row(vm, ctx, "why.station.share.whole", Money(ctx, SolarRules.Cost(sim)));
                    Row(vm, ctx, "why.station.share.part", SecondarySheet.Whole(ctx, d.Share));
                    Text(vm, ctx, "why.solar.share.text");
                    return vm;
                case SolarSheet.Ready:
                    vm = New(ctx, "why.solar.ready.title", ctx.Fmt.Duration(SolarRules.State(sim).Status == DistrictBuildStatus.Building ? SolarRules.State(sim).ReadyAt - ctx.Now : d.BuildHours * 3600L));
                    Text(vm, ctx, "why.enlarge.ready.district");
                    return vm;
                case SolarSheet.Needs:
                    vm = New(ctx, "why.solar.needs.title", s.Get(UtilityRules.Built(sim, UtilityDef.Grid) ? "solar.gridHave" : "solar.gridMissing"));
                    Text(vm, ctx, "why.solar.needs.text");
                    return vm;
                default:
                    vm = New(ctx, "why.solar.upkeep.title", Money(ctx, SolarRules.Upkeep(sim)));
                    Row(vm, ctx, "why.civic.upkeep.base", Money(ctx, d.Upkeep));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.solar.upkeep.text");
                    return vm;
            }
        }

        private static WhyVm LightWhy(ViewContext ctx, long id)
        {
            Sim.Core.Business.Business b = BusinessOf(ctx, id);
            BusinessTypeDef t = Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, b);
            WhyVm vm = New(ctx, "why.light.title", Money(ctx, Sim.Core.Business.LightRules.Season(ctx.Sim, b)));
            LightRows(ctx, vm, b, t);
            return vm;
        }

        /// <summary>The light's rows in a *Why?*: an hour's price, the dark hours a day, the season.</summary>
        private static void LightRows(ViewContext ctx, WhyVm vm, Sim.Core.Business.Business b, BusinessTypeDef t, bool season = false)
        {
            long hour = Sim.Core.Business.LightRules.PerHour(ctx.Sim, t, b.TileId);
            if (hour <= 0) return;
            Row(vm, ctx, "why.light.hour", Money(ctx, hour));
            long days = ctx.Sim.Clock.DaysPerSeason;
            Row(vm, ctx, "why.light.hours", ctx.Fmt.Integer(Sim.Core.Business.LightRules.Season(ctx.Sim, b) / (hour * days))); // a night shift's hours beside its own
            Row(vm, ctx, "why.fodder.days", ctx.Fmt.Integer(days));
            if (season) Row(vm, ctx, "why.light.season", Money(ctx, Sim.Core.Business.LightRules.Season(ctx.Sim, b)));
            Text(vm, ctx, "why.light.text");
        }
    }
}
