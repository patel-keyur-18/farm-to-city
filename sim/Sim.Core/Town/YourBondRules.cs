using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// Your lots in the town's bonds (spec 040 §3.7, US-163): whole lots from your cash, during a bond's first season, at most a quarter of the issue. The coupon is the bond's rate on the lots'
    /// face value, paid at each close (part of a season at the first, from the day bought) and the face value comes back when the bond matures. A lot sells early at 95% of face plus the coupon
    /// earned since the last close, to other investors: the treasury's cash never changes. Never collateral and never seized. The treasury pays you nothing else, ever (AC-12).
    /// </summary>
    public static class YourBondRules
    {
        public static BorrowingDef Def(Simulation sim) { return TownDebtRules.Def(sim); }

        public static PoliticsState State(Simulation sim) { return sim.State.Township?.Politics; }

        public static TownDebt Find(Simulation sim, long debtId)
        {
            foreach (TownDebt d in TreasuryRules.State(sim).Debts) if (d.Id == debtId) return d;
            return null;
        }

        /// <summary>Lots may be bought only in a bond's first season (before its first close).</summary>
        public static bool IsOpen(TownDebt d) { return d != null && d.Bond && d.Closes == 0; }

        /// <summary>The lots you hold in this debt.</summary>
        public static int Held(Simulation sim, long debtId)
        {
            int n = 0;
            PoliticsState p = State(sim);
            if (p != null) foreach (BondLot l in p.Lots) if (l.DebtId == debtId) n += l.Lots;
            return n;
        }

        /// <summary>All your lots, at face value.</summary>
        public static long Face(Simulation sim)
        {
            long n = 0;
            PoliticsState p = State(sim);
            if (p != null) foreach (BondLot l in p.Lots) n += l.Lots;
            return n * (Def(sim) == null ? 0 : Def(sim).Lot);
        }

        /// <summary>The most lots you may hold of an issue of this size: a quarter of it, in whole lots.</summary>
        public static int MaxLots(Simulation sim, long borrowed) { return (int)(Money.MulRate(borrowed, Def(sim).LotMaxShare) / Def(sim).Lot); }

        /// <summary>The most more lots you could buy now of an issue: the cap and your cash, never under 0.</summary>
        public static int CanBuyMost(Simulation sim, long borrowed, int held)
        {
            int byCap = MaxLots(sim, borrowed) - held;
            long byCash = sim.State.Ledger.Cash / Def(sim).Lot;
            return (int)System.Math.Max(0, System.Math.Min(byCap, byCash));
        }

        /// <summary>Why this many lots can't be bought of an issue of this size now, or None.</summary>
        public static RejectReason CheckBuy(Simulation sim, long borrowed, int held, int lots, bool open)
        {
            if (!TownDebtRules.On(sim)) return RejectReason.NoBorrowing;
            if (lots <= 0) return RejectReason.InvalidArgument;
            if (!open) return RejectReason.BondClosed;
            if (held + lots > MaxLots(sim, borrowed)) return RejectReason.OverBondCap;
            return sim.State.Ledger.CanAfford(lots * Def(sim).Lot) ? RejectReason.None : RejectReason.InsufficientFunds;
        }

        private static Fixed Part(Simulation sim, long since)
        {
            long length = sim.Clock.SecondsPerSeason, span = System.Math.Max(0, System.Math.Min(sim.State.Clock.SimTime - since, length));
            return Fixed.FromRatio(span, length);
        }

        /// <summary>The coupon a record of lots has earned since its coupon last paid.</summary>
        public static long Accrued(Simulation sim, TownDebt d, BondLot l)
        {
            return Money.MulRate(Money.MulRate(l.Lots * Def(sim).Lot, d.Rate), Part(sim, l.Since));
        }

        /// <summary>What selling this many of your lots pays now: the early price plus the coupon earned since the last close (G15).</summary>
        public static long SalePrice(Simulation sim, TownDebt d, int lots, out long accrued)
        {
            accrued = 0;
            int left = lots;
            PoliticsState p = State(sim);
            if (p != null)
                foreach (BondLot l in p.Lots)
                {
                    if (l.DebtId != d.Id || left == 0) continue;
                    int take = System.Math.Min(l.Lots, left);
                    accrued += Money.MulRate(Money.MulRate(take * Def(sim).Lot, d.Rate), Part(sim, l.Since));
                    left -= take;
                }
            return Money.MulRate(lots * Def(sim).Lot, Def(sim).LotSale) + accrued;
        }

        /// <summary>Cash → lots (<see cref="BuyTownBond"/>, and the issue card's lots).</summary>
        internal static CommandResult Buy(Simulation sim, long debtId, int lots)
        {
            TownDebt d = Find(sim, debtId);
            if (d == null || !d.Bond) return CommandResult.Reject(RejectReason.InvalidArgument);
            RejectReason why = CheckBuy(sim, d.Borrowed, Held(sim, debtId), lots, IsOpen(d));
            if (why != RejectReason.None) return CommandResult.Reject(why);
            Take(sim, d, lots);
            return CommandResult.Ok;
        }

        /// <summary>The purchase itself, once checked.</summary>
        internal static void Take(Simulation sim, TownDebt d, int lots)
        {
            long now = sim.State.Clock.SimTime, face = lots * Def(sim).Lot;
            sim.State.Ledger.Post(now, sim.Period, "ledger.yourBondBought", "debt:" + d.Id, new Posting(Account.TownBondsHeld, face), new Posting(Account.Cash, -face));
            PoliticsState p = sim.State.Township.Politics;
            foreach (BondLot l in p.Lots) if (l.DebtId == d.Id && l.Since == now) { l.Lots += lots; return; }
            p.Lots.Add(new BondLot { DebtId = d.Id, Lots = lots, Since = now });
        }

        /// <summary>Lots → cash at 95% of face plus the coupon earned (<see cref="SellTownBond"/>). The treasury is not touched.</summary>
        internal static CommandResult Sell(Simulation sim, long debtId, int lots)
        {
            TownDebt d = Find(sim, debtId);
            if (d == null || !d.Bond || lots <= 0 || lots > Held(sim, debtId)) return CommandResult.Reject(RejectReason.InvalidArgument);
            long sale = Money.MulRate(lots * Def(sim).Lot, Def(sim).LotSale);
            SalePrice(sim, d, lots, out long accrued);
            long face = lots * Def(sim).Lot, now = sim.State.Clock.SimTime;
            var postings = new System.Collections.Generic.List<Posting> { new Posting(Account.Cash, sale + accrued), new Posting(Account.TownBondsHeld, -face) };
            if (face > sale) postings.Add(new Posting(Account.LossOnAssetSales, face - sale));
            if (accrued > 0) postings.Add(new Posting(Account.InterestOnTownBonds, -accrued));
            sim.State.Ledger.Post(now, sim.Period, "ledger.yourBondSold", "debt:" + d.Id, postings.ToArray());
            int left = lots;
            PoliticsState p = sim.State.Township.Politics;
            foreach (BondLot l in p.Lots)
            {
                if (l.DebtId != d.Id || left == 0) continue;
                int take = System.Math.Min(l.Lots, left);
                l.Lots -= take;
                left -= take;
            }
            p.Lots.RemoveAll(l => l.Lots == 0);
            return CommandResult.Ok;
        }

        /// <summary>
        /// At the close, in the founder's books before the statements: the coupon on every record of lots, then the face value of a bond that matures at this close. The only money the treasury ever
        /// pays you; it is the town's own interest and principal on the bond, passed on, so nothing here touches the treasury's books.
        /// </summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            PoliticsState p = State(sim);
            if (p == null || p.Lots.Count == 0 || !TownDebtRules.On(sim)) return;
            long now = sim.State.Clock.SimTime, coupon = 0, principal = 0;
            foreach (TownDebt d in TreasuryRules.State(sim).Debts)
            {
                if (!d.Bond) continue;
                bool last = d.FirstShare + Fixed.FromInt(d.Closes) >= Fixed.FromInt(d.Seasons);
                foreach (BondLot l in p.Lots)
                {
                    if (l.DebtId != d.Id) continue;
                    coupon += Accrued(sim, d, l);
                    l.Since = now;
                    if (last) principal += l.Lots * Def(sim).Lot;
                }
                if (last) p.Lots.RemoveAll(l => l.DebtId == d.Id);
            }
            Ledger ledger = sim.State.Ledger;
            if (coupon > 0) ledger.Post(now, closing, "ledger.yourBondCoupon", "bonds", new Posting(Account.Cash, coupon), new Posting(Account.InterestOnTownBonds, -coupon));
            if (principal > 0) ledger.Post(now, closing, "ledger.yourBondMatured", "bonds", new Posting(Account.Cash, principal), new Posting(Account.TownBondsHeld, -principal));
            if (coupon > 0 || principal > 0) sim.Emit(new YourBondPaid(now, coupon, principal));
        }
    }
}
