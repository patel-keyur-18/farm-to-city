using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The police station's and the fire station's sheets on their plots (spec 043 §3.1, US-314, Preview 42, ADR 0270): the plan and the commission
    /// from the town's cash, what is happening while the district builds, then the staff, what it does and its reach. Every number has a *Why?*
    /// (source <c>station</c>, id = station × 100 + row).
    /// </summary>
    public static class StationSheet
    {
        public const string Why = "station";
        internal static readonly string[] Ids = { "police", "fire" };

        /// <summary>A row's *Why?* id.</summary>
        public const int Builds = 0, Share = 1, Serve = 2, Upkeep = 3, Effect = 4, Reach = 5, Watchman = 6, Cash = 7, Ready = 8, Paid = 9, Serves = 10, Crime = 11, Safety = 12, Tower = 13, Out = 14;

        /// <summary>The station whose plot is <paramref name="kind"/>, or -1.</summary>
        public static int OfPlot(string kind) { return kind == "police_plot" ? StationRules.Police : kind == "fire_plot" ? StationRules.Fire : -1; }

        private static string K(int i, string part) { return "station." + Ids[i] + "." + part; }

        private static LineVm Row(ViewContext ctx, int i, string key, string value, int row) { return new LineVm(ctx.Strings.Get(key), value, Why, i * 100 + row); }

        /// <summary>The wages of the watchmen in post, or of one when a post stands empty: the police station saves them (the posts stay as its outposts, ADR 0380).</summary>
        internal static long WatchmanSaved(Simulation sim)
        {
            return CivicRules.Built(sim, CivicDef.Watchman) ? CivicRules.Wage(sim, CivicDef.Watchman) * System.Math.Max(1, WatchPostRules.Staffed(sim)) : 0;
        }

        /// <summary>A share of book value as a per cent, "7.5%".</summary>
        internal static string Damage(ViewContext ctx, Fixed share) { return ctx.Fmt.Percent(share); }

        /// <summary>The fire's damage with the station at full strength, and with the water tower's factor on top.</summary>
        internal static Fixed WithTower(Simulation sim, Fixed damage) { return damage * sim.Config.Game.Events.FireDef.TowerFactor; }

        private static void Buildings(Simulation sim, out int reached, out int all)
        {
            reached = all = 0;
            foreach (Sim.Core.Land.Building b in sim.State.Land.Buildings)
                if (b.TileId >= 0) { all++; if (StationRules.Covered(sim, StationRules.Fire, b.TileId)) reached++; }
            if (sim.State.Businesses != null)
                foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                    if (b.Status == Sim.Core.Business.BusinessStatus.Open && b.TileId >= 0) { all++; if (StationRules.Covered(sim, StationRules.Fire, b.TileId)) reached++; }
        }

        private static int HomesInReach(Simulation sim)
        {
            int n = 0;
            foreach (Household x in sim.State.Citizens.Households)
            {
                Sim.Core.Land.Building b = sim.State.Land.FindBuilding(x.HomeId);
                if (b == null || StationRules.Covered(sim, StationRules.Police, b.TileId)) n++;
            }
            return n;
        }

        internal static void Fill(ViewContext ctx, SheetVm vm, int i)
        {
            Simulation sim = ctx.Sim;
            if (!StationRules.On(sim) || !TownshipRules.TownReached(sim)) return; // before the Town it is a kept plot
            var s = ctx.Strings;
            DistrictBuildStatus status = StationRules.Status(sim, i);
            vm.Title = s.Get(K(i, status == DistrictBuildStatus.None ? "plotTitle" : "title"));
            vm.Subtitle = s.Get(K(i, status == DistrictBuildStatus.None ? "plotLine" : status == DistrictBuildStatus.Building ? "buildingLine" : "openLine"));
            vm.Icon = status == DistrictBuildStatus.None ? "place_" + Ids[i] + "_plot" : status == DistrictBuildStatus.Building ? "village_" + Ids[i] + "_building_e" : "village_" + Ids[i] + "_e";
            if (status == DistrictBuildStatus.None) Plot(ctx, vm, i);
            else if (status == DistrictBuildStatus.Building) Building(ctx, vm, i);
            else Open(ctx, vm, i);
        }

        private static void Plot(ViewContext ctx, SheetVm vm, int i)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            StationDef d = StationRules.Def(sim, i);
            long share = StationRules.Share(sim, i);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrPlan")));
            vm.Lines.Add(Row(ctx, i, "station.builds", s.Get("station.buildsValue", "cost", ctx.Fmt.Coins(StationRules.Cost(sim, i))), Builds));
            vm.Lines.Add(Row(ctx, i, "station.share", s.Get("station.shareValue", "pct", SecondarySheet.Whole(ctx, d.Share), "amount", ctx.Fmt.Coins(share)), Share));
            vm.Lines.Add(Row(ctx, i, "station.serve", s.Get(K(i, "serveValue"), "n", ctx.Fmt.Integer(d.Staff)), Serve));
            vm.Lines.Add(Row(ctx, i, "station.upkeep", s.Get("station.upkeepValue", "amount", ctx.Fmt.Coins(StationRules.Upkeep(sim, i))), Upkeep));
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrDoes")));
            if (i == StationRules.Police)
            {
                vm.Lines.Add(Row(ctx, i, K(i, "effect"), s.Get(K(i, "effectValue"), "n", Points(ctx, d.Gain), "w", Points(ctx, CivicRules.Def(sim, CivicDef.Watchman).Gain)), Effect));
                vm.Lines.Add(Row(ctx, i, "station.reach", s.Get(K(i, "reachPlan"), "m", ctx.Fmt.Integer(d.Reach), "cap", ctx.Fmt.Integer(StationRules.Capacity(sim, i))), Reach));
                long saved = WatchmanSaved(sim);
                vm.Lines.Add(Row(ctx, i, "station.watchman", saved > 0 ? s.Get("station.watchmanSaves", "amount", ctx.Fmt.Coins(saved)) : s.Get("station.watchmanNone"), Watchman));
                if (saved > 0) vm.Lines[vm.Lines.Count - 1].Note = s.Get("station.watchmanOutposts");
            }
            else
            {
                Fixed full = sim.Config.Game.Events.FireDef.DamageShare;
                vm.Lines.Add(Row(ctx, i, K(i, "effect"), s.Get(K(i, "effectValue"), "with", Damage(ctx, d.DamageShare), "without", Damage(ctx, full)), Effect));
                if (UtilityRules.Built(sim, UtilityDef.Tower)) vm.Lines.Add(Row(ctx, i, "station.tower", Damage(ctx, WithTower(sim, d.DamageShare)), Tower));
                Buildings(sim, out int reached, out int all);
                vm.Lines.Add(Row(ctx, i, "station.reach", s.Get(K(i, "reachValue"), "m", ctx.Fmt.Integer(d.Reach), "in", ctx.Fmt.Integer(reached), "of", ctx.Fmt.Integer(all)), Reach));
            }
            long cash = TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0, net = ElectionSheet.Net(sim, share); // a regional grant pays first (spec 041 §3.4)
            bool poor = cash < net;
            string work = d.Work;
            ElectionSheet.Conduct(ctx, vm);
            if (DebtSheet.Offers(sim, share)) // a big work offers its ways to pay (spec 040 §3.1), the town's own cash among them
            {
                LineVm town = Row(ctx, i, "civic.cash", ctx.Fmt.Coins(cash), Cash);
                if (poor) town.NoteTone = Tone.Warn;
                vm.Lines.Add(town);
                DebtSheet.AddPayRows(ctx, vm, work, share, poor ? UtilityRules.TopUp(sim, net) : 0);
                return;
            }
            if (poor)
            {
                LineVm town = Row(ctx, i, "civic.cash", ctx.Fmt.Coins(cash), Cash);
                town.NoteTone = Tone.Warn;
                vm.Lines.Add(town);
                vm.Lines.Add(new LineVm(s.Get("civic.poorNote"), null));
                vm.Actions.Add(new ActionVm("commission", s.Get("station.commission"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(share)), ActionKind.Primary, false,
                    s.Get("civic.poorReason", "cash", ctx.Fmt.Coins(cash), "cost", ctx.Fmt.Coins(share)), at => new CommissionWorks(at, work)));
            }
            else vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get("station.commission"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(share)), ActionKind.Primary, at => new CommissionWorks(at, work)));
        }

        /// <summary>A share of 100 crime points, "80".</summary>
        internal static string Points(ViewContext ctx, Fixed gain) { return ctx.Fmt.Integer((gain * Fixed.FromInt(100)).RoundToLong()); }

        private static void Building(ViewContext ctx, SheetVm vm, int i)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            StationDef d = StationRules.Def(sim, i);
            DistrictBuildState st = StationRules.State(sim, i);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrBuilding")));
            vm.Lines.Add(Row(ctx, i, "station.readyIn", ctx.Fmt.Duration(st.ReadyAt - ctx.Now), Ready));
            vm.Lines.Add(Row(ctx, i, "station.paidBy", s.Get("station.paidByTown", "amount", ctx.Fmt.Coins(st.Share)), Paid));
            vm.Lines.Add(Row(ctx, i, "station.willServe", s.Get(K(i, "willServeValue"), "n", ctx.Fmt.Integer(d.Staff)), Serve));
            vm.Lines.Add(Row(ctx, i, "station.upkeepOnce", s.Get("station.upkeepValue", "amount", ctx.Fmt.Coins(StationRules.Upkeep(sim, i))), Upkeep));
            if (i == StationRules.Police && CivicRules.Built(sim, CivicDef.Watchman)) vm.Lines.Add(Row(ctx, i, "station.until", s.Get("station.untilWatchman"), Watchman));
        }

        private static void Open(ViewContext ctx, SheetVm vm, int i)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            StationDef d = StationRules.Def(sim, i);
            Fixed condition = CivicRules.Condition(sim);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrStation")));
            vm.Lines.Add(Row(ctx, i, K(i, "staff"), s.Get("station.staffValue", "n", ctx.Fmt.Integer(d.Staff)), Serve));
            LineVm up = Row(ctx, i, "station.upkeep", s.Get("station.upkeepNow", "amount", ctx.Fmt.Coins(StationRules.Upkeep(sim, i))), Upkeep);
            if (condition < Fixed.One) { up.Note = s.Get("station.underfunded", "pct", ctx.Fmt.Percent(condition)); up.NoteTone = condition < Fixed.Parse("0.5") ? Tone.Warn : Tone.Plain; }
            vm.Lines.Add(up);
            if (i == StationRules.Police)
            {
                int posts = WatchPostRules.Built(sim);
                vm.Lines.Add(Row(ctx, i, "station.reach", s.Get(posts == 0 ? "civic.reachValue" : "watch.stationReach", "posts", s.Plural("watch.outposts", posts), "r", ctx.Fmt.Integer(CivicRules.Def(sim, CivicDef.Watchman).Reach), "m", ctx.Fmt.Integer(d.Reach), "in", ctx.Fmt.Integer(HomesInReach(sim)), "of", ctx.Fmt.Integer(sim.State.Citizens.Households.Count)), Reach));
                vm.Lines.Add(Row(ctx, i, "station.serves", s.Get("station.servesValue", "n", ctx.Fmt.Integer(ClinicRules.Served(sim)), "cap", ctx.Fmt.Integer(StationRules.Capacity(sim, i))), Serves));
                vm.Lines.Add(LineVm.Header(s.Get("station.hdrDoes")));
                if (TownLifeRules.Known(sim))
                {
                    vm.Lines.Add(Row(ctx, i, "station.crime", s.Get("station.crimeValue", "now", ctx.Fmt.Integer(TownLifeRules.CrimeTown(sim).RoundToLong()), "without", ctx.Fmt.Integer(TownLifeRules.State(sim).Crime.RoundToLong())), Crime));
                    vm.Lines.Add(Row(ctx, i, "station.safety", ctx.Fmt.Percent(CivicRules.SafetyTown(sim)), Safety));
                }
                WatchPostSheet.Section(ctx, vm, -1);
                TrafficPoliceViews.Station(ctx, vm);
            }
            else
            {
                Buildings(sim, out int reached, out int all);
                Fixed full = sim.Config.Game.Events.FireDef.DamageShare, near = StationRules.FireDamage(sim, d.Tile, full);
                vm.Lines.Add(Row(ctx, i, "station.reach", s.Get(K(i, "reachValue"), "m", ctx.Fmt.Integer(d.Reach), "in", ctx.Fmt.Integer(reached), "of", ctx.Fmt.Integer(all)), Reach));
                vm.Lines.Add(LineVm.Header(s.Get("station.hdrDoes")));
                vm.Lines.Add(Row(ctx, i, K(i, "effect"), s.Get(K(i, "effectValue"), "with", Damage(ctx, near), "without", Damage(ctx, full)), Effect));
                if (UtilityRules.Built(sim, UtilityDef.Tower)) vm.Lines.Add(Row(ctx, i, "station.tower", Damage(ctx, WithTower(sim, near)), Tower));
                if (all > reached) vm.Lines.Add(Row(ctx, i, "station.out", s.Plural("station.outValue", all - reached, "pct", Damage(ctx, full)), Out));
            }
            vm.Actions.Add(ActionVm.Open("budget", s.Get("civic.openBudget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)));
            vm.Actions.Add(ActionVm.Open("reach", s.Get("station.showReach"), new SheetRequest("Overlay", (long)OverlayKind.Coverage)));
        }

        /// <summary>The commission card: the town's cash now and after, what the district does, and the budget guard.</summary>
        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, int i)
        {
            var s = ctx.Strings;
            StationDef d = StationRules.Def(sim, i);
            vm.Title = s.Get(K(i, "cardTitle"));
            vm.Subtitle = s.Get("civic.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), ctx.Fmt.Coins(sim.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("station.cardRow"), "− " + ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
            vm.Note = s.Get(K(i, "cardNote"), "days", ctx.Fmt.Integer((d.BuildHours + 23) / 24), "n", ctx.Fmt.Integer(d.Staff));
        }

        /// <summary>The budget guard: what the station adds to Safety a season, less the watchman's saved, and whether the town would be short.</summary>
        internal static void Guard(ViewContext ctx, ConfirmCardVm vm, int i)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long added = StationRules.Upkeep(sim, i), saved = i == StationRules.Police ? WatchmanSaved(sim) : 0, shortBy = TreasuryRules.ShortBy(sim, added - saved);
            vm.Warning = (saved > 0 ? s.Get("station.guardSwap", "amount", ctx.Fmt.Coins(added), "saved", ctx.Fmt.Coins(saved)) : s.Get("civic.guardAdds", "amount", ctx.Fmt.Coins(added)))
                + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", ctx.Fmt.Coins(shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }
    }

    public static partial class WhyView
    {
        private static WhyVm StationWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int i = (int)(id / 100), row = (int)(id % 100);
            StationDef d = StationRules.Def(sim, i);
            string name = s.Get("station." + StationSheet.Ids[i] + ".title");
            Fixed full = sim.Config.Game.Events.FireDef.DamageShare;
            WhyVm vm;
            switch (row)
            {
                case StationSheet.Builds:
                    vm = New(ctx, "why.station.builds.title", Money(ctx, StationRules.Cost(sim, i)));
                    Row(vm, ctx, "why.station.base", Money(ctx, d.Cost));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.station.builds.text");
                    return vm;
                case StationSheet.Share:
                case StationSheet.Paid:
                    bool paid = row == StationSheet.Paid;
                    vm = New(ctx, "why.station.share.title", Money(ctx, paid ? StationRules.State(sim, i).Share : StationRules.Share(sim, i)));
                    Row(vm, ctx, "why.station.share.whole", Money(ctx, StationRules.Cost(sim, i)));
                    Row(vm, ctx, "why.station.share.part", SecondarySheet.Whole(ctx, d.Share));
                    Text(vm, ctx, "why.station.share.text");
                    return vm;
                case StationSheet.Serve:
                    vm = New(ctx, "why.station.serve.title", ctx.Fmt.Integer(d.Staff));
                    Text(vm, ctx, "why.station.serve.text");
                    return vm;
                case StationSheet.Upkeep:
                    vm = New(ctx, "why.station.upkeep.title", Money(ctx, StationRules.Upkeep(sim, i)));
                    Row(vm, ctx, "why.station.base", Money(ctx, d.Upkeep));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.station.upkeep.text");
                    return vm;
                case StationSheet.Effect:
                    if (i == StationRules.Fire) return FireWhy(ctx, "why.station.fire.title");
                    vm = New(ctx, "why.station.police.title", StationSheet.Points(ctx, d.Gain));
                    Text(vm, ctx, "why.station.police.text", "n", StationSheet.Points(ctx, d.Gain), "w", StationSheet.Points(ctx, CivicRules.Def(sim, CivicDef.Watchman).Gain));
                    return vm;
                case StationSheet.Tower:
                case StationSheet.Out:
                    return FireWhy(ctx, "why.station.fire.title");
                case StationSheet.Reach:
                    vm = New(ctx, "why.station.reach.title", s.Get("civic.reachShort", "m", ctx.Fmt.Integer(d.Reach)));
                    Text(vm, ctx, "why.station." + StationSheet.Ids[i] + "Reach.text", "m", ctx.Fmt.Integer(d.Reach), "cap", ctx.Fmt.Integer(StationRules.Capacity(sim, i)));
                    return vm;
                case StationSheet.Watchman:
                    vm = New(ctx, "why.station.watchman.title", Money(ctx, StationSheet.WatchmanSaved(sim)));
                    Text(vm, ctx, "why.station.watchman.text");
                    return vm;
                case StationSheet.Cash:
                    vm = New(ctx, "why.civic.cash.title", Money(ctx, sim.State.Treasury.Cash));
                    Text(vm, ctx, "why.civic.cash.text");
                    return vm;
                case StationSheet.Ready:
                    vm = New(ctx, "why.station.ready.title", ctx.Fmt.Duration(StationRules.State(sim, i).ReadyAt - ctx.Now));
                    Row(vm, ctx, "why.station.ready.hours", ctx.Fmt.Integer(d.BuildHours));
                    Text(vm, ctx, "why.station.ready.text");
                    return vm;
                case StationSheet.Serves:
                    vm = New(ctx, "why.station.serves.title", ctx.Fmt.Integer(ClinicRules.Served(sim)));
                    Row(vm, ctx, "why.station.serves.cap", ctx.Fmt.Integer(StationRules.Capacity(sim, i)));
                    Text(vm, ctx, "why.station.serves.text");
                    return vm;
                case StationSheet.Crime:
                case StationSheet.Safety:
                    return PolicedCrimeWhy(ctx);
                default:
                    vm = New(ctx, "why.station.serve.title", name);
                    Text(vm, ctx, "why.station.serve.text");
                    return vm;
            }
        }

        private static WhyVm FireWhy(ViewContext ctx, string title)
        {
            Simulation sim = ctx.Sim;
            StationDef d = StationRules.Def(sim, StationRules.Fire);
            Fixed full = sim.Config.Game.Events.FireDef.DamageShare, near = StationRules.IsOpen(sim, StationRules.Fire) ? StationRules.FireDamage(sim, d.Tile, full) : d.DamageShare;
            WhyVm vm = New(ctx, title, StationSheet.Damage(ctx, near));
            Row(vm, ctx, "why.station.fire.without", StationSheet.Damage(ctx, full));
            Row(vm, ctx, "why.station.fire.with", StationSheet.Damage(ctx, near));
            Row(vm, ctx, "why.station.fire.tower", StationSheet.Damage(ctx, StationSheet.WithTower(sim, near)));
            Text(vm, ctx, "why.station.fire.text", "m", ctx.Fmt.Integer(d.Reach));
            return vm;
        }

        private static WhyVm PolicedCrimeWhy(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            TownDefs t = sim.Config.Game.Town;
            Fixed crime = TownLifeRules.State(sim).Crime, left = TownLifeRules.CrimeTown(sim);
            WhyVm vm = New(ctx, "why.station.crime.title", ctx.Fmt.Integer(left.RoundToLong()));
            Row(vm, ctx, "why.station.crime.town", ctx.Fmt.Integer(crime.RoundToLong()));
            Row(vm, ctx, "why.station.crime.size", "+" + ctx.Fmt.Integer(TownLifeRules.CrimeOfSize(sim)));
            Row(vm, ctx, "why.station.crime.off", "− " + ctx.Fmt.Integer((crime - left).RoundToLong()));
            Text(vm, ctx, "why.station.crime.text", "per", ctx.Fmt.Integer(t.CrimeSizePer), "above", ctx.Fmt.Integer(t.CrimeSizeAbove), "max", ctx.Fmt.Integer(t.CrimeSizeMax));
            return vm;
        }
    }
}
