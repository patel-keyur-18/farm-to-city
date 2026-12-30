using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;

namespace Sim.Core.Finance
{
    /// <summary>
    /// One line of the season report (spec 005 §3.4, ADR 0032): a plain-language label and a Why? explanation
    /// (string-table keys, text in spec 008), the amount as it adds to the net result, and the accounts behind it.
    /// </summary>
    public sealed class ReportLine
    {
        public string Key { get; }
        public string LabelKey { get { return "report." + Key; } }
        public string WhyKey { get { return "report." + Key + ".why"; } }

        /// <summary>Signed contribution: income positive, costs negative; the profit lines are their sums.</summary>
        public long Amount { get; }
        public IReadOnlyList<Account> Accounts { get; }

        internal ReportLine(string key, long amount, Account[] accounts)
        {
            Key = key;
            Amount = amount;
            Accounts = System.Array.AsReadOnly(accounts);
        }
    }

    /// <summary>Opening cash + inflows − outflows = closing cash (spec 005 §3.4 step 3).</summary>
    public sealed class CashFlowSummary
    {
        public long Opening { get; internal set; }
        public long Inflows { get; internal set; }
        public long Outflows { get; internal set; }
        public long Closing { get; internal set; }

        /// <summary>Cash paid this season into prepaid accounts: cash out, but not (yet) expense.</summary>
        public long PaidUpfront { get; internal set; }
    }

    /// <summary>Net worth and its terms (spec 005 §3.5). Liabilities are positive amounts that are subtracted.</summary>
    public sealed class NetWorthSnapshot
    {
        public long Cash { get; internal set; }
        public long Prepaid { get; internal set; }
        public long LandAtMarket { get; internal set; }
        public long BuildingsAtBook { get; internal set; }
        public long TreesAtBook { get; internal set; }
        public long StoredGoods { get; internal set; }
        public long LoanPrincipal { get; internal set; }
        public long InterestPayable { get; internal set; }

        /// <summary>What the supermarket owes for deliveries, paid at 6:00 (account 1300, spec 011 §3.3).</summary>
        public long OwedByBuyers { get; internal set; }

        /// <summary>Animals at cost (account 1750, spec 012 §3.12): they don't age or depreciate in Phase 2.</summary>
        public long LivestockAtBook { get; internal set; }

        /// <summary>Each business at its equity, never below 0 (spec 016 §3.2), in place of account 1800 at cost.</summary>
        public long Businesses { get; internal set; }

        /// <summary>Bought machines at book value (spec 013 §3.2; save schema 14).</summary>
        public long EquipmentAtBook { get; internal set; }

        /// <summary>The savings deposit (account 1020, spec 019 §3.5; save schema 16): never collateral, never seized.</summary>
        public long Deposit { get; internal set; }

        /// <summary>Your lots of the town's bonds at face value (account 1030, spec 040 §3.7; save schema 35): never collateral, never seized.</summary>
        public long TownBonds { get; internal set; }

        /// <summary>Your shares at the day's price (spec 053 §3.3; save schema 47): never collateral.</summary>
        public long Shares { get; internal set; }

        /// <summary>House tax you owe the town, carried from a close you couldn't pay (account 2400, spec 022 §3.1; save schema 20).</summary>
        public long TaxOwed { get; internal set; }

        /// <summary>Assets − liabilities on the ledger; the difference from Total is land and stored goods at market value.</summary>
        public long BookEquity { get; internal set; }

        public long Total
        {
            get { return Cash + Prepaid + OwedByBuyers + LandAtMarket + BuildingsAtBook + TreesAtBook + LivestockAtBook + EquipmentAtBook + Deposit + TownBonds + Shares + Businesses + StoredGoods - LoanPrincipal - InterestPayable - TaxOwed; }
        }
    }

    /// <summary>The season's credit outcome (spec 005 §3.4 step 8): the score and what the loans paid.</summary>
    public sealed class CreditSummary
    {
        public int Score { get; internal set; }
        public int ScoreChange { get; internal set; }
        public long PrincipalOutstanding { get; internal set; }
        public long InterestPaid { get; internal set; }
        public long PrincipalPaid { get; internal set; }

        /// <summary>The part of payments due at this close that could not be paid.</summary>
        public long Missed { get; internal set; }
    }

    /// <summary>A closed season's P&amp;L, cash flow and net worth (spec 005 §3.4). Immutable.</summary>
    public sealed class SeasonReport
    {
        public long Period { get; internal set; }

        /// <summary>The P&amp;L by account, income and expense accounts with a balance, in account order (signed like <see cref="ReportLine.Amount"/>).</summary>
        public IReadOnlyList<KeyValuePair<Account, long>> ByAccount { get; internal set; }

        /// <summary>farmIncome, farmCosts, farmProfit, otherIncome, household, finance, other, netResult.</summary>
        public IReadOnlyList<ReportLine> Lines { get; internal set; }

        public CashFlowSummary CashFlow { get; internal set; }

        /// <summary>
        /// The cash flow by group, row by row (ADR 0101 §3), adding to <c>Closing − Opening</c> to the coin. Empty on a season kept before schema 16
        /// (<see cref="CashKept"/> false): its cash summary is all that was recorded.
        /// </summary>
        public IReadOnlyList<CashRow> CashRows { get; internal set; } = new CashRow[0];
        public bool CashKept { get; internal set; }

        /// <summary>The ledger entries of the season, by id (the first, and one past the last): what the rows' <em>Why?</em> lists.</summary>
        public long FirstEntry { get; internal set; }
        public long EndEntry { get; internal set; }

        /// <summary><em>Your people</em> (ADR 0101 §4): everyone on your farm and in your businesses at this close, with employer reputation before and after.</summary>
        public IReadOnlyList<PeopleRow> People { get; internal set; } = new PeopleRow[0];
        public int ReputationBefore { get; internal set; }
        public int ReputationAfter { get; internal set; }
        public NetWorthSnapshot NetWorth { get; internal set; }

        /// <summary>Home-grown food the household ate this season, and the garden's part (the household line's Why?, ADR 0032).</summary>
        public long HomeUse { get; internal set; }
        public long GardenHomeUse { get; internal set; }

        /// <summary>Null when the game has no credit content.</summary>
        public CreditSummary Credit { get; internal set; }

        public ReportLine Line(string key)
        {
            foreach (ReportLine l in Lines)
                if (l.Key == key) return l;
            return null;
        }

        public long FarmProfit { get { return Line("farmProfit").Amount; } }
        public long NetResult { get { return Line("netResult").Amount; } }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Period);
            h.WriteInt(ByAccount.Count);
            foreach (KeyValuePair<Account, long> kv in ByAccount)
            {
                h.WriteInt((int)kv.Key);
                h.WriteLong(kv.Value);
            }
            h.WriteLong(CashFlow.Opening);
            h.WriteLong(CashFlow.Inflows);
            h.WriteLong(CashFlow.Outflows);
            h.WriteLong(CashFlow.PaidUpfront);
            h.WriteLong(HomeUse);
            h.WriteLong(GardenHomeUse);
            h.WriteLong(NetWorth.Total);
            h.WriteLong(NetWorth.BookEquity);
            if (!h.Hashing)
            {
                // Save-only: the parts of net worth and the closing cash, which the hash leaves out. The lines are rebuilt.
                NetWorthSnapshot n = NetWorth;
                foreach (long v in new[] { n.Cash, n.Prepaid, n.LandAtMarket, n.BuildingsAtBook, n.TreesAtBook, n.StoredGoods, n.LoanPrincipal, n.InterestPayable, n.OwedByBuyers })
                    h.WriteLong(v);
                h.WriteLong(n.LivestockAtBook);
                if (!(h is SaveWriter sw) || sw.Schema >= 10) h.WriteLong(n.Businesses);
                if (!(h is SaveWriter ew) || ew.Schema >= 14) h.WriteLong(n.EquipmentAtBook);
                if (!(h is SaveWriter tw) || tw.Schema >= 20) h.WriteLong(n.TaxOwed);
                h.WriteLong(CashFlow.Closing);
                h.WriteBool(Credit != null);
            }
            if (Credit != null)
            {
                h.WriteInt(Credit.Score);
                h.WriteInt(Credit.ScoreChange);
                h.WriteLong(Credit.PrincipalOutstanding);
                h.WriteLong(Credit.InterestPaid);
                h.WriteLong(Credit.PrincipalPaid);
                h.WriteLong(Credit.Missed);
            }
            if (!h.Hashing && (!(h is SaveWriter xw) || xw.Schema >= 16))
            {
                // Save-only, schema 16: derived at the close from the ledger and the people, so the hash leaves them out.
                h.WriteLong(NetWorth.Deposit);
                if (!(h is SaveWriter bw) || bw.Schema >= 35) h.WriteLong(NetWorth.TownBonds);
                if (!(h is SaveWriter hw) || hw.Schema >= SaveCodec.SharesSchema) h.WriteLong(NetWorth.Shares);
                h.WriteBool(CashKept);
                h.WriteLong(FirstEntry);
                h.WriteLong(EndEntry);
                h.WriteInt(CashRows.Count);
                foreach (CashRow row in CashRows) { h.WriteInt((int)row.Account); h.WriteLong(row.Amount); }
                h.WriteInt(People.Count);
                foreach (PeopleRow row in People) row.WriteTo(h);
                h.WriteInt(ReputationBefore);
                h.WriteInt(ReputationAfter);
            }
        }

        internal static SeasonReport ReadFrom(SaveReader r)
        {
            long period = r.ReadLong();
            var byAccount = new List<KeyValuePair<Account, long>>();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++)
            {
                var a = (Account)r.ReadInt();
                byAccount.Add(new KeyValuePair<Account, long>(a, r.ReadLong()));
            }
            var cash = new CashFlowSummary { Opening = r.ReadLong(), Inflows = r.ReadLong(), Outflows = r.ReadLong(), PaidUpfront = r.ReadLong() };
            long homeUse = r.ReadLong(), gardenHomeUse = r.ReadLong(), total = r.ReadLong(), equity = r.ReadLong();
            var worth = new NetWorthSnapshot
            {
                Cash = r.ReadLong(), Prepaid = r.ReadLong(), LandAtMarket = r.ReadLong(), BuildingsAtBook = r.ReadLong(), TreesAtBook = r.ReadLong(),
                StoredGoods = r.ReadLong(), LoanPrincipal = r.ReadLong(), InterestPayable = r.ReadLong(), BookEquity = equity,
            };
            if (r.Schema >= 6) worth.OwedByBuyers = r.ReadLong();
            if (r.Schema >= 7) worth.LivestockAtBook = r.ReadLong();
            if (r.Schema >= 10) worth.Businesses = r.ReadLong();
            if (r.Schema >= 14) worth.EquipmentAtBook = r.ReadLong();
            if (r.Schema >= 20) worth.TaxOwed = r.ReadLong();
            cash.Closing = r.ReadLong();
            CreditSummary credit = null;
            if (r.ReadBool())
                credit = new CreditSummary
                {
                    Score = r.ReadInt(), ScoreChange = r.ReadInt(), PrincipalOutstanding = r.ReadLong(), InterestPaid = r.ReadLong(),
                    PrincipalPaid = r.ReadLong(), Missed = r.ReadLong(),
                };
            var report = new SeasonReport
            {
                Period = period, ByAccount = byAccount.AsReadOnly(), Lines = Reporting.LinesFrom(byAccount), CashFlow = cash, NetWorth = worth,
                HomeUse = homeUse, GardenHomeUse = gardenHomeUse, Credit = credit,
            };
            if (r.Schema >= 16)
            {
                worth.Deposit = r.ReadLong();
                if (r.Schema >= 35) worth.TownBonds = r.ReadLong();
                if (r.Schema >= SaveCodec.SharesSchema) worth.Shares = r.ReadLong();
                report.CashKept = r.ReadBool();
                report.FirstEntry = r.ReadLong();
                report.EndEntry = r.ReadLong();
                var rows = new List<CashRow>();
                for (int i = 0, k = r.ReadCount(); i < k; i++) rows.Add(new CashRow((Account)r.ReadInt(), r.ReadLong()));
                report.CashRows = rows.AsReadOnly();
                var people = new List<PeopleRow>();
                for (int i = 0, k = r.ReadCount(); i < k; i++) people.Add(PeopleRow.ReadFrom(r));
                report.People = people.AsReadOnly();
                report.ReputationBefore = r.ReadInt();
                report.ReputationAfter = r.ReadInt();
            }
            if (worth.Total != total) throw new SaveFormatException("a season report's net worth doesn't add up");
            return report;
        }
    }
}
