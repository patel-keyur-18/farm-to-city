using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-354's balance (spec 051 §9, AC-13): what a full mall leaves a season in a City of 1,500, at base prices, and how soon it pays for itself.</summary>
    public partial class GateTests
    {
        [Test]
        public void MallTargets()
        {
            var left = new List<double>();
            for (int i = 0; i < TextileSeeds; i++)
            {
                Simulation sim = MallKit.City(1500, (ulong)(i + 1));
                Business.Business b = MallKit.Open(sim);
                MallKit.Fill(sim, b);
                Assert.That(MallRules.LetUnits(sim, b), Is.EqualTo(12), "full at 1,500 people");
                PlayDays(sim, 13, d => { Calm(sim); sim.State.Treasury.Condition[5] = Fixed.One; });
                GrowthReconciles(sim);
                // Cash a season before wear and tax, in first-year coins: what the owner was told (about 74,000).
                foreach (BusinessReport r in b.Reports.Skip(1)) left.Add((BusinessBooks.NetProfit(r) + r.Balance(Account.Depreciation) + r.Balance(Account.BusinessTax)) / (double)Coin / ((double)sim.State.Market.PriceIndex.Raw / (1L << Fixed.FractionBits)));
            }
            left.Sort();
            double median = left[left.Count / 2];
            TestContext.Out.WriteLine("MALL left a season median " + median.ToString("0") + ", 10th " + left[left.Count / 10].ToString("0") + ", 90th " + left[left.Count * 9 / 10].ToString("0") + " over " + left.Count + " seasons; payback " + (1_000_000 / median).ToString("0.0"));
            Assert.That(median, Is.InRange(53_000.0, 107_000.0), "about 80,000, within a third");
            Assert.That(1_000_000 / median, Is.InRange(12.0, 14.0), "payback in seasons, before wear and tax (spec 051 §9)");

            // The big tenants are worth having, not a must: the best mix beats twelve small shops by 5 to 20%.
            Simulation one = MallKit.City(1500);
            MallDef def = MallKit.Def(one).Mall;
            long money = MallRules.MoneyAhead(one, def);
            long Rents(List<MallTradeDef> shops) { List<long> sales = MallRules.Sales(def, shops, money, false); return shops.Select((t, k) => MallRules.Rent(one, def, t, sales[k], 0)).Sum(); }
            List<MallTradeDef> small = def.Trades.Where(t => !t.Anchor).SelectMany(t => new[] { t, t }).ToList();
            double better = (double)Rents(MallRules.Best(one, def, 12)) / Rents(small);
            TestContext.Out.WriteLine("MALL best mix over twelve small shops " + better.ToString("0.00"));
            Assert.That(better, Is.InRange(1.05, 1.20));
        }
    }
}
