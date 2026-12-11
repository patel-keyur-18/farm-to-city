using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;

namespace Sim.Core.Commands
{
    /// <summary>
    /// Buys an adjacent parcel, paid upfront at its current price (spec 002 §3.5, §5), optionally part-financed by a
    /// land-purchase loan secured by the parcel itself (spec 005 §3.6, ADR 0028, 0038): both succeed or neither.
    /// </summary>
    public sealed class BuyParcel : TimedCommand
    {
        public string ParcelId { get; }
        public Financing Financing { get; }

        public BuyParcel(long at, string parcelId, Financing financing = null) : base(at)
        {
            ParcelId = parcelId;
            Financing = financing;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.Config.Game == null) return CommandResult.Reject(RejectReason.UnknownParcel);
            int id = sim.Config.Game.Map.IndexOfParcel(ParcelId);
            if (id < 0) return CommandResult.Reject(RejectReason.UnknownParcel);
            Parcel parcel = sim.State.Land.Parcels[id];
            if (parcel.Owned) return CommandResult.Reject(RejectReason.AlreadyOwned);
            if (LandRules.Locked(sim, id)) return CommandResult.Reject(RejectReason.LandClosed); // the ring opens with the Township (spec 025 §3.4)
            if (!sim.Config.Game.Map.Parcels[id].ForSale || parcel.BuilderOwned) return CommandResult.Reject(RejectReason.NotForSale); // a builder has it (spec 024 §3.3)
            if (!LandSystem.IsAdjacentToOwned(sim, id)) return CommandResult.Reject(RejectReason.NotAdjacent);
            long price = LandRules.ParcelPrice(sim, parcel);
            int lender = -1;
            long loan = 0;
            if (Financing != null)
            {
                // The loan may not exceed the price; the bank counts this parcel as collateral (ADR 0038).
                if (Financing.Amount > price) return CommandResult.Reject(RejectReason.InvalidAmount);
                RejectReason r = CreditRules.Check(sim, Financing.LenderId, Financing.Amount, Financing.TermSeasons, price, out lender);
                if (r != RejectReason.None) return CommandResult.Reject(r);
                loan = Financing.Amount;
            }
            if (!sim.State.Ledger.CanAfford(price - loan)) return CommandResult.Reject(RejectReason.InsufficientFunds);

            long t = sim.State.Clock.SimTime;
            if (Financing != null) CreditSystem.Create(sim, lender, loan, Financing.TermSeasons);
            sim.State.Ledger.Post(t, sim.Period, "ledger.buyParcel", "parcel:" + ParcelId,
                new Posting(Account.Land, price), new Posting(Account.Cash, -price));
            parcel.CostBasis = price;
            LandSystem.Acquire(sim, parcel, t);
            sim.Emit(new ParcelBought(t, ParcelId, price, sim.Config.Game.Map.Parcels[id].Tiles.Count));
            return CommandResult.Ok;
        }
    }

    /// <summary>Quick sale of a bought parcel to a neighbour at LandDef.quickSaleFactor of its price (spec 002 §3.5).</summary>
    public sealed class SellParcel : TimedCommand
    {
        public string ParcelId { get; }

        public SellParcel(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.Config.Game == null) return CommandResult.Reject(RejectReason.UnknownParcel);
            GameDefs defs = sim.Config.Game;
            int id = defs.Map.IndexOfParcel(ParcelId);
            if (id < 0) return CommandResult.Reject(RejectReason.UnknownParcel);
            Parcel parcel = sim.State.Land.Parcels[id];
            if (!parcel.Owned) return CommandResult.Reject(RejectReason.NotOwned);
            if (parcel.Protected) return CommandResult.Reject(RejectReason.Protected);
            if (parcel.Leased) return CommandResult.Reject(RejectReason.Leased); // end the lease first (spec 024 §3.6)
            if (LandSystem.InUse(sim, id)) return CommandResult.Reject(RejectReason.ParcelInUse);
            if (LandSystem.WouldStrand(sim, id)) return CommandResult.Reject(RejectReason.WouldStrandLand);

            if (parcel.Listed) return CommandResult.Reject(RejectReason.Listed);
            long price = Money.RoundToCoin(Money.MulRate(LandRules.ParcelPrice(sim, parcel), defs.Land.QuickSaleFactor));
            if (price < CreditSystem.RequiredOnSale(sim, id)) return CommandResult.Reject(RejectReason.LoanSecured); // land that secures a bank loan (ADR 0038)
            LandSystem.Sell(sim, parcel, price);
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// Lists a bought parcel for a slow sale (US-143, spec 024 §3.4): it sells in <c>slowSaleSeconds</c> at 100% of its land value as it stands now, the
    /// price fixed at listing; the acre is locked until it sells or <see cref="CancelSale"/> takes it off. From the Township.
    /// </summary>
    public sealed class ListParcel : TimedCommand
    {
        public string ParcelId { get; }

        public ListParcel(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = LandSystem.List(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Takes a parcel off the market before it sells (spec 024 §3.4); the acre is yours again, unlocked.</summary>
    public sealed class CancelSale : TimedCommand
    {
        public string ParcelId { get; }

        public CancelSale(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = LandSystem.Unlist(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>
    /// Changes a parcel you own to a land use (US-142, US-302; spec 024 §3.3, spec 036 §3.2): residential land is offered to builders when families wait;
    /// a field leaving farming pays the change-of-land-use fee.
    /// </summary>
    public sealed class ZoneParcel : TimedCommand
    {
        public string ParcelId { get; }
        public Town.Zone Zone { get; }

        public ZoneParcel(long at, string parcelId, Town.Zone zone = Town.Zone.Residential) : base(at) { ParcelId = parcelId; Zone = zone; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Zone == Town.Zone.Agricultural ? RejectReason.OutOfRange : Town.ZoningRules.Set(sim, ParcelId, Zone);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Takes a parcel back to farming before a builder buys it.</summary>
    public sealed class UnzoneParcel : TimedCommand
    {
        public string ParcelId { get; }

        public UnzoneParcel(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.ZoningRules.Set(sim, ParcelId, Town.Zone.Agricultural);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>
    /// Leases a parcel you own out to a neighbour farmer (US-261, spec 024 §3.6): the acre is locked at once, the lease starts at the next close when the
    /// first rent arrives, and it renews each season until <see cref="EndLease"/>. From the Township.
    /// </summary>
    public sealed class LeaseOutLand : TimedCommand
    {
        public string ParcelId { get; }

        public LeaseOutLand(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.LandLeaseRules.Lease(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Ends a lease at the next close; one that has not started yet is cancelled at once, free.</summary>
    public sealed class EndLease : TimedCommand
    {
        public string ParcelId { get; }

        public EndLease(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.LandLeaseRules.End(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>The chair takes a parcel touching the town plan into it (spec 036 §3.3).</summary>
    public sealed class WidenTownPlan : TimedCommand
    {
        public string ParcelId { get; }

        public WidenTownPlan(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.LandUseRules.Widen(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>The chair takes a parcel with nothing built out of the town plan.</summary>
    public sealed class NarrowTownPlan : TimedCommand
    {
        public string ParcelId { get; }

        public NarrowTownPlan(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.LandUseRules.Narrow(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Buys an industrial estate plot from the district at its land value (spec 036 §3.5).</summary>
    public sealed class BuyEstatePlot : TimedCommand
    {
        public string ParcelId { get; }

        public BuyEstatePlot(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.LandUseRules.BuyPlot(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Rents an estate plot from the district: a season upfront, then at each close.</summary>
    public sealed class LeaseEstatePlot : TimedCommand
    {
        public string ParcelId { get; }

        public LeaseEstatePlot(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.LandUseRules.LeasePlot(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Gives an estate plot up at the next close.</summary>
    public sealed class EndEstateLease : TimedCommand
    {
        public string ParcelId { get; }

        public EndEstateLease(long at, string parcelId) : base(at) { ParcelId = parcelId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.LandUseRules.EndPlotLease(sim, ParcelId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }
}
