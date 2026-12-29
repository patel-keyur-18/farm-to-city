using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-355 (spec 051 §7, AC-12; Preview 87): the IT firm's screens, every number with its Why?.</summary>
    public class ItFirmViewTests
    {
        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null && l.WhyKey != "staffOutputAt")) WhyTests.AssertWords(l.Label ?? l.WhyKey, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (FigureVm f in vm.Lines.Where(l => l.Figures != null).SelectMany(l => l.Figures)) WhyTests.AssertWords(f.Label, WhyView.Build(ctx, f.WhyKey, f.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note }).Concat(new[] { vm.Title, vm.Subtitle })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Match(@"\bit\.[a-z]").And.Not.Contain("⟦"));
        }

        private static long Number(string text) { bool minus = text.Contains("−") || text.Contains("-"); long n = long.Parse(new string(text.Split(' ')[0].Where(char.IsDigit).ToArray())); return minus ? -n : n; }

        private static LineVm Line(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        [Test]
        public void BeforeYouSpend()
        {
            Simulation sim = Situations.ItFirm();
            Business b = ItFirmRules.Of(sim);
            Situations.Ok(sim, new CloseBusiness(Situations.T(sim), b.Id));
            ViewContext ctx = ViewKit2.Context(sim);
            int type = BusinessRules.Defs(sim).IndexOfType("it_firm");
            SheetVm vm = FieldSheets.ForTile(ctx, 404);
            Assert.That(vm.Title, Is.EqualTo("An IT firm"), "a tap on the empty plot opens it");
            Assert.That(Line(vm, "Its own plot").Value, Is.EqualTo("Ready · town water and the grid are there"));
            Assert.That(Line(vm, "Your graduates looking for work").Value, Is.EqualTo("4"));
            Assert.That(vm.Lines.Count(l => l.Action != null), Is.EqualTo(3), "a plan for each size");
            Words(ctx, vm);
            foreach (bool self in new[] { false, true })
                foreach (bool loan in new[] { false, true })
                {
                    SheetVm plan = BusinessPlanSheet.Build(ctx, type, self, loan, 1);
                    Words(ctx, plan);
                    int from = plan.Lines.FindIndex(l => l.IsHeader), to = plan.Lines.FindIndex(l => l.Total);
                    Assert.That(plan.Lines.Skip(from + 1).Take(to - from - 1).Sum(l => Number(l.Value)), Is.EqualTo(Number(plan.Lines[to].Value)).Within(1L), "the plan adds up");
                }
            ActionVm build = BusinessPlanSheet.Build(ctx, type, false, false, 1).Actions.Single();
            Assert.That((build.Label, build.Enabled), Is.EqualTo(("Build it", true)));
            ConfirmCardVm card = ConfirmCards.For(ctx, build.Create(Situations.T(sim)));
            Assert.That((card.Subtitle, card.Warning), Is.EqualTo(("IT firm · 20 desks", "Ready in 3 days. Its clients pay at each season's end.")));
            Assert.That(MapView.Build(ctx).ItPlot, Is.EqualTo(new[] { 403, 404 }), "its sign stands on the plot again");
        }

        [Test]
        public void ItsPage()
        {
            Simulation sim = Situations.ItFirm();
            Business b = ItFirmRules.Of(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = FieldSheets.ForTile(ctx, 403);
            Assert.That((vm.Title, vm.Icon), Is.EqualTo(("IT firm · 20 desks", "it_firm_1")));
            var f = vm.Lines.Single(l => l.Figures != null).Figures;
            Assert.That(Number(f[0].Value) - Number(f[1].Value), Is.EqualTo(Number(f[2].Value)), "the three figures add up");
            foreach (FigureVm x in f)
            {
                WhyVm why = WhyView.Build(ctx, x.WhyKey, x.WhyId);
                long rows = why.Rows.Where(r => !r.Value.Contains("%")).Sum(r => Number(r.Value));
                Assert.That(System.Math.Abs(rows), Is.EqualTo(System.Math.Abs(Number(x.Value))), x.Label + ": its Why? adds up to it");
            }
            LineVm picks = vm.Lines.Single(l => l.Tabs != null);
            Assert.That(picks.Tabs.Select(t => t.Label), Is.EqualTo(new[] { "None", "5", "10", "15", "All 20" }));
            Assert.That(picks.TabOn, Is.EqualTo("desks:5"));
            Assert.That(Line(vm, "If a client walks away").Note, Is.EqualTo("1 season in 5. The 5 desks on projects earn nothing, and their pay is spent."));
            Assert.That(Line(vm, "Your town's graduates").Value, Does.StartWith("4 · "));
            Assert.That(vm.Lines.Single(l => l.IsHeader && l.Label.StartsWith("Who sits")).Label, Is.EqualTo("Who sits there · 20 of 20 desks"));
            Words(ctx, vm);
            foreach (string tab in new[] { "books", "settings" }) Words(ctx, BusinessSheet.Build(ctx, b.Id, tab));

            SheetVm books = BusinessSheet.Build(ctx, b.Id, "books");
            Assert.That(books.Lines.Select(l => l.Label), Does.Contain("What clients paid").And.Contain("Pay of its people and its head"));
            Assert.That(books.Lines.Any(l => (l.Label ?? "").Contains("Atta")), Is.False);

            // The two choices, from the next season; each says at once what it will bring.
            string usual = Line(vm, "A usual season").Value;
            Situations.Ok(sim, picks.Tabs.Last().Create(Situations.T(sim)));
            vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That(Line(vm, "A usual season").Value, Is.Not.EqualTo(usual));
            Assert.That(vm.Lines.Single(l => l.Figures != null).Figures[0].Value, Is.EqualTo(f[0].Value), "this season is as it was");
            Situations.Ok(sim, Line(vm, "People from other cities: on").Action.Create(Situations.T(sim)));
            Assert.That(Line(BusinessSheet.Build(ctx, b.Id), "People from other cities: off").Note, Does.StartWith("They leave at the season's end"));

            LineVm bigger = Line(BusinessSheet.Build(ctx, b.Id), "Make it 40 desks");
            ConfirmCardVm card = ConfirmCards.For(ctx, bigger.Action.Create(Situations.T(sim)));
            Assert.That((card.Title, card.Warning), Is.EqualTo(("Make it 40 desks?", "Ready in 3 days. It works on while they build.")));
            Assert.That(MapView.Build(ctx).Businesses.Single(x => x.TypeId == "it_firm").Size, Is.EqualTo(1));
            Assert.That(MapView.Build(ctx).People.Any(x => x.TileId == 403 || x.TileId == 404), Is.False, "nobody stands on its drive");
            Assert.That(vm.Tabs.Select(x => x.Label), Is.EqualTo(new[] { "Today", "Books", "Settings" }));
        }

        // The card when a client walks away, the bell, and the same page in a bad season.
        [Test]
        public void ClientGone()
        {
            Simulation sim = Situations.ItFirm();
            Business b = ItFirmRules.Of(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(ItSheets.Card(ctx, b.Id), Is.Null, "nothing to tell");
            b.It.Left = true;
            SheetVm card = ItSheets.Card(ctx, b.Id);
            Words(ctx, card);
            Assert.That((card.Title, card.Lines[0].Label, card.Actions.Last().Label), Is.EqualTo(("A client walked away", "5 desks on projects earn nothing this season. Next season there is work again.", "Open the firm")));
            Assert.That(Number(Line(card, "Left over").Value), Is.LessThan(0L));
            Assert.That(Alerts.Build(ctx).Any(a => a.Text == "A client of your IT firm walked away" && a.Action.Opens?.Kind == ItSheets.CardKind), Is.True);
            SheetVm page = BusinessSheet.Build(ctx, b.Id);
            Assert.That(page.Lines.First(l => l.Banner).Label, Does.StartWith("A client walked away: 5 desks on projects earn nothing this season."));
            Words(ctx, page);

            // Its power stops: said on the page and by the bell.
            sim.State.Township.Solar.Status = DistrictBuildStatus.None;
            sim.AdvanceTo(Situations.T(sim) / 86400 * 86400 + 86400 + 12 * 3600);
            page = BusinessSheet.Build(ctx, b.Id);
            Assert.That(page.Lines.First(l => l.Banner).Label, Is.EqualTo("Its computers have no power, so it earns nothing."));
            Assert.That(Alerts.Build(ctx).Any(a => a.Text.StartsWith("Your IT firm has no power")), Is.True);
            Words(ctx, page);
        }

        // Every row's Why? and page while it is being built, with nobody of yours, and before the City.
        [Test]
        public void OtherStates()
        {
            Simulation sim = Situations.NewMall();
            Situations.SetCash(sim, 30_000_000_00);
            Situations.Ok(sim, new FoundBusiness(Situations.T(sim), "it_firm", -1, 1_700_000_00, false));
            Business b = sim.State.Businesses.Businesses.Last();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That((vm.Icon, vm.Lines.Single(l => l.Banner).Label), Is.EqualTo(("it_firm_building", "Being built. Graduates take their desks the day it opens.")));
            Assert.That(vm.Lines.Single(l => l.Tabs != null).Tabs.Select(t => t.Label), Is.EqualTo(new[] { "None", "3", "5", "8", "All 10" }));
            Words(ctx, vm);
            sim.AdvanceTo(b.ReadyAt + 3600); // nobody to run it
            Words(ctx, BusinessSheet.Build(ctx, b.Id));

            Simulation town = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Situations.Ok(town, new DebugNextEra());
            SheetVm plot = FieldSheets.ForTile(ViewKit2.Context(town), 403);
            Assert.That((plot.Title, plot.Actions.Single().Enabled), Is.EqualTo(("The IT firm's plot", false)));
        }
    }
}
