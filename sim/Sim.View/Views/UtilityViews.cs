using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Market;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The utilities' plot sheets, the commission card and the Town tab's Infrastructure section (spec 025 §3.1, US-144), as previewed to the
    /// owner (Preview 4): before it is built, the cost, upkeep, reach, capacity and what it does, with the town's cash and the one-tap top-up; once built,
    /// its service, who it reaches and what it costs. Every row has a *Why?* (the <c>utility</c> source, id = utility × 100 + row).
    /// </summary>
    public static class UtilitySheet
    {
        public static readonly string[] Ids = { "tower", "generator", "grid", "drains", "collection", "treatment", "sewage", "recycling" };

        /// <summary>A row's *Why?* id within a utility (<see cref="LineVm.WhyId"/> = utility × 100 + this).</summary>
        public const int Status = 0, Cost = 1, Upkeep = 2, Extra = 3, Reach = 4, Capacity = 5, Effect = 6, Service = 7, Cash = 8, Smoke = 9, Who = 10, Homes = 11, Saves = 12, Gift = 13, Both = 14, Earns = 15;

        internal const string Why = "utility";

        private static string K(int u, string part) { return "utility." + Ids[u] + "." + part; }

        private static LineVm Row(ViewContext ctx, int u, string key, string value, int row)
        {
            return new LineVm(ctx.Strings.Get(key), value, Why, u * 100 + row);
        }

        internal static string Name(ViewContext ctx, int u) { return ctx.Strings.Get(K(u, "title")); }

        internal static string ReachText(ViewContext ctx, int u)
        {
            UtilityDef d = UtilityRules.Def(ctx.Sim, u);
            return d.Reach >= UtilityDef.Whole ? ctx.Strings.Get("utility.reachWhole") : ctx.Strings.Get("utility.reachValue", "m", ctx.Fmt.Integer(d.Reach));
        }

        /// <summary>A reach inside a sentence: "the whole town" or "600 metres".</summary>
        internal static string ReachWords(ViewContext ctx, int reach)
        {
            return reach >= UtilityDef.Whole ? ctx.Strings.Get("utility.reachWords.whole") : ctx.Strings.Get("utility.reachWords.metres", "m", ctx.Fmt.Integer(reach));
        }

        internal static string CapacityText(ViewContext ctx, int u)
        {
            if (u == UtilityDef.Recycling)
                return ctx.Strings.Get("utility.recycling.capacityValue", "cap", ctx.Fmt.Integer(UtilityRules.Def(ctx.Sim, u).Capacity), "old", ctx.Fmt.Integer(UtilityRules.Def(ctx.Sim, UtilityDef.Collection).Capacity));
            int capacity = UtilityRules.Capacity(ctx.Sim, u);
            return capacity >= UtilityDef.Whole ? ctx.Strings.Get("utility.capacityNone")
                : ctx.Strings.Get("utility.capacityValue", "cap", ctx.Fmt.Integer(capacity), "n", ctx.Fmt.Integer(UtilityRules.Served(ctx.Sim)));
        }

        internal static string HomesText(ViewContext ctx, int homes) { return homes == 0 ? ctx.Strings.Get("confirm.kilnHomes.none") : ctx.Strings.Plural("confirm.kilnHomes", homes); }

        /// <summary>The acres a generator's smoke reaches, yours among them, and the homes there: for the sheet and the card.</summary>
        internal static void SmokeCounts(ViewContext ctx, out int acres, out int yours, out int homes)
        {
            Simulation sim = ctx.Sim;
            List<int> fp = SmokeRules.Footprint(sim, UtilityRules.Def(sim, UtilityDef.Generator).Tile, SmokeRules.Def(sim).Source("generator"));
            acres = fp.Count;
            SmokeRules.Touches(sim, fp, out yours, out homes);
        }

        // ---- the plot's sheet ----

        internal static void Fill(ViewContext ctx, SheetVm vm, int u)
        {
            Simulation sim = ctx.Sim;
            if (UtilityRules.Defs(sim) == null) return;
            UtilityDef d = UtilityRules.Def(sim, u);
            bool plant = u == UtilityDef.Treatment || u == UtilityDef.Sewage;
            if (plant && !TownshipRules.TownReached(sim)) return; // before the Town it is a kept plot (spec 042 §3.5)
            if (UtilityRules.Built(sim, u))
            {
                Built(ctx, vm, u);
                if (u == UtilityDef.Collection && TownshipRules.TownReached(sim)) Recycling(ctx, vm); // on the post's sheet (ADR 0304)
                return;
            }
            if (ConstructionRules.On(sim) && ConstructionRules.OfWork(sim, d.Work) is BuildProject site) // being built (spec 025 §3.2)
            {
                vm.Icon = plant ? "village_" + Ids[u] + "_building_e" : "place_" + Ids[u] + "_plot";
                vm.Title = Name(ctx, u);
                vm.Subtitle = ctx.Strings.Get("build.civicSub");
                BuildingSheet.Site(ctx, vm, site);
                return;
            }
            Plot(ctx, vm, u);
        }

        private static void Plot(ViewContext ctx, SheetVm vm, int u)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            UtilityDef d = UtilityRules.Def(sim, u);
            vm.Icon = "place_" + Ids[u] + "_plot";
            vm.Title = Name(ctx, u);
            vm.Subtitle = s.Get(K(u, "plotSub"));
            bool open = TreasuryRules.IsOpen(sim) && UtilityRules.On(sim);
            long cost = UtilityRules.Cost(sim, u);
            if (!open)
            {
                vm.Lines.Add(Row(ctx, u, K(u, "status"), s.Get("civic.notYet"), Status));
                vm.Lines.Add(new LineVm(s.Get("utility.lockedNote"), null));
                vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get(K(u, "commission")), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(cost)), ActionKind.Primary, at => new CommissionWorks(at, d.Work)));
                return;
            }
            ElectionSheet.Conduct(ctx, vm);
            vm.Lines.Add(LineVm.Header(s.Get(K(u, "hdr"))));
            vm.Lines.Add(Row(ctx, u, "civic.cost", ctx.Fmt.Coins(cost), Cost));
            vm.Lines.Add(Row(ctx, u, "utility.upkeep", ctx.Fmt.Coins(UtilityRules.Upkeep(sim, u)), Upkeep));
            if (d.ExtraLine >= 0) vm.Lines.Add(Row(ctx, u, K(u, "extra"), ctx.Fmt.Coins(UtilityRules.Extra(sim, u)), Extra));
            vm.Lines.Add(Row(ctx, u, "civic.reach", ReachText(ctx, u), Reach));
            vm.Lines.Add(Row(ctx, u, "civic.capacity", CapacityText(ctx, u), Capacity));
            vm.Lines.Add(Row(ctx, u, K(u, "who"), s.Get(K(u, "whoValue")), Who));
            if (u == UtilityDef.Treatment) vm.Lines.Add(Row(ctx, u, "utility.needs", s.Get(UtilityRules.Working(sim, UtilityDef.Grid) ? "utility.needsGridHave" : "utility.needsGrid"), Both));
            vm.Lines.Add(LineVm.Header(s.Get("civic.hdrDoes")));
            if (u == UtilityDef.Treatment) vm.Lines.Add(Row(ctx, u, "utility.old.tower", s.Get(UtilityRules.Built(sim, UtilityDef.Tower) ? "utility.old.standsBy" : "utility.old.none"), Homes));
            if (u == UtilityDef.Sewage) vm.Lines.Add(Row(ctx, u, "utility.old.drains", s.Get(UtilityRules.Built(sim, UtilityDef.Drains) ? "utility.old.standsBy" : "utility.old.none"), Homes));
            vm.Lines.Add(Row(ctx, u, K(u, "effect"), s.Get(K(u, "effectWill")), Effect));
            vm.Lines.Add(new LineVm(s.Get(K(u, "effectNote")), null));
            if (u == UtilityDef.Generator)
            {
                SmokeCounts(ctx, out int acres, out int yours, out int homes);
                vm.Lines.Add(Row(ctx, u, "utility.smoke", s.Get("utility.smokeWill", "acres", s.Plural("land.acres", acres), "yours", ctx.Fmt.Integer(yours), "homes", HomesText(ctx, homes)), Smoke));
            }
            Pay(ctx, vm, u, cost);
        }

        /// <summary>The town's cash, what else can pay (bank, bonds, your firm, your share) and the one button.</summary>
        private static void Pay(ViewContext ctx, SheetVm vm, int u, long cost)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            UtilityDef d = UtilityRules.Def(sim, u);
            long cash = sim.State.Treasury.Cash, net = ElectionSheet.Net(sim, cost); // the regional grant pays first (spec 041 §3.4)
            bool poor = cash < net;
            bool borrow = DebtSheet.Offers(sim, cost); // spec 040 §3.1: from the Town a big work offers its ways to pay
            LineVm town = Row(ctx, u, "civic.cash", ctx.Fmt.Coins(cash), Cash);
            if (poor) town.NoteTone = Tone.Warn;
            vm.Lines.Add(town);
            if (poor) vm.Lines.Add(new LineVm(s.Get("utility.poorNote", "short", ctx.Fmt.Coins(net - cash)), null) { NoteTone = Tone.Warn });
            else vm.Lines.Add(new LineVm(s.Get("civic.townNote"), null));
            if (borrow) DebtSheet.AddPayRows(ctx, vm, d.Work, cost, poor ? UtilityRules.TopUp(sim, net) : 0);
            bool masons = TenderSheet.Rows(ctx, vm, d.Work, !borrow && !poor); // spec 041 §3.8: your firm's bids; the plain Build is a row of its own when nothing else has one
            ConflictSheet.ShareRows(ctx, vm, d.Work); // §3.9
            if (borrow) { } // the borrowing rows above are the whole of it

            else if (poor)
            {
                long gift = UtilityRules.TopUp(sim, cost);
                vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get(K(u, "commission")), s.Get("utility.giveAndBuild", "gift", ctx.Fmt.Coins(gift)), ActionKind.Primary, at => new CommissionWorks(at, d.Work, gift)));
                vm.Actions.Add(ActionVm.Open("give", s.Get("clinic.give"), new SheetRequest(TreasurySheet.GiveKind, 0), s.Get("treasury.giveDetail")));
            }
            else if (!masons) vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get(K(u, "commission")), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(cost)), ActionKind.Primary, at => new CommissionWorks(at, d.Work)));
        }

        /// <summary>The recycling yard on the collection post's sheet (US-330, Preview 58): offered, being built or working.</summary>
        private static void Recycling(ViewContext ctx, SheetVm vm)
        {
            const int u = UtilityDef.Recycling;
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            UtilityDef d = UtilityRules.Def(sim, u);
            bool built = UtilityRules.Built(sim, u);
            BuildProject site = !built && ConstructionRules.On(sim) ? ConstructionRules.OfWork(sim, d.Work) : null;
            if (!built && site == null) ElectionSheet.Conduct(ctx, vm);
            vm.Lines.Add(LineVm.Header(s.Get("utility.recycling.hdr")));
            if (site != null) { BuildingSheet.Site(ctx, vm, site); return; }
            long earns = built ? UtilityRules.SortedWaste(sim) : MarketRules.Indexed(sim, UtilityRules.Defs(sim).RecyclingIncome);
            Fixed belonging = built ? UtilityRules.Recycled(sim) : UtilityRules.Defs(sim).RecyclingBelonging;
            var earnsRow = Row(ctx, u, "utility.recycling.earns", s.Get("utility.recycling.earnsValue", "amount", ctx.Fmt.Coins(earns)), Earns);
            var effect = Row(ctx, u, "utility.recycling.effect", s.Get("utility.recycling.points", "n", ctx.Fmt.Integer((belonging * Fixed.FromInt(100)).RoundToLong())), Effect);
            if (built)
            {
                vm.Lines.Add(Row(ctx, u, "utility.recycling.who", s.Get(UtilityRules.Working(sim, u) ? "utility.recycling.whoValue" : "utility.recycling.stopped"), Who));
                vm.Lines.Add(earnsRow);
                vm.Lines.Add(Row(ctx, u, "utility.pays", ctx.Fmt.Coins(UtilityRules.Runs(sim, u)), Upkeep));
                vm.Lines.Add(effect);
                return;
            }
            long cost = UtilityRules.Cost(sim, u);
            vm.Lines.Add(Row(ctx, u, "civic.cost", ctx.Fmt.Coins(cost), Cost));
            vm.Lines.Add(Row(ctx, u, "utility.upkeep", ctx.Fmt.Coins(UtilityRules.Upkeep(sim, u)), Upkeep));
            vm.Lines.Add(earnsRow);
            vm.Lines.Add(Row(ctx, u, "utility.recycling.capacity", CapacityText(ctx, u), Capacity));
            vm.Lines.Add(effect);
            vm.Lines.Add(new LineVm(s.Get("utility.recycling.note"), null));
            Pay(ctx, vm, u, cost);
        }

        // ---- a standing utility ----

        private static void Built(ViewContext ctx, SheetVm vm, int u)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            UtilityDef d = UtilityRules.Def(sim, u);
            bool off = UtilityRules.SwitchedOff(sim, u), working = UtilityRules.Working(sim, u);
            if (UtilityRules.StandingBy(sim, u)) { StandingBy(ctx, vm, u); return; }
            long flooded = u == UtilityDef.Treatment || u == UtilityDef.Sewage ? EventRules.PlantsFloodedUntil(sim) : 0;
            if (flooded > 0 && UtilityRules.Built(sim, u)) { Flooded(ctx, vm, u, flooded); return; }
            Fixed condition = UtilityRules.Condition(sim);
            vm.Icon = "utility_" + Ids[u];
            vm.Title = Name(ctx, u);
            vm.Subtitle = off ? s.Get("utility.lineOff") : working ? s.Get(K(u, "lineOn")) : s.Get("utility.lineUnpaid");
            vm.Lines.Add(LineVm.Header(s.Get(K(u, "hdr"))));
            if (off)
            {
                vm.Lines.Add(new LineVm(s.Get("utility.offNote"), null) { Banner = true, NoteTone = Tone.Plain });
                return;
            }
            LineVm service = Row(ctx, u, "utility.service", ctx.Fmt.Percent(condition), Service);
            if (!working) { service.Note = s.Get("utility.serviceStopped", "pct", ctx.Fmt.Percent(UtilityRules.Defs(sim).MinCondition)); service.NoteTone = Tone.Warn; }
            else if (condition < Fixed.One) service.Note = s.Get("civic.serviceNote");
            vm.Lines.Add(service);
            string reach = ReachText(ctx, u);
            if (d.Reach < UtilityDef.Whole)
            {
                int n = UtilityRules.HomesCovered(sim, u, out int homes);
                reach = s.Get("utility.reachIn", "m", ctx.Fmt.Integer(d.Reach), "n", ctx.Fmt.Integer(n), "of", ctx.Fmt.Integer(homes));
            }
            vm.Lines.Add(Row(ctx, u, "civic.reach", reach, Reach));
            LineVm capacity = Row(ctx, u, "civic.capacity", CapacityText(ctx, u), Capacity);
            if (working && UtilityRules.Scale(sim, u) < Fixed.One) { capacity.Note = s.Get("utility.capacityOver", "pct", ctx.Fmt.Percent(UtilityRules.Scale(sim, u))); capacity.NoteTone = Tone.Warn; }
            vm.Lines.Add(capacity);
            vm.Lines.Add(Row(ctx, u, "utility.pays", ctx.Fmt.Coins(UtilityRules.Runs(sim, u)), Upkeep));
            BillViews.Utility(ctx, vm.Lines, u); // spec 045 §7
            if (d.ExtraLine >= 0) vm.Lines.Add(Row(ctx, u, K(u, "extra"), ctx.Fmt.Coins(UtilityRules.Extra(sim, u)), Extra));
            vm.Lines.Add(LineVm.Header(s.Get("civic.hdrDoes")));
            switch (u)
            {
                case UtilityDef.Tower:
                    vm.Lines.Add(Row(ctx, u, "utility.tower.only", ctx.Fmt.Integer(UtilityRules.TowerOnly(sim)), Homes));
                    vm.Lines.Add(Row(ctx, u, "utility.tower.keeps", s.Get("utility.points", "n", ctx.Fmt.Integer((UtilityRules.Defs(sim).WaterHealth * Fixed.FromInt(100)).RoundToLong())), Effect));
                    break;
                case UtilityDef.Generator:
                case UtilityDef.Grid:
                    vm.Lines.Add(Row(ctx, u, "utility.power.homes", s.Get("utility.power.homesValue"), Effect));
                    vm.Lines.Add(Row(ctx, u, "utility.power.shops", s.Get("utility.power.shopsValue", "n", ctx.Fmt.Integer(UtilityRules.Defs(sim).EveningHours)), Both));
                    if (u == UtilityDef.Generator)
                    {
                        SmokeCounts(ctx, out int acres, out int yours, out int homes);
                        SmokeDef sd = SmokeRules.Def(sim);
                        SmokeSource src = sd.Source("generator");
                        vm.Lines.Add(Row(ctx, u, "utility.smoke", s.Get("utility.smokeIs", "acres", s.Plural("land.acres", acres), "lv", ctx.Fmt.Integer((src.LandValue * Fixed.FromInt(100)).RoundToLong()),
                            "health", ctx.Fmt.Integer((src.Health * Fixed.FromInt(100)).RoundToLong()), "homes", HomesText(ctx, homes)), Smoke));
                    }
                    break;
                case UtilityDef.Drains:
                    vm.Lines.Add(Row(ctx, u, K(u, "effect"), EffectOn(ctx, u), Effect));
                    break;
                case UtilityDef.Treatment:
                    vm.Lines.Add(Row(ctx, u, "utility.plant.health", s.Get("utility.points", "n", ctx.Fmt.Integer((sim.Config.Game.Town.TreatmentHealth * Fixed.FromInt(100)).RoundToLong())), Effect));
                    vm.Lines.Add(Row(ctx, u, "utility.plant.land", "+" + ctx.Fmt.Percent(sim.Config.Game.Town.TreatmentLandValue), Effect));
                    vm.Lines.Add(Row(ctx, u, "utility.old.tower", s.Get(UtilityRules.Built(sim, UtilityDef.Tower) ? "utility.old.standingBy" : "utility.old.none"), Homes));
                    break;
                case UtilityDef.Sewage:
                    if (RiverRules.Known(sim)) vm.Lines.Add(Row(ctx, u, "river.row", RiverSheet.QualityText(ctx), Homes));
                    vm.Lines.Add(Row(ctx, u, "utility.plant.land", "+" + ctx.Fmt.Percent(sim.Config.Game.Town.SewageLandValue), Effect));
                    break;
                default:
                    vm.Lines.Add(Row(ctx, u, K(u, "effect"), EffectOn(ctx, u), Effect));
                    break;
            }
            vm.Lines.Add(new LineVm(s.Get(K(u, "effectNote")), null));
            if (u == UtilityDef.Treatment || u == UtilityDef.Sewage)
            {
                vm.Actions.Add(ActionVm.Open("budget", s.Get("civic.openBudget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)));
                if (u == UtilityDef.Sewage) vm.Actions.Add(ActionVm.Open("river", s.Get("utility.seeRiver"), new SheetRequest(TreasurySheet.Kind, 1, TownLifeSheet.Tab)));
            }
            if (u == UtilityDef.Generator && !UtilityRules.Built(sim, UtilityDef.Grid))
            {
                long saves = UtilityRules.GridSaves(sim);
                vm.Lines.Add(new LineVm(s.Get("utility.gridNote", "extra", ctx.Fmt.Coins(UtilityRules.Cost(sim, UtilityDef.Grid) - UtilityRules.Cost(sim, UtilityDef.Generator)), "saves", ctx.Fmt.Coins(saves),
                    "n", ctx.Fmt.Integer(UtilityRules.GridPaybackSeasons(sim))), null));
                vm.Actions.Add(ActionVm.Open("grid", s.Get("utility.grid.commission"), new SheetRequest("Tile", UtilityRules.Def(sim, UtilityDef.Grid).Tile), s.Get("utility.gridDetail", "amount", ctx.Fmt.Coins(UtilityRules.Cost(sim, UtilityDef.Grid)))));
            }
        }

        /// <summary>What it does for a home, and how much of it when the town has outgrown it or its budget is short.</summary>
        private static string EffectOn(ViewContext ctx, int u)
        {
            Fixed part = UtilityRules.ProtectionTown(ctx.Sim, u);
            string on = ctx.Strings.Get(K(u, "effectOn"));
            return part <= Fixed.Zero || part >= Fixed.One ? on : ctx.Strings.Get("utility.effectPart", "effect", on, "pct", ctx.Fmt.Percent(part));
        }

        /// <summary>The tower or the drains while the plant does their work (ADR 0273).</summary>
        /// <summary>The river plant while a flood has it stopped (spec 043 §3.3, Preview 46).</summary>
        private static void Flooded(ViewContext ctx, SheetVm vm, int u, long until)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Icon = "utility_" + Ids[u];
            vm.Title = Name(ctx, u);
            vm.Subtitle = s.Get("utility.flooded");
            vm.Lines.Add(Row(ctx, u, "utility.status", s.Get("utility.floodedValue"), Who));
            vm.Lines.Add(Row(ctx, u, "utility.backIn", ctx.Fmt.Duration(until - ctx.Now), Effect));
            int backup = u == UtilityDef.Treatment ? UtilityDef.Tower : UtilityDef.Drains;
            vm.Lines.Add(Row(ctx, u, "utility.meanwhile", s.Get(UtilityRules.Built(sim, backup) ? u == UtilityDef.Treatment ? "utility.meanwhileTower" : "utility.meanwhileDrains" : "utility.meanwhileNone"), Effect));
            vm.Lines.Add(Row(ctx, u, "utility.repair", s.Get("utility.repairNone"), Who));
        }

        private static void StandingBy(ViewContext ctx, SheetVm vm, int u)
        {
            var s = ctx.Strings;
            vm.Icon = "utility_" + Ids[u];
            vm.Title = Name(ctx, u);
            vm.Subtitle = s.Get(K(u, "standingBy"));
            vm.Lines.Add(Row(ctx, u, "utility.status", s.Get("utility.standingByValue"), Who));
            vm.Lines.Add(Row(ctx, u, "utility.upkeep", s.Get("utility.noUpkeep"), Upkeep));
            vm.Lines.Add(Row(ctx, u, "utility.worksAgain", s.Get(K(u, "worksAgain")), Effect));
        }

        // ---- the commission card ----

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, CommissionWorks works, int u)
        {
            var s = ctx.Strings;
            vm.Title = s.Get(K(u, "cardTitle"));
            vm.Subtitle = s.Get(K(u, "cardSub"));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), ctx.Fmt.Coins(sim.State.Treasury.Cash)));
            if (works.Gift > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("utility.cardGift"), "+ " + ctx.Fmt.Coins(works.Gift)));
            if (UtilityRules.TakesMaterials(sim, u))
            {
                BuildQuote q = ConstructionRules.Quote(sim, ConstructionRules.Def(sim).KindOfWork(works.WorkId).Id, BuildProject.Town, 1);
                vm.Rows.Add(new ConfirmRowVm(s.Get("build.cardMaterials"), "− " + ctx.Fmt.Coins(q.Materials)));
                vm.Rows.Add(new ConfirmRowVm(q.Gang ? s.Get("build.cardGang", "days", ctx.Fmt.Integer(q.MasonDays)) : s.Get("build.cardMasons", "days", ctx.Fmt.Integer(q.MasonDays), "n", ctx.Fmt.Integer(q.Masons.Count)), "− " + ctx.Fmt.Coins(q.MasonPay)));
            }
            else vm.Rows.Add(new ConfirmRowVm(s.Get(K(u, "cardRow")), "− " + ctx.Fmt.Coins(UtilityRules.Cost(sim, u))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
        }

        /// <summary>The card's note: what the utility adds a season to Utilities, whether the town could pay it, and what it touches or saves.</summary>
        internal static void Guard(ViewContext ctx, ConfirmCardVm vm, Simulation after, string workId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int u = UtilityRules.OfWork(sim, workId);
            if (u < 0) return;
            UtilityRules.Guard(sim, workId, out long added, out long shortBy);
            string head;
            if (u == UtilityDef.Recycling)
                head = s.Get("utility.guardEarns", "amount", ctx.Fmt.Coins(added), "earns", ctx.Fmt.Coins(MarketRules.Indexed(sim, UtilityRules.Defs(sim).RecyclingIncome)));
            else if (u == UtilityDef.Grid && UtilityRules.Active(sim, UtilityDef.Generator))
                head = s.Get("utility.guardGrid", "saves", ctx.Fmt.Coins(UtilityRules.GridSaves(sim)), "extra", ctx.Fmt.Coins(UtilityRules.Cost(sim, UtilityDef.Grid) - UtilityRules.Cost(sim, UtilityDef.Generator)),
                    "n", ctx.Fmt.Integer(UtilityRules.GridPaybackSeasons(sim)));
            else head = s.Get("utility.guardAdds", "amount", ctx.Fmt.Coins(added));
            string tail = shortBy > 0 ? s.Get("utility.guardShort", "amount", ctx.Fmt.Coins(shortBy)) : s.Get("utility.guardFine");
            string extra = "";
            if (u == UtilityDef.Generator)
            {
                SmokeCounts(ctx, out int acres, out int yours, out int homes);
                extra = " " + s.Get("utility.guardSmoke", "acres", s.Plural("land.acres", acres), "homes", HomesText(ctx, homes));
            }
            string timing = UtilityRules.TakesMaterials(sim, u) ? BuildingSheet.Timing(ctx, after, false) + " " : "";
            vm.Warning = timing + head + " " + tail + extra;
            vm.Reassure = shortBy == 0;
        }

        // ---- the Town tab's Infrastructure section ----

        private static readonly int[][] Ladders = { new[] { UtilityDef.Tower, UtilityDef.Treatment }, new[] { UtilityDef.Generator, UtilityDef.Grid }, new[] { UtilityDef.Drains, UtilityDef.Sewage }, new[] { UtilityDef.Collection, UtilityDef.Recycling } };

        /// <summary>Row ids of the Town section's *Why?* (<c>utilityTown</c> source): the four ladders, then the two counts.</summary>
        public const int TownHomes = 4, TownCost = 5;

        internal static void TownRows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!UtilityRules.On(sim) || !TreasuryRules.IsOpen(sim)) return;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("utility.header")));
            for (int l = 0; l < Ladders.Length; l++)
            {
                int[] steps = Ladders[l];
                int shown = -1; // the highest step standing
                foreach (int u in steps) if (UtilityRules.Built(sim, u)) shown = u;
                int top = steps[steps.Length - 1], target = shown;
                // From the Town a plant is built directly (ADR 0273): never send the player to a step below the one standing, or to the tower first.
                bool plant = top == UtilityDef.Treatment || top == UtilityDef.Sewage;
                if (plant && TownshipRules.TownReached(sim)) target = top;
                else foreach (int u in steps)
                    if (u > shown && !UtilityRules.Built(sim, u) && u != UtilityDef.Treatment && u != UtilityDef.Sewage && (u != UtilityDef.Recycling || TownshipRules.TownReached(sim))) { target = u; break; }
                string value = shown < 0 ? s.Get("utility.ladder." + l + ".none") : s.Get("utility.ladder." + l + ".is", "name", Name(ctx, shown), "pct", ctx.Fmt.Percent(UtilityRules.Condition(sim)));
                var row = new LineVm(s.Get("utility.ladder." + l), value, "utilityTown", l);
                bool all = shown == target;
                var open = ActionVm.Open("utility" + target, all ? s.Get("action.open") : Name(ctx, target), new SheetRequest("Tile", UtilityRules.Def(sim, target < 0 ? steps[0] : target).Tile));
                row.Action = open;
                vm.Lines.Add(row);
            }
            int without = UtilityRules.HomesWithoutWater(sim, out int homes);
            vm.Lines.Add(new LineVm(s.Get("utility.noWater"), s.Get("utility.noWaterValue", "n", ctx.Fmt.Integer(without), "of", ctx.Fmt.Integer(homes)), "utilityTown", TownHomes));
            vm.Lines.Add(new LineVm(s.Get("utility.costs"), ctx.Fmt.Coins(UtilityRules.RunningCost(sim)), "utilityTown", TownCost));
        }
    }

    public static partial class WhyView
    {
        private static WhyVm UtilityTownWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            UtilitiesDef d = UtilityRules.Defs(sim);
            if (id < 4)
            {
                var vm0 = New(ctx, "why.utility.ladder." + id + ".title", s.Get("utility.ladder." + id));
                Row(vm0, ctx, "why.utility.condition", Pct(ctx, UtilityRules.Condition(sim)));
                Row(vm0, ctx, "why.utility.floor", Pct(ctx, d.MinCondition));
                UtilityDef rung = UtilityRules.Def(sim, id == 0 ? UtilityDef.Tower : id == 1 ? UtilityDef.Generator : id == 2 ? UtilityDef.Drains : UtilityDef.Collection);
                Text(vm0, ctx, "why.utility.ladder." + id + ".text", "reach", UtilitySheet.ReachWords(ctx, rung.Reach), "cap", ctx.Fmt.Integer(rung.Capacity)); // read from content, never typed into the words
                return vm0;
            }
            WhyVm vm;
            if (id == UtilitySheet.TownHomes)
            {
                int without = UtilityRules.HomesWithoutWater(sim, out int homes);
                vm = New(ctx, "why.utility.noWater.title", s.Get("utility.noWaterValue", "n", ctx.Fmt.Integer(without), "of", ctx.Fmt.Integer(homes)));
                Text(vm, ctx, "why.utility.noWater.text", "m", ctx.Fmt.Integer(sim.Config.Game.Township.LandValue.WaterReach));
                return vm;
            }
            vm = New(ctx, "why.utility.costs.title", Money(ctx, UtilityRules.RunningCost(sim)));
            for (int u = 0; u < UtilityDef.Count; u++) if (UtilityRules.Active(sim, u)) Row(vm, ctx, "utility." + UtilitySheet.Ids[u] + ".title", Money(ctx, UtilityRules.Runs(sim, u)));
            Text(vm, ctx, "why.utility.costs.text");
            return vm;
        }

        private static WhyVm UtilityWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int u = (int)(id / 100), row = (int)(id % 100);
            UtilityDef d = UtilityRules.Def(sim, u);
            UtilitiesDef defs = UtilityRules.Defs(sim);
            string n = UtilitySheet.Ids[u];
            WhyVm vm;
            switch (row)
            {
                case UtilitySheet.Cost:
                    vm = New(ctx, "why.utility.cost.title", Money(ctx, UtilityRules.Cost(sim, u)), "name", PeopleWords.Mid(UtilitySheet.Name(ctx, u)));
                    if (UtilityRules.TakesMaterials(sim, u))
                    {
                        BuildQuote q = ConstructionRules.Quote(sim, ConstructionRules.Def(sim).KindOfWork(d.Work).Id, BuildProject.Town, 1);
                        Row(vm, ctx, "why.civic.cost.materials", Money(ctx, q.Materials));
                        Row(vm, ctx, q.Gang ? "why.civic.cost.gang" : "why.civic.cost.masons", Money(ctx, q.MasonPay));
                        Text(vm, ctx, "why.civic.cost.textBuilt");
                        return vm;
                    }
                    Row(vm, ctx, "why.civic.cost.base", Money(ctx, BaseOf(sim, d.Work)));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.utility.cost.fitted");
                    return vm;
                case UtilitySheet.Upkeep:
                    vm = New(ctx, "why.utility.upkeep.title", Money(ctx, UtilityRules.Upkeep(sim, u)));
                    Row(vm, ctx, "why.civic.upkeep.base", Money(ctx, TreasuryRules.Def(sim).Lines[d.UpkeepLine].Amount));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.utility.upkeep.text");
                    return vm;
                case UtilitySheet.Extra:
                    vm = New(ctx, "why.utility." + n + ".extra.title", Money(ctx, UtilityRules.Extra(sim, u)));
                    Row(vm, ctx, "why.civic.upkeep.base", Money(ctx, TreasuryRules.Def(sim).Lines[d.ExtraLine].Amount));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.utility." + n + ".extra.text");
                    return vm;
                case UtilitySheet.Reach:
                    vm = New(ctx, "why.utility.reach.title", UtilitySheet.ReachText(ctx, u));
                    Text(vm, ctx, d.Reach >= UtilityDef.Whole ? "why.utility.reach.whole" : "why.utility.reach.text", "m", ctx.Fmt.Integer(d.Reach));
                    return vm;
                case UtilitySheet.Capacity:
                    vm = New(ctx, "why.utility.capacity.title", UtilitySheet.CapacityText(ctx, u));
                    Row(vm, ctx, "why.civic.capacity.scale", Pct(ctx, UtilityRules.Scale(sim, u)));
                    Text(vm, ctx, d.Capacity >= UtilityDef.Whole ? "why.utility.capacity.none" : "why.utility.capacity.text");
                    return vm;
                case UtilitySheet.Service:
                    vm = New(ctx, "why.utility.service.title", Pct(ctx, UtilityRules.Condition(sim)));
                    Row(vm, ctx, "why.utility.condition", Pct(ctx, UtilityRules.Condition(sim)));
                    Row(vm, ctx, "why.utility.floor", Pct(ctx, defs.MinCondition));
                    Text(vm, ctx, "why.utility.service.text");
                    return vm;
                case UtilitySheet.Effect:
                    vm = New(ctx, "why.utility." + n + ".effect.title", null);
                    if (u == UtilityDef.Tower) Row(vm, ctx, "why.utility.tower.health", ctx.Fmt.Integer((defs.WaterHealth * Fixed.FromInt(100)).RoundToLong()));
                    if (u == UtilityDef.Drains) { Row(vm, ctx, "why.utility.drains.health", ctx.Fmt.Integer((defs.DrainsHealth * Fixed.FromInt(100)).RoundToLong())); Row(vm, ctx, "why.utility.drains.cap", Pct(ctx, defs.DrainsHealthCap)); Row(vm, ctx, "why.utility.drains.land", ctx.Fmt.Integer((defs.DrainsLandValue * Fixed.FromInt(100)).RoundToLong())); }
                    if (u == UtilityDef.Treatment) { Row(vm, ctx, "why.utility.treatment.health", ctx.Fmt.Integer((sim.Config.Game.Town.TreatmentHealth * Fixed.FromInt(100)).RoundToLong())); Row(vm, ctx, "why.utility.plant.land", ctx.Fmt.Percent(sim.Config.Game.Town.TreatmentLandValue)); }
                    if (u == UtilityDef.Sewage) Row(vm, ctx, "why.utility.plant.land", ctx.Fmt.Percent(sim.Config.Game.Town.SewageLandValue));
                    if (u == UtilityDef.Collection) Row(vm, ctx, "why.utility.collection.belonging", ctx.Fmt.Integer((defs.WasteBelonging * Fixed.FromInt(100)).RoundToLong()));
                    if (u == UtilityDef.Recycling || (u == UtilityDef.Collection && UtilityRules.Built(sim, UtilityDef.Recycling)))
                        Row(vm, ctx, "why.utility.recycling.belonging", ctx.Fmt.Integer((defs.RecyclingBelonging * Fixed.FromInt(100)).RoundToLong()));
                    if (u == UtilityDef.Generator || u == UtilityDef.Grid) Row(vm, ctx, "why.utility.power.leisure", Pct(ctx, defs.PowerLeisure));
                    if (u == UtilityDef.Drains || u == UtilityDef.Collection) Row(vm, ctx, "why.utility.townSize", ctx.Fmt.Integer(defs.TownSize));
                    Text(vm, ctx, "why.utility." + n + ".effect.text");
                    return vm;
                case UtilitySheet.Homes:
                    if (u == UtilityDef.Sewage && RiverRules.Known(sim) && UtilityRules.Built(sim, u)) return RiverWhy(ctx, RiverSheet.Quality);
                    if (u == UtilityDef.Treatment || u == UtilityDef.Sewage)
                    {
                        vm = New(ctx, "why.utility.backup.title", null);
                        Text(vm, ctx, "why.utility.backup.text");
                        return vm;
                    }
                    vm = New(ctx, "why.utility.homes.title", ctx.Fmt.Integer(UtilityRules.TowerOnly(sim)));
                    Text(vm, ctx, "why.utility.homes.text");
                    return vm;
                case UtilitySheet.Both:
                    if (u == UtilityDef.Treatment)
                    {
                        vm = New(ctx, "why.utility.needs.title", null);
                        Text(vm, ctx, "why.utility.needs.text");
                        return vm;
                    }
                    vm = New(ctx, "why.utility.evening.title", null);
                    Row(vm, ctx, "why.utility.evening.hours", ctx.Fmt.Integer(defs.EveningHours));
                    Text(vm, ctx, "why.utility.evening.text");
                    return vm;
                case UtilitySheet.Smoke:
                    SmokeSource src = SmokeRules.Def(sim).Source("generator");
                    vm = New(ctx, "why.utility.smoke.title", null);
                    Row(vm, ctx, "why.utility.smoke.reach", s.Get("utility.reachValue", "m", ctx.Fmt.Integer(src.Reach)));
                    Row(vm, ctx, "why.utility.smoke.lv", ctx.Fmt.Integer((src.LandValue * Fixed.FromInt(100)).RoundToLong()));
                    Row(vm, ctx, "why.utility.smoke.health", ctx.Fmt.Integer((src.Health * Fixed.FromInt(100)).RoundToLong()));
                    Row(vm, ctx, "why.utility.smoke.cap", ctx.Fmt.Integer((SmokeRules.Def(sim).LandValueCap * Fixed.FromInt(100)).RoundToLong()));
                    Row(vm, ctx, "why.utility.smoke.healthCap", ctx.Fmt.Integer((SmokeRules.Def(sim).HealthCap * Fixed.FromInt(100)).RoundToLong()));
                    Row(vm, ctx, "why.utility.smoke.noiseLv", ctx.Fmt.Integer((src.NoiseLandValue * Fixed.FromInt(100)).RoundToLong()));
                    Row(vm, ctx, "why.utility.smoke.noiseHappy", ctx.Fmt.Integer(src.NoiseHappiness.RoundToLong()));
                    Row(vm, ctx, "why.utility.smoke.bands", ctx.Strings.Get("why.utility.smoke.bandsValue", "a", ctx.Fmt.Percent(SmokeRules.Def(sim).Bands[0]), "b", ctx.Fmt.Percent(SmokeRules.Def(sim).Bands[1]), "c", ctx.Fmt.Percent(SmokeRules.Def(sim).Bands[2])));
                    if (SmokeRules.Cut(sim) < Fixed.One) Row(vm, ctx, "why.utility.smoke.limits", ctx.Fmt.Percent(SmokeRules.Cut(sim)));
                    Text(vm, ctx, "why.utility.smoke.text");
                    return vm;
                case UtilitySheet.Earns:
                    vm = New(ctx, "why.utility.recycling.earns.title", Money(ctx, MarketRules.Indexed(sim, defs.RecyclingIncome)));
                    Row(vm, ctx, "why.utility.recycling.earns.base", Money(ctx, defs.RecyclingIncome));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.utility.recycling.earns.text");
                    return vm;
                case UtilitySheet.Who:
                    vm = New(ctx, "why.utility.who.title", s.Get("utility." + n + ".whoValue"));
                    Text(vm, ctx, u == UtilityDef.Recycling ? "why.utility.who.recycling" : u == UtilityDef.Collection ? "why.utility.who.collector" : u == UtilityDef.Treatment || u == UtilityDef.Sewage ? "why.utility.who.district" : "why.utility.who.none");
                    return vm;
                case UtilitySheet.Cash:
                    vm = New(ctx, "why.civic.cash.title", Money(ctx, sim.State.Treasury.Cash));
                    Text(vm, ctx, "why.civic.cash.text");
                    return vm;
                default:
                    vm = New(ctx, "why.civic.status.title", s.Get("civic.notYet"));
                    Text(vm, ctx, "why.civic.status.text");
                    return vm;
            }
        }

    }
}
