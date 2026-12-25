using System.Linq;
using NUnit.Framework;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    public partial class GateTests
    {
        // ADR 0308: the Township and Town bots borrow only what they can repay. A disaster bill can still sink one (4 of 200, ADR 0313), as the game allows, so the
        // limit is 1 town in 20; the playtest town itself has none (PlaytestTownTests).
        // FTC_SEEDS, default 3; 200 at the sprint's end.
        [Test, Category("Balance")]
        public void TownBotKeepsItsLand()
        {
            string env = System.Environment.GetEnvironmentVariable("FTC_SEEDS");
            int seeds = env == null ? 3 : int.Parse(env);
            var foreclosed = new int[seeds];
            SimConfig config = Live();
            Runs.Each(seeds, i =>
                foreclosed[i] = Economy.RunBot(config, new TownBot(), 70, (ulong)(i + 1), null).Sim.State.Credit.Foreclosures);
            Assert.That(foreclosed.Count(f => f > 0), Is.LessThanOrEqualTo(seeds / 20), "towns foreclosed, by seed: " + string.Join(" ", foreclosed));
        }
    }
}
