using System.Collections.Generic;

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
    }
}
