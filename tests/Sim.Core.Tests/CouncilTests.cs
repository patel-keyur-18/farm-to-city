using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using Sim.Core.People;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>A hostile council's revision vote and protests (spec 041 §3.10, US-311, ADR 0255; AC-11).</summary>
    public class CouncilTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static PoliticsState P(Simulation sim) { return sim.State.Township.Politics; }
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }

        /// <summary>A Town with a hostile council, a revision window open and approval at this level.</summary>
        internal static Simulation Revision(int approval, CouncilMood mood = CouncilMood.Hostile)
        {
            Simulation sim = RivalTests.Town();
            TownshipTests.Families(sim, 10);
            TownLifeRules.State(sim).Read = true;
            TownLifeRules.State(sim).Approval = Fixed.FromInt(approval);
            P(sim).Mood = mood;
            T(sim).Window = BudgetWindow.Revise;
            T(sim).WindowSeen = false;
            sim.DrainEvents();
            return sim;
        }

        private static long Raise(Simulation sim, int dept) { return T(sim).Budget[dept] + 1_000 * Coin; }

        // AC-11: under a hostile council a revision's changes wait; a vote passes with the approval as its chance; the window closes either way.
        [Test]
        public void Vote()
        {
            Simulation sim = Revision(approval: 100);
            long before = T(sim).Budget[0];
            long want = Raise(sim, 0);
            Ok(sim, new SetBudget(Now(sim), 0, want));
            Assert.That(T(sim).Budget[0], Is.EqualTo(before), "staged, not set");
            Assert.That(CouncilRules.Shown(sim, 0), Is.EqualTo(want));
            Assert.That(CouncilRules.StagedCount(sim), Is.EqualTo(1));
            Assert.That(sim.Execute(new AcceptBudget(Now(sim))).Reason, Is.EqualTo(RejectReason.VoteNeeded), "put them to the vote or set them back");

            // A preview never reveals the result nor changes anything.
            Simulation after;
            Assert.That(sim.Preview(new PutRevision(Now(sim)), out after).Accepted, Is.True);
            Assert.That(T(sim).Window, Is.EqualTo(BudgetWindow.Revise));
            Assert.That(CouncilRules.StagedCount(sim), Is.EqualTo(1));

            Ok(sim, new PutRevision(Now(sim)));
            Assert.That(sim.DrainEvents().OfType<CouncilVoted>().Single().Passed, Is.True, "approval 100 always passes");
            Assert.That(T(sim).Budget[0], Is.EqualTo(want));
            Assert.That(T(sim).Window, Is.EqualTo(BudgetWindow.None));
            Assert.That(CouncilRules.StagedCount(sim), Is.EqualTo(0));

            // Approval 0 always fails: the budget in force stays.
            sim = Revision(approval: 0);
            before = T(sim).Budget[0];
            Ok(sim, new SetBudget(Now(sim), 0, Raise(sim, 0)));
            Ok(sim, new PutRevision(Now(sim)));
            CouncilVoted v = sim.DrainEvents().OfType<CouncilVoted>().Single();
            Assert.That((v.Passed, v.Chance, v.Changes), Is.EqualTo((false, 0, 1)));
            Assert.That(T(sim).Budget[0], Is.EqualTo(before));
            Assert.That(T(sim).Window, Is.EqualTo(BudgetWindow.None), "the window closes either way");
            Assert.That(CouncilRules.StagedCount(sim), Is.EqualTo(0));
        }

        [Test]
        public void Vote_Edges()
        {
            Simulation sim = Revision(approval: 60);
            Assert.That(sim.Execute(new PutRevision(Now(sim))).Reason, Is.EqualTo(RejectReason.NoVote), "nothing staged");

            long before = T(sim).Budget[0];
            Ok(sim, new SetBudget(Now(sim), 0, Raise(sim, 0)));
            Ok(sim, new SetBudget(Now(sim), 0, before)); // set back = no change
            Assert.That(CouncilRules.StagedCount(sim), Is.EqualTo(0));
            Ok(sim, new AcceptBudget(Now(sim)));

            // A friendly council needs no vote: the change is made at once.
            sim = Revision(approval: 60, mood: CouncilMood.Neutral);
            long want = Raise(sim, 0);
            Ok(sim, new SetBudget(Now(sim), 0, want));
            Assert.That(T(sim).Budget[0], Is.EqualTo(want));
            Assert.That(sim.Execute(new PutRevision(Now(sim))).Reason, Is.EqualTo(RejectReason.NoVote));

            // The Spring (set) window is never voted on.
            sim = Revision(approval: 60);
            T(sim).Window = BudgetWindow.Set;
            want = Raise(sim, 0);
            Ok(sim, new SetBudget(Now(sim), 0, want));
            Assert.That(T(sim).Budget[0], Is.EqualTo(want));

            // Staged changes survive a save and load; a council that turned friendly lets them stand on accept.
            sim = Revision(approval: 60);
            want = Raise(sim, 0);
            Ok(sim, new SetBudget(Now(sim), 0, want));
            LoadResult loaded = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, TestSim.Wall0), sim.Config);
            Assert.That(loaded.State.Township.Politics.Staged[0], Is.EqualTo(want));
            Assert.That(loaded.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            P(sim).Mood = CouncilMood.Neutral;
            Ok(sim, new AcceptBudget(Now(sim)));
            Assert.That(T(sim).Budget[0], Is.EqualTo(want));
        }

        [Test]
        public void Vote_RivalChairRefused()
        {
            Simulation sim = RivalTests.Opposed(0);
            T(sim).Window = BudgetWindow.Revise;
            Assert.That(sim.Execute(new PutRevision(Now(sim))).Reason, Is.EqualTo(RejectReason.NotTheChair));
        }

        private static TownPetition OpenHall(Simulation sim)
        {
            TownLifeRules.AtClose(sim);
            return TownLifeRules.State(sim).Petitions.First(p => p.Topic == PetitionDef.Hall && !p.Ended);
        }

        // AC-11: an ignored petition under a hostile council becomes a protest; every household is 3 happier lost while any runs, not stacked; it ends by answer, mood or 4 closes.
        [Test]
        public void Protest()
        {
            Simulation sim = Revision(approval: 60);
            TownPetition p = OpenHall(sim);
            ElectionDef e = sim.Config.Game.Elections;
            PetitionDef d = PetitionRules.Def(sim);
            for (int i = 0; i < d.IgnoredAfter; i++) TownLifeRules.AtClose(sim);
            Assert.That(p.Protest, Is.True);
            Assert.That(p.Status, Is.EqualTo(PetitionStatus.Open), "a protest stays open");
            var open = TownLifeRules.State(sim).Petitions.Where(x => x.Protest).ToList();
            Assert.That(open.Count, Is.GreaterThan(1), "every ignored petition");
            Assert.That(sim.DrainEvents().OfType<ProtestStarted>().Count(), Is.EqualTo(open.Count));
            Assert.That(CouncilRules.Loss(sim), Is.EqualTo(e.ProtestHappiness), "once, however many run");

            // A promise ends that protest at once; the others still run.
            Ok(sim, new AnswerPetition(Now(sim), p.Id, 2));
            Assert.That(p.Protest, Is.False);
            Assert.That(sim.DrainEvents().OfType<ProtestEnded>().Count(), Is.EqualTo(1));
            Assert.That(CouncilRules.Loss(sim), Is.EqualTo(e.ProtestHappiness));
            foreach (TownPetition x in open) x.Protest = false;
            Assert.That(CouncilRules.Loss(sim), Is.EqualTo(0));
        }

        [Test]
        public void Protest_Costs()
        {
            Simulation sim = Revision(approval: 60);
            var x = TownLifeRules.Yours(sim)[0];
            HappinessRules.Update(sim, x);
            Fixed calm = x.Happiness;
            Assert.That(calm, Is.GreaterThan(Fixed.FromInt(10)), "room to fall");
            OpenHall(sim).Protest = true;
            HappinessRules.Update(sim, x);
            Assert.That(calm - x.Happiness, Is.EqualTo(Fixed.FromInt(sim.Config.Game.Elections.ProtestHappiness)));
        }

        [Test]
        public void Protest_Ends()
        {
            // By time: 4 closes.
            Simulation sim = Revision(approval: 60);
            TownPetition p = OpenHall(sim);
            PetitionDef d = PetitionRules.Def(sim);
            for (int i = 0; i < d.IgnoredAfter; i++) TownLifeRules.AtClose(sim);
            Assert.That(p.Protest, Is.True);
            int closes = sim.Config.Game.Elections.ProtestCloses;
            for (int i = 0; i < closes; i++) { Assert.That(p.Protest, Is.True, "close " + i); TownLifeRules.AtClose(sim); }
            Assert.That(p.Status, Is.EqualTo(PetitionStatus.Ignored));
            Assert.That(p.Protest, Is.False);

            // By mood: the council turns friendly, the protest ends ignored at the next close.
            sim = Revision(approval: 60);
            p = OpenHall(sim);
            for (int i = 0; i < d.IgnoredAfter; i++) TownLifeRules.AtClose(sim);
            Assert.That(p.Protest, Is.True);
            P(sim).Mood = CouncilMood.Neutral;
            TownLifeRules.AtClose(sim);
            Assert.That((p.Protest, p.Status), Is.EqualTo((false, PetitionStatus.Ignored)));

            // Not hostile: ignored as before, no protest.
            sim = Revision(approval: 60, mood: CouncilMood.Neutral);
            p = OpenHall(sim);
            for (int i = 0; i < d.IgnoredAfter; i++) TownLifeRules.AtClose(sim);
            Assert.That((p.Protest, p.Status), Is.EqualTo((false, PetitionStatus.Ignored)));
        }

        [Test]
        public void Protest_Saved()
        {
            Simulation sim = Revision(approval: 60);
            TownPetition p = OpenHall(sim);
            for (int i = 0; i < PetitionRules.Def(sim).IgnoredAfter; i++) TownLifeRules.AtClose(sim);
            Assert.That(p.Protest, Is.True);
            LoadResult loaded = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, TestSim.Wall0), sim.Config);
            TownPetition q = loaded.State.Township.TownLife.Petitions.First(x => x.Id == p.Id);
            Assert.That((q.Protest, q.ProtestClose), Is.EqualTo((true, p.ProtestClose)));
            Assert.That(loaded.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
