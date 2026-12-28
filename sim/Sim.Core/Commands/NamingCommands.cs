using Sim.Core.Farm;
using Sim.Core.Finance;

namespace Sim.Core.Commands
{
    /// <summary>
    /// Names the founder and the town from the naming card (spec 034 §3.1): free, once; his family name too, or none (spec 048 §3.7). The names are tidied first. That the town's name differs
    /// from the other town's is the app's check (the other town is another save), made before the command.
    /// </summary>
    public sealed class NameTown : TimedCommand
    {
        public string Founder { get; }
        public string Town { get; }

        public string Family { get; }

        public NameTown(long at, string founder, string town, string family = null) : base(at) { Founder = founder; Town = town; Family = family; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.State.Farm == null || sim.Config.Game.Naming == null) return CommandResult.Reject(RejectReason.InvalidArgument);
            FounderState s = sim.State.Farm.Founder;
            if (s.Name != null) return CommandResult.Reject(RejectReason.AlreadyNamed);
            string founder = NamingRules.Tidy(Founder), town = NamingRules.Tidy(Town), family = NamingRules.Tidy(Family);
            if (NamingRules.Check(sim.Config.Game.Naming, founder) != NameProblem.None || NamingRules.Check(sim.Config.Game.Naming, town) != NameProblem.None
                || family.Length > 0 && NamingRules.Check(sim.Config.Game.Naming, family) != NameProblem.None)
                return CommandResult.Reject(RejectReason.InvalidName);
            s.Name = founder;
            s.TownName = town;
            NamingRules.SetFamily(sim, family);
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// The founder's family name (spec 048 §3.7): asked once in a town from before there were any, or added later from <i>You and your family</i>; free, and never his paid rename.
    /// An empty one answers the card with <i>Not now</i>.
    /// </summary>
    public sealed class SetFamilyName : TimedCommand
    {
        public string Name { get; }

        public SetFamilyName(long at, string name) : base(at) { Name = name; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.State.Farm == null || sim.Config.Game.Naming == null) return CommandResult.Reject(RejectReason.InvalidArgument);
            FounderState s = sim.State.Farm.Founder;
            if (s.Name == null) return CommandResult.Reject(RejectReason.NotNamed);
            if (s.FamilyName != null) return CommandResult.Reject(RejectReason.AlreadyNamed);
            string name = NamingRules.Tidy(Name);
            if (name.Length > 0 ? NamingRules.Check(sim.Config.Game.Naming, name) != NameProblem.None : s.FamilyNameAsked) return CommandResult.Reject(RejectReason.InvalidName);
            NamingRules.SetFamily(sim, name, replacesLast: true);
            return CommandResult.Ok;
        }
    }

    /// <summary>The founder's wedding (spec 035 §3.2): the bride's name, 30,000 × the index to 5295, the ageless wife and his household.</summary>
    public sealed class Marry : TimedCommand
    {
        public string Bride { get; }

        public Marry(long at, string bride) : base(at) { Bride = bride; }

        protected override CommandResult ApplyAt(Simulation sim) { return People.FamilyRules.Marry(sim, Bride); }
    }

    /// <summary>Not yet to Dadi's match (spec 035 §3.2, G1): nothing paid, the match comes again a game year later.</summary>
    public sealed class NotYet : TimedCommand
    {
        public NotYet(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim) { return People.FamilyRules.NotYet(sim); }
    }

    /// <summary>
    /// Builds the founder's next home step (spec 034 §3.3, US-290): the khaprail and the pucca paid upfront and ready after their hours, the haveli
    /// a construction project; one at a time, in order, each in its era or later.
    /// </summary>
    public sealed class UpgradeHome : TimedCommand
    {
        public UpgradeHome(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim) { return HomeRules.Order(sim); }
    }

    /// <summary>
    /// The one paid rename of the founder or the town (spec 034 §3.1): the cost × the price index from the wallet into 5290 Name changes,
    /// never on credit; then the name is set for good. The founder's one payment changes his first name, his family name or both (spec 048 §3.7).
    /// </summary>
    public sealed class Rename : TimedCommand
    {
        public bool Town { get; }
        public string Name { get; }

        /// <summary>The founder's new family name, or null to leave it; only for one who has one (the first is free).</summary>
        public string Family { get; }

        public Rename(long at, bool town, string name, string family = null) : base(at) { Town = town; Name = name; Family = family; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.State.Farm == null || sim.Config.Game.Naming == null) return CommandResult.Reject(RejectReason.InvalidArgument);
            FounderState s = sim.State.Farm.Founder;
            if (s.Name == null) return CommandResult.Reject(RejectReason.NotNamed);
            if (Town ? s.TownRenameUsed : s.RenameUsed) return CommandResult.Reject(RejectReason.RenameUsed);
            string name = NamingRules.Tidy(Name), family = Family == null ? null : NamingRules.Tidy(Family);
            if (NamingRules.Check(sim.Config.Game.Naming, name) != NameProblem.None) return CommandResult.Reject(RejectReason.InvalidName);
            if (family != null && (Town || s.FamilyName == null || NamingRules.Check(sim.Config.Game.Naming, family) != NameProblem.None)) return CommandResult.Reject(RejectReason.InvalidName);
            long cost = NamingRules.RenameCost(sim, Town);
            if (!sim.State.Ledger.CanAfford(cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            if (cost > 0)
                sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, Town ? "ledger.renameTown" : "ledger.renameFounder", "founder",
                    new Posting(Account.NameChanges, cost), new Posting(Account.Cash, -cost));
            if (Town) { s.TownName = name; s.TownRenameUsed = true; }
            else { s.Name = name; s.FamilyName = family ?? s.FamilyName; s.RenameUsed = true; }
            return CommandResult.Ok;
        }
    }

    /// <summary>The wish for a child, on or off (spec 035 §3.5).</summary>
    public sealed class SetWantChild : TimedCommand
    {
        public bool On { get; }

        public SetWantChild(long at, bool on) : base(at) { On = on; }

        protected override CommandResult ApplyAt(Simulation sim) { return People.FamilyRules.SetWantChild(sim, On); }
    }

    /// <summary>Names one of the founder's own children from the birth's card (spec 035 §3.7): free, once.</summary>
    public sealed class NameChild : TimedCommand
    {
        public long ChildId { get; }
        public string Name { get; }

        public NameChild(long at, long childId, string name) : base(at) { ChildId = childId; Name = name; }

        protected override CommandResult ApplyAt(Simulation sim) { return People.FamilyRules.NameChild(sim, ChildId, Name); }
    }

    /// <summary>A family member's work (spec 035 §3.3, §3.6): the wife on our fields or at home, a grown member on our fields or outside.</summary>
    public sealed class SetFamilyWork : TimedCommand
    {
        public long CitizenId { get; }
        public People.FamilyWork Work { get; }

        public SetFamilyWork(long at, long citizenId, People.FamilyWork work) : base(at) { CitizenId = citizenId; Work = work; }

        protected override CommandResult ApplyAt(Simulation sim) { return People.FamilyRules.SetFamilyWork(sim, CitizenId, Work); }
    }

    /// <summary>A grown child's match answered (spec 035 §3.6): Hold the wedding (yes) or Not yet.</summary>
    public sealed class AnswerMatch : TimedCommand
    {
        public long CitizenId { get; }
        public bool Yes { get; }

        public AnswerMatch(long at, long citizenId, bool yes) : base(at) { CitizenId = citizenId; Yes = yes; }

        protected override CommandResult ApplyAt(Simulation sim) { return People.FamilyRules.AnswerMatch(sim, CitizenId, Yes); }
    }
}
