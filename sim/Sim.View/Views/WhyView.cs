using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.View.Views
{
    /// <summary>One cause on a Why? sheet: a plain sentence and its effect ("12% less", "no change") or its coins (spec 008 §3.6).</summary>
    public sealed class WhyRowVm
    {
        public string Label { get; }
        public string Value { get; }

        /// <summary>A short note under the row, or null.</summary>
        public string Note { get; }

        /// <summary>A section's heading (a Codex card's "Your numbers"), not a cause.</summary>
        public bool Heading { get; internal set; }

        public WhyRowVm(string label, string value, string note = null)
        {
            Label = label;
            Value = Text.Formatter.NoMinusZero(value);
            Note = note;
        }
    }

    /// <summary>A Why? sheet: the number asked about, its causes in words, and the lesson (ADR 0043 §3). Never a factor.</summary>
    public sealed class WhyVm
    {
        public string Title { get; internal set; }
        /// <summary>The headline figure; null when it would only repeat the title ("Water = Water").</summary>
        public string Value { get { return _value == Title ? null : _value; } internal set { _value = value; } }
        private string _value;
        public List<WhyRowVm> Rows { get; } = new List<WhyRowVm>();
        public string Footnote { get; internal set; }

        /// <summary>The small line over the title and an icon beside it: a Codex card's group (null: "Why?" and no icon).</summary>
        public string Kicker { get; internal set; }
        public string Icon { get; internal set; }
    }

    /// <summary>
    /// Builds every Why? (spec 008 §3.6, ADR 0043 §3). A row's key (<see cref="LineVm.WhyKey"/>) and id (<see cref="LineVm.WhyId"/>)
    /// pick the source; <see cref="Has"/> says whether a key has one, so the coverage test can find a number without a Why?.
    /// </summary>
    public static partial class WhyView
    {
        private delegate WhyVm Source(ViewContext ctx, long id);

        private static readonly Dictionary<string, Source> Sources = new Dictionary<string, Source>
        {
            // Land and crops (specs 002, 003).
            { "fertility", Fertility }, { "moisture", Moisture }, { "irrigation", Irrigation }, { "soil", Soil }, { "timeLeft", TimeLeft }, { "care", Care },
            { "water", Water }, { "weather", Weather }, { "yield", Yield }, { "spoils", Spoils }, { "landPrice", LandPrice }, { "landTotal", LandTotal }, { "landLoans", LandLoans }, { "landValue", (c, id) => LandValueViews.Why(c, (int)id) }, { OverlayView.CoverageWhyKey, OverlayView.CoverageWhy }, { OverlayView.PollutionWhyKey, OverlayView.PollutionWhy }, { PolicySheet.PollutionWhyKey, WhyPollutionLimits }, { OverlayView.HappinessWhyKey, OverlayView.HappinessWhy }, { ZoningViews.WaitingWhy, ZoningViews.Why }, { ZoningViews.UseWhy, ZoningViews.WhyUse }, { EstateViews.PlotWhy, EstateViews.Why }, { FlatViews.FlatWhy, FlatViews.Why }, { FlatViews.HouseWhy, FlatViews.WhyHouse }, { FlatViews.TerraceWhy, FlatViews.WhyTerrace }, { FlatViews.AwayWhy, FlatViews.WhyAway }, { FlatViews.NewWhy, FlatViews.WhyNew }, { HomesteadSheet.CostWhy, HomesteadSheet.WhyCost }, { LandLeaseViews.RentWhy, LandLeaseViews.Why },
            { "resale", Resale }, { "pests", Pests }, { SowSheet.PerHourWhy, SowPerHour },
            // The crop calendar's crop page (spec 020 §3.6b), by crop index.
            { CropCalendar.GrowsWhy, CropGrows }, { CropCalendar.WaterWhy, CropWater }, { CropCalendar.LabourWhy, CropLabour },
            { CropCalendar.SoilWhy, CropSoil }, { CropCalendar.SpoilsWhy, CropSpoils }, { CropCalendar.SeedWhy, CropSeed },
            // The garden and trees.
            { "bedTime", BedTime }, { "gardenSeason", GardenSeason }, { "gardenCrop", GardenCrop }, { "treeMatures", TreeMatures }, { "payback", Payback },
            { "sapling", Sapling },
            // Orchards (spec 013 §3.3, ADR 0090).
            { "orchardBears", OrchardBears }, { "orchardBatch", OrchardBatch }, { "orchardSpoils", OrchardSpoils }, { "orchardToday", OrchardToday },
            { "orchardContractor", OrchardContractor }, { "orchardPayback", OrchardPayback }, { "orchardPlant", OrchardPlant },
            // Money and the market (specs 004, 005).
            { "cash", Cash }, { "store", StoreFill }, { "yardWell", YardWell }, { "price", Price }, { "marketPrice", MarketPrice }, { "traderPrice", TraderPrice }, { "businessVillage", BusinessVillage },
            { "traderRoom", TraderRoom }, { "spoilage", Spoilage }, { "input", Input }, { "inputPrice", InputPrice }, { "mandi", Mandi },
            { "godown", Godown }, { "godownLet", GodownLet }, { "warehouse", Warehouse }, { "coldRent", ColdRent }, { "coldGood", ColdGood }, { "coldWorth", ColdWorth }, { "godownGood", GodownGood },
            { "netWorth", NetWorth }, { "creditLimit", CreditLimitWhy }, { "loan", LoanWhy }, { "borrow", BorrowWhy },
            { "season", SeasonWhy },
            // The truck and supermarket orders (spec 011).
            { "orderPrice", OrderPrice }, { "owed", Owed }, { "truck", Truck }, { "truckRoom", TruckRoom },
            // Time and weather (spec 001).
            { "calendar", CalendarWhy }, { "forecast", Forecast }, { "saved", Saved }, { "importFiles", ImportFiles }, { "town", TownRow }, { "townStart", TownStart }, { "playLog", PlayLogWhy }, { "textSize", TextSize },
            // The founder (spec 003).
            { "labour", Labour }, { "health", Health }, { "fatigue", Fatigue }, { "diet", Diet }, { "hours", WorkHoursWhy },
            { "dayLabour", DayLabour }, { "medicine", Medicine },
            // People (spec 006).
            { "hire", Hire }, { "hand.skill", HandSkill }, { "hand.hours", HandHours }, { "hand.wage", HandWage },
            { "hand.lapse", HandLapse }, { "hand.prepaid", HandPrepaid }, { "hut", Hut }, { "home", Home }, { "familyChild", FamilyChild }, { "familyFields", FamilyFields }, { "familyOutside", FamilyOutside }, { "familyCollege", FamilyCollege }, { "familySubject", FamilySubject }, { "familyPost", FamilyPost }, { "applicant", Applicant },
            { "orderMin", OrderMin }, { "order", Order }, { "post", Post }, { "free", FreeLabourers },
            // The hiring board (spec 015).
            { "jobUsual", JobUsual }, { "jobWage", JobWage }, { "jobReference", JobReference },
            { "staffOutput", StaffOutput }, { "staffOutputAt", StaffOutputAt }, { "staffLongDays", StaffLongDays },
            { "reputation", ReputationWhy },
            // The away card (spec 008 §3.9).
            { "away", Away },
            // The Hamlet (spec 009 §3.6).
            { "era", EraWhy },
            // The dairy co-op (spec 012, ADR 0061).
            { "milkPrice", MilkPrice }, { "milkToday", MilkToday }, { "shedCost", ShedCost }, { "animalMilk", AnimalMilk }, { "animalFed", AnimalFed },
            { "animalHealth", AnimalHealth }, { "animalMoney", AnimalMoney }, { "animalSell", AnimalSell }, { "animalBuy", AnimalBuy }, { "heiferKeep", HeiferKeep }, { "heiferRaise", HeiferRaise }, { "silagePit", SilagePit }, { "shedLimit", ShedLimit }, { "chaffCutter", ChaffCutter }, { "heiferGrowing", HeiferGrowing }, { "heiferWorth", HeiferWorth }, { "greenFodder", GreenFodder },
            { "feedStock", FeedStock }, { "animalWork", AnimalWork }, { "milkRound", MilkRound }, { ShopHouseRows.RentWhy, ShopHouseRows.Why }, { ShopHouseRows.LetWhy, ShopHouseRows.Choice }, { "fodderCut", FodderCut },
            // Your people (spec 014 §7).
            { GrowthLine.Why, GrowthLine.WhyOf }, { "townHappiness", TownHappiness }, { "employment", Employment }, { "household.income", HouseholdIncome }, { "household.budget", HouseholdBudget },
            { "household.savings", HouseholdSavings }, { "household.rent", HouseholdRent }, { "household.lease", HouseholdRent }, { BillViews.PowerWhy, HouseholdPower }, { BillViews.WaterWhy, HouseholdWater }, { BillViews.TownPowerWhy, TownPower }, { BillViews.TownWaterWhy, TownWater }, { RepairViews.Why, RepairWhy }, { "household.happiness", HouseholdHappiness }, { "household.home", HouseholdHome },
            { "citizen.age", CitizenAge }, { "citizen.health", CitizenHealth }, { "citizen.job", CitizenWork }, { "hand.home", HandHome },
            // Businesses (spec 016 §7).
            { BusinessWhere.Why, BusinessWhere.WhyOf }, { MillSheets.Why, MillSheets.WhyOf }, { PlantSheets.Why, PlantSheets.WhyOf }, { FirmSheets.Why, FirmSheets.WhyOf }, { TruckSheets.Why, TruckSheets.WhyOf }, { BusSheets.Why, BusSheets.WhyOf }, { DebtSheet.Why, DebtSheet.WhyOf }, { TruckSheets.Haul, TruckSheets.WhyHaul }, { BuildToSellSheets.Why, BuildToSellSheets.WhyOf }, { "planCrew", (c, i) => PlanLine(c, i, "crew") }, { "businessArea", BusinessArea }, { "businessFee", BusinessFee }, { "businessTrader", BusinessTrader }, { "businessWage", BusinessWage },
            { "businessOwn", BusinessOwn }, { "businessWorker", BusinessWorker }, { "businessHours", BusinessHours }, { "businessMarket", BusinessMarket },
            { "businessCash", BusinessCash }, { "hubProfit", HubProfit }, { "hubCash", HubCash }, { "supplyToday", SupplyToday }, { "supplyMode", SupplyModeWhy }, { "supplyCap", SupplyCapWhy }, { "stallPick", StallPick }, { "booksLine", BooksLine }, { "booksPlan", BooksPlan },
            { "businessWorth", BusinessWorthWhy }, { "businessHolds", BusinessHoldsWhy }, { "businessSale", BusinessSaleWhy }, { "businessBranch", BusinessBranchWhy }, // spec 028 §3.3
            { "supervisor", SupervisorWhy }, { "supervisorPays", SupervisorPaysWhy }, { "accident", AccidentWhy }, { "conflict", ConflictWhy }, { "association", AssociationWhy }, // spec 028 §3.9
            { "benefit", BenefitWhy }, { "loyalty", LoyaltyWhy }, { "night", NightWhy }, { "investorOffer", InvestorOfferWhy }, { "partnerOffer", PartnerOfferWhy }, { "dealBuyout", DealBuyoutWhy }, { "ownerRow", OwnerRowWhy }, { "ownerPaid", OwnerPaidWhy }, { "outsideLimit", OutsideLimitWhy }, { "shareBack", ShareBackWhy }, { "dealOffer", DealOfferWhy }, // spec 028 §3.4
            { ScholarSheet.Why, ScholarWhy }, { ScholarSheet.MarksWhy, ScholarMarks }, { ScholarSheet.SubjectWhy, ScholarSubjectWhy }, { ScholarSheet.PostWhy, ScholarPost }, { "holdingWage", HoldingWage }, { "holdingSave", HoldingSave }, { "holdingTarget", HoldingTarget }, { "holdingReport", HoldingReport }, { "holdingApplicant", HoldingApplicant }, { "managerWage", ManagerWage }, { "managerStyle", ManagerStyle }, { "managerApplicant", ManagerApplicant }, { "managerMiss", ManagerMiss }, { "managerTarget", ManagerGoal }, { "managerRaise", ManagerRaise }, // spec 028 §3.2
            { "invoiceTerms", InvoiceTerms }, { "invoiceOwed", InvoiceOwed }, { "invoiceLine", InvoiceLineWhy }, { "invoiceStop", InvoiceStop }, // spec 028 §3.1
            { "shopPiece", (c, i) => ShopPiece(c, i) }, { "shopCloth", (c, i) => ShopCloth(c, i) }, { "shopFurniture", (c, i) => ShopFurniture(c, i) },
            { "planCost", (c, i) => PlanLine(c, i, "cost") }, { "planFees", (c, i) => PlanLine(c, i, "fees") }, { "planSales", (c, i) => PlanLine(c, i, "sales") },
            { "planWheat", (c, i) => PlanLine(c, i, "wheat") }, { "planPower", (c, i) => PlanLine(c, i, "power") }, { "planLight", (c, i) => PlanLine(c, i, "light") }, { "planRepairs", (c, i) => PlanLine(c, i, "repairs") },
            { "planDepreciation", (c, i) => PlanLine(c, i, "depreciation") }, { "planWage", (c, i) => PlanLine(c, i, "wage") },
            { "planProfit", (c, i) => PlanLine(c, i, "profit") }, { "planCash", (c, i) => PlanLine(c, i, "cash") }, { "planPayback", (c, i) => PlanLine(c, i, "payback") },
            { "planLoan", (c, i) => PlanLine(c, i, "loan") }, { "planMonsoon", (c, i) => PlanLine(c, i, "monsoon") }, { MallSheets.Why, MallSheets.WhyOf }, { ItSheets.Why, ItSheets.WhyOf }, { TrafficViews.Why, TrafficViews.WhyOf }, { ShareSheets.Why, ShareSheets.WhyOf }, { TitleSheet.Why, TitleSheet.WhyOf }, { ExitSheet.WaitWhyKey, ExitSheet.WaitWhy }, { ExportSheets.Why, ExportSheets.WhyOf }, { ExportSheets.PlanWhy, ExportSheets.WhyPlan }, { ExportSheets.GoodWhy, ExportSheets.WhyOfGood }, { ExportSheets.OfferWhy, ExportSheets.WhyOffer }, { ExportSheets.CityWhy, ExportSheets.WhyCity }, { ExportSheets.PastWhy, ExportSheets.WhyPast }, { ItSheets.PlanWhy, ItSheets.WhyPlan }, { MallSheets.TenantWhy, MallSheets.WhyTenant }, { MallSheets.NameWhy, MallSheets.WhyName }, { "kiln", KilnWhy }, { "hardware", HardwareWhy }, { "embankment", EmbankmentWhy }, { DairyFarmSheets.Why, DairyFarmSheets.WhyOf }, { PrivateClinicSheets.Why, PrivateClinicSheets.WhyOf }, { HotelSheets.Why, HotelSheets.WhyOf }, { "planDung", (c, i) => PlanLine(c, i, "dung") }, { "planVet", (c, i) => PlanLine(c, i, "vet") }, { "tempo", TempoWhy }, { "tuition", TuitionWhy }, { "meals", MealsWhy }, { "planHours", PlanHours }, { "planInterest", (c, i) => PlanLine(c, i, "interest") },
            { "businessOverdraft", BusinessOverdraft }, { "businessClose", BusinessClose },
            { "businessPeople", BusinessPeople }, { "recipeShops", RecipeShops }, { "recipeInput", RecipeInput }, { "recipeMade", RecipeMade },
            { "recipeStock", RecipeStock }, { "recipeMix", RecipeMix }, { "dairyMilk", DairyMilk }, { "dairyNeighbours", DairyNeighbours },
            { "dairyMilkADay", DairyMilkADay },
            // Shops and customer choice (spec 017 §7).
            { "shopShare", ShopShare }, { "shopToday", ShopToday }, { "shopLost", ShopLost }, { "shopPeople", ShopPeople }, { "shopDemand", ShopDemand },
            { "shopReference", ShopReference }, { "shopPrice", ShopPrice }, { "shopExpected", ShopExpected }, { "pitchRent", PitchRent }, { ShopSite.Why, ShopSite.WhyOf }, { TeamView.More, TeamView.WhyMore }, { TeamView.Others, TeamView.WhyOthers }, { "shopPutOut", ShopPutOut },
            { GrowthSheet.MarketingWhy, GrowthMarketing }, { GrowthSheet.MarketValueWhy, GrowthMarketValue }, { GrowthSheet.KhataWhy, GrowthKhata }, { GrowthSheet.LimitWhy, GrowthLimit }, { GrowthSheet.LossWhy, GrowthLoss }, { GrowthSheet.ValueWhy, GrowthValue }, { GrowthSheet.OwedWhy, GrowthOwed }, { GrowthSheet.HouseholdWhy, GrowthHousehold }, // spec 028 §3.10
            { "shopMilk", ShopMilk }, { "planRent", (c, i) => PlanLine(c, i, "rent") }, { "planHaulage", (c, i) => PlanLine(c, i, "haulage") }, { "shopStars", ShopStars }, { "shopQuality", ShopQuality },
            // The school (spec 018).
            { "road", RoadWhy }, { HighwaySheet.Why, HighwayWhy }, { StationSheet.Why, StationWhy }, { RiverSheet.Why, RiverWhy }, { YourBondSheet.Why, YourBondWhy }, { "clinic", ClinicWhy }, { "civic", CivicWhy }, { SecondarySheet.Why, SecondaryWhy }, { "utility", UtilityWhy }, { UpgradeSheet.Why, UpgradeHouseWhy }, { BigBuildingSheet.Why, BigBuildingSheet.WhyPrice }, { EnlargeSheet.Why, EnlargeWhy }, { SolarSheet.Why, SolarWhy }, { CollegeSheet.Why, CollegeWhy }, { HospitalSheet.Why, HospitalWhy }, { "light", LightWhy }, { "utilityTown", UtilityTownWhy }, { "lane", LaneWhy }, { RoadWayViews.Why, RoadWayWhy }, { "build", BuildWhy }, { "cohort", CohortWhyView },
            { "schoolCost", SchoolCost }, { "schoolUpkeep", SchoolUpkeep }, { "schoolPupils", SchoolPupils },
            { "adultClass", AdultClass }, { "literacy", Literacy }, { "citizen.school", CitizenSchool }, { "citizen.tuition", CitizenTuition }, { "codex", Codex }, { ChronicleSheet.Why, ChronicleLine }, { AlmanacSheet.Why, AlmanacWhy },
            // The town treasury (spec 021).
            { "treasuryBalance", TreasuryBalance }, { "treasuryUntied", TreasuryUntied }, { "treasuryTied", TreasuryTied }, { "treasuryRents", TreasuryRents },
            { "treasuryGifts", TreasuryGifts }, { "treasuryDept", TreasuryDept }, { "treasuryDue", TreasuryDue }, { "treasuryIn", TreasuryIn }, { "treasuryLeft", TreasuryLeft }, { "treasuryWindow", TreasuryWindow }, { "policy", PolicyWhy }, { "taxHouse", TaxHouseWhy }, { "taxBusiness", TaxBusinessWhy }, { "taxCollected", TaxCollectedWhy }, { "taxMarket", TaxMarketWhy }, { "shopFee", ShopFeeWhy }, { "treasuryAccount", TreasuryAccount },
            { "treasuryFund", TreasuryFund },
            // Town life (spec 026).
            { "event", EventWhy }, { "eventHist", EventHistWhy }, { "hardTimes", HardTimesWhy },
            // Insurance (spec 027 §3.5-§3.6).
            { InsuranceSheet.CropWhy, InsuranceCropWhy }, { InsuranceSheet.PropertyWhy, InsurancePropertyWhy }, { InsuranceSheet.BusinessWhy, InsuranceBusinessWhy }, { InsuranceSheet.ClaimWhy, InsuranceClaimWhy }, { InsuranceSheet.PremiumWhy, InsurancePremiumWhy }, { InsuranceSheet.DueWhy, InsuranceDueWhy },
            { ContractSheet.OfferWhy, ContractOfferWhy }, { ContractSheet.OpenWhy, ContractOpenWhy }, { ContractSheet.DoneWhy, ContractDoneWhy }, { ContractSheet.DueWhy, ContractDueWhy },
            { CouncilSheet.Why, CouncilChance }, { ConflictSheet.Why, ConflictScoreWhy }, { ConflictSheet.ShareWhy, ConflictShareWhy }, { ConflictSheet.HeldWhy, HeldGrantWhy }, { TenderSheet.Why, TenderWhy }, { ElectionSheet.Why, ElectionWhy }, { RivalSheet.Why, ChairWhy }, { Mayor.Why, Mayor.WhyOf }, { ElectionSheet.CouncilWhy, CouncilWhy }, { ElectionSheet.JobsWhy, JobsWhy }, { ElectionSheet.GrantWhy, GrantWhy }, { "lifeApproval", LifeApproval }, { "lifePetition", LifePetition }, { BusinessEarnings.Earned, BusinessEarned }, { BusinessEarnings.Pay, BusinessPay }, { "festival", Festival }, { "festivalLift", FestivalLift }, { "festivalDay", FestivalDay }, { "festivalShops", FestivalShops }, { "lifeScore", LifeScore }, { "lifePull", LifePull }, { "lifeCrime", LifeCrime }, { "lifeRatio", LifeRatio }, { "lifeCrimeAcre", LifeCrimeAcre },
            // Equipment (spec 013 §3.2).
            { "machine", Machine }, { "operatorHours", OperatorHours }, { "machineValue", MachineValue }, { "hireFee", HireFee }, { "hireCost", HireCost }, { "hirePays", HirePays }, { "fieldTools", FieldTools },
        };

        /// <summary>True when <paramref name="key"/> has a Why? source (report lines are "report.&lt;line&gt;").</summary>
        public static bool Has(string key)
        {
            return key != null && (Sources.ContainsKey(key) || key.StartsWith("report.", System.StringComparison.Ordinal));
        }

        public static WhyVm Build(ViewContext ctx, string key, long id)
        {
            if (key.StartsWith("report.", System.StringComparison.Ordinal)) return ReportLineWhy(ctx, key.Substring(7), id);
            WhyVm vm = Sources[key](ctx, id);
            ManagerDaySheet.Explain(ctx, key, id, vm); // a daily choice a manager made says so (ADR 0378)
            return vm;
        }

        // ---- Wording helpers -------------------------------------------------------------------------------------------------

        /// <summary>A factor's effect in words: "12% more", "12% less" or "no change" (never the factor itself).</summary>
        public static string Effect(ViewContext ctx, Fixed factor)
        {
            long pct = ((factor - Fixed.One) * Fixed.FromInt(100)).RoundToLong();
            if (pct == 0) return ctx.Strings.Get("why.same");
            return ctx.Strings.Get(pct > 0 ? "why.more" : "why.less", "n", ctx.Fmt.Integer(System.Math.Abs(pct)));
        }

        /// <summary>The milk round (spec 037 §3.6): the town's loose milk, what went door to door, the price beside the co-op's and the homes' hours.</summary>
        private static WhyVm MilkRound(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.Livestock.LivestockState st = sim.State.Livestock;
            var ld = Sim.Core.Livestock.LivestockRules.Defs(sim).Livestock;
            var p = sim.Config.Game.Population;
            bool sold = st.MilkRound && st.RoundMl > 0;
            string factor = ctx.Fmt.Decimal1(ld.MilkRoundPriceFactor), per = ctx.Fmt.Integer(ld.MilkRoundHouseholdsPerHour);
            long demand = (p.MilkLitresPerRealDay * p.RealDaysPerGameDay * Sim.Core.People.HouseholdRules.Eaters(sim)).MulRatio(1000, 1).RoundToLong();
            WhyVm vm = New(ctx, "why.milkRound.title", sold ? ctx.Fmt.Coins(st.RoundAmount) : ctx.Strings.Get(st.MilkRound ? "shed.roundOn" : "shed.roundOff"));
            Text(vm, ctx, "why.milkRound.demand", "milk", ctx.Fmt.Litres(demand));
            if (!sold)
            {
                Text(vm, ctx, "why.milkRound.rule", "factor", factor, "homes", per);
                return vm;
            }
            Text(vm, ctx, "why.milkRound.sold", "milk", ctx.Fmt.Litres(st.RoundMl));
            Text(vm, ctx, "why.milkRound.money", "factor", factor, "amount", ctx.Fmt.Coins(st.RoundAmount), "coop", ctx.Fmt.Coins(st.RoundAmount - st.RoundExtra), "extra", ctx.Fmt.Coins(st.RoundExtra));
            Text(vm, ctx, "why.milkRound.homes", "homes", ctx.Fmt.Integer(st.RoundHouseholds), "per", per);
            return vm;
        }

        private static WhyVm New(ViewContext ctx, string titleKey, string value, params string[] args)
        {
            return new WhyVm { Title = ctx.Strings.Get(titleKey, args), Value = value };
        }

        private static void Row(WhyVm vm, ViewContext ctx, string labelKey, string value, params string[] args)
        {
            vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(labelKey, args), value));
        }

        private static void Text(WhyVm vm, ViewContext ctx, string key, params string[] args)
        {
            vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key, args), null));
        }

        private static string Pct(ViewContext ctx, Fixed share) { return ctx.Fmt.Percent(share); }

        private static string Kg(ViewContext ctx, Fixed kg) { return ctx.Fmt.Kg((kg * Fixed.FromInt(1000)).RoundToLong()); }

        private static string Money(ViewContext ctx, long money) { return ctx.Fmt.Coins(money); }

        private static string Price(ViewContext ctx, Fixed p) { return ctx.Fmt.PricePerKg(p); }

        private static string Num(ViewContext ctx, Fixed v) { return ctx.Fmt.Integer(v.RoundToLong()); }

        private static Tile TileOf(ViewContext ctx, long id) { return ctx.Sim.State.Land.Tiles[(int)id]; }

        private static string CropName(ViewContext ctx, CropDef def) { return ctx.Strings.Get(def.NameKey); }

        private static Crop CropOn(ViewContext ctx, long tileId) { return ctx.Sim.State.Farm.CropOn((int)tileId); }

        private static string SeasonName(ViewContext ctx, Season s) { return ctx.Strings.Get("season." + s.ToString().ToLowerInvariant()); }

        private static Season SeasonNow(ViewContext ctx) { return Calendar.SeasonAt(ctx.Now, ctx.Sim.Clock); }
    }
}
