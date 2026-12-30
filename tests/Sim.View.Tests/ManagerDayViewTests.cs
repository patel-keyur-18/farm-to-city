using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>ADR 0378 (Preview 95): what a manager sets each morning, on the pages of every kind of business: no button of a daily choice is left, each row says who sets it, and what is yours keeps its button.</summary>
    public class ManagerDayViewTests
    {
        internal static readonly System.Type[] Daily =
        {
            typeof(SetShop), typeof(SetStallGoods), typeof(SetMix), typeof(SetMillShare), typeof(SetBuyOnlyIfPays), typeof(SetPlantLine), typeof(SetDesks), typeof(SetFeePreset), typeof(SetTuitionFee), typeof(SetDish),
        };

        private static Business Of(Simulation sim, string id) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == id && b.Status == BusinessStatus.Open); }

        private static Worker Manage(Simulation sim, Business b, ManagerTarget goal = ManagerTarget.Profit, int style = 0)
        {
            long t = sim.State.Clock.SimTime;
            if (b.Worker == WorkerKind.Citizen || b.Worker == WorkerKind.Neighbour) sim.Execute(new LetWorkerGo(t, b.Id));
            b.Ledger.Post(t, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 5_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.OwnersCapital, -5_000_000_00));
            var a = new Applicant { Id = 990_000 + b.Id, Name = new PersonName(3), Skill = 80, Trait1 = 0, Trait2 = 1, Place = HiringRules.ManagerPlace };
            sim.State.People.Applicants.Add(a);
            ManagerRules.Hire(sim, a, 10_000_00, 0, b);
            Worker m = ManagerRules.Of(sim, b.Id);
            m.Mgr.Target = goal;
            m.Mgr.Style = style;
            ManagerChoices.Set(sim, b, sim.Config.Game.Managers.Styles[style], goal);
            return m;
        }

        internal static IEnumerable<ActionVm> Buttons(SheetVm vm)
        {
            foreach (LineVm l in vm.Lines)
            {
                if (l.Action != null) yield return l.Action;
                if (l.Also != null) yield return l.Also;
                foreach (ActionVm a in (l.Tabs ?? new List<ActionVm>()).Concat(l.Buttons ?? new List<ActionVm>())) yield return a;
            }
        }

        private static IEnumerable<SheetVm> Pages(Simulation sim, Business b)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm first = BusinessSheet.Build(ctx, b.Id);
            foreach (ActionVm tab in first.Tabs) yield return BusinessSheet.Build(ctx, b.Id, tab.Opens.Value.Arg);
            if (b.Plant != null) for (int i = 0; i < b.Plant.On.Length; i++) yield return PlantSheets.Line(ctx, b.Id, i.ToString());
        }

        // Every kind a manager can run: on no page is a daily choice still a button, yet the same page has it when you run it; and every *Why?* opens.
        [TestCase("Mill", "flour_mill", 3)]
        [TestCase("Bakery", "bakery", 3)]
        [TestCase("Dairy", "dairy", 4)]
        [TestCase("Shops", "veg_stall", 4)]
        [TestCase("Shops", "tea_stall", 4)]
        [TestCase("Kirana", "kirana", 4)]
        [TestCase("Bazaar", "tailor", 2)]
        [TestCase("Bazaar", "carpenter", 2)]
        [TestCase("Kiln", "brick_kiln", 1)]
        [TestCase("RiceMill", "rice_oil_mill", 3)]
        [TestCase("Plant", "food_plant", 1)]
        [TestCase("Textile", "textile_mill", 0)]
        [TestCase("Hotel", "hotel", 0)]
        [TestCase("Hardware", "hardware_store", 1)]
        [TestCase("ItFirm", "it_firm", 1)]
        public void No_Daily_Choice_Left(string town, string id, int atLeast)
        {
            var sim = (Simulation)typeof(Situations).GetMethod(town, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).Invoke(null, town == "Textile" ? new object[] { 0 } : town == "Hotel" ? new object[] { true } : town == "ItFirm" ? new object[] { 4 } : new object[0]);
            Business b = Of(sim, id);
            if (sim.Config.Game.Managers == null || sim.State.People == null) Assert.Fail("a town without managers");
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long own = b.OwnPerDay;
            foreach (ManagerTarget goal in new[] { ManagerTarget.Profit, ManagerTarget.Growth })
            {
                if (ManagerRules.Of(sim, b.Id) == null) Manage(sim, b, goal);
                ManagerRules.Of(sim, b.Id).Mgr.Target = goal;
                ViewContext ctx = ViewKit2.Context(sim);
                int said = 0;
                foreach (SheetVm page in Pages(sim, b))
                {
                    foreach (ActionVm a in Buttons(page))
                    {
                        Command c = a.Create(sim.State.Clock.SimTime);
                        if (c == null) continue; // it opens a sheet
                        Assert.That(Daily, Does.Not.Contain(c.GetType()), page.Title + ": " + a.Id);
                        if (c is SetBusiness set) // your own harvest's share is the only part of it left to you
                            Assert.That((set.OpenHour, set.CloseHour, set.Fee, set.BuyFromMarket), Is.EqualTo((b.OpenHour, b.CloseHour, b.Fee, b.BuyFromMarket)), a.Id);
                    }
                    foreach (LineVm l in page.Lines)
                    {
                        if (l.Note != null && l.Note.Contains("Set each morning by")) { said++; Assert.That(l.Label, Is.Not.Null.And.Not.Empty, "a row that names what is set"); }
                        if (WhyView.Has(l.WhyKey)) Assert.That(WhyView.Build(ctx, l.WhyKey, l.WhyId).Rows.Count + (WhyView.Build(ctx, l.WhyKey, l.WhyId).Footnote == null ? 0 : 1), Is.GreaterThan(0), l.WhyKey);
                    }
                }
                Assert.That(said, Is.GreaterThanOrEqualTo(System.Math.Max(1, atLeast)), id + " says who sets the day");
            }
            foreach (LineVm l in Pages(sim, b).SelectMany(p => p.Lines).Where(l => l.Action != null && (l.Action.Id == "own" || l.Action.Id.StartsWith("ownP") || l.Action.Id.StartsWith("ownM"))))
                Assert.That(l.Note, Is.EqualTo("Yours to decide: it comes from your own store"));
            Assert.That(t.TakesMilk || b.OwnPerDay == own, Is.True, "your own harvest's share is as you set it");
        }

        // One section for the day, right under the manager's, on a business that is no shop too; money, worth and closing after it.
        [Test]
        public void The_Day_Under_The_Manager()
        {
            Simulation sim = Situations.Managed();
            Business b = Of(sim, "bakery");
            List<LineVm> lines = BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings).Lines;
            Assert.That(lines.Where(l => l.IsHeader).Take(3).Select(l => l.Label), Is.EqualTo(new[] { "Manager", "The day", "Worth" }));
            int day = lines.FindIndex(l => l.IsHeader && l.Label == "The day");
            Assert.That(lines.Skip(day + 1).Take(3).Select(l => l.WhyKey), Is.EqualTo(new[] { "businessHours", "recipeMix", "recipeMix" }));
            Assert.That(Buttons(BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings)).Select(a => a.Id), Does.Contain("putCash").And.Contain("takeCash").And.Contain("closeBusiness").And.Contain("target"));
            // The mill beside it has no manager: its choices are yours, in their old place.
            Business mill = Of(sim, "flour_mill");
            SheetVm yours = BusinessSheet.Build(ViewKit2.Context(sim), mill.Id, BusinessSheet.Settings);
            Assert.That(yours.Lines.Any(l => l.IsHeader && l.Label == "The day"), Is.False);
            Assert.That(Buttons(yours).Select(a => a.Id), Does.Contain("hours").And.Contain("fee"));
        }

        // The goal says what it makes him do, and changes with it.
        [Test]
        public void The_Goal_In_Words()
        {
            Simulation sim = Situations.Managed();
            Business b = Of(sim, "bakery");
            LineVm Target() { return BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings).Lines.First(l => l.WhyKey == "managerTarget"); }
            Assert.That(Target().Note, Does.EndWith(" picks what leaves the most money."));
            Assert.That(sim.Execute(Target().Action.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(Target().Note, Does.EndWith(" picks what sells the most, and never sells at a loss."));
            WhyVm why = WhyView.Build(ViewKit2.Context(sim), "businessHours", b.Id);
            Assert.That(why.Rows.Last().Label, Does.EndWith("the goal you gave is Growth"));
        }

        // A maker's *Why?* shows what puts one good before another.
        [Test]
        public void Why_One_Good_First()
        {
            Simulation sim = Situations.Dairy();
            Business b = Of(sim, "dairy");
            Manage(sim, b);
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm paneer = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Settings).Lines.First(l => l.WhyKey == "recipeMix");
            var rows = WhyView.Build(ctx, "recipeMix", paneer.WhyId).Rows.Select(r => r.Label).ToList();
            Assert.That(rows, Does.Contain("A litre of milk made into paneer").And.Contain("A litre of milk made into curd"));
            Assert.That(rows, Does.Not.Contain("A litre of milk made into ghee"), "ghee would sell at a loss");
            LineVm milk = BusinessSheet.Build(ctx, b.Id, SupplySheet.Tab).Lines.First(l => l.WhyKey == "dairyMilkADay");
            Assert.That(milk.Note, Does.EndWith("just what the day uses, so none goes sour"));
        }

        // The report: the season's end against its start, each with a reason; nothing compared in a town from before.
        [Test]
        public void Report_Was_And_Why()
        {
            Simulation sim = Situations.Managed();
            Business b = Of(sim, "bakery");
            ManagerRecord m = ManagerRules.Of(sim, b.Id).Mgr;
            int pav = sim.Config.Game.Market.IndexOf("pav");
            m.ReportWas.Goods[pav] = 1000;
            m.ReportWas.Close = 14;
            List<LineVm> Changes()
            {
                List<LineVm> l = ManagerSheet.Report(ViewKit2.Context(sim), b.Id).Lines;
                int at = l.FindIndex(x => x.Label == "What was changed, and why");
                return l.Skip(at + 1).TakeWhile(x => !x.IsHeader).ToList();
            }
            LineVm made = Changes().First(l => l.Label.StartsWith("Pav"));
            Assert.That(made.Label, Does.EndWith("a day, was 1.0 kg"));
            Assert.That(Changes()[0].Label, Does.StartWith("Open 8:00–").And.EndWith(", was 8:00–14:00"));
            Assert.That(Changes().All(l => l.Value == null && char.IsUpper(l.Note[0])), Is.True, "each reason under its line");
            m.ReportWas = null;
            Assert.That(Changes().Any(l => l.Label.Contains(", was ")), Is.False);
        }
    }
}
