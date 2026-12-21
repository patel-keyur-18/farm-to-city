namespace Sim.Core.Commands
{
    /// <summary>
    /// A gift to the town (spec 021 §3.8): yours Dr 5260 Gifts to the village, Cr Cash, outside farm profit; the town's Dr Cash, Cr 4670.
    /// At least <c>giftMinimum</c> and no more than your cash. It is never repaid.
    /// </summary>
    public sealed class GiveToTreasury : TimedCommand
    {
        public long Amount { get; }

        public GiveToTreasury(long at, long amount) : base(at) { Amount = amount; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TreasuryRules.Give(sim, Amount);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>
    /// The treasury commissions a capital work (spec 021 §3.7) from its own cash, to a supplier: never to you or your businesses. The asset
    /// is kept at cost and depreciated at each close.
    /// </summary>
    public sealed class CommissionWorks : TimedCommand
    {
        public string WorkId { get; }

        /// <summary>A gift to the town in the same tap (the card's one-tap top-up, spec 025 §3.1): given first, only if the work then goes ahead; 0 for none.</summary>
        public long Gift { get; }

        /// <summary>Borrowed for this work (spec 040 §3.1): how much (0 for none), as a bond or a development loan, over how many seasons.</summary>
        public long Borrow { get; }
        public bool Bond { get; }
        public int Seasons { get; }

        /// <summary>Lots of the bond you buy yourself in the same tap (spec 040 §3.7, G16); 0 for none. Refused with the whole command if the bond or your cash can't take them.</summary>
        public int Lots { get; }

        /// <summary>Your construction firm's bid as per cent of the council's estimate (spec 041 §3.8); 0 for no bid (masons or the gang as today).</summary>
        public int Tender { get; }

        public CommissionWorks(long at, string workId, long gift = 0, long borrow = 0, bool bond = false, int seasons = 0, int lots = 0, int tender = 0) : base(at)
        {
            WorkId = workId; Gift = gift; Borrow = borrow; Bond = bond; Seasons = seasons; Lots = lots; Tender = tender;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TreasuryRules.Commission(sim, WorkId, Gift, Bond, Borrow, Seasons, Lots, Tender);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Sets one department's budget a season in an open window (spec 021 §3.6): 0 to budgetMaxOfNeeds of its needs now. The window stays open until accepted or the next close.</summary>
    public sealed class SetBudget : TimedCommand
    {
        public int Department { get; }
        public long Amount { get; }

        public SetBudget(long at, int department, long amount) : base(at) { Department = department; Amount = amount; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TreasuryRules.SetBudget(sim, Department, Amount);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Takes the budget as it stands and closes the window (spec 021 §3.6); the proposal was in force already.</summary>
    public sealed class AcceptBudget : TimedCommand
    {
        public AcceptBudget(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TreasuryRules.AcceptBudget(sim);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Sets a tax rate for the next season (spec 022 §3.4): 0 to its bound; the rate in force isn't touched. No card: a rate spends nothing now.</summary>
    public sealed class SetTaxRate : TimedCommand
    {
        public Town.TaxKind Tax { get; }
        public Maths.Fixed Rate { get; }

        public SetTaxRate(long at, Town.TaxKind tax, Maths.Fixed rate) : base(at) { Tax = tax; Rate = rate; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TaxRules.SetRate(sim, Tax, Rate);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Takes back a rate set for the next season (spec 022 §3.4).</summary>
    public sealed class UndoTaxRate : TimedCommand
    {
        public Town.TaxKind Tax { get; }

        public UndoTaxRate(long at, Town.TaxKind tax) : base(at) { Tax = tax; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.TaxRules.UndoRate(sim, Tax);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>The player has read the Taxes sheet's first-visit note (spec 022 §3.7): it doesn't show again.</summary>
    public sealed class SeeTaxTour : TimedCommand
    {
        public SeeTaxTour(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (!Town.TreasuryRules.IsOpen(sim)) return CommandResult.Reject(RejectReason.NoTreasury);
            sim.State.Treasury.TaxTourSeen = true;
            return CommandResult.Ok;
        }
    }

    /// <summary>Enact a policy (spec 022 §3.6): paid from the next close, the effect after its lag.</summary>
    public sealed class EnactPolicy : TimedCommand
    {
        public Town.PolicyId Policy { get; }

        public EnactPolicy(long at, Town.PolicyId policy) : base(at) { Policy = policy; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.PolicyRules.Enact(sim, Policy);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Repeal a policy (spec 022 §3.6): it ends at the next close, and can't be enacted again for a season.</summary>
    public sealed class RepealPolicy : TimedCommand
    {
        public Town.PolicyId Policy { get; }

        public RepealPolicy(long at, Town.PolicyId policy) : base(at) { Policy = policy; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.PolicyRules.Repeal(sim, Policy);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>The player has read the Policies tab's first-visit note (spec 022 §3.7): it doesn't show again.</summary>
    public sealed class SeePolicyTour : TimedCommand
    {
        public SeePolicyTour(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (!Town.TreasuryRules.IsOpen(sim)) return CommandResult.Reject(RejectReason.NoTreasury);
            sim.State.Treasury.PolicyTourSeen = true;
            return CommandResult.Ok;
        }
    }

    /// <summary>Buys lots of a town bond from your cash, in its first season (spec 040 §3.7).</summary>
    public sealed class BuyTownBond : TimedCommand
    {
        public long DebtId { get; }
        public int Lots { get; }
        public BuyTownBond(long at, long debtId, int lots) : base(at) { DebtId = debtId; Lots = lots; }

        protected override CommandResult ApplyAt(Simulation sim) { return Town.YourBondRules.Buy(sim, DebtId, Lots); }
    }

    /// <summary>Sells lots of a town bond early to other investors (spec 040 §3.7): 95% of face plus the coupon earned. The treasury is not touched.</summary>
    public sealed class SellTownBond : TimedCommand
    {
        public long DebtId { get; }
        public int Lots { get; }
        public SellTownBond(long at, long debtId, int lots) : base(at) { DebtId = debtId; Lots = lots; }

        protected override CommandResult ApplyAt(Simulation sim) { return Town.YourBondRules.Sell(sim, DebtId, Lots); }
    }

    /// <summary>Sees the count of a poll that was held at a close: the result takes effect now (spec 041 §3.3).</summary>
    public sealed class SeeCount : TimedCommand
    {
        public SeeCount(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.ElectionRules.See(sim);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>In opposition, you pay the council's share of a plan item yourself: the work starts at once (spec 041 §3.6, ADR 0251 G22).</summary>
    public sealed class PayPlanShare : TimedCommand
    {
        public string WorkId { get; }
        public PayPlanShare(long at, string workId) : base(at) { WorkId = workId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.RivalRules.PayShare(sim, WorkId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Files the motion of no confidence (spec 041 §3.7): you take the chair at the next close.</summary>
    public sealed class FileMotion : TimedCommand
    {
        public FileMotion(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.RivalRules.File(sim);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Sees the newspaper card of a scandal: it doesn't show again (spec 041 §3.9).</summary>
    public sealed class SeeScandal : TimedCommand
    {
        public SeeScandal(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.ConflictRules.See(sim);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Puts the Monsoon revision's staged changes to a hostile council (spec 041 §3.10): one vote with the approval as its chance; the window closes either way.</summary>
    public sealed class PutRevision : TimedCommand
    {
        public PutRevision(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.CouncilRules.Put(sim);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }
}
