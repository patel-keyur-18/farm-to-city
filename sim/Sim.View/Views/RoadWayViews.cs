using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The six roads on screen (spec 039, US-306, Preview 13): a road's sheet (opened from the council hall's list or by tapping any acre of the road), the pave and repair
    /// cards and the *Why?* behind every figure (the <see cref="Why"/> source, id = road × 10 + row).
    /// </summary>
    public static class RoadWayViews
    {
        public const string Why = "roadway";

        public const int Cost = 1, Share = 2, Upkeep = 3, Renewal = 4, Condition = 5, Land = 6, Trader = 7;

        /// <summary>A road's name ("Village lane").</summary>
        public static string Name(ViewContext ctx, int road)
        {
            var def = RoadWayRules.Def(ctx.Sim);
            return def == null || road < 0 || road >= def.Roads.Count ? "" : ctx.Strings.Get(def.Roads[road].NameKey);
        }

        /// <summary>Where a road stands, in a word: the condition when paved, else what is happening or what it is today.</summary>
        public static string State(ViewContext ctx, int road)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            RoadWayState w = RoadWayRules.Of(sim, road);
            switch (w.Status)
            {
                case WayStatus.Sanctioning: return s.Get("roadway.state.sanctioning");
                case WayStatus.Building: return s.Get("roadway.state.building");
                case WayStatus.Repairing: return s.Get("roadway.state.repairing");
                case WayStatus.Paved: return s.Get((w.Avenue ? "roadway.avenue." : "roadway.state.") + w.Condition);
            }
            if (road == 0) return s.Get(RoadRules.State(sim)?.Status == RoadStatus.Building ? "roadway.state.linkBuilding" : "roadway.state.track");
            Terrain t = sim.State.Land.Tiles[RoadWayRules.Def(sim).Roads[road].Tiles[0]].Terrain;
            return s.Get(t == Terrain.Lane ? "roadway.state.lane" : "roadway.state.dirt");
        }

        /// <summary>"1 season" / "4 seasons" until the renewal's close; "the next close" and "overdue" at the ends.</summary>
        private static string Due(ViewContext ctx, int road)
        {
            long n = RoadWayRules.SeasonsToRenewal(ctx.Sim, road);
            var s = ctx.Strings;
            return n < 0 ? s.Get("roadway.dueOver") : n == 0 ? s.Get("roadway.dueNext") : s.Get("roadway.dueIn", "n", s.Plural("roadway.seasons", (int)n));
        }

        private static string Pct(ViewContext ctx, Fixed f) { return ctx.Fmt.Percent(f); }

        /// <summary>The council hall's list of the six roads: one row each with its state and what is next, a button that opens the road's sheet.</summary>
        internal static void HallSection(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!RoadWayRules.On(sim) || !TreasuryRules.IsOpen(sim)) return;
            var s = ctx.Strings;
            RoadsDef d = RoadWayRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("roadway.hallHeader")));
            for (int i = 0; i < d.Roads.Count; i++)
            {
                int road = i;
                if (RoadWayRules.OpenAcres(sim, road) == 0) continue; // a road not laid yet (the estate's, before the Town)
                RoadWayState w = RoadWayRules.Of(sim, road);
                string detail = w.Status == WayStatus.Paved ? s.Get("roadway.hallPaved", "acres", ctx.Fmt.Integer(RoadWayRules.OpenAcres(sim, road)), "cost", ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, road)), "due", Due(ctx, road))
                    : w.Status == WayStatus.Unpaved && road > 0 ? s.Get("roadway.hallUnpaved", "acres", ctx.Fmt.Integer(RoadWayRules.OpenAcres(sim, road)), "cost", ctx.Fmt.Coins(RoadWayRules.Quote(sim, road).Total + RoadWayRules.LaneCost(sim, road)))
                    : s.Get("roadway.hallAcres", "acres", ctx.Fmt.Integer(RoadWayRules.OpenAcres(sim, road)));
                var line = new LineVm(Name(ctx, road), State(ctx, road) + " · " + detail, Why, road * 10L + (w.Status == WayStatus.Paved ? Renewal : w.Status == WayStatus.Unpaved && road > 0 ? Cost : Condition));
                if (TrafficRules.On(sim) && Sim.Core.Business.BusRules.Laid(sim, road)) // how full it is, beside what it costs (Preview 90)
                {
                    int step = TrafficRules.Step(sim, road);
                    line.Note = s.Get("traffic.hall", "word", TrafficViews.Word(ctx, step).ToLowerInvariant());
                    line.NoteTone = step == TrafficRules.Jammed ? Tone.Warn : Tone.Plain;
                }
                line.Action = ActionVm.Open("road:" + road, s.Get("roadway.open"), new SheetRequest("Tile", d.Roads[road].Tiles[0]));
                vm.Lines.Add(line);
            }
        }

        /// <summary>A road acre's sheet: the road's name, its state, the petition or its condition, upkeep, renewal and what it does for the land beside it.</summary>
        internal static bool Fill(ViewContext ctx, SheetVm vm, int tile)
        {
            Simulation sim = ctx.Sim;
            int road = RoadWayRules.OfTile(sim, tile);
            if (road < 0 || !RoadWayRules.On(sim)) return false;
            var s = ctx.Strings;
            RoadsDef d = RoadWayRules.Def(sim);
            RoadWayState w = RoadWayRules.Of(sim, road);
            if (sim.State.Land.Tiles[tile].Terrain == Terrain.Lane) // a lane acre keeps its own sheet (Preview 2); the road's part follows under its name
                vm.Lines.Add(LineVm.Header(Name(ctx, road) + " · " + State(ctx, road)));
            else
            {
                vm.Title = Name(ctx, road);
                vm.Subtitle = State(ctx, road) + " · " + s.Plural("land.acres", RoadWayRules.OpenAcres(sim, road));
                vm.Icon = "road";
            }
            if (w.Avenue && vm.Icon == "road") vm.Icon = TrafficViews.Icon;
            bool treasury = TreasuryRules.IsOpen(sim);
            long baseId = road * 10L;
            TrafficViews.Fill(ctx, vm, road); // spec 053 §3.5, from the City
            if (vm.Lines.Exists(l => l.WhyKey == TrafficViews.Why)) vm.Lines.Add(LineVm.Header(s.Get("traffic.theRoad")));
            if (w.Status == WayStatus.Paved && w.Condition > (int)RoadCondition.Paved)
                vm.Lines.Add(new LineVm(s.Get("roadway.worn", "road", Name(ctx, road).ToLowerInvariant(), "state", s.Get("road.condition." + w.Condition)), null) { Banner = true, NoteTone = Tone.Warn });
            if (w.Status == WayStatus.Paved || w.Status == WayStatus.Repairing)
            {
                vm.Lines.Add(new LineVm(s.Get("roadway.condition"), s.Get("roadway.state." + w.Condition), Why, baseId + Condition));
                vm.Lines.Add(new LineVm(s.Get("roadway.upkeep"), ctx.Fmt.Coins(RoadWayRules.Upkeep(sim, road)), Why, baseId + Upkeep));
                vm.Lines.Add(new LineVm(s.Get(w.Status == WayStatus.Repairing ? "roadway.renewing" : RoadWayRules.SeasonsToRenewal(sim, road) < 0 ? "roadway.renewalOver" : "roadway.renewal"),
                    s.Get("roadway.renewalValue", "cost", ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, road)), "due", w.Status == WayStatus.Repairing ? s.Get("roadway.dueRepair", "time", ctx.Fmt.Duration(0)) : Due(ctx, road)), Why, baseId + Renewal));
                vm.Lines.Add(new LineVm(s.Get("roadway.land"), s.Get("roadway.landValue", "gain", Pct(ctx, RoadWayRules.LandValueGain(sim, road)), "paved", Pct(ctx, RoadWayRules.ConditionDef(sim, RoadCondition.Paved).LandValue)), Why, baseId + Land));
                if (road == 0) vm.Lines.Add(new LineVm(s.Get("roadway.trader"), s.Get("roadway.traderValue", "factor", Pct(ctx, RoadWayRules.TraderFactor(sim) - Fixed.One)), Why, baseId + Trader));
                RepairRow(ctx, vm, road);
                return true;
            }
            if (w.Status == WayStatus.Sanctioning || w.Status == WayStatus.Building)
            {
                vm.Lines.Add(new LineVm(s.Get(w.Status == WayStatus.Sanctioning ? "roadway.sanctionNote" : "roadway.buildNote"), null));
                vm.Lines.Add(new LineVm(s.Get("roadway.councilPaid"), ctx.Fmt.Coins(w.Paid), Why, baseId + Share));
                return true;
            }
            if (road == 0) // the main road is paved by the link road's petition at the council hall (spec 023)
            {
                vm.Lines.Add(new LineVm(s.Get("roadway.mainNote"), null));
                return true;
            }
            BuildQuote q = RoadWayRules.Quote(sim, road);
            long lanes = RoadWayRules.LaneCost(sim, road), paving = q.Total, share = Sim.Core.Finance.Money.MulRate(paving, d.CouncilShare), cash = treasury ? sim.State.Treasury.Cash : 0;
            vm.Lines.Add(new LineVm(s.Get("roadway.paving"), ctx.Fmt.Coins(paving), Why, baseId + Cost));
            if (lanes > 0) vm.Lines.Add(new LineVm(s.Get("roadway.sections", "n", ctx.Fmt.Integer(RoadWayRules.UnbuiltSections(sim, road).Count)), ctx.Fmt.Coins(lanes), Why, baseId + Cost));
            if (treasury) vm.Lines.Add(new LineVm(s.Get("civic.cash"), ctx.Fmt.Coins(cash), "treasuryBalance", 0));
            foreach (bool full in new[] { false, true })
            {
                bool f = full;
                long charge = lanes + (f ? paving : share);
                ActionVm go = ActionVm.Checked(ctx, "paveRoad:" + (f ? 1 : 0), s.Get(f ? "roadway.payFull" : "roadway.petition"), ctx.Fmt.Coins(charge), f ? ActionKind.Secondary : ActionKind.Primary, at => new PaveRoad(at, road, f));
                var line = new LineVm(s.Get(f ? "roadway.fullTitle" : "roadway.askTitle"),
                    (lanes > 0 ? s.Get("roadway.lanesFirst", "cost", ctx.Fmt.Coins(lanes)) + " " : "") + s.Get(f ? "roadway.fullDetail" : "roadway.askDetail", "share", ctx.Fmt.Coins(share), "cost", ctx.Fmt.Coins(paving), "pct", Pct(ctx, d.CouncilShare), "days", ctx.Fmt.Integer(d.SanctionDays)), Why, baseId + (f ? Cost : Share));
                if (treasury && cash < charge) go = new ActionVm(go.Id, go.Label, go.Detail, go.Kind, false, s.Get("civic.poorReason", "cash", ctx.Fmt.Coins(cash), "cost", ctx.Fmt.Coins(charge)), null);
                line.Action = go;
                vm.Lines.Add(line);
            }
            if (treasury) { TenderSheet.RoadRows(ctx, vm, road, cash, share, lanes); ConflictSheet.RoadRows(ctx, vm, road); } // spec 041 §3.8, §3.9
            if (treasury && cash < share + lanes) vm.Actions.Add(ActionVm.Open("give", s.Get("clinic.give"), new SheetRequest(TreasurySheet.GiveKind, 0), s.Get("treasury.giveDetail")));
            vm.Lines.Add(LineVm.Header(s.Get("roadway.onceHeader")));
            vm.Lines.Add(new LineVm(s.Get("roadway.upkeep"), ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.Roads[road].Upkeep)), Why, baseId + Upkeep));
            vm.Lines.Add(new LineVm(s.Get("roadway.renewalEvery", "seasons", ctx.Fmt.Integer(d.RenewalSeasons)), ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, road)), Why, baseId + Renewal));
            vm.Lines.Add(new LineVm(s.Get("roadway.land"), s.Get("roadway.landPlain", "gain", Pct(ctx, RoadWayRules.ConditionDef(sim, RoadCondition.Paved).LandValue)), Why, baseId + Land));
            vm.Lines.Add(new LineVm(s.Get("roadway.note"), null));
            return true;
        }

        private static void RepairRow(ViewContext ctx, SheetVm vm, int road)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            RejectReason can = RoadWayRules.CanRepair(sim, road);
            long cost = RoadWayRules.RenewalCost(sim, road), cash = TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0;
            ActionVm go = ActionVm.Checked(ctx, "repairRoad", s.Get("roadway.repair"), ctx.Fmt.Coins(cost), ActionKind.Primary, at => new RepairRoad(at, road));
            if (can == RejectReason.NotWorn) go = new ActionVm(go.Id, go.Label, null, ActionKind.Secondary, false, s.Get("roadway.repairNot"), null);
            else if (can == RejectReason.RoadBusy) go = new ActionVm(go.Id, go.Label, null, ActionKind.Secondary, false, s.Get("roadway.repairBusy"), null);
            else if (cash < cost) go = new ActionVm(go.Id, go.Label, go.Detail, go.Kind, false, s.Get("civic.poorReason", "cash", ctx.Fmt.Coins(cash), "cost", ctx.Fmt.Coins(cost)), null);
            var line = new LineVm(s.Get("roadway.repairTitle"), can == RejectReason.None ? s.Get("roadway.repairDetail", "cost", ctx.Fmt.Coins(cost), "hours", ctx.Fmt.Integer(RoadWayRules.Def(sim).RepairHours), "seasons", ctx.Fmt.Integer(RoadWayRules.Def(sim).RenewalSeasons)) : can == RejectReason.RoadBusy ? null : s.Get("roadway.repairGood"));
            line.Action = go;
            vm.Lines.Add(line);
            if (can == RejectReason.None && cash < cost) vm.Actions.Add(ActionVm.Open("give", s.Get("clinic.give"), new SheetRequest(TreasurySheet.GiveKind, 0), s.Get("treasury.giveDetail")));
        }

        /// <summary>The pave and repair cards (Preview 13, screen 3): what the town pays, the wait and the building, the town's cash after.</summary>
        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, Command c)
        {
            var s = ctx.Strings;
            RoadsDef d = RoadWayRules.Def(sim);
            int road = c is PaveRoad p ? p.Road : ((RepairRoad)c).Road;
            long paid = sim.State.Treasury.Cash - after.State.Treasury.Cash;
            vm.Subtitle = Name(ctx, road);
            if (c is PaveRoad pave)
            {
                vm.Title = s.Get("roadway.cardTitle", "road", Name(ctx, road).ToLowerInvariant());
                BuildQuote q = RoadWayRules.Quote(sim, road);
                long lanes = RoadWayRules.LaneCost(sim, road); // the lane sections not built yet are the council's in full
                vm.Rows.Add(new ConfirmRowVm(s.Get(pave.Full ? "roadway.cardPaysFull" : "roadway.cardPays", "pct", Pct(ctx, d.CouncilShare), "cost", ctx.Fmt.Coins(q.Total)), ctx.Fmt.Coins(paid - lanes)));
                if (lanes > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("roadway.cardLanes", "n", ctx.Fmt.Integer(RoadWayRules.UnbuiltSections(sim, road).Count)), ctx.Fmt.Coins(lanes)));
                vm.Rows.Add(new ConfirmRowVm(s.Get(pave.Full ? "roadway.cardNoWait" : "roadway.cardWait"), pave.Full ? "" : s.Plural("roadway.days", d.SanctionDays)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("roadway.cardBuild"), ctx.Fmt.Duration(q.Hours * 3600L)));
                if (pave.Tender == 0) ConflictSheet.CardPoints(ctx, vm, ConflictRules.RoadPoints(sim, road)); // what paving adds to your conflict score (spec 041 §3.9)
                if (pave.Tender != 0) vm.Rows.Add(new ConfirmRowVm(s.Get("tender.rowBid", "pct", ctx.Fmt.Integer(pave.Tender)), s.Get("tender.rowChanceValue", "n", ctx.Fmt.Integer(TenderRules.Chance(sim, pave.Tender)))));
            }
            else
            {
                vm.Title = s.Get("roadway.cardRepairTitle", "road", Name(ctx, road).ToLowerInvariant());
                vm.Rows.Add(new ConfirmRowVm(s.Get("roadway.cardRepairPays"), ctx.Fmt.Coins(paid)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("roadway.cardRepairTime"), ctx.Fmt.Duration(d.RepairHours * 3600L)));
            }
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
            vm.Rows.Add(new ConfirmRowVm(s.Get("roadway.cardThen"), s.Get("roadway.cardThenValue", "upkeep", ctx.Fmt.Coins(RoadWayRules.Upkeep(sim, road) > 0 ? RoadWayRules.Upkeep(sim, road) : Sim.Core.Market.MarketRules.Indexed(sim, d.Roads[road].Upkeep)), "renewal", ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, road)), "seasons", ctx.Fmt.Integer(d.RenewalSeasons))));
        }
    }

    public static partial class WhyView
    {
        private static WhyVm RoadWayWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int road = (int)(id / 10), row = (int)(id % 10);
            RoadsDef d = RoadWayRules.Def(sim);
            switch (row)
            {
                case RoadWayViews.Cost:
                {
                    BuildQuote q = RoadWayRules.Quote(sim, road);
                    WhyVm vm = New(ctx, "why.roadway.cost.title", Money(ctx, q.Total));
                    Row(vm, ctx, "why.roadway.cost.bricks", ctx.Fmt.Integer(q.Bricks));
                    Row(vm, ctx, "why.roadway.cost.cement", ctx.Fmt.Integer(q.Cement));
                    Row(vm, ctx, "why.roadway.cost.masons", ctx.Fmt.Integer(q.MasonDays));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    long lanes = RoadWayRules.LaneCost(sim, road);
                    if (lanes > 0) Row(vm, ctx, "why.roadway.cost.lanes", Money(ctx, lanes));
                    Text(vm, ctx, "why.roadway.cost.text");
                    return vm;
                }
                case RoadWayViews.Share:
                {
                    WhyVm vm = New(ctx, "why.roadway.share.title", ctx.Fmt.Percent(d.CouncilShare));
                    Text(vm, ctx, "why.roadway.share.text", "days", ctx.Fmt.Integer(d.SanctionDays));
                    return vm;
                }
                case RoadWayViews.Upkeep:
                {
                    WhyVm vm = New(ctx, "why.roadway.upkeep.title", Money(ctx, RoadWayRules.Paved(sim, road) ? RoadWayRules.Upkeep(sim, road) : Sim.Core.Market.MarketRules.Indexed(sim, d.Roads[road].Upkeep)));
                    Text(vm, ctx, "why.roadway.upkeep.text");
                    return vm;
                }
                case RoadWayViews.Renewal:
                {
                    WhyVm vm = New(ctx, "why.roadway.renewal.title", Money(ctx, RoadWayRules.RenewalCost(sim, road)));
                    Row(vm, ctx, "why.roadway.renewal.acres", ctx.Fmt.Integer(RoadWayRules.OpenAcres(sim, road)));
                    Row(vm, ctx, "why.roadway.renewal.perAcre", Money(ctx, Sim.Core.Market.MarketRules.Indexed(sim, d.Roads[road].RenewalPerAcre)));
                    Text(vm, ctx, "why.roadway.renewal.text", "seasons", ctx.Fmt.Integer(d.RenewalSeasons));
                    return vm;
                }
                case RoadWayViews.Condition:
                {
                    WhyVm vm = New(ctx, "why.roadway.condition.title", RoadWayViews.State(ctx, road));
                    Text(vm, ctx, "why.roadway.condition.text");
                    return vm;
                }
                case RoadWayViews.Trader:
                {
                    WhyVm vm = New(ctx, "why.roadway.trader.title", ctx.Fmt.Percent(RoadWayRules.TraderFactor(sim) - Fixed.One));
                    Text(vm, ctx, "why.roadway.trader.text", "worn", ctx.Fmt.Percent(RoadWayRules.ConditionDef(sim, RoadCondition.Worn).Trader - Fixed.One), "potholed", ctx.Fmt.Percent(RoadWayRules.ConditionDef(sim, RoadCondition.Potholed).Trader - Fixed.One), "gravel", ctx.Fmt.Percent(RoadWayRules.ConditionDef(sim, RoadCondition.Gravel).Trader - Fixed.One));
                    return vm;
                }
                default:
                {
                    WhyVm vm = New(ctx, "why.roadway.land.title", ctx.Fmt.Percent(RoadWayRules.LandValueGain(sim, road)));
                    Text(vm, ctx, "why.roadway.land.text", "paved", ctx.Fmt.Percent(RoadWayRules.ConditionDef(sim, RoadCondition.Paved).LandValue), "worn", ctx.Fmt.Percent(RoadWayRules.ConditionDef(sim, RoadCondition.Worn).LandValue));
                    return vm;
                }
            }
        }
    }
}
