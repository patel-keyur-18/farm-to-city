using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-355's balance (spec 051 §9, AC-13): what 20 desks leave a season with 8 graduates and with 20, and projects against steady work over many seasons.</summary>
    public partial class GateTests
    {
        [Test]
        public void ItFirmTargets()
        {
            // Cash a season before wear, tax and the plot's rent, in first-year coins: spec 051 §9's about 70,000 with 12 outsiders, 2,00,000 with none.
            double eight = Median(ItSeasons(8, 0)), all = Median(ItSeasons(20, 0));
            TestContext.Out.WriteLine("IT FIRM 20 desks, steady: " + eight.ToString("0") + " a season with 8 graduates, " + all.ToString("0") + " with 20; payback " + (1_400_000 / eight).ToString("0.0") + " and " + (1_400_000 / all).ToString("0.0"));
            // A usual head's skill and mood bring a few hundredths over the plan's round pay a desk, which 20 desks turn into 20,000 to 50,000 more than the plan promises.
            Assert.That(eight, Is.InRange(60_000.0, 150_000.0));
            Assert.That(all, Is.InRange(190_000.0, 290_000.0));
            Assert.That(1_400_000 / all, Is.InRange(5.0, 8.0), "payback with your own graduates, before wear");

            // What the clients pay, over many seasons: projects 5 to 10% more on average, by the chance itself (a season's roll is one draw).
            ItFirmDef d = ItKit.Def(ItKit.City(0)).It;
            double chance = (double)d.LeaveChance.Raw / (1L << Fixed.FractionBits);
            Assert.That(d.ProjectPay * (1 - chance) / d.SteadyPay, Is.InRange(1.05, 1.10));
        }

        private static double Median(List<double> x) { x.Sort(); return x[x.Count / 2]; }

        private static List<double> ItSeasons(int graduates, int projects)
        {
            var left = new List<double>();
            for (int i = 0; i < TextileSeeds; i++)
            {
                Simulation sim = ItKit.City(graduates, 300, (ulong)(i + 1)); // its clients are elsewhere: the town's size changes nothing
                Business.Business b = ItKit.Open(sim, 1);
                Ok(sim, new SetDesks(Uses.T(sim), b.Id, projects));
                PlayDays(sim, 13, x => { Calm(sim); sim.State.Treasury.Condition[5] = Fixed.One; });
                GrowthReconciles(sim);
                if (i == 0) TestContext.Out.WriteLine("IT FIRM head's output " + ((double)ItFirmRules.Output(sim, b).Raw / (1L << Fixed.FractionBits)).ToString("0.000"));
                foreach (BusinessReport r in b.Reports.Skip(1))
                    left.Add(ItKit.Coins(sim, BusinessBooks.NetProfit(r) + r.Balance(Account.Depreciation) + r.Balance(Account.BusinessTax) + r.Balance(Account.Rent)));
            }
            return left;
        }
    }
}
