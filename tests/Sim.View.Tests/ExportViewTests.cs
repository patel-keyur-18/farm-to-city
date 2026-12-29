using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-356 (spec 052 §7, AC-1, AC-10; Preview 88): the export house's screens, every number with its Why?.</summary>
    public class ExportViewTests
    {
        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null && l.WhyKey != "staffOutputAt")) WhyTests.AssertWords(l.Label ?? l.WhyKey, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (FigureVm f in vm.Lines.Where(l => l.Figures != null).SelectMany(l => l.Figures)) WhyTests.AssertWords(f.Label, WhyView.Build(ctx, f.WhyKey, f.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note }).Concat(new[] { vm.Title, vm.Subtitle })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Match(@"\bexport\.[a-z]").And.Not.Contain("⟦"));
        }

        private static long Number(string text) { bool minus = text.Contains("−") || text.Contains("-"); long n = long.Parse(new string(text.Split(' ')[0].Where(char.IsDigit).ToArray())); return minus ? -n : n; }

        private static LineVm Line(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        private static int Type(Simulation sim) { return BusinessRules.Defs(sim).IndexOfType("export_house"); }

        // Before you spend: what each city would buy of what you made, one season that adds up, and one button.
        [Test]
        public void BeforeYouSpend()
        {
            Simulation sim = Situations.ExportHouse();
            Situations.Ok(sim, new CloseBusiness(Situations.T(sim), ExportRules.Of(sim).Id));
            ExportRules.State(sim).Contracts.Clear();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = FieldSheets.ForTile(ctx, 390);
            Assert.That(vm.Title, Is.EqualTo("Plan for an export house"), "a tap on the empty plot opens it");
            LineVm cloth = Line(vm, "Cloth to Sagarbandar");
            Assert.That((cloth.Value, cloth.Note), Is.EqualTo(("28,000 m a season · leaves about 95,400", "A quarter of the 1,12,000 m you made last season")), "93,300 at first-year prices (Preview 88)");
            Assert.That(Line(vm, "Packed food to Suryanagar, a factory city").Value, Is.EqualTo("You make none"));
            foreach (bool self in new[] { false, true })
                foreach (bool loan in new[] { false, true })
                {
                    SheetVm plan = BusinessPlanSheet.Build(ctx, Type(sim), self, loan);
                    Words(ctx, plan);
                    int from = plan.Lines.FindIndex(l => l.IsHeader && l.Label.StartsWith("A season")), to = plan.Lines.FindIndex(l => l.Total);
                    Assert.That(plan.Lines.Skip(from + 1).Take(to - from - 1).Sum(l => Number(l.Value)), Is.EqualTo(Number(plan.Lines[to].Value)).Within(1L), "the plan adds up");
                }
            ActionVm build = vm.Actions.Single();
            Assert.That((build.Label, build.Enabled), Is.EqualTo(("Build it", true)));
            ConfirmCardVm card = ConfirmCards.For(ctx, build.Create(Situations.T(sim)));
            Assert.That((card.Subtitle, card.Warning), Is.EqualTo(("Export house", "Ready in 3 days. The cities write when a season ends.")));
            Assert.That(MapView.Build(ctx).ExportPlot, Is.EqualTo(new[] { 390, 391 }), "its sign stands on the plot again");
        }

        // AC-1: with nothing these cities buy the plan says so and what would change it; you may still build it.
        [Test]
        public void NothingToSend()
        {
            Simulation sim = Situations.NewMall();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessPlanSheet.Build(ctx, Type(sim), false, false);
            Assert.That(vm.Lines.First(l => l.Banner).Label, Is.EqualTo("You make nothing these cities buy. Build a textile mill, a rice and oil mill or a food plant first."));
            Assert.That(vm.Lines.Count(l => l.Value == "You make none"), Is.EqualTo(3));
            Assert.That(Number(vm.Lines.Single(l => l.Total).Value), Is.LessThan(0L));
            Assert.That(vm.Actions.Single().Enabled, Is.True);
            Words(ctx, vm);

            Simulation town = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Situations.Ok(town, new DebugNextEra());
            SheetVm plot = FieldSheets.ForTile(ViewKit2.Context(town), 391);
            Assert.That((plot.Title, plot.Actions.Single().Enabled), Is.EqualTo(("The export house's plot", false)));
        }

        [Test]
        public void ItsPage()
        {
            Simulation sim = Situations.ExportHouse();
            Business b = ExportRules.Of(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = FieldSheets.ForTile(ctx, 391);
            Assert.That((vm.Title, vm.Icon), Is.EqualTo(("Export house", "export_house")));
            var f = vm.Lines.Single(l => l.Figures != null).Figures;
            Assert.That(Number(f[0].Value) - Number(f[1].Value), Is.EqualTo(Number(f[2].Value)), "the three figures add up");
            LineVm cloth = Line(vm, "Cloth to Sagarbandar");
            Assert.That((cloth.Value, cloth.Note), Is.EqualTo(("7,000 m of 28,000 m this season", "On time · 3 more seasons after this one")));
            Assert.That(vm.Lines.Any(l => l.WhyKey == "staffOutput"), Is.False, "its head's skill changes nothing");
            Assert.That(vm.Tabs.Select(x => x.Label), Is.EqualTo(new[] { "Today", "Books", "Settings" }));
            Words(ctx, vm);
            foreach (string tab in new[] { "books", "settings" }) Words(ctx, BusinessSheet.Build(ctx, b.Id, tab));
            SheetVm books = BusinessSheet.Build(ctx, b.Id, "books");
            Assert.That(books.Lines.Select(l => l.Label), Does.Contain("Goods sent to other cities").And.Contain("What your mills were paid for them"));
            Assert.That(books.Lines.Any(l => (l.Label ?? "").Contains("Atta")), Is.False);
            MapVm map = MapView.Build(ctx);
            Assert.That(map.People.Any(x => x.TileId == 390 || x.TileId == 391), Is.False, "nobody stands on its yard");
            Assert.That(map.ExportPlot, Is.Null, "built on");

            // A contract that fell behind, nobody to run it, and one whose goods have all left.
            SeasonContract c = ExportRules.State(sim).Contracts.Single();
            c.Delivered = 4_000;
            Assert.That(Line(BusinessSheet.Build(ctx, b.Id), "Cloth to Sagarbandar").Note, Is.EqualTo("Behind: it needs 8,000 m each evening"));
            c.Delivered = 28_000;
            c.From -= 3;
            Assert.That(Line(BusinessSheet.Build(ctx, b.Id), "Cloth to Sagarbandar").Note, Is.EqualTo("This season's part is sent · its last season"));
            c.Delivered = 7_000;
            Situations.Ok(sim, new LetWorkerGo(Situations.T(sim), b.Id));
            vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That(vm.Lines.Single(l => l.Banner && l.NoteTone == Tone.Warn).Label, Is.EqualTo("Nobody runs it. Nothing leaves, and your contracts fall behind every day."));
            Assert.That(Line(vm, "Cloth to Sagarbandar").Note, Is.EqualTo("Nothing leaves until somebody runs the house"));
            Assert.That(Alerts.Build(ctx).Any(a => a.Text == "Nobody runs your export house: nothing leaves, and your contracts fall behind" && a.Action.Opens?.Id == b.Id), Is.True);
            Words(ctx, vm);
        }

        // Before the first contract, and while it is being built.
        [Test]
        public void NoContractYet()
        {
            Simulation sim = Situations.ExportHouse(false);
            Business b = ExportRules.Of(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That(vm.Lines.Single(l => l.Banner).Label, Does.StartWith("No contract yet. The cities write when the season ends, in "));
            Assert.That(Line(vm, "Cloth to Sagarbandar").Value, Does.EndWith(" so far"));
            Words(ctx, vm);

            Simulation nu = Situations.NewMall();
            Situations.SetCash(nu, 30_000_000_00);
            Situations.Ok(nu, new FoundBusiness(Situations.T(nu), "export_house", -1, 1_500_000_00, false));
            ctx = ViewKit2.Context(nu);
            vm = BusinessSheet.Build(ctx, nu.State.Businesses.Businesses.Last().Id);
            Assert.That((vm.Icon, vm.Lines.Single(l => l.Banner).Label), Is.EqualTo(("export_house_building", "Being built. The cities write when the season it opens in ends.")));
            Words(ctx, vm);
        }
    }
}
