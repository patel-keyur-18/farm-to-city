using System.Collections.Generic;
using System.Linq;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Construction from the Township (spec 025 §3.2, US-145), as previewed to the owner (Preview 2): a site's sheet (what a building waits for, its
    /// masons, when it is ready), <b>Building materials</b> (the trader's stock today, the queue, the masons), the cards' rows and the masons' list.
    /// Every number has a *Why?* (the <c>build</c> source, id = project × 100 + row; the stock's rows have no project).
    /// </summary>
    public static class BuildingSheet
    {
        public const string Kind = "Building";
        public const int Bricks = 1, Cement = 2, Timber = 3, Masons = 4, Ready = 5, Status = 6, StockBricks = 7, StockCement = 8, StockTimber = 9, MasonsTown = 10, BuildersHomes = 11, FromKiln = 12, Steel = 13, StockSteel = 14, Store = 15;
        internal const string Why = "build";

        public static string Good(ViewContext ctx, int g) { return ctx.Strings.Get("build.good." + g); }

        /// <summary>A good's name as a row's label: "Steel".</summary>
        public static string GoodName(ViewContext ctx, int g) { string n = Good(ctx, g); return n.Substring(0, 1).ToUpperInvariant() + n.Substring(1); }

        /// <summary>An amount of a good: bricks, bags of cement, timber in cubic metres (the sim keeps tenths), steel in kilos (grams).</summary>
        public static string Amount(ViewContext ctx, int g, long qty)
        {
            if (g < 2) return ctx.Strings.Get("build.amount." + g, "n", ctx.Fmt.Integer(qty));
            if (g == 3) return ctx.Strings.Get("build.amount.3", "n", ctx.Fmt.Integer(qty / 1000));
            return ctx.Strings.Get("build.amount.2", "n", qty % 10 == 0 ? ctx.Fmt.Integer(qty / 10) : ctx.Fmt.Integer(qty / 10) + "." + (qty % 10));
        }

        /// <summary>An amount without its unit (the unit follows the other figure): "2,000 of 2,400 bricks".</summary>
        public static string Plain(ViewContext ctx, int g, long qty)
        {
            return g == 3 ? ctx.Fmt.Integer(qty / 1000) : g < 2 ? ctx.Fmt.Integer(qty) : qty % 10 == 0 ? ctx.Fmt.Integer(qty / 10) : ctx.Fmt.Integer(qty / 10) + "." + (qty % 10);
        }

        private static string Name(ViewContext ctx, BuildProject p) { return ctx.Strings.Get("build.kind." + p.Kind); }

        // ---- a site ----

        /// <summary>"Waiting for bricks, in about 2 d": the missing good and when the trader's stock should have brought it.</summary>
        internal static string Waiting(ViewContext ctx, BuildProject p, int missing)
        {
            long wait = ConstructionRules.EstimateReady(ctx.Sim, p) - p.Hours * 3600L;
            return ctx.Strings.Get(wait > 0 ? "build.waitingForIn" : "build.waitingFor", "good", Good(ctx, missing), "time", ctx.Fmt.Duration(wait));
        }

        /// <summary>The lines of a building's site: its status, what it has of each material, its masons and when it is ready.</summary>
        internal static void Site(ViewContext ctx, SheetVm vm, BuildProject p, bool head = true)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = p.Id * 100;
            int missing = ConstructionRules.Missing(sim, p);
            if (head) vm.Lines.Add(new LineVm(s.Get("build.status"), p.Working ? s.Get("build.building") : Waiting(ctx, p, missing), Why, id + Status));
            if (p.Working) vm.Lines.Add(new LineVm(s.Get("build.materials"), s.Get("build.allIn"), Why, id + Bricks));
            else
                for (int g = 0; g < ConstructionRules.Goods; g++)
                {
                    if (ConstructionRules.Need(sim, p, g) <= 0) continue; // only steel builds show steel
                    vm.Lines.Add(new LineVm(GoodName(ctx, g), s.Get("build.of", "got", Plain(ctx, g, ConstructionRules.Got(p, g)), "need", Amount(ctx, g, ConstructionRules.Need(sim, p, g))), Why, id + (g == 3 ? Steel : 1 + g)));
                }
            vm.Lines.Add(new LineVm(s.Get(p.Working ? "build.mastersAt" : "build.mastersKept"), p.ByFirm ? s.Get("build.byFirm") : p.Gang ? s.Get("build.gang") : s.Get("build.masonsN", "n", ctx.Fmt.Integer(p.Masons.Count)), Why, id + Masons));
            if (head || !p.Working) vm.Lines.Add(new LineVm(s.Get("build.readyIn"), s.Get("build.about", "time", ctx.Fmt.Duration(ConstructionRules.EstimateReady(sim, p))), Why, id + Ready));
            if ((head || !p.Working) && !vm.Actions.Exists(a => a.Id == "materials")) vm.Actions.Add(ActionVm.Open("materials", s.Get("build.materialsToday"), new SheetRequest(Kind, 0), s.Get("build.materialsDetail")));
        }

        /// <summary>A house site's value on the town's list: what it waits for, or when it is ready.</summary>
        internal static string HouseValue(ViewContext ctx, Construction c)
        {
            BuildProject p = Of(ctx.Sim, c);
            if (p == null) return ctx.Strings.Get("people.hutReadyIn", "time", ctx.Fmt.Duration(c.ReadyAt - ctx.Now));
            return p.Working ? ctx.Strings.Get("people.hutReadyIn", "time", ctx.Fmt.Duration(p.ReadyAt - ctx.Now)) : ctx.Strings.Get("build.waitingFor", "good", Good(ctx, ConstructionRules.Missing(ctx.Sim, p)));
        }

        internal static BuildProject Of(Simulation sim, Construction c)
        {
            return sim.State.Township?.Projects.Find(x => x.House == c.Id && x.Owner == BuildProject.Yours && !x.Upgrade);
        }

        // ---- the sheet: building materials ----

        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "brick", Title = s.Get("build.title"), Subtitle = s.Get("build.subtitle") };
            if (!ConstructionRules.On(sim)) { vm.Subtitle = s.Get("build.notYet"); return vm; }
            vm.Lines.Add(LineVm.Header(s.Get("build.hdrTrader")));
            for (int g = 0; g < ConstructionRules.Goods; g++)
                vm.Lines.Add(new LineVm(GoodName(ctx, g),
                    s.Get("build.left", "left", Plain(ctx, g, ConstructionRules.Left(sim, g)), "limit", Amount(ctx, g, ConstructionRules.Limit(sim, g))), Why, g == 3 ? StockSteel : StockBricks + g));
            long fromKiln = ConstructionRules.KilnToday(sim);
            if (fromKiln > 0) vm.Lines.Add(new LineVm(s.Get("build.fromKiln"), Plain(ctx, 0, fromKiln), Why, FromKiln));
            if (HardwareRules.Working(sim) != null) // your store's day is added to the trader's (spec 038 §3.6)
            {
                vm.Lines.Add(LineVm.Header(s.Get("build.hdrStore")));
                var adds = new List<string>();
                for (int g = 0; g < ConstructionRules.Goods; g++) if (HardwareRules.Left(sim, g) > 0) adds.Add(Amount(ctx, g, HardwareRules.Left(sim, g)));
                vm.Lines.Add(new LineVm(s.Get("build.store"), adds.Count == 0 ? s.Get("build.storeEmpty") : string.Join(" · ", adds), Why, Store) { Icon = "brick" });
            }
            var kilns = KilnRules.Open(sim);
            if (kilns.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("build.hdrKiln")));
                foreach (Sim.Core.Business.Business b in kilns)
                    vm.Lines.Add(new LineVm(s.Get("kiln.yard"), s.Get("kiln.yardValue", "n", ctx.Fmt.Integer(b.Yard), "of", ctx.Fmt.Integer(KilnRules.Def(sim, b).YardMax)), KilnSheet.Why, b.Id * 100 + KilnSheet.Yard) { Icon = "brick_kiln" });
            }
            vm.Lines.Add(LineVm.Header(s.Get("build.hdrQueue")));
            int n = 0;
            foreach (BuildProject p in sim.State.Township.Projects)
            {
                if (p.Owner == BuildProject.Builders) continue;
                string state = p.Working ? s.Get("build.buildingLeft", "time", ctx.Fmt.Duration(p.ReadyAt - ctx.Now)) : s.Get("build.waitingFor", "good", Good(ctx, ConstructionRules.Missing(sim, p)));
                var line = new LineVm(s.Get("build.queueRow", "n", ctx.Fmt.Integer(++n), "what", Name(ctx, p)), state, Why, p.Id * 100 + Status);
                vm.Lines.Add(line);
            }
            int builders = ConstructionRules.BuildersProjects(sim);
            if (builders > 0) vm.Lines.Add(new LineVm(s.Get("build.buildersRow"), s.Get("build.buildersValue", "n", ctx.Fmt.Integer(builders)), Why, BuildersHomes));
            if (n == 0 && builders == 0) vm.Lines.Add(new LineVm(s.Get("build.nothing"), null));
            vm.Lines.Add(LineVm.Header(s.Get("build.hdrMasons")));
            int all = ConstructionRules.AllMasons(sim).Count, free = ConstructionRules.FreeMasons(sim).Count;
            vm.Lines.Add(new LineVm(s.Get("build.inTown"), s.Get("build.masonsValue", "n", ctx.Fmt.Integer(all), "kept", ctx.Fmt.Integer(all - free), "free", ctx.Fmt.Integer(free)), Why, MasonsTown));
            return vm;
        }

        // ---- the hiring board's masons ----

        internal static void MasonList(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("build.hdrMasons")));
            List<long> all = ConstructionRules.AllMasons(sim);
            if (all.Count == 0) vm.Lines.Add(new LineVm(s.Get("board.masonsNone"), null));
            foreach (long id in all)
            {
                Citizen c = sim.State.Citizens.Citizen(id);
                BuildProject kept = sim.State.Township.Projects.Find(x => x.Masons.Contains(id));
                vm.Lines.Add(new LineVm(PeopleWords.Name(ctx, c.Name), kept == null ? s.Get("board.masonFree") : s.Get("board.masonKept", "what", Name(ctx, kept))) { Icon = PeopleWords.Female(ctx, c.Name) ? "person_hand_f" : "person_hand_m" });
            }
            vm.Lines.Add(new LineVm(s.Get("board.masonsNote"), null));
        }

        // ---- the cards ----

        /// <summary>The materials and masons rows of a card, from the quote of what starts now.</summary>
        internal static void CardRows(ViewContext ctx, ConfirmCardVm vm, BuildQuote q, string nowKey, string afterKey, long now, long after, string masons = null)
        {
            var s = ctx.Strings;
            vm.Rows.Add(new ConfirmRowVm(s.Get(nowKey), ctx.Fmt.Coins(now)));
            (string Label, string Value)? firm = FirmSheets.CardLine(ctx, q); // one line about your firm, or why it is not building this (spec 038 G16)
            if (firm != null && (masons == null || q.Firm)) vm.Rows.Add(new ConfirmRowVm(firm.Value.Label, firm.Value.Value));
            if (q.KilnBricks > 0) // your own kiln's bricks at what they cost it (US-243), the rest from the trader
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("build.cardKilnBricks", "n", ctx.Fmt.Integer(q.KilnBricks)), "− " + ctx.Fmt.Coins(q.KilnCost)));
                vm.Rows.Add(new ConfirmRowVm(s.Get(q.KilnBricks == q.Bricks ? "build.cardKilnRest" : "build.cardKilnRestAll"), "− " + ctx.Fmt.Coins(q.Materials - q.KilnCost / Sim.Core.Finance.Money.Coin * Sim.Core.Finance.Money.Coin)));
            }
            else vm.Rows.Add(new ConfirmRowVm(s.Get(q.Steel > 0 ? "build.cardMaterialsSteel" : "build.cardMaterials"), "− " + ctx.Fmt.Coins(q.Materials)));
            if (q.StoreCost > 0) // your store's share of it, at its cost (ADR 0276 G18)
            {
                var got = new List<string>();
                long value = 0;
                for (int g = 0; g < ConstructionRules.Goods; g++)
                    if (q.Store[g] > 0) { got.Add(Amount(ctx, g, q.Store[g])); value += ConstructionRules.Value(ConstructionRules.Def(ctx.Sim), g, q.Store[g]); }
                vm.Rows.Add(new ConfirmRowVm(s.Get("build.cardStore", "goods", string.Join(", ", got), "saved", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(ctx.Sim, value) - q.StoreCost)), ""));
            }
            if (q.Fittings > 0) // the bungalow's (ADR 0291): cheaper from your open hardware store
            {
                long full = Sim.Core.Market.MarketRules.Indexed(ctx.Sim, q.Kind.Fittings * q.Units);
                string label = q.Fittings < full ? s.Get("build.cardFittingsStore", "saved", ctx.Fmt.Coins(full - q.Fittings)) : s.Get("build.cardFittings");
                vm.Rows.Add(new ConfirmRowVm(label, "− " + ctx.Fmt.Coins(q.Fittings)));
            }
            vm.Rows.Add(new ConfirmRowVm(q.Firm ? s.Get("build.cardFirm", "days", ctx.Fmt.Integer(q.MasonDays)) : q.Gang ? s.Get("build.cardGang", "days", ctx.Fmt.Integer(q.MasonDays)) : masons ?? s.Get("build.cardMasons", "days", ctx.Fmt.Integer(q.MasonDays), "n", ctx.Fmt.Integer(q.Masons.Count)), "− " + ctx.Fmt.Coins(q.MasonPay)));
            vm.Rows.Add(new ConfirmRowVm(s.Get(afterKey), ctx.Fmt.Coins(after), total: true));
        }

        /// <summary>What your kiln's bricks save on a build: the trader's price less what they cost it, in words ("" without a kiln's bricks).</summary>
        internal static string KilnSaving(ViewContext ctx, BuildQuote q)
        {
            if (q.KilnBricks <= 0) return "";
            long saving = Sim.Core.Market.MarketRules.Indexed(ctx.Sim, q.KilnBricks * ConstructionRules.Def(ctx.Sim).BrickPrice) - q.KilnCost;
            return saving > 0 ? " " + ctx.Strings.Get("build.kilnSaving", "saving", ctx.Fmt.Coins(saving)) : "";
        }

        /// <summary>When the building just started will be ready, in words: what it waits for, or that the masons start now.</summary>
        internal static string Timing(ViewContext ctx, Simulation after, bool yours)
        {
            var s = ctx.Strings;
            List<BuildProject> all = after.State.Township.Projects;
            if (all.Count == 0) return null;
            BuildProject p = all[all.Count - 1];
            string money = s.Get(yours ? "build.moneyYours" : "build.moneyTown");
            if (p.Working) return s.Get(ConstructionRules.Def(after).Kind(p.Kind).Direct ? "build.timingDirect" : "build.timingNow", "time", ctx.Fmt.Duration(p.ReadyAt - after.State.Clock.SimTime)) + " " + money;
            return s.Get("build.timingHeld", "good", Good(ctx, ConstructionRules.Missing(after, p)), "time", ctx.Fmt.Duration(ConstructionRules.EstimateReady(after, p))) + " " + money;
        }

        // ---- the alert ----

        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!ConstructionRules.On(sim)) return;
            var s = ctx.Strings;
            foreach (BuildProject p in sim.State.Township.Projects)
            {
                if (p.Working || p.Owner == BuildProject.Builders) continue;
                list.Add(new AlertVm
                {
                    Level = AlertLevel.Info, Text = s.Get("alert.buildHeld", "what", Name(ctx, p), "good", Good(ctx, ConstructionRules.Missing(sim, p))),
                    Action = ActionVm.Open("materials", s.Get("action.open"), new SheetRequest(Kind, 0)),
                });
            }
        }
    }

    public static partial class WhyView
    {
        private static WhyVm BuildWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ConstructionDefs(sim, out Sim.Core.Definitions.ConstructionDef d);
            int row = (int)(id % 100);
            long projectId = id / 100;
            BuildProject p = projectId == 0 ? null : sim.State.Township.Projects.Find(x => x.Id == projectId);
            WhyVm vm;
            if (row >= BuildingSheet.StockBricks && row <= BuildingSheet.StockTimber || row == BuildingSheet.StockSteel)
            {
                int g = row == BuildingSheet.StockSteel ? 3 : row - BuildingSheet.StockBricks;
                vm = New(ctx, "why.build.stock.title", BuildingSheet.Amount(ctx, g, ConstructionRules.Left(sim, g)));
                Row(vm, ctx, "why.build.stock.limit", BuildingSheet.Amount(ctx, g, ConstructionRules.Limit(sim, g)));
                Row(vm, ctx, "why.build.stock.taken", BuildingSheet.Amount(ctx, g, ConstructionRules.Limit(sim, g) - ConstructionRules.Left(sim, g)));
                Text(vm, ctx, "why.build.stock.text", "hour", ctx.Fmt.Integer(d.RestockHour));
                return vm;
            }
            if (row == BuildingSheet.Store)
            {
                vm = New(ctx, "why.build.store.title", ctx.Fmt.Percent(Sim.Core.Business.HardwareRules.Def(sim).CostShare));
                Text(vm, ctx, "why.build.store.text");
                return vm;
            }
            if (row == BuildingSheet.FromKiln)
            {
                vm = New(ctx, "why.build.kiln.title", ctx.Fmt.Integer(ConstructionRules.KilnToday(sim)));
                Text(vm, ctx, "why.build.kiln.text", "share", ctx.Fmt.Percent(Sim.Core.Business.BusinessRules.Defs(sim).Types.First(x => x.IsKiln).Kiln.TraderShare));
                return vm;
            }
            if (row == BuildingSheet.MasonsTown)
            {
                int all = ConstructionRules.AllMasons(sim).Count, free = ConstructionRules.FreeMasons(sim).Count;
                vm = New(ctx, "why.build.masonsTown.title", ctx.Fmt.Integer(all));
                Row(vm, ctx, "why.build.masonsTown.kept", ctx.Fmt.Integer(all - free));
                Row(vm, ctx, "why.build.masonsTown.free", ctx.Fmt.Integer(free));
                Text(vm, ctx, "why.build.masonsTown.text", "day", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.MasonDay)));
                return vm;
            }
            if (row == BuildingSheet.BuildersHomes)
            {
                vm = New(ctx, "why.build.builders.title", ctx.Fmt.Integer(ConstructionRules.BuildersProjects(sim)));
                Row(vm, ctx, "why.build.builders.after", ctx.Fmt.Integer(ConstructionRules.BuildersProjects(sim)));
                Text(vm, ctx, "why.build.builders.text");
                return vm;
            }
            if (p == null) { vm = New(ctx, "why.build.gone.title", s.Get("build.building")); Row(vm, ctx, "why.build.gone.row", s.Get("build.allIn")); return vm; }
            Sim.Core.Definitions.BuildKindDef k = d.Kind(p.Kind);
            switch (row)
            {
                case BuildingSheet.Bricks: case BuildingSheet.Cement: case BuildingSheet.Timber: case BuildingSheet.Steel:
                    int g = row == BuildingSheet.Steel ? 3 : row - 1;
                    vm = New(ctx, "why.build.good.title", BuildingSheet.Amount(ctx, g, ConstructionRules.Need(sim, p, g)), "good", BuildingSheet.Good(ctx, g));
                    Row(vm, ctx, "why.build.good.got", BuildingSheet.Amount(ctx, g, ConstructionRules.Got(p, g)));
                    Row(vm, ctx, "why.build.good.limit", BuildingSheet.Amount(ctx, g, ConstructionRules.Limit(sim, g)));
                    Text(vm, ctx, "why.build.good.text", "good", BuildingSheet.Good(ctx, g));
                    return vm;
                case BuildingSheet.Masons:
                    vm = New(ctx, "why.build.masons.title", p.ByFirm ? s.Get("build.byFirm") : p.Gang ? s.Get("build.gang") : s.Get("build.masonsN", "n", ctx.Fmt.Integer(p.Masons.Count)));
                    Row(vm, ctx, "why.build.masons.days", ctx.Fmt.Integer(k.MasonDays * p.Units));
                    Row(vm, ctx, "why.build.masons.pay", Money(ctx, p.MasonPay));
                    Text(vm, ctx, p.Gang ? "why.build.masons.gang" : "why.build.masons.text", "day", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.MasonDay)));
                    return vm;
                case BuildingSheet.Ready:
                    vm = New(ctx, "why.build.ready.title", s.Get("build.about", "time", ctx.Fmt.Duration(ConstructionRules.EstimateReady(sim, p))));
                    Row(vm, ctx, "why.build.ready.hours", ctx.Fmt.Integer(p.Hours));
                    Text(vm, ctx, "why.build.ready.text");
                    return vm;
                default:
                    vm = New(ctx, "why.build.status.title", p.Working ? s.Get("build.building") : s.Get("build.waitingFor", "good", BuildingSheet.Good(ctx, ConstructionRules.Missing(sim, p))));
                    Row(vm, ctx, "why.build.status.paid", Money(ctx, p.Paid));
                    Text(vm, ctx, "why.build.status.text");
                    return vm;
            }
        }

        private static void ConstructionDefs(Simulation sim, out Sim.Core.Definitions.ConstructionDef d) { d = ConstructionRules.Def(sim); }
    }
}
