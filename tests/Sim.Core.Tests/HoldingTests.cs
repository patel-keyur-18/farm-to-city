using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-321 (spec 043 §3.6, ADR 0294): a general manager over two to four businesses that keep their own workers; he buys for all of them together.</summary>
    public class HoldingTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        internal static Business.Business[] Open(Simulation sim, params string[] types)
        {
            var found = new System.Collections.Generic.List<Business.Business>();
            foreach (string t in types) found.Add(InvoiceTests.Found(sim, t, found.Select(b => b.TileId).ToArray()));
            return found.ToArray();
        }

        internal static Applicant Posted(Simulation sim)
        {
            Ok(sim, new PostJob(Now(sim), HiringRules.HoldingPlace, false));
            return P(sim).ApplicantsFor(HiringRules.HoldingPlace).First();
        }

        private static void Hired(Simulation sim) { Ok(sim, new HireGeneralManager(Now(sim), Posted(sim).Id, OfferLevel.High)); }

        private static void Reconciles(Simulation sim)
        {
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            foreach (Business.Business b in sim.State.Businesses.Businesses) Assert.That(b.Ledger.Reconcile(), Is.Null, "business " + b.Id);
        }

        // AC-9: from the Town; two to four businesses with their own workers; 100, 90, 80, 70%; nothing for one alone; a business you run can't join.
        [Test]
        public void Span()
        {
            Simulation early = Uses.Township();
            Assert.That(early.Execute(new PostJob(Now(early), HiringRules.HoldingPlace, false)).Accepted, Is.False, "from the Town");

            Simulation sim = Uses.Town();
            Business.Business[] b = Open(sim, "flour_mill", "bakery", "dairy", "sweet_shop", "tea_stall");
            Assert.That(sim.Execute(new JoinHolding(Now(sim), b[0].Id)).Reason, Is.EqualTo(RejectReason.NoGeneralManager));
            Hired(sim);
            Assert.That(sim.Execute(new PostJob(Now(sim), HiringRules.HoldingPlace, false)).Reason, Is.EqualTo(RejectReason.HasGeneralManager), "one general manager");
            Ok(sim, new JoinHolding(Now(sim), b[0].Id));
            Assert.That(HoldingRules.Share(sim, b[0]), Is.EqualTo(Fixed.Zero), "one business is not a group");
            for (int i = 1; i < 4; i++) { sim.AdvanceTo(Now(sim) + 60); Ok(sim, new JoinHolding(Now(sim), b[i].Id)); }
            Assert.That(sim.Execute(new JoinHolding(Now(sim), b[4].Id)).Reason, Is.EqualTo(RejectReason.HoldingFull));
            Fixed full = HoldingRules.Discount(sim);
            Assert.That(full, Is.GreaterThan(Fixed.Zero));
            Assert.That(b.Take(4).Select(x => HoldingRules.Share(sim, x)), Is.EqualTo(new[] { full, full * Fixed.Parse("0.9"), full * Fixed.Parse("0.8"), full * Fixed.Parse("0.7") }));
            Ok(sim, new LeaveHolding(Now(sim), b[0].Id));
            Assert.That(HoldingRules.Share(sim, b[1]), Is.EqualTo(full), "the next in line moves up");
            Ok(sim, new LetWorkerGo(Now(sim), b[4].Id));
            Ok(sim, new RunBusinessYourself(Now(sim), b[4].Id));
            Assert.That(sim.Execute(new JoinHolding(Now(sim), b[4].Id)).Reason, Is.EqualTo(RejectReason.CannotJoinHolding), "you run it");
            Reconciles(sim);
        }

        // A mill's crew are at work: they don't answer the board, so nobody on it is refused (a Sprint 42 fault, found at Sprint 48's end).
        [Test]
        public void CrewDoNotApply()
        {
            Simulation sim = Uses.Town();
            Business.Business mill = RiceMill.Open(sim);
            Assert.That(mill.Crewed.Members, Is.Not.Empty, "townspeople in the crew");
            foreach (long place in new[] { HiringRules.HoldingPlace, 0L })
            {
                if (place == HiringRules.HoldingPlace) Ok(sim, new PostJob(Now(sim), place, false));
                Assert.That(HiringRules.TownCandidates(sim, place).Select(c => c.Id).Intersect(mill.Crewed.Members), Is.Empty, "place " + place);
            }
        }

        // AC-9: the base is paid for the rest of the season from your cash; at the close 3% of the group's profit, and the next season's base.
        [Test]
        public void Pay()
        {
            Simulation sim = Uses.Town();
            Business.Business[] b = Open(sim, "flour_mill", "bakery");
            Applicant a = Posted(sim);
            long cash = sim.State.Ledger.Cash;
            Ok(sim, new HireGeneralManager(Now(sim), a.Id, OfferLevel.High));
            Holding h = sim.State.Businesses.Holding;
            Assert.That(h.Wage, Is.GreaterThan(0));
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(PeopleRules.RestOfSeason(sim, h.Wage)), "from your own cash, not a business's");
            foreach (Business.Business x in b) Ok(sim, new JoinHolding(Now(sim), x.Id));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            long closed = sim.Period - 1;
            long group = b.Sum(x => BusinessBooks.NetProfit(x.Reports.Last())); // the profit as the books closed, which the report shows
            long share = group > 0 ? Money.MulRate(group, sim.Config.Game.Managers.Holding.ProfitShare) : 0;
            Assert.That(sim.State.Ledger.Entries.Where(e => e.DescriptionKey == "ledger.generalManagerShare").Sum(e => -e.Postings.Where(p => p.Account == Account.Cash).Sum(p => p.Amount)), Is.EqualTo(share));
            Assert.That(sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.generalManager" && e.Period == sim.Period), Is.EqualTo(1), "the new season's base");
            long before = sim.State.Ledger.Cash;
            Ok(sim, new DismissGeneralManager(Now(sim)));
            Assert.That(sim.State.Businesses.Holding, Is.Null);
            Assert.That(b.Select(x => x.HoldingSince), Is.All.EqualTo(0L), "the group goes with him");
            Assert.That(sim.State.Ledger.Cash, Is.LessThan(before), "severance after his first season");
            Reconciles(sim);
        }

        // ADR 0294: he buys for all together, settled at the close as money back on what each bought from outside since it joined. Your own grain is not bought from outside.
        [Test]
        public void Report()
        {
            Simulation sim = Uses.Town();
            Business.Business[] b = Open(sim, "flour_mill", "bakery");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            sim.AdvanceTo(Now(sim) + 2 * 86_400);
            Hired(sim);
            foreach (Business.Business x in b) Ok(sim, new JoinHolding(Now(sim), x.Id));
            long joined = Now(sim);
            var shares = b.Select(x => HoldingRules.Share(sim, x)).ToArray();
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            long closed = sim.Period - 1;
            for (int i = 0; i < b.Length; i++)
            {
                Business.Business x = b[i];
                long outside = x.Ledger.Entries.Where(e => e.Period == closed && e.SimTime >= joined && HoldingRules.Bought.Contains(e.DescriptionKey))
                    .Sum(e => -e.Postings.Where(p => p.Account == Account.Cash).Sum(p => p.Amount));
                Assert.That(x.HoldingPurchases, Is.EqualTo(outside), "business " + i);
                Assert.That(x.HoldingSaved, Is.EqualTo(Money.RoundToCoin(Money.MulRate(outside, shares[i]))), "business " + i);
                Assert.That(x.Ledger.Entries.Where(e => e.Period == closed && e.DescriptionKey == "ledger.bulkBuying").Sum(e => e.Postings.Where(p => p.Account == Account.Cash).Sum(p => p.Amount)), Is.EqualTo(x.HoldingSaved));
            }
            Assert.That(b.Sum(x => x.HoldingSaved), Is.GreaterThan(0), "the mill and bakery buy from the market");
            Assert.That(HoldingRules.Bought, Does.Not.Contain("ledger.boughtFromFarm").And.Not.Contain("ledger.boughtFromBusiness"));
            Assert.That(sim.State.Businesses.Holding.ReportPeriod, Is.EqualTo(closed + 1));

            // Saved and loaded as it was.
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, 0L), sim.Config, SaveCodec.SchemaVersion);
            Assert.That((r.State.Businesses.Holding.Wage, r.State.Businesses.Businesses[0].HoldingSince, r.State.Businesses.Businesses[0].HoldingSaved),
                Is.EqualTo((sim.State.Businesses.Holding.Wage, b[0].HoldingSince, b[0].HoldingSaved)));
            Reconciles(sim);
        }
    }
}
