using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>
    /// <c>elections.json</c> (spec 041 §4, US-164): when the polls fall, the vote's card, the swing, the bands and what each council mood gives. Money is year-0 coins, indexed when paid.
    /// </summary>
    public sealed class ElectionDef
    {
        /// <summary>The first poll is the first close at least this many seasons after the Town forms; then every <see cref="EverySeasons"/>.</summary>
        public int FirstAfterSeasons { get; internal set; }
        public int EverySeasons { get; internal set; }

        /// <summary>The swing, drawn once at poll day from −Swing to +Swing; under <see cref="WinAt"/> the chair is lost; from <see cref="NeutralAt"/> neutral; from <see cref="SupportiveAt"/> supportive.</summary>
        public int Swing { get; internal set; }
        public int WinAt { get; internal set; }
        public int NeutralAt { get; internal set; }
        public int SupportiveAt { get; internal set; }

        /// <summary>The hour of poll day the voting morning ends: nothing is worked before it, except at the stalls (spec 041 §3.3, G20).</summary>
        public int VoteUntilHour { get; internal set; }

        /// <summary>How many closes the report card reads, at most.</summary>
        public int History { get; internal set; }

        /// <summary><em>Jobs in town</em> (per cent): at or over <see cref="JobsGood"/> earns <see cref="JobsPoints"/>, under <see cref="JobsBad"/> costs as many.</summary>
        public int JobsGood { get; internal set; }
        public int JobsBad { get; internal set; }
        public int JobsPoints { get; internal set; }

        /// <summary>A tax averaging above its default costs this; both taxes under and no fee earns the bonus.</summary>
        public int TaxPoints { get; internal set; }
        public int TaxBonusPoints { get; internal set; }

        /// <summary>Every department paid in full at every close earns this; any one unpaid at this many closes costs as much.</summary>
        public int DeptsPoints { get; internal set; }
        public int DeptsBadCloses { get; internal set; }

        /// <summary>Each scandal this term costs this (Sprint 45 brings scandals).</summary>
        public int ScandalPoints { get; internal set; }

        /// <summary>Policy slots by mood (hostile, neutral, supportive), indexed by <see cref="CouncilMood"/>.</summary>
        public IReadOnlyList<int> Slots { get; internal set; }

        /// <summary>A supportive council's regional grant for a term, paid on the first big work.</summary>
        public long Grant { get; internal set; }

        /// <summary>The council plan (spec 041 §3.6): work ids in order; built ones are skipped. The rival starts at most one every <see cref="PlanEverySeasons"/>.</summary>
        public IReadOnlyList<string> Plan { get; internal set; }
        public int PlanEverySeasons { get; internal set; }

        /// <summary>The rival builder borrows only while the town's debt cost after the loan stays at or under this share of the limit (ADR 0251 G23).</summary>
        public Fixed BorrowShare { get; internal set; }

        /// <summary>The no-confidence motion (spec 041 §3.7): after this many seasons out, the rival's share under <see cref="MotionUnder"/> at this many closes in a row, your employer reputation at least <see cref="MotionReputation"/>.</summary>
        public int MotionAfterSeasons { get; internal set; }
        public int MotionUnder { get; internal set; }
        public int MotionCloses { get; internal set; }
        public int MotionReputation { get; internal set; }

        /// <summary>At the return poll your share adds your employer reputation above 50 divided by this.</summary>
        public int ReturnReputationDivisor { get; internal set; }

        /// <summary>Tenders (spec 041 §3.8, ADR 0253): your bids as per cent of the council's estimate, and the two outsiders' range and step.</summary>
        public IReadOnlyList<int> TenderBids { get; internal set; }
        public int OutsideLow { get; internal set; }
        public int OutsideHigh { get; internal set; }
        public int OutsideStep { get; internal set; }

        /// <summary>The conflict score (spec 041 §3.9): your share of a work's benefit at or over <see cref="ShareHigh"/> adds <see cref="PointsHigh"/>, over <see cref="ShareMid"/> adds <see cref="PointsMid"/>.</summary>
        public int ShareHigh { get; internal set; }
        public int ShareMid { get; internal set; }
        public int PointsHigh { get; internal set; }
        public int PointsMid { get; internal set; }

        /// <summary>Widening the town plan onto your own parcel, and a tender your firm wins.</summary>
        public int WidenPoints { get; internal set; }
        public int TenderWinPoints { get; internal set; }

        /// <summary>At each close the score fades this much; over <see cref="Threshold"/> a close can bring a scandal at (score − threshold) per cent; the score is capped; a scandal takes this off approval; over <see cref="InquiryAbove"/> a district inquiry holds the next grant.</summary>
        public int Fade { get; internal set; }
        public int Threshold { get; internal set; }
        public int Cap { get; internal set; }
        public int ScandalApproval { get; internal set; }
        public int InquiryAbove { get; internal set; }

        /// <summary>A protest under a hostile council (spec 041 §3.10): every household's happiness is lower by this while any runs, for at most <see cref="ProtestCloses"/> closes.</summary>
        public int ProtestHappiness { get; internal set; }
        public int ProtestCloses { get; internal set; }

        /// <summary>The three rival styles, in the order of spec 041 §3.5's table.</summary>
        public IReadOnlyList<RivalChairDef> Rivals { get; internal set; }
    }

    /// <summary>One rival chair (spec 041 §3.5): a fixed person for a style, with the taxes, policies and rules of their term.</summary>
    public sealed class RivalChairDef
    {
        public string Id { get; internal set; }
        public string Name { get; internal set; }
        public string Portrait { get; internal set; }

        /// <summary>The rates they set (house, business, market fee), or null to leave the defaults.</summary>
        public bool HasRates { get; internal set; }
        public Fixed House { get; internal set; }
        public Fixed Business { get; internal set; }
        public Fixed Fee { get; internal set; }

        /// <summary>Policies ended at once, and policies added in free slots, as <see cref="Town.PolicyId"/> numbers.</summary>
        public IReadOnlyList<int> EndPolicies { get; internal set; }
        public IReadOnlyList<int> AddPolicies { get; internal set; }

        /// <summary>Whether they borrow for a work, how many seasons of spending they keep in hand before building, and whether they pay for a festival each season.</summary>
        public bool Borrows { get; internal set; }
        public int ReserveSeasons { get; internal set; }
        public bool Festivals { get; internal set; }
    }
}
