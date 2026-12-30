using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Business;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>One line of *Your season*: its words, its coins (as the block counts them) and what its *Why?* lists.</summary>
    public sealed class SeasonLineVm
    {
        /// <summary>What it is, for tests and the play log: a good's id, <c>hand:3</c>, an account's name, <c>paidAhead</c>…</summary>
        public string Key { get; internal set; }
        public string Label { get; internal set; }
        public string Icon { get; internal set; }

        /// <summary>Earned and spent as positive coins; a *why your cash moved* line signed as it moves cash; a due line positive.</summary>
        public long Amount { get; internal set; }

        public List<WhyRowVm> Why { get; } = new List<WhyRowVm>();
        public string WhyText { get; internal set; }
        public string WhyTitle { get; internal set; }

        /// <summary>A line's own cover note (a business's charges: its cash covers them, or it is short), and whether it warns.</summary>
        public string Note { get; internal set; }
        public bool Warn { get; internal set; }
    }

    /// <summary>
    /// A season earned and spent (spec 019 §3.9, ADR 0083 §7–12): earned and spent as the books count them, profit, why the cash moved
    /// differently, and (this season only) what the close will take.
    /// </summary>
    public sealed class SeasonVm
    {
        public bool Last { get; internal set; }
        public long Period { get; internal set; }
        public List<SeasonLineVm> Earned { get; } = new List<SeasonLineVm>();
        public List<SeasonLineVm> Spent { get; } = new List<SeasonLineVm>();
        public List<SeasonLineVm> Moved { get; } = new List<SeasonLineVm>();
        public List<SeasonLineVm> Due { get; } = new List<SeasonLineVm>();

        /// <summary>Each business's own charges at the close, beside your total, never in it (ADR 0101 §1).</summary>
        public List<SeasonLineVm> Own { get; } = new List<SeasonLineVm>();
        public long EarnedTotal { get; internal set; }
        public long SpentTotal { get; internal set; }
        public long Profit { get { return EarnedTotal - SpentTotal; } }

        /// <summary>The farm's own profit inside it (the Hamlet gate's, spec 009 §3.6).</summary>
        public long FarmProfit { get; internal set; }

        public long CashStart { get; internal set; }
        public long CashEnd { get; internal set; }
        public long DueTotal { get; internal set; }

        /// <summary>How much cash now falls short of what's due (0 when it covers it), and the first thing that would go unpaid.</summary>
        public long Short { get; internal set; }
        public string ShortWho { get; internal set; }
    }

    /// <summary>Builds *Your season* from the ledger's entries of the season and the sales record (spec 019 §3.9).</summary>
    public static class SeasonBook
    {
        private static readonly Account[] FarmAccounts =
        {
            Account.CropSales, Account.FruitSales, Account.MilkSales, Account.LivestockSales, Account.SeedsAndPlanting, Account.FertiliserAndSpraying,
            Account.AnimalFeed, Account.VetAndBreeding, Account.HiredLabour, Account.Rent, Account.Depreciation, Account.TransportAndSelling,
            Account.Power, Account.Repairs, Account.MachineHire, Account.InsuranceClaims, Account.CropInsurancePremiums, Account.ContractSettlement,
        };

        // The *why your cash moved* lines, in the order shown.
        internal static readonly string[] MovedOrder =
        {
            "paidAhead", "wear", "herdGrowth", "owed", "interestOwed", "interestPaid", "repaid", "borrowed", "boughtBuildings", "boughtLivestock", "boughtTrees",
            "boughtLand", "boughtEquipment", "boughtInvestmentInBusinesses", "savedIn", "savedOut", "sold", "fromBusiness", "other",
        };

        /// <summary>True once a season has closed: *Last season* can show.</summary>
        public static bool HasLast(Simulation sim) { return sim.State.Finance.Reports.Count > 0 && sim.State.Finance.LastSeasonStartEntry > 0; }

        public static SeasonVm Build(ViewContext ctx, bool last)
        {
            Simulation sim = ctx.Sim;
            FinanceState f = sim.State.Finance;
            last = last && HasLast(sim);
            SeasonReport report = last ? f.Reports[f.Reports.Count - 1] : null;
            long from = last ? f.LastSeasonStartEntry : f.SeasonStartEntry, to = last ? f.SeasonStartEntry : long.MaxValue;
            var vm = new SeasonVm
            {
                Last = last, Period = last ? report.Period : sim.Period,
                CashStart = last ? report.CashFlow.Opening : f.SeasonOpeningCash, CashEnd = last ? report.CashFlow.Closing : sim.State.Ledger.Cash,
            };

            // The season's entries: income and costs by account (a hand's wage by its reference), and the rest of each cash move.
            var income = new long[Accounts.All.Length];
            var wages = new SortedDictionary<long, long>();
            long labourers = 0, operators = 0, homeCrops = 0;
            var moved = new Dictionary<string, long>();
            foreach (JournalEntry e in sim.State.Ledger.Entries)
            {
                if (e.Id < from || e.Id >= to || e.DescriptionKey == "ledger.closeSeason" || e.DescriptionKey == "ledger.opening") continue;
                // An entry moving neither cash nor profit (the cattle acre inherited by migration: land against opening equity) can't
                // explain a gap between them; its lines would only cancel out.
                if (!MovesCashOrProfit(e)) continue;
                foreach (Posting p in e.Postings)
                {
                    AccountGroup g = Accounts.GroupOf(p.Account);
                    if (g == AccountGroup.Income || g == AccountGroup.Expenses)
                    {
                        income[System.Array.IndexOf(Accounts.All, p.Account)] -= p.Amount;
                        if (e.DescriptionKey == "ledger.homeUse" && (p.Account == Account.CropSales || p.Account == Account.FruitSales)) homeCrops -= p.Amount; // the milk drunk at home is in Milk
                        if (p.Account != Account.HiredLabour) continue;
                        if (e.Reference != null && e.Reference.StartsWith("hand:", System.StringComparison.Ordinal))
                        {
                            long id = long.Parse(e.Reference.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
                            wages[id] = (wages.TryGetValue(id, out long w) ? w : 0) + p.Amount;
                        }
                        else if (e.Reference != null && e.Reference.StartsWith("worker:", System.StringComparison.Ordinal)) operators += p.Amount; // ploughmen and drivers (spec 044 §3.2)
                        else labourers += p.Amount;
                    }
                    else if (p.Account != Account.Cash)
                        Add(moved, p.Account == Account.Livestock && System.Linq.Enumerable.Any(e.Postings, q => q.Account == Account.HerdGrowth) ? "herdGrowth" : MovedKey(p), -p.Amount); // a heifer's rise in worth: not a purchase (ADR 0135)
                }
            }
            long Of(Account a) { return income[System.Array.IndexOf(Accounts.All, a)]; }

            Earned(ctx, vm, last ? f.Sales.Last : f.Sales.This, Of, homeCrops,
                last ? report.GardenHomeUse : sim.State.Farm.Founder.GardenHomeUseSeason);
            Spent(ctx, vm, Of, wages, labourers, operators);
            foreach (Account a in FarmAccounts) vm.FarmProfit += Of(a);
            foreach (string key in MovedOrder)
                if (moved.TryGetValue(key, out long v) && v != 0) vm.Moved.Add(MovedLine(ctx, key, v));
            if (!last) Due(ctx, vm);
            return vm;
        }

        private static bool MovesCashOrProfit(JournalEntry e)
        {
            foreach (Posting p in e.Postings)
            {
                AccountGroup g = Accounts.GroupOf(p.Account);
                if (p.Account == Account.Cash || g == AccountGroup.Income || g == AccountGroup.Expenses) return true;
            }
            return false;
        }

        private static void Add(Dictionary<string, long> d, string key, long v) { d[key] = (d.TryGetValue(key, out long x) ? x : 0) + v; }

        /// <summary>Which *why your cash moved* line a balance-sheet posting belongs to (ADR 0083 §8, §12).</summary>
        private static string MovedKey(Posting p)
        {
            switch (p.Account)
            {
                case Account.PrepaidLivingCosts: case Account.PrepaidWages: case Account.PrepaidRent: case Account.InputsInStore: return "paidAhead";
                case Account.AccumulatedDepreciation: return p.Amount < 0 ? "wear" : "sold"; // a debit here is a sold building's wear coming off
                case Account.OwedByBuyers: return "owed";
                case Account.InterestPayable: return p.Amount < 0 ? "interestOwed" : "interestPaid";
                case Account.MoneylenderLoans: case Account.BankLoans: case Account.Overdraft: return p.Amount > 0 ? "repaid" : "borrowed";
                case Account.Buildings: case Account.Livestock: case Account.Trees: case Account.Land: case Account.Equipment:
                    return p.Amount > 0 ? "bought" + p.Account : "sold";
                case Account.InvestmentInBusinesses: return p.Amount > 0 ? "bought" + p.Account : "fromBusiness";
                case Account.TownBondsHeld: return p.Amount > 0 ? "boughtTownBondsHeld" : "soldTownBondsHeld"; // lots of the town's bonds (spec 040 §3.7)
                case Account.SharesHeld: return p.Amount > 0 ? "boughtSharesHeld" : "soldSharesHeld"; // shares in companies (spec 053 §3.3)
                case Account.BankDeposit: return p.Amount > 0 ? "savedIn" : "savedOut"; // put in (and the interest added to it) or taken out, or paid at the close (spec 019 §3.5)
                default: return "other";
            }
        }

        private static void Earned(ViewContext ctx, SeasonVm vm, List<Sale> sales, System.Func<Account, long> of, long homeUse, long garden)
        {
            var s = ctx.Strings;
            // Each good by name, biggest first, with where it sold in its Why?; orders on their own line (ADR 0083 §9).
            var goods = new List<string>();
            var byGood = new Dictionary<string, SeasonLineVm>();
            SeasonLineVm orders = null;
            long recorded = 0;
            foreach (Sale x in sales)
            {
                recorded += x.Amount;
                if (x.To == SoldTo.Orders)
                {
                    orders = orders ?? new SeasonLineVm { Key = "orders", Label = s.Get("season.orders"), Icon = "basket", WhyText = s.Get("season.orders.why") };
                    orders.Amount += x.Amount;
                    orders.Why.Add(new WhyRowVm(GoodName(ctx, x.Good), ctx.Fmt.Coins(x.Amount)));
                    continue;
                }
                if (!byGood.TryGetValue(x.Good, out SeasonLineVm line))
                {
                    line = new SeasonLineVm { Key = x.Good, Label = GoodName(ctx, x.Good), Icon = x.Good, WhyText = s.Get("season.good.why") };
                    byGood[x.Good] = line;
                    goods.Add(x.Good);
                }
                line.Amount += x.Amount;
                line.Why.Add(new WhyRowVm(s.Get("season.soldTo." + x.To), ctx.Fmt.Coins(x.Amount)));
                if (x.To == SoldTo.Mandi) line.WhyText = s.Get("season.good.why") + " " + s.Get("season.good.mandi");
            }
            goods.Sort((a, b) => { int c = byGood[b].Amount.CompareTo(byGood[a].Amount); return c != 0 ? c : string.CompareOrdinal(a, b); });
            foreach (string g in goods) vm.Earned.Add(byGood[g]);
            if (orders != null) vm.Earned.Add(orders);
            if (homeUse != 0)
                vm.Earned.Add(new SeasonLineVm
                {
                    Key = "homeUse", Label = s.Get("season.homeUse"), Icon = "basket", Amount = homeUse,
                    WhyText = s.Get("report.homeUse.why", "homeUse", ctx.Fmt.Coins(homeUse), "garden", ctx.Fmt.Coins(garden)),
                });
            // Sales the record doesn't name (a map migration's crops): kept, so the block still adds up to the books.
            long rest = of(Account.CropSales) + of(Account.FruitSales) - recorded - homeUse;
            if (rest != 0) vm.Earned.Add(AccountLine(ctx, "otherSales", s.Get("season.otherSales"), rest, null));
            foreach (Account a in Accounts.All)
            {
                if (Accounts.GroupOf(a) != AccountGroup.Income || a == Account.CropSales || a == Account.FruitSales || of(a) == 0) continue;
                vm.Earned.Add(AccountLine(ctx, a.ToString(), s.Get("season.account." + a), of(a), Icon(a)));
            }
            foreach (SeasonLineVm l in vm.Earned) vm.EarnedTotal += l.Amount;
        }

        private static void Spent(ViewContext ctx, SeasonVm vm, System.Func<Account, long> of, SortedDictionary<long, long> wages, long labourers, long operators)
        {
            var s = ctx.Strings;
            foreach (Account a in Accounts.All)
            {
                if (Accounts.GroupOf(a) != AccountGroup.Expenses || of(a) == 0) continue;
                if (a != Account.HiredLabour) { vm.Spent.Add(AccountLine(ctx, a.ToString(), s.Get("season.account." + a), -of(a), Icon(a))); continue; }
                // Each hand's wage by name (spec 019 §3.9), then the labourers together.
                foreach (KeyValuePair<long, long> w in wages)
                {
                    if (w.Value == 0) continue;
                    vm.Spent.Add(new SeasonLineVm
                    {
                        Key = "hand:" + w.Key, Label = s.Get("season.wage", "name", HandName(ctx, w.Key)), Icon = "person_hand_m", Amount = w.Value,
                        WhyText = s.Get("season.wage.why"),
                    });
                }
                if (operators != 0) vm.Spent.Add(AccountLine(ctx, "operators", s.Get("season.operators"), operators, "person_hand_m"));
                if (labourers != 0) vm.Spent.Add(AccountLine(ctx, "labourers", s.Get("season.labourers"), labourers, "person_labourer_m"));
            }
            foreach (SeasonLineVm l in vm.Spent) vm.SpentTotal += l.Amount;
        }

        private static SeasonLineVm AccountLine(ViewContext ctx, string key, string label, long amount, string icon)
        {
            return new SeasonLineVm { Key = key, Label = label, Icon = icon, Amount = amount, WhyText = ctx.Strings.Get("season." + key + ".why") };
        }

        private static string Icon(Account a)
        {
            switch (a)
            {
                case Account.MilkSales: return "milk";
                case Account.MachineHire: return "tractor";
                case Account.InsuranceClaims: case Account.InsuranceClaimsReceived: case Account.CropInsurancePremiums: case Account.InsurancePremiums: return "shield";
                case Account.ContractSettlement: return "scroll";
                case Account.LivestockSales: case Account.AnimalFeed: case Account.VetAndBreeding: return "animal_buffalo";
                case Account.RentReceived: return "family_house";
                case Account.LandRentReceived: return "land";
                case Account.BusinessDrawingsIncome: return "business";
                case Account.InterestOnSavings: return "savings";
                case Account.InterestOnTownBonds: return "scroll";
                case Account.Dividends: return ShareSheets.Icon;
                case Account.DayLabourEarnings: case Account.FamilyWages: case Account.LivingCosts: case Account.HealthCosts: case Account.NameChanges: case Account.Weddings: return "person_founder";
                case Account.SeedsAndPlanting: return "field";
                case Account.FertiliserAndSpraying: return "compost";
                case Account.TransportAndSelling: return "cart";
                case Account.Interest: case Account.PenaltyInterest: return "coin";
                default: return null;
            }
        }

        private static SeasonLineVm MovedLine(ViewContext ctx, string key, long amount)
        {
            var s = ctx.Strings;
            string icon = key == "boughtBuildings" ? "family_house" : key == "boughtLivestock" ? "animal_buffalo" : key == "boughtTrees" ? "tree"
                : key == "boughtLand" ? "land" : key == "boughtInvestmentInBusinesses" || key == "fromBusiness" ? "business" : key == "savedIn" || key == "savedOut" ? "savings" : key == "boughtSharesHeld" || key == "soldSharesHeld" ? ShareSheets.Icon : "coin";
            return new SeasonLineVm { Key = key, Label = s.Get("season.moved." + key), Icon = icon, Amount = amount, WhyText = s.Get("season.moved." + key + ".why") };
        }

        /// <summary>
        /// What the next close takes if nothing changes (spec 019 §3.9, ADR 0083 §10), in the close's order: loan payments, the family's
        /// living, then each hand's renewal (less the house, and less an advance he repays). All at today's prices.
        /// </summary>
        private static void Due(ViewContext ctx, SeasonVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long cash = sim.State.Ledger.Cash, left = cash;
            void Owe(SeasonLineVm line, string who)
            {
                vm.Due.Add(line);
                vm.DueTotal += line.Amount;
                if (vm.ShortWho == null && line.Amount > left) vm.ShortWho = who;
                left -= System.Math.Min(left, line.Amount);
            }
            foreach (CloseDue due in CloseDues.Next(sim)) // everything the close takes from your cash, in its order (ADR 0101 §1)
            {
                switch (due.Kind)
                {
                    case DueKind.Loan:
                    {
                        Loan loan = sim.State.Credit.Find(due.Id);
                        string lender = s.Get(sim.Config.Game.Credit.Lenders[loan.Lender].NameKey);
                        // A bullet loan pays interest only until its last close: then the row says so, not "and principal".
                        var line = new SeasonLineVm
                        {
                            Key = due.Key, Label = s.Get(due.Principal > 0 ? "season.due.loan" : "season.due.loanInterest", "lender", lender), Icon = "coin", Amount = due.Amount,
                            WhyText = s.Get("season.due.loan.why"),
                        };
                        line.Why.Add(new WhyRowVm(s.Get("season.due.interest"), ctx.Fmt.Coins(due.Interest)));
                        if (due.Principal > 0) line.Why.Add(new WhyRowVm(s.Get("season.due.principal"), ctx.Fmt.Coins(due.Principal)));
                        Owe(line, s.Get("season.short.loan", "lender", lender));
                        break;
                    }
                    case DueKind.Living:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.living"), Icon = "person_founder", Amount = due.Amount, WhyText = s.Get("season.due.living.why") },
                            s.Get("season.short.living"));
                        break;
                    case DueKind.Hand:
                    {
                        string name = PeopleWords.Name(ctx, sim.State.People.Hand(due.Id).Name);
                        var line = new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.renewal", "name", name), Icon = "person_hand_m", Amount = due.Amount, WhyText = s.Get("season.due.renewal.why") };
                        line.Why.Add(new WhyRowVm(s.Get("season.due.wage"), ctx.Fmt.Coins(due.Wage)));
                        if (due.Housing > 0) line.Why.Add(new WhyRowVm(s.Get("season.due.house"), "−" + ctx.Fmt.Coins(due.Housing)));
                        if (due.Advance > 0) line.Why.Add(new WhyRowVm(s.Get("season.due.advance"), "−" + ctx.Fmt.Coins(System.Math.Min(due.Wage, due.Advance))));
                        Owe(line, s.Get("season.short.renewal", "name", name));
                        break;
                    }
                    case DueKind.Operator:
                    {
                        Worker w = sim.State.People.Workers.Find(x => x.Id == due.Id);
                        string name = TownWords.Name(ctx, w.CitizenId, w.Name);
                        var line = new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.operator." + due.What, "name", name), Icon = "person_hand_m", Amount = due.Amount, WhyText = s.Get("season.due.operator.why") };
                        line.Why.Add(new WhyRowVm(s.Get("season.due.wage"), ctx.Fmt.Coins(w.Wage)));
                        Owe(line, s.Get("season.short.renewal", "name", name));
                        break;
                    }
                    case DueKind.Warehouse:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.warehouse"), Icon = "sack", Amount = due.Amount, WhyText = s.Get("season.due.warehouse.why") }, s.Get("season.short.warehouse"));
                        break;
                    case DueKind.ColdStore:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.coldStore"), Icon = "cold_store", Amount = due.Amount, WhyText = s.Get("season.due.coldStore.why") }, s.Get("season.short.coldStore"));
                        break;
                    case DueKind.Water:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.water." + due.What), Icon = "coin", Amount = due.Amount, WhyText = s.Get("season.due.water.why") },
                            s.Get("season.short.water." + due.What));
                        break;
                    case DueKind.School:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.school"), Icon = "coin", Amount = due.Amount, WhyText = s.Get("season.due.school.why") }, s.Get("season.short.school"));
                        break;
                    case DueKind.HouseTax:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Plural("season.due.houseTax", due.Id), Icon = "coin", Amount = due.Amount, WhyText = s.Get("season.due.houseTax.why") },
                            s.Get("season.short.houseTax"));
                        break;
                    case DueKind.Contract:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.contract"), Icon = "scroll", Amount = due.Amount, WhyText = s.Get("season.due.contract.why") }, s.Get("season.short.contract"));
                        break;
                    case DueKind.GeneralManager:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.generalManager"), Icon = "scroll", Amount = due.Amount, WhyText = s.Get("season.due.generalManager.why") }, s.Get("season.short.generalManager"));
                        break;
                    case DueKind.Scholarship:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.scholarship", "name", TownWords.Name(ctx, ctx.Sim.State.Citizens.Citizen(due.Id))), Icon = "school", Amount = due.Amount, WhyText = s.Get("season.due.scholarship.why") }, s.Get("season.short.scholarship"));
                        break;
                    case DueKind.College:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.college"), Icon = "village_college", Amount = due.Amount, WhyText = s.Get("season.due.college.why") }, s.Get("season.short.college"));
                        break;
                    case DueKind.Insurance:
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.insurance"), Icon = "shield", Amount = due.Amount, WhyText = s.Get("season.due.insurance.why") }, s.Get("season.short.insurance"));
                        break;
                    case DueKind.Machine:
                    {
                        string part = due.Key.Substring(due.Key.LastIndexOf(':') + 1), machine = s.Get("machine." + due.What);
                        Owe(new SeasonLineVm { Key = due.Key, Label = s.Get("season.due.machine." + part, "machine", machine), Icon = "tractor", Amount = due.Amount, WhyText = s.Get("season.due.machine." + part + ".why", "machine", machine) },
                            s.Get("season.short.machine." + part, "machine", machine));
                        break;
                    }
                }
            }
            vm.Short = System.Math.Max(0, vm.DueTotal - cash);
            foreach (BusinessDue due in CloseDues.Businesses(sim)) // a business pays these from its own cash and overdraft (spec 016 §3.10)
            {
                Business b = sim.State.Businesses.Find(due.BusinessId);
                BusinessTypeDef type = sim.Config.Game.Businesses.Types[b.Type];
                var line = new SeasonLineVm { Key = "business:" + b.Id, Label = s.Get("season.own.business", "name", BusinessWords.Name(ctx, type)), Icon = type.Id, Amount = due.Total, WhyText = s.Get("season.own.why") };
                if (due.Loan > 0) line.Why.Add(new WhyRowVm(s.Get("season.own.loan"), ctx.Fmt.Coins(due.Loan)));
                if (due.Wage > 0) line.Why.Add(new WhyRowVm(s.Get("season.own.wage"), ctx.Fmt.Coins(due.Wage)));
                if (due.Rent > 0) line.Why.Add(new WhyRowVm(s.Get("season.own.rent"), ctx.Fmt.Coins(due.Rent)));
                if (due.Insurance > 0) line.Why.Add(new WhyRowVm(s.Get("season.own.insurance"), ctx.Fmt.Coins(due.Insurance)));
                if (due.Light > 0) line.Why.Add(new WhyRowVm(s.Get("season.own.light"), ctx.Fmt.Coins(due.Light)));
                if (due.Compliance > 0) line.Why.Add(new WhyRowVm(s.Get("season.own.compliance"), ctx.Fmt.Coins(due.Compliance)));
                line.Why.Add(new WhyRowVm(s.Get("season.own.canSpend"), ctx.Fmt.Coins(due.CanSpend)));
                line.Warn = !due.Covered;
                line.Note = due.Covered ? s.Get("season.own.covered") : s.Get("season.own.short", "amount", ctx.Fmt.Coins(due.Short));
                vm.Own.Add(line);
            }
        }

        public static string GoodName(ViewContext ctx, string good)
        {
            int g = ctx.Sim.Config.Game.Market.IndexOf(good);
            return g >= 0 ? ctx.Strings.Get(ctx.Sim.Config.Game.Market.Goods[g].NameKey) : ctx.Strings.Get("season.good." + good);
        }

        private static string HandName(ViewContext ctx, long handId)
        {
            Hand h = ctx.Sim.State.People?.Hand(handId);
            if (h != null) return PeopleWords.Name(ctx, h.Name);
            Citizen c = ctx.Sim.State.Citizens?.Citizens.Find(x => x.HandId == handId); // a former hand too
            return c != null ? PeopleWords.Name(ctx, c.Name) : ctx.Strings.Get("away.formerHand");
        }
    }
}
