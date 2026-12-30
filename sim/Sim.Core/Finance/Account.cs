using System;

namespace Sim.Core.Finance
{
    /// <summary>
    /// The chart of accounts (spec 005 §3.1). The value is the account id. A business's own ledger (spec 016 §3.2) uses the same chart:
    /// Cash, Stock, Buildings, Equipment, Overdraft, Bank loans, Owner's capital, Sales, Service income, Cost of goods sold, Wages
    /// (5100), Power, Repairs, Depreciation, Interest.
    /// </summary>
    public enum Account
    {
        Cash = 1000,

        /// <summary>Your savings at the co-op bank (spec 019 §3.5, ADR 0101 §2): never collateral, never seized.</summary>
        BankDeposit = 1020,

        /// <summary>Your lots in the town's bonds, at face value (spec 040 §3.7, schema 35): never collateral, never seized.</summary>
        TownBondsHeld = 1030,

        /// <summary>Your shares in companies outside the valley, at what you paid for them with the fee (spec 053 §3.3, schema 47): never collateral.</summary>
        SharesHeld = 1040,
        PrepaidLivingCosts = 1100,
        PrepaidWages = 1110,
        PrepaidRent = 1120,
        InputsInStore = 1200,

        /// <summary>A business's stock of inputs and goods at cost (spec 016).</summary>
        BusinessStock = 1210,
        OwedByBuyers = 1300,
        Land = 1500,
        Buildings = 1600,
        AccumulatedDepreciation = 1650,
        Trees = 1700,
        Livestock = 1750,

        /// <summary>The founder's money put into businesses, at cost (spec 016 §3.2).</summary>
        InvestmentInBusinesses = 1800,
        Equipment = 1610,

        MoneylenderLoans = 2100,
        Overdraft = 2150,
        BankLoans = 2200,
        InterestPayable = 2300,

        /// <summary>What a business owes other businesses for goods bought on terms (spec 028 §3.1, schema 23); the seller books the same as Owed by buyers (1300). Business books only.</summary>
        TradePayable = 2350,

        /// <summary>Tax billed and not yet paid, to the town (spec 022 §3.1, §3.2): paid first at the next close. The founder's and each business's own.</summary>
        TaxOwed = 2400,

        /// <summary>What an investor or a partner put into a business, owed to them as their share (spec 028 §3.4, schema 23): a liability of the business, so your equity in it is what is left. Business books only.</summary>
        OutsideEquity = 2500,

        OpeningEquity = 3000,
        RetainedEarnings = 3100,

        /// <summary>A business's owner's capital: what the founder put in, less drawings (spec 016 §3.2).</summary>
        OwnersCapital = 3200,

        /// <summary>The profit an investor's or a partner's share was paid at the closes (spec 028 §3.4, schema 23): a distribution, not an expense. Business books only.</summary>
        OutsideDrawings = 3250,

        CropSales = 4000,
        FruitSales = 4010,
        MilkSales = 4020,
        LivestockSales = 4030,

        /// <summary>What neighbours pay for your tractor's days on their fields (US-256, ADR 0137): farm income, matching the diesel and repairs it costs. Schema 21.</summary>
        MachineHire = 4040,

        /// <summary>What crop insurance paid when luck took more than the excess (spec 027 §3.5, schema 22): farm income, never passive.</summary>
        InsuranceClaims = 4045,
        DayLabourEarnings = 4100,

        /// <summary>What your businesses pay your own children for their posts (spec 049 §3.5, schema 44), and the district's part for a teacher: into your wallet, outside farm profit.</summary>
        FamilyWages = 4110,
        RentReceived = 4200,

        /// <summary>The rent of land you lease out (spec 024 §3.6): passive income like a house's rent, outside farm profit. Schema 20.</summary>
        LandRentReceived = 4210,

        /// <summary>Drawings beyond what the founder put into businesses (spec 016 §3.2).</summary>
        BusinessDrawingsIncome = 4300,

        /// <summary>The deposit's interest, added at each close (spec 019 §3.5). Other money, not farm profit.</summary>
        InterestOnSavings = 4400,

        /// <summary>The coupon your lots of the town's bonds paid (spec 040 §3.7, schema 35), and what a sale earned since the last close. Other money, not farm profit.</summary>
        InterestOnTownBonds = 4410,

        /// <summary>What companies paid at a close on the shares held since the last one (spec 053 §3.1, schema 47). Other money, not farm profit.</summary>
        Dividends = 4420,
        Sales = 4500,
        ServiceIncome = 4510,
        GainOnAssetSales = 4800,

        /// <summary>A regional grant paid at a close after you applied (spec 027 §3.2, schema 22): other income, never farm profit.</summary>
        RegionalGrants = 4350,

        /// <summary>What property and business insurance paid after a fire or a pause (spec 027 §3.6, schema 22): other income, outside farm profit.</summary>
        InsuranceClaimsReceived = 4355,

        /// <summary>A kept calf's and a growing heifer's rise in worth (spec 025 §3.8, ADR 0135): not cash, outside farm profit. Schema 21.</summary>
        HerdGrowth = 4810,
        DebtWrittenOff = 4900,

        SeedsAndPlanting = 5000,
        FertiliserAndSpraying = 5010,
        AnimalFeed = 5020,
        VetAndBreeding = 5030,

        /// <summary>Crop insurance's premiums, charged at each sowing (spec 027 §3.5, schema 22): a farm cost.</summary>
        CropInsurancePremiums = 5035,

        /// <summary>What a forward contract's shortfall cost at its delivery close (spec 027 §3.7, schema 22): a farm cost, the price rose above the contract's.</summary>
        ContractSettlement = 5036,
        HiredLabour = 5100,
        LivingCosts = 5200,
        HealthCosts = 5250,

        /// <summary>The house tax you pay as the owner of the town's houses (spec 022 §3.1). Not farm profit.</summary>
        HouseTax = 5270,

        /// <summary>A fire's repair bill (spec 027 §3.4, schema 22): outside farm profit.</summary>
        DisasterLoss = 5280,

        /// <summary>What you paid to soften an event: tankers, drains, a fine, a second supplier (spec 027 §3.2, schema 22): outside farm profit.</summary>
        EventCosts = 5285,

        /// <summary>Property and business insurance's premiums, charged at the close (spec 027 §3.6, schema 22): outside farm profit.</summary>
        InsurancePremiums = 5287,

        /// <summary>The one paid rename of the founder or the town (spec 034 §3.1, schema 26): with living costs, outside farm profit.</summary>
        NameChanges = 5290,

        /// <summary>Weddings in the founder's family (spec 035 §3.2, schema 28): with living costs, outside farm profit.</summary>
        Weddings = 5295,

        /// <summary>The founder's gifts to the village: the school, its upkeep, adult classes (spec 018, ADR 0095 §5). Outside farm profit.</summary>
        GiftsToVillage = 5260,
        Rent = 5300,
        Interest = 5400,
        PenaltyInterest = 5410,
        Depreciation = 5500,
        LossOnAssetSales = 5600,
        TransportAndSelling = 5700,
        CostOfGoodsSold = 5800,
        Power = 5810,
        Repairs = 5820,

        /// <summary>A shop's marketing budget for the season ahead (spec 028 §3.10, schema 24), on its own books.</summary>
        Marketing = 5840,

        /// <summary>What khata customers never paid, written off at the close (spec 028 §3.10, ADR 0167, schema 24), on the shop's own books.</summary>
        BadDebt = 5845,

        /// <summary>What a polluting business pays at the close while the pollution limits work: filters and a monitor, on its own books (spec 042 §3.4, G16, schema 36).</summary>
        Compliance = 5850,

        /// <summary>A business's electricity after 20:00 (spec 049 §3.10): its light by the hour, paid to the town at the close.</summary>
        EveningLight = 5860,

        /// <summary>A business's tax on its season profit (spec 022 §3.2), on its own books.</summary>
        BusinessTax = 5830,

        // The town treasury's accounts (spec 021 §3.2, ADR 0108; save schema 19): its own ledger, never the founder's.
        /// <summary>The district's one-off start-up grant at the Township's opening.</summary>
        StartUpGrant = 4600,
        GrantUntied = 4610,

        /// <summary>The per-resident grant tied to the clinic being staffed.</summary>
        GrantTied = 4620,
        PitchRents = 4630,
        HouseTaxIncome = 4640,
        /// <summary>The families' electricity and water bills (spec 045, save schema 41).</summary>
        ElectricityBills = 4641,
        WaterBills = 4642,
        BusinessTaxIncome = 4650,
        /// <summary>The town's market fees on shop sales (spec 040 §3.6).</summary>
        MarketFeeIncome = 4655,
        /// <summary>The truck terminal fees the highway junction brings the town each close (spec 040 §3.5).</summary>
        TerminalFees = 4657,

        /// <summary>What the town's sorted waste sells for (spec 042 §3.5, save schema 40).</summary>
        SortedWaste = 4658,

        /// <summary>The solar park's spare power, sold for the town (spec 049 §3.4, save schema 43).</summary>
        SolarSales = 4659,

        /// <summary>Permit fees (spec 024).</summary>
        Fees = 4660,

        /// <summary>Change-of-land-use fees (spec 036 §3.3, schema 30).</summary>
        LandUseFees = 4665,
        GiftsFromFounder = 4670,

        // One expense account a department, in the order they are paid (spec 021 §3.4; the seventh, Policies, is spec 022 §3.5's).
        DeptOffice = 5910,
        DeptHealth = 5920,
        DeptEducation = 5930,
        DeptRoads = 5940,
        DeptSafety = 5950,
        DeptUtilities = 5960,
        DeptPolicies = 5970,

        // The town's debts (spec 040 §3.4, US-166, save schema 34): what it owes, what it has set aside for a bond, and the interest.
        TownBondReserve = 1060,
        TownLoans = 2600,
        TownBonds = 2610,
        DistrictAdvance = 2620,
        TownInterest = 5985,

        /// <summary>A festival the town paid for (spec 026 §3.1, schema 22): spent at once to suppliers outside the town, outside any department's budget.</summary>
        Festivals = 5980,

        /// <summary>The town buildings' big repairs (spec 046, save schema 41): each comes once in years, outside any department's budget.</summary>
        BigRepairs = 5982,
    }

    public enum AccountGroup
    {
        Assets = 1,
        Liabilities = 2,
        Equity = 3,
        Income = 4,
        Expenses = 5,
    }

    public static class Accounts
    {
        /// <summary>Every account in id order: the order balances are kept, hashed and reported in.</summary>
        public static readonly Account[] All =
        {
            Account.Cash, Account.BankDeposit, Account.PrepaidLivingCosts, Account.PrepaidWages, Account.PrepaidRent, Account.InputsInStore, Account.BusinessStock, Account.OwedByBuyers, Account.Land,
            Account.Buildings, Account.Equipment, Account.AccumulatedDepreciation, Account.Trees, Account.Livestock, Account.InvestmentInBusinesses,
            Account.MoneylenderLoans, Account.Overdraft, Account.BankLoans, Account.InterestPayable,
            Account.OpeningEquity, Account.RetainedEarnings, Account.OwnersCapital,
            Account.CropSales, Account.FruitSales, Account.MilkSales, Account.LivestockSales, Account.DayLabourEarnings, Account.RentReceived, Account.BusinessDrawingsIncome, Account.InterestOnSavings, Account.LandRentReceived,
            Account.Sales, Account.ServiceIncome, Account.GainOnAssetSales, Account.DebtWrittenOff, Account.HerdGrowth, Account.MachineHire,
            Account.SeedsAndPlanting, Account.FertiliserAndSpraying, Account.AnimalFeed, Account.VetAndBreeding, Account.HiredLabour, Account.LivingCosts, Account.HealthCosts,
            Account.GiftsToVillage, Account.Rent, Account.Interest, Account.PenaltyInterest, Account.Depreciation, Account.LossOnAssetSales,
            Account.TransportAndSelling, Account.CostOfGoodsSold, Account.Power, Account.Repairs,
            Account.StartUpGrant, Account.GrantUntied, Account.GrantTied, Account.PitchRents, Account.HouseTaxIncome, Account.BusinessTaxIncome, Account.Fees, Account.GiftsFromFounder,
            Account.DeptOffice, Account.DeptHealth, Account.DeptEducation, Account.DeptRoads, Account.DeptSafety, Account.DeptUtilities, Account.DeptPolicies,
            Account.TaxOwed, Account.HouseTax, Account.BusinessTax, // spec 022 (save schema 19, after the treasury's)
            Account.Festivals, // spec 026 (save schema 22)
            Account.RegionalGrants, Account.DisasterLoss, Account.EventCosts, // spec 027 (save schema 22)
            Account.InsuranceClaims, Account.InsuranceClaimsReceived, Account.CropInsurancePremiums, Account.InsurancePremiums, Account.ContractSettlement,
            Account.TradePayable, Account.OutsideEquity, Account.OutsideDrawings, // spec 028 (save schema 23)
            Account.Marketing, Account.BadDebt, // spec 028 §3.10 (save schema 24)
            Account.NameChanges, // spec 034 (save schema 26)
            Account.Weddings, // spec 035 (save schema 28)
            Account.LandUseFees, // spec 036 (save schema 30)
            Account.TownBondReserve, Account.TownLoans, Account.TownBonds, Account.DistrictAdvance, Account.TownInterest, Account.MarketFeeIncome, // spec 040 (save schema 34)
            Account.TerminalFees, // spec 040 §3.5 (save schema 35)
            Account.TownBondsHeld, Account.InterestOnTownBonds, // spec 040 §3.7 (save schema 35)
            Account.Compliance, // spec 042 §3.4 (save schema 36)
            Account.SortedWaste, // spec 042 §3.5 (save schema 40)
            Account.ElectricityBills, Account.WaterBills, Account.BigRepairs, // specs 045, 046 (save schema 41)
            Account.SolarSales, Account.EveningLight, // spec 049 (save schema 43)
            Account.FamilyWages, // spec 049 §3.5 (save schema 44)
            Account.SharesHeld, Account.Dividends, // spec 053 §3.3 (save schema 47)
        };

        /// <summary>
        /// The save schema each account arrived in (spec 011: 1300 in schema 6; spec 012: the livestock accounts in 7; spec 014: 4200 Rent received in 9;
        /// spec 016: the business accounts in 10; spec 018: 5260 Gifts to the village in 15; spec 019: 1020 Bank deposit and 4400 Interest on savings in 16; spec 021: the treasury's accounts in 19); 0 for the rest.
        /// A late account hashes only once used, so the golden replays stay as they were, and an older save reads without it.
        /// </summary>
        internal static int SinceSchema(Account a)
        {
            switch (a)
            {
                case Account.OwedByBuyers: return 6;
                case Account.Livestock: case Account.MilkSales: case Account.LivestockSales: case Account.AnimalFeed: case Account.VetAndBreeding: return 7;
                case Account.RentReceived: return 9;
                case Account.BusinessStock: case Account.Equipment: case Account.InvestmentInBusinesses: case Account.Overdraft: case Account.OwnersCapital:
                case Account.BusinessDrawingsIncome: case Account.Sales: case Account.ServiceIncome: case Account.CostOfGoodsSold: case Account.Power: case Account.Repairs:
                    return 10;
                case Account.GiftsToVillage: return 15;
                case Account.BankDeposit: case Account.InterestOnSavings: return 16;
                case Account.LandRentReceived: return 20;
                case Account.HerdGrowth: case Account.MachineHire: return 21;
                case Account.StartUpGrant: case Account.GrantUntied: case Account.GrantTied: case Account.PitchRents: case Account.HouseTaxIncome: case Account.BusinessTaxIncome:
                case Account.Fees: case Account.GiftsFromFounder: case Account.DeptOffice: case Account.DeptHealth: case Account.DeptEducation: case Account.DeptRoads:
                case Account.DeptSafety: case Account.DeptUtilities: case Account.DeptPolicies: case Account.TaxOwed: case Account.HouseTax: case Account.BusinessTax: return 19;
                case Account.Festivals: case Account.RegionalGrants: case Account.DisasterLoss: case Account.EventCosts:
                case Account.InsuranceClaims: case Account.InsuranceClaimsReceived: case Account.CropInsurancePremiums: case Account.InsurancePremiums: case Account.ContractSettlement: return 22;
                case Account.TradePayable: case Account.OutsideEquity: case Account.OutsideDrawings: return 23;
                case Account.Marketing: case Account.BadDebt: return 24;
                case Account.NameChanges: return 26;
                case Account.Weddings: return 28;
                case Account.LandUseFees: return 30;
                case Account.TownBondReserve: case Account.TownLoans: case Account.TownBonds: case Account.DistrictAdvance: case Account.TownInterest: case Account.MarketFeeIncome: return 34;
                case Account.TerminalFees: case Account.TownBondsHeld: case Account.InterestOnTownBonds: return 35;
                case Account.Compliance: return 36;
                case Account.SortedWaste: return 40;
                case Account.ElectricityBills: case Account.WaterBills: case Account.BigRepairs: return 41;
                case Account.SolarSales: case Account.EveningLight: return 43;
                case Account.FamilyWages: return 44;
                case Account.SharesHeld: case Account.Dividends: return 47;
                default: return 0;
            }
        }

        /// <summary>The group is the id's thousands digit.</summary>
        public static AccountGroup GroupOf(Account a) { return (AccountGroup)((int)a / 1000); }

        /// <summary>The account's position in <see cref="All"/>.</summary>
        internal static int IndexOf(Account a)
        {
            int i = Array.IndexOf(All, a);
            if (i < 0) throw new ArgumentOutOfRangeException(nameof(a), "Unknown account " + (int)a + ".");
            return i;
        }
    }
}
