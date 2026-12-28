using System;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The hospital's page on its two acres and its commission card (spec 049 §3.3, US-349, Preview 81): what the town's care would become beside what it is, the plan and its ways to pay; then who is cared
    /// for, what that does and what it saved. The care's own rows keep the clinic's *Why?*s; the rest is the <see cref="Why"/> source.
    /// </summary>
    public static class HospitalSheet
    {
        public const string Why = "hospital", ClinicWhy = "clinic";
        public const int Room = 1, Epidemic = 2, Whole = 3, Share = 4, Built = 5, Upkeep = 6, Needs = 7, Paid = 8, Once = 9, People = 10, Places = 11;

        private static LineVm Row(ViewContext ctx, string key, string value, int row, string why = Why) { return new LineVm(ctx.Strings.Get(key), value, why, row); }

        private static string Coins(ViewContext ctx, long n) { return ctx.Fmt.Coins(n); }

        private static string Int(ViewContext ctx, int n) { return ctx.Fmt.Integer(n); }

        private static string UpkeepText(ViewContext ctx) { return ctx.Strings.Get("hospital.upkeepValue", "amount", Coins(ctx, HospitalRules.Upkeep(ctx.Sim))); }

        /// <summary>The town's care now, 0 to 1: its funding and the room there is, nothing with nobody to give it.</summary>
        private static Fixed Now(Simulation sim) { return ClinicRules.EffectTown(sim); }

        /// <summary>The same with the hospital open, at today's Health service, so the two compare like with like.</summary>
        private static Fixed With(Simulation sim)
        {
            int served = ClinicRules.Served(sim), room = ClinicRules.Capacity(sim) + HospitalRules.Def(sim).Places;
            return ClinicRules.Condition(sim) * (served <= room ? Fixed.One : Fixed.FromRatio(room, served));
        }

        internal static void Fill(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!HospitalRules.On(sim) || !TownshipRules.TownReached(sim)) return; // before the Town it is a kept plot
            var s = ctx.Strings;
            DistrictBuildStatus status = HospitalRules.State(sim).Status;
            vm.Title = s.Get("hospital.title");
            vm.Subtitle = s.Get(status == DistrictBuildStatus.None ? "college.plotLine" : status == DistrictBuildStatus.Building ? "college.buildingLine" : HospitalRules.Working(sim) ? "hospital.openLine" : "hospital.stoppedLine");
            vm.Icon = status == DistrictBuildStatus.Building ? "village_hospital_site" : "village_hospital";
            if (status == DistrictBuildStatus.None) Plan(ctx, vm);
            else if (status == DistrictBuildStatus.Building) Building(ctx, vm);
            else Open(ctx, vm);
        }

        private static void Plan(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HospitalDef d = HospitalRules.Def(sim);
            ClinicDef c = ClinicRules.Def(sim);
            int served = ClinicRules.Served(sim), room = ClinicRules.Capacity(sim);
            Fixed now = Now(sim), then = With(sim);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrDoes")));
            LineVm places = Row(ctx, "hospital.room", s.Get("hospital.roomValue", "n", Int(ctx, d.Places)), Room);
            places.Note = !ClinicRules.InPost(sim) ? s.Get("hospital.roomNoDoctor") : s.Get(served > room ? "hospital.roomThin" : "hospital.roomFine", "room", Int(ctx, room), "n", Int(ctx, served));
            vm.Lines.Add(places);
            string Pct(Fixed f) { return ctx.Fmt.Percent(f); }
            void Compare(string key, string words, Fixed with, Fixed today) { vm.Lines.Add(Row(ctx, key, s.Get("hospital.not", "with", s.Get(words, "pct", Pct(with * then)), "now", Pct(today * now)), Room)); }
            Compare("clinic.eSick", "clinic.eFewer", d.SickCut, c.SickCut);
            Compare("clinic.eLoss", "clinic.eLess", d.LossCut, c.LossCut);
            Compare("clinic.eGain", "clinic.eFaster", d.GainBoost, c.GainBoost);
            Compare("clinic.eDeath", "clinic.eLess", d.DeathCut, c.DeathCut);
            AddEpidemic(ctx, vm);
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrPlan")));
            vm.Lines.Add(Row(ctx, "solar.whole", Coins(ctx, HospitalRules.Cost(sim)), Whole));
            vm.Lines.Add(Row(ctx, "station.share", s.Get("station.shareValue", "pct", SecondarySheet.Whole(ctx, d.Share), "amount", Coins(ctx, HospitalRules.Share(sim))), Share));
            vm.Lines.Add(Row(ctx, "enlarge.ready", ctx.Fmt.Duration(d.BuildHours * 3600L), Built));
            vm.Lines.Add(Row(ctx, "enlarge.upkeep", UpkeepText(ctx), Upkeep));
            bool water = HospitalRules.HasWater(sim), grid = HospitalRules.HasGrid(sim);
            bool stopped = !water && (UtilityRules.Built(sim, UtilityDef.Tower) || UtilityRules.Built(sim, UtilityDef.Treatment)); // it stands, but Utilities is paid too little for it to work
            LineVm needs = Row(ctx, "solar.needs", s.Get(stopped ? (grid ? "hospital.needsWaterPaid" : "hospital.needsBothPaid") : water && grid ? "hospital.needsHave" : water ? "hospital.needsGrid" : grid ? "hospital.needsWater" : "hospital.needsBoth"), Needs);
            if (!water || !grid) { needs.Note = s.Get(stopped ? "hospital.needsPaidNote" : "hospital.needsNote"); needs.NoteTone = Tone.Warn; }
            vm.Lines.Add(needs);
            foreach (LineVm l in vm.Lines) l.ValueRight = l.Note == null;
            if (stopped)
            {
                vm.Actions.Add(ActionVm.Open("budget", s.Get("civic.openBudget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)));
                return;
            }
            if (!water || !grid)
            {
                vm.Actions.Add(ActionVm.Open("needs", s.Get(water ? "solar.seeGrid" : "hospital.seeWater"), new SheetRequest("Tile", UtilityRules.Def(sim, water ? UtilityDef.Grid : UtilityDef.Tower).Tile)));
                return;
            }
            long share = HospitalRules.Share(sim), cash = TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0, net = ElectionSheet.Net(sim, share);
            ElectionSheet.Conduct(ctx, vm);
            DebtSheet.AddPayRows(ctx, vm, d.Work, share, cash < net ? UtilityRules.TopUp(sim, net) : 0);
        }

        /// <summary>How long an epidemic lasts with it, beside how long it lasts without.</summary>
        private static void AddEpidemic(ViewContext ctx, SheetVm vm)
        {
            vm.Lines.Add(Row(ctx, "hospital.epidemic", ctx.Strings.Get("hospital.epidemicValue", "n", Int(ctx, HospitalRules.Def(ctx.Sim).EpidemicDays), "not", Int(ctx, EventRules.Def(ctx.Sim).EpidemicDef.Days)), Epidemic));
        }

        private static void Building(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("station.hdrBuilding")));
            vm.Lines.Add(Row(ctx, "station.readyIn", ctx.Fmt.Duration(HospitalRules.State(sim).ReadyAt - ctx.Now), Built));
            vm.Lines.Add(Row(ctx, "solar.paid", Coins(ctx, HospitalRules.State(sim).Share), Paid));
            int served = ClinicRules.Served(sim), room = ClinicRules.Capacity(sim) + HospitalRules.Def(sim).Places;
            vm.Lines.Add(Row(ctx, "hospital.once", s.Get(room >= served ? "hospital.onceAll" : "hospital.onceSome", "room", Int(ctx, room), "n", Int(ctx, served)), Once));
            vm.Lines.Add(Row(ctx, "college.upkeepOnce", UpkeepText(ctx), Upkeep));
            foreach (LineVm l in vm.Lines) l.ValueRight = true;
        }

        private static void Open(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!HospitalRules.Working(sim)) vm.Lines.Add(new LineVm(s.Get("hospital.stoppedNote"), null) { Banner = true, NoteTone = Tone.Warn });
            int served = ClinicRules.Served(sim), room = ClinicRules.Capacity(sim), hospital = HospitalRules.Places(sim);
            bool cares = ClinicRules.Cares(sim);
            int cared = cares ? Math.Min(served, room) : 0;
            vm.Lines.Add(LineVm.Header(s.Get("hospital.hdrWho")));
            vm.Lines.Add(Row(ctx, "hospital.people", s.Get(cares && room >= served ? "hospital.peopleAll" : "hospital.peopleSome", "n", Int(ctx, cared), "of", Int(ctx, served)), People));
            vm.Lines.Add(Row(ctx, "hospital.room", s.Get("hospital.placesValue", "all", Int(ctx, room), "hospital", Int(ctx, hospital), "clinic", Int(ctx, room - hospital)), Places));
            Fixed e = Now(sim);
            vm.Lines.Add(LineVm.Header(s.Get("hospital.hdrDoes")));
            vm.Lines.Add(Row(ctx, "clinic.eSick", s.Get("clinic.eFewer", "pct", ctx.Fmt.Percent(ClinicRules.SickCut(sim) * e)), ClinicSheet.EffSick, ClinicWhy));
            vm.Lines.Add(Row(ctx, "clinic.eLoss", s.Get("clinic.eLess", "pct", ctx.Fmt.Percent(ClinicRules.LossCut(sim) * e)), ClinicSheet.EffLoss, ClinicWhy));
            vm.Lines.Add(Row(ctx, "clinic.eGain", s.Get("clinic.eFaster", "pct", ctx.Fmt.Percent(ClinicRules.GainBoost(sim) * e)), ClinicSheet.EffGain, ClinicWhy));
            vm.Lines.Add(Row(ctx, "clinic.eDeath", s.Get("clinic.eLess", "pct", ctx.Fmt.Percent(ClinicRules.DeathCut(sim) * e)), ClinicSheet.EffDeath, ClinicWhy));
            if (HospitalRules.Working(sim)) AddEpidemic(ctx, vm);
            ClinicSheet.AddSaved(ctx, vm);
            vm.Lines.Add(LineVm.Header(s.Get("hospital.title")));
            vm.Lines.Add(Row(ctx, "enlarge.upkeep", UpkeepText(ctx), Upkeep));
            foreach (LineVm l in vm.Lines) l.ValueRight = true;
            vm.Actions.Add(ActionVm.Open("budget", s.Get("civic.openBudget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)));
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after)
        {
            var s = ctx.Strings;
            vm.Title = s.Get("hospital.cardTitle");
            vm.Subtitle = s.Get("civic.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), Coins(ctx, sim.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("station.cardRow"), "− " + Coins(ctx, sim.State.Treasury.Cash - after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), Coins(ctx, after.State.Treasury.Cash), total: true));
            vm.Note = s.Get("hospital.cardNote", "days", Int(ctx, (HospitalRules.Def(sim).BuildHours + 23) / 24), "n", Int(ctx, HospitalRules.Def(sim).Places));
        }

        internal static void Guard(ViewContext ctx, ConfirmCardVm vm)
        {
            var s = ctx.Strings;
            long added = HospitalRules.Upkeep(ctx.Sim), shortBy = TreasuryRules.ShortBy(ctx.Sim, added);
            vm.Warning = s.Get("hospital.guardAdds", "amount", Coins(ctx, added)) + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", Coins(ctx, shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }
    }

    public static partial class WhyView
    {
        private static WhyVm HospitalWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HospitalDef d = HospitalRules.Def(sim);
            string Int(int n) { return ctx.Fmt.Integer(n); }
            int served = ClinicRules.Served(sim), room = ClinicRules.Capacity(sim);
            WhyVm vm;
            switch ((int)id)
            {
                case HospitalSheet.Room:
                case HospitalSheet.Once:
                    vm = New(ctx, "why.hospital.room.title", s.Get("hospital.roomValue", "n", Int(d.Places)));
                    Row(vm, ctx, "why.hospital.room.now", Int(room));
                    Row(vm, ctx, "why.hospital.room.served", Int(served));
                    Row(vm, ctx, "why.clinic.e.service", ctx.Fmt.Percent(ClinicRules.Condition(sim)));
                    if (served > room) Text(vm, ctx, "why.hospital.room.thin");
                    Text(vm, ctx, "why.hospital.room.text");
                    return vm;
                case HospitalSheet.People:
                case HospitalSheet.Places:
                    vm = New(ctx, "why.hospital.people.title", Int(room));
                    Row(vm, ctx, "why.hospital.room.served", Int(served));
                    Row(vm, ctx, "why.hospital.people.hospital", Int(HospitalRules.Places(sim)));
                    Row(vm, ctx, "why.hospital.people.clinic", Int(room - HospitalRules.Places(sim)));
                    Text(vm, ctx, "why.hospital.people.text");
                    return vm;
                case HospitalSheet.Epidemic:
                    vm = New(ctx, "why.hospital.epidemic.title", s.Get("hospital.epidemicValue", "n", Int(d.EpidemicDays), "not", Int(EventRules.Def(sim).EpidemicDef.Days)));
                    Row(vm, ctx, "why.hospital.epidemic.left", ctx.Fmt.Percent(d.EpidemicFactor));
                    Row(vm, ctx, "why.hospital.epidemic.clinic", ctx.Fmt.Percent(EventRules.Def(sim).EpidemicDef.ClinicFactor));
                    Text(vm, ctx, "why.hospital.epidemic.text");
                    return vm;
                case HospitalSheet.Whole:
                    vm = New(ctx, "why.solar.whole.title", Money(ctx, HospitalRules.Cost(sim)));
                    Text(vm, ctx, "why.solar.whole.text");
                    return vm;
                case HospitalSheet.Share:
                case HospitalSheet.Paid:
                    vm = New(ctx, "why.solar.share.title", Money(ctx, id == HospitalSheet.Paid ? HospitalRules.State(sim).Share : HospitalRules.Share(sim)));
                    Row(vm, ctx, "why.station.share.whole", Money(ctx, HospitalRules.Cost(sim)));
                    Row(vm, ctx, "why.station.share.part", SecondarySheet.Whole(ctx, d.Share));
                    Text(vm, ctx, "why.solar.share.text");
                    return vm;
                case HospitalSheet.Built:
                    vm = New(ctx, "why.solar.ready.title", ctx.Fmt.Duration(HospitalRules.State(sim).Status == DistrictBuildStatus.Building ? HospitalRules.State(sim).ReadyAt - ctx.Now : d.BuildHours * 3600L));
                    Text(vm, ctx, "why.enlarge.ready.district");
                    return vm;
                case HospitalSheet.Needs:
                    vm = New(ctx, "why.hospital.needs.title", "");
                    Text(vm, ctx, "why.hospital.needs.text");
                    return vm;
                default:
                    vm = New(ctx, "why.solar.upkeep.title", Money(ctx, HospitalRules.Upkeep(sim)));
                    Row(vm, ctx, "why.civic.upkeep.base", Money(ctx, d.Upkeep));
                    Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.hospital.upkeep.text");
                    return vm;
            }
        }
    }
}
