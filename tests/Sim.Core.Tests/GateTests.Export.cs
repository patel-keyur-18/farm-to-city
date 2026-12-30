using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Finance;
using Sim.Core.Maths;

namespace Sim.Core.Tests
{
    /// <summary>US-356's balance (spec 052 §3.1, AC-11): what the export house leaves a season on a large textile mill's cloth, on a first contract and with the city's full trust.</summary>
    public partial class GateTests
    {
        [Test]
        public void ExportTargets()
        {
            // Cash a season with a hired head, before the plot's rent, wear and tax, in first-year coins: the spec's about 57,000 and 3,00,000 for a mill that runs full.
            double first = Median(ExportSeasons(0)), full = Median(ExportSeasons(100));
            TestContext.Out.WriteLine("EXPORT HOUSE large textile mill: " + first.ToString("0") + " a season on a first contract, " + full.ToString("0") + " with full trust; payback at full trust " + (800_000 / full).ToString("0.0"));
            Assert.That(first, Is.InRange(25_000.0, 90_000.0));
            Assert.That(full, Is.InRange(200_000.0, 340_000.0));
        }

        private static List<double> ExportSeasons(int trust)
        {
            var left = new List<double>();
            for (int i = 0; i < TextileSeeds; i++)
            {
                Simulation sim = MillKit.City((ulong)(i + 1));
                Business.Business house = ExportKit.Open(sim);
                MillKit.Open(sim, 2);
                MallKit.Close(sim); // the season the mill opened in
                PlayDays(sim, 4, x => { Calm(sim); sim.State.Treasury.Condition[5] = Fixed.One; });
                MallKit.Close(sim); // a full season is made and counted
                int cloth = ExportKit.Good(sim, "cloth");
                ExportKit.Sign(sim, "cloth", ExportRules.Amount(sim, cloth, ExportRules.MadeOf(sim, cloth).Last, trust), trust);
                PlayDays(sim, 13, x => { Calm(sim); sim.State.Treasury.Condition[5] = Fixed.One; });
                GrowthReconciles(sim);
                foreach (BusinessReport r in house.Reports.Skip(house.Reports.Count - 3))
                    left.Add(ItKit.Coins(sim, BusinessBooks.NetProfit(r) + r.Balance(Account.Depreciation) + r.Balance(Account.BusinessTax) + r.Balance(Account.Rent)));
            }
            return left;
        }
    }
}
