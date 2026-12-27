using Sim.Core.Maths;

namespace Sim.Core.Events
{
    /// <summary>The Township arrived and the treasury opened with the district's start-up grant (spec 021 §3.1).</summary>
    public sealed class TreasuryOpened : SimEvent
    {
        public long Grant { get; }

        public TreasuryOpened(long simTime, long grant) : base(simTime) { Grant = grant; }

        protected override string Describe() { return "TreasuryOpened(grant=" + Grant + ")"; }
    }

    /// <summary>A close's grants (spec 021 §3.3): what was paid untied and tied, and the tied part withheld (no staffed clinic).</summary>
    public sealed class GrantPaid : SimEvent
    {
        public long Untied { get; }
        public long Tied { get; }
        public long TiedWithheld { get; }

        public GrantPaid(long simTime, long untied, long tied, long tiedWithheld) : base(simTime)
        {
            Untied = untied;
            Tied = tied;
            TiedWithheld = tiedWithheld;
        }

        protected override string Describe() { return "GrantPaid(untied=" + Untied + ", tied=" + Tied + ", withheld=" + TiedWithheld + ")"; }
    }

    /// <summary>A department was paid at the close (spec 021 §3.4); <see cref="InPass2"/> when some of it came after every department's budget.</summary>
    public sealed class DepartmentPaid : SimEvent
    {
        public int Department { get; }
        public long Paid { get; }
        public long Needs { get; }
        public bool InPass2 { get; }

        public DepartmentPaid(long simTime, int department, long paid, long needs, bool inPass2) : base(simTime)
        {
            Department = department;
            Paid = paid;
            Needs = needs;
            InPass2 = inPass2;
        }

        protected override string Describe() { return "DepartmentPaid(dept=" + Department + ", paid=" + Paid + ", needs=" + Needs + ", pass2=" + InPass2 + ")"; }
    }

    /// <summary>A department couldn't be paid in full at the close; the shortfall is not carried (spec 021 §3.4).</summary>
    public sealed class DepartmentUnpaid : SimEvent
    {
        public int Department { get; }
        public long Amount { get; }

        public DepartmentUnpaid(long simTime, int department, long amount) : base(simTime)
        {
            Department = department;
            Amount = amount;
        }

        protected override string Describe() { return "DepartmentUnpaid(dept=" + Department + ", amount=" + Amount + ")"; }
    }

    /// <summary>A department's service moved at the close (spec 021 §3.5).</summary>
    public sealed class ConditionChanged : SimEvent
    {
        public int Department { get; }
        public Fixed From { get; }
        public Fixed To { get; }

        public ConditionChanged(long simTime, int department, Fixed from, Fixed to) : base(simTime)
        {
            Department = department;
            From = from;
            To = to;
        }

        protected override string Describe() { return "ConditionChanged(dept=" + Department + ", from=" + From + ", to=" + To + ")"; }
    }

    /// <summary>The founder gave to the town (spec 021 §3.8).</summary>
    public sealed class GiftGiven : SimEvent
    {
        public long Amount { get; }

        public GiftGiven(long simTime, long amount) : base(simTime) { Amount = amount; }

        protected override string Describe() { return "GiftGiven(amount=" + Amount + ")"; }
    }

    /// <summary>The treasury commissioned a capital work (spec 021 §3.7).</summary>
    public sealed class WorksCommissioned : SimEvent
    {
        public string WorkId { get; }
        public long Cost { get; }

        public WorksCommissioned(long simTime, string workId, long cost) : base(simTime)
        {
            WorkId = workId;
            Cost = cost;
        }

        protected override string Describe() { return "WorksCommissioned(work=" + WorkId + ", cost=" + Cost + ")"; }
    }

    /// <summary>A budget window opened (spec 021 §3.6): the set window at the opening and each Spring close, the revision at Monsoon.</summary>
    public sealed class BudgetWindowOpened : SimEvent
    {
        public bool Revision { get; }

        public BudgetWindowOpened(long simTime, bool revision) : base(simTime) { Revision = revision; }

        protected override string Describe() { return "BudgetWindowOpened(revision=" + Revision + ")"; }
    }

    /// <summary>The player changed a department's budget in an open window (spec 021 §3.6).</summary>
    public sealed class BudgetSet : SimEvent
    {
        public int Department { get; }
        public long Amount { get; }

        public BudgetSet(long simTime, int department, long amount) : base(simTime)
        {
            Department = department;
            Amount = amount;
        }

        protected override string Describe() { return "BudgetSet(dept=" + Department + ", amount=" + Amount + ")"; }
    }

    /// <summary>The player took the proposal as it stands, closing the window (spec 021 §3.6).</summary>
    public sealed class BudgetAccepted : SimEvent
    {
        public BudgetAccepted(long simTime) : base(simTime) { }

        protected override string Describe() { return "BudgetAccepted"; }
    }

    /// <summary>On a season's last day the close would leave a department unpaid (spec 021 §3.11).</summary>
    public sealed class TreasuryShortAhead : SimEvent
    {
        public long Short { get; }
        public int FirstUnpaid { get; }

        public TreasuryShortAhead(long simTime, long @short, int firstUnpaid) : base(simTime)
        {
            Short = @short;
            FirstUnpaid = firstUnpaid;
        }

        protected override string Describe() { return "TreasuryShortAhead(short=" + Short + ", first=" + FirstUnpaid + ")"; }
    }

    /// <summary>A tax was billed at the close (spec 022 §3.8): what was billed and what the office collected (and the payer paid or owes).</summary>
    public sealed class TaxBilled : SimEvent
    {
        public int Tax { get; }
        public string Payer { get; }
        public long Billed { get; }
        public long Collected { get; }

        public TaxBilled(long simTime, int tax, string payer, long billed, long collected) : base(simTime)
        {
            Tax = tax;
            Payer = payer;
            Billed = billed;
            Collected = collected;
        }

        protected override string Describe() { return "TaxBilled(tax=" + Tax + ", payer=" + Payer + ", billed=" + Billed + ", collected=" + Collected + ")"; }
    }

    /// <summary>A payer couldn't pay all it owed the town at the close: the rest is carried and paid first at the next one (spec 022 §3.1).</summary>
    public sealed class TaxOwed : SimEvent
    {
        public string Payer { get; }
        public long Amount { get; }

        public TaxOwed(long simTime, string payer, long amount) : base(simTime)
        {
            Payer = payer;
            Amount = amount;
        }

        protected override string Describe() { return "TaxOwed(payer=" + Payer + ", amount=" + Amount + ")"; }
    }

    /// <summary>A rate above the council's new ceiling was lowered to it from the next season (spec 040 §3.8).</summary>
    public sealed class TaxRateCapped : SimEvent
    {
        public int Tax { get; }
        public Fixed From { get; }
        public Fixed To { get; }

        public TaxRateCapped(long simTime, int tax, Fixed from, Fixed to) : base(simTime)
        {
            Tax = tax;
            From = from;
            To = to;
        }

        protected override string Describe() { return "TaxRateCapped tax=" + Tax + " from=" + From + " to=" + To; }
    }

    /// <summary>A tax rate was set for the next season, or the pending one undone (spec 022 §3.4).</summary>
    public sealed class TaxRateSet : SimEvent
    {
        public int Tax { get; }
        public Fixed From { get; }
        public Fixed To { get; }

        public TaxRateSet(long simTime, int tax, Fixed from, Fixed to) : base(simTime)
        {
            Tax = tax;
            From = from;
            To = to;
        }

        protected override string Describe() { return "TaxRateSet(tax=" + Tax + ", from=" + From + ", to=" + To + ")"; }
    }

    /// <summary>A policy was enacted (spec 022 §3.6).</summary>
    public sealed class PolicyEnacted : SimEvent
    {
        public int Policy { get; }
        public PolicyEnacted(long simTime, int policy) : base(simTime) { Policy = policy; }
        protected override string Describe() { return "PolicyEnacted(policy=" + Policy + ")"; }
    }

    /// <summary>A policy was repealed: it ends at the next close (spec 022 §3.6).</summary>
    public sealed class PolicyRepealed : SimEvent
    {
        public int Policy { get; }
        public PolicyRepealed(long simTime, int policy) : base(simTime) { Policy = policy; }
        protected override string Describe() { return "PolicyRepealed(policy=" + Policy + ")"; }
    }

    /// <summary>A policy's lag is over and its effect has begun (spec 022 §3.6).</summary>
    public sealed class PolicyStarted : SimEvent
    {
        public int Policy { get; }
        public PolicyStarted(long simTime, int policy) : base(simTime) { Policy = policy; }
        protected override string Describe() { return "PolicyStarted(policy=" + Policy + ")"; }
    }

    /// <summary>The close couldn't pay a policy in full: it is paused for the season (spec 022 §3.6).</summary>
    public sealed class PolicyPaused : SimEvent
    {
        public int Policy { get; }
        public PolicyPaused(long simTime, int policy) : base(simTime) { Policy = policy; }
        protected override string Describe() { return "PolicyPaused(policy=" + Policy + ")"; }
    }

    /// <summary>A small business grant came to nothing: spent, no shop (spec 022 §3.5).</summary>
    public sealed class GrantWasted : SimEvent
    {
        public GrantWasted(long simTime) : base(simTime) { }
        protected override string Describe() { return "GrantWasted()"; }
    }

    /// <summary>A small business grant helped a newcomer open a shop (spec 022 §3.5).</summary>
    public sealed class GrantOpenedShop : SimEvent
    {
        public GrantOpenedShop(long simTime) : base(simTime) { }
        protected override string Describe() { return "GrantOpenedShop()"; }
    }

    /// <summary>The council borrowed for a work (spec 040 §3.1).</summary>
    public sealed class TownBorrowed : SimEvent
    {
        public bool Bond { get; }
        public long Amount { get; }
        public TownBorrowed(long simTime, bool bond, long amount) : base(simTime) { Bond = bond; Amount = amount; }

        protected override string Describe() { return "TownBorrowed " + (Bond ? "bond " : "loan ") + Amount; }
    }

    /// <summary>A close paid the town's debts: interest, loan principal and the bond's set-aside (spec 040 §3.4).</summary>
    public sealed class TownDebtPaid : SimEvent
    {
        public long Amount { get; }
        public TownDebtPaid(long simTime, long amount) : base(simTime) { Amount = amount; }

        protected override string Describe() { return "TownDebtPaid " + Amount; }
    }

    /// <summary>The town could not pay its debts and the district paid the rest (spec 040 §3.4).</summary>
    public sealed class DistrictAdvanced : SimEvent
    {
        public long Amount { get; }
        public DistrictAdvanced(long simTime, long amount) : base(simTime) { Amount = amount; }

        protected override string Describe() { return "DistrictAdvanced " + Amount; }
    }

    /// <summary>A bond fell due and was repaid from what was set aside (spec 040 §3.1).</summary>
    public sealed class TownBondRedeemed : SimEvent
    {
        public long Amount { get; }
        public TownBondRedeemed(long simTime, long amount) : base(simTime) { Amount = amount; }

        protected override string Describe() { return "TownBondRedeemed " + Amount; }
    }

    /// <summary>The council's credit grade moved at a close (spec 040 §3.3).</summary>
    public sealed class RatingChanged : SimEvent
    {
        public int From { get; }
        public int To { get; }
        public RatingChanged(long simTime, int from, int to) : base(simTime) { From = from; To = to; }

        protected override string Describe() { return "RatingChanged " + From + " " + To; }
    }

    /// <summary>The district held its grant back: the town holds more than a year's income (spec 040 G10).</summary>
    public sealed class GrantWaited : SimEvent
    {
        public long Amount { get; }
        public GrantWaited(long simTime, long amount) : base(simTime) { Amount = amount; }

        protected override string Describe() { return "GrantWaited " + Amount; }
    }

    /// <summary>The coupon your lots of the town's bonds paid at a close, and the face value of any that matured (spec 040 §3.7).</summary>
    public sealed class YourBondPaid : SimEvent
    {
        public long Coupon { get; }
        public long Principal { get; }
        public YourBondPaid(long simTime, long coupon, long principal) : base(simTime) { Coupon = coupon; Principal = principal; }

        protected override string Describe() { return "YourBondPaid " + Coupon + " " + Principal; }
    }

    /// <summary>The code of conduct began: the poll is held at the close (spec 041 §3.3).</summary>
    public sealed class ConductStarted : SimEvent
    {
        public long CloseAt { get; }
        public ConductStarted(long simTime, long closeAt) : base(simTime) { CloseAt = closeAt; }

        protected override string Describe() { return "ConductStarted " + CloseAt; }
    }

    /// <summary>A poll was held at the close: the share is fixed and waits to be seen (spec 041 §3.3).</summary>
    public sealed class VoteCounted : SimEvent
    {
        public int Share { get; }
        public int Result { get; }
        public int Poll { get; }
        public VoteCounted(long simTime, int share, int result, int poll) : base(simTime) { Share = share; Result = result; Poll = poll; }

        protected override string Describe() { return "VoteCounted share=" + Share + " result=" + Result + " poll=" + Poll; }
    }

    /// <summary>The count was seen: the council's mood is set (spec 041 §3.2, §3.4).</summary>
    public sealed class MoodSet : SimEvent
    {
        public int Mood { get; }
        public int Result { get; }
        public int Share { get; }
        public MoodSet(long simTime, int mood, int result, int share) : base(simTime) { Mood = mood; Result = result; Share = share; }

        protected override string Describe() { return "MoodSet mood=" + Mood + " result=" + Result + " share=" + Share; }
    }

    /// <summary>The district's regional grant paid part of a work (spec 041 §3.4).</summary>
    public sealed class WorksGrantPaid : SimEvent
    {
        public string WorkId { get; }
        public long Amount { get; }
        public WorksGrantPaid(long simTime, string workId, long amount) : base(simTime) { WorkId = workId; Amount = amount; }

        protected override string Describe() { return "WorksGrantPaid " + WorkId + " " + Amount; }
    }

    /// <summary>The chair changed hands (spec 041 §3.5, §3.7): from and to are the rival's style, or −1 for you.</summary>
    public sealed class ChairChanged : SimEvent
    {
        public int From { get; }
        public int To { get; }
        public int Share { get; }
        public ChairChanged(long simTime, int from, int to, int share) : base(simTime) { From = from; To = to; Share = share; }

        protected override string Describe() { return "ChairChanged " + From + " -> " + To + " share=" + Share; }
    }

    /// <summary>A motion of no confidence carried at the close (spec 041 §3.7): you hold the chair again; <see cref="Rival"/> is who lost it and <see cref="Share"/> their last share.</summary>
    public sealed class MotionCarried : SimEvent
    {
        public int Rival { get; }
        public int Share { get; }
        public MotionCarried(long simTime, int rival, int share) : base(simTime) { Rival = rival; Share = share; }

        protected override string Describe() { return "MotionCarried rival=" + Rival + " share=" + Share; }
    }

    /// <summary>What the rival chair did at a close (spec 041 §3.5): rates set, policies ended and added, a plan item started (its work id) and a festival paid.</summary>
    public sealed class RivalActed : SimEvent
    {
        public int Rival { get; }
        public bool Rates { get; }
        public int Ended { get; }
        public int Added { get; }
        public string Work { get; }
        public bool Festival { get; }
        public RivalActed(long simTime, int rival, bool rates, int ended, int added, string work, bool festival) : base(simTime) { Rival = rival; Rates = rates; Ended = ended; Added = added; Work = work; Festival = festival; }

        protected override string Describe() { return "RivalActed rival=" + Rival + " rates=" + Rates + " ended=" + Ended + " added=" + Added + " work=" + Work + " festival=" + Festival; }
    }

    /// <summary>You filed the motion of no confidence: you take the chair at the next close (spec 041 §3.7).</summary>
    public sealed class MotionFiled : SimEvent
    {
        public MotionFiled(long simTime) : base(simTime) { }

        protected override string Describe() { return "MotionFiled"; }
    }

    /// <summary>A council work was tendered and your firm bid (spec 041 §3.8): the estimate, your price and the two outside bids (per cent of the estimate), and whether you won.</summary>
    public sealed class TenderDecided : SimEvent
    {
        public string WorkId { get; }
        public int Percent { get; }
        public int Outside1 { get; }
        public int Outside2 { get; }
        public bool Won { get; }
        public long Price { get; }
        public TenderDecided(long simTime, string workId, int percent, int outside1, int outside2, bool won, long price) : base(simTime) { WorkId = workId; Percent = percent; Outside1 = outside1; Outside2 = outside2; Won = won; Price = price; }

        protected override string Describe() { return "TenderDecided " + WorkId + " bid=" + Percent + " outside=" + Outside1 + "," + Outside2 + (Won ? " won " : " lost ") + Price; }
    }

    /// <summary>The conflict score moved (spec 041 §3.9): by how much, what for and where it stands.</summary>
    public sealed class ConflictChanged : SimEvent
    {
        public int Added { get; }
        public int Score { get; }
        public string Why { get; }
        public ConflictChanged(long simTime, int added, int score, string why) : base(simTime) { Added = added; Score = score; Why = why; }

        protected override string Describe() { return "ConflictChanged +" + Added + " = " + Score + " " + Why; }
    }

    /// <summary>A scandal broke at the first live moment after a close (spec 041 §3.9); an inquiry holds the next grant when the score was over the bar.</summary>
    public sealed class Scandal : SimEvent
    {
        public int ScoreBefore { get; }
        public bool Inquiry { get; }
        public Scandal(long simTime, int scoreBefore, bool inquiry) : base(simTime) { ScoreBefore = scoreBefore; Inquiry = inquiry; }

        protected override string Describe() { return "Scandal score=" + ScoreBefore + (Inquiry ? " inquiry" : ""); }
    }

    /// <summary>The district held a close's grant back, to pay it at the close after (spec 041 §3.9, ADR 0253).</summary>
    public sealed class GrantHeld : SimEvent
    {
        public long Amount { get; }
        public GrantHeld(long simTime, long amount) : base(simTime) { Amount = amount; }

        protected override string Describe() { return "GrantHeld " + Amount; }
    }

    /// <summary>The council voted on the Monsoon revision (spec 041 §3.10): the chance it had, whether it passed and how many departments' changes were put.</summary>
    public sealed class CouncilVoted : SimEvent
    {
        public int Chance { get; }
        public bool Passed { get; }
        public int Changes { get; }
        public CouncilVoted(long simTime, int chance, bool passed, int changes) : base(simTime) { Chance = chance; Passed = passed; Changes = changes; }

        protected override string Describe() { return "CouncilVoted " + Chance + (Passed ? " passed " : " failed ") + Changes; }
    }

    /// <summary>A petition nobody answered became a protest under a hostile council (spec 041 §3.10).</summary>
    public sealed class ProtestStarted : SimEvent
    {
        public int Id { get; }
        public int Topic { get; }
        public ProtestStarted(long simTime, int id, int topic) : base(simTime) { Id = id; Topic = topic; }

        protected override string Describe() { return "ProtestStarted(" + Id + ", topic " + Topic + ")"; }
    }

    /// <summary>A protest ended: its petition was answered, met, declined, or ran out its closes (spec 041 §3.10).</summary>
    public sealed class ProtestEnded : SimEvent
    {
        public int Id { get; }
        public int Topic { get; }
        public Town.PetitionStatus How { get; }
        public ProtestEnded(long simTime, int id, int topic, Town.PetitionStatus how) : base(simTime) { Id = id; Topic = topic; How = how; }

        protected override string Describe() { return "ProtestEnded(" + Id + ", topic " + Topic + ", " + How + ")"; }
    }

    /// <summary>The families paid the town their electricity and water at the close (spec 045).</summary>
    public sealed class BillsCollected : SimEvent
    {
        public long Power { get; }
        public long Water { get; }

        public BillsCollected(long simTime, long power, long water) : base(simTime) { Power = power; Water = water; }

        protected override string Describe() { return "BillsCollected(power " + Power + ", water " + Water + ")"; }
    }

    /// <summary>A town building's big repair was paid (spec 046), by <see cref="Town.RepairRules"/>' index.</summary>
    public sealed class RepairPaid : SimEvent
    {
        public int Building { get; }
        public long Price { get; }

        public RepairPaid(long simTime, int building, long price) : base(simTime) { Building = building; Price = price; }

        protected override string Describe() { return "RepairPaid(" + Town.RepairRules.Ids[Building] + ", " + Price + ")"; }
    }

    /// <summary>A due repair went unpaid and the building dropped a step (spec 046 §3.4): 1 worn, 2 worn out.</summary>
    public sealed class RepairMissed : SimEvent
    {
        public int Building { get; }
        public int Step { get; }

        public RepairMissed(long simTime, int building, int step) : base(simTime) { Building = building; Step = step; }

        protected override string Describe() { return "RepairMissed(" + Town.RepairRules.Ids[Building] + ", step " + Step + ")"; }
    }

    /// <summary>The repair's day is over: the building is in good order.</summary>
    public sealed class RepairDone : SimEvent
    {
        public int Building { get; }

        public RepairDone(long simTime, int building) : base(simTime) { Building = building; }

        protected override string Describe() { return "RepairDone(" + Town.RepairRules.Ids[Building] + ")"; }
    }
}
