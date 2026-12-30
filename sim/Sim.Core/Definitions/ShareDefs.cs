using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>How much a company's price moves (spec 053 §3.1): the group it stands in on the page.</summary>
    public enum ShareRisk { Safe = 0, Middle = 1, Risky = 2 }

    /// <summary>One of the town's events that moves a company's price the moment it is told.</summary>
    public sealed class ShareNews
    {
        public string EventId { get; internal set; }
        public Fixed Change { get; internal set; }
    }

    /// <summary>A made-up company of the share market (spec 053 §3.1).</summary>
    public sealed class CompanyDef
    {
        public string Id { get; internal set; }

        /// <summary>Its own name and those of the companies that may take its place, one after another.</summary>
        public IReadOnlyList<string> Names { get; internal set; }
        public ShareRisk Risk { get; internal set; }

        /// <summary>What its price gains a season on average, and what it pays at each close, as shares of the price.</summary>
        public Fixed Growth { get; internal set; }
        public Fixed Dividend { get; internal set; }

        /// <summary>The most an ordinary day moves it, either way.</summary>
        public Fixed Most { get; internal set; }

        /// <summary>
        /// What a year makes of 1,00,000 coins in it, dividends, news and failures counted: in the worst year of ten, usually, in the best of ten. Said on its page, and held to by the
        /// balance run (<c>GateTests.ShareTargets</c>): it follows from the numbers above and changes nothing.
        /// </summary>
        public IReadOnlyList<long> Year { get; internal set; }
        public IReadOnlyList<ShareNews> News { get; internal set; }
        public bool CanFail { get; internal set; }
    }

    /// <summary>The share market (spec 053 §3.1 to §3.3, <c>shares.json</c>). Money is year-0.</summary>
    public sealed class ShareDefs
    {
        /// <summary>A new company's price, in hundredths of a coin.</summary>
        public long Start { get; internal set; }

        /// <summary>The fee on what you buy and on what you sell.</summary>
        public Fixed Fee { get; internal set; }

        /// <summary>The most you may have paid for the shares you hold of one company.</summary>
        public long Limit { get; internal set; }

        /// <summary>The amounts the buying and selling pages offer, beside all.</summary>
        public IReadOnlyList<long> Steps { get; internal set; }

        /// <summary>The days of prices kept for a company's chart.</summary>
        public int History { get; internal set; }

        /// <summary>Trouble (§3.2): its chance a season, what is left of the price, the chance that it then fails, and what a recovery and a failure give of the price before it.</summary>
        public Fixed Trouble { get; internal set; }
        public Fixed Halves { get; internal set; }
        public Fixed Fails { get; internal set; }
        public Fixed Recovers { get; internal set; }
        public Fixed Pays { get; internal set; }
        public IReadOnlyList<CompanyDef> Companies { get; internal set; }

        public int IndexOf(string id) { for (int i = 0; i < Companies.Count; i++) if (Companies[i].Id == id) return i; return -1; }
    }
}
