using System;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.Finance
{
    /// <summary>
    /// The share market (spec 053 §3.1 to §3.3, US-357): six made-up companies outside the valley from the City. A price a day, a pure roll of the company and the day; the town's
    /// events move it in the step they are told; dividends at the close on shares held since the last one; the risky two may get into trouble and fail, never while you are away.
    /// Bought only with cash beyond what you owe.
    /// </summary>
    public static class ShareRules
    {
        private const int Hour6 = 6;

        /// <summary>News of its own: it got into trouble, it recovered, it took another's place.</summary>
        public const string Warned = "trouble", Mended = "recovered", New = "came";

        public static ShareDefs Def(Simulation sim) { return sim.Config.Game?.Shares; }

        public static bool On(Simulation sim) { return Def(sim) != null && sim.State.Finance != null && TownshipRules.CityReached(sim); }

        /// <summary>The market as it stands, or as it opens in the hour the City comes (not kept until the first pass or trade).</summary>
        public static SharesState State(Simulation sim) { return sim.State.Finance.Shares ?? Opening(sim); }

        private static SharesState Opening(Simulation sim)
        {
            ShareDefs d = Def(sim);
            var s = new SharesState { Day = Day(sim), Season = sim.Period };
            foreach (CompanyDef c in d.Companies) s.Companies.Add(Fresh(d, c, 0));
            return s;
        }

        private static CompanyState Fresh(ShareDefs d, CompanyDef c, int name)
        {
            var x = new CompanyState { Id = c.Id, Name = name, Price = Fixed.FromRatio(d.Start, Money.Coin) };
            x.Past.Add(d.Start);
            return x;
        }

        // The market, kept from now on; a company new to the content joins it.
        private static SharesState Open(Simulation sim)
        {
            SharesState s = sim.State.Finance.Shares ?? (sim.State.Finance.Shares = Opening(sim));
            if (s.Companies.Count < Def(sim).Companies.Count)
                foreach (CompanyDef c in Def(sim).Companies) if (s.Companies.Find(x => x.Id == c.Id) == null) s.Companies.Add(Fresh(Def(sim), c, 0));
            return s;
        }

        public static CompanyState Of(Simulation sim, string id) { return State(sim).Companies.Find(c => c.Id == id); }

        /// <summary>The id of the name a company bears now ("cement2").</summary>
        public static string NameOf(Simulation sim, CompanyState c) { return NameOf(sim, c.Id, c.Name); }

        public static string NameOf(Simulation sim, string id, int name) { CompanyDef d = Def(sim).Companies[Def(sim).IndexOf(id)]; return d.Names[name % d.Names.Count]; }

        private static long Day(Simulation sim) { return sim.State.Clock.SimTime / ClockDef.SecondsPerDay; }

        /// <summary>The price a share is bought and sold at, in hundredths of a coin.</summary>
        public static long Price(CompanyState c) { return Hundredths(c.Price); }

        private static long Hundredths(Fixed price) { return Math.Max(1, (price * Fixed.FromInt(Money.Coin)).RoundToLong()); }

        /// <summary>Whether there is anything to buy or sell: not between a failure and the company that takes its place.</summary>
        public static bool Traded(CompanyState c) { return c.Status != CompanyStatus.Gone; }

        /// <summary>What your shares of a company are worth today, and of all.</summary>
        public static long Worth(CompanyState c) { return c.Shares * Price(c); }

        public static long Worth(Simulation sim)
        {
            long sum = 0;
            if (sim.State.Finance?.Shares != null) foreach (CompanyState c in sim.State.Finance.Shares.Companies) sum += Worth(c);
            return sum;
        }

        // ---- the day (§3.1) ----

        internal static void Hourly(Simulation sim)
        {
            if (!On(sim)) return;
            Open(sim);
            NewDay(sim);
        }

        // At 6:00 each price takes its day's step; a company in trouble stands still.
        private static void NewDay(Simulation sim)
        {
            SharesState s = sim.State.Finance.Shares;
            long day = Day(sim);
            if (s.Day >= day || MarketRules.HourOfDay(sim) < Hour6) return;
            s.Day = day;
            ShareDefs d = Def(sim);
            for (int i = 0; i < d.Companies.Count; i++)
            {
                CompanyState c = s.Companies.Find(x => x.Id == d.Companies[i].Id);
                if (c.Status == CompanyStatus.Gone) continue;
                if (c.Status == CompanyStatus.Trading) c.Price *= DayStep(sim, i, day);
                c.Past.Add(Price(c));
                if (c.Past.Count > d.History) c.Past.RemoveRange(0, c.Past.Count - d.History);
            }
        }

        /// <summary>What an ordinary day does to a company's price: 1 + growth ÷ the season's days + most × (r1 + r2 − 1). A pure roll of the company and the day.</summary>
        public static Fixed DayStep(Simulation sim, int company, long day)
        {
            CompanyDef c = Def(sim).Companies[company];
            Fixed r1 = Unit(Rng.Next(sim.State.Seed, RngStream.Shares, (ulong)company, (ulong)day * 2)), r2 = Unit(Rng.Next(sim.State.Seed, RngStream.Shares, (ulong)company, (ulong)day * 2 + 1));
            return Fixed.One + c.Growth.MulRatio(1, sim.Clock.DaysPerSeason) + c.Most * (r1 + r2 - Fixed.One);
        }

        private static Fixed Unit(ulong r) { return Fixed.FromRaw((long)(r >> 32)); }

        /// <summary>One of the town's events was told: the companies that live by it move in the same step.</summary>
        internal static void Told(Simulation sim, string eventId)
        {
            if (!On(sim)) return;
            SharesState s = Open(sim);
            NewDay(sim); // the day's own step first, so that the news is today's
            foreach (CompanyDef d in Def(sim).Companies)
                foreach (ShareNews n in d.News)
                {
                    if (n.EventId != eventId) continue;
                    CompanyState c = s.Companies.Find(x => x.Id == d.Id);
                    if (c.Status != CompanyStatus.Trading) continue;
                    Moved(s, c, c.Price * (Fixed.One + n.Change), eventId);
                    sim.Emit(new SharePriceNews(sim.State.Clock.SimTime, c.Id, eventId, n.Change));
                }
        }

        // A move at once, with its reason: today's price changes, and the day remembers by how much.
        private static void Moved(SharesState s, CompanyState c, Fixed price, string news)
        {
            long was = Price(c);
            c.Price = price;
            c.Past[c.Past.Count - 1] = Price(c);
            c.NewsMove = Price(c) - was + (c.NewsDay == s.Day ? c.NewsMove : 0);
            c.News = news;
            c.NewsDay = s.Day;
        }

        // ---- the close (§3.1, §3.2) ----

        /// <summary>At the close: dividends on the shares held since the last one, then the season's rolls of trouble if you are there.</summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            if (!On(sim)) return;
            SharesState s = Open(sim);
            long sum = 0;
            foreach (CompanyState c in s.Companies)
            {
                sum += Dividend(sim, c);
                c.Held = c.Shares;
            }
            if (sum > 0)
            {
                sim.State.Ledger.Post(sim.State.Clock.SimTime, closing, "ledger.dividends", "shares", new Posting(Account.Cash, sum), new Posting(Account.Dividends, -sum));
                sim.Emit(new DividendPaid(sim.State.Clock.SimTime, sum));
            }
            if (!sim.State.Clock.IsAway) Step(sim, closing);
        }

        /// <summary>What a company pays you at this season's close, at today's price: on the shares held since the last one.</summary>
        public static long Dividend(Simulation sim, CompanyState c) { return DividendOn(sim, c, c.Held); }

        public static long DividendOn(Simulation sim, CompanyState c, long shares) { return c.Status == CompanyStatus.Gone ? 0 : Money.MulRate(shares * Price(c), Def(sim).Companies[Def(sim).IndexOf(c.Id)].Dividend); }

        /// <summary>For a company in trouble: a share's price at a part of what it was before, and what your shares would pay if it failed.</summary>
        public static long After(CompanyState c, Fixed part) { return Hundredths(c.Before * part); }

        public static long IfFails(Simulation sim, CompanyState c) { return Money.MulRate(c.Shares * Hundredths(c.Before), Def(sim).Pays); }

        /// <summary>The amounts the pages offer, at today's prices, in whole thousands of coins.</summary>
        public static System.Collections.Generic.List<long> Steps(Simulation sim)
        {
            var list = new System.Collections.Generic.List<long>();
            foreach (long step in Def(sim).Steps) list.Add(Math.Max(step, Thousands(MarketRules.Indexed(sim, step))));
            return list;
        }

        /// <summary>Back from an away advance: the close's rolls that waited for you.</summary>
        internal static void OnReturn(Simulation sim) { if (On(sim) && sim.State.Finance.Shares != null) Step(sim, sim.Period); }

        // One step a season for each company that can fail: a warning, then its end, then another company in its place.
        private static void Step(Simulation sim, long period)
        {
            SharesState s = sim.State.Finance.Shares;
            ShareDefs d = Def(sim);
            if (s.Season >= sim.Period) return;
            s.Season = sim.Period;
            long now = sim.State.Clock.SimTime;
            for (int i = 0; i < d.Companies.Count; i++)
            {
                if (!d.Companies[i].CanFail) continue;
                CompanyState c = s.Companies.Find(x => x.Id == d.Companies[i].Id);
                bool Roll(ulong what, Fixed chance) { return Rng.Chance(Rng.Next(sim.State.Seed, RngStream.Shares, 100 + (ulong)i, (ulong)sim.Period * 2 + what), chance); }
                if (c.Status == CompanyStatus.Gone)
                {
                    int at = s.Companies.IndexOf(c);
                    s.Companies[at] = Fresh(d, d.Companies[i], (c.Name + 1) % d.Companies[i].Names.Count);
                    s.Companies[at].News = New;
                    s.Companies[at].NewsDay = s.Day;
                    sim.Emit(new CompanyCame(now, c.Id, s.Companies[at].Name));
                }
                else if (c.Status == CompanyStatus.Trading)
                {
                    if (!Roll(0, d.Trouble)) continue;
                    c.Before = c.Price;
                    Moved(s, c, c.Price * d.Halves, Warned);
                    c.Status = CompanyStatus.Trouble;
                    sim.Emit(new CompanyInTrouble(now, c.Id, c.Name, c.Shares));
                }
                else if (Roll(1, d.Fails))
                {
                    long pays = IfFails(sim, c), lost = c.Paid - pays, shares = c.Shares;
                    if (shares > 0)
                        sim.State.Ledger.Post(now, period, "ledger.sharesFailed", "shares:" + c.Id, new Posting(Account.Cash, pays), new Posting(Account.SharesHeld, -c.Paid),
                            lost >= 0 ? new Posting(Account.LossOnAssetSales, lost) : new Posting(Account.GainOnAssetSales, lost));
                    c.Status = CompanyStatus.Gone;
                    c.LostShares = shares;
                    c.LostPaid = pays;
                    c.Shares = c.Held = c.Paid = 0;
                    sim.Emit(new CompanyFailed(now, c.Id, c.Name, shares, pays));
                }
                else
                {
                    Moved(s, c, c.Before * d.Recovers, Mended);
                    c.Status = CompanyStatus.Trading;
                    sim.Emit(new CompanyRecovered(now, c.Id, c.Name, Price(c), c.Shares));
                }
            }
        }

        // ---- buying and selling (§3.3) ----

        /// <summary>What you owe on your own loans now: a business's is its own.</summary>
        public static long Owed(Simulation sim)
        {
            long sum = 0;
            if (sim.State.Credit != null) foreach (Loan l in sim.State.Credit.Loans) if (l.IsOpen && l.BusinessId == 0) sum += CreditRules.OwedNow(sim, l);
            return sum;
        }

        /// <summary>Your cash beyond what you owe: shares are never bought with borrowed money.</summary>
        public static long Spare(Simulation sim) { return Math.Max(0, sim.State.Ledger.Cash - Owed(sim)); }

        /// <summary>The most you may have paid for the shares you hold of one company, at today's prices, in whole thousands of coins.</summary>
        public static long Limit(Simulation sim) { return Thousands(MarketRules.Indexed(sim, Def(sim).Limit)); }

        private static long Thousands(long money) { return money / (1000 * Money.Coin) * (1000 * Money.Coin); }

        /// <summary>What the companies trading still take from you under the limit on each.</summary>
        public static long Limits(Simulation sim)
        {
            long sum = 0;
            foreach (CompanyState c in State(sim).Companies) if (c.Status == CompanyStatus.Trading) sum += Math.Max(0, Limit(sim) - c.Paid);
            return sum;
        }

        /// <summary>What you may still spend on a company's shares, the fee included.</summary>
        public static long Room(Simulation sim, CompanyState c) { return Math.Max(0, Math.Min(Spare(sim), Limit(sim) - c.Paid)); }

        public static long Fee(Simulation sim, CompanyState c, long shares) { return Money.MulRate(shares * Price(c), Def(sim).Fee); }

        public static long Cost(Simulation sim, CompanyState c, long shares) { return shares * Price(c) + Fee(sim, c, shares); }

        public static long Proceeds(Simulation sim, CompanyState c, long shares) { return shares * Price(c) - Fee(sim, c, shares); }

        /// <summary>The most whole shares an amount buys, the fee included.</summary>
        public static long For(Simulation sim, CompanyState c, long amount)
        {
            long lo = 0, hi = Math.Max(0, amount / Price(c));
            while (lo < hi) { long mid = hi - (hi - lo) / 2; if (Cost(sim, c, mid) <= amount) lo = mid; else hi = mid - 1; }
            return lo;
        }

        internal static CommandResult Buy(Simulation sim, string id, long shares)
        {
            RejectReason why = Check(sim, id, shares);
            if (why != RejectReason.None) return CommandResult.Reject(why);
            CompanyState c = Open(sim).Companies.Find(x => x.Id == id);
            if (shares > Limit(sim) / Price(c) || Cost(sim, c, shares) > Limit(sim) - c.Paid) return CommandResult.Reject(RejectReason.SharesFull);
            long cost = Cost(sim, c, shares);
            if (cost > sim.State.Ledger.Cash) return CommandResult.Reject(RejectReason.InsufficientFunds);
            if (cost > Spare(sim)) return CommandResult.Reject(RejectReason.SharesOnlyWithSpareCash);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.sharesBought", "shares:" + id, new Posting(Account.SharesHeld, cost), new Posting(Account.Cash, -cost));
            c.Shares += shares;
            c.Paid += cost;
            sim.Emit(new SharesTraded(sim.State.Clock.SimTime, id, shares, -cost));
            return CommandResult.Ok;
        }

        internal static CommandResult Sell(Simulation sim, string id, long shares)
        {
            RejectReason why = Check(sim, id, shares);
            if (why != RejectReason.None) return CommandResult.Reject(why);
            CompanyState c = Open(sim).Companies.Find(x => x.Id == id);
            if (shares > c.Shares) return CommandResult.Reject(RejectReason.NotEnoughShares);
            Take(sim, c, shares, "ledger.sharesSold");
            return CommandResult.Ok;
        }

        private static RejectReason Check(Simulation sim, string id, long shares)
        {
            if (!On(sim)) return RejectReason.EraLocked;
            CompanyState c = Of(sim, id);
            if (c == null || shares <= 0) return RejectReason.InvalidArgument;
            return Traded(c) ? RejectReason.None : RejectReason.CompanyGone;
        }

        // The newest shares go first (they earn no dividend yet); what was paid goes with them in proportion.
        private static long Take(Simulation sim, CompanyState c, long shares, string key)
        {
            long gets = Proceeds(sim, c, shares), paid = shares == c.Shares ? c.Paid : PaidFor(c, shares), gain = gets - paid;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, key, "shares:" + c.Id, new Posting(Account.Cash, gets), new Posting(Account.SharesHeld, -paid),
                gain >= 0 ? new Posting(Account.GainOnAssetSales, -gain) : new Posting(Account.LossOnAssetSales, -gain));
            c.Shares -= shares;
            c.Paid -= paid;
            c.Held = Math.Min(c.Held, c.Shares);
            sim.Emit(new SharesTraded(sim.State.Clock.SimTime, c.Id, -shares, gets));
            return gets;
        }

        /// <summary>What you paid for so many of the shares you hold: the average.</summary>
        public static long PaidFor(CompanyState c, long shares) { return c.Shares == 0 ? 0 : (long)((System.Numerics.BigInteger)c.Paid * shares / c.Shares); }

        // ---- the lender (§3.3, ADR 0331) ----

        /// <summary>What selling every share would bring: what a lender may reach after your savings.</summary>
        public static long Raisable(Simulation sim)
        {
            long sum = 0;
            if (sim.State.Finance?.Shares != null) foreach (CompanyState c in sim.State.Finance.Shares.Companies) if (c.Shares > 0) sum += Proceeds(sim, c, c.Shares);
            return sum;
        }

        /// <summary>Sells shares, company after company, only as many as bring <paramref name="need"/>.</summary>
        internal static void Raise(Simulation sim, long need)
        {
            if (sim.State.Finance?.Shares == null) return;
            foreach (CompanyState c in sim.State.Finance.Shares.Companies)
            {
                if (need <= 0) return;
                if (c.Shares == 0) continue;
                long n = c.Shares;
                if (Proceeds(sim, c, n) > need)
                {
                    long lo = 1, hi = n;
                    while (lo < hi) { long mid = lo + (hi - lo) / 2; if (Proceeds(sim, c, mid) >= need) hi = mid; else lo = mid + 1; }
                    n = lo;
                }
                need -= Take(sim, c, n, "ledger.sharesTaken");
            }
        }
    }
}
