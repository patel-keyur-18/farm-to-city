using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Sprint 47's review: the new businesses' books, closing, plan against actual, titles and map.</summary>
    public class ServiceBusinessViewTests
    {
        private static System.Collections.Generic.IEnumerable<Simulation> Four()
        {
            yield return Situations.DairyFarm();
            yield return Situations.PrivateClinic();
            yield return Situations.Hotel();
            yield return Situations.Hardware();
        }

        private static Sim.Core.Business.Business Last(Simulation sim) { return sim.State.Businesses.Businesses.Last(); }

        [Test]
        public void Books_SpeakOfTheirOwnGoodsAndAddUp()
        {
            foreach (Simulation sim in Four())
            {
                ViewContext ctx = ViewKit2.Context(sim);
                var b = Last(sim);
                string type = BusinessRules.TypeOf(sim, b).Id;
                SheetVm vm = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Books);
                foreach (LineVm l in vm.Lines)
                    Assert.That(l.Label, Does.Not.Contain("Atta").And.Not.Contain("Grinding").And.Not.Contain("  "), type);
                BusinessReport r = BusinessBooks.Report(b, sim.Period);
                long Line(int l) { return BusinessBooksSheet.Amount(r, l); }
                long shown = Line(BusinessBooksSheet.Margin) - Line(BusinessBooksSheet.Wages) - Line(BusinessBooksSheet.Rent) - Line(BusinessBooksSheet.Power) - Line(BusinessBooksSheet.Repairs)
                    - Line(BusinessBooksSheet.Depreciation) - Line(BusinessBooksSheet.Interest) - Line(BusinessBooksSheet.Tax);
                Assert.That(shown, Is.EqualTo(BusinessBooks.NetProfit(r)), type + " profit");
                long owns = Line(BusinessBooksSheet.Cash) + Line(BusinessBooksSheet.Stock) + Line(BusinessBooksSheet.Fixed) + Line(BusinessBooksSheet.Animals) + Line(BusinessBooksSheet.Receivable)
                    - Line(BusinessBooksSheet.Payable) - Line(BusinessBooksSheet.Debts) - Line(BusinessBooksSheet.Owed) - Line(BusinessBooksSheet.Outside);
                Assert.That(owns, Is.EqualTo(Line(BusinessBooksSheet.Worth)), type + " worth");
            }
            Simulation farm = Situations.DairyFarm();
            var labels = BusinessSheet.Build(ViewKit2.Context(farm), Last(farm).Id, BusinessSheet.Books).Lines.Select(l => l.Label);
            Assert.That(labels, Does.Contain("Milk sold").And.Contain("Dung sold").And.Contain("Feed").And.Contain("Vet and vaccine").And.Contain("Animals, at cost"));
        }

        [Test]
        public void ClosingAFarm_CountsItsAnimals()
        {
            Simulation sim = Situations.DairyFarm();
            var b = Last(sim);
            BusinessCloseSheet.Figures(sim, b, out _, out _, out _, out long net);
            long cash = sim.State.Ledger.Cash;
            Assert.That(net, Is.GreaterThan(0));
            Assert.That(sim.Execute(new CloseBusiness(sim.State.Clock.SimTime, b.Id)).Accepted, Is.True);
            Assert.That(sim.State.Ledger.Cash - cash, Is.EqualTo(net).Within(200));
            Assert.That(BusinessCloseSheet.Build(ViewKit2.Context(Situations.DairyFarm()), 1).Lines.Select(l => l.Label), Does.Contain("The animals, sold"));
        }

        [Test]
        public void PlanAgainstActual_NeverSpeaksOfWheat()
        {
            foreach (Simulation sim in Four())
            {
                ViewContext ctx = ViewKit2.Context(sim);
                var b = Last(sim);
                foreach (int line in BusinessBooksSheet.PlanLinesOf(ctx, b))
                    Assert.That(BusinessBooksSheet.Reason(ctx, b, line), Does.Not.Contain("wheat").And.Not.Contain("ground"), BusinessRules.TypeOf(sim, b).Id + " line " + line);
            }
        }

        [Test]
        public void PlanTitlesAndWarningsNameTheirBusiness()
        {
            ViewContext ctx = ViewKit2.Context(Situations.Hotel());
            foreach (string type in new[] { "dairy_farm", "private_clinic", "hotel" })
            {
                foreach (string line in new[] { "sales", "cost", "repairs", "depreciation", "profit", "cash", "payback" })
                    Assert.That((ctx.Strings.Has("why.plan." + line + "." + type + ".title"), ctx.Strings.Has("why.plan." + line + ".title." + type)), Is.EqualTo((false, true)), line + " " + type);
                Assert.That(ctx.Strings.Has("why.plan.lesson." + type), Is.True, type);
                Assert.That(ctx.Strings.Has("business.shortCash." + type), Is.True, type);
            }
        }

        [Test]
        public void NobodyWaitsWithGrainOutside_WhatDoesNotGrind()
        {
            foreach (Simulation sim in Four())
            {
                long id = Last(sim).Id;
                sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + 10 * 3600);
                MapVm map = MapView.Build(ViewKit2.Clear(sim));
                Assert.That(map.People.Where(p => p.Key.StartsWith("customer:" + id + ":") && p.Look != "town_f" && p.Look != "town_m"), Is.Empty);
                Assert.That(map.People.Where(p => p.Key.StartsWith("customer:" + id + ":")), Is.Empty);
            }
        }
    }
}
