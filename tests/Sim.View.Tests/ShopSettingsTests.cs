using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Preview 65 A (finding B20, ADR 0324): a shop's Settings open on what you set for the day, every choice a button and the one in use green.</summary>
    public class ShopSettingsTests
    {
        private static SheetVm Settings(Simulation sim, Business b) { return BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings); }

        private static Business Of(Simulation sim, string type) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == type); }

        private static LineVm Strip(Simulation sim, Business b, string why, long about = -1)
        {
            return Settings(sim, b).Lines.First(l => l.Tabs != null && l.WhyKey == why && (about < 0 || l.WhyId == about));
        }

        private static IEnumerable<(Simulation Sim, Business Shop)> OpenShops()
        {
            foreach (Simulation sim in new[] { Situations.Shops(), Situations.Kirana(), Situations.Bazaar(), Situations.Commerce() })
                foreach (Business b in sim.State.Businesses.Businesses)
                    if (b.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, b).IsShop) yield return (sim, b);
        }

        // The day's settings lead, then marketing, the manager and benefits; cash, worth and closing come last.
        [Test]
        public void Order_DayFirst_ClosingLast()
        {
            var kinds = new HashSet<string>();
            foreach ((Simulation sim, Business b) in OpenShops())
            {
                string type = BusinessRules.TypeOf(sim, b).Id;
                kinds.Add(type);
                List<LineVm> lines = Settings(sim, b).Lines;
                int At(System.Func<LineVm, bool> f) => lines.FindIndex(l => f(l));
                Assert.That(lines[0].Tabs, Is.Not.Null, type + " opens on a choice, not on its manager");
                var order = new[]
                {
                    At(l => l.WhyKey == "shopPrice"), At(l => l.IsHeader && l.Label == "Marketing"), At(l => l.IsHeader && l.Label == "Manager"),
                    At(l => l.WhyKey == "benefit"), At(l => l.WhyKey == "businessCash"), At(l => l.WhyKey == "businessWorth"), At(l => l.Action != null && l.Action.Id == "closeBusiness"),
                }.Where(i => i >= 0).ToList();
                Assert.That(order, Is.Ordered, type);
                Assert.That(order.Last(), Is.EqualTo(lines.Count - 1), type + ": closing is the last row");
                Assert.That(lines.Any(l => l.Action != null && l.Action.Label == "Change"), Is.False, type + ": no Change that hides the choices");
            }
            Assert.That(kinds.Count, Is.GreaterThanOrEqualTo(5), string.Join(" ", kinds));
        }

        // Every row of choices shows the one in use once, no two alike, and one tap on any other sets exactly that one.
        [Test]
        public void EveryChoice_OneTap()
        {
            int taps = 0;
            foreach ((Simulation sim, Business b) in OpenShops())
            {
                string type = BusinessRules.TypeOf(sim, b).Id;
                foreach (LineVm row in Settings(sim, b).Lines.Where(l => l.Tabs != null))
                {
                    string where = type + " / " + row.Label;
                    Assert.That(row.Tabs.Count(t => t.Id == row.TabOn), Is.EqualTo(1), where);
                    Assert.That(row.Tabs.Select(t => t.Label), Is.Unique, where);
                    Assert.That(WhyView.Has(row.WhyKey), Is.True, where);
                    if (row.WhyKey == GrowthSheet.MarketingWhy) continue; // it costs money: its own card asks first
                    foreach (ActionVm other in row.Tabs.Where(t => t.Id != row.TabOn))
                    {
                        Assert.That(sim.Execute(other.Create(sim.State.Clock.SimTime)).Accepted, Is.True, where + " → " + other.Label);
                        Assert.That(Strip(sim, b, row.WhyKey, row.WhyId).TabOn, Is.EqualTo(other.Id), where + " → " + other.Label);
                        taps++;
                    }
                }
            }
            Assert.That(taps, Is.GreaterThan(30));
        }

        // The owner's example: 20% dearer is one tap, never through 10% less; prices run from cheapest to dearest.
        [Test]
        public void SweetShop_Price()
        {
            Simulation sim = Situations.Shops();
            Business b = Of(sim, "sweet_shop");
            LineVm price = Strip(sim, b, "shopPrice");
            Assert.That(price.Label, Is.EqualTo("Price a kg"));
            Assert.That(price.Tabs.Select(t => t.Detail), Is.EqualTo(new[] { "10% less", "usual", "10% more", "20% more" }));
            Assert.That(price.Tabs.Select(t => decimal.Parse(t.Label, System.Globalization.CultureInfo.InvariantCulture)), Is.Ordered.Ascending);
            Assert.That(sim.Execute(price.Tabs[3].Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(b.PriceFactor, Is.EqualTo(Fixed.FromInt(12) / Fixed.FromInt(10)).Or.EqualTo(Fixed.Parse("1.2")));
            Assert.That(Strip(sim, b, "shopQuality").Tabs.Select(t => t.Detail), Is.EqualTo(new[] { null, "pure ghee, fresh daily" }));
            int rasgulla = sim.Config.Game.Market.IndexOf("rasgulla");
            LineVm kg = Strip(sim, b, "recipeMix", BusinessWords.GoodId(b.Id, rasgulla));
            Assert.That(kg.Label, Is.EqualTo("Rasgulla, kg a day"));
            Assert.That(kg.Tabs[0].Label, Is.EqualTo("None"));
            WhyVm why = WhyView.Build(ViewKit2.Context(sim), kg.WhyKey, kg.WhyId);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Your customers would buy, about").And.Not.Contain("The shops buy each morning"), "it sells over its own counter");
        }

        // Hours changed can always be put back: a kirana's own 7:00 to 21:00 stays among the choices.
        [Test]
        public void Kirana_KeepsItsOwnHours()
        {
            Simulation sim = Situations.Kirana();
            Business b = Of(sim, "kirana");
            LineVm hours = Strip(sim, b, "businessHours");
            string usual = hours.TabOn;
            Assert.That(sim.Execute(hours.Tabs.First(t => t.Id != usual).Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(Strip(sim, b, "businessHours").Tabs.Select(t => t.Id), Does.Contain(usual));
        }

        // A manager's shop: his section first, and what he sets each morning is a plain row with no choices.
        [Test]
        public void Managed_HisSectionFirst()
        {
            Simulation sim = Situations.Kirana();
            Business b = Of(sim, "kirana");
            Assert.That(sim.Execute(new PostJob(sim.State.Clock.SimTime, HiringRules.ManagerPlace, false)).Accepted, Is.True);
            Applicant a = Situations.ManagerApplicant(sim);
            if (b.Worker != WorkerKind.None && b.Worker != WorkerKind.Founder) sim.Execute(new LetWorkerGo(sim.State.Clock.SimTime, b.Id));
            Assert.That(sim.Execute(new HireManager(sim.State.Clock.SimTime, a.Id, b.Id, OfferLevel.High)).Accepted, Is.True);
            List<LineVm> lines = Settings(sim, b).Lines;
            Assert.That(lines[0].IsHeader && lines[0].Label == "Manager", Is.True);
            foreach (LineVm l in lines.Where(l => l.WhyKey == "shopPrice" || l.WhyKey == "shopPutOut"))
            {
                Assert.That(l.Tabs, Is.Null, l.Label);
                Assert.That(l.Action, Is.Null, l.Label);
                Assert.That(l.Note, Does.StartWith("Set each morning by"), l.Label);
                Assert.That(l.Value, Is.Not.Empty, l.Label);
            }
            LineVm hours = lines.First(l => l.WhyKey == "businessHours");
            Assert.That(hours.Tabs, Is.Null);
            Assert.That(hours.Note, Does.StartWith("Set each morning by"), "the hours too (ADR 0378)");
        }
    }
}
