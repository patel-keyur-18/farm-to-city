using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>
    /// The 200-seed money-loop sweep (spec 040 AC-12 and AC-14, spec 041 AC-13, spec 042 AC-12; ADR 0253 carry-in 2): no pair of actions with town bonds, tenders, the food plant or the
    /// pollution limits makes money from nothing, and the treasury pays you nothing but what its own rules say. Every run's ledgers reconcile.
    /// </summary>
    public partial class GateTests
    {
        private const int SweepSeeds = 200;

        // Spec 040 AC-14 and G17: the scripted lots buyer. Buys and sells in the same moment (a loss of 5% of face), holds some, sells some early, holds to maturity: on every seed
        // it ends richer by no more than the coupons the bond paid, and the treasury paid it nothing else.
        [Test]
        public void LotsBuyer()
        {
            var allowed = new[] { "ledger.yourBondBought", "ledger.yourBondCoupon", "ledger.yourBondSold", "ledger.yourBondMatured" };
            double gain = 0, loss = 0;
            for (int i = 0; i < SweepSeeds; i++)
            {
                Simulation pair = YourBondTests.Ready(seed: (ulong)(i + 1));
                long p0 = Worth(pair);
                TownDebt flip = YourBondTests.Issue(pair, 4);
                CommandResult sold = pair.Execute(new SellTownBond(pair.State.Clock.SimTime, flip.Id, 4)); // bought and sold in the same moment
                Assert.That(sold.Accepted, Is.True, "seed " + (i + 1) + ": the same-moment sale goes through " + sold.Reason);
                Assert.That(Worth(pair), Is.LessThanOrEqualTo(p0), "seed " + (i + 1) + ": a zero-time pair loses 5% of face, never gains");
                loss += (p0 - Worth(pair)) / (double)Coin;
                Simulation sim = YourBondTests.Ready(seed: (ulong)(i + 1));
                TownDebt d = YourBondTests.Issue(sim, 7);
                sim.AdvanceTo(TreasuryTests.NextClose(sim));
                sim.AdvanceTo(sim.State.Clock.SimTime + sim.Clock.SecondsPerSeason / 2);
                if (YourBondRules.Held(sim, d.Id) >= 2) Ok(sim, new SellTownBond(sim.State.Clock.SimTime, d.Id, 2));
                for (int k = 0; k < 12 && sim.State.Treasury.Debts.Count > 0; k++) sim.AdvanceTo(TreasuryTests.NextClose(sim));
                GrowthReconciles(sim);
                Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
                foreach (JournalEntry e in sim.State.Ledger.Entries.Where(e => e.Reference == "bonds" || (e.Reference ?? "").StartsWith("debt:")))
                    Assert.That(allowed, Does.Contain(e.DescriptionKey), "seed " + (i + 1));
                long Cash(string key) { return sim.State.Ledger.Entries.Where(e => e.DescriptionKey == key).Sum(e => e.Postings.Where(p => p.Account == Account.Cash).Sum(p => p.Amount)); }
                long principal = Cash("ledger.yourBondBought") + Cash("ledger.yourBondSold") + Cash("ledger.yourBondMatured"), coupons = Cash("ledger.yourBondCoupon");
                Assert.That(principal, Is.LessThanOrEqualTo(0), "seed " + (i + 1) + ": what you put in comes back at most whole (an early sale takes 5%)");
                Assert.That(coupons, Is.GreaterThan(0));
                gain += (principal + coupons) / (double)Coin;
            }
            TestContext.Out.WriteLine("LOTS " + SweepSeeds + " seeds: a zero-time pair costs " + (loss / SweepSeeds).ToString("0") + " on average; the held bond leaves " + (gain / SweepSeeds).ToString("0") + " in cash over the principal (its coupons less the early sale)");
        }

        // Spec 041 AC-13: no money loop through tenders. Three works tendered at 85% in turn by the town with your firm, against the same works built with no bid. Each win is strictly
        // below the council's own price; your firm is paid exactly the winning prices; the treasury's entries to it are the prices and the materials, no more; the treasury paid
        // less than its own price for the same works; and your net worth never rises by more than what the council paid your firm.
        [Test]
        public void TenderLoop()
        {
            string[] works = { "community_hall", "playground", "watchman_post" };
            int won = 0;
            for (int i = 0; i < SweepSeeds; i++)
            {
                Simulation sim = TenderTests.Town(out Business.Business firm, (ulong)(i + 1)), control = TenderTests.Town(out _, (ulong)(i + 1));
                long prices = 0, paid = 0, ceiling = 0;
                foreach (string work in works)
                {
                    BuildQuote q = ConstructionRules.Quote(sim, work, BuildProject.Town, 1, false);
                    control.Execute(new CommissionWorks(control.State.Clock.SimTime, work)); // the same works with no bid: built as today
                    long before = sim.State.Businesses.Businesses.Single(x => x.Id == firm.Id).Firm.Earned[FirmState.Council];
                    if (sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, work, tender: 85)).Accepted)
                        foreach (TenderDecided d in sim.DrainEvents().OfType<TenderDecided>())
                            if (d.Won)
                            {
                                won++; prices += d.Price; paid += d.Price + q.Materials; ceiling += q.Total;
                                Assert.That(d.Price, Is.LessThan(q.MasonPay), "seed " + (i + 1) + ": strictly below the council's own price");
                                Assert.That(sim.State.Businesses.Businesses.Single(x => x.Id == firm.Id).Firm.Earned[FirmState.Council] - before, Is.EqualTo(d.Price), "seed " + (i + 1) + ": your firm is paid exactly the winning price");
                            }
                    sim.AdvanceTo(sim.State.Clock.SimTime + 4 * 86_400);
                    control.AdvanceTo(control.State.Clock.SimTime + 4 * 86_400);
                    sim.State.Township.Events.Effects.Clear(); control.State.Township.Events.Effects.Clear();
                }
                GrowthReconciles(sim);
                Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
                long entries = sim.State.Treasury.Ledger.Entries.Where(e => e.DescriptionKey == "ledger.townWorksTender").Sum(e => e.Postings.Where(p => p.Account == Account.Cash).Sum(p => -p.Amount));
                Assert.That(entries, Is.EqualTo(paid), "seed " + (i + 1) + ": the treasury's tender entries are the prices and the materials");
                Assert.That(entries, Is.LessThan(ceiling == 0 ? 1 : ceiling), "seed " + (i + 1) + ": the council paid your firm less than its own price for the same works");
                Assert.That(Worth(sim) - Worth(control), Is.LessThanOrEqualTo(paid), "seed " + (i + 1) + ": your worth rises by no more than the council paid your firm");
            }
            Assert.That(won, Is.GreaterThan(SweepSeeds), "tenders are won (" + won + " of " + SweepSeeds * works.Length + ")");
            TestContext.Out.WriteLine("TENDER LOOP " + SweepSeeds + " seeds, " + won + " works won of " + SweepSeeds * works.Length);
        }

        // Spec 042 AC-12, no money loop: a plant whose lines are switched every day, the pollution limits enacted and repealed at the closes (so they really work and cost for a while), and the
        // plant closed and founded again at the end: never richer than leaving it alone by more than a sliver of its worth (the policy's own savings are real: land value kept on its acres).
        [Test]
        public void PlantAndPolicyLoops()
        {
            double worst = 0;
            int effectiveSeeds = 0, complianceSeeds = 0;
            for (int i = 0; i < SweepSeeds; i++)
            {
                ulong seed = (ulong)(i + 1);
                Simulation calm = Uses.Town(seed), busy = Uses.Town(seed);
                Business.Business a = FoodPlant.Open(calm), b = FoodPlant.Open(busy);
                bool effective = false;
                for (int season = 0; season < 6; season++)
                {
                    foreach (Simulation sim in new[] { calm, busy })
                    {
                        Business.Business p = sim == calm ? a : b;
                        sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 1_000_000 * Coin), new Posting(Account.GiftsFromFounder, -1_000_000 * Coin));
                        p.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 100_000 * Coin), new Posting(Account.Sales, -100_000 * Coin)); // the same sales for both
                    }
                    if (PolicyRules.Holds(PolicyRules.Of(busy, PolicyId.Pollution))) busy.Execute(new RepealPolicy(busy.State.Clock.SimTime, PolicyId.Pollution));
                    else busy.Execute(new EnactPolicy(busy.State.Clock.SimTime, PolicyId.Pollution));
                    for (int day = 0; day < busy.Clock.DaysPerSeason; day++)
                    {
                        calm.AdvanceTo(calm.State.Clock.SimTime + 86_400); Calm(calm);
                        for (int line = 0; line < 4; line++) busy.Execute(new SetPlantLine(busy.State.Clock.SimTime, b.Id, line, (day + line + season) % 2 == 0)); // a switch each day
                        busy.AdvanceTo(busy.State.Clock.SimTime + 86_400); Calm(busy);
                        effective |= PolicyRules.Effective(busy, PolicyId.Pollution);
                    }
                }
                busy.Execute(new RepealPolicy(busy.State.Clock.SimTime, PolicyId.Pollution));
                Ok(busy, new CloseBusiness(busy.State.Clock.SimTime, b.Id));
                busy.AdvanceTo(busy.State.Clock.SimTime + 3600);
                Ok(busy, new FoundBusiness(busy.State.Clock.SimTime, "food_plant", Uses.Tile(busy, "est1"), 4_000_000 * Coin, false, size: 0)); // and founded again on the same plot
                GrowthReconciles(calm); GrowthReconciles(busy);
                Assert.That(busy.State.Treasury.Ledger.Reconcile(), Is.Null);
                if (effective) effectiveSeeds++;
                if (busy.State.Businesses.Businesses.Any(x => x.Reports.Any(r => r.Balance(Account.Compliance) != 0))) complianceSeeds++;
                double edge = (Worth(busy) - Worth(calm)) / (double)System.Math.Max(1L, Worth(calm));
                worst = System.Math.Max(worst, edge);
                Assert.That(edge, Is.LessThanOrEqualTo(0.01), "seed " + seed + ": switching, flipping and refounding gains at most 1% of net worth");
            }
            Assert.That(effectiveSeeds, Is.GreaterThan(SweepSeeds / 2), "the limits were really in force on most seeds");
            Assert.That(complianceSeeds, Is.GreaterThan(SweepSeeds / 2), "and compliance was really charged");
            TestContext.Out.WriteLine("PLANT LOOPS " + SweepSeeds + " seeds: limits in force on " + effectiveSeeds + ", compliance charged on " + complianceSeeds + "; the best seed was " + (worst * 100).ToString("0.00") + "% richer than leaving it alone");
        }

        // Spec 042 AC-12: a plant founded and closed at once never returns more than it cost.
        [Test]
        public void PlantFoundAndClose()
        {
            for (int i = 0; i < SweepSeeds; i++)
            {
                Simulation sim = Uses.Town((ulong)(i + 1));
                CashTo(sim, 5_000_000 * Coin);
                FoodPlant.Grid(sim, true);
                long before = Worth(sim);
                Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
                Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "food_plant", Uses.Tile(sim, "est1"), 4_000_000 * Coin, false, size: 0));
                Business.Business b = sim.State.Businesses.Businesses.Last();
                sim.AdvanceTo(b.ReadyAt + 60);
                Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
                sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
                GrowthReconciles(sim);
                Assert.That(Worth(sim), Is.LessThanOrEqualTo(before), "seed " + (i + 1));
            }
        }
    }
}
