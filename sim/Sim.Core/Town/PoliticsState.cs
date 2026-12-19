using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>The highway junction's progress (spec 040 §3.5).</summary>
    public enum JunctionStatus
    {
        None = 0,
        Building = 1,
        Built = 2,
    }

    /// <summary>Lots you hold in one of the town's bonds, bought together: <see cref="Since"/> is the sim time its coupon last paid (spec 040 §3.7).</summary>
    public sealed class BondLot
    {
        public long DebtId { get; internal set; }
        public int Lots { get; internal set; }
        public long Since { get; internal set; }
    }

    /// <summary>What a poll decided (spec 041 §3.2).</summary>
    public enum PollResult
    {
        Lost = 0,
        Hostile = 1,
        Neutral = 2,
        Supportive = 3,
    }

    /// <summary>One close the report card reads: the rates it billed at and <em>Jobs in town</em> (spec 041 §3.1, G16, G18).</summary>
    public sealed class ClosePoint
    {
        public long Period { get; internal set; }
        public Fixed House { get; internal set; }
        public Fixed Business { get; internal set; }
        public Fixed Market { get; internal set; }
        public int JobsPercent { get; internal set; }

        internal void WriteTo(IStateWriter h) { h.WriteLong(Period); h.WriteFixed(House); h.WriteFixed(Business); h.WriteFixed(Market); h.WriteInt(JobsPercent); }
        internal static ClosePoint ReadFrom(SaveReader r) { return new ClosePoint { Period = r.ReadLong(), House = r.ReadFixed(), Business = r.ReadFixed(), Market = r.ReadFixed(), JobsPercent = r.ReadInt() }; }
    }

    /// <summary>
    /// A poll's count, fixed at the close (spec 041 §3.3): each report-card line in points, the swing, the share and the result. It waits to be seen; the result takes effect when it is.
    /// </summary>
    public sealed class PollRecord
    {
        public long Close { get; internal set; }

        /// <summary>The closes the card read (up to 4; since the Town, G18).</summary>
        public int Closes { get; internal set; }
        public int Approval { get; internal set; }
        public int JobsPercent { get; internal set; }
        public Fixed HouseAverage { get; internal set; }
        public Fixed BusinessAverage { get; internal set; }
        public Fixed MarketAverage { get; internal set; }
        public int Jobs { get; internal set; }
        public int House { get; internal set; }
        public int Business { get; internal set; }
        public int Fee { get; internal set; }
        public int Bonus { get; internal set; }
        public int Depts { get; internal set; }
        public int Scandals { get; internal set; }
        public int Swing { get; internal set; }
        public int Share { get; internal set; }
        public PollResult Result { get; internal set; }

        /// <summary>Who held the chair at the poll (−1 you, else the rival's style) and who holds it after a lost poll (−1 you).</summary>
        public int Chair { get; internal set; } = -1;
        public int Rival { get; internal set; } = -1;

        /// <summary>A poll held under a rival (spec 041 §3.7): the rival's share before the swing and what your employer reputation above 50 adds.</summary>
        public int RivalShare { get; internal set; }
        public int Reputation { get; internal set; }

        /// <summary>Approval and the card's lines, before the swing and the clamp.</summary>
        public int Before { get { return Approval + Jobs + House + Business + Fee + Bonus + Depts + Scandals; } }

        internal PollRecord Clone() { return (PollRecord)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Close); h.WriteInt(Closes); h.WriteInt(Approval); h.WriteInt(JobsPercent); h.WriteFixed(HouseAverage); h.WriteFixed(BusinessAverage); h.WriteFixed(MarketAverage);
            h.WriteInt(Jobs); h.WriteInt(House); h.WriteInt(Business); h.WriteInt(Fee); h.WriteInt(Bonus); h.WriteInt(Depts); h.WriteInt(Scandals); h.WriteInt(Swing); h.WriteInt(Share); h.WriteInt((int)Result);
            h.WriteInt(Chair); h.WriteInt(Rival); h.WriteInt(RivalShare); h.WriteInt(Reputation);
        }

        internal static PollRecord ReadFrom(SaveReader r)
        {
            return new PollRecord
            {
                Close = r.ReadLong(), Closes = r.ReadInt(), Approval = r.ReadInt(), JobsPercent = r.ReadInt(), HouseAverage = r.ReadFixed(), BusinessAverage = r.ReadFixed(), MarketAverage = r.ReadFixed(),
                Jobs = r.ReadInt(), House = r.ReadInt(), Business = r.ReadInt(), Fee = r.ReadInt(), Bonus = r.ReadInt(), Depts = r.ReadInt(), Scandals = r.ReadInt(), Swing = r.ReadInt(), Share = r.ReadInt(), Result = (PollResult)r.ReadInt(),
                Chair = r.ReadInt(), Rival = r.ReadInt(), RivalShare = r.ReadInt(), Reputation = r.ReadInt(),
            };
        }
    }

    /// <summary>
    /// What the Town's politics keep (save schema 35, Sprint 44): the highway junction now; the poll, the chair and the rival (spec 041) join it.
    /// Hashed once any of it is used, so a town that never reaches the Town hashes as before.
    /// </summary>
    public sealed class PoliticsState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 35;

        /// <summary>The save schema that added the conflict score, scandals, the held grant and the unseen scandal (spec 041 §3.9, Sprint 45).</summary>
        public const int ConflictSchema = 36;

        public JunctionStatus Junction { get; internal set; }
        public long JunctionJobId { get; internal set; }
        public long JunctionStartedAt { get; internal set; }
        public long JunctionReadyAt { get; internal set; }

        /// <summary>What the town paid for it, indexed at the press.</summary>
        public long JunctionCost { get; internal set; }

        /// <summary>Your lots in the town's bonds (spec 040 §3.7), oldest first.</summary>
        public List<BondLot> Lots { get; internal set; } = new List<BondLot>();

        /// <summary>The sim time the Town formed (seen at the first hour after it), or −1.</summary>
        public long TownFormedAt { get; internal set; } = -1;

        /// <summary>The close the next poll is held at (sim time), or 0 before the Town; the poll's number so far; and the day the last poll's day was (a day count), or −1.</summary>
        public long NextPoll { get; internal set; }
        public int Polls { get; internal set; }
        public long LastPollDay { get; internal set; } = -1;

        /// <summary>The conduct's first hour was announced for the poll at <see cref="NextPoll"/>.</summary>
        public bool ConductAnnounced { get; internal set; }

        /// <summary>The council's mood from the last count seen (neutral until the first), and the regional grant left of a supportive term (indexed coins).</summary>
        public CouncilMood Mood { get; internal set; } = CouncilMood.Neutral;
        public long GrantLeft { get; internal set; }

        /// <summary>The closes the report card reads, oldest first.</summary>
        public List<ClosePoint> History { get; internal set; } = new List<ClosePoint>();

        /// <summary>Who holds the chair: −1 you, else the rival's style (an index of the content's rivals); since when you lost it (sim time); the rival's shares at the last closes (without the swing); a motion filed, taking the chair at the next close; when the rival last started a plan item (−1 never).</summary>
        public int Rival { get; internal set; } = -1;
        public long OutSince { get; internal set; }
        public List<int> Shares { get; internal set; } = new List<int>();
        public bool Motion { get; internal set; }
        public long LastStart { get; internal set; } = -1;

        /// <summary>
        /// The conflict score 0–100 (spec 041 §3.9); the scandals this term (each costs the report card); closes passed since the scandal was last rolled; the grant held by an inquiry, and whether
        /// the next close's grant is to be held; and a scandal's newspaper card waiting to be seen (the score it broke at, whether an inquiry followed).
        /// </summary>
        public int Conflict { get; internal set; }
        public int TermScandals { get; internal set; }
        public int ClosesToRoll { get; internal set; }
        public long HeldGrant { get; internal set; }
        public bool HoldNextGrant { get; internal set; }
        public bool ScandalUnseen { get; internal set; }
        public int ScandalScore { get; internal set; }
        public bool ScandalInquiry { get; internal set; }

        /// <summary>The Monsoon revision's changes waiting for the council's vote (spec 041 §3.10), by department; −1 for no change (save schema 36).</summary>
        public long[] Staged { get; internal set; } = NewStaged();

        private static long[] NewStaged() { var a = new long[TreasuryState.Departments]; for (int i = 0; i < a.Length; i++) a[i] = -1; return a; }

        public bool HasStaged { get { foreach (long v in Staged) if (v >= 0) return true; return false; } }

        internal bool ConflictDefault { get { return !HasStaged && Conflict == 0 && TermScandals == 0 && ClosesToRoll == 0 && HeldGrant == 0 && !HoldNextGrant && !ScandalUnseen && ScandalScore == 0 && !ScandalInquiry; } }

        /// <summary>The count waiting to be seen, and the last count seen.</summary>
        public PollRecord Pending { get; internal set; }
        public PollRecord Last { get; internal set; }

        internal bool IsDefault
        {
            get
            {
                return Junction == JunctionStatus.None && Lots.Count == 0 && TownFormedAt < 0 && NextPoll == 0 && Polls == 0 && Mood == CouncilMood.Neutral && GrantLeft == 0 && History.Count == 0 && Pending == null && Last == null && Rival == -1 && OutSince == 0 && Shares.Count == 0 && !Motion && LastStart == -1 && ConflictDefault;
            }
        }

        internal PoliticsState Clone()
        {
            var c = (PoliticsState)MemberwiseClone();
            c.Lots = Lots.ConvertAll(l => new BondLot { DebtId = l.DebtId, Lots = l.Lots, Since = l.Since });
            c.History = History.ConvertAll(x => new ClosePoint { Period = x.Period, House = x.House, Business = x.Business, Market = x.Market, JobsPercent = x.JobsPercent });
            c.Shares = new List<int>(Shares);
            c.Staged = (long[])Staged.Clone();
            c.Pending = Pending?.Clone();
            c.Last = Last?.Clone();
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Junction);
            h.WriteLong(JunctionJobId);
            h.WriteLong(JunctionStartedAt);
            h.WriteLong(JunctionReadyAt);
            h.WriteLong(JunctionCost);
            h.WriteInt(Lots.Count);
            foreach (BondLot l in Lots) { h.WriteLong(l.DebtId); h.WriteInt(l.Lots); h.WriteLong(l.Since); }
            h.WriteLong(TownFormedAt); h.WriteLong(NextPoll); h.WriteInt(Polls); h.WriteLong(LastPollDay); h.WriteBool(ConductAnnounced); h.WriteInt((int)Mood); h.WriteLong(GrantLeft);
            h.WriteInt(History.Count);
            foreach (ClosePoint x in History) x.WriteTo(h);
            h.WriteBool(Pending != null);
            Pending?.WriteTo(h);
            h.WriteBool(Last != null);
            Last?.WriteTo(h);
            h.WriteInt(Rival); h.WriteLong(OutSince); h.WriteBool(Motion); h.WriteLong(LastStart);
            h.WriteInt(Shares.Count);
            foreach (int x in Shares) h.WriteInt(x);
            if (h.Hashing ? !ConflictDefault : !(h is SaveWriter w && w.Schema < ConflictSchema)) // schema 36: hashed once a score, a scandal or a held grant exists
            {
                h.WriteInt(Conflict); h.WriteInt(TermScandals); h.WriteInt(ClosesToRoll); h.WriteLong(HeldGrant); h.WriteBool(HoldNextGrant);
                h.WriteBool(ScandalUnseen); h.WriteInt(ScandalScore); h.WriteBool(ScandalInquiry);
                foreach (long v in Staged) h.WriteLong(v);
            }
        }

        internal static PoliticsState ReadFrom(SaveReader r)
        {
            var p = new PoliticsState { Junction = (JunctionStatus)r.ReadInt(), JunctionJobId = r.ReadLong(), JunctionStartedAt = r.ReadLong(), JunctionReadyAt = r.ReadLong(), JunctionCost = r.ReadLong() };
            for (int i = 0, n = r.ReadCount(); i < n; i++) p.Lots.Add(new BondLot { DebtId = r.ReadLong(), Lots = r.ReadInt(), Since = r.ReadLong() });
            p.TownFormedAt = r.ReadLong(); p.NextPoll = r.ReadLong(); p.Polls = r.ReadInt(); p.LastPollDay = r.ReadLong(); p.ConductAnnounced = r.ReadBool(); p.Mood = (CouncilMood)r.ReadInt(); p.GrantLeft = r.ReadLong();
            for (int i = 0, n = r.ReadCount(); i < n; i++) p.History.Add(ClosePoint.ReadFrom(r));
            if (r.ReadBool()) p.Pending = PollRecord.ReadFrom(r);
            if (r.ReadBool()) p.Last = PollRecord.ReadFrom(r);
            p.Rival = r.ReadInt(); p.OutSince = r.ReadLong(); p.Motion = r.ReadBool(); p.LastStart = r.ReadLong();
            for (int i = 0, n = r.ReadCount(); i < n; i++) p.Shares.Add(r.ReadInt());
            if (r.Schema >= ConflictSchema)
            {
                p.Conflict = r.ReadInt(); p.TermScandals = r.ReadInt(); p.ClosesToRoll = r.ReadInt(); p.HeldGrant = r.ReadLong(); p.HoldNextGrant = r.ReadBool();
                p.ScandalUnseen = r.ReadBool(); p.ScandalScore = r.ReadInt(); p.ScandalInquiry = r.ReadBool();
                for (int i = 0; i < p.Staged.Length; i++) p.Staged[i] = r.ReadLong();
            }
            return p;
        }
    }
}
