using System.Globalization;

namespace Sim.Core.Events
{
    /// <summary>A shopkeeper took your shop-house's shop (spec 037 §3.5).</summary>
    public sealed class ShopLet : SimEvent
    {
        public long BuildingId { get; }
        public int Trade { get; }
        public long Rent { get; }

        public ShopLet(long at, long buildingId, int trade, long rent) : base(at) { BuildingId = buildingId; Trade = trade; Rent = rent; }

        protected override string Describe() { return "ShopLet " + BuildingId.ToString(CultureInfo.InvariantCulture) + " " + Trade.ToString(CultureInfo.InvariantCulture) + " " + Rent.ToString(CultureInfo.InvariantCulture); }
    }

    /// <summary>A let shop's lease ended (spec 037 §3.5).</summary>
    public sealed class ShopLeaseEnded : SimEvent
    {
        public long BuildingId { get; }
        public int Trade { get; }
        public long Rent { get; }

        public ShopLeaseEnded(long at, long buildingId, int trade, long rent) : base(at) { BuildingId = buildingId; Trade = trade; Rent = rent; }

        protected override string Describe() { return "ShopLeaseEnded " + BuildingId.ToString(CultureInfo.InvariantCulture) + " " + Trade.ToString(CultureInfo.InvariantCulture) + " " + Rent.ToString(CultureInfo.InvariantCulture); }
    }

    /// <summary>A let shop's rent for the season came in.</summary>
    public sealed class ShopRentPaid : SimEvent
    {
        public long BuildingId { get; }
        public long Amount { get; }

        public ShopRentPaid(long at, long buildingId, long amount) : base(at) { BuildingId = buildingId; Amount = amount; }

        protected override string Describe() { return "ShopRentPaid " + BuildingId.ToString(CultureInfo.InvariantCulture) + " " + Amount.ToString(CultureInfo.InvariantCulture); }
    }
}
