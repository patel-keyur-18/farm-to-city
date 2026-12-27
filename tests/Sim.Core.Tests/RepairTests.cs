using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Time;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-342 (spec 046, ADR 0338): each town building's big repair, paid by the town, and the wear when it isn't.</summary>
    public class RepairTests
    {
        private const int Grid = RepairRules.Grid, Tower = RepairRules.Tower;

        private static Simulation WithGrid()
        {
            Simulation sim = PoliceTests.Start();
            LadderTests.Build(sim, "grid_connection");
            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * Hour);
            sim.DrainEvents();
            return sim;
        }

        private static RepairState R(Simulation sim, int i) { return RepairRules.Of(sim, i); }

        private static void Empty(Simulation sim)
        {
            long cash = sim.State.Treasury.Cash;
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, -cash), new Posting(Account.GiftsFromFounder, cash));
        }

        /// <summary>The repairs' part of a close, with an empty purse or a full one.</summary>
        private static void Close(Simulation sim) { RepairRules.AtClose(sim, R(sim, Grid).Due); }

        // AC-1: 20 seasons after it opens, a tenth of its price today.
        [Test]
        public void Due_Cost()
        {
            Simulation sim = WithGrid();
            Assert.That(RepairRules.SeasonsLeft(sim, Grid), Is.EqualTo(20));
            Assert.That(RepairRules.Price(sim, Grid), Is.EqualTo(Money.MulRate(UtilityRules.Cost(sim, UtilityDef.Grid), Fixed.Parse("0.1"))));
            Assert.That(R(sim, RepairRules.Hall).Due, Is.EqualTo(-1), "no hall stands");
            Assert.That(RepairRules.Coming(sim), Does.Contain(Grid));
            for (int i = 0; i < RepairRules.Count; i++) if (RepairRules.Stands(sim, i)) Assert.That(RepairRules.Price(sim, i), Is.GreaterThan(0), RepairRules.Ids[i]);
        }

        // AC-2: paid at the close by itself from the town's money, whole, and outside every department.
        [Test]
        public void Paid()
        {
            Simulation sim = WithGrid();
            R(sim, Grid).Due = sim.Period;
            long yours = sim.State.Ledger.Entries.Count;
            long price = RepairRules.Price(sim, Grid);
            Assert.That(RepairRules.ShortFor(sim, Grid), Is.Zero, "the town has it");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 1);
            RepairPaid e = sim.PendingEvents.OfType<RepairPaid>().Single();
            Assert.That((e.Building, e.Price), Is.EqualTo((Grid, price)).Within(price / 50 + 1), "at the close's prices");
            Assert.That(sim.State.Treasury.Reports.Last().Balance(Account.BigRepairs), Is.EqualTo(e.Price));
            Assert.That(sim.State.Treasury.Reports.Last().Rows.All(x => x.Unpaid == 0), Is.True);
            Assert.That(RepairRules.SeasonsLeft(sim, Grid), Is.EqualTo(20));
            Assert.That(sim.State.Ledger.Entries.Any(x => x.DescriptionKey == "ledger.townRepair"), Is.False);
            Assert.That(R(sim, Grid).ReadyAt, Is.GreaterThan(0), "a day's work");
            sim.AdvanceTo(sim.State.Clock.SimTime + 26 * Hour);
            Assert.That(sim.PendingEvents.OfType<RepairDone>().Count(), Is.EqualTo(1));
        }

        // AC-3 (R2): 75%, then 50%, never less and never closed; it gives and bills that much.
        [Test]
        public void Wears()
        {
            Simulation sim = WithGrid();
            Empty(sim);
            R(sim, Grid).Due = sim.Period;
            Fixed whole = UtilityRules.PowerTown(sim);
            foreach (string left in new[] { "0.75", "0.5", "0.5" })
            {
                Close(sim);
                Assert.That(RepairRules.Strength(sim, Grid), Is.EqualTo(Fixed.Parse(left)));
                Assert.That(UtilityRules.PowerTown(sim), Is.EqualTo(whole * Fixed.Parse(left)));
                Assert.That(UtilityRules.Working(sim, UtilityDef.Grid), Is.True, "never closed");
            }
            Assert.That(sim.State.Treasury.Condition[5], Is.EqualTo(Fixed.One), "not the department's service");
        }

        // AC-4 (R2): away nothing wears; one held step lands on the return, and none if it was paid by then.
        [Test]
        public void Away()
        {
            Simulation sim = WithGrid();
            Empty(sim);
            R(sim, Grid).Due = sim.Period;
            sim.State.Clock.IsAway = true;
            Close(sim);
            Close(sim);
            Assert.That((R(sim, Grid).Step, R(sim, Grid).Held), Is.EqualTo((0, true)));
            sim.State.Clock.IsAway = false;
            RepairRules.OnReturn(sim);
            Assert.That((R(sim, Grid).Step, R(sim, Grid).Held), Is.EqualTo((1, false)), "one step, however many closes");

            Simulation paid = WithGrid();
            R(paid, Grid).Due = paid.Period;
            R(paid, Grid).Held = true;
            Close(paid);
            RepairRules.OnReturn(paid);
            Assert.That(R(paid, Grid).Step, Is.Zero);
        }

        // AC-5: repair now, from the town's money or as a gift, from the season before it is due.
        [Test]
        public void Now()
        {
            Simulation sim = WithGrid();
            RejectReason Try(bool gift, int i = Grid) { return sim.Execute(new RepairBuilding(sim.State.Clock.SimTime, i, gift)).Reason; }
            Assert.That(Try(false), Is.EqualTo(RejectReason.RepairNotDue));
            Assert.That(Try(false, RepairRules.Hall), Is.EqualTo(RejectReason.InvalidArgument), "not built");
            R(sim, Grid).Due = sim.Period;
            R(sim, Grid).Step = 2;
            long price = RepairRules.Price(sim, Grid), town = sim.State.Treasury.Cash;
            Assert.That(Try(false), Is.EqualTo(RejectReason.None));
            Assert.That(sim.State.Treasury.Cash, Is.EqualTo(town - price));
            Assert.That(Try(false), Is.EqualTo(RejectReason.RepairUnderWay));
            sim.AdvanceTo(sim.State.Clock.SimTime + 25 * Hour);
            Assert.That((R(sim, Grid).Step, RepairRules.Strength(sim, Grid)), Is.EqualTo((0, Fixed.One)));

            R(sim, Grid).Due = sim.Period + 1;
            Empty(sim);
            Assert.That(Try(false), Is.EqualTo(RejectReason.InsufficientFunds));
            CreditKit.AddCash(sim, 1_000_000);
            long mine = sim.State.Ledger.Cash;
            price = RepairRules.Price(sim, Grid);
            Assert.That(Try(true), Is.EqualTo(RejectReason.None));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(mine - price), "your gift, exactly its price");
            Assert.That(sim.State.Treasury.Cash, Is.Zero);
        }

        // AC-6: a tower standing by doesn't age, and no repair of it falls due.
        [Test]
        public void StandingBy()
        {
            Simulation sim = PoliceTests.Start();
            LadderTests.Build(sim, "water_tower");
            LadderTests.Build(sim, "grid_connection");
            LadderTests.Build(sim, "water_treatment");
            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * Hour);
            Assert.That(UtilityRules.StandingBy(sim, UtilityDef.Tower), Is.True);
            Assert.That(RepairRules.Coming(sim), Does.Not.Contain(Tower));
            long left = RepairRules.SeasonsLeft(sim, Tower);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(RepairRules.SeasonsLeft(sim, Tower), Is.EqualTo(left), "the clock stands still");
            Assert.That(RepairRules.CanRepair(sim, Tower), Is.EqualTo(RejectReason.InvalidArgument));
        }

        // AC-7: in an older town those already due take turns, the oldest first, from two seasons on.
        [Test]
        public void OlderTowns()
        {
            Simulation sim = PoliceTests.Start();
            LadderTests.Build(sim, "grid_connection");
            LadderTests.Build(sim, "water_tower");
            LadderTests.Build(sim, "collection_post");
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * season);
            foreach (RepairState r in sim.State.Township.Repairs) r.Due = -1; // a save from before schema 41
            foreach (WorkRecord w in sim.State.Treasury.Works) w.At = w.WorkId == "water_tower" ? -30 * season : w.WorkId == "grid_connection" ? -25 * season : w.At;
            RepairRules.Start(sim);
            Assert.That((RepairRules.SeasonsLeft(sim, Tower), RepairRules.SeasonsLeft(sim, Grid)), Is.EqualTo((2L, 3L)));
            Assert.That(RepairRules.SeasonsLeft(sim, RepairRules.Collection), Is.InRange(16, 19), "a young one keeps its age");
        }
    }
}
