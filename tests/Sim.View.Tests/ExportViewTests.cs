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

        // What the house still owes a city stands on its page until it is paid; ending a contract it can't pay for says so.
        [Test]
        public void StillOwed()
        {
            Simulation sim = Situations.ExportHouse();
            Business b = ExportRules.Of(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(BusinessSheet.Build(ctx, b.Id).Lines.Any(l => l.Label == "Still owed to a city" || (l.WhyKey ?? "").StartsWith("insurance")), Is.False, "and no policy that could never pay");
            ExportRules.State(sim).Owed = 40_000_00;
            SheetVm vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That((Line(vm, "Still owed to a city").Value, Line(vm, "Still owed to a city").NoteTone), Is.EqualTo(("40,000 coins", Tone.Warn)));
            Words(ctx, vm);
            SeasonContract c = ExportRules.State(sim).Contracts.Single();
            c.Delivered = 0;
            c.Amount *= 100;
            Assert.That(ConfirmCards.For(ctx, new EndContract(Situations.T(sim), c.Good)).Warning, Does.StartWith("The house can pay ").And.EndsWith(" now. The rest is owed, and is paid first when the season ends."));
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

        // US-168 (Preview 89): an offer, its card, and the house once it is signed; every number with its Why?.
        [Test]
        public void AnOffer()
        {
            Simulation sim = Situations.Trade();
            Business b = ExportRules.Of(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            int chips = sim.Config.Game.Market.IndexOf("chips"), cloth = sim.Config.Game.Market.IndexOf("cloth");
            SheetVm house = BusinessSheet.Build(ctx, b.Id);
            Words(ctx, house);
            Assert.That(house.Lines.Where(l => l.IsHeader).Select(l => l.Label).Take(3), Is.EqualTo(new[] { "Your contracts", "Signed", "An offer" }));
            Assert.That(house.Lines.Any(l => l.Label == "Other cities"), Is.False, "every city has something here");
            LineVm row = Line(house, "Chips to Suryanagar");
            Assert.That((row.Value, row.Action.Label), Is.EqualTo(("6,000 kg a season for a year", "See the offer")));
            Assert.That(Line(house, "Mustard oil to Meghgiri").Note, Does.StartWith("Begins when this season ends, in "));

            SheetVm vm = ExportSheets.Offer(ctx, chips);
            Words(ctx, vm);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("An offer from Suryanagar", "Chips, every season for a year")));
            Assert.That(Line(vm, "Each season").Value, Is.EqualTo("6,000 kg, or 1,500 kg each evening"));
            Assert.That(Line(vm, "Each season").Note, Is.EqualTo("A quarter of the 24,000 kg you made last season"));
            Assert.That(Line(vm, "They pay a kilo").Value, Does.Match(@"^Summer [\d.,]+ · Monsoon [\d.,]+ · Winter [\d.,]+ · Spring [\d.,]+$"), "in the order they come");
            Assert.That(Line(vm, "They pay a kilo").Note, Is.EqualTo("8% over the usual price of each season to come, and fixed for the year"));
            Assert.That(vm.Actions.Select(a => a.Label), Is.EqualTo(new[] { "Refuse", "Sign" }));
            ConfirmCardVm card = ConfirmCards.For(ctx, vm.Actions[1].Create(Situations.T(sim)));
            Assert.That((card.Title, card.Subtitle, card.SafeLabel, card.GoLabel), Is.EqualTo(("Sign for a year?", "Chips to Suryanagar", "Not now", "Sign")));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Each season", "They pay", "It begins", "It runs" }));
            Assert.That(card.Warning, Is.EqualTo("It is sent before your own shops are served. Ending it early costs what is missing that season, and 20 trust."));
            Assert.That(ConfirmCards.For(ctx, vm.Actions[0].Create(Situations.T(sim))), Is.Null, "refusing costs nothing: it is just done");
            Assert.That(Alerts.Build(ctx).Single(a => a.Text == "Suryanagar offers to buy 6,000 kg of chips a season for a year").Action.Opens?.Kind, Is.EqualTo(ExportSheets.OfferKind));

            Situations.Ok(sim, vm.Actions[1].Create(Situations.T(sim)));
            Assert.That(ExportSheets.Offer(ctx, chips), Is.Null, "signed");
            sim.State.Guidance.Skipped = true; // past the first session
            Assert.That(CodexWatch.Observe(sim, new Sim.Core.Events.SimEvent[] { new Sim.Core.Events.ContractSigned(Situations.T(sim), "chips", 6_000_000) }).Any(f => f.Id == "priceAgreed"), Is.True);
            Assert.That(ExportSheets.CityPage(ctx, 2).Lines.Any(l => l.Label == "Chips" && l.Note.StartsWith("Begins when")), Is.True);
            Words(ctx, ExportSheets.CityPage(ctx, 2));
            Assert.That(ExportSheets.Offer(ctx, cloth), Is.Null);
        }

        // A city's page, before and after you have dealt with it, and ending a contract from it.
        [Test]
        public void ACity()
        {
            Simulation sim = Situations.Trade();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm port = ExportSheets.CityPage(ctx, 0), hill = ExportSheets.CityPage(ctx, 1);
            foreach (SheetVm x in new[] { port, hill }) Words(ctx, x);
            Assert.That((port.Title, port.Subtitle), Is.EqualTo(("Sagarbandar", "A port · it buys cloth")));
            Assert.That(port.Lines[0].Figures.Select(f => f.Value).Take(2), Is.EqualTo(new[] { "6 of 100", "1 of 1" }));
            Assert.That(Line(port, "Its next offer").Value, Is.EqualTo("26% of what you make, 8.2% over the usual price"));
            Assert.That(port.Lines.Last().Note, Is.EqualTo("In full · trust 6 more"));
            Assert.That(hill.Lines[0].Figures.Select(f => f.Value).Take(2), Is.EqualTo(new[] { "4 of 100", "0 of 1" }));
            Assert.That(hill.Lines.Last().Note, Does.Match(@"^Short: the house paid [\d,]+ coins · trust 2 less$"));
            Assert.That(hill.Lines.Count(l => l.Label == "End it early"), Is.EqualTo(2), "the one that runs and the one signed");

            LineVm end = hill.Lines.First(l => l.Label == "End it early");
            ConfirmCardVm card = ConfirmCards.For(ctx, end.Action.Create(Situations.T(sim)));
            Assert.That((card.Title, card.Hold, card.SafeLabel, card.GoLabel), Is.EqualTo(("End it early?", true, "Keep it", "Hold to end it")));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Still missing this season", "The house pays the city", "Its trust in you" }));
            Assert.That(card.Rows.Last().Value, Is.EqualTo("4, then 0"));
            Situations.Ok(sim, end.Action.Create(Situations.T(sim)));
            hill = ExportSheets.CityPage(ctx, 1);
            Words(ctx, hill);
            Assert.That(hill.Lines.Any(l => (l.Note ?? "").StartsWith("Ended early")), Is.True);
            Assert.That(BusinessSheet.Build(ctx, ExportRules.Of(sim).Id).Lines.Any(l => l.Banner && l.Label.Contains("Its promises have cost it more than they brought")), Is.True, "not its daily costs");

            ViewContext before = ViewKit2.Context(Situations.ExportHouse(false));
            for (int i = 0; i < 3; i++) Words(before, ExportSheets.CityPage(before, i));
            SheetVm none = ExportSheets.CityPage(before, 2);
            Assert.That((none.Lines[0].Label, Line(none, "Its trust in you").Value), Is.EqualTo(("You make none of these. A food plant makes all three.", "0 of 100")));
        }

        // A season that fell short: the message, the season report and the books say the same coins; the bell says it two days ahead.
        [Test]
        public void FellShort()
        {
            Simulation sim = Situations.Trade();
            ViewContext ctx = ViewKit2.Context(sim);
            int rice = sim.Config.Game.Market.IndexOf("rice_milled");
            SheetVm card = ExportSheets.Short(ctx, rice);
            Words(ctx, card);
            Assert.That(card.Title, Is.EqualTo("Rice for Meghgiri fell short"));
            Assert.That(Line(card, "You sent").Value, Is.EqualTo("30,000 kg of 35,100 kg"));
            Assert.That(Line(card, "Meghgiri's trust in you").Value, Is.EqualTo("6, now 4"));
            string cost = Line(card, "The house paid the city").Value;
            SheetVm season = MoneySheet.Build(ctx, MoneySheet.LastSeason);
            Assert.That(season.Lines.SkipWhile(l => l.Label != "Promises to other cities").Skip(1).Select(l => l.Note).Take(2), Is.EqualTo(new[] { "In full · trust 6 more", "Short: the house paid " + cost + " · trust 2 less" }));
            Words(ctx, season);
            Assert.That(BusinessReportSheet.Build(ctx, ExportRules.Of(sim).Id, "1").Lines.Single(l => l.Label == "Goods a city bought elsewhere").Value, Is.EqualTo("−" + cost));
            Assert.That(Alerts.Build(ctx).Any(a => a.Text.StartsWith("Rice to Meghgiri will fall about 35,100 kg short in ")), Is.True, "nothing has left this season");
            Assert.That(ExportSheets.Short(ctx, sim.Config.Game.Market.IndexOf("cloth")), Is.Null);
            sim.AdvanceTo((Situations.T(sim) / sim.Clock.SecondsPerSeason + 2) * sim.Clock.SecondsPerSeason + 60);
            sim.State.Businesses.Trade.Records.RemoveAll(r => r.Period == sim.Period - 1);
            Assert.That(ExportSheets.Short(ctx, rice), Is.Null, "past");
        }
    }
}
