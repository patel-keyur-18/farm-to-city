using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;

namespace Sim.View.Views
{
    /// <summary>How a player command asks first (spec 008 §3.15, ADR 0101 §12), as Hay Day: everyday play is one tap.</summary>
    public enum ConfirmKind
    {
        /// <summary>One tap, no card.</summary>
        Everyday = 0,

        /// <summary>Card B: spending on something that lasts; a normal tap on the card.</summary>
        Tap = 1,

        /// <summary>Card C: selling, closing, destroying or ending; the red button is held.</summary>
        Hold = 2,

        /// <summary>Not a player's action: the clock, a new game, the developer panel.</summary>
        System = 3,
    }

    /// <summary>Every command sorted into everyday, tap or hold. <c>ConfirmTests.EveryCommand</c> fails when a command is left out.</summary>
    public static class ConfirmRules
    {
        private static readonly Dictionary<Type, ConfirmKind> Kinds = Build();

        private static Dictionary<Type, ConfirmKind> Build()
        {
            var k = new Dictionary<Type, ConfirmKind>();
            void Add(ConfirmKind kind, params Type[] types) { foreach (Type t in types) k[t] = kind; }
            Add(ConfirmKind.Tap, typeof(WidenRoad), typeof(SignContract), typeof(LetUnit), typeof(AnswerLease), typeof(BuildCleaningPlant), typeof(SponsorStudent), typeof(SendToCollege), typeof(GiveFamilyPost), typeof(MoveShop), typeof(HireHelper), typeof(PayPlanShare), typeof(FileMotion), typeof(BuyTownBond), typeof(BuyShares), typeof(BuildToSell), typeof(EnlargeBusiness), typeof(BuyParcel), typeof(BuildFamilyHouse), typeof(UpgradeHouse), typeof(PutUpBigBuilding), typeof(SetHouseLayout), typeof(UpgradeHome), typeof(BuildHandHut), typeof(BuildSchool), typeof(BuildShed), typeof(FoundBusiness),
                typeof(BuyMachine), typeof(LeaseMachine), typeof(HireMachine), typeof(InstallPump), typeof(DrillBorewell), typeof(BuildChannel), typeof(LayDrip),
                typeof(BuildSilagePit), typeof(BuyChaffCutter), typeof(FitSolarPanel), typeof(BuyGodown), typeof(RentWarehouse), typeof(RentColdStore), typeof(PlantOrchard), typeof(PlantTree), typeof(BuyAnimal), typeof(TakeLoan), typeof(RestructureLoan),
                typeof(OfferContract), typeof(OfferTownsperson), typeof(HireManager), typeof(HireGeneralManager), typeof(RenewContract), typeof(SendOnCourse), typeof(StartAdultClass), typeof(SetSavingsCover), typeof(GiveToTreasury), typeof(GiftSecondarySchool), typeof(ListParcel), typeof(CancelSale), typeof(SetMarketing), typeof(ZoneParcel), typeof(WidenTownPlan), typeof(BuyEstatePlot), typeof(LeaseEstatePlot), typeof(LeaseOutLand), typeof(EndLease), typeof(CommissionWorks), typeof(BuildWatchPost), typeof(PostTrafficPolice), typeof(AnswerEvent), typeof(AcceptContract), typeof(PetitionRoad), typeof(PaveRoad), typeof(RepairRoad), typeof(RepairBuilding), typeof(BuildClinic), typeof(BuildDoctorQuarters), typeof(EnactPolicy), typeof(AnswerPetition), typeof(ScheduleFestival), typeof(BuyBackShare), typeof(SetNightShift), typeof(SetBenefit), typeof(PutRevision));
            Add(ConfirmKind.Hold, typeof(EndContract), typeof(StopScholarship), typeof(LeaveCollege), typeof(SellTownBond), typeof(SellShares), typeof(SellParcel), typeof(SellMachine), typeof(SellAnimal), typeof(SellOrchardOnTrees), typeof(CloseBusiness), typeof(ClearField),
                typeof(ClearOrchard), typeof(RemoveTree), typeof(DismissHand), typeof(LetWorkerGo), typeof(DismissManager), typeof(DismissGeneralManager), typeof(DismissSupervisor), typeof(TakeDownWatchPost), typeof(StopTrafficPolice), typeof(ListBusiness), typeof(RepealPolicy), typeof(AcceptBuyOut), typeof(EndEstateLease),
                typeof(NarrowTownPlan)); // putting your own land back costs the betterment charge again (ADR 0310)
            Add(ConfirmKind.Everyday, typeof(ChooseTitle), typeof(LetHelpersGo), typeof(Sow), typeof(Harvest), typeof(Spray), typeof(PickFruit), typeof(PickGarden), typeof(SowGarden), typeof(PickOrchard),
                typeof(SellToTrader), typeof(DeliverOrder), typeof(GoToMandi), typeof(Buy), typeof(BuyMedicine), typeof(HireLabourers), typeof(Offer), typeof(Withdraw),
                typeof(SetBorewellAcres), typeof(SetBusiness), typeof(SetBuyGreenFodder), typeof(SetKeepHeifers), typeof(SetMilkRound), typeof(LetShop), typeof(EndShopLease), typeof(RenewShopLease), typeof(SetHireOut), typeof(SetMachineOperator), typeof(ClearMachineOperator), typeof(SetDietPlan), typeof(SetEatFromStore), typeof(SetLabourSplit),
                typeof(SetLongDays), typeof(SetDesks), typeof(SetOutsiders), typeof(RefuseOffer), typeof(SetMillShare), typeof(SetTruckRate), typeof(SetBusFare), typeof(SetBusRoads), typeof(LetToSell), typeof(SetBuyOnlyIfPays), typeof(SetMustardGrain), typeof(SetMaintenance), typeof(SetMix), typeof(SetPumpAcres), typeof(SetShop), typeof(SetStallGoods), typeof(SetTerms), typeof(SetManagerTarget), typeof(JoinHolding), typeof(LeaveHolding), typeof(SetHoldingTarget), typeof(CancelBusinessSale), typeof(AcceptDeal), typeof(DeclineDeal), typeof(SetTuitionFee), typeof(SetFeePreset), typeof(SetDish), typeof(SetStandingOrder), typeof(SetKhata), typeof(SetKhataLimit), typeof(CutOffHousehold),
                typeof(SetWorkHours), typeof(ClearStandingOrder), typeof(UnzoneParcel), typeof(PutCash), typeof(TakeCash), typeof(CheckReference), typeof(Interview), typeof(PostJob),
                typeof(RepayLoan), typeof(DepositSavings), typeof(WithdrawSavings), typeof(CoverFromSavings), typeof(TakeBackSavingsCover), typeof(LetGodown), typeof(RunBusinessYourself), typeof(KeepRunningYourself), typeof(SetSupplyMode), typeof(SetSupplyCap), typeof(AnswerHrEvent), typeof(AnswerFamilyRequest), typeof(RenewLease), typeof(PostCivicJob), typeof(DismissStaff), typeof(SetBudget), typeof(AcceptBudget), typeof(SetTaxRate), typeof(UndoTaxRate), typeof(SeeCount), typeof(SeeScandal), typeof(SetPlantLine), typeof(SetPlantOwn), typeof(SeeTaxTour), typeof(SeePolicyTour), typeof(SeeChapter),
                typeof(CompleteStep), typeof(SkipFirstSession), typeof(FindCodexCards), typeof(ReadCodexCard), typeof(HearAdvisors), typeof(SetCropInsurance), typeof(SetPropertyInsurance), typeof(SetBusinessInsurance),
                typeof(NameTown), typeof(SetFamilyName), typeof(Rename), typeof(Marry), typeof(NotYet), typeof(SetWantChild), typeof(NameChild), typeof(SetFamilyWork), typeof(AnswerMatch), typeof(DeclineScholarship), typeof(AnswerScholarPost)); // the scholarship cards are their own confirm; the naming card is its own confirm: a rename shows its price on its button (spec 034 §3.1), a wedding card its cost (spec 035 §3.2, §3.6); a switch or a work choice is undone by tapping again
            Add(ConfirmKind.System, typeof(AdvanceTo), typeof(DebugAdvance), typeof(DebugNextEra), typeof(LiveRun), typeof(NewGame), typeof(Sync));
            return k;
        }

        /// <summary>The kind a command type is sorted as; <see cref="ConfirmKind.System"/> only for the clock and the developer's.</summary>
        public static bool TryKind(Type commandType, out ConfirmKind kind) { return Kinds.TryGetValue(commandType, out kind); }

        public static ConfirmKind Of(Command c) { return Kinds.TryGetValue(c.GetType(), out ConfirmKind k) ? k : ConfirmKind.Everyday; }

        public static IEnumerable<Type> Sorted { get { return Kinds.Keys; } }
    }

    /// <summary>One row of a confirm card: what it is, its coins, and whether it is the bold total.</summary>
    public sealed class ConfirmRowVm
    {
        public string Label { get; }
        public string Value { get; }
        public bool Total { get; }

        internal ConfirmRowVm(string label, string value, bool total = false)
        {
            Label = label;
            Value = value;
            Total = total;
        }
    }

    /// <summary>
    /// A confirm card (spec 008 §3.15): a question, its numbers, a safe button and the action. A hold card's action is held for
    /// <see cref="HoldMillis"/>; a tap card's is a normal tap.
    /// </summary>
    public sealed class ConfirmCardVm
    {
        public string Title { get; internal set; }
        public string Subtitle { get; internal set; }
        public List<ConfirmRowVm> Rows { get; } = new List<ConfirmRowVm>();
        public string Warning { get; internal set; }

        /// <summary>A plain good note in green above the warning, or null.</summary>
        public string Note { get; internal set; }

        /// <summary>The note is good news in green, not a warning (the budget card's "nothing breaks").</summary>
        public bool Reassure { get; internal set; }

        /// <summary>Its rows sit closer, so every price shows with the largest text (Preview 76).</summary>
        public bool Tight { get; internal set; }

        /// <summary>The big safe button ("Not now", "Keep my land").</summary>
        public string SafeLabel { get; internal set; }

        /// <summary>The action's button ("Buy for 4,80,000", "Hold to sell").</summary>
        public string GoLabel { get; internal set; }
        public bool Hold { get; internal set; }
        public int HoldMillis { get; internal set; }

        /// <summary>What the command changes, as the sim itself computes it on a copy: cash paid (negative) or received, and the loan taken or repaid.</summary>
        public long CashChange { get; internal set; }
        public long LoanTaken { get; internal set; }
        public long LoanRepaid { get; internal set; }
    }

    /// <summary>Builds a command's confirm card from what the command would really do, run on a copy of the state (so the numbers are the sim's own).</summary>
    public static class ConfirmCards
    {
        /// <summary>The card for a command, or null when it is everyday or the sim would refuse it anyway (the refusal then shows as it does today).</summary>
        private static Sim.Core.Town.BuildQuote HouseQuote(Sim.Core.Simulation sim, BuildFamilyHouse c)
        {
            return Sim.Core.Town.ConstructionRules.Quote(sim, c.Pucca ? Sim.Core.Definitions.UpgradeDef.New : "family_house", Sim.Core.Town.BuildProject.Yours, 1);
        }

        public static ConfirmCardVm For(ViewContext ctx, Command c)
        {
            ConfirmKind kind = ConfirmRules.Of(c);
            if (kind != ConfirmKind.Tap && kind != ConfirmKind.Hold) return null;
            if (c is AnswerPetition promise && promise.Closes != 0) return null; // a promise costs nothing and ends nothing: it is its own choice sheet
            if (c is RepealPolicy undo && ctx.Sim.State.Treasury != null && ctx.Sim.State.Treasury.Policies[(int)undo.Policy].PaidCloses == 0) return null; // never paid: taking it back costs nothing and ends at once
            if (c is EndLease cancel && Sim.Core.Town.LandLeaseRules.StatusOf(ctx.Sim.State.Land.Parcels[ctx.Sim.Config.Game.Map.IndexOfParcel(cancel.ParcelId)]) == Sim.Core.Land.LeaseStatus.Starting) return null; // not started: cancelling costs nothing and ends at once
            if (c is EnactPolicy keep && ctx.Sim.State.Treasury != null && ctx.Sim.State.Treasury.Policies[(int)keep.Policy].Repealing) return null; // keeping a policy that is ending costs nothing new
            if (c is AnswerLease renewed && renewed.Renew) return null; // keeping a shop costs nothing: it is just done
            Simulation sim = ctx.Sim;
            CommandResult result = sim.Preview(c, out Simulation after);
            if (!result.Accepted) return null;
            var s = ctx.Strings;
            string name = c.GetType().Name;
            long cash = after.State.Ledger.Cash - sim.State.Ledger.Cash;
            bool offer = OfferCost(sim, c, out long offerCost, out Sim.Core.Business.Business payer);
            if (offer) cash = -offerCost;
            if (c is AnswerEvent && cash == 0) return null; // a choice that costs nothing is just answered (spec 027 §3.1)
            if ((c is RentWarehouse || c is RentColdStore) && cash == 0) return null; // stopping or cutting the rent spends nothing: no card (ADR 0103)
            if (c is SetBenefit give && !give.On) return null; // stopping one spends nothing
            if (c is SetNightShift stop && !stop.On) return null; // stopping it spends nothing: no card
            if (c is SetMarketing spend0 && (ctx.Sim.State.Businesses?.Find(spend0.BusinessId) is Sim.Core.Business.Business shop0) && Sim.Core.Market.MarketRules.Indexed(ctx.Sim, spend0.Budget) <= shop0.SpendSeason) return null; // a budget already paid for this season, or none: nothing to spend
            if (c is SetSavingsCover cover && !cover.Always) return null; // back to Ask me: nothing can move, so nothing to ask
            if (c is ZoneParcel && cash == 0) return null; // between town uses nothing is paid: it is just done
            bool byBusiness = !offer && cash == 0 && !(c is CloseBusiness) && BusinessPays(sim, after, out offerCost, out payer);
            if (byBusiness) cash = -offerCost;
            if (c is SetBenefit && cash == 0) return null; // the festival bonus: paid on the day
            long owedBefore = Owed(sim), owedAfter = Owed(after);
            long taken = NewLoans(sim, after, out Loan newest);
            long repaid = System.Math.Max(0, owedBefore - owedAfter);
            var vm = new ConfirmCardVm
            {
                Title = c is ScheduleFestival ? null : s.Get("confirm." + name + ".title"), Subtitle = Subject(ctx, c), Hold = kind == ConfirmKind.Hold, HoldMillis = ctx.Ui.ConfirmHoldMillis,
                CashChange = cash, LoanTaken = taken, LoanRepaid = repaid,
            };
            if (c is SetSavingsCover) Standing(ctx, vm);
            else if (c is GiveToTreasury gift) Gift(ctx, vm, gift, after);
            else if (c is BuildFamilyHouse house && house.Financing == null && Sim.Core.Town.ConstructionRules.On(sim)) BuildingSheet.CardRows(ctx, vm, HouseQuote(sim, house), "build.cardNowYours", "build.cardAfterYours", sim.State.Ledger.Cash, after.State.Ledger.Cash);
            else if (c is UpgradeHouse upgrade) UpgradeSheet.Card(ctx, vm, sim, after, upgrade);
            else if (c is PutUpBigBuilding tall && tall.Financing == null) BigBuildingSheet.Card(ctx, vm, sim, after, tall); // spec 047 §3.3, Preview 76
            else if (c is SetHouseLayout convert) FlatViews.ConvertCard(ctx, vm, after, convert);
            else if (c is MoveShop move) ShopMoveSheet.Card(ctx, vm, sim, after, move);
            else if (c is HireHelper helper) TeamView.Card(ctx, vm, helper); // ADR 0387, Preview 101
            else if (c is UpgradeHome && Sim.Core.Farm.HomeRules.Next(sim) is HomeStepDef haveli && haveli.IsProject) // the haveli: materials and masons like any build
                BuildingSheet.CardRows(ctx, vm, Sim.Core.Farm.HomeRules.Quote(sim, haveli).Build, "build.cardNowYours", "build.cardAfterYours", sim.State.Ledger.Cash, after.State.Ledger.Cash);
            else if (c is CommissionWorks works) { if (works.Tender != 0) TenderSheet.Card(ctx, vm, sim, after, works); else { Works(ctx, vm, sim, after, works); GrantRow(ctx, vm, sim, after, works); ConflictSheet.CardRow(ctx, vm, works.WorkId); } }
            else if (c is BuildWatchPost guard) WatchPostSheet.Card(ctx, vm, sim, after, guard); // ADR 0380, Preview 97
            else if (c is PostTrafficPolice hands) TrafficPoliceViews.PostCard(ctx, vm, hands); // ADR 0381, Preview 98
            else if (c is StopTrafficPolice off) TrafficPoliceViews.StopCard(ctx, vm, off);
            else if (c is TakeDownWatchPost down) WatchPostSheet.DownCard(ctx, vm, sim, down);
            else if (c is EnactPolicy enact) Enacting(ctx, vm, sim, after, enact);
            else if (c is PetitionRoad || c is BuildClinic || c is BuildDoctorQuarters || c is GiftSecondarySchool) Road(ctx, vm, cash, taken, after, newest, name);
            else if (c is AnswerPetition) Declining(ctx, vm);
            else if (c is AnswerEvent insured && Sim.Core.Town.EventRules.State(sim)?.Waiting.Find(x => x.Id == insured.EventId) is Sim.Core.Town.PendingEvent repair && Sim.Core.Town.InsuranceRules.RepairPays(sim, repair, insured.Choice) > 0) InsuredRepair(ctx, vm, sim, after, repair, insured.Choice); // US-155: an insured fire's bill, the refund and what you pay
            else if (c is AcceptContract accept) Contracting(ctx, vm, sim, accept);
            else if (c is ScheduleFestival fest) Festival(ctx, vm, sim, after, fest);
            else if (c is RepealPolicy repeal) Repealing(ctx, vm, sim, repeal);
            else if (c is ListParcel || c is CancelSale) Listing(ctx, vm, c);
            else if (c is ListBusiness sellIt) ListingBusiness(ctx, vm, sellIt);
            else if (c is SetNightShift night) NightCard(ctx, vm, night);
            else if (c is SetMarketing marketing) MarketingCard(ctx, vm, marketing);
            else if (c is ZoneParcel zp) Zoning(ctx, vm, zp, after);
            else if (c is WidenTownPlan wp) Widening(ctx, vm, wp);
            else if (c is NarrowTownPlan np) Narrowing(ctx, vm, np, after);
            else if (c is LeaseOutLand || c is EndLease) Leasing(ctx, vm, c);
            else if (c is BuyEstatePlot || c is LeaseEstatePlot || c is EndEstateLease) Plot(ctx, vm, c, after);
            else if (c is EnlargeBusiness enlarge)
            {
                if (Sim.Core.Business.TruckRules.Of(sim)?.Id == enlarge.BusinessId) TruckSheets.BuyCard(ctx, vm, sim, after, enlarge);
                else if (Sim.Core.Business.BusRules.Of(sim)?.Id == enlarge.BusinessId) BusSheets.BuyCard(ctx, vm, sim, after, enlarge);
                else if (sim.State.Businesses.Find(enlarge.BusinessId) is Sim.Core.Business.Business herd && herd.Dairy != null) DairyFarmSheets.EnlargeCard(ctx, vm, after, enlarge, herd, Sim.Core.Business.BusinessRules.TypeOf(sim, herd));
                else if (sim.State.Businesses.Find(enlarge.BusinessId) is Sim.Core.Business.Business desks && desks.It != null) ItSheets.EnlargeCard(ctx, vm, after, enlarge, desks, ItSheets.Type(sim));
                else if (sim.State.Businesses.Find(enlarge.BusinessId)?.Mall != null) MallSheets.EnlargeCard(ctx, vm, after, enlarge, MallSheets.Type(sim));
                else if (sim.State.Businesses.Find(enlarge.BusinessId) is Sim.Core.Business.Business inn && inn.Hotel != null) HotelSheets.EnlargeCard(ctx, vm, after, enlarge, inn, Sim.Core.Business.BusinessRules.TypeOf(sim, inn));
                else MillSheets.EnlargeCard(ctx, vm, sim, after, enlarge);
            }
            else if (c is FoundBusiness herdNew && herdNew.Animal >= 0) DairyFarmSheets.FoundCard(ctx, vm, after, herdNew, sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType(herdNew.TypeId)]);
            else if (c is FoundBusiness clinic && sim.Config.Game.Businesses.IndexOfType(clinic.TypeId) is int at && at >= 0 && sim.Config.Game.Businesses.Types[at].IsClinic) PrivateClinicSheets.FoundCard(ctx, vm, after, clinic, sim.Config.Game.Businesses.Types[at]);
            else if (c is FoundBusiness stay && sim.Config.Game.Businesses.IndexOfType(stay.TypeId) is int hat && hat >= 0 && sim.Config.Game.Businesses.Types[hat].IsHotel) HotelSheets.FoundCard(ctx, vm, after, stay, sim.Config.Game.Businesses.Types[hat]);
            else if (c is FoundBusiness mallNew && mallNew.TypeId == MallSheets.Type(sim)?.Id) MallSheets.FoundCard(ctx, vm, after, mallNew, MallSheets.Type(sim)); // spec 051, Preview 86
            else if (c is FoundBusiness itNew && itNew.TypeId == ItSheets.Type(sim)?.Id) ItSheets.FoundCard(ctx, vm, after, itNew, ItSheets.Type(sim)); // spec 051 §3.5, Preview 87
            else if (c is FoundBusiness exNew && exNew.TypeId == ExportSheets.Type(sim)?.Id) ExportSheets.FoundCard(ctx, vm, after, exNew, ExportSheets.Type(sim)); // spec 052 §3.1, Preview 88
            else if (c is WidenRoad wide) TrafficViews.Card(ctx, vm, after, wide); // spec 053 §3.6, Preview 90
            else if (c is SignContract signs) ExportSheets.SignCard(ctx, vm, signs); // spec 052 §3.3, Preview 89
            else if (c is EndContract over) ExportSheets.EndCard(ctx, vm, over);
            else if (c is LetUnit letUnit) MallSheets.LetCard(ctx, vm, letUnit);
            else if (c is AnswerLease ends) MallSheets.EndCard(ctx, vm, ends);
            else if (c is BuildToSell sell) BuildToSellSheets.Card(ctx, vm, sim, after, sell);
            else if (c is BuyTownBond buyBond) YourBondSheet.BuyCard(ctx, vm, sim, after, buyBond); // spec 040 §3.7, Preview 32
            else if (c is BuyShares buyShares) ShareSheets.BuyCard(ctx, vm, after, buyShares); // spec 053 §3.3, Preview 91
            else if (c is SellShares sellShares) ShareSheets.SellCard(ctx, vm, sellShares);
            else if (c is SellTownBond sellBond) YourBondSheet.SellCard(ctx, vm, sim, after, sellBond);
            else if (c is PaveRoad || c is RepairRoad) RoadWayViews.Card(ctx, vm, sim, after, c); // spec 039, Preview 13
            else if (c is RepairBuilding mend) RepairViews.Card(ctx, vm, sim, after, mend); // spec 046, Preview 70
            else if (c is PayPlanShare share) RivalSheet.ShareCard(ctx, vm, sim, after, share); // spec 041 §3.6, Preview 34
            else if (c is FileMotion) RivalSheet.MotionCard(ctx, vm, sim);
            else if (c is PutRevision) CouncilSheet.VoteCard(ctx, vm); // spec 041 §3.10, Preview 36
            else if (c is DismissGeneralManager) HoldingSheet.DismissCard(ctx, vm, cash);
            else if (c is SponsorStudent sponsor) ScholarSheet.SponsorCard(ctx, vm, sponsor); // spec 043 §3.7, Preview 54
            else if (c is StopScholarship stopped) ScholarSheet.StopCard(ctx, vm, stopped.CitizenId);
            else if (c is SendToCollege send) FamilyCollegeSheet.SendCard(ctx, vm, send); // spec 049 §3.5, Preview 83
            else if (c is LeaveCollege leave) FamilyCollegeSheet.LeaveCard(ctx, vm, leave);
            else if (c is GiveFamilyPost post) FamilyCollegeSheet.PostCard(ctx, vm, post);
            else if (c is BuildCleaningPlant cleaning) PlantSheets.CleaningCard(ctx, vm, cleaning); // spec 050 §3.6, Preview 85
            else if (offer || byBusiness)
            {
                if (c is HireManager boss) // the rest of what he costs, before the total
                {
                    long wage = Sim.Core.People.HiringRules.OfferWage(sim, sim.State.People.Applicant(boss.ApplicantId), boss.Level, boss.BusinessId);
                    vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.HireManager.season"), ctx.Fmt.Coins(wage)));
                    vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.HireManager.share"), ctx.Fmt.Percent(sim.Config.Game.Managers.WageProfitShare)));
                }
                Offering(ctx, vm, offerCost, payer);
            }
            else if (kind == ConfirmKind.Hold) Receive(ctx, vm, c, cash, repaid); else Spend(ctx, vm, cash, taken, after, newest);
            vm.Warning = s.Has("confirm." + name + ".warn") ? s.Get("confirm." + name + (c is BuyParcel && Sim.Core.Town.LandValueRules.On(sim) ? ".warnTownship" : ".warn"), "quick", ctx.Fmt.Percent(sim.Config.Game.Land.QuickSaleFactor), "time", ctx.Fmt.Duration(sim.Clock.SecondsPerSeason - sim.State.Clock.SimTime % sim.Clock.SecondsPerSeason)) : kind == ConfirmKind.Hold ? s.Get("confirm.cantUndo") : null;
            if (c is EnlargeBusiness eb) vm.Warning = s.Get(Sim.Core.Business.TruckRules.Of(sim)?.Id == eb.BusinessId ? "truck.buyWarn" : Sim.Core.Business.BusRules.Of(sim)?.Id == eb.BusinessId ? "bus.buyWarn" : "confirm.EnlargeBusiness.warnHours", "hours", ctx.Fmt.Integer(Sim.Core.Business.BusinessRules.TypeOf(sim, sim.State.Businesses.Find(eb.BusinessId)).BuildHours)); // its own build hours
            if (c is FitSolarPanel sun && Sim.Core.Land.IrrigationRules.PaybackSeasons(sim, sun.Source) is int pays && (pays <= 0 || pays > Sim.Core.Land.IrrigationRules.LifeSeasons(sim, sun.Source)))
                vm.Warning = pays <= 0 ? s.Get("confirm.FitSolarPanel.nothing") : s.Get("confirm.FitSolarPanel.never", "pays", ctx.Fmt.Integer(pays), "life", ctx.Fmt.Integer(Sim.Core.Land.IrrigationRules.LifeSeasons(sim, sun.Source)));
            if (c is LetWorkerGo lg && sim.State.People?.WorkerAt(lg.BusinessId) is Sim.Core.People.Worker child && Sim.Core.Town.FamilyCollegeRules.IsFamily(sim, child)) vm.Warning = s.Get("family.goesBack", "amount", ctx.Fmt.Coins(Sim.Core.Town.FamilyCollegeRules.DaysNotWorked(sim, child)));
            if (c is BuyShares noteB) vm.Warning = ShareSheets.BuyNote(ctx, noteB);
            if (c is SellShares noteS) vm.Warning = ShareSheets.SellNote(ctx, noteS);
            if (c is HireHelper hh) { vm.Warning = TeamView.CardNote(ctx, hh); vm.Reassure = true; }
            if (c is BuildCleaningPlant) { vm.Warning = s.Get("textile.cardNote"); vm.Reassure = true; }
            if (c is LetUnit lu) { vm.Warning = MallSheets.LetNote(ctx, lu); vm.Reassure = true; }
            if (c is AnswerLease) { vm.Warning = s.Get("mall.endNote"); vm.Reassure = true; }
            if (c is EnlargeBusiness up && sim.State.Businesses.Find(up.BusinessId)?.Mall != null) { vm.Warning = MallSheets.EnlargeNote(ctx, MallSheets.Type(sim)); vm.Reassure = true; }
            if (c is EnlargeBusiness upIt && sim.State.Businesses.Find(upIt.BusinessId)?.It != null) { vm.Warning = ItSheets.EnlargeNote(ctx, ItSheets.Type(sim)); vm.Reassure = true; }
            if (c is FoundBusiness fi && fi.TypeId == ItSheets.Type(sim)?.Id) { vm.Warning = ItSheets.FoundNote(ctx, ItSheets.Type(sim)); vm.Reassure = true; }
            if (c is FoundBusiness fe && fe.TypeId == ExportSheets.Type(sim)?.Id) { vm.Warning = ExportSheets.FoundNote(ctx, ExportSheets.Type(sim)); vm.Reassure = true; }
            if (c is FoundBusiness mb && mb.TypeId == MallSheets.Type(sim)?.Id) { vm.Warning = MallSheets.FoundNote(ctx, MallSheets.Type(sim)); vm.Reassure = true; }
            if (c is SignContract) vm.Warning = ExportSheets.SignNote(ctx);
            if (c is EndContract ec) vm.Warning = ExportSheets.EndNote(ctx, ec);
            if (c is ListBusiness selling) vm.Warning = ExitSheet.AfterSaleNote(ctx, selling.BusinessId, true); // ADR 0373, Preview 93
            if (c is AcceptBuyOut taking && sim.State.Township?.Exit.Offers.Find(o => o.Id == taking.OfferId) is Sim.Core.Business.DealOffer bid) vm.Warning = ExitSheet.AfterSaleNote(ctx, bid.BusinessId, false);
            if ((c is CloseBusiness closing ? closing.BusinessId : c is ListBusiness listed ? listed.BusinessId : 0) is long going && going != 0 && ExportSheets.MillNote(ctx, going) is string stays) vm.Warning = stays + " " + vm.Warning; // spec 052 §3.7
            if (c is SendToCollege sc) vm.Warning = FamilyCollegeSheet.SendWarning(ctx, sc);
            if (c is GiveFamilyPost gp) { vm.Warning = s.Get("family.postNote." + (sim.State.Citizens.Citizen(gp.CitizenId).Female ? "her" : "his")); vm.Reassure = true; }
            if (c is ScheduleFestival fw) vm.Warning = FestivalWarning(ctx, after, fw);
            if (c is AcceptContract ac) vm.Warning = ContractWarning(ctx, sim, ac);
            if (c is PaveRoad || c is WidenRoad || c is RepairRoad) LaneSheet.Guard(ctx, vm, after); // the budget guard: can the town still pay its bills
            if (c is BuildWatchPost) WatchPostSheet.Guard(ctx, vm);
            if (c is PostTrafficPolice wave) TrafficPoliceViews.PostNote(ctx, vm, wave);
            if (c is StopTrafficPolice halt) TrafficPoliceViews.StopNote(ctx, vm, halt);
            if (c is CommissionWorks cb && cb.Borrow != 0) vm.Warning = DebtSheet.Warning(ctx, cb.Lots > 0);
            else if (c is CommissionWorks cw) { if (Sim.Core.Town.EnlargeRules.OfWork(sim, cw.WorkId, out _) is int eg && eg >= 0) EnlargeSheet.Guard(ctx, vm, cw, eg); else if (Sim.Core.Town.HighwayRules.IsWork(sim, cw.WorkId)) vm.Warning = HighwaySheet.Warning(ctx); else if (Sim.Core.Town.LaneRules.OfWork(sim, cw.WorkId) >= 0) LaneSheet.Guard(ctx, vm, after); else if (Sim.Core.Town.UtilityRules.OfWork(sim, cw.WorkId) >= 0) UtilitySheet.Guard(ctx, vm, after, cw.WorkId); else if (Sim.Core.Town.SecondarySchoolRules.IsWork(sim, cw.WorkId)) SecondarySheet.Guard(ctx, vm); else if (EmbankmentSheet.IsWork(sim, cw.WorkId)) EmbankmentSheet.Guard(ctx, vm); else if (Sim.Core.Town.SolarRules.IsWork(sim, cw.WorkId)) SolarSheet.Guard(ctx, vm); else if (Sim.Core.Town.CollegeRules.IsWork(sim, cw.WorkId)) CollegeSheet.Guard(ctx, vm); else if (Sim.Core.Town.HospitalRules.IsWork(sim, cw.WorkId)) HospitalSheet.Guard(ctx, vm); else if (Sim.Core.Town.StationRules.OfWork(sim, cw.WorkId) >= 0) StationSheet.Guard(ctx, vm, Sim.Core.Town.StationRules.OfWork(sim, cw.WorkId)); else { CivicSheet.Guard(ctx, vm, cw.WorkId); if (Sim.Core.Town.ConstructionRules.On(sim) && Sim.Core.Town.ConstructionRules.Def(sim).KindOfWork(cw.WorkId) != null) vm.Warning = BuildingSheet.Timing(ctx, after, false) + " " + vm.Warning; } }
            if (c is FoundBusiness kiln && kiln.Pitch < 0 && sim.Config.Game.Businesses.IndexOfType(kiln.TypeId) >= 0 && KilnSheet.Source(sim, sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType(kiln.TypeId)]) != null)
            {
                BusinessTypeDef emitter = sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType(kiln.TypeId)];
                string smoke = KilnSheet.Smoke(ctx, emitter, kiln.TileId); // US-243, US-312: the smoke's and noise's footprint, counted
                vm.Warning = emitter.IsKiln || string.IsNullOrEmpty(vm.Warning) ? smoke : smoke + " " + vm.Warning;
            }
            // When a hotel, clinic or dairy farm opens (Previews 47 to 49).
            if (c is FoundBusiness opening && sim.Config.Game.Businesses.IndexOfType(opening.TypeId) is int oi && oi >= 0 && sim.Config.Game.Businesses.Types[oi] is BusinessTypeDef ot && (ot.IsHardware || ot.IsHotel || ot.IsClinic || ot.IsDairyFarm))
            {
                vm.Warning = s.Plural("confirm.readyDays", ot.BuildHours / 24) + (opening.Animal >= 0 ? " " + s.Get("dairyFarm.comes." + sim.Config.Game.Livestock.Animals[opening.Animal].Id) : "");
                vm.Reassure = true;
            }
            if (c is BuildFamilyHouse bf && Sim.Core.Town.ConstructionRules.On(sim)) vm.Warning = BuildingSheet.Timing(ctx, after, true) + BuildingSheet.KilnSaving(ctx, HouseQuote(sim, bf)); // spec 023 §3.7: the budget guard replaces the generic line for a civic building
            if (c is ZoneParcel zw) vm.Warning = s.Get("confirm.ZoneParcel.warn." + (int)zw.Zone);
            if (c is WidenTownPlan ww)
            {
                bool yours = sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(ww.ParcelId)].Owned;
                vm.Warning = s.Get(yours ? "confirm.WidenTownPlan.yours" : "confirm.WidenTownPlan.theirs");
                if (yours && Sim.Core.Town.ConflictRules.Counts(sim)) ConflictSheet.CardPoints(ctx, vm, ElectionRulesWiden(sim)); // +20 on your own parcel
            }
            if (c is NarrowTownPlan zoned && sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(zoned.ParcelId)].Zone != (int)Sim.Core.Town.Zone.Agricultural)
                vm.Warning += " " + s.Get("confirm.NarrowTownPlan.zoned"); // taking it out turns it back into farmland
            if (c is UpgradeHome && Sim.Core.Farm.HomeRules.Next(sim) is HomeStepDef big && big.IsProject && Sim.Core.Town.ConstructionRules.Def(sim).Kind(big.Project).Direct) // Preview 52
                vm.Warning = BuildingSheet.Timing(ctx, after, true) + HomeView.EarnsNothing(ctx, "home.earnsNothingCard", -vm.CashChange);
            if (c is PutUpBigBuilding pb) vm.Warning = BigBuildingSheet.Warning(ctx, sim, after, pb);
            if (c is SetHouseLayout sl) vm.Warning = FlatViews.ConvertWarning(ctx, sl);
            if (c is UpgradeHouse uh) vm.Warning = UpgradeSheet.Warning(ctx, sim, after, uh); // US-152: when it is ready and what the rent does
            string verb = s.Get(c is EnlargeBusiness bt && (Sim.Core.Business.TruckRules.Of(sim)?.Id == bt.BusinessId || Sim.Core.Business.BusRules.Of(sim)?.Id == bt.BusinessId) ? "truck.buyIt" : c is EnlargeBusiness mf && sim.State.Businesses.Find(mf.BusinessId) is Sim.Core.Business.Business onPlot && (onPlot.Mall != null || onPlot.It != null) || c is FoundBusiness mv && (mv.TypeId == MallSheets.Type(sim)?.Id || mv.TypeId == ItSheets.Type(sim)?.Id || mv.TypeId == ExportSheets.Type(sim)?.Id) ? "mall.build" : "confirm." + name + ".verb");
            if (kind == ConfirmKind.Hold)
            {
                vm.SafeLabel = s.Has("confirm." + name + ".keep") ? s.Get("confirm." + name + ".keep") : s.Get("confirm.keep");
                vm.GoLabel = s.Get("confirm.hold", "verb", verb.ToLowerInvariant());
            }
            else
            {
                vm.SafeLabel = s.Has("confirm." + name + ".keep") ? s.Get("confirm." + name + ".keep") : s.Get("confirm.notNow");
                vm.GoLabel = cash < 0 ? s.Get("confirm.verbFor", "verb", verb, "amount", ctx.Fmt.Coins(-cash)) : verb;
            }
            if (c is ZoneParcel zt)
            {
                vm.Title = s.Get("confirm.ZoneParcel.title." + (int)zt.Zone);
                vm.GoLabel = s.Get("confirm.ZoneParcel.go", "amount", ctx.Fmt.Coins(-cash));
            }
            if (c is BuildFamilyHouse pucca && pucca.Pucca) vm.Title = s.Get(pucca.Layout == Sim.Core.Land.HouseLayout.Flats ? "buildHome.cardFlats" : pucca.Layout == Sim.Core.Land.HouseLayout.ShopHouse ? "buildHome.cardShop" : "buildHome.cardOne");
            if (c is SetHouseLayout cv) vm.GoLabel = s.Get(cv.Layout == Sim.Core.Land.HouseLayout.ShopHouse ? "convert.shopGo" : cv.Layout == Sim.Core.Land.HouseLayout.Flats ? "convert.divideGo" : "convert.joinGo", "amount", ctx.Fmt.Coins(-cash));
            if (c is LeaseEstatePlot) vm.GoLabel = s.Get("confirm.ZoneParcel.go", "amount", ctx.Fmt.Coins(-cash));
            if (c is CommissionWorks bw && Sim.Core.Town.ConstructionRules.On(sim) && Sim.Core.Town.ConstructionRules.Def(sim).KindOfWork(bw.WorkId) != null) vm.GoLabel = s.Get("lane.cardGo", "amount", ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash));
            if (c is CommissionWorks ew && Sim.Core.Town.EnlargeRules.OfWork(sim, ew.WorkId, out _) >= 0) vm.GoLabel = EnlargeSheet.Go(ctx, ew);
            if (c is CommissionWorks uw && Sim.Core.Town.UtilityRules.OfWork(sim, uw.WorkId) >= 0)
            {
                long paid = sim.State.Treasury.Cash - after.State.Treasury.Cash + uw.Gift;
                vm.GoLabel = uw.Gift > 0 ? s.Get("utility.cardGoGift", "gift", ctx.Fmt.Coins(uw.Gift)) : s.Get("lane.cardGo", "amount", ctx.Fmt.Coins(paid));
            }
            if (c is CommissionWorks hw && hw.Borrow == 0 && Sim.Core.Town.HighwayRules.IsWork(sim, hw.WorkId)) vm.GoLabel = s.Get("lane.cardGo", "amount", ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash + hw.Gift));
            if (c is BuildWatchPost) vm.GoLabel = s.Get("lane.cardGo", "amount", ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash));
            if (c is RepairBuilding again) RepairViews.Promise(ctx, vm, sim, again);
            if (c is PaveRoad || c is WidenRoad || c is RepairRoad) vm.GoLabel = s.Get(!(c is RepairRoad) ? "roadway.cardGo" : "roadway.cardRepairGo", "amount", ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash));
            if (c is CommissionWorks lw && Sim.Core.Town.LaneRules.OfWork(sim, lw.WorkId) >= 0) vm.GoLabel = s.Get("lane.cardGo", "amount", ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash));
            if (c is CommissionWorks bg && bg.Borrow != 0) vm.GoLabel = bg.Lots > 0 ? s.Get("debt.cardGoLots", "lots", YourBondSheet.LotsText(ctx, bg.Lots)) : s.Get("debt.cardGo", "amount", ctx.Fmt.Coins(bg.Borrow));
            if (c is BuyTownBond gb) vm.GoLabel = s.Get("bond.buyGo", "lots", YourBondSheet.LotsText(ctx, gb.Lots), "amount", ctx.Fmt.Coins(-cash));
            if (c is SellTownBond) vm.GoLabel = s.Get("bond.sellGo", "amount", ctx.Fmt.Coins(cash));
            if (c is PayPlanShare ps) { vm.Warning = s.Get("rival.cardWarn", "rival", Sim.Core.Town.RivalRules.Holder(sim).Name); vm.GoLabel = s.Get("rival.cardGo", "amount", ctx.Fmt.Coins(Sim.Core.Town.TreasuryRules.WorkCost(sim, ps.WorkId))); }
            if (c is CommissionWorks tw && tw.Tender != 0) { vm.Warning = s.Get("tender.cardWarn"); vm.GoLabel = s.Get("tender.cardGo", "pct", ctx.Fmt.Integer(tw.Tender)); }
            if (c is PaveRoad bp && bp.Tender != 0) { vm.Warning = s.Get("tender.cardWarn"); vm.GoLabel = s.Get("tender.cardGo", "pct", ctx.Fmt.Integer(bp.Tender)); }
            if (c is CommissionWorks all && all.Borrow == 0 && all.Gift == 0 && all.Tender == 0 && after.State.Treasury.Cash == sim.State.Treasury.Cash && Sim.Core.Town.ElectionRules.GrantFor(sim, Sim.Core.Town.TreasuryRules.WorkCost(sim, all.WorkId)) > 0)
                vm.GoLabel = s.Get("confirm.CommissionWorks.grantGo"); // the grant pays all of it: never "for 0 coins"
            if (c is FileMotion) vm.Warning = s.Get("rival.motionWarn", "start", ctx.Fmt.Integer(Sim.Core.Town.TownLifeRules.Def(sim).ApprovalStart));
            return vm;
        }

        /// <summary>
        /// The regional grant that pays part of a work (spec 041 §3.4). On a card that reads from the town's cash now down to its cash after, the whole price comes off and the grant comes back
        /// in, so the rows add up; on the others it stands under the price (US-359: it stood on top with a minus, and the sum came out wrong).
        /// </summary>
        private static void GrantRow(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, CommissionWorks works)
        {
            long grant = Sim.Core.Town.ElectionRules.GrantFor(sim, Sim.Core.Town.TreasuryRules.WorkCost(sim, works.WorkId));
            if (grant <= 0) return;
            string label = ctx.Strings.Get("confirm.CommissionWorks.grant"), held = ctx.Fmt.Coins(after.State.Treasury.Cash);
            long paid = sim.State.Treasury.Cash - after.State.Treasury.Cash;
            int total = vm.Rows.FindIndex(r => r.Total && r.Value == held);
            if (total < 0) vm.Rows.Insert(System.Math.Min(1, vm.Rows.Count), new ConfirmRowVm(label, ctx.Fmt.Coins(grant)));
            else
            {
                int net = works.Gift > 0 ? -1 : vm.Rows.FindIndex(r => r.Value == "− " + ctx.Fmt.Coins(paid)); // a card that shows only what the town itself pays: its whole price, then
                if (net >= 0) vm.Rows[net] = new ConfirmRowVm(vm.Rows[net].Label, "− " + ctx.Fmt.Coins(paid + grant));
                vm.Rows.Insert(total, new ConfirmRowVm(label, "+ " + ctx.Fmt.Coins(grant)));
                vm.Subtitle = null; // it says the town pays; without it the grant's row stays in sight with the largest text
            }
        }

        /// <summary>A forward contract (spec 027 §3.7): the crop and quantity, the fixed price beside the expected one, when it is delivered. Nothing is paid now.</summary>
        private static void Contracting(ViewContext ctx, ConfirmCardVm vm, Simulation sim, AcceptContract c)
        {
            var s = ctx.Strings;
            Sim.Core.Town.Contract o = Sim.Core.Town.ContractRules.State(sim).Offers.Find(x => x.Id == c.OfferId);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.AcceptContract.qty"), ctx.Fmt.Kg(o.Quantity)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.AcceptContract.expected"), ctx.Fmt.PricePerKg(o.Expected)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.AcceptContract.price"), ctx.Fmt.PricePerKg(o.Price), total: true));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.AcceptContract.when"), FieldSheets.SeasonName(ctx, o.Delivery)));
        }

        /// <summary>It is binding: the first kilos you sell are paid at the price, and a shortfall pays the difference if the market rose.</summary>
        private static string ContractWarning(ViewContext ctx, Simulation sim, AcceptContract c)
        {
            Sim.Core.Town.Contract o = Sim.Core.Town.ContractRules.State(sim).Offers.Find(x => x.Id == c.OfferId);
            Sim.Core.Definitions.GoodDef good = sim.Config.Game.Market.Goods[sim.Config.Game.Market.IndexOf(o.Good)];
            return ctx.Strings.Get("confirm.AcceptContract.binding", "qty", ctx.Fmt.Kg(o.Quantity), "crop", ctx.Strings.Get(good.NameKey).ToLowerInvariant(), "season", FieldSheets.SeasonName(ctx, o.Delivery));
        }

        /// <summary>An insured fire's repair (spec 027 §3.6): the bill, what the policy pays back, what you pay, the cash after.</summary>
        private static void InsuredRepair(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, Sim.Core.Town.PendingEvent repair, int choice)
        {
            var s = ctx.Strings;
            long bill = Sim.Core.Town.EventRules.ChoiceCost(sim, repair.Def, choice, repair), back = Sim.Core.Town.InsuranceRules.RepairPays(sim, repair, choice);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.insuredBill"), ctx.Fmt.Coins(bill)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.insuredBack"), ctx.Fmt.Coins(back)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.insuredYouPay"), ctx.Fmt.Coins(System.Math.Max(0, sim.State.Ledger.Cash - after.State.Ledger.Cash))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>What you pay and what is borrowed: the cost, the loan, what you pay now, the first payment, the cash after.</summary>
        private static void Spend(ViewContext ctx, ConfirmCardVm vm, long cash, long taken, Simulation after, Loan newest)
        {
            var s = ctx.Strings;
            long pay = System.Math.Max(0, -cash);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cost"), ctx.Fmt.Coins(pay + taken)));
            if (taken > 0)
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.loan"), ctx.Fmt.Coins(taken)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.payNow"), ctx.Fmt.Coins(pay)));
                if (newest != null)
                {
                    long first = CreditRules.NextPayment(after, newest, out _, out _);
                    if (first > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.firstPayment"), ctx.Fmt.Coins(first)));
                }
            }
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>A slow sale's card (spec 024 §3.4): the land value now, the wait, what comes then; or the listing taken off. A tap, and good news: nothing is lost either way.</summary>
        /// <summary>Listing a business (spec 028 §3.3): its worth, what a buyer pays and when; nothing is paid, and it can be taken back until a buyer completes.</summary>
        private static void ListingBusiness(ViewContext ctx, ConfirmCardVm vm, ListBusiness c)
        {
            var s = ctx.Strings;
            Sim.Core.Business.Business b = ctx.Sim.State.Businesses.Find(c.BusinessId);
            Sim.Core.Business.Worth w = Sim.Core.Business.ExitRules.Valuation(ctx.Sim, b);
            Sim.Core.Definitions.ExitDef d = Sim.Core.Business.ExitRules.Defs(ctx.Sim);
            vm.Reassure = true;
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListBusiness.worth"), ctx.Fmt.Coins(w.Value)));
            if (b.Stakes.Count > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListBusiness.outside"), ctx.Fmt.Percent(Sim.Core.Business.OwnerRules.Outside(b)))); // gap 11: outside owners are paid first, from the price
            if (c.Rushed)
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListBusiness.wait"), ctx.Fmt.Duration(d.RushedDays * 86_400L)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListBusiness.receiveRushed"), ctx.Fmt.Coins(Sim.Core.Business.ExitRules.PriceAt(w, d.RushedShare)), total: true));
            }
            else
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListBusiness.wait"), s.Get("exit.days", "min", ctx.Fmt.Integer(d.SaleDaysMin), "max", ctx.Fmt.Integer(d.SaleDaysMax))));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListBusiness.receive"), ctx.Fmt.Coins(Sim.Core.Business.ExitRules.PriceAt(w, d.BuyerLow)) + " – " + ctx.Fmt.Coins(Sim.Core.Business.ExitRules.PriceAt(w, d.BuyerHigh)), total: true));
            }
        }

        /// <summary>Starting a night shift (spec 028 §3.8): the second worker's wage a season, what the business pays now, and the hours; the business's cash, not yours.</summary>
        private static void NightCard(ViewContext ctx, ConfirmCardVm vm, SetNightShift c)
        {
            var s = ctx.Strings;
            Sim.Core.Business.Business b = ctx.Sim.State.Businesses.Find(c.BusinessId);
            Sim.Core.Definitions.BenefitsDef d = Sim.Core.People.BenefitRules.Defs(ctx.Sim);
            long wage = Sim.Core.Business.NightRules.Wage(ctx.Sim, b);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetNightShift.wage"), ctx.Fmt.Coins(wage)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetNightShift.hours"), s.Get("night.hours", "from", ctx.Fmt.Integer(d.NightStart), "to", ctx.Fmt.Integer(d.NightEnd))));
            int hours = (d.NightEnd - d.NightStart + 24) % 24, day = b.CloseHour - b.OpenHour;
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetNightShift.adds"), s.Get("confirm.SetNightShift.addsValue", "n", ctx.Fmt.Integer(hours), "day", ctx.Fmt.Integer(day))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetNightShift.now"), ctx.Fmt.Coins(Sim.Core.People.PeopleRules.RestOfSeason(ctx.Sim, wage)), total: true));
        }

        /// <summary>Marketing (spec 028 §3.10): what the shop pays now from its own cash, what it adds to the score, and that it is paid again at each close.</summary>
        private static void MarketingCard(ViewContext ctx, ConfirmCardVm vm, SetMarketing c)
        {
            var s = ctx.Strings;
            Sim.Core.Business.Business b = ctx.Sim.State.Businesses.Find(c.BusinessId);
            long pay = Sim.Core.Market.MarketRules.Indexed(ctx.Sim, c.Budget) - b.SpendSeason;
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetMarketing.adds"), GrowthSheet.Draws(ctx, b, c.Budget)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetMarketing.again"), ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(ctx.Sim, c.Budget))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetMarketing.now"), ctx.Fmt.Coins(pay), total: true));
        }

        private static void Listing(ViewContext ctx, ConfirmCardVm vm, Command c)
        {
            var s = ctx.Strings;
            vm.Reassure = true;
            if (c is ListParcel lp)
            {
                Parcel parcel = ctx.Sim.State.Land.Parcels[ctx.Sim.Config.Game.Map.IndexOfParcel(lp.ParcelId)];
                long value = LandRules.ParcelPrice(ctx.Sim, parcel);
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListParcel.value"), ctx.Fmt.Coins(value)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListParcel.wait"), LandValueViews.Days(ctx, Sim.Core.Town.LandValueRules.Def(ctx.Sim).SlowSaleSeconds)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ListParcel.receive"), ctx.Fmt.Coins(value), total: true));
            }
            else
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.CancelSale.back"), s.Get("confirm.CancelSale.backValue")));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.CancelSale.cost"), s.Get("confirm.CancelSale.costValue"), total: true));
            }
        }

        /// <summary>Offering a parcel to builders (spec 024 §3.3): its land value, the families a builder waits for, what you receive; nothing is paid by you and it can be taken back.</summary>
        /// <summary>Declining a petition (spec 026 §3.2): approval falls and the families don't raise it again for a while.</summary>
        private static void Declining(ViewContext ctx, ConfirmCardVm vm)
        {
            var s = ctx.Strings;
            Sim.Core.Definitions.PetitionDef d = Sim.Core.Town.PetitionRules.Def(ctx.Sim);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.AnswerPetition.approval"), TownLifeSheet.Signed(ctx, d.Declined)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.AnswerPetition.again"), s.Get("confirm.AnswerPetition.againValue", "n", ctx.Fmt.Integer(d.DeclinedQuietCloses)), total: true));
        }

        /// <summary>Holding a festival (spec 026 §3.1, Preview 63): which one, when, where, what you gain and give up, the cost, what is left and whether the town would still pay its bills.</summary>
        private static void Festival(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, ScheduleFestival f)
        {
            var s = ctx.Strings;
            Sim.Core.Town.TownLifeState booked = Sim.Core.Town.TownLifeRules.State(after);
            vm.Title = s.Get("confirm.ScheduleFestival.title", "name", FestivalSheet.Name(ctx, booked.FestivalKind));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ScheduleFestival.day"), s.Get("confirm.ScheduleFestival.dayValue", "day", FestivalSheet.DayName(ctx, f.DaysAhead))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ScheduleFestival.where"), FestivalSheet.VenueName(ctx, f.Venue)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ScheduleFestival.gain"), FestivalSheet.Gain(ctx, f.Venue)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ScheduleFestival.giveUp"), FestivalSheet.GiveUp(ctx)));
            bool town = f.Payer == Sim.Core.Definitions.FestivalDef.Town;
            vm.Rows.Add(new ConfirmRowVm(s.Get(town ? "confirm.ScheduleFestival.townPays" : "confirm.ScheduleFestival.youPay"), ctx.Fmt.Coins(booked.FestivalCost)));
            if (town)
            {
                long shortBy = Sim.Core.Town.TreasuryRules.Forecast(after).Short;
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ScheduleFestival.treasuryAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash) + " · " + (shortBy > 0 ? s.Get("confirm.ScheduleFestival.guardShort", "short", ctx.Fmt.Coins(shortBy)) : s.Get("confirm.ScheduleFestival.guardOk")), total: true));
            }
            else vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>The line under a festival card: whether the town would still pay its bills (or that a gift is outside farm profit), and that it can't be undone.</summary>
        private static string FestivalWarning(ViewContext ctx, Simulation after, ScheduleFestival f)
        {
            var s = ctx.Strings;
            string first = f.Payer == Sim.Core.Definitions.FestivalDef.Town ? null : s.Get("confirm.ScheduleFestival.giftNote");
            return first == null ? s.Get("confirm.ScheduleFestival.warn") : first + " " + s.Get("confirm.ScheduleFestival.warn");
        }

        private static void Zoning(ViewContext ctx, ConfirmCardVm vm, ZoneParcel c, Simulation after)
        {
            var s = ctx.Strings;
            vm.Reassure = true;
            int id = ctx.Sim.Config.Game.Map.IndexOfParcel(c.ParcelId);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ZoneParcel.value"), ctx.Fmt.Coins(LandRules.ParcelPrice(ctx.Sim, ctx.Sim.State.Land.Parcels[id]))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ZoneParcel.fee", "pct", ctx.Fmt.Percent(ctx.Sim.Config.Game.Town.FeeRate)), ctx.Fmt.Coins(ctx.Sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>An estate plot bought, leased or given up (spec 036 §3.5, Preview 3).</summary>
        private static void Plot(ViewContext ctx, ConfirmCardVm vm, Command c, Simulation after)
        {
            var s = ctx.Strings;
            string parcelId = c is BuyEstatePlot b ? b.ParcelId : c is LeaseEstatePlot l ? l.ParcelId : ((EndEstateLease)c).ParcelId;
            int id = ctx.Sim.Config.Game.Map.IndexOfParcel(parcelId);
            long price = LandRules.ParcelPrice(ctx.Sim, ctx.Sim.State.Land.Parcels[id]), rent = Sim.Core.Town.LandUseRules.PlotRent(ctx.Sim, id);
            if (c is EndEstateLease)
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EndEstateLease.stop"), s.Get("confirm.EndEstateLease.stopValue", "rent", ctx.Fmt.Coins(rent))));
                return;
            }
            vm.Reassure = true;
            if (c is LeaseEstatePlot)
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.LeaseEstatePlot.rent"), ctx.Fmt.Coins(rent)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.LeaseEstatePlot.buy"), ctx.Fmt.Coins(price)));
            }
            else vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.BuyEstatePlot.price"), ctx.Fmt.Coins(price)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        private static int ElectionRulesWiden(Simulation sim) { return Sim.Core.Town.ElectionRules.Def(sim)?.WidenPoints ?? 0; }

        /// <summary>Widening the town plan (spec 036 §3.3): free to the town; on your own land, the betterment charge equal to the rise (ADR 0310).</summary>
        private static void Widening(ViewContext ctx, ConfirmCardVm vm, WidenTownPlan c)
        {
            var s = ctx.Strings;
            vm.Reassure = true;
            int id = ctx.Sim.Config.Game.Map.IndexOfParcel(c.ParcelId);
            Sim.Core.Land.Parcel p = ctx.Sim.State.Land.Parcels[id];
            long value = LandRules.ParcelPrice(ctx.Sim, p), gain = Sim.Core.Town.LandUseRules.YourShare(ctx.Sim, id);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.WidenTownPlan.cost"), ctx.Fmt.Coins(0)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ZoneParcel.value"), ctx.Fmt.Coins(value)));
            if (!p.Owned) return;
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.WidenTownPlan.after"), ctx.Fmt.Coins(value + gain)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.WidenTownPlan.charge"), ctx.Fmt.Coins(gain), total: true)); // ADR 0310: the rise is paid to the town
        }

        /// <summary>Taking your own field out of the plan (Preview 59): its land value now and after; nothing paid comes back.</summary>
        private static void Narrowing(ViewContext ctx, ConfirmCardVm vm, NarrowTownPlan c, Simulation after)
        {
            var s = ctx.Strings;
            int id = ctx.Sim.Config.Game.Map.IndexOfParcel(c.ParcelId);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.ZoneParcel.value"), ctx.Fmt.Coins(LandRules.ParcelPrice(ctx.Sim, ctx.Sim.State.Land.Parcels[id]))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.WidenTownPlan.after"), ctx.Fmt.Coins(LandRules.ParcelPrice(after, after.State.Land.Parcels[id]))));
        }

        /// <summary>Leasing a parcel out (spec 024 §3.6): its land value, the rent, when the first rent comes; or ending it at the close. Nothing is paid by you.</summary>
        private static void Leasing(ViewContext ctx, ConfirmCardVm vm, Command c)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            vm.Reassure = c is LeaseOutLand;
            string left = ctx.Fmt.Duration(System.Math.Max(0, Sim.Core.Town.LandLeaseRules.NextClose(sim) - ctx.Now));
            if (c is LeaseOutLand lo)
            {
                Parcel parcel = sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(lo.ParcelId)];
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.LeaseOutLand.value"), ctx.Fmt.Coins(LandRules.ParcelPrice(sim, parcel))));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.LeaseOutLand.rent"), ctx.Fmt.Coins(Sim.Core.Town.LandLeaseRules.Rent(sim, parcel))));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.LeaseOutLand.first"), s.Get("confirm.LeaseOutLand.firstValue", "left", left), total: true));
            }
            else
            {
                Parcel parcel = sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(((EndLease)c).ParcelId)];
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EndLease.paid"), s.Get("confirm.EndLease.paidValue", "rent", ctx.Fmt.Coins(Sim.Core.Town.LandLeaseRules.Rent(sim, parcel)))));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EndLease.leaves"), s.Get("confirm.EndLease.leavesValue", "left", left)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EndLease.after"), s.Get("confirm.EndLease.afterValue"), total: true));
            }
        }

        /// <summary>The petition for the road (spec 023 §3.3): your cash now, the share, any loan, the days it takes, your cash after; the road is not yours and the share is not repaid.</summary>
        private static void Road(ViewContext ctx, ConfirmCardVm vm, long cash, long taken, Simulation after, Loan newest, string name)
        {
            var s = ctx.Strings;
            long pay = System.Math.Max(0, -cash);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm." + name + ".now"), ctx.Fmt.Coins(after.State.Ledger.Cash + pay)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm." + name + ".share"), "− " + ctx.Fmt.Coins(pay + taken)));
            if (taken > 0)
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.loan"), ctx.Fmt.Coins(taken)));
                if (newest != null)
                {
                    long first = CreditRules.NextPayment(after, newest, out _, out _);
                    if (first > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.firstPayment"), ctx.Fmt.Coins(first)));
                }
            }
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm." + name + ".days"), s.Plural("road.daysValue", Days(after, name))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>Days the district or the builders take for what a card starts: the road's, or the clinic's and the quarters' hours rounded up to days.</summary>
        private static int Days(Simulation after, string name)
        {
            if (name == "BuildClinic") return (Sim.Core.Town.ClinicRules.Def(after).BuildHours + 23) / 24;
            if (name == "BuildDoctorQuarters") return (Sim.Core.Town.ClinicRules.QuartersDef(after).BuildHours + 23) / 24;
            if (name == "GiftSecondarySchool") return (Sim.Core.Town.SecondarySchoolRules.Def(after).BuildHours + 23) / 24;
            return Sim.Core.Town.RoadRules.Def(after).Days;
        }

        /// <summary>A gift to the town (spec 021 §3.8): what you give, the town's balance after, your cash after.</summary>
        private static void Gift(ViewContext ctx, ConfirmCardVm vm, GiveToTreasury gift, Simulation after)
        {
            var s = ctx.Strings;
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.GiveToTreasury.gift"), ctx.Fmt.Coins(gift.Amount)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.GiveToTreasury.town"), ctx.Fmt.Coins(after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>Capital works (spec 021 §3.7): the town pays a builder from its own money; yours isn't touched.</summary>
        private static void Works(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, CommissionWorks works)
        {
            var s = ctx.Strings;
            if (works.Borrow != 0) { DebtSheet.Card(ctx, vm, sim, after, works); return; } // spec 040: the borrow card
            int lane = Sim.Core.Town.LaneRules.OfWork(sim, works.WorkId);
            if (lane >= 0) { LaneSheet.Card(ctx, vm, after, lane); return; }
            int enlarging = Sim.Core.Town.EnlargeRules.OfWork(sim, works.WorkId, out _);
            if (enlarging >= 0) { EnlargeSheet.Card(ctx, vm, sim, after, works, enlarging); return; } // spec 047 §3.5
            int utility = Sim.Core.Town.UtilityRules.OfWork(sim, works.WorkId);
            if (utility >= 0) { UtilitySheet.Card(ctx, vm, sim, after, works, utility); return; } // spec 025 §3.1
            if (Sim.Core.Town.HighwayRules.IsWork(sim, works.WorkId)) { HighwaySheet.Card(ctx, vm, sim, after, works); return; } // spec 040 §3.5
            if (Sim.Core.Town.SecondarySchoolRules.IsWork(sim, works.WorkId)) { SecondarySheet.Card(ctx, vm, sim, after); return; } // spec 036 §3.6
            if (EmbankmentSheet.IsWork(sim, works.WorkId)) { EmbankmentSheet.Card(ctx, vm, sim, after); return; } // spec 043 §3.3
            if (Sim.Core.Town.SolarRules.IsWork(sim, works.WorkId)) { SolarSheet.Card(ctx, vm, sim, after); return; } // spec 049 §3.4
            if (Sim.Core.Town.CollegeRules.IsWork(sim, works.WorkId)) { CollegeSheet.Card(ctx, vm, sim, after); return; } // spec 049 §3.2
            if (Sim.Core.Town.HospitalRules.IsWork(sim, works.WorkId)) { HospitalSheet.Card(ctx, vm, sim, after); return; } // spec 049 §3.3
            if (Sim.Core.Town.StationRules.OfWork(sim, works.WorkId) >= 0) { StationSheet.Card(ctx, vm, sim, after, Sim.Core.Town.StationRules.OfWork(sim, works.WorkId)); return; } // spec 043 §3.1
            int civic = Sim.Core.Town.CivicRules.OfWork(sim, works.WorkId);
            Sim.Core.Definitions.BuildKindDef made = civic >= 0 && Sim.Core.Town.ConstructionRules.On(sim) ? Sim.Core.Town.ConstructionRules.Def(sim).KindOfWork(works.WorkId) : null;
            if (made != null) // from the Township a civic building takes materials and masons (spec 025 §3.2)
            {
                string cid = CivicSheet.Ids[civic];
                vm.Title = s.Get("civic." + cid + ".cardTitle");
                vm.Subtitle = s.Get("civic.cardSub");
                BuildingSheet.CardRows(ctx, vm, Sim.Core.Town.ConstructionRules.Quote(sim, made.Id, Sim.Core.Town.BuildProject.Town, 1), "civic.cardNow", "civic.cardAfter", sim.State.Treasury.Cash, after.State.Treasury.Cash);
                return;
            }
            if (civic >= 0) // a civic building (spec 023 §3.7): the town's cash now and after, and the budget guard
            {
                string id = CivicSheet.Ids[civic];
                vm.Title = s.Get("civic." + id + ".cardTitle");
                vm.Subtitle = s.Get("civic.cardSub");
                vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), ctx.Fmt.Coins(sim.State.Treasury.Cash)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("civic." + id + ".cardRow"), "− " + ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
                return;
            }
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.CommissionWorks.cost"), ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.CommissionWorks.town"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
        }

        /// <summary>Enacting a policy (spec 022 §3.6): what it costs the town a season, when it is paid and starts, and the town's bill at the close before and after.</summary>
        private static void Enacting(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, EnactPolicy c)
        {
            var s = ctx.Strings;
            var p = c.Policy;
            long cost = Sim.Core.Town.PolicyRules.Cost(sim, p);
            int left = Sim.Core.Town.PolicyRules.SettingUp(after, p);
            vm.Subtitle = PolicySheet.Name(ctx, (int)p);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EnactPolicy.cost"), PolicySheet.CostText(ctx, p, cost)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EnactPolicy.paid"), FieldSheets.SeasonName(ctx, sim.Period)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EnactPolicy.starts"), FieldSheets.SeasonName(ctx, sim.Period + left)));
            Sim.Core.Town.TreasuryRules.CloseForecast before = Sim.Core.Town.TreasuryRules.Forecast(sim), now = Sim.Core.Town.TreasuryRules.Forecast(after);
            long raise = p == Sim.Core.Town.PolicyId.MinWage ? Sim.Core.Town.PolicyRules.ClerkRaise(sim) : 0;
            if (raise > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EnactPolicy.clerk"), "+" + ctx.Fmt.Coins(raise))); // the town's own clerk is paid the minimum too
            long due = now.Due + raise;
            long income = Sim.Core.Town.TreasuryRules.ExpectedIncome(sim), balance = sim.State.Treasury.Cash;
            string status = TreasurySheet.CloseStatus(ctx, income, due, balance, out Tone tone);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EnactPolicy.bill"), ctx.Fmt.Coins(before.Due) + " → " + ctx.Fmt.Coins(due), total: true));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.EnactPolicy.status"), status));
            vm.Warning = tone == Tone.Warn ? s.Get("confirm.EnactPolicy.short") : null;
            vm.Reassure = false;
        }

        /// <summary>Repealing a policy (spec 022 §3.6): what stops, and anything that stays behind (the subsidy's dip, wages and rents until each renewal).</summary>
        private static void Repealing(ViewContext ctx, ConfirmCardVm vm, Simulation sim, RepealPolicy c)
        {
            var s = ctx.Strings;
            vm.Subtitle = PolicySheet.Name(ctx, (int)c.Policy);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.RepealPolicy.stops"), s.Get("confirm.RepealPolicy.stopsValue")));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.RepealPolicy.saves"), PolicySheet.CostText(ctx, c.Policy, Sim.Core.Town.PolicyRules.Cost(sim, c.Policy))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.RepealPolicy.after"), s.Get("policy." + PolicySheet.Key((int)c.Policy) + ".afterRepeal"), total: true));
        }

        /// <summary>The standing consent (Sprint 18 review): your savings, and what the next close would take from them under it.</summary>
        private static void Standing(ViewContext ctx, ConfirmCardVm vm)
        {
            var s = ctx.Strings;
            long deposit = SavingsRules.Balance(ctx.Sim);
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetSavingsCover.savings"), ctx.Fmt.Coins(deposit)));
            long next = System.Math.Min(deposit, SavingsRules.Shortfall(ctx.Sim, out _));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.SetSavingsCover.next"), ctx.Fmt.Coins(next), total: true));
        }

        /// <summary>What you give up and get: for land, its price at market, the quick sale, what goes with it, the loan repaid first, the cash.</summary>
        private static void Receive(ViewContext ctx, ConfirmCardVm vm, Command c, long cash, long repaid)
        {
            var s = ctx.Strings;
            if (c is SellParcel sp)
            {
                GameDefs defs = ctx.Sim.Config.Game;
                Parcel parcel = ctx.Sim.State.Land.Parcels[defs.Map.IndexOfParcel(sp.ParcelId)];
                long market = LandRules.ParcelPrice(ctx.Sim, parcel);
                long quick = Money.RoundToCoin(Money.MulRate(market, defs.Land.QuickSaleFactor));
                long extra = cash + repaid - quick; // channels, drip, a borewell and orchards go with the land, at book value
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.market"), ctx.Fmt.Coins(market)));
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.quick", "percent", ctx.Fmt.Percent(defs.Land.QuickSaleFactor)), ctx.Fmt.Coins(quick)));
                if (extra > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.goesWith"), "+" + ctx.Fmt.Coins(extra)));
            }
            if (repaid > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.loanFirst"), "−" + ctx.Fmt.Coins(repaid)));
            if (c is CloseBusiness && vm.LoanTaken > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.debtTaken"), ctx.Fmt.Coins(vm.LoanTaken))); // your guarantee (spec 016 §3.8): more than its cash paid
            vm.Rows.Add(new ConfirmRowVm(s.Get(cash >= 0 ? "confirm.toCash" : "confirm.fromCash"), ctx.Fmt.Coins(System.Math.Abs(cash)), total: true));
        }

        /// <summary>
        /// What an offer of work takes if accepted, and the business that pays (null: you). Worked out from the offer, never read off the
        /// preview: the preview rolls the applicant's answer, and its cash would give it away.
        /// </summary>
        private static bool OfferCost(Simulation sim, Command c, out long cost, out Sim.Core.Business.Business payer)
        {
            cost = 0;
            payer = null;
            Sim.Core.People.Applicant a = null;
            long wage = 0, place = 0;
            switch (c)
            {
                case OfferContract o:
                    a = sim.State.People.Applicant(o.ApplicantId);
                    if (a == null) return false;
                    place = a.Place;
                    if (place > 0) payer = sim.State.Businesses.Find(place);
                    wage = Sim.Core.People.HiringRules.OfferWage(sim, a, o.Level);
                    break;
                case OfferTownsperson o:
                    Sim.Core.People.Citizen townsperson = sim.State.Citizens?.Citizen(o.CitizenId);
                    if (townsperson == null) return false;
                    a = sim.State.People.Applicants.Find(x => x.CitizenId == townsperson.Id && x.Place == 0) ?? Sim.Core.People.HiringRules.TownApplicant(sim, townsperson, 0);
                    wage = Sim.Core.People.HiringRules.OfferWage(sim, a, o.Level);
                    break;
                case HireManager o:
                    a = sim.State.People.Applicant(o.ApplicantId);
                    if (a == null) return false;
                    payer = sim.State.Businesses.Find(o.BusinessId);
                    wage = Sim.Core.People.HiringRules.OfferWage(sim, a, o.Level, o.BusinessId);
                    break;
                case HireGeneralManager o:
                    a = sim.State.People.Applicant(o.ApplicantId);
                    if (a == null) return false;
                    wage = Sim.Core.People.HiringRules.OfferWage(sim, a, o.Level);
                    break;
                default: return false;
            }
            cost = HiringBoard.PayNow(sim, place, wage);
            return true;
        }

        /// <summary>The choice is paid from a business's own cash, not yours (a course for its worker, a severance): which one, and how much (Sprint 51, A14).</summary>
        private static bool BusinessPays(Simulation sim, Simulation after, out long cost, out Sim.Core.Business.Business payer)
        {
            cost = 0;
            payer = null;
            if (sim.State.Businesses == null) return false;
            foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
            {
                Sim.Core.Business.Business then = after.State.Businesses.Find(b.Id);
                if (then == null || then.Ledger.Cash >= b.Ledger.Cash) continue;
                cost = b.Ledger.Cash - then.Ledger.Cash;
                payer = b;
                return true;
            }
            return false;
        }

        private static void Offering(ViewContext ctx, ConfirmCardVm vm, long cost, Sim.Core.Business.Business payer)
        {
            var s = ctx.Strings;
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cost"), ctx.Fmt.Coins(cost)));
            if (payer == null)
            {
                vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(ctx.Sim.State.Ledger.Cash - cost), total: true));
                return;
            }
            long short_ = cost - payer.Ledger.Cash;
            if (short_ > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.fromOverdraft"), ctx.Fmt.Coins(short_)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.businessCashAfter"), ctx.Fmt.Coins(System.Math.Max(0, -short_)), total: true));
        }

        /// <summary>A parcel's soil and acres; empty for commands with no named subject.</summary>
        /// <summary>Whom or what a card is about, under its question: "Let this worker go?" says who and where (the Phase 3 Editor check, B22).</summary>
        private static string Named(ViewContext ctx, Command c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string Business(long id) => sim.State.Businesses?.Find(id) is Sim.Core.Business.Business b ? BusinessWords.Name(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, b)) : null;
            string At(string who, long id) => who == null ? Business(id) : Business(id) == null ? who : s.Get("confirm.whoWhere", "who", who, "where", Business(id));
            string Applicant(long id) => sim.State.People?.Applicant(id) is Sim.Core.People.Applicant a ? PeopleWords.Name(ctx, a.Name) : null;
            string Staff(long id) => sim.State.People?.StaffAt(id) is Sim.Core.People.Worker w ? TownWords.Name(ctx, w.CitizenId, w.Name) : null;
            string Machine(string kind) => s.Get("machine." + kind);
            switch (c)
            {
                case LetWorkerGo x: return At(Staff(x.BusinessId), x.BusinessId);
                case DismissManager x: return At(Staff(x.BusinessId), x.BusinessId);
                case HireManager x: return At(Applicant(x.ApplicantId), x.BusinessId);
                case OfferContract x: return At(Applicant(x.ApplicantId), sim.State.People?.Applicant(x.ApplicantId)?.Place ?? 0);
                case OfferTownsperson x: return sim.State.Citizens?.Citizen(x.CitizenId) is Sim.Core.People.Citizen t ? TownWords.Name(ctx, t) : null;
                case RenewContract x: return sim.State.People?.Hand(x.HandId) is Sim.Core.People.Hand h ? PeopleWords.Name(ctx, h.Name) : null;
                case SendOnCourse x: return x.Place > 0 ? At(Staff(x.Place), x.Place) : sim.State.People?.Hand(x.WorkerId) is Sim.Core.People.Hand g ? PeopleWords.Name(ctx, g.Name) : null;
                case FoundBusiness x: return s.Get(sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType(x.TypeId)].NameKey);
                case CloseBusiness x: return Business(x.BusinessId);
                case ListBusiness x: return Business(x.BusinessId);
                case EnlargeBusiness x: return Business(x.BusinessId);
                case SetNightShift x: return Business(x.BusinessId);
                case SetMarketing x: return Business(x.BusinessId);
                case MoveShop x: return Business(x.BusinessId);
                case BuyBackShare x: return Business(x.BusinessId);
                case SetBenefit x: return s.Get("confirm.whoWhere", "who", s.Get("benefit." + BenefitSheet.Key(x.Benefit) + ".name"), "where", x.Employer == 0 ? s.Get("benefit.forHands") : Business(x.Employer));
                case BuyMachine x: return Machine(x.KindId);
                case LeaseMachine x: return Machine(x.KindId);
                case HireMachine x: return Machine(x.KindId);
                case AnswerEvent x:
                    Sim.Core.Town.PendingEvent p = Sim.Core.Town.EventRules.State(sim)?.Waiting.Find(e => e.Id == x.EventId);
                    return p == null ? null : s.Get("confirm.whoWhere", "who", EventSheet.Title(ctx, p.Def), "where", EventSheet.ChoiceLabel(ctx, p, x.Choice));
                default: return null;
            }
        }

        private static string Subject(ViewContext ctx, Command c)
        {
            GameDefs defs = ctx.Sim.Config.Game;
            string named = Named(ctx, c);
            if (named != null) return named;
            if (c is UpgradeHome && Sim.Core.Farm.HomeRules.Next(ctx.Sim) != null) // spec 034 §3.3: the step being built
                return ctx.Strings.Get("home.step." + (Sim.Core.Farm.HomeRules.StepIndex(ctx.Sim) + 1));
            if (c is SponsorStudent ss) return ScholarSheet.CardSubject(ctx, ss.CitizenId, ss.Subject);
            if (c is StopScholarship st) return ScholarSheet.CardSubject(ctx, st.CitizenId, null);
            if (c is DismissGeneralManager && ctx.Sim.State.Businesses?.Holding != null) return Sim.View.Views.PeopleWords.Name(ctx, ctx.Sim.State.Businesses.Holding.Name);
            if (c is HireGeneralManager hg && ctx.Sim.State.People?.Applicant(hg.ApplicantId) is Sim.Core.People.Applicant applicant) return Sim.View.Views.PeopleWords.Name(ctx, applicant.Name);
            if (c is DismissHand dh)
            {
                Sim.Core.People.Hand hand = ctx.Sim.State.People?.Hand(dh.HandId);
                return hand == null ? null : Sim.View.Views.PeopleWords.Name(ctx, hand.Name);
            }
            if (c is AnswerPetition pa)
            {
                Sim.Core.Town.TownPetition pet = Sim.Core.Town.TownLifeRules.State(ctx.Sim)?.Petitions.Find(x => x.Id == pa.PetitionId);
                return pet == null ? null : TownLifeSheet.Text(ctx, pet);
            }
            if (c is AcceptContract ctr)
            {
                Sim.Core.Town.Contract o = Sim.Core.Town.ContractRules.State(ctx.Sim)?.Offers.Find(x => x.Id == ctr.OfferId);
                return o == null ? null : ctx.Strings.Get(ctx.Sim.Config.Game.Market.Goods[defs.Market.IndexOf(o.Good)].NameKey);
            }
            if (c is EndEstateLease) return ctx.Strings.Get("estate.title");
            if (c is FitSolarPanel fs) return ctx.Strings.Get(fs.Source == 1 ? "water.pump" : "water.borewell"); // which source the panel is for
            if (c is BuyTownBond bsub) return YourBondSheet.Subject(ctx, bsub.DebtId);
            if (c is SellTownBond ssub) return YourBondSheet.Subject(ctx, ssub.DebtId);
            string id = c is BuyParcel b ? b.ParcelId : c is SellParcel sp ? sp.ParcelId : c is ListParcel lp ? lp.ParcelId : c is CancelSale cs ? cs.ParcelId : c is ZoneParcel zp2 ? zp2.ParcelId : c is WidenTownPlan wt ? wt.ParcelId : c is LeaseOutLand lo ? lo.ParcelId : c is EndLease el ? el.ParcelId : c is BuyEstatePlot bp ? bp.ParcelId : c is LeaseEstatePlot lp2 ? lp2.ParcelId : null;
            int p = id == null ? -1 : defs.Map.IndexOfParcel(id);
            if (p < 0) return null;
            return EstateViews.ParcelName(ctx, p);
        }

        /// <summary>What you owe on your own loans (a business's are on its books): principal and interest.</summary>
        private static long Owed(Simulation sim)
        {
            long owed = 0;
            if (sim.State.Credit == null) return 0;
            foreach (Loan l in sim.State.Credit.Loans)
                if (l.IsOpen && l.BusinessId == 0) owed += l.Principal + l.ArrearsInterest + l.InterestAccrued;
            return owed;
        }

        /// <summary>Principal of loans the command opened (ids the copy has and the state hasn't), and the newest.</summary>
        private static long NewLoans(Simulation before, Simulation after, out Loan newest)
        {
            newest = null;
            long taken = 0;
            if (after.State.Credit == null) return 0;
            foreach (Loan l in after.State.Credit.Loans)
            {
                if (l.BusinessId != 0 || before.State.Credit.Find(l.Id) != null) continue;
                taken += l.Principal;
                newest = l;
            }
            return taken;
        }
    }
}
