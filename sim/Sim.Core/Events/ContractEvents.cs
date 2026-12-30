using Sim.Core.Maths;

namespace Sim.Core.Events
{
    /// <summary>The trader made an offer at a close (spec 027 §3.7): the crop, the quantity, the price, the expected price it is set under, and the delivery season.</summary>
    public sealed class ContractOffered : SimEvent
    {
        public long Id { get; }
        public string GoodId { get; }
        public long Quantity { get; }
        public Fixed Price { get; }
        public Fixed Expected { get; }
        public long Delivery { get; }

        public ContractOffered(long simTime, long id, string goodId, long quantity, Fixed price, Fixed expected, long delivery) : base(simTime)
        {
            Id = id; GoodId = goodId; Quantity = quantity; Price = price; Expected = expected; Delivery = delivery;
        }

        protected override string Describe() { return "ContractOffered(" + Id + ", " + GoodId + ", " + Quantity + " at " + Price + ")"; }
    }

    /// <summary>An offer was accepted and is now a contract.</summary>
    public sealed class ContractAccepted : SimEvent
    {
        public long Id { get; }
        public string GoodId { get; }
        public long Quantity { get; }
        public Fixed Price { get; }
        public long Delivery { get; }

        public ContractAccepted(long simTime, long id, string goodId, long quantity, Fixed price, long delivery) : base(simTime)
        {
            Id = id; GoodId = goodId; Quantity = quantity; Price = price; Delivery = delivery;
        }

        protected override string Describe() { return "ContractAccepted(" + Id + ", " + GoodId + ", " + Quantity + ")"; }
    }

    /// <summary>A sale to the trader filled some of a contract at the contract price; <see cref="Gain"/> is what that paid above (or below, negative) the market floor.</summary>
    public sealed class ContractFilled : SimEvent
    {
        public long Id { get; }
        public string GoodId { get; }
        public long Taken { get; }
        public long Filled { get; }
        public long Quantity { get; }
        public Fixed Price { get; }
        public long Gain { get; }

        public ContractFilled(long simTime, long id, string goodId, long taken, long filled, long quantity, Fixed price, long gain) : base(simTime)
        {
            Id = id; GoodId = goodId; Taken = taken; Filled = filled; Quantity = quantity; Price = price; Gain = gain;
        }

        protected override string Describe() { return "ContractFilled(" + Id + ", " + GoodId + ", " + Filled + "/" + Quantity + ")"; }
    }

    /// <summary>A contract's delivery season closed: what was delivered, the shortfall charged, and what the whole came to against the market (a gain, or a loss when negative).</summary>
    public sealed class ContractSettled : SimEvent
    {
        public long Id { get; }
        public string GoodId { get; }
        public long Quantity { get; }
        public long Filled { get; }
        public long Shortfall { get; }
        public long Against { get; }

        public ContractSettled(long simTime, long id, string goodId, long quantity, long filled, long shortfall, long against) : base(simTime)
        {
            Id = id; GoodId = goodId; Quantity = quantity; Filled = filled; Shortfall = shortfall; Against = against;
        }

        protected override string Describe() { return "ContractSettled(" + Id + ", " + GoodId + ", short " + Shortfall + ")"; }
    }

    // ---- season contracts with other cities (spec 052 §5) ----

    /// <summary>The cities wrote at a close: an offer for each of these goods stands until the next.</summary>
    public sealed class ContractsOffered : SimEvent
    {
        public System.Collections.Generic.IReadOnlyList<string> Goods { get; }

        public ContractsOffered(long simTime, System.Collections.Generic.IReadOnlyList<string> goods) : base(simTime) { Goods = goods; }

        protected override string Describe() { return "ContractsOffered(" + string.Join(",", Goods) + ")"; }
    }

    /// <summary>A season contract was signed.</summary>
    public sealed class ContractSigned : SimEvent
    {
        public string GoodId { get; }
        public long Amount { get; }

        public ContractSigned(long simTime, string goodId, long amount) : base(simTime) { GoodId = goodId; Amount = amount; }

        protected override string Describe() { return "ContractSigned(" + GoodId + "," + Amount + ")"; }
    }

    /// <summary>A contract's season ended: what was promised and sent, what the shortfall cost, and the city's trust before and after.</summary>
    public sealed class ContractSeason : SimEvent
    {
        public string GoodId { get; }
        public long Period { get; }
        public long Amount { get; }
        public long Delivered { get; }
        public long Cost { get; }
        public int TrustBefore { get; }
        public int TrustAfter { get; }

        public ContractSeason(long simTime, string goodId, long period, long amount, long delivered, long cost, int trustBefore, int trustAfter) : base(simTime)
        {
            GoodId = goodId; Period = period; Amount = amount; Delivered = delivered; Cost = cost; TrustBefore = trustBefore; TrustAfter = trustAfter;
        }

        protected override string Describe() { return "ContractSeason(" + GoodId + "," + Delivered + "/" + Amount + "," + Cost + "," + TrustBefore + ">" + TrustAfter + ")"; }
    }

    /// <summary>Two days before a close, a contract will fall this much short at the last evening's pace; <see cref="Cost"/> is what that would cost today.</summary>
    public sealed class ContractBehind : SimEvent
    {
        public string GoodId { get; }
        public long Missing { get; }
        public long Cost { get; }

        public ContractBehind(long simTime, string goodId, long missing, long cost) : base(simTime) { GoodId = goodId; Missing = missing; Cost = cost; }

        protected override string Describe() { return "ContractBehind(" + GoodId + "," + Missing + "," + Cost + ")"; }
    }

    /// <summary>A contract is over: its year has run, or you ended it early for <see cref="Cost"/>.</summary>
    public sealed class ContractEnded : SimEvent
    {
        public string GoodId { get; }
        public bool Early { get; }
        public long Cost { get; }

        public ContractEnded(long simTime, string goodId, bool early, long cost) : base(simTime) { GoodId = goodId; Early = early; Cost = cost; }

        protected override string Describe() { return "ContractEnded(" + GoodId + "," + Early + "," + Cost + ")"; }
    }
}
