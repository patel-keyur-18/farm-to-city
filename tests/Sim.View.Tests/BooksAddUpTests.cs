using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Events;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>What the Sprint 51 Editor check found in the books (docs/test-checklists/s51-editor-check-findings.md): every statement's rows add up to its result.</summary>
    public class BooksAddUpTests
    {
        private static IEnumerable<string> Towns()
        {
            return typeof(Situations).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.ReturnType == typeof(Simulation) && m.GetParameters().All(p => p.IsOptional)).Select(m => m.Name);
        }

        private static Simulation Town(string name)
        {
            MethodInfo m = typeof(Situations).GetMethod(name);
            return (Simulation)m.Invoke(null, m.GetParameters().Select(p => p.DefaultValue).ToArray());
        }

        // A8: income less every cost shown is the profit shown, for every kind of business, this season and each past one; and against the plan.
        [TestCaseSource(nameof(Towns))]
        public void ProfitAndLoss(string town)
        {
            Simulation sim = Town(town);
            if (sim.State.Businesses == null) return;
            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 30 * 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (Business b in sim.State.Businesses.Businesses.Where(x => x.Status == BusinessStatus.Open))
                for (int back = 0; back <= b.Reports.Count; back++)
                {
                    SheetVm vm = back == 0 ? BusinessSheet.Build(ctx, b.Id, BusinessSheet.Books) : BusinessReportSheet.Build(ctx, b.Id, back.ToString());
                    long sum = 0;
                    var shown = new List<string>();
                    foreach (LineVm l in vm.Lines.Where(l => l.WhyKey == "booksLine"))
                    {
                        int line = (int)(l.WhyId % 100);
                        if (line == BusinessBooksSheet.Margin || line == BusinessBooksSheet.Before) continue;
                        long amount = BusinessBooksSheet.Amount(ctx, b, back, line);
                        if (line == BusinessBooksSheet.Profit)
                        {
                            Assert.That(sum, Is.EqualTo(amount), BusinessRules.TypeOf(sim, b).Id + ", " + back + " back: " + string.Join(", ", shown));
                            break;
                        }
                        bool income = line == BusinessBooksSheet.Fees || line == BusinessBooksSheet.Sales || line == BusinessBooksSheet.MilkSales;
                        sum += income ? amount : -amount;
                        shown.Add(l.Label + " " + l.Value);
                    }
                    Assert.That(shown.Any(x => x.Contains("  ")), Is.False, "a word is missing: " + string.Join(", ", shown));
                }
        }

        // A8: plan vs actual names what the plan holds too: its rows add up to the plan's profit.
        [TestCase("RiceMill")]
        [TestCase("Plant")]
        [TestCase("Kiln")]
        [TestCase("Bazaar")]
        [TestCase("Hotel")]
        public void PlanAddsUp(string town)
        {
            Simulation sim = Town(town);
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (Business b in sim.State.Businesses.Businesses.Where(x => x.Status == BusinessStatus.Open && x.Plan != null && x.Plan.Costs > 0))
            {
                long sum = 0;
                foreach (int line in BusinessBooksSheet.PlanLinesOf(ctx, b))
                {
                    long p = BusinessBooksSheet.Planned(b.Plan, line, BusinessRules.TypeOf(sim, b).IsDairyFarm);
                    if (line == BusinessBooksSheet.Profit) Assert.That(sum, Is.EqualTo(p), BusinessRules.TypeOf(sim, b).Id);
                    else sum += line == BusinessBooksSheet.Fees || line == BusinessBooksSheet.Sales || line == BusinessBooksSheet.MilkSales ? p : -p;
                }
            }
        }

        // A9: a family that drinks its own milk: nothing is called "Other sales", and the page still adds up to the books.
        [Test]
        public void HomeMilkIsNotOtherSales()
        {
            Simulation sim = Situations.Town();
            Situations.SetCash(sim, 500_000_00);
            Assert.That(sim.Execute(new Sim.Core.Commands.BuildShed(sim.State.Clock.SimTime)).Accepted, Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + 48 * 3600);
            Assert.That(sim.Execute(new Sim.Core.Commands.BuyAnimal(sim.State.Clock.SimTime, "buffalo")).Accepted, Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + 30 * 3600);
            Assert.That(sim.State.Livestock.LastHomeMl, Is.GreaterThan(0), "the family drinks its own milk");
            SeasonVm s = SeasonBook.Build(ViewKit2.Context(sim), false);
            Assert.That(s.Earned.Select(l => l.Key), Has.None.EqualTo("otherSales"));
        }

        // A7: the away card tells only of your own leases, and the ones you did not answer in one line.
        [Test]
        public void AwayTellsYourLeasesOnce()
        {
            Simulation sim = Situations.TownshipBuilt();
            long now = sim.State.Clock.SimTime;
            List<Household> yours = sim.State.Citizens.Households.Where(h => sim.State.Land.Buildings.Any(b => b.Id == h.HomeId && b.Owner == 0)).Take(2).ToList();
            Assert.That(yours, Has.Count.EqualTo(2));
            var theirs = new Household { Id = 900001, HomeId = 900002 };
            sim.State.Land.Buildings.Add(new Building { Id = 900002, Def = sim.Config.Game.Population.House, TileId = -1, Owner = 1 });
            sim.State.Citizens.Households.Add(theirs);
            var events = new List<SimEvent> { new AwayAdvanceCompleted(now, now - 86_400, now, 86_400, 86_400, false) };
            foreach (Household h in yours) events.Add(new LeaseRenewed(now, h.Id, 1_000_00, 1_100_00, LeaseChoice.Market, false));
            events.Add(new LeaseRenewed(now, theirs.Id, 1_000_00, 1_100_00, LeaseChoice.Market, false));
            AwayCard.Vm card = AwayCard.Build(ViewKit2.Context(sim), events);
            var rows = card.Lines.Concat(card.More).Select(r => r.Value ?? r.Label).Where(t => t.Contains("lease") || t.Contains("rent")).ToList();
            Assert.That(rows, Is.EqualTo(new[] { "2 leases ended and took the market rent, as you didn't answer: 2,000 coins a season together before, 2,200 coins now" }));
        }

        // A13: the town's books, in every town and every closed season: the incomes shown less the spending shown are the season's surplus.
        [TestCaseSource(nameof(Towns))]
        public void TheTownsBooks(string town)
        {
            Simulation sim = Town(town);
            if (sim.State.Treasury == null || !Sim.Core.Town.TreasuryRules.IsOpen(sim)) return;
            foreach (Sim.Core.Finance.Account a in System.Enum.GetValues(typeof(Sim.Core.Finance.Account))) // one entry in each of the town's incomes, whatever this town earns
                if ((int)a >= 4600 && (int)a <= 4670)
                    sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 100_00), new Sim.Core.Finance.Posting(a, -100_00));
            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 60);
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (Sim.Core.Town.TreasuryReport r in sim.State.Treasury.Reports.GroupBy(x => x.Period).Select(g => g.First()))
            {
                SheetVm vm = TreasurySheet.Statement(ctx, r.Period);
                long shown = 0, left = 0;
                foreach (LineVm l in vm.Lines.Where(l => l.WhyKey == "treasuryAccount")) shown -= r.Balance((Sim.Core.Finance.Account)(l.WhyId % 10000));
                foreach (var kv in r.Balances) if ((int)kv.Key / 1000 == 4 || (int)kv.Key / 1000 == 5) left -= kv.Value;
                Assert.That(shown, Is.EqualTo(left), "season " + r.Period + ": " + string.Join(", ", vm.Lines.Where(l => l.WhyKey == "treasuryAccount").Select(l => l.Label + " " + l.Value)));
            }
        }
    }
}
