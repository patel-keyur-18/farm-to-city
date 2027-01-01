using Sim.Core.People;

namespace Sim.Core.Commands
{
    /// <summary>Offers your shop-house's shop to a shopkeeper: one may come at a close (spec 037 §3.5).</summary>
    public sealed class LetShop : TimedCommand
    {
        public long BuildingId { get; }
        public LetShop(long at, long buildingId) : base(at) { BuildingId = buildingId; }
        protected override CommandResult ApplyAt(Simulation sim) { return Town.ShopHouseRules.Let(sim, BuildingId); }
    }

    /// <summary>Ends a let shop's lease at the close, or takes back the offer (spec 037 §3.5).</summary>
    public sealed class EndShopLease : TimedCommand
    {
        public long BuildingId { get; }
        public EndShopLease(long at, long buildingId) : base(at) { BuildingId = buildingId; }
        protected override CommandResult ApplyAt(Simulation sim) { return Town.ShopHouseRules.End(sim, BuildingId); }
    }

    /// <summary>A let shop's renewal in its lease's last season: raise within the cap, or keep the rent.</summary>
    public sealed class RenewShopLease : TimedCommand
    {
        public long BuildingId { get; }
        public LeaseChoice Choice { get; }
        public RenewShopLease(long at, long buildingId, LeaseChoice choice) : base(at) { BuildingId = buildingId; Choice = choice; }
        protected override CommandResult ApplyAt(Simulation sim) { return Town.ShopHouseRules.Renew(sim, BuildingId, Choice); }
    }

    /// <summary>Moves a shop of yours to a shop-house, a pitch or an acre of yours, the same business (spec 037 §3.5, ADR 0289, ADR 0387).</summary>
    public sealed class MoveShop : TimedCommand
    {
        public long BusinessId { get; }
        public long House { get; }
        public int Pitch { get; }

        /// <summary>The acre of yours, or −1.</summary>
        public int Tile { get; }
        public MoveShop(long at, long businessId, long house, int pitch = -1, int tile = -1) : base(at) { BusinessId = businessId; House = house; Pitch = pitch; Tile = tile; }
        protected override CommandResult ApplyAt(Simulation sim) { return Business.BusinessRules.Move(sim, BusinessId, House, Pitch, Tile); }
    }
}
