using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;

namespace Sim.Core.Saves
{
    /// <summary>
    /// The command log in a save (spec 007 §3.2): one tag per command type, then its fields. Commands name content by id,
    /// so nothing here needs remapping. A tag is never reused; a new command type takes the next one.
    /// </summary>
    internal static class CommandCodec
    {
        private enum Tag : byte
        {
            NewGame = 1, AdvanceTo, Sync, DebugAdvance, LiveRun,
            BuyParcel, SellParcel, TakeLoan, RepayLoan, RestructureLoan,
            Sow, Harvest, ClearField, Spray, SowGarden, PickGarden, PlantTree, PickFruit, RemoveTree,
            SetDietPlan, SetWorkHours, SetLabourSplit, BuyMedicine, SetEatFromStore,
            Offer, Withdraw, SellToTrader, Buy, GoToMandi,
            HireDayLabourers, BuildHandHut, PostJob, Interview, OfferContract, RenewContract, DismissHand,
            SetStandingOrder, ClearStandingOrder,
            SeeChapter, CompleteStep, SkipFirstSession,
            HireLabourers,
            DeliverOrder,
            BuildShed, BuyAnimal, SellAnimal, SetBuyGreenFodder,
            BuildFamilyHouse,
            AnswerFamilyRequest,
            BuildFamilyHouseLoan,
            FoundBusiness, SetBusiness, PutCash, TakeCash, CloseBusiness,
            DebugNextEra,
            SetMix,
            PostJobAt, CheckReference, OfferAt, LetWorkerGo, RunBusinessYourself,
            SendOnCourse, SetLongDays, AnswerHrEvent,
            OfferTownsperson,
            BuyGodown, RentWarehouse, LetGodown,
            InstallPump, SetPumpAcres, SetBorewellAcres, DrillBorewell, BuildChannel, LayDrip,
            BuildSecondShed,
            BuyMachine, LeaseMachine, HireMachine, SellMachine, SetMaintenance,
            PlantOrchard, PickOrchard, ClearOrchard, SellOrchardOnTrees,
            FoundOnPitch, SetShop, SetStallGoods,
            BuildSchool, StartAdultClass, FindCodexCards, ReadCodexCard, HearAdvisors,
            DepositSavings, WithdrawSavings, SetSavingsCover, CoverFromSavings, TakeBackSavingsCover,
            RenewLease,
            GiveToTreasury, CommissionWorks, SetBudget, AcceptBudget, SetTaxRate, UndoTaxRate, SeeTaxTour, EnactPolicy, RepealPolicy, SeePolicyTour,
            PetitionRoad, BuildClinic, BuildDoctorQuarters,
            PostCivicJob, DismissStaff,
            ListParcel, CancelSale, ZoneParcel, UnzoneParcel,
            LeaseOutLand, EndLease,
            CommissionWorksGift,
            UpgradeHouse,
            RentColdStore,
            SetKeepHeifers,
            BuildSilagePit, BuyChaffCutter,
            SetHireOut,
            FitSolarPanel,
            AnswerPetition,
            ScheduleFestival,
            AnswerEvent,
            SetCropInsurance, SetPropertyInsurance, SetBusinessInsurance,
            AcceptContract,
            SetTerms,
            HireManager, DismissManager, SetManagerTarget,
            ListBusiness, CancelBusinessSale,
            AcceptDeal, DeclineDeal, AcceptBuyOut, BuyBackShare,
            SetBenefit, SetNightShift,
            SetTuitionFee, SetDish,
            SetMarketing, SetKhata, SetKhataLimit, CutOffHousehold,
            DismissSupervisor,
            KeepRunningYourself,
            SetSupplyMode, SetSupplyCap,
            NameTown, Rename,
            UpgradeHome,
            Marry, NotYet, SetWantChild, NameChild, SetFamilyWork, AnswerMatch,
            WidenTownPlan, NarrowTownPlan, BuyEstatePlot, LeaseEstatePlot, EndEstateLease,
            FoundSized, EnlargeBusiness, SetMillShare, SetBuyOnlyIfPays, SetMustardGrain, BuildToSell, BuildToSellPucca, LetToSell,
            SetHouseLayout, BuildPuccaHouse,
            PaveRoad, RepairRoad,
            SetTruckRate, SetBusFare, SetBusRoads, CommissionWorksBorrow,
            CommissionWorksLots, BuyTownBond, SellTownBond, // spec 040 §3.7 (save schema 35)
            SeeCount, // spec 041 §3.3 (save schema 35)
            PayPlanShare, FileMotion, // spec 041 §3.6, §3.7 (save schema 35)
            CommissionWorksTender, SeeScandal, PaveRoadTender, PutRevision, SetPlantLine, SetPlantOwn, // spec 041 §3.8, §3.9 (save schema 36)
            GiftSecondarySchool, // spec 036 §3.6 (save schema 37)
            FoundDairy, EnlargeDairy, // spec 043 §3.5 (save schema 38)
            SetFeePreset, // spec 043 §3.2 (save schema 38)
            SetMilkRound, // spec 037 §3.6 (save schema 39)
            FoundInHouse, LetShop, EndShopLease, RenewShopLease, MoveShop, // spec 037 §3.5 (save schema 39)
            HireGeneralManager, DismissGeneralManager, JoinHolding, LeaveHolding, SetHoldingTarget, // spec 043 §3.6 (save schema 39)
            SponsorStudent, DeclineScholarship, StopScholarship, AnswerScholarPost, // spec 043 §3.7 (save schema 39)
            SetMachineOperator, ClearMachineOperator, // spec 044 (save schema 40)
            RepairBuilding, // spec 046 (save schema 41)
            NameTownFamily, SetFamilyName, RenameFamily, // spec 048 (save schema 42)
            PutUpBigBuilding, // spec 047 §3.3 (save schema 43)
            SendToCollege, LeaveCollege, GiveFamilyPost, // spec 049 §3.5 (save schema 44)
            BuildCleaningPlant, // spec 050 §3.6 (save schema 45)
            LetUnit, AnswerLease, // spec 051 §3.2 (save schema 45)
            SetDesks, SetOutsiders, // spec 051 §3.5 (save schema 46)
            SignContract, RefuseOffer, EndContract, // spec 052 (save schema 46)
            WidenRoad, // spec 053 §3.6 (save schema 46)
            BuyShares, SellShares, // spec 053 §3.3 (save schema 47)
            ChooseTitle, // spec 053 §3.4 (save schema 47)
            BuildWatchPost, TakeDownWatchPost, // ADR 0380 (save schema 48)
            PostTrafficPolice, StopTrafficPolice, // ADR 0381 (save schema 48)
            MoveShopToAcre, HireHelper, LetHelpersGo, // ADR 0387 (save schema 49)
        }

        public static void Write(SaveWriter w, Command command)
        {
            void T(Tag tag) { w.WriteByte((byte)tag); }
            void At(TimedCommand c, Tag tag) { T(tag); w.WriteLong(c.At); }
            void Tiles(System.Collections.Generic.IReadOnlyList<int> tiles) { w.WriteInt(tiles.Count); foreach (int t in tiles) w.WriteInt(t); }
            switch (command)
            {
                case NewGame c: T(Tag.NewGame); w.WriteULong(c.Seed); w.WriteLong(c.StartWallUtc); w.WriteLong(c.LocalSecondsSinceMidnight); break;
                case AdvanceTo c: T(Tag.AdvanceTo); w.WriteLong(c.Target); w.WriteInt((int)c.Mode); break;
                case Sync c: T(Tag.Sync); w.WriteLong(c.NowWallUtc); break;
                case DebugAdvance c: T(Tag.DebugAdvance); w.WriteLong(c.Seconds); w.WriteInt((int)c.Mode); break;
                case DebugNextEra _: T(Tag.DebugNextEra); break;
                case LiveRun c: T(Tag.LiveRun); w.WriteLong(c.FromWallUtc); w.WriteLong(c.ToWallUtc); w.WriteLong(c.SimSeconds); break;
                case BuyParcel c:
                    At(c, Tag.BuyParcel); w.WriteString(c.ParcelId); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case SellParcel c: At(c, Tag.SellParcel); w.WriteString(c.ParcelId); break;
                case TakeLoan c: At(c, Tag.TakeLoan); w.WriteString(c.LenderId); w.WriteLong(c.Amount); w.WriteInt(c.TermSeasons); break;
                case RepayLoan c: At(c, Tag.RepayLoan); w.WriteLong(c.LoanId); w.WriteLong(c.Amount); break;
                case RestructureLoan c: At(c, Tag.RestructureLoan); w.WriteLong(c.LoanId); break;
                case Sow c: At(c, Tag.Sow); w.WriteInt(c.TileId); w.WriteString(c.CropId); w.WriteInt((int)c.Seed); w.WriteString(c.FertiliserId); break;
                case Harvest c: At(c, Tag.Harvest); w.WriteInt(c.TileId); w.WriteInt((int)c.Overflow); break;
                case ClearField c: At(c, Tag.ClearField); w.WriteInt(c.TileId); break;
                case Spray c: At(c, Tag.Spray); w.WriteInt(c.TileId); break;
                case SowGarden c: At(c, Tag.SowGarden); w.WriteLong(c.BedId); w.WriteString(c.GardenCropId); break;
                case PickGarden c: At(c, Tag.PickGarden); w.WriteLong(c.BedId); w.WriteInt((int)c.Overflow); break;
                case PlantTree c: At(c, Tag.PlantTree); w.WriteLong(c.SlotId); w.WriteString(c.TreeId); break;
                case PickFruit c: At(c, Tag.PickFruit); w.WriteLong(c.SlotId); w.WriteInt((int)c.Overflow); break;
                case RemoveTree c: At(c, Tag.RemoveTree); w.WriteLong(c.SlotId); break;
                case SetDietPlan c: At(c, Tag.SetDietPlan); w.WriteString(c.PlanId); break;
                case SetWorkHours c: At(c, Tag.SetWorkHours); w.WriteString(c.OptionId); break;
                case SetLabourSplit c: At(c, Tag.SetLabourSplit); w.WriteInt(c.SharePercent); break;
                case BuyMedicine c: At(c, Tag.BuyMedicine); break;
                case SetEatFromStore c: At(c, Tag.SetEatFromStore); w.WriteBool(c.On); break;
                case SeeChapter c: At(c, Tag.SeeChapter); w.WriteString(c.ChapterId); break;
                case CompleteStep c: At(c, Tag.CompleteStep); w.WriteString(c.StepId); break;
                case SkipFirstSession c: At(c, Tag.SkipFirstSession); break;
                case Offer c:
                    At(c, Tag.Offer); w.WriteString(c.GoodId); w.WriteLong(c.Quantity); w.WriteBool(c.MinPrice.HasValue);
                    if (c.MinPrice.HasValue) w.WriteFixed(c.MinPrice.Value);
                    break;
                case Withdraw c: At(c, Tag.Withdraw); w.WriteString(c.GoodId); w.WriteLong(c.Quantity); break;
                case SellToTrader c: At(c, Tag.SellToTrader); w.WriteString(c.GoodId); w.WriteLong(c.Quantity); break;
                case DeliverOrder c: At(c, Tag.DeliverOrder); w.WriteLong(c.OrderId); w.WriteLong(c.Quantity); break;
                case Buy c: At(c, Tag.Buy); w.WriteString(c.GoodId); w.WriteLong(c.Quantity); break;
                case GoToMandi c:
                    At(c, Tag.GoToMandi); w.WriteInt(c.Loads.Count);
                    foreach (MandiLoad l in c.Loads) { w.WriteString(l.GoodId); w.WriteLong(l.Quantity); }
                    break;
                case HireLabourers c: At(c, Tag.HireLabourers); w.WriteInt(-1); w.WriteInt(c.Count); break; // the field slot of Sprint 10's first build, unused since ADR 0049
                case BuildHandHut c: At(c, Tag.BuildHandHut); w.WriteInt(c.TileId); break;
                case BuildShed c when c.TileId < 0: At(c, Tag.BuildShed); break;
                case BuildShed c: At(c, Tag.BuildSecondShed); w.WriteInt(c.TileId); break;
                case BuyMachine c:
                    At(c, Tag.BuyMachine); w.WriteString(c.KindId); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case LeaseMachine c: At(c, Tag.LeaseMachine); w.WriteString(c.KindId); break;
                case HireMachine c: At(c, Tag.HireMachine); w.WriteString(c.KindId); break;
                case SellMachine c: At(c, Tag.SellMachine); w.WriteLong(c.MachineId); break;
                case SetMaintenance c: At(c, Tag.SetMaintenance); w.WriteLong(c.MachineId); w.WriteBool(c.On); break;
                case BuildSchool c:
                    At(c, Tag.BuildSchool); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case StartAdultClass c: At(c, Tag.StartAdultClass); break;
                case FindCodexCards c:
                    At(c, Tag.FindCodexCards);
                    w.WriteInt(c.Cards.Count);
                    foreach (Progress.CodexFind f in c.Cards)
                    {
                        w.WriteString(f.Id);
                        w.WriteInt(f.Numbers.Length);
                        foreach (long v in f.Numbers) w.WriteLong(v);
                    }
                    break;
                case ReadCodexCard c: At(c, Tag.ReadCodexCard); w.WriteString(c.CardId); break;
                case HearAdvisors c:
                    At(c, Tag.HearAdvisors);
                    w.WriteInt(c.Notes.Count);
                    foreach (Progress.AdvisorNote a in c.Notes)
                    {
                        w.WriteString(a.Id);
                        w.WriteLong(a.Key);
                        w.WriteBool(a.Report);
                        w.WriteInt(a.Numbers.Length);
                        foreach (long v in a.Numbers) w.WriteLong(v);
                    }
                    break;
                case PlantOrchard c: At(c, Tag.PlantOrchard); w.WriteInt(c.TileId); w.WriteString(c.TreeId); break;
                case PickOrchard c: At(c, Tag.PickOrchard); w.WriteInt(c.TileId); w.WriteInt((int)c.Overflow); break;
                case ClearOrchard c: At(c, Tag.ClearOrchard); w.WriteInt(c.TileId); break;
                case SellOrchardOnTrees c: At(c, Tag.SellOrchardOnTrees); w.WriteInt(c.TileId); break;
                case BuildFamilyHouse c when c.Pucca:
                    At(c, Tag.BuildPuccaHouse); w.WriteInt(c.TileId); w.WriteInt((int)c.Layout); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case BuildFamilyHouse c when c.Financing == null: At(c, Tag.BuildFamilyHouse); w.WriteInt(c.TileId); break;
                case BuildFamilyHouse c:
                    At(c, Tag.BuildFamilyHouseLoan); w.WriteInt(c.TileId);
                    w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons);
                    break;
                case AnswerFamilyRequest c: At(c, Tag.AnswerFamilyRequest); w.WriteLong(c.HandId); w.WriteBool(c.Yes); break;
                case FoundBusiness c when c.Animal >= 0:
                    At(c, Tag.FoundDairy); w.WriteInt(c.Animal); w.WriteInt(c.Size); w.WriteString(c.TypeId); w.WriteInt(c.TileId); w.WriteLong(c.Capital); w.WriteBool(c.RunYourself);
                    w.WriteBool(c.Financing != null); if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case EnlargeBusiness c when c.Animal >= 0: At(c, Tag.EnlargeDairy); w.WriteLong(c.BusinessId); w.WriteInt(c.Size); w.WriteInt(c.Animal); break;
                case FoundBusiness c when c.Size > 0:
                    At(c, Tag.FoundSized); w.WriteInt(c.Size); w.WriteString(c.TypeId); w.WriteInt(c.TileId); w.WriteLong(c.Capital); w.WriteBool(c.RunYourself);
                    w.WriteBool(c.Financing != null); if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case EnlargeBusiness c: At(c, Tag.EnlargeBusiness); w.WriteLong(c.BusinessId); w.WriteInt(c.Size); break;
                case SetTruckRate c: At(c, Tag.SetTruckRate); w.WriteInt(c.Rate); break;
                case SetBusFare c: At(c, Tag.SetBusFare); w.WriteInt(c.Fare); break;
                case SetBusRoads c: At(c, Tag.SetBusRoads); w.WriteInt(c.Roads); break;
                case SetMillShare c: At(c, Tag.SetMillShare); w.WriteLong(c.BusinessId); w.WriteInt(c.Share); break;
                case SetBuyOnlyIfPays c: At(c, Tag.SetBuyOnlyIfPays); w.WriteLong(c.BusinessId); w.WriteBool(c.On); break;
                case SetMustardGrain c: At(c, Tag.SetMustardGrain); w.WriteLong(c.BusinessId); w.WriteLong(c.GramsPerDay); break;
                case BuildToSell c: At(c, c.Pucca ? Tag.BuildToSellPucca : Tag.BuildToSell); w.WriteInt(c.TileId); break;
                case LetToSell c: At(c, Tag.LetToSell); w.WriteLong(c.BuildingId); break;
                case FoundBusiness c:
                    At(c, c.House > 0 ? Tag.FoundInHouse : c.Pitch >= 0 ? Tag.FoundOnPitch : Tag.FoundBusiness); if (c.Pitch >= 0) w.WriteInt(c.Pitch); // a shop in the square (spec 017 §3.4)
                    if (c.House > 0) w.WriteLong(c.House); // or in a shop-house (spec 037 §3.5)
                    w.WriteString(c.TypeId); w.WriteInt(c.TileId); w.WriteLong(c.Capital); w.WriteBool(c.RunYourself); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case CloseBusiness c: At(c, Tag.CloseBusiness); w.WriteLong(c.BusinessId); break;
                case SetMix c: At(c, Tag.SetMix); w.WriteLong(c.BusinessId); w.WriteString(c.Good); w.WriteLong(c.GramsPerDay); break;
                case SetShop c: At(c, Tag.SetShop); w.WriteLong(c.BusinessId); w.WriteFixed(c.PriceFactor); w.WriteInt(c.Quality); break;
                case SetStallGoods c: At(c, Tag.SetStallGoods); w.WriteLong(c.BusinessId); w.WriteString(c.Good); w.WriteLong(c.GramsPerDay); break;
                case SetBusiness c:
                    At(c, Tag.SetBusiness); w.WriteLong(c.BusinessId); w.WriteInt(c.OpenHour); w.WriteInt(c.CloseHour); w.WriteFixed(c.Fee); w.WriteLong(c.OwnPerDay); w.WriteBool(c.BuyFromMarket);
                    break;
                case DepositSavings c: At(c, Tag.DepositSavings); w.WriteLong(c.Amount); break;
                case WithdrawSavings c: At(c, Tag.WithdrawSavings); w.WriteLong(c.Amount); break;
                case SetSavingsCover c: At(c, Tag.SetSavingsCover); w.WriteBool(c.Always); break;
                case CoverFromSavings c: At(c, Tag.CoverFromSavings); break;
                case TakeBackSavingsCover c: At(c, Tag.TakeBackSavingsCover); break;
                case RenewLease c: At(c, Tag.RenewLease); w.WriteLong(c.HouseholdId); w.WriteInt((int)c.Choice); break;
                case UpgradeHouse c: At(c, Tag.UpgradeHouse); w.WriteLong(c.BuildingId); if (w.Schema >= 30) w.WriteInt((int)c.Layout); break;
                case PaveRoad c when c.Tender != 0: At(c, Tag.PaveRoadTender); w.WriteInt(c.Road); w.WriteBool(c.Full); w.WriteLong(c.Gift); w.WriteInt(c.Tender); break;
                case PaveRoad c: At(c, Tag.PaveRoad); w.WriteInt(c.Road); w.WriteBool(c.Full); w.WriteLong(c.Gift); break;
                case RepairBuilding c: At(c, Tag.RepairBuilding); w.WriteInt(c.Building); w.WriteBool(c.Gift); break;
                case RepairRoad c: At(c, Tag.RepairRoad); w.WriteInt(c.Road); w.WriteLong(c.Gift); break;
                case PutUpBigBuilding c:
                    At(c, Tag.PutUpBigBuilding); w.WriteInt(c.TileId); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case SetHouseLayout c: At(c, Tag.SetHouseLayout); w.WriteLong(c.BuildingId); w.WriteInt((int)c.Layout); break;
                case RentColdStore c: At(c, Tag.RentColdStore); w.WriteInt(c.Tonnes); break;
                case SetKeepHeifers c: At(c, Tag.SetKeepHeifers); w.WriteBool(c.On); break;
                case SetMilkRound c: At(c, Tag.SetMilkRound); w.WriteBool(c.On); break;
                case LetShop c: At(c, Tag.LetShop); w.WriteLong(c.BuildingId); break;
                case EndShopLease c: At(c, Tag.EndShopLease); w.WriteLong(c.BuildingId); break;
                case RenewShopLease c: At(c, Tag.RenewShopLease); w.WriteLong(c.BuildingId); w.WriteInt((int)c.Choice); break;
                case HireGeneralManager c: At(c, Tag.HireGeneralManager); w.WriteLong(c.ApplicantId); w.WriteInt((int)c.Level); break;
                case DismissGeneralManager c: At(c, Tag.DismissGeneralManager); break;
                case JoinHolding c: At(c, Tag.JoinHolding); w.WriteLong(c.BusinessId); break;
                case LeaveHolding c: At(c, Tag.LeaveHolding); w.WriteLong(c.BusinessId); break;
                case SetHoldingTarget c: At(c, Tag.SetHoldingTarget); w.WriteInt((int)c.Target); break;
                case SendToCollege c: At(c, Tag.SendToCollege); w.WriteLong(c.CitizenId); w.WriteInt((int)c.Subject); break;
                case LeaveCollege c: At(c, Tag.LeaveCollege); w.WriteLong(c.CitizenId); break;
                case BuildCleaningPlant c: At(c, Tag.BuildCleaningPlant); w.WriteLong(c.BusinessId); break;
                case LetUnit c: At(c, Tag.LetUnit); w.WriteLong(c.BusinessId); w.WriteLong(c.NameId); break;
                case AnswerLease c: At(c, Tag.AnswerLease); w.WriteLong(c.BusinessId); w.WriteLong(c.TenantId); w.WriteBool(c.Renew); break;
                case SetDesks c: At(c, Tag.SetDesks); w.WriteLong(c.BusinessId); w.WriteInt(c.Projects); break;
                case SetOutsiders c: At(c, Tag.SetOutsiders); w.WriteLong(c.BusinessId); w.WriteBool(c.On); break;
                case BuyShares c: At(c, Tag.BuyShares); w.WriteString(c.Company); w.WriteLong(c.Shares); break;
                case SellShares c: At(c, Tag.SellShares); w.WriteString(c.Company); w.WriteLong(c.Shares); break;
                case ChooseTitle c: At(c, Tag.ChooseTitle); w.WriteString(c.Title); break;
                case WidenRoad c: At(c, Tag.WidenRoad); w.WriteInt(c.Road); w.WriteBool(c.Full); w.WriteLong(c.Gift); break;
                case SignContract c: At(c, Tag.SignContract); w.WriteString(c.GoodId); break;
                case RefuseOffer c: At(c, Tag.RefuseOffer); w.WriteString(c.GoodId); break;
                case EndContract c: At(c, Tag.EndContract); w.WriteString(c.GoodId); break;
                case GiveFamilyPost c: At(c, Tag.GiveFamilyPost); w.WriteLong(c.CitizenId); w.WriteLong(c.BusinessId); break;
                case SponsorStudent c: At(c, Tag.SponsorStudent); w.WriteLong(c.CitizenId); w.WriteInt((int)c.Subject); break;
                case DeclineScholarship c: At(c, Tag.DeclineScholarship); w.WriteLong(c.CitizenId); break;
                case StopScholarship c: At(c, Tag.StopScholarship); w.WriteLong(c.CitizenId); break;
                case AnswerScholarPost c: At(c, Tag.AnswerScholarPost); w.WriteLong(c.CitizenId); w.WriteBool(c.Give); break;
                case HireHelper c: At(c, Tag.HireHelper); w.WriteLong(c.BusinessId); break;
                case LetHelpersGo c: At(c, Tag.LetHelpersGo); w.WriteLong(c.BusinessId); w.WriteInt(c.Count); break;
                case MoveShop c when c.Tile >= 0: At(c, Tag.MoveShopToAcre); w.WriteLong(c.BusinessId); w.WriteInt(c.Tile); break;
                case MoveShop c: At(c, Tag.MoveShop); w.WriteLong(c.BusinessId); w.WriteLong(c.House); w.WriteInt(c.Pitch); break;
                case SetHireOut c: At(c, Tag.SetHireOut); w.WriteLong(c.MachineId); w.WriteBool(c.On); break;
                case SetMachineOperator c: At(c, Tag.SetMachineOperator); w.WriteLong(c.MachineId); w.WriteInt((int)c.Who); w.WriteLong(c.HandId); break;
                case ClearMachineOperator c: At(c, Tag.ClearMachineOperator); w.WriteLong(c.MachineId); break;
                case FitSolarPanel c: At(c, Tag.FitSolarPanel); w.WriteInt(c.Source); break;
                case BuildSilagePit c: At(c, Tag.BuildSilagePit); break;
                case BuyChaffCutter c: At(c, Tag.BuyChaffCutter); break;
                case GiveToTreasury c: At(c, Tag.GiveToTreasury); w.WriteLong(c.Amount); break;
                case CommissionWorks c when c.Tender != 0: At(c, Tag.CommissionWorksTender); w.WriteString(c.WorkId); w.WriteLong(c.Gift); w.WriteLong(c.Borrow); w.WriteBool(c.Bond); w.WriteInt(c.Seasons); w.WriteInt(c.Lots); w.WriteInt(c.Tender); break;
                case SeeScandal c: At(c, Tag.SeeScandal); break;
                case PutRevision c: At(c, Tag.PutRevision); break;
                case SetPlantLine c: At(c, Tag.SetPlantLine); w.WriteLong(c.BusinessId); w.WriteInt(c.Line); w.WriteBool(c.On); break;
                case GiftSecondarySchool c: At(c, Tag.GiftSecondarySchool); break;
                case SetPlantOwn c: At(c, Tag.SetPlantOwn); w.WriteLong(c.BusinessId); w.WriteInt(c.Line); w.WriteLong(c.GramsPerDay); break;
                case CommissionWorks c when c.Lots != 0: At(c, Tag.CommissionWorksLots); w.WriteString(c.WorkId); w.WriteLong(c.Borrow); w.WriteBool(c.Bond); w.WriteInt(c.Seasons); w.WriteInt(c.Lots); break;
                case BuyTownBond c: At(c, Tag.BuyTownBond); w.WriteLong(c.DebtId); w.WriteInt(c.Lots); break;
                case SellTownBond c: At(c, Tag.SellTownBond); w.WriteLong(c.DebtId); w.WriteInt(c.Lots); break;
                case SeeCount c: At(c, Tag.SeeCount); break;
                case PayPlanShare c: At(c, Tag.PayPlanShare); w.WriteString(c.WorkId); break;
                case FileMotion c: At(c, Tag.FileMotion); break;
                case CommissionWorks c when c.Borrow != 0: At(c, Tag.CommissionWorksBorrow); w.WriteString(c.WorkId); w.WriteLong(c.Borrow); w.WriteBool(c.Bond); w.WriteInt(c.Seasons); break;
                case CommissionWorks c when c.Gift > 0: At(c, Tag.CommissionWorksGift); w.WriteString(c.WorkId); w.WriteLong(c.Gift); break;
                case CommissionWorks c: At(c, Tag.CommissionWorks); w.WriteString(c.WorkId); break;
                case PostTrafficPolice c: At(c, Tag.PostTrafficPolice); w.WriteInt(c.Road); break;
                case StopTrafficPolice c: At(c, Tag.StopTrafficPolice); w.WriteInt(c.Road); break;
                case BuildWatchPost c: At(c, Tag.BuildWatchPost); w.WriteInt(c.TileId); break;
                case TakeDownWatchPost c: At(c, Tag.TakeDownWatchPost); w.WriteInt(c.Civic); break;
                case PostCivicJob c: At(c, Tag.PostCivicJob); w.WriteInt(c.Civic); break;
                case DismissStaff c: At(c, Tag.DismissStaff); w.WriteInt(c.Civic); break;
                case ScheduleFestival c: At(c, Tag.ScheduleFestival); w.WriteInt(c.Venue); w.WriteInt(c.Payer); w.WriteInt(c.DaysAhead); break;
                case AnswerEvent c: At(c, Tag.AnswerEvent); w.WriteInt(c.EventId); w.WriteInt(c.Choice); break;
                case SetCropInsurance c: At(c, Tag.SetCropInsurance); w.WriteBool(c.On); break;
                case SetPropertyInsurance c: At(c, Tag.SetPropertyInsurance); w.WriteBool(c.On); break;
                case SetBusinessInsurance c: At(c, Tag.SetBusinessInsurance); w.WriteLong(c.BusinessId); w.WriteBool(c.On); break;
                case AcceptContract c: At(c, Tag.AcceptContract); w.WriteLong(c.OfferId); break;
                case ListBusiness c: At(c, Tag.ListBusiness); w.WriteLong(c.BusinessId); w.WriteBool(c.Rushed); break;
                case CancelBusinessSale c: At(c, Tag.CancelBusinessSale); w.WriteLong(c.BusinessId); break;
                case SetBenefit c: At(c, Tag.SetBenefit); w.WriteLong(c.Employer); w.WriteInt((int)c.Benefit); w.WriteBool(c.On); break;
                case SetNightShift c: At(c, Tag.SetNightShift); w.WriteLong(c.BusinessId); w.WriteBool(c.On); break;
                case SetFeePreset c: At(c, Tag.SetFeePreset); w.WriteLong(c.BusinessId); w.WriteInt(c.Preset); break;
                case SetTuitionFee c: At(c, Tag.SetTuitionFee); w.WriteLong(c.BusinessId); w.WriteInt(c.Preset); break;
                case DismissSupervisor c: At(c, Tag.DismissSupervisor); break;
                case KeepRunningYourself c: At(c, Tag.KeepRunningYourself); w.WriteLong(c.BusinessId); break;
                case SetSupplyMode c: At(c, Tag.SetSupplyMode); w.WriteLong(c.BusinessId); w.WriteBool(c.Manual); break;
                case SetSupplyCap c: At(c, Tag.SetSupplyCap); w.WriteLong(c.BusinessId); w.WriteString(c.Good); w.WriteInt(c.Share); w.WriteLong(c.Grams); break;
                case NameTown c when c.Family != null: At(c, Tag.NameTownFamily); w.WriteString(c.Founder); w.WriteString(c.Town); w.WriteString(c.Family); break;
                case SetFamilyName c: At(c, Tag.SetFamilyName); w.WriteString(c.Name ?? ""); break;
                case Rename c when c.Family != null: At(c, Tag.RenameFamily); w.WriteBool(c.Town); w.WriteString(c.Name); w.WriteString(c.Family); break;
                case NameTown c: At(c, Tag.NameTown); w.WriteString(c.Founder); w.WriteString(c.Town); break;
                case Rename c: At(c, Tag.Rename); w.WriteBool(c.Town); w.WriteString(c.Name); break;
                case UpgradeHome c: At(c, Tag.UpgradeHome); break;
                case Marry c: At(c, Tag.Marry); w.WriteString(c.Bride); break;
                case NotYet c: At(c, Tag.NotYet); break;
                case SetWantChild c: At(c, Tag.SetWantChild); w.WriteBool(c.On); break;
                case NameChild c: At(c, Tag.NameChild); w.WriteLong(c.ChildId); w.WriteString(c.Name); break;
                case SetFamilyWork c: At(c, Tag.SetFamilyWork); w.WriteLong(c.CitizenId); w.WriteInt((int)c.Work); break;
                case AnswerMatch c: At(c, Tag.AnswerMatch); w.WriteLong(c.CitizenId); w.WriteBool(c.Yes); break;
                case SetMarketing c: At(c, Tag.SetMarketing); w.WriteLong(c.BusinessId); w.WriteLong(c.Budget); break;
                case SetKhata c: At(c, Tag.SetKhata); w.WriteLong(c.BusinessId); w.WriteBool(c.On); break;
                case SetKhataLimit c: At(c, Tag.SetKhataLimit); w.WriteLong(c.BusinessId); w.WriteLong(c.Limit); break;
                case CutOffHousehold c: At(c, Tag.CutOffHousehold); w.WriteLong(c.BusinessId); w.WriteLong(c.HouseholdId); w.WriteBool(c.Cut); break;
                case SetDish c: At(c, Tag.SetDish); w.WriteLong(c.BusinessId); w.WriteInt(c.Dish); w.WriteBool(c.On); break;
                case AcceptDeal c: At(c, Tag.AcceptDeal); w.WriteLong(c.OfferId); break;
                case DeclineDeal c: At(c, Tag.DeclineDeal); w.WriteLong(c.OfferId); break;
                case AcceptBuyOut c: At(c, Tag.AcceptBuyOut); w.WriteLong(c.OfferId); break;
                case BuyBackShare c: At(c, Tag.BuyBackShare); w.WriteLong(c.BusinessId); w.WriteInt((int)c.Kind); break;
                case HireManager c: At(c, Tag.HireManager); w.WriteLong(c.ApplicantId); w.WriteLong(c.BusinessId); w.WriteInt((int)c.Level); break;
                case DismissManager c: At(c, Tag.DismissManager); w.WriteLong(c.BusinessId); break;
                case SetManagerTarget c: At(c, Tag.SetManagerTarget); w.WriteLong(c.BusinessId); w.WriteInt((int)c.Target); break;
                case SetTerms c: At(c, Tag.SetTerms); w.WriteLong(c.SellerId); w.WriteLong(c.BuyerId); w.WriteString(c.BuyerRival); w.WriteString(c.Term); break;
                case AnswerPetition c: At(c, Tag.AnswerPetition); w.WriteInt(c.PetitionId); w.WriteInt(c.Closes); break;
                case ListParcel c: At(c, Tag.ListParcel); w.WriteString(c.ParcelId); break;
                case CancelSale c: At(c, Tag.CancelSale); w.WriteString(c.ParcelId); break;
                case ZoneParcel c: At(c, Tag.ZoneParcel); w.WriteString(c.ParcelId); if (w.Schema >= 30) w.WriteInt((int)c.Zone); break;
                case WidenTownPlan c: At(c, Tag.WidenTownPlan); w.WriteString(c.ParcelId); break;
                case NarrowTownPlan c: At(c, Tag.NarrowTownPlan); w.WriteString(c.ParcelId); break;
                case BuyEstatePlot c: At(c, Tag.BuyEstatePlot); w.WriteString(c.ParcelId); break;
                case LeaseEstatePlot c: At(c, Tag.LeaseEstatePlot); w.WriteString(c.ParcelId); break;
                case EndEstateLease c: At(c, Tag.EndEstateLease); w.WriteString(c.ParcelId); break;
                case UnzoneParcel c: At(c, Tag.UnzoneParcel); w.WriteString(c.ParcelId); break;
                case LeaseOutLand c: At(c, Tag.LeaseOutLand); w.WriteString(c.ParcelId); break;
                case EndLease c: At(c, Tag.EndLease); w.WriteString(c.ParcelId); break;
                case SetBudget c: At(c, Tag.SetBudget); w.WriteInt(c.Department); w.WriteLong(c.Amount); break;
                case AcceptBudget c: At(c, Tag.AcceptBudget); break;
                case SetTaxRate c: At(c, Tag.SetTaxRate); w.WriteInt((int)c.Tax); w.WriteLong(c.Rate.Raw); break;
                case UndoTaxRate c: At(c, Tag.UndoTaxRate); w.WriteInt((int)c.Tax); break;
                case SeeTaxTour c: At(c, Tag.SeeTaxTour); break;
                case EnactPolicy c: At(c, Tag.EnactPolicy); w.WriteInt((int)c.Policy); break;
                case RepealPolicy c: At(c, Tag.RepealPolicy); w.WriteInt((int)c.Policy); break;
                case SeePolicyTour c: At(c, Tag.SeePolicyTour); break;
                case PetitionRoad c:
                    At(c, Tag.PetitionRoad); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case BuildClinic c:
                    At(c, Tag.BuildClinic); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case BuildDoctorQuarters c:
                    At(c, Tag.BuildDoctorQuarters); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case PutCash c: At(c, Tag.PutCash); w.WriteLong(c.BusinessId); w.WriteLong(c.Amount); break;
                case TakeCash c: At(c, Tag.TakeCash); w.WriteLong(c.BusinessId); w.WriteLong(c.Amount); break;
                case BuyAnimal c:
                    At(c, Tag.BuyAnimal); w.WriteString(c.KindId); w.WriteBool(c.Financing != null);
                    if (c.Financing != null) { w.WriteString(c.Financing.LenderId); w.WriteLong(c.Financing.Amount); w.WriteInt(c.Financing.TermSeasons); }
                    break;
                case SellAnimal c: At(c, Tag.SellAnimal); w.WriteLong(c.AnimalId); break;
                case SetBuyGreenFodder c: At(c, Tag.SetBuyGreenFodder); w.WriteBool(c.On); break;
                case PostJob c when c.Place == 0: At(c, Tag.PostJob); w.WriteBool(c.AboveMarket); break;
                case PostJob c: At(c, Tag.PostJobAt); w.WriteLong(c.Place); w.WriteBool(c.AboveMarket); break;
                case CheckReference c: At(c, Tag.CheckReference); w.WriteLong(c.ApplicantId); break;
                case LetWorkerGo c: At(c, Tag.LetWorkerGo); w.WriteLong(c.BusinessId); break;
                case RunBusinessYourself c: At(c, Tag.RunBusinessYourself); w.WriteLong(c.BusinessId); break;
                case SendOnCourse c: At(c, Tag.SendOnCourse); w.WriteLong(c.Place); w.WriteLong(c.WorkerId); break;
                case SetLongDays c: At(c, Tag.SetLongDays); w.WriteLong(c.HandId); w.WriteBool(c.On); break;
                case AnswerHrEvent c: At(c, Tag.AnswerHrEvent); w.WriteLong(c.EventId); w.WriteInt(c.Choice); break;
                case BuyGodown c: At(c, Tag.BuyGodown); break;
                case RentWarehouse c: At(c, Tag.RentWarehouse); w.WriteInt(c.Tonnes); break;
                case LetGodown c: At(c, Tag.LetGodown); w.WriteBool(c.On); break;
                case InstallPump c: At(c, Tag.InstallPump); break;
                case SetPumpAcres c: At(c, Tag.SetPumpAcres); Tiles(c.Tiles); break;
                case SetBorewellAcres c: At(c, Tag.SetBorewellAcres); Tiles(c.Tiles); break;
                case DrillBorewell c: At(c, Tag.DrillBorewell); w.WriteInt(c.TileId); break;
                case BuildChannel c: At(c, Tag.BuildChannel); w.WriteInt(c.TileId); break;
                case LayDrip c: At(c, Tag.LayDrip); w.WriteInt(c.TileId); break;
                case Interview c: At(c, Tag.Interview); w.WriteLong(c.ApplicantId); break;
                case OfferContract c when c.Level == OfferLevel.Asked: At(c, Tag.OfferContract); w.WriteLong(c.ApplicantId); break;
                case OfferContract c: At(c, Tag.OfferAt); w.WriteLong(c.ApplicantId); w.WriteInt((int)c.Level); break;
                case RenewContract c: At(c, Tag.RenewContract); w.WriteLong(c.HandId); break;
                case DismissHand c: At(c, Tag.DismissHand); w.WriteLong(c.HandId); break;
                case OfferTownsperson c: At(c, Tag.OfferTownsperson); w.WriteLong(c.CitizenId); w.WriteInt((int)c.Level); break;
                case SetStandingOrder c:
                {
                    At(c, Tag.SetStandingOrder); w.WriteLong(c.HandId);
                    OrderSpec o = c.Order;
                    w.WriteInt((int)o.Kind); w.WriteLong(o.Target); w.WriteString(o.CropId); w.WriteInt((int)o.Seed); w.WriteString(o.FertiliserId);
                    w.WriteInt((int)o.Sell); w.WriteFixed(o.MinPrice); w.WriteBool(o.Once);
                    break;
                }
                case ClearStandingOrder c: At(c, Tag.ClearStandingOrder); w.WriteLong(c.HandId); w.WriteInt((int)c.Kind); w.WriteLong(c.Target); break;
                default: throw new System.ArgumentException("No save encoding for " + command.GetType().Name + ".");
            }
        }

        private static int[] ReadTiles(SaveReader r)
        {
            int n = r.ReadInt();
            if (n < 0 || n > 1000) throw new SaveFormatException("a list of " + n + " acres");
            var tiles = new int[n];
            for (int i = 0; i < n; i++) tiles[i] = r.ReadInt();
            return tiles;
        }

        public static Command Read(SaveReader r)
        {
            var tag = (Tag)r.ReadByte();
            if (tag == Tag.NewGame) return new NewGame(r.ReadULong(), r.ReadLong(), r.ReadLong());
            if (tag == Tag.AdvanceTo) return new AdvanceTo(r.ReadLong(), (AdvanceMode)r.ReadInt());
            if (tag == Tag.Sync) return new Sync(r.ReadLong());
            if (tag == Tag.DebugAdvance) return new DebugAdvance(r.ReadLong(), (AdvanceMode)r.ReadInt());
            if (tag == Tag.DebugNextEra) return new DebugNextEra();
            if (tag == Tag.LiveRun) return new LiveRun(r.ReadLong(), r.ReadLong(), r.ReadLong());
            long at = r.ReadLong();
            switch (tag)
            {
                case Tag.BuyParcel:
                {
                    string parcel = r.ReadString();
                    Financing f = r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null;
                    return new BuyParcel(at, parcel, f);
                }
                case Tag.SellParcel: return new SellParcel(at, r.ReadString());
                case Tag.TakeLoan: return new TakeLoan(at, r.ReadString(), r.ReadLong(), r.ReadInt());
                case Tag.RepayLoan: return new RepayLoan(at, r.ReadLong(), r.ReadLong());
                case Tag.RestructureLoan: return new RestructureLoan(at, r.ReadLong());
                case Tag.Sow: return new Sow(at, r.ReadInt(), r.ReadString(), (SeedSource)r.ReadInt(), r.ReadString());
                case Tag.Harvest: return new Harvest(at, r.ReadInt(), (Overflow)r.ReadInt());
                case Tag.ClearField: return new ClearField(at, r.ReadInt());
                case Tag.Spray: return new Spray(at, r.ReadInt());
                case Tag.SowGarden: return new SowGarden(at, r.ReadLong(), r.ReadString());
                case Tag.PickGarden: return new PickGarden(at, r.ReadLong(), (Overflow)r.ReadInt());
                case Tag.PlantTree: return new PlantTree(at, r.ReadLong(), r.ReadString());
                case Tag.PickFruit: return new PickFruit(at, r.ReadLong(), (Overflow)r.ReadInt());
                case Tag.RemoveTree: return new RemoveTree(at, r.ReadLong());
                case Tag.SetDietPlan: return new SetDietPlan(at, r.ReadString());
                case Tag.SetWorkHours: return new SetWorkHours(at, r.ReadString());
                case Tag.SetLabourSplit: return new SetLabourSplit(at, r.ReadInt());
                case Tag.SeeChapter: return new SeeChapter(at, r.ReadString());
                case Tag.CompleteStep: return new CompleteStep(at, r.ReadString());
                case Tag.SkipFirstSession: return new SkipFirstSession(at);
                case Tag.BuyMedicine: return new BuyMedicine(at);
                case Tag.SetEatFromStore: return new SetEatFromStore(at, r.ReadBool());
                case Tag.Offer:
                {
                    string good = r.ReadString();
                    long q = r.ReadLong();
                    return new Offer(at, good, q, r.ReadBool() ? r.ReadFixed() : (Fixed?)null);
                }
                case Tag.Withdraw: return new Withdraw(at, r.ReadString(), r.ReadLong());
                case Tag.SellToTrader: return new SellToTrader(at, r.ReadString(), r.ReadLong());
                case Tag.DeliverOrder: return new DeliverOrder(at, r.ReadLong(), r.ReadLong());
                case Tag.Buy: return new Buy(at, r.ReadString(), r.ReadLong());
                case Tag.GoToMandi:
                {
                    int n = r.ReadCount();
                    var loads = new List<MandiLoad>(n);
                    for (int i = 0; i < n; i++) loads.Add(new MandiLoad(r.ReadString(), r.ReadLong()));
                    return new GoToMandi(at, loads);
                }
                case Tag.HireDayLabourers: return new HireLabourers(at, r.ReadInt()); // retired by ADR 0048: kept in old logs as a hire
                case Tag.HireLabourers: r.ReadInt(); return new HireLabourers(at, r.ReadInt());
                case Tag.BuildHandHut: return new BuildHandHut(at, r.ReadInt());
                case Tag.BuildShed: return new BuildShed(at);
                case Tag.BuildFamilyHouse: return new BuildFamilyHouse(at, r.ReadInt());
                case Tag.AnswerFamilyRequest: return new AnswerFamilyRequest(at, r.ReadLong(), r.ReadBool());
                case Tag.FoundBusiness:
                case Tag.FoundOnPitch:
                case Tag.FoundInHouse:
                {
                    int pitch = tag == Tag.FoundOnPitch ? r.ReadInt() : -1;
                    long house = tag == Tag.FoundInHouse ? r.ReadLong() : 0;
                    string type = r.ReadString();
                    int tile = r.ReadInt();
                    long capital = r.ReadLong();
                    bool self = r.ReadBool();
                    return new FoundBusiness(at, type, tile, capital, self, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null, pitch, house: house);
                }
                case Tag.SetShop: return new SetShop(at, r.ReadLong(), r.ReadFixed(), r.ReadInt());
                case Tag.SetStallGoods: return new SetStallGoods(at, r.ReadLong(), r.ReadString(), r.ReadLong());
                case Tag.CloseBusiness: return new CloseBusiness(at, r.ReadLong());
                case Tag.SetMix: return new SetMix(at, r.ReadLong(), r.ReadString(), r.ReadLong());
                case Tag.EnlargeDairy: return new EnlargeBusiness(at, r.ReadLong(), r.ReadInt(), r.ReadInt());
                case Tag.FoundDairy:
                {
                    int animal = r.ReadInt();
                    int size = r.ReadInt();
                    string kind = r.ReadString();
                    int at0 = r.ReadInt();
                    long put = r.ReadLong();
                    bool yourself = r.ReadBool();
                    return new FoundBusiness(at, kind, at0, put, yourself, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null, -1, size, animal);
                }
                case Tag.FoundSized:
                {
                    int size = r.ReadInt();
                    string kind = r.ReadString();
                    int at0 = r.ReadInt();
                    long put = r.ReadLong();
                    bool yourself = r.ReadBool();
                    return new FoundBusiness(at, kind, at0, put, yourself, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null, -1, size);
                }
                case Tag.EnlargeBusiness: return new EnlargeBusiness(at, r.ReadLong(), r.ReadInt());
                case Tag.SetTruckRate: return new SetTruckRate(at, r.ReadInt());
                case Tag.SetBusFare: return new SetBusFare(at, r.ReadInt());
                case Tag.SetBusRoads: return new SetBusRoads(at, r.ReadInt());
                case Tag.SetMillShare: return new SetMillShare(at, r.ReadLong(), r.ReadInt());
                case Tag.SetBuyOnlyIfPays: return new SetBuyOnlyIfPays(at, r.ReadLong(), r.ReadBool());
                case Tag.SetMustardGrain: return new SetMustardGrain(at, r.ReadLong(), r.ReadLong());
                case Tag.BuildToSell: return new BuildToSell(at, r.ReadInt());
                case Tag.BuildToSellPucca: return new BuildToSell(at, r.ReadInt(), true);
                case Tag.LetToSell: return new LetToSell(at, r.ReadLong());
                case Tag.SetBusiness: return new SetBusiness(at, r.ReadLong(), r.ReadInt(), r.ReadInt(), r.ReadFixed(), r.ReadLong(), r.ReadBool());
                case Tag.DepositSavings: return new DepositSavings(at, r.ReadLong());
                case Tag.WithdrawSavings: return new WithdrawSavings(at, r.ReadLong());
                case Tag.SetSavingsCover: return new SetSavingsCover(at, r.ReadBool());
                case Tag.CoverFromSavings: return new CoverFromSavings(at);
                case Tag.TakeBackSavingsCover: return new TakeBackSavingsCover(at);
                case Tag.RenewLease: return new RenewLease(at, r.ReadLong(), (LeaseChoice)r.ReadInt());
                case Tag.UpgradeHouse:
                {
                    long house = r.ReadLong();
                    return new UpgradeHouse(at, house, r.Schema >= 30 ? (Land.HouseLayout)r.ReadInt() : Land.HouseLayout.OneFamily); // before flats it made one family's house
                }
                case Tag.PaveRoadTender: return new PaveRoad(at, r.ReadInt(), r.ReadBool(), r.ReadLong(), r.ReadInt());
                case Tag.PaveRoad: return new PaveRoad(at, r.ReadInt(), r.ReadBool(), r.ReadLong());
                case Tag.RepairBuilding: return new RepairBuilding(at, r.ReadInt(), r.ReadBool());
                case Tag.RepairRoad: return new RepairRoad(at, r.ReadInt(), r.ReadLong());
                case Tag.PutUpBigBuilding: return new PutUpBigBuilding(at, r.ReadInt(), r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null);
                case Tag.SetHouseLayout: return new SetHouseLayout(at, r.ReadLong(), (Land.HouseLayout)r.ReadInt());
                case Tag.BuildPuccaHouse:
                {
                    int tile = r.ReadInt();
                    var layout = (Land.HouseLayout)r.ReadInt();
                    Financing loan = r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null;
                    return new BuildFamilyHouse(at, tile, loan, true, layout);
                }
                case Tag.RentColdStore: return new RentColdStore(at, r.ReadInt());
                case Tag.SetKeepHeifers: return new SetKeepHeifers(at, r.ReadBool());
                case Tag.SetMilkRound: return new SetMilkRound(at, r.ReadBool());
                case Tag.LetShop: return new LetShop(at, r.ReadLong());
                case Tag.EndShopLease: return new EndShopLease(at, r.ReadLong());
                case Tag.RenewShopLease: return new RenewShopLease(at, r.ReadLong(), (People.LeaseChoice)r.ReadInt());
                case Tag.HireGeneralManager: return new HireGeneralManager(at, r.ReadLong(), (OfferLevel)r.ReadInt());
                case Tag.DismissGeneralManager: return new DismissGeneralManager(at);
                case Tag.JoinHolding: return new JoinHolding(at, r.ReadLong());
                case Tag.LeaveHolding: return new LeaveHolding(at, r.ReadLong());
                case Tag.SetHoldingTarget: return new SetHoldingTarget(at, (ManagerTarget)r.ReadInt());
                case Tag.SendToCollege: return new SendToCollege(at, r.ReadLong(), (Town.ScholarSubject)r.ReadInt());
                case Tag.LeaveCollege: return new LeaveCollege(at, r.ReadLong());
                case Tag.BuildCleaningPlant: return new BuildCleaningPlant(at, r.ReadLong());
                case Tag.LetUnit: return new LetUnit(at, r.ReadLong(), r.ReadLong());
                case Tag.AnswerLease: return new AnswerLease(at, r.ReadLong(), r.ReadLong(), r.ReadBool());
                case Tag.SetDesks: return new SetDesks(at, r.ReadLong(), r.ReadInt());
                case Tag.SetOutsiders: return new SetOutsiders(at, r.ReadLong(), r.ReadBool());
                case Tag.BuyShares: return new BuyShares(at, r.ReadString(), r.ReadLong());
                case Tag.SellShares: return new SellShares(at, r.ReadString(), r.ReadLong());
                case Tag.ChooseTitle: return new ChooseTitle(at, r.ReadString());
                case Tag.WidenRoad: return new WidenRoad(at, r.ReadInt(), r.ReadBool(), r.ReadLong());
                case Tag.SignContract: return new SignContract(at, r.ReadString());
                case Tag.RefuseOffer: return new RefuseOffer(at, r.ReadString());
                case Tag.EndContract: return new EndContract(at, r.ReadString());
                case Tag.GiveFamilyPost: return new GiveFamilyPost(at, r.ReadLong(), r.ReadLong());
                case Tag.SponsorStudent: return new SponsorStudent(at, r.ReadLong(), (Town.ScholarSubject)r.ReadInt());
                case Tag.DeclineScholarship: return new DeclineScholarship(at, r.ReadLong());
                case Tag.StopScholarship: return new StopScholarship(at, r.ReadLong());
                case Tag.AnswerScholarPost: return new AnswerScholarPost(at, r.ReadLong(), r.ReadBool());
                case Tag.MoveShop: return new MoveShop(at, r.ReadLong(), r.ReadLong(), r.ReadInt());
                case Tag.HireHelper: return new HireHelper(at, r.ReadLong());
                case Tag.LetHelpersGo: return new LetHelpersGo(at, r.ReadLong(), r.ReadInt());
                case Tag.MoveShopToAcre: return new MoveShop(at, r.ReadLong(), 0, -1, r.ReadInt());
                case Tag.SetHireOut: return new SetHireOut(at, r.ReadLong(), r.ReadBool());
                case Tag.SetMachineOperator: return new SetMachineOperator(at, r.ReadLong(), (Equipment.OperatorKind)r.ReadInt(), r.ReadLong());
                case Tag.ClearMachineOperator: return new ClearMachineOperator(at, r.ReadLong());
                case Tag.FitSolarPanel: return new FitSolarPanel(at, r.ReadInt());
                case Tag.BuildSilagePit: return new BuildSilagePit(at);
                case Tag.BuyChaffCutter: return new BuyChaffCutter(at);
                case Tag.GiveToTreasury: return new GiveToTreasury(at, r.ReadLong());
                case Tag.CommissionWorks: return new CommissionWorks(at, r.ReadString());
                case Tag.CommissionWorksGift: return new CommissionWorks(at, r.ReadString(), r.ReadLong());
                case Tag.CommissionWorksLots: return new CommissionWorks(at, r.ReadString(), 0, r.ReadLong(), r.ReadBool(), r.ReadInt(), r.ReadInt());
                case Tag.BuyTownBond: return new BuyTownBond(at, r.ReadLong(), r.ReadInt());
                case Tag.SellTownBond: return new SellTownBond(at, r.ReadLong(), r.ReadInt());
                case Tag.SeeCount: return new SeeCount(at);
                case Tag.PayPlanShare: return new PayPlanShare(at, r.ReadString());
                case Tag.FileMotion: return new FileMotion(at);
                case Tag.CommissionWorksTender: return new CommissionWorks(at, r.ReadString(), r.ReadLong(), r.ReadLong(), r.ReadBool(), r.ReadInt(), r.ReadInt(), r.ReadInt());
                case Tag.SeeScandal: return new SeeScandal(at);
                case Tag.PutRevision: return new PutRevision(at);
                case Tag.SetPlantLine: return new SetPlantLine(at, r.ReadLong(), r.ReadInt(), r.ReadBool());
                case Tag.GiftSecondarySchool: return new GiftSecondarySchool(at);
                case Tag.SetPlantOwn: return new SetPlantOwn(at, r.ReadLong(), r.ReadInt(), r.ReadLong());
                case Tag.CommissionWorksBorrow: return new CommissionWorks(at, r.ReadString(), 0, r.ReadLong(), r.ReadBool(), r.ReadInt());
                case Tag.PostTrafficPolice: return new PostTrafficPolice(at, r.ReadInt());
                case Tag.StopTrafficPolice: return new StopTrafficPolice(at, r.ReadInt());
                case Tag.BuildWatchPost: return new BuildWatchPost(at, r.ReadInt());
                case Tag.TakeDownWatchPost: return new TakeDownWatchPost(at, r.ReadInt());
                case Tag.PostCivicJob: return new PostCivicJob(at, r.ReadInt());
                case Tag.DismissStaff: return new DismissStaff(at, r.ReadInt());
                case Tag.ScheduleFestival: return new ScheduleFestival(at, r.ReadInt(), r.ReadInt(), r.ReadInt());
                case Tag.AnswerEvent: return new AnswerEvent(at, r.ReadInt(), r.ReadInt());
                case Tag.SetCropInsurance: return new SetCropInsurance(at, r.ReadBool());
                case Tag.SetPropertyInsurance: return new SetPropertyInsurance(at, r.ReadBool());
                case Tag.SetBusinessInsurance: return new SetBusinessInsurance(at, r.ReadLong(), r.ReadBool());
                case Tag.AcceptContract: return new AcceptContract(at, r.ReadLong());
                case Tag.ListBusiness: return new ListBusiness(at, r.ReadLong(), r.ReadBool());
                case Tag.CancelBusinessSale: return new CancelBusinessSale(at, r.ReadLong());
                case Tag.SetBenefit: return new SetBenefit(at, r.ReadLong(), (People.Benefit)r.ReadInt(), r.ReadBool());
                case Tag.SetNightShift: return new SetNightShift(at, r.ReadLong(), r.ReadBool());
                case Tag.SetFeePreset: return new SetFeePreset(at, r.ReadLong(), r.ReadInt());
                case Tag.SetTuitionFee: return new SetTuitionFee(at, r.ReadLong(), r.ReadInt());
                case Tag.DismissSupervisor: return new DismissSupervisor(at);
                case Tag.KeepRunningYourself: return new KeepRunningYourself(at, r.ReadLong());
                case Tag.SetSupplyMode: return new SetSupplyMode(at, r.ReadLong(), r.ReadBool());
                case Tag.SetSupplyCap: return new SetSupplyCap(at, r.ReadLong(), r.ReadString(), r.ReadInt(), r.ReadLong());
                case Tag.NameTownFamily: return new NameTown(at, r.ReadString(), r.ReadString(), r.ReadString());
                case Tag.SetFamilyName: return new SetFamilyName(at, r.ReadString());
                case Tag.RenameFamily: return new Rename(at, r.ReadBool(), r.ReadString(), r.ReadString());
                case Tag.NameTown: return new NameTown(at, r.ReadString(), r.ReadString());
                case Tag.Rename: return new Rename(at, r.ReadBool(), r.ReadString());
                case Tag.UpgradeHome: return new UpgradeHome(at);
                case Tag.Marry: return new Marry(at, r.ReadString());
                case Tag.NotYet: return new NotYet(at);
                case Tag.SetWantChild: return new SetWantChild(at, r.ReadBool());
                case Tag.NameChild: return new NameChild(at, r.ReadLong(), r.ReadString());
                case Tag.SetFamilyWork: return new SetFamilyWork(at, r.ReadLong(), (People.FamilyWork)r.ReadInt());
                case Tag.AnswerMatch: return new AnswerMatch(at, r.ReadLong(), r.ReadBool());
                case Tag.SetMarketing: return new SetMarketing(at, r.ReadLong(), r.ReadLong());
                case Tag.SetKhata: return new SetKhata(at, r.ReadLong(), r.ReadBool());
                case Tag.SetKhataLimit: return new SetKhataLimit(at, r.ReadLong(), r.ReadLong());
                case Tag.CutOffHousehold: return new CutOffHousehold(at, r.ReadLong(), r.ReadLong(), r.ReadBool());
                case Tag.SetDish: return new SetDish(at, r.ReadLong(), r.ReadInt(), r.ReadBool());
                case Tag.AcceptDeal: return new AcceptDeal(at, r.ReadLong());
                case Tag.DeclineDeal: return new DeclineDeal(at, r.ReadLong());
                case Tag.AcceptBuyOut: return new AcceptBuyOut(at, r.ReadLong());
                case Tag.BuyBackShare: return new BuyBackShare(at, r.ReadLong(), (Business.StakeKind)r.ReadInt());
                case Tag.HireManager: return new HireManager(at, r.ReadLong(), r.ReadLong(), (OfferLevel)r.ReadInt());
                case Tag.DismissManager: return new DismissManager(at, r.ReadLong());
                case Tag.SetManagerTarget: return new SetManagerTarget(at, r.ReadLong(), (ManagerTarget)r.ReadInt());
                case Tag.SetTerms: return new SetTerms(at, r.ReadLong(), r.ReadLong(), r.ReadString(), r.ReadString());
                case Tag.AnswerPetition: return new AnswerPetition(at, r.ReadInt(), r.ReadInt());
                case Tag.ListParcel: return new ListParcel(at, r.ReadString());
                case Tag.CancelSale: return new CancelSale(at, r.ReadString());
                case Tag.ZoneParcel:
                {
                    string zoned = r.ReadString();
                    return new ZoneParcel(at, zoned, r.Schema >= 30 ? (Town.Zone)r.ReadInt() : Town.Zone.Residential);
                }
                case Tag.WidenTownPlan: return new WidenTownPlan(at, r.ReadString());
                case Tag.NarrowTownPlan: return new NarrowTownPlan(at, r.ReadString());
                case Tag.BuyEstatePlot: return new BuyEstatePlot(at, r.ReadString());
                case Tag.LeaseEstatePlot: return new LeaseEstatePlot(at, r.ReadString());
                case Tag.EndEstateLease: return new EndEstateLease(at, r.ReadString());
                case Tag.UnzoneParcel: return new UnzoneParcel(at, r.ReadString());
                case Tag.LeaseOutLand: return new LeaseOutLand(at, r.ReadString());
                case Tag.EndLease: return new EndLease(at, r.ReadString());
                case Tag.SetBudget: return new SetBudget(at, r.ReadInt(), r.ReadLong());
                case Tag.AcceptBudget: return new AcceptBudget(at);
                case Tag.SetTaxRate: return new SetTaxRate(at, (Town.TaxKind)r.ReadInt(), Maths.Fixed.FromRaw(r.ReadLong()));
                case Tag.UndoTaxRate: return new UndoTaxRate(at, (Town.TaxKind)r.ReadInt());
                case Tag.SeeTaxTour: return new SeeTaxTour(at);
                case Tag.EnactPolicy: return new EnactPolicy(at, (Town.PolicyId)r.ReadInt());
                case Tag.RepealPolicy: return new RepealPolicy(at, (Town.PolicyId)r.ReadInt());
                case Tag.SeePolicyTour: return new SeePolicyTour(at);
                case Tag.PetitionRoad: return new PetitionRoad(at, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null);
                case Tag.BuildClinic: return new BuildClinic(at, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null);
                case Tag.BuildDoctorQuarters: return new BuildDoctorQuarters(at, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null);
                case Tag.PutCash: return new PutCash(at, r.ReadLong(), r.ReadLong());
                case Tag.TakeCash: return new TakeCash(at, r.ReadLong(), r.ReadLong());
                case Tag.BuildFamilyHouseLoan: return new BuildFamilyHouse(at, r.ReadInt(), new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()));
                case Tag.BuyAnimal:
                {
                    string kind = r.ReadString();
                    Financing f = r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null;
                    return new BuyAnimal(at, kind, f);
                }
                case Tag.SellAnimal: return new SellAnimal(at, r.ReadLong());
                case Tag.SetBuyGreenFodder: return new SetBuyGreenFodder(at, r.ReadBool());
                case Tag.PostJob: return new PostJob(at, r.ReadBool());
                case Tag.Interview: return new Interview(at, r.ReadLong());
                case Tag.OfferContract: return new OfferContract(at, r.ReadLong());
                case Tag.PostJobAt: return new PostJob(at, r.ReadLong(), r.ReadBool());
                case Tag.CheckReference: return new CheckReference(at, r.ReadLong());
                case Tag.OfferAt: return new OfferContract(at, r.ReadLong(), (OfferLevel)r.ReadInt());
                case Tag.LetWorkerGo: return new LetWorkerGo(at, r.ReadLong());
                case Tag.RunBusinessYourself: return new RunBusinessYourself(at, r.ReadLong());
                case Tag.SendOnCourse: return new SendOnCourse(at, r.ReadLong(), r.ReadLong());
                case Tag.SetLongDays: return new SetLongDays(at, r.ReadLong(), r.ReadBool());
                case Tag.AnswerHrEvent: return new AnswerHrEvent(at, r.ReadLong(), r.ReadInt());
                case Tag.BuyGodown: return new BuyGodown(at);
                case Tag.RentWarehouse: return new RentWarehouse(at, r.ReadInt());
                case Tag.InstallPump: return new InstallPump(at);
                case Tag.SetPumpAcres: return new SetPumpAcres(at, ReadTiles(r));
                case Tag.SetBorewellAcres: return new SetBorewellAcres(at, ReadTiles(r));
                case Tag.DrillBorewell: return new DrillBorewell(at, r.ReadInt());
                case Tag.BuildChannel: return new BuildChannel(at, r.ReadInt());
                case Tag.LayDrip: return new LayDrip(at, r.ReadInt());
                case Tag.BuildSecondShed: return new BuildShed(at, r.ReadInt());
                case Tag.BuyMachine:
                {
                    string kind = r.ReadString();
                    return new BuyMachine(at, kind, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null);
                }
                case Tag.LeaseMachine: return new LeaseMachine(at, r.ReadString());
                case Tag.HireMachine: return new HireMachine(at, r.ReadString());
                case Tag.SellMachine: return new SellMachine(at, r.ReadLong());
                case Tag.SetMaintenance: return new SetMaintenance(at, r.ReadLong(), r.ReadBool());
                case Tag.BuildSchool: return new BuildSchool(at, r.ReadBool() ? new Financing(r.ReadString(), r.ReadLong(), r.ReadInt()) : null);
                case Tag.StartAdultClass: return new StartAdultClass(at);
                case Tag.FindCodexCards:
                {
                    var cards = new System.Collections.Generic.List<Progress.CodexFind>();
                    int n = r.ReadCount();
                    for (int i = 0; i < n; i++)
                    {
                        string id = r.ReadString();
                        var numbers = new long[r.ReadCount()];
                        for (int k = 0; k < numbers.Length; k++) numbers[k] = r.ReadLong();
                        cards.Add(new Progress.CodexFind(id, numbers));
                    }
                    return new FindCodexCards(at, cards);
                }
                case Tag.ReadCodexCard: return new ReadCodexCard(at, r.ReadString());
                case Tag.HearAdvisors:
                {
                    var notes = new System.Collections.Generic.List<Progress.AdvisorNote>();
                    int n = r.ReadCount();
                    for (int i = 0; i < n; i++)
                    {
                        string id = r.ReadString();
                        long key = r.ReadLong();
                        bool report = r.ReadBool();
                        var numbers = new long[r.ReadCount()];
                        for (int k = 0; k < numbers.Length; k++) numbers[k] = r.ReadLong();
                        notes.Add(new Progress.AdvisorNote(id, key, report, numbers));
                    }
                    return new HearAdvisors(at, notes);
                }
                case Tag.PlantOrchard: return new PlantOrchard(at, r.ReadInt(), r.ReadString());
                case Tag.PickOrchard: return new PickOrchard(at, r.ReadInt(), (Overflow)r.ReadInt());
                case Tag.ClearOrchard: return new ClearOrchard(at, r.ReadInt());
                case Tag.SellOrchardOnTrees: return new SellOrchardOnTrees(at, r.ReadInt());
                case Tag.LetGodown: return new LetGodown(at, r.ReadBool());
                case Tag.RenewContract: return new RenewContract(at, r.ReadLong());
                case Tag.DismissHand: return new DismissHand(at, r.ReadLong());
                case Tag.OfferTownsperson: return new OfferTownsperson(at, r.ReadLong(), (OfferLevel)r.ReadInt());
                case Tag.SetStandingOrder:
                {
                    long hand = r.ReadLong();
                    var kind = (OrderTargetKind)r.ReadInt();
                    long target = r.ReadLong();
                    string crop = r.ReadString();
                    var seed = (SeedSource)r.ReadInt();
                    string fert = r.ReadString();
                    var sell = (SellRule)r.ReadInt();
                    Fixed min = r.ReadFixed();
                    bool once = r.ReadBool();
                    OrderSpec o = kind == OrderTargetKind.Tree ? OrderSpec.PickTree(target, sell, min)
                        : kind == OrderTargetKind.Animals ? OrderSpec.LookAfterAnimals((int)min.FloorToLong())
                        : OrderSpec.KeepCrop((int)target, crop, seed, fert, sell, min);
                    return new SetStandingOrder(at, hand, once ? o.ThisSeasonOnly() : o);
                }
                case Tag.ClearStandingOrder: return new ClearStandingOrder(at, r.ReadLong(), (OrderTargetKind)r.ReadInt(), r.ReadLong());
                default: throw new SaveFormatException("command tag " + (int)tag);
            }
        }
    }
}
