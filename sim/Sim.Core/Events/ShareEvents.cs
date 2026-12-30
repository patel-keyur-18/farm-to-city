namespace Sim.Core.Events
{
    /// <summary>News moved a company's price in the step it was told (spec 053 §3.1).</summary>
    public sealed class SharePriceNews : SimEvent
    {
        public string Company { get; }
        public string EventId { get; }
        public Maths.Fixed Change { get; }

        public SharePriceNews(long simTime, string company, string eventId, Maths.Fixed change) : base(simTime) { Company = company; EventId = eventId; Change = change; }

        protected override string Describe() { return "SharePriceNews(" + Company + "," + EventId + "," + Change + ")"; }
    }

    /// <summary>A risky company is in trouble: its price has halved, and at the next close it fails or recovers (spec 053 §3.2). Shares: what you hold.</summary>
    public sealed class CompanyInTrouble : SimEvent
    {
        public string Company { get; }
        public int Name { get; }
        public long Shares { get; }

        public CompanyInTrouble(long simTime, string company, int name, long shares) : base(simTime) { Company = company; Name = name; Shares = shares; }

        protected override string Describe() { return "CompanyInTrouble(" + Company + "," + Name + "," + Shares + ")"; }
    }

    /// <summary>A company in trouble has failed: your shares are gone, for what they paid.</summary>
    public sealed class CompanyFailed : SimEvent
    {
        public string Company { get; }
        public int Name { get; }
        public long Shares { get; }
        public long Paid { get; }

        public CompanyFailed(long simTime, string company, int name, long shares, long paid) : base(simTime) { Company = company; Name = name; Shares = shares; Paid = paid; }

        protected override string Describe() { return "CompanyFailed(" + Company + "," + Name + "," + Shares + "," + Paid + ")"; }
    }

    /// <summary>A company in trouble has recovered; Price in hundredths of a coin.</summary>
    public sealed class CompanyRecovered : SimEvent
    {
        public string Company { get; }
        public int Name { get; }
        public long Price { get; }
        public long Shares { get; }

        public CompanyRecovered(long simTime, string company, int name, long price, long shares) : base(simTime) { Company = company; Name = name; Price = price; Shares = shares; }

        protected override string Describe() { return "CompanyRecovered(" + Company + "," + Name + "," + Price + "," + Shares + ")"; }
    }

    /// <summary>Another company takes the place of one that failed.</summary>
    public sealed class CompanyCame : SimEvent
    {
        public string Company { get; }
        public int Name { get; }

        public CompanyCame(long simTime, string company, int name) : base(simTime) { Company = company; Name = name; }

        protected override string Describe() { return "CompanyCame(" + Company + "," + Name + ")"; }
    }

    /// <summary>What your companies paid at the close.</summary>
    public sealed class DividendPaid : SimEvent
    {
        public long Amount { get; }

        public DividendPaid(long simTime, long amount) : base(simTime) { Amount = amount; }

        protected override string Describe() { return "DividendPaid(" + Amount + ")"; }
    }

    /// <summary>Shares bought (Shares above 0) or sold, by you or by a lender, and what that did to your cash.</summary>
    public sealed class SharesTraded : SimEvent
    {
        public string Company { get; }
        public long Shares { get; }
        public long Cash { get; }

        public SharesTraded(long simTime, string company, long shares, long cash) : base(simTime) { Company = company; Shares = shares; Cash = cash; }

        protected override string Describe() { return "SharesTraded(" + Company + "," + Shares + "," + Cash + ")"; }
    }
}
