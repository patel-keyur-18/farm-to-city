using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Town;
using Tools.Balancer;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>
    /// US-306's balance and exploit checks (spec 039 §9, AC-13): what six paved roads cost the treasury, that a town left alone keeps its roads, and that paving and repairing are never a way to make money.
    /// The haulage, truck and bus parts of AC-13 (and "skipping upkeep is never cheaper") close with US-161 and US-307 (ADR 0236).
    /// </summary>
    public partial class GateTests
    {
        private static void PaveAllByHand(Simulation sim)
        {
            sim.State.Township.Road.Status = RoadStatus.Built; // the link road stands
            RoadWayRules.Mend(sim);
            for (int i = 1; i < RoadWayRules.Count(sim); i++)
            {
                RoadWayState w = RoadWayRules.Of(sim, i);
                w.Status = WayStatus.Paved;
                w.Condition = 0;
                w.RenewalDue = sim.Period + RoadWayRules.Def(sim).RenewalSeasons;
            }
        }

        // §3.2 and §9: all six paved cost the town about 10,000 a season (upkeep plus a renewal spread over its 8 seasons).
        [Test]
        public void RoadsCostAboutTenThousandASeason()
        {
            Simulation sim = Uses.Town();
            PaveAllByHand(sim);
            long upkeep = 0, renewals = 0;
            for (int i = 0; i < RoadWayRules.Count(sim); i++) { upkeep += RoadWayRules.Upkeep(sim, i); renewals += RoadWayRules.RenewalCost(sim, i); }
            double perSeason = (upkeep + renewals / (double)RoadWayRules.Def(sim).RenewalSeasons) / Coin;
            TestContext.Out.WriteLine("ROADS six paved: upkeep " + upkeep / Coin + ", renewals " + renewals / Coin + " every 8 seasons, " + perSeason.ToString("0") + " a season");
            Assert.That(perSeason, Is.InRange(9_000.0, 11_000.0));
        }

        // AC-13: a town left alone (the hands-off Township bot, no budget touched) keeps the link road paved through its renewals: Roads is paid in full at every close after the link road
        // is built, in every seed, and the treasury never goes below zero. 16 seeds over 20 game years.
        [Test]
        public void LeftAloneKeepsItsRoads()
        {
            SimConfig config = LiveTownship();
            int seeds = 16, unpaidCloses = 0, closes = 0, worn = 0, renewed = 0, broken = 0;
            var lock_ = new object();
            System.Threading.Tasks.Parallel.For(0, seeds, i =>
            {
                long lastPeriod = -1; int myUnpaid = 0, myCloses = 0, myRenewed = 0, myBroken = 0;
                RoadCondition end = RoadCondition.Paved;
                bool built = false;
                Economy.RunBot(config, new TownshipBot(false), 80, (ulong)(i + 1), sim =>
                {
                    if (sim.State.Township == null || sim.State.Treasury == null || !sim.State.Treasury.Opened) return;
                    if (RoadRules.IsBuilt(sim)) built = true;
                    if (sim.State.Treasury.Cash < 0 || sim.State.Treasury.Ledger.Reconcile() != null) myBroken++;
                    TreasuryReport last = sim.State.Treasury.Reports.Count == 0 ? null : sim.State.Treasury.Reports[sim.State.Treasury.Reports.Count - 1];
                    if (last != null && last.Period > lastPeriod) // the treasury keeps only 8 reports: the newest one's period says a close happened
                    {
                        lastPeriod = last.Period;
                        if (built) { myCloses++; if (last.Rows[3].Unpaid > 0) myUnpaid++; }
                    }
                    if (built) end = RoadWayRules.Condition(sim, 0);
                    foreach (Sim.Core.Events.SimEvent e in sim.PendingEvents) if (e is Sim.Core.Events.RoadRenewed) myRenewed++;
                });
                lock (lock_) { closes += myCloses; unpaidCloses += myUnpaid; renewed += myRenewed; broken += myBroken; if (end != RoadCondition.Paved) worn++; }
            });
            TestContext.Out.WriteLine("ROADS left alone: " + closes + " closes with the link road standing, Roads unpaid in " + unpaidCloses + "; " + renewed + " renewals paid; " + worn + " of " + seeds + " towns ended with a worn road; treasury broken " + broken);
            Assert.That(broken, Is.Zero, "never below zero, books reconcile");
            Assert.That(renewed, Is.GreaterThan(0), "the main road's renewal fell due in some seed");
            Assert.That(unpaidCloses, Is.Zero, "Roads is paid in full at every close");
            Assert.That(worn, Is.Zero, "no road wears in a town left alone");
        }

        // AC-13, no money loop: the treasury pays for every paving and repair; neither returns cash to you; a gift only ever costs you. Repair now twice in a row is refused the second time.
        [Test]
        public void PavingAndRepairNeverPay()
        {
            Simulation sim = Uses.Town();
            long gift = 500_000 * Coin;
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new GiveToTreasury(sim.State.Clock.SimTime, gift));
            long cash = sim.State.Ledger.Cash, treasury = sim.State.Treasury.Cash;
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, 1, true));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash), "your cash is never touched by paving");
            for (int i = 0; i < 200 && RoadWayRules.Of(sim, 1).Status != WayStatus.Paved; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * 3600);
            RoadWayRules.Of(sim, 1).Condition = (int)RoadCondition.Worn;
            Ok(sim, new RepairRoad(sim.State.Clock.SimTime, 1));
            Assert.That(sim.Execute(new RepairRoad(sim.State.Clock.SimTime, 1)).Reason, Is.EqualTo(RejectReason.RoadBusy));
            sim.AdvanceTo(sim.State.Clock.SimTime + 24 * 3600 + 60);
            Assert.That(sim.Execute(new RepairRoad(sim.State.Clock.SimTime, 1)).Reason, Is.EqualTo(RejectReason.NotWorn), "mended: nothing to buy again");
            Assert.That(sim.State.Treasury.Cash, Is.LessThan(treasury), "the treasury paid");
            Assert.That(sim.State.Ledger.Cash, Is.LessThanOrEqualTo(cash), "and you got nothing back");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }
    }
}
