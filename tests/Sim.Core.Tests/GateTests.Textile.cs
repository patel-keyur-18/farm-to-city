using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Finance;
using Sim.Core.Maths;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-353's balance (spec 050 §3.3, §9, AC-12): the textile mill's hired profit a season by size at base prices, and its payback.</summary>
    public partial class GateTests
    {
        private static int TextileSeeds { get { return int.TryParse(System.Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : PlantSeeds; } }

        private enum Cards { None, Answered, Left }

        // The town's events are in, answered as an ordinary player would, in a town whose one business is the mill, so every event of a business lands on it: the hardest case.
        // With them cleared, as the food plant's targets are, it earns more; that figure is printed beside it.
        // Over 1,000 towns: 98,000, 180,000 and 267,000 a season; the groups of 200 lie from 80,000 to 119,000 for the small mill, and in step for the others (ADR 0374; the owner kept the mill as it is, 2026-12-30).
        [TestCase(0, 65_000, 145_000)]
        [TestCase(1, 120_000, 265_000)]
        [TestCase(2, 175_000, 400_000)]
        public void TextileTargets(int size, long low, long high)
        {
            double calm = TextileProfit(size, Cards.None, out double cost), played = TextileProfit(size, Cards.Answered, out _), left = TextileProfit(size, Cards.Left, out _);
            double room = TextileSeeds < 100 ? 1.5 : 1; // a push plays 8 towns and a local run a few: the middle of so few swings more (1,47,843 on seeds 1 to 8)
            Assert.That(played, Is.InRange(low / room, high * room), "the median season's profit is inside the band");
            Assert.That(left, Is.GreaterThan(0), "every card left unanswered: the head deals with it (spec 050 G7), and it still pays");
            Assert.That(cost / played, Is.InRange(9.0 / room, 24.0 * room), "payback in seasons, the hardest case");
            Assert.That(cost / calm, Is.GreaterThan(4.0), "and never quick, with nothing going wrong");
        }

        // What an ordinary player taps: a second supplier in a strike, the quick repair of a breakdown, ready for a fire; else the card's free choice.
        private static void AnswerWell(Simulation sim)
        {
            CashTo(sim, 5_000_000 * Coin);
            foreach (Town.PendingEvent p in sim.State.Township.Events.Waiting.ToList())
            {
                var choices = sim.Config.Game.Events.Events[p.Def].Choices.Select(c => c.Id).ToList();
                int pick = System.Math.Max(0, new[] { "second", "rush", "prepare" }.Select(id => choices.IndexOf(id)).DefaultIfEmpty(-1).Max());
                sim.Execute(new Commands.AnswerEvent(sim.State.Clock.SimTime, p.Id, pick));
            }
        }

        private static double TextileProfit(int size, Cards cards, out double cost)
        {
            var profits = new System.Collections.Generic.List<double>();
            cost = 0;
            for (int i = 0; i < TextileSeeds; i++)
            {
                Simulation sim = MillKit.City((ulong)(i + 1));
                Business.Business b = MillKit.Open(sim, size);
                TruckKit.PaveAll(sim);
                PlayDays(sim, 16, d => { if (cards == Cards.None) Calm(sim); else if (cards == Cards.Answered) AnswerWell(sim); TruckKit.PaveAll(sim); sim.State.Treasury.Condition[5] = Fixed.One; });
                GrowthReconciles(sim);
                var full = b.Reports.Skip(1).ToList();
                if (full.Count == 0) continue;
                profits.Add(full.Average(r => (double)BusinessBooks.NetProfit(r)) / Coin);
                if (i == 0) cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, size) / (double)Coin;
            }
            profits.Sort();
            double median = profits[profits.Count / 2];
            TestContext.Out.WriteLine("TEXTILE size " + size + (cards == Cards.None ? " (no events)" : cards == Cards.Left ? " (cards left unanswered)" : "") + ": profit a season median " + median.ToString("0") + ", 10th " + profits[profits.Count / 10].ToString("0") + ", 90th " + profits[profits.Count * 9 / 10].ToString("0")
                + " over " + profits.Count + " seeds; payback " + (cost / median).ToString("0.0") + " seasons");
            return median;
        }
    }
}
