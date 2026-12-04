using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.Finance;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>Spec 034 §3.1 (US-288): the founder's and the town's names.</summary>
    public class NamingTests
    {
        private static Simulation Fresh() { return Start(); }

        // AC-1: the naming card names both, free, once; the names are tidied.
        [Test]
        public void NewTownNamed()
        {
            Simulation sim = Fresh();
            Assert.That(NamingRules.Named(sim), Is.False, "a new town has no names until the card is answered");
            long cash = sim.State.Ledger.Cash;
            Ok(sim, new NameTown(sim.State.Clock.SimTime, "  ravi ", "kesarpur"));
            Assert.That((sim.State.Farm.Founder.Name, sim.State.Farm.Founder.TownName), Is.EqualTo(("Ravi", "Kesarpur")));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash), "free");
            Assert.That(sim.Execute(new NameTown(sim.State.Clock.SimTime, "Mohan", "Neelgaon")).Reason, Is.EqualTo(RejectReason.AlreadyNamed));
        }

        // AC-2: the rules, with each reason.
        [Test]
        public void Rules()
        {
            Assert.That(NamingRules.Tidy("  ravi  kumar "), Is.EqualTo("Ravi kumar"));
            Assert.That(NamingRules.Tidy("\tamla\n ghat"), Is.EqualTo("Amla ghat"));
            Assert.That(NamingRules.Check(2, 16, "Ravi kumar"), Is.EqualTo(NameProblem.None));
            Assert.That(NamingRules.Check(2, 16, "Zoë D'Souza-Rao."), Is.EqualTo(NameProblem.None), "accents, apostrophe, hyphen and period");
            Assert.That(NamingRules.Check(2, 16, "R"), Is.EqualTo(NameProblem.Length), "1 character");
            Assert.That(NamingRules.Check(2, 16, "Abcdefghijklmnopq"), Is.EqualTo(NameProblem.Length), "17 characters");
            Assert.That(NamingRules.Check(2, 16, "Abcdefghijklmnop"), Is.EqualTo(NameProblem.None), "16 characters");
            Assert.That(NamingRules.Check(2, 16, "Ravi2"), Is.EqualTo(NameProblem.Letters), "a digit");
            Assert.That(NamingRules.Check(2, 16, "Ravi \U0001F600"), Is.EqualTo(NameProblem.Letters), "an emoji");
            Assert.That(NamingRules.Check(2, 16, "रवि"), Is.EqualTo(NameProblem.Letters), "not a Latin letter: the fonts draw none");
            Assert.That(NamingRules.Check(2, 16, "-Ravi"), Is.EqualTo(NameProblem.Letters), "starts with a letter");
            Assert.That(NamingRules.SameName("Kesarpur", " kesarpur"), Is.True);
            Assert.That(NamingRules.SameName("Kesarpur", "Neelgaon"), Is.False);
            Simulation sim = Fresh();
            Assert.That(sim.Execute(new NameTown(sim.State.Clock.SimTime, "Ravi", "K")).Reason, Is.EqualTo(RejectReason.InvalidName));
            Assert.That(NamingRules.Named(sim), Is.False, "nothing set by a refusal");
        }

        // AC-4: one paid rename of each, at the cost × the price index, into 5290; then set for good; never on credit.
        [Test]
        public void RenameOnce()
        {
            Simulation sim = Fresh();
            long t = sim.State.Clock.SimTime;
            Assert.That(sim.Execute(new Rename(t, false, "Mohan")).Reason, Is.EqualTo(RejectReason.NotNamed));
            Ok(sim, new NameTown(t, "Ravi", "Kesarpur"));
            long cash = sim.State.Ledger.Cash, cost = Market.MarketRules.Indexed(sim, sim.Config.Game.Naming.FounderRenameCost);
            Assert.That(cost, Is.EqualTo(NamingRules.RenameCost(sim, false)));
            Assert.That(sim.Config.Game.Naming.FounderRenameCost, Is.EqualTo(5_000_00));
            Ok(sim, new Rename(t, false, "mohan"));
            Assert.That(sim.State.Farm.Founder.Name, Is.EqualTo("Mohan"));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - cost));
            Assert.That(sim.State.Ledger.Balance(Account.NameChanges), Is.EqualTo(cost));
            Assert.That(sim.Execute(new Rename(t, false, "Ravi")).Reason, Is.EqualTo(RejectReason.RenameUsed), "once");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);

            // The town's: with too little cash it is refused, never on credit.
            long townCost = NamingRules.RenameCost(sim, true);
            Assert.That(sim.Config.Game.Naming.TownRenameCost, Is.EqualTo(20_000_00));
            sim.State.Ledger.Post(t, sim.Period, "test", "test", new Posting(Account.LivingCosts, sim.State.Ledger.Cash - townCost + 1), new Posting(Account.Cash, -(sim.State.Ledger.Cash - townCost + 1)));
            Assert.That(sim.Execute(new Rename(t, true, "Neelgaon")).Reason, Is.EqualTo(RejectReason.InsufficientFunds));
            Assert.That(sim.State.Farm.Founder.TownName, Is.EqualTo("Kesarpur"));
            sim.State.Ledger.Post(t, sim.Period, "test", "test", new Posting(Account.Cash, 1), new Posting(Account.Sales, -1));
            Ok(sim, new Rename(t, true, "Neelgaon"));
            Assert.That((sim.State.Farm.Founder.TownName, sim.State.Farm.Founder.TownRenameUsed, sim.State.Ledger.Cash), Is.EqualTo(("Neelgaon", true, 0L)));
            Assert.That(sim.Execute(new Rename(t, true, "Kesarpur")).Reason, Is.EqualTo(RejectReason.RenameUsed));
        }

        // AC-5: an unnamed town hashes as before (the names are hashed only once set); naming changes the hash.
        [Test]
        public void OldTownHashUnchanged()
        {
            Simulation a = Fresh(), b = Fresh();
            Assert.That(a.State.ComputeHash(), Is.EqualTo(b.State.ComputeHash()));
            ulong before = b.State.ComputeHash();
            Ok(b, new NameTown(b.State.Clock.SimTime, "Ravi", "Kesarpur"));
            Assert.That(b.State.ComputeHash(), Is.Not.EqualTo(before), "the names are part of the state once set");
        }

        // The die's suggestions: the same town offers the same names in the same order, and each is valid.
        [Test]
        public void Suggestions()
        {
            Simulation sim = Fresh();
            var d = sim.Config.Game.Naming;
            int a = NamingRules.Suggestion(42, 1, 0, d.TownSuggestions.Count), b = NamingRules.Suggestion(42, 1, 0, d.TownSuggestions.Count);
            Assert.That(a, Is.EqualTo(b));
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int roll = 0; roll < 40; roll++) seen.Add(NamingRules.Suggestion(42, 1, roll, d.TownSuggestions.Count));
            Assert.That(seen.Count, Is.GreaterThan(10), "the die gives many names");
            foreach (string n in d.TownSuggestions) Assert.That(NamingRules.Check(d, n), Is.EqualTo(NameProblem.None), n);
        }
    }
}
