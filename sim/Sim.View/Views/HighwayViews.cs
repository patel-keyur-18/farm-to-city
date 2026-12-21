using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The highway junction on screen (spec 040 §3.5, §7, US-309, Preview 31): its row in the council hall, its sheet (opened by tapping the highway acre), the build card, and the *Why?*
    /// behind every figure (the <see cref="Why"/> source). The junction stands on two acres: a gantry across the highway and a truck terminal on the link road's last acre.
    /// </summary>
    public static class HighwaySheet
    {
        public const string Why = "highway";
        public const int Cost = 1, Carting = 2, Gain = 3, Fee = 4, Status = 5, Earned = 6;

        private static bool On(Simulation sim) { return HighwayRules.Def(sim) != null && TownshipRules.TownReached(sim) && TreasuryRules.IsOpen(sim); }

        private static string Rate(ViewContext ctx, Fixed perKg) { return ctx.Fmt.PricePerKg(perKg); }

        /// <summary>What carting costs a kg now and what it would be with the junction, both with the main road's condition.</summary>
        private static void CartingNow(ViewContext ctx, out string now, out string with)
        {
            Simulation sim = ctx.Sim;
            Fixed? tier = sim.Config.Game.Market.Region.CostOfTier(HighwayRules.Def(sim).Tier);
            now = Rate(ctx, RoadRules.TransportPerKg(sim));
            with = Rate(ctx, tier.Value * RoadWayRules.TraderFactor(sim));
        }

        // ---- the council hall's row ----

        internal static void HallSection(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!On(sim)) return;
            var s = ctx.Strings;
            HighwayDef d = HighwayRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("highway.hallHeader")));
            string detail;
            CartingNow(ctx, out string now, out string with);
            switch (HighwayRules.Status(sim))
            {
                case JunctionStatus.Building: detail = s.Get("highway.hallBuilding", "time", ctx.Fmt.Duration(System.Math.Max(0, HighwayRules.State(sim).JunctionReadyAt - sim.State.Clock.SimTime))); break;
                case JunctionStatus.Built: detail = s.Get("highway.hallBuilt", "to", now); break;
                default:
                    detail = HighwayRules.CanCommission(sim) == RejectReason.MainRoadNotPaved ? s.Get("highway.hallNeedsRoad")
                        : s.Get("highway.hallOffered", "cost", ctx.Fmt.Coins(HighwayRules.Cost(sim)), "days", ctx.Fmt.Integer(d.Days), "to", with);
                    break;
            }
            var line = new LineVm(s.Get("highway.title"), detail, Why, Cost) { Icon = "highway_gantry" };
            line.Action = ActionVm.Open("highway", s.Get("roadway.open"), new SheetRequest("Tile", d.Tile));
            vm.Lines.Add(line);
        }

        /// <summary>One line on the main road's last acre pointing at the junction.</summary>
        internal static void MainRoadRow(ViewContext ctx, SheetVm vm, int tile)
        {
            Simulation sim = ctx.Sim;
            if (!On(sim) || tile != HighwayRules.Def(sim).TerminalTile) return;
            var s = ctx.Strings;
            var line = new LineVm(s.Get("highway.title"), HighwayRules.Status(sim) == JunctionStatus.Built ? s.Get("highway.stateBuilt") : HighwayRules.Status(sim) == JunctionStatus.Building ? s.Get("highway.stateBuilding") : s.Get("highway.stateOffered"), Why, Status) { Icon = "highway_gantry" };
            line.Action = ActionVm.Open("highway", s.Get("roadway.open"), new SheetRequest("Tile", HighwayRules.Def(sim).Tile));
            vm.Lines.Add(line);
        }

        // ---- the junction's sheet ----

        /// <summary>The highway acre's sheet when the town can reach the junction; false leaves the plain highway sheet.</summary>
        internal static bool Fill(ViewContext ctx, SheetVm vm, int tile)
        {
            Simulation sim = ctx.Sim;
            if (!On(sim) || tile != HighwayRules.Def(sim).Tile) return false;
            var s = ctx.Strings;
            HighwayDef d = HighwayRules.Def(sim);
            JunctionStatus status = HighwayRules.Status(sim);
            vm.Icon = "highway_gantry";
            vm.Title = s.Get("highway.title");
            CartingNow(ctx, out string now, out string with);
            long fee = HighwayRules.Fee(sim);
            if (status == JunctionStatus.Built)
            {
                vm.Subtitle = s.Get("highway.subBuilt");
                vm.Lines.Add(new LineVm(s.Get("highway.status"), s.Get("highway.statusBuilt"), Why, Status) { NoteTone = Tone.Good });
                vm.Lines.Add(new LineVm(s.Get("highway.carting"), s.Get("highway.cartingNow", "to", now), Why, Carting) { NoteTone = Tone.Good });
                RoadsDef roads = RoadWayRules.Def(sim);
                if (roads != null && RoadWayRules.Condition(sim, 0) != RoadCondition.Paved)
                    vm.Lines.Add(new LineVm(s.Get("highway.worn", "state", s.Get("road.condition." + (int)RoadWayRules.Condition(sim, 0)).ToLowerInvariant()), null) { Banner = true, NoteTone = Tone.Warn });
                vm.Lines.Add(new LineVm(s.Get("highway.feesLast"), ctx.Fmt.Coins(LastFees(sim)), Why, Fee));
                vm.Lines.Add(new LineVm(s.Get("highway.earnedLast"), ctx.Fmt.Coins(RoadRules.State(sim).EarnedLast), Why, Earned));
                vm.Lines.Add(new LineVm(s.Get("highway.keepNote"), null));
                return true;
            }
            if (status == JunctionStatus.Building)
            {
                PoliticsState st = HighwayRules.State(sim);
                long total = st.JunctionReadyAt - st.JunctionStartedAt, left = System.Math.Max(0, st.JunctionReadyAt - sim.State.Clock.SimTime);
                vm.Subtitle = s.Get("highway.subBuilding");
                vm.Lines.Add(new LineVm(s.Get("highway.status"), s.Get("highway.statusBuilding"), Why, Status));
                var bar = new LineVm(s.Get("highway.readyIn", "time", ctx.Fmt.Duration(left)), null) { Meter = total <= 0 ? 100 : (int)(100 * (total - left) / total) };
                vm.Lines.Add(bar);
                vm.Lines.Add(new LineVm(s.Get("highway.paid"), ctx.Fmt.Coins(st.JunctionCost), Why, Cost));
                vm.Lines.Add(new LineVm(s.Get("highway.whenStands"), s.Get("highway.whenValue", "to", with, "fee", ctx.Fmt.Coins(fee)), Why, Carting) { NoteTone = Tone.Good });
                vm.Lines.Add(new LineVm(s.Get("highway.untilNote", "now", now), null));
                return true;
            }
            vm.Subtitle = s.Get("highway.subOffered", "days", ctx.Fmt.Integer(d.Days));
            long cost = HighwayRules.Cost(sim);
            ElectionSheet.Conduct(ctx, vm);
            vm.Lines.Add(new LineVm(s.Get("highway.share"), ctx.Fmt.Coins(cost), Why, Cost));
            vm.Lines.Add(new LineVm(s.Get("highway.carting"), s.Get("highway.cartingValue", "from", now, "to", with), Why, Carting) { NoteTone = Tone.Good });
            vm.Lines.Add(new LineVm(s.Get("highway.gain"), s.Get("highway.gainValue", "amount", ctx.Fmt.Coins(HighwayRules.Gain(sim))), Why, Gain) { NoteTone = Tone.Good });
            vm.Lines.Add(new LineVm(s.Get("highway.fees"), s.Get("highway.feesValue", "amount", ctx.Fmt.Coins(fee)), Why, Fee));
            RejectReason why = HighwayRules.CanCommission(sim);
            if (why != RejectReason.None)
            {
                vm.Lines.Add(new LineVm(ctx.Reject(why), null) { Banner = true, NoteTone = Tone.Warn });
                vm.Actions.Add(new ActionVm("commission", s.Get("debt.build"), null, ActionKind.Primary, false, null, null, null));
                return true;
            }
            long cash = sim.State.Treasury.Cash;
            string work = d.Work;
            ConflictSheet.ShareRows(ctx, vm, work); // spec 041 §3.9: your gain a season ÷ (your gain + the terminal fees)
            if (DebtSheet.Offers(sim, cost) || ElectionRules.InOpposition(sim)) DebtSheet.AddPayRows(ctx, vm, work, cost, cash < ElectionSheet.Net(sim, cost) ? UtilityRules.TopUp(sim, ElectionSheet.Net(sim, cost)) : 0, arg => new SheetRequest("Tile", tile, arg));
            else vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get("debt.build"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(cost)), ActionKind.Primary, at => new CommissionWorks(at, work)));
            vm.Lines.Add(new LineVm(s.Get("highway.note"), null));
            return true;
        }

        private static long LastFees(Simulation sim)
        {
            var reports = TreasuryRules.State(sim).Reports;
            return reports.Count == 0 ? 0 : -reports[reports.Count - 1].Balance(Sim.Core.Finance.Account.TerminalFees);
        }

        // ---- the build card ----

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, CommissionWorks works)
        {
            var s = ctx.Strings;
            HighwayDef d = HighwayRules.Def(sim);
            vm.Title = s.Get("highway.cardTitle");
            vm.Subtitle = s.Get("highway.cardSub");
            CartingNow(ctx, out string now, out string with);
            vm.Rows.Add(new ConfirmRowVm(s.Get("highway.cardPays"), ctx.Fmt.Coins(HighwayRules.Cost(sim))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("highway.cardHold"), ctx.Fmt.Coins(after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("highway.cardCarting"), s.Get("highway.cartingValue", "from", now, "to", with)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("highway.gain"), s.Get("highway.gainValue", "amount", ctx.Fmt.Coins(HighwayRules.Gain(sim)))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("highway.cardFees"), s.Get("highway.cardFeesValue", "amount", ctx.Fmt.Coins(HighwayRules.Fee(sim))), total: true));
            vm.Warning = Warning(ctx);
            vm.Reassure = false;
        }

        /// <summary>The card's warning: the district starts at once and there is no undoing it.</summary>
        internal static string Warning(ViewContext ctx) { return ctx.Strings.Get("highway.cardWarn", "days", ctx.Fmt.Integer(HighwayRules.Def(ctx.Sim).Days)); }
    }

    public static partial class WhyView
    {
        private static WhyVm HighwayWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HighwayDef d = HighwayRules.Def(sim);
            Fixed? tier = sim.Config.Game.Market.Region.CostOfTier(d.Tier);
            switch ((int)id)
            {
                case HighwaySheet.Cost:
                {
                    WhyVm vm = New(ctx, "why.highway.cost.title", Money(ctx, HighwayRules.Cost(sim)));
                    Row(vm, ctx, "why.highway.cost.base", Money(ctx, BaseOf(sim, d.Work)));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.highway.cost.text", "days", ctx.Fmt.Integer(d.Days));
                    return vm;
                }
                case HighwaySheet.Carting:
                {
                    WhyVm vm = New(ctx, "why.highway.carting.title", null);
                    Row(vm, ctx, "why.highway.carting.track", ctx.Fmt.PricePerKg(sim.Config.Game.Market.Region.TransportCostPerKg));
                    Row(vm, ctx, "why.highway.carting.road", ctx.Fmt.PricePerKg(sim.Config.Game.Market.Region.CostOfTier(RoadRules.Def(sim).Tier).Value));
                    Row(vm, ctx, "why.highway.carting.highway", ctx.Fmt.PricePerKg(tier.Value));
                    Row(vm, ctx, "why.highway.carting.condition", Effect(ctx, RoadWayRules.TraderFactor(sim)));
                    Text(vm, ctx, "why.highway.carting.text");
                    return vm;
                }
                case HighwaySheet.Gain:
                {
                    WhyVm vm = New(ctx, "why.highway.gain.title", Money(ctx, HighwayRules.Gain(sim)));
                    Row(vm, ctx, "why.highway.gain.last", Money(ctx, RoadRules.State(sim)?.EarnedLast ?? 0));
                    Text(vm, ctx, "why.highway.gain.text");
                    return vm;
                }
                case HighwaySheet.Fee:
                {
                    WhyVm vm = New(ctx, "why.highway.fee.title", Money(ctx, HighwayRules.Fee(sim)));
                    Row(vm, ctx, "why.highway.fee.base", Money(ctx, d.TerminalFee));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.highway.fee.text");
                    return vm;
                }
                case HighwaySheet.Earned:
                {
                    WhyVm vm = New(ctx, "why.highway.earned.title", Money(ctx, RoadRules.State(sim)?.EarnedLast ?? 0));
                    Text(vm, ctx, "why.highway.earned.text");
                    return vm;
                }
                default:
                {
                    WhyVm vm = New(ctx, "why.highway.status.title", null);
                    Text(vm, ctx, "why.highway.status.text");
                    return vm;
                }
            }
        }
    }
}
