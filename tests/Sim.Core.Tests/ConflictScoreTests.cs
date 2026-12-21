using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Time;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>The conflict score and scandal (spec 041 §3.9, US-167, ADR 0253; AC-10).</summary>
    public class ConflictScoreTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static PoliticsState P(Simulation sim) { return sim.State.Township.Politics; }
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }

        private static void Set(object o, string property, object value) { o.GetType().GetProperty(property).GetSetMethod(true).Invoke(o, new[] { value }); }

        private static Simulation Town()
        {
            Simulation sim = RivalTests.Town();
            TownLifeRules.State(sim).Read = true;
            TownLifeRules.State(sim).Approval = Fixed.FromInt(60);
            sim.DrainEvents();
            return sim;
        }

        // The points a share earns: 30 from half, 15 from a quarter, none under.
        [Test]
        public void Points()
        {
            Simulation sim = Town();
            Assert.That(new[] { 100, 50, 49, 25, 24, 0 }.Select(s => ConflictRules.PointsOf(sim, s)), Is.EqualTo(new[] { 30, 30, 15, 15, 0, 0 }));
        }

        // Works that serve people, not land, carry no share (G28): the post, hall, playground and collection post add nothing.
        [Test]
        public void NoShareForPeopleWorks()
        {
            Simulation sim = Town();
            foreach (string w in new[] { "watchman_post", "community_hall", "playground", "collection_post" })
            {
                Assert.That(ConflictRules.Share(sim, w), Is.EqualTo(-1), w);
                Assert.That(ConflictRules.WorkPoints(sim, w), Is.Zero, w);
            }
        }

        // A lane or a tower that lifts your acres' value as much as everyone's shows your share and adds its points when commissioned, not when built.
        [Test]
        public void WorksAddWhenCommissioned()
        {
            Simulation sim = Town();
            foreach (string w in new[] { "lane_w1", "lane_e1", "water_tower", "drains" })
            {
                int share = ConflictRules.Share(sim, w);
                if (share < 0) continue;
                int points = ConflictRules.PointsOf(sim, share);
                Simulation s = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
                CommandResult r = s.Execute(new CommissionWorks(Now(s), w));
                if (!r.Accepted) continue;
                Assert.That(P(s).Conflict, Is.EqualTo(points), w + " at " + share + "%");
                return;
            }
            Assert.Inconclusive("no work in this town raises any acre's value");
        }

        // It adds only to the chair: in opposition nothing is added and the score only fades.
        [Test]
        public void OnlyTheChairAdds()
        {
            Simulation sim = RivalTests.Opposed(0);
            ConflictRules.Add(sim, 30, "test");
            Assert.That(P(sim).Conflict, Is.Zero);
            Set(P(sim), "Conflict", 30);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(P(sim).Conflict, Is.EqualTo(25), "faded 5 at the close");
            Assert.That(sim.DrainEvents().OfType<Scandal>(), Is.Empty);
        }

        // The score is capped at 100.
        [Test]
        public void Capped()
        {
            Simulation sim = Town();
            Set(P(sim), "Conflict", 95);
            ConflictRules.Add(sim, 30, "test");
            Assert.That(P(sim).Conflict, Is.EqualTo(100));
        }

        // Under the bar there is no scandal and the score fades 5 at the first live moment after the close.
        [Test]
        public void FadesWithoutRisk()
        {
            Simulation sim = Town();
            Set(P(sim), "Conflict", 40);
            Assert.That(ConflictRules.Chance(sim), Is.Zero, "at 40 there is no risk");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.DrainEvents().OfType<Scandal>(), Is.Empty);
            Assert.That(P(sim).Conflict, Is.EqualTo(35));
        }

        // Over the bar the chance is (score − 40)%: 100 gives 60% a close; a scandal halves the score, costs approval 8 and the card 8, shows its newspaper, and over 70 holds the next grant.
        [Test]
        public void Scandal()
        {
            Simulation sim = Town();
            int closes = 0, scandals = 0;
            while (closes < 40 && scandals == 0)
            {
                Set(P(sim), "Conflict", 100);
                Assert.That(ConflictRules.Chance(sim), Is.EqualTo(60));
                Fixed approval = TownLifeRules.State(sim).Approval;
                sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                closes++;
                if (sim.DrainEvents().OfType<Scandal>().Count() == 0) { Assert.That(P(sim).Conflict, Is.EqualTo(95), "no scandal: faded 5"); continue; }
                scandals++;
                Assert.That(P(sim).Conflict, Is.EqualTo(45), "halved to 50, faded 5");
                Assert.That(P(sim).TermScandals, Is.EqualTo(1));
                Assert.That(P(sim).ScandalUnseen, Is.True);
                Assert.That(P(sim).ScandalInquiry, Is.True, "over 70");
                Assert.That(P(sim).HoldNextGrant, Is.True);
                Assert.That(TownLifeRules.State(sim).Approval <= approval - Fixed.FromInt(8) + Fixed.FromInt(2), Is.True, "approval down 8 (the close's own drift aside)");
                Assert.That(ElectionRules.Card(sim).Scandals, Is.EqualTo(-8));
                Ok(sim, new SeeScandal(Now(sim)));
                Assert.That(P(sim).ScandalUnseen, Is.False);
                Assert.That(sim.Preview(new SeeScandal(Now(sim))).Reason, Is.EqualTo(RejectReason.NoScandal));
            }
            Assert.That(scandals, Is.EqualTo(1), "a scandal within 40 closes at 60% a close");
        }

        // An inquiry holds the next close's grant and pays it in full at the close after, with that close's own.
        [Test]
        public void InquiryHoldsTheGrantAndPaysItLater()
        {
            Simulation sim = Town();
            Set(P(sim), "HoldNextGrant", true);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            var held = sim.DrainEvents().OfType<GrantHeld>().ToList();
            Assert.That(held.Count, Is.EqualTo(1));
            Assert.That(held[0].Amount, Is.GreaterThan(0));
            Assert.That(P(sim).HeldGrant, Is.EqualTo(held[0].Amount));
            Assert.That(P(sim).HoldNextGrant, Is.False);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            GrantPaid paid = sim.DrainEvents().OfType<GrantPaid>().Single();
            Assert.That(paid.Untied + paid.Tied, Is.GreaterThanOrEqualTo(held[0].Amount * 2 - 1), "the season's own and the one held (a town this size grows little)");
            Assert.That(P(sim).HeldGrant, Is.Zero);
        }

        // Away nothing is rolled; on return one roll is made however many closes were missed, and the score fades for each.
        [Test]
        public void OneRollOnReturn()
        {
            Simulation sim = Town();
            Set(P(sim), "Conflict", 80);
            long close = TreasuryTests.NextClose(sim), second = close + sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(second + 3600, AdvanceMode.Away);
            Assert.That(sim.DrainEvents().OfType<Scandal>().Count(), Is.LessThanOrEqualTo(1), "one roll, never one a missed close");
            Assert.That(P(sim).ClosesToRoll, Is.Zero, "rolled on return");
            Assert.That(P(sim).Conflict, Is.LessThanOrEqualTo(70), "faded 5 for each of the two closes (or halved, then faded)");
        }

        // Saves and hashes keep it (schema 36); a town that never scored hashes as before.
        [Test]
        public void SaveRoundTrip()
        {
            Simulation sim = Town();
            ulong clean = sim.State.ComputeHash();
            Set(P(sim), "Conflict", 55); Set(P(sim), "HeldGrant", 1234L); Set(P(sim), "ScandalUnseen", true); Set(P(sim), "ScandalScore", 72);
            Assert.That(sim.State.ComputeHash(), Is.Not.EqualTo(clean));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, TestSim.Wall0), sim.Config);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That((r.State.Township.Politics.Conflict, r.State.Township.Politics.HeldGrant, r.State.Township.Politics.ScandalUnseen, r.State.Township.Politics.ScandalScore), Is.EqualTo((55, 1234L, true, 72)));
        }
    }
}
