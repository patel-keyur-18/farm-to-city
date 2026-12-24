using NUnit.Framework;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    public partial class GateTests
    {
        // ADR 0307: the Township and Town bots borrow only what they can repay (the playtest town must not carry a foreclosure).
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
            Assert.That(foreclosed, Is.All.Zero, "foreclosures by seed");
        }
    }
}
