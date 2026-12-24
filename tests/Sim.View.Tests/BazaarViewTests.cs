using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The tailor's and the carpenter's screens (spec 043 §3.8, ADR 0302, Preview 57).</summary>
    public class BazaarViewTests
    {
        private static Business Shop(Simulation sim, ShopKind k) { return sim.State.Businesses.Businesses.Last(b => BusinessRules.TypeOf(sim, b).Kind == k); }

        private static int Type(Simulation sim, string id) { return BusinessRules.Defs(sim).IndexOfType(id); }

        [Test]
        public void Research_CountsPieces_AndShowsTheVillagesShop()
        {
            Simulation sim = Situations.Bazaar();
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (var (id, rival) in new[] { ("tailor", "The village tailor"), ("carpenter", "The village carpenter") })
            {
                SheetVm research = BusinessResearchSheet.Build(ctx, Type(sim, id));
                Assert.That(research.Lines.Single(l => l.WhyKey == "shopDemand").Value, Does.EndWith("pieces").Or.EndWith("piece"), id);
                Assert.That(research.Lines.Single(l => l.WhyKey == "shopReference").Label, Is.EqualTo("A piece at the village's"), id);
                LineVm village = research.Lines.Single(l => l.Label == rival);
                Assert.That(village.Value, Does.Contain("coins a piece"), id);
                Assert.That(village.Icon, Is.EqualTo(id), "its own picture, not the halwai's");
            }
        }

        [Test]
        public void Plan_SaysClothOrTimber()
        {
            Simulation sim = Situations.Bazaar();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm tailor = BusinessPlanSheet.Build(ctx, Type(sim, "tailor"), false);
            Assert.That(tailor.Lines.Any(l => l.Label == "Clothes stitched"));
            Assert.That(tailor.Lines.Any(l => l.Label == "Cloth"));
            SheetVm carpenter = BusinessPlanSheet.Build(ctx, Type(sim, "carpenter"), false);
            Assert.That(carpenter.Lines.Any(l => l.Label == "Cots, tables and mending"));
            Assert.That(carpenter.Lines.Any(l => l.Label == "Timber"));
        }

        [Test]
        public void Today_ShowsClothOrTimber_AndTheFamiliesStillSaving()
        {
            Simulation sim = Situations.Bazaar();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm tailor = BusinessSheet.Build(ctx, Shop(sim, ShopKind.Tailor).Id);
            Assert.That(tailor.Lines.Single(l => l.Label == "Cloth on the shelf").Value, Does.Match(@"m, enough for \d+ pieces?"));
            Assert.That(tailor.Lines.Single(l => l.Label == "A piece sells at").Note, Does.Match(@"Stitching .* and 3 m of cloth at "));
            // The parts as shown add up to the price as shown: stitching + 3 × a metre.
            LineVm piece = tailor.Lines.Single(l => l.Label == "A piece sells at");
            long[] n = System.Text.RegularExpressions.Regex.Matches(piece.Note.Replace(",", ""), @"\d+").Select(m => long.Parse(m.Value)).ToArray();
            Assert.That((n[0] + n[1] * n[2]).ToString(), Is.EqualTo(new string(piece.Value.Where(char.IsDigit).ToArray())), piece.Note);
            SheetVm carpenter = BusinessSheet.Build(ctx, Shop(sim, ShopKind.Carpenter).Id);
            Assert.That(carpenter.Lines.Single(l => l.Label == "A piece sells at").Note, Does.StartWith("Timber for it costs "));
            Assert.That(carpenter.Lines.Single(l => l.Label == "Families still saving for furniture").Value, Is.EqualTo(ctx.Fmt.Integer(sim.State.Citizens.Households.Count(h => h.WantsFurniture))));
        }

        [Test]
        public void TheFamilysBudget_ShowsHouseholdGoods()
        {
            Simulation sim = Situations.Bazaar();
            Sim.Core.People.Household x = sim.State.Citizens.Households.First(h => h.Income > 0);
            SheetVm vm = HouseholdSheet.Build(ViewKit2.Context(sim), x.Id);
            PieSliceVm goods = vm.Lines.Where(l => l.Pie != null).SelectMany(l => l.Pie).Single(p => p.Label == "Household goods");
            Assert.That(goods.Percent, Is.InRange(2, 4), "3% of income");
        }

        [Test]
        public void Settings_HasNoQuality_AndThereIsNoOrdersOrSupplyTab()
        {
            Simulation sim = Situations.Bazaar();
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (ShopKind k in new[] { ShopKind.Tailor, ShopKind.Carpenter })
            {
                SheetVm settings = BusinessSheet.Build(ctx, Shop(sim, k).Id, BusinessSheet.Settings);
                Assert.That(settings.Lines.Any(l => l.WhyKey == "shopQuality"), Is.False, k + ": one grade");
                Assert.That(settings.Lines.Single(l => l.WhyKey == "shopPrice").Value, Does.EndWith("coins a piece"), k.ToString());
                Assert.That(settings.Tabs.Select(t => t.Label), Is.EqualTo(new[] { "Today", "Customers", "Books", "Settings" }), k.ToString());
            }
        }
    }
}
