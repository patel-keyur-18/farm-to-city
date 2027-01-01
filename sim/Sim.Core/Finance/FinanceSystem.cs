using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Land;
using Sim.Core.Scheduling;

namespace Sim.Core.Finance
{
    /// <summary>The founder's books (spec 005): the opening balance sheet and the season close.</summary>
    internal sealed class FinanceSystem : ISimSystem
    {
        public SystemOrder Order { get { return SystemOrder.BusinessFinance; } }

        internal const string OpeningKey = "ledger.opening";

        /// <summary>
        /// The opening balance sheet (spec 005 §3.1): Dr Cash, Land and Buildings; Cr Opening equity.
        /// Runs after the land is laid out.
        /// </summary>
        public static void Initialise(Simulation sim)
        {
            GameDefs defs = sim.Config.Game;
            long land = 0;
            foreach (int p in defs.Start.InheritedParcels) land += sim.State.Land.Parcels[p].CostBasis;
            long buildings = 0;
            foreach (Building b in sim.State.Land.Buildings) buildings += b.Cost;
            // The inherited inputs at their start-time input price (ADR 0034).
            long inputs = 0;
            Market.MarketState m = sim.State.Market;
            for (int g = 0; g < defs.Market.Goods.Count; g++)
            {
                if (defs.Market.Goods[g].Kind != GoodKind.Input || m.Stock[g] == 0) continue;
                m.StockCost[g] = Market.MarketRules.Value(sim, g, m.Stock[g], Market.MarketRules.InputPrice(sim, g));
                inputs += m.StockCost[g];
            }
            long cash = defs.Start.StartingCash;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, OpeningKey, null,
                new Posting(Account.Cash, cash),
                new Posting(Account.InputsInStore, inputs),
                new Posting(Account.Land, land),
                new Posting(Account.Buildings, buildings),
                new Posting(Account.OpeningEquity, -(cash + inputs + land + buildings)));
            sim.State.Finance.SeasonOpeningCash = cash;
            sim.State.Finance.SeasonStartEntry = sim.State.Ledger.NextEntryId;
        }

        /// <summary>
        /// A schema-11 save (spec 019 AC-16): the seasons' first entries found from the entries' periods, and an empty sales record that
        /// fills from the next sale.
        /// </summary>
        internal static void MigrateSeasons(Simulation sim)
        {
            FinanceState f = sim.State.Finance;
            long now = sim.Period;
            f.SeasonStartEntry = f.LastSeasonStartEntry = sim.State.Ledger.NextEntryId;
            for (int i = sim.State.Ledger.Entries.Count - 1; i >= 0; i--)
            {
                JournalEntry e = sim.State.Ledger.Entries[i];
                if (e.Period >= now) f.SeasonStartEntry = e.Id;
                if (e.Period >= now - 1) f.LastSeasonStartEntry = e.Id;
            }
            if (f.Reports.Count == 0) f.LastSeasonStartEntry = 0;
        }

        /// <summary>
        /// Daily: prepaid costs expensed to now, in the period of the day that ended. Seasonal: the season close and
        /// settlement (spec 005 §3.4). Interest, loan payments and credit outcomes (steps 2, 4 and 8) join with F05.2.
        /// </summary>
        public void OnPass(Simulation sim, ItemClass pass)
        {
            if (pass == ItemClass.Daily) Accrual.ExpenseAll(sim, sim.AccrualPeriod);
            if (pass == ItemClass.Hourly) { CreditSystem.Hourly(sim); SavingsRules.Hourly(sim); ShareRules.Hourly(sim); }
            if (pass != ItemClass.Seasonal) return;
            Town.TreasuryRules.BeginClose(sim); // spec 021 §3.3: pitch rents paid below are for the new season

            Ledger ledger = sim.State.Ledger;
            long closing = sim.Period - 1;

            // Close the season (accruals; no cash moves).
            Depreciate(sim, closing);
            Sim.Core.Equipment.EquipmentRules.Depreciate(sim, closing); // bought machines (spec 013 §3.2)
            if (sim.State.Credit != null) CreditSystem.AccrueAll(sim, closing); // step 2: interest to the boundary, in the closing season
            SavingsRules.AddInterest(sim, closing); // spec 019 §3.5: the deposit's interest, before the statements, so it compounds
            Town.YourBondRules.AtClose(sim, closing); // spec 040 §3.7: the coupon on your lots, and a bond that matured, before the statements
            ShareRules.AtClose(sim, closing); // spec 053 §3.1, §3.2: dividends, then a company's trouble and its end
            SeasonReport report = Reporting.Build(sim, closing);
            CloseToRetainedEarnings(ledger, sim.State.Clock.SimTime, closing);
            string failure = ledger.Reconcile();
            if (failure != null)
            {
                if (sim.Config.Options.StrictChecks) throw new System.InvalidOperationException("Ledger reconciliation failed: " + failure);
                sim.Emit(new LedgerReconciliationFailed(sim.State.Clock.SimTime, failure));
            }
            sim.State.Finance.Reports.Add(report);
            sim.State.Finance.SeasonOpeningCash = ledger.Cash;
            sim.State.Finance.LastSeasonStartEntry = sim.State.Finance.SeasonStartEntry; // spec 019 §3.9: your season starts here
            sim.State.Finance.SeasonStartEntry = ledger.NextEntryId;
            sim.State.Finance.Sales.Roll();
            Town.RoadRules.RollSeason(sim);
            History.StoriesRules.Leaving(sim); // spec 029 §3.6: a hand who gave notice goes, before the village's newcomers roll and before the new season's wages
            Business.BusinessRules.CloseBooks(sim, closing); // spec 016 §3.11: each business's books close too, before the loans are paid
            History.StoriesRules.AtClose(sim); // and this season's one story step

            // Settle and pay upfront (these entries belong to the new season).
            SavingsRules.Cover(sim, closing); // ADR 0101 §2: with the player's yes, what the charges need beyond cash comes from the deposit
            People.PeopleSeen seen = People.PeopleSeen.Before(sim); // ADR 0101 §4: Your people, seen before the contracts are settled
            SettlementStats loans = sim.State.Credit == null ? null : CreditSystem.Settle(sim); // step 4: loan payments come first
            Farm.FounderSystem.SettleLiving(sim); // step 5
            if (sim.State.People != null) People.PeopleSystem.SettleContracts(sim); // step 6: hands' wages, then skill growth
            People.HouseholdRules.Close(sim); // spec 014 §3.12: households' health and the new season's budgets, on the wages just paid
            Business.BusinessRules.PayUpfront(sim, closing); // spec 016 §3.11: each business's new season's wage, after its loan payment
            Market.GodownRules.Close(sim);
            Market.ColdStoreRules.Close(sim); // US-242: cold-store space for the season, upfront // spec 013 §3.4, ADR 0087: your godown let or not, then the warehouse's rent upfront
            Land.IrrigationRules.Close(sim); // spec 013 §3.5: power, the canal's fee and drip's upkeep for the new season
            People.SchoolRules.Close(sim); // spec 018 §3.1: the school's upkeep for the new season, a gift to the village
            Town.SecondarySchoolRules.Close(sim); // spec 036 §3.6: the secondary pupils' year
            Town.ScholarshipRules.Close(sim); // spec 043 §3.7: after the wages (who is in post) and the school (who graduated)
            Town.CollegeRules.Close(sim); // spec 049 §3.9: after the secondary school's finishers, the college's, then those who start
            Town.TaxRules.BillFounder(sim); // spec 022 §3.1: your house tax, the office's share, what's unpaid carried
            Town.TaxRules.BillBuilders(sim); // ADR 0388: the builders' house tax, straight to the treasury
            Town.CohortRules.PayTax(sim); // spec 023 §3.5: the old village's house tax, from its leisure and savings
            Town.TaxRules.BillShops(sim); // spec 022 §3.2: the village's shops on a reference profit
            Sim.Core.Equipment.EquipmentRules.Close(sim); // spec 013 §3.5: leases, maintenance and diesel for the new season
            Town.ContractRules.Close(sim); // spec 027 §3.7: a delivery season's shortfall, last season's harvest, the new offers (before insurance: a premium that cash cannot pay ends the policy)
            Town.InsuranceRules.Close(sim); // spec 027 §3.6: the property premium for the new season, or the policy ends
            report.People = seen.After(sim).AsReadOnly();
            report.ReputationBefore = seen.ReputationBefore;
            report.ReputationAfter = sim.State.People == null ? 0 : sim.State.People.Reputation;
            if (loans != null) report.Credit = CreditSystem.Outcomes(sim, loans); // step 8: the score, defaults and the final notice

            sim.Emit(new SeasonClosed(sim.State.Clock.SimTime, closing, report));
            MilestoneRules.Check(sim, closing); // spec 019 §3.6: after the books and the settlement
            Progress.EraRules.OnSeasonClosed(sim, report.FarmProfit, closing); // after the books (spec 009 §3.6)
            ledger.DropEntriesBefore(closing - sim.Config.Game.Ledger.RetainSeasons + 1);
        }

        /// <summary>Straight-line depreciation (spec 005 §3.3): cost ÷ life a season, the remainder in the last season.</summary>
        private static void Depreciate(Simulation sim, long closing)
        {
            foreach (Building b in sim.State.Land.Buildings)
            {
                BuildingDef d = sim.Config.Game.Buildings[b.Def];
                bool home = Farm.HomeRules.IsHome(sim, b);
                int life = home ? Farm.HomeRules.UsefulLife(sim, d) : d.UsefulLifeSeasons;
                if (b.SeasonsDepreciated >= life) continue;
                long amount = b.SeasonsDepreciated + 1 == life ? b.Cost - b.Depreciated
                    : home && Farm.HomeRules.OnRemainder(sim) ? (b.Cost - b.Depreciated) / (life - b.SeasonsDepreciated) // an upgraded home: what is left over the step's life (spec 034 §3.3)
                    : b.Cost / life;
                b.SeasonsDepreciated++;
                if (amount == 0) continue;
                b.Depreciated += amount;
                sim.State.Ledger.Post(sim.State.Clock.SimTime, closing, "ledger.depreciation", "building:" + b.Id,
                    new Posting(Account.Depreciation, amount), new Posting(Account.AccumulatedDepreciation, -amount));
            }
        }

        /// <summary>Moves every income and expense balance to Retained earnings (one entry in the closing season).</summary>
        internal static void CloseToRetainedEarnings(Ledger ledger, long now, long closing)
        {
            var postings = new System.Collections.Generic.List<Posting>();
            long retained = 0;
            foreach (Account a in Accounts.All)
            {
                AccountGroup g = Accounts.GroupOf(a);
                long b = ledger.Balance(a);
                if ((g != AccountGroup.Income && g != AccountGroup.Expenses) || b == 0) continue;
                postings.Add(new Posting(a, -b));
                retained += b;
            }
            if (postings.Count == 0) return;
            postings.Add(new Posting(Account.RetainedEarnings, retained));
            ledger.Post(now, closing, "ledger.closeSeason", null, postings.ToArray());
        }
    }
}
