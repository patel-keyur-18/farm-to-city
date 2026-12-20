using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>Tenders on council building work (spec 041 §3.8, US-167, ADR 0253; AC-9).</summary>
    public class TenderTests
    {
        private const string Work = "community_hall";

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }

        /// <summary>A Town with the construction firm open and staffed, an hour on, and 20,00,000 in the treasury.</summary>
        internal static Simulation Town(out Business.Business firm, ulong seed = 1)
        {
            Simulation sim = Uses.Town(seed);
            firm = FirmKit.Open(sim);
            sim.AdvanceTo(Now(sim) + 3600);
            T(sim).Ledger.Post(Now(sim), sim.Period, "ledger.townGift", "test", new Posting(Account.Cash, 2_000_000 * Coin), new Posting(Account.GiftsFromFounder, -2_000_000 * Coin));
            sim.DrainEvents();
            return sim;
        }

        private static Simulation Copy(Simulation sim) { return Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false)); }

        // The menu: 85, 90 and 95% of the council's own price, each with the chance both outsiders bid higher (the outsiders: 85 to 115% in 5s).
        [Test]
        public void Offer()
        {
            Simulation sim = Town(out _);
            TenderOffer o = TenderRules.Offer(sim, Work);
            Assert.That(o.Open, Is.True, o.Why.ToString());
            Assert.That(o.Percents, Is.EqualTo(new[] { 85, 90, 95 }));
            Assert.That(o.Chances, Is.EqualTo(new[] { 73, 51, 32 }), "(6/7)², (5/7)², (4/7)²");
            Assert.That(o.Prices[1], Is.EqualTo(o.Estimate * 90 / 100));
            Assert.That(TenderRules.Chance(sim, 100), Is.EqualTo(18), "at the estimate itself, a tie goes to the council and nothing wins");
        }

        // AC-9: you win only strictly below both outsiders; the council never pays more than its estimate; a loss is built as today.
        [Test]
        public void Award()
        {
            Simulation sim = Town(out Business.Business firm);
            BuildQuote estimate = ConstructionRules.Quote(sim, Work, BuildProject.Town, 1, false);
            int won = 0, lost = 0;
            for (int i = 0; i < 120; i++)
            {
                Simulation s = Copy(sim);
                long cash = T(s).Cash;
                Ok(s, new CommissionWorks(Now(s) + i, Work, tender: 90));
                TenderDecided d = s.DrainEvents().OfType<TenderDecided>().Single();
                Assert.That(d.Outside1, Is.InRange(85, 115).And.Matches<int>(x => x % 5 == 0));
                Assert.That(d.Won, Is.EqualTo(90 < d.Outside1 && 90 < d.Outside2), "strictly below both");
                long paid = cash - T(s).Cash;
                if (d.Won)
                {
                    won++;
                    Assert.That(d.Price, Is.EqualTo(estimate.MasonPay * 90 / 100));
                    Assert.That(paid, Is.EqualTo(estimate.Materials + d.Price), "the council pays your price");
                    Assert.That(paid, Is.LessThan(estimate.Total), "never above its own price");
                    BuildProject p = s.State.Township.Projects.Single(x => x.Owner == BuildProject.Town);
                    Assert.That(p.ByFirm, Is.True);
                }
                else
                {
                    lost++;
                    Assert.That(paid, Is.EqualTo(estimate.Total), "built as today at the estimate");
                    Assert.That(s.State.Township.Projects.Single(x => x.Owner == BuildProject.Town).ByFirm, Is.False);
                }
            }
            Assert.That(won, Is.InRange(35, 85), "about half of 120 at 51% (" + won + " won, " + lost + " lost)");
        }

        // *Don't bid* is today: masons or the gang at the estimate, no draw, no pool used, nothing disclosed.
        [Test]
        public void DontBid()
        {
            Simulation sim = Town(out Business.Business firm);
            long pool = firm.Firm.PoolLeft;
            Ok(sim, new CommissionWorks(Now(sim), Work));
            Assert.That(sim.DrainEvents().OfType<TenderDecided>(), Is.Empty);
            Assert.That(firm.Firm.PoolLeft, Is.EqualTo(pool));
            Assert.That(firm.Firm.Earned[FirmState.Council], Is.Zero);
        }

        // A bid not on the menu, or a work no mason builds, is refused with its reason; so is a firm that cannot take the days.
        [Test]
        public void Refused()
        {
            Simulation sim = Town(out Business.Business firm);
            Assert.That(sim.Preview(new CommissionWorks(Now(sim), Work, tender: 88)).Reason, Is.EqualTo(RejectReason.NoTender));
            Assert.That(sim.Preview(new CommissionWorks(Now(sim), "diesel_generator", tender: 90)).Reason, Is.EqualTo(RejectReason.NoTender), "no masons build a generator");
            typeof(FirmState).GetProperty("PoolLeft").GetSetMethod(true).Invoke(firm.Firm, new object[] { 3L });
            Assert.That(TenderRules.Offer(sim, Work).Open, Is.False);
            Assert.That(sim.Preview(new CommissionWorks(Now(sim), Work, tender: 90)).Reason, Is.EqualTo(RejectReason.NoTender), "the firm has 3 mason-days left");
        }

        // A card's preview draws nothing: it shows the estimate and never the outcome, so no one can probe the bids.
        [Test]
        public void PreviewDoesNotReveal()
        {
            Simulation sim = Town(out Business.Business firm);
            BuildQuote estimate = ConstructionRules.Quote(sim, Work, BuildProject.Town, 1, false);
            long cash = T(sim).Cash, pool = firm.Firm.PoolLeft;
            CommandResult r = sim.Preview(new CommissionWorks(Now(sim), Work, tender: 85), out Simulation after);
            Assert.That(r.Accepted, Is.True);
            Assert.That(cash - T(after).Cash, Is.EqualTo(estimate.Total), "the estimate");
            Assert.That(after.DrainEvents().OfType<TenderDecided>(), Is.Empty);
            Assert.That(sim.State.Businesses.Businesses.Single(x => x.Id == firm.Id).Firm.PoolLeft, Is.EqualTo(pool), "the real firm untouched");
        }

        // A win is disclosed in both books: the town's (works by tender) and your firm's (a council contract); the firm's mason-days leave the pool; +10 on the conflict score.
        [Test]
        public void Disclosed()
        {
            Simulation sim = Town(out Business.Business firm);
            for (int i = 0; i < 80; i++)
            {
                Simulation s = Copy(sim);
                Business.Business f = s.State.Businesses.Businesses.Single(x => x.Id == firm.Id);
                long pool = f.Firm.PoolLeft;
                Ok(s, new CommissionWorks(Now(s) + i, Work, tender: 85));
                if (!s.DrainEvents().OfType<TenderDecided>().Single().Won) continue;
                Assert.That(T(s).Ledger.Entries.Any(e => e.DescriptionKey == "ledger.townWorksTender"), Is.True, "the town's books");
                Assert.That(f.Ledger.Entries.Any(e => e.DescriptionKey == "ledger.firmCouncil"), Is.True, "your firm's books");
                Assert.That(f.Firm.Days[FirmState.Council], Is.EqualTo(18), "the hall's 18 mason-days");
                Assert.That(f.Firm.PoolLeft, Is.EqualTo(pool - 18));
                Assert.That(s.State.Township.Politics.Conflict, Is.EqualTo(10), "a tender your firm wins");
                return;
            }
            Assert.Fail("no win in 80 draws at 73%");
        }

        // The save keeps the firm's council days and the conflict state (schema 36), and a replay of the command gives the same state.
        [Test]
        public void SaveRoundTrip()
        {
            Simulation sim = Town(out Business.Business firm);
            for (int i = 0; i < 80; i++)
            {
                Simulation s = Copy(sim);
                Ok(s, new CommissionWorks(Now(s) + i, Work, tender: 85));
                if (!s.DrainEvents().OfType<TenderDecided>().Single().Won) continue;
                SimConfig config = s.Config;
                LoadResult r = SaveCodec.Read(SaveCodec.Write(s.State, config, TestSim.Wall0), config);
                Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
                Assert.That(r.State.ComputeHash(), Is.EqualTo(s.State.ComputeHash()));
                Assert.That(r.State.Township.Politics.Conflict, Is.EqualTo(10));
                return;
            }
            Assert.Fail("no win");
        }

        // G29: a road is tendered like any building work; a win pays your firm the whole paving price and takes its days at the commission, though the paving starts later.
        [Test]
        public void RoadPaving()
        {
            Simulation sim = Town(out Business.Business firm);
            sim.State.Township.Politics.GetType().GetProperty("NextPoll").GetSetMethod(true).Invoke(sim.State.Township.Politics, new object[] { long.MaxValue / 2 });
            const int road = 2; // the farm road
            BuildQuote estimate = RoadWayRules.Quote(sim, road);
            for (int i = 0; i < 80; i++)
            {
                Simulation s = Copy(sim);
                Business.Business f = s.State.Businesses.Businesses.Single(x => x.Id == firm.Id);
                long cash = T(s).Cash, pool = f.Firm.PoolLeft;
                Ok(s, new PaveRoad(Now(s) + i, road, true, 0, 85));
                TenderDecided d = s.DrainEvents().OfType<TenderDecided>().Single();
                Assert.That(d.WorkId, Does.StartWith("road_"));
                if (!d.Won) { Assert.That(cash - T(s).Cash, Is.EqualTo(RoadWayRules.Charge(sim, road, true)), "built as today"); continue; }
                Assert.That(cash - T(s).Cash, Is.EqualTo(RoadWayRules.LaneCost(sim, road) + estimate.Materials + d.Price), "the council pays your price");
                Assert.That(f.Firm.Earned[FirmState.Council], Is.EqualTo(d.Price), "your firm is paid at the commission");
                Assert.That(f.Firm.PoolLeft, Is.EqualTo(pool - estimate.MasonDays));
                s.AdvanceTo(Now(s) + 3600);
                Assert.That(s.State.Township.Projects.Single(x => x.Road == road + 1).ByFirm, Is.True, "your firm builds it");
                Assert.That(f.Firm.Earned[FirmState.Council], Is.EqualTo(d.Price), "not paid again when the paving starts");
                s.AdvanceTo(Now(s) + 6 * 86400L);
                Assert.That(RoadWayRules.Of(s, road).Status, Is.EqualTo(WayStatus.Paved));
                return;
            }
            Assert.Fail("no win in 80 draws at 73%");
        }

        // The wall stands but for this one disclosed door: the only coins the treasury pays toward your firm are the tender's, one entry, and they are the works' price at cost in the town's books.
        [Test]
        public void TheWallHasOneDoor()
        {
            Simulation sim = Town(out Business.Business firm);
            for (int i = 0; i < 80; i++)
            {
                Simulation s = Copy(sim);
                Ok(s, new CommissionWorks(Now(s) + i, Work, tender: 85));
                if (!s.DrainEvents().OfType<TenderDecided>().Single().Won) continue;
                s.AdvanceTo(Now(s) + 3 * 86400L);
                var tenderEntries = T(s).Ledger.Entries.Where(e => (e.Reference ?? "").StartsWith("tender:")).ToList();
                Assert.That(tenderEntries.Count, Is.EqualTo(1));
                Assert.That(tenderEntries[0].Postings.Any(p => p.Account == Account.Buildings), Is.True, "held at cost like any work");
                Assert.That(T(s).Ledger.Entries.Any(e => (e.Reference ?? "").StartsWith("business:") && e.Postings.Any(p => p.Account == Account.Cash && p.Amount < 0)), Is.False, "no other coin leaves for a business");
                Assert.That(T(s).Ledger.Reconcile(), Is.Null);
                return;
            }
            Assert.Fail("no win");
        }
    }
}
