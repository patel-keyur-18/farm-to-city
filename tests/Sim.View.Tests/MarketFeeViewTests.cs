using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The market fee's screens (spec 040 §7, Preview 29).</summary>
    public class MarketFeeViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Calm(Simulation sim, long seconds)
        {
            for (long end = Now(sim) + seconds; Now(sim) < end;)
            {
                sim.State.Township.Events.Effects.Clear();
                sim.AdvanceTo(System.Math.Min(end, Now(sim) + 3600));
            }
        }

        private static void WhysResolve(Simulation sim, SheetVm vm)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey == "shopFee" || l.WhyKey == "taxMarket"))
                WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
        }

        private static (Simulation, Business) Stall()
        {
            Simulation sim = Situations.Estate(); // the Town
            Situations.Ok(sim, new FoundBusiness(Now(sim), "tea_stall", 0, 200_000_00, false, null, 0));
            Business b = sim.State.Businesses.Businesses.Last();
            Situations.Hire(sim);
            Calm(sim, b.ReadyAt - Now(sim) + 86_400);
            return (sim, b);
        }

        [Test]
        public void SliderSheetsAndBooks()
        {
            (Simulation sim, Business b) = Stall();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(BusinessSheet.Build(ctx, b.Id, "settings").Lines.Select(l => l.Label), Has.None.EqualTo("What a shopper pays"), "nothing at 0%");

            LineVm fee = TaxSheet.Build(ctx).Lines.Single(l => l.Label == "Market fee");
            Assert.That((fee.Amount.Max, fee.Amount.Start, fee.Amount.Words(20)), Is.EqualTo((20L, 0L, "2.0%")));
            Assert.That(fee.Amount.Pick(20).Note, Does.StartWith("+").And.Contain("cup of chai").And.Contain("fewer sweets"));
            Assert.That(fee.Amount.Pick(0).Note, Does.StartWith("Nothing is charged."));
            Assert.That(TaxSheet.Build(ViewKit2.Context(Situations.Township())).Lines.Select(l => l.Label), Has.None.EqualTo("Market fee"), "from the Town");

            Situations.Ok(sim, (SetTaxRate)fee.Amount.Set(20).Create(Now(sim)));
            Calm(sim, (Now(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason - Now(sim) + 2 * 86_400);
            ctx = ViewKit2.Context(sim);
            SheetVm settings = BusinessSheet.Build(ctx, b.Id, "settings"), today = BusinessSheet.Build(ctx, b.Id);
            Assert.That(settings.Lines.Single(l => l.Label == "What a shopper pays").Note, Does.Contain("market fee for the town"));
            Assert.That(today.Lines.Select(l => l.Label), Does.Contain("Market fee for the town"));
            WhysResolve(sim, settings);
            WhysResolve(sim, today);
            WhysResolve(sim, TaxSheet.Build(ctx));

            Calm(sim, sim.Clock.SecondsPerSeason);
            ctx = ViewKit2.Context(sim);
            SheetVm books = TreasurySheet.Statement(ctx, sim.State.Treasury.Reports.Last().Period, TreasurySheet.InOut);
            LineVm row = books.Lines.Single(l => l.Label == "Market fees");
            var payers = WhyView.Build(ctx, row.WhyKey, row.WhyId).Rows.Select(r => r.Label).ToList();
            Assert.That(payers, Has.Some.EndsWith("· Tea stall"));
            Assert.That(payers, Has.None.Contains(":"), "each payer by name, not by id");
        }
    }
}
