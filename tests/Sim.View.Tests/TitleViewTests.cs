using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-165 (spec 053 §7, AC-12; Preview 92): the City's title on the Town page, its own page, the choice, the bell and the banner, every number with its Why?.</summary>
    public class TitleViewTests
    {
        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note }).Concat(new[] { vm.Title, vm.Subtitle })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Match(@"\btitle\.[a-z]"));
        }

        private static LineVm Line(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        private static ViewContext Context(Simulation sim) { ViewContext ctx = ViewKit2.Context(sim); ctx.TownName = "Chandanwadi"; return ctx; }

        // The first line of the Town page, from the City.
        [Test]
        public void OnTheTownPage()
        {
            Assert.That(TitleSheet.Row(ViewKit2.Context(Situations.Rich())), Is.Null, "not before the City");
            ViewContext ctx = Context(Situations.Titled());
            LineVm row = TownSheet.Build(ctx).Lines[0];
            Assert.That((row.Label, row.Action.Label, row.Action.Opens?.Kind), Is.EqualTo(("Your City has no title yet", "See", TitleSheet.Kind)));
            Assert.That(row.Value, Does.Match(@"^The first is given when (this|next) Winter ends, in .+"));
            ctx = Context(Situations.Titled("learning"));
            row = TownSheet.Build(ctx).Lines[0];
            Assert.That((row.Label, row.Icon, row.Note), Is.EqualTo(("City of Learning", "title_learning", "Every family is 2 points happier, and more families come.")));
            ctx = Context(Situations.Titled("learning", true));
            row = TownSheet.Build(ctx).Lines[0];
            Assert.That((row.Label, row.Action.Label), Is.EqualTo(("Your City has earned two names", "Choose")));
            ctx = Context(Situations.Titled());
            TitleState t = TitleRules.State(ctx.Sim);
            t.Nearest = "learning"; t.NearestPercent = 94;
            row = TownSheet.Build(ctx).Lines[0];
            Assert.That((row.Label, row.Value), Is.EqualTo(("Your City has no title this year", "City of Learning was nearest, at 94%")));
        }

        [Test]
        public void ItsPage()
        {
            ViewContext ctx = Context(Situations.Titled());
            Simulation sim = ctx.Sim;
            sim.State.Market.PriceIndex = Fixed.One;
            SheetVm vm = TitleSheet.Build(ctx);
            Words(ctx, vm);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("Your City's title", "Chandanwadi \u00b7 no title yet")));
            Assert.That(vm.Lines[0].Label, Does.EndWith(": to a City that reaches 100% of a goal."));
            Assert.That(vm.Lines[1].Label, Is.EqualTo("This year so far"));
            Assert.That((Line(vm, "City of Weavers").Value, Line(vm, "City of Weavers").Note), Is.EqualTo(("47% \u00b7 your mill made 1,42,000 m of cloth, of 3,00,000", "Gives: the wholesaler pays 0.5% more for your cloth")));
            Assert.That((Line(vm, "City of Farms").Value, Line(vm, "City of Farms").Note), Is.EqualTo(("38% \u00b7 your crops and fruit sold for 3,10,000 coins, of 8,00,000", "Gives: the trader pays 3% more for your crops")));
            Assert.That((Line(vm, "Green City").Value, Line(vm, "Green City").Note), Is.EqualTo(("83% \u00b7 environment 67 of 100, and 80 is needed", "Gives: people fall ill a tenth less often, and the hotel gets a tenth more guests")));
            Assert.That((Line(vm, "City of Trade").Value, Line(vm, "City of Trade").Note), Is.EqualTo(("41% \u00b7 other cities paid you 41,20,000 coins, of 1,00,00,000", "Gives: contracts you sign pay 0.5% more")));
            Assert.That(Line(vm, "City of Learning").Value, Does.Match(@"^0% \u00b7 0 graduates live here, of 300$"));
            Assert.That(vm.Actions, Is.Empty);

            // Prices that double take the goal with them.
            sim.State.Market.PriceIndex = Fixed.FromInt(2);
            Assert.That(Line(TitleSheet.Build(ctx), "City of Farms").Value, Is.EqualTo("38% \u00b7 your crops and fruit sold for 6,20,000 coins, of 16,00,000"));

            // Reached, and held: the crest, what it gives, and the year that decides the next one.
            sim.State.Market.PriceIndex = Fixed.One;
            TitleRules.State(sim).Cloth = 306_000;
            TitleRules.State(sim).Held = "farms";
            vm = TitleSheet.Build(ctx);
            Words(ctx, vm);
            Assert.That((vm.Title, vm.Icon, vm.Lines[0].Label, vm.Lines[1].Label), Is.EqualTo(("City of Farms", "title_farms", "The trader pays 3% more for your crops.", "For the next title: this year so far")));
            Assert.That(vm.Subtitle, Does.Match(@"^Chandanwadi \u00b7 until (this|next) Winter ends, in .+"));
            Assert.That((Line(vm, "City of Weavers").Value, Line(vm, "City of Weavers").NoteTone), Is.EqualTo(("102% \u00b7 your mill made 3,06,000 m of cloth, of 3,00,000 \u00b7 reached", Tone.Good)));
        }

        // A City younger than a year at Winter's end: the day it says is the day a title can really come.
        [Test]
        public void TheRealDay()
        {
            ViewContext ctx = Context(Situations.Titled());
            Simulation sim = ctx.Sim;
            for (int seasons = 0; seasons < 8; seasons++)
            {
                sim.State.Era.UnlockedAt = Situations.T(sim) - seasons * sim.Clock.SecondsPerSeason;
                long at = TitleRules.NextReading(sim);
                SheetVm vm = TitleSheet.Build(ctx);
                Assert.That(at % (4 * sim.Clock.SecondsPerSeason), Is.EqualTo(0));
                Assert.That(vm.Lines[0].Label, Does.Contain("in " + ctx.Fmt.Duration(at - Situations.T(sim))));
                Assert.That(vm.Lines[1].Label, Is.EqualTo(TitleRules.Counting(sim) ? "This year so far" : "So far. The year that counts begins next Spring"));
                Words(ctx, vm);
            }
        }

        [Test]
        public void Choosing()
        {
            ViewContext ctx = Context(Situations.Titled(null, true));
            SheetVm vm = TitleSheet.Build(ctx);
            Words(ctx, vm);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("Your City has earned two names", "Which one shall it carry for a year?")));
            Assert.That((vm.Lines[0].Label, vm.Lines[0].Value, vm.Lines[0].Note), Is.EqualTo(("Green City", "106% of its goal \u00b7 environment 85", "People fall ill a tenth less often, and the hotel gets a tenth more guests")));
            Assert.That((vm.Lines[1].Label, vm.Lines[1].Value, vm.Lines[1].Note), Is.EqualTo(("City of Learning", "102% of its goal \u00b7 306 graduates", "Every family 2 points happier, and more families come")));
            Assert.That(vm.Lines[2].Label, Does.Match(@"^Not chosen when this season ends, in .+, it becomes a Green City: the furthest past its goal\.$"));
            Assert.That(Alerts.Build(ctx).Single(a => a.Action?.Opens?.Kind == TitleSheet.Kind).Text, Is.EqualTo("Your City has earned two names: choose one"));
            Command c = vm.Lines[1].Action.Create(Situations.T(ctx.Sim));
            Assert.That((vm.Lines[1].Action.Enabled, ConfirmRules.Of(c)), Is.EqualTo((true, ConfirmKind.Everyday)));
            Assert.That(ctx.Sim.Execute(c).Accepted, Is.True);
            Assert.That(TitleSheet.Build(ctx).Title, Is.EqualTo("City of Learning"));

            ctx = Context(Situations.Titled("green", true));
            Assert.That(TitleSheet.Build(ctx).Lines[2].Label, Does.EndWith("it stays a Green City."));
        }

        [Test]
        public void TheNews()
        {
            ViewContext ctx = Context(Situations.Titled());
            Simulation sim = ctx.Sim;
            long t = Situations.T(sim);
            var given = new TitleGiven(t, "learning", false, 306);
            Assert.That((TitleSheet.News(ctx, given), TitleSheet.BannerTitle(ctx, given), TitleSheet.BannerText(ctx, given)), Is.EqualTo(("Your City is a City of Learning for a year.", "City of Learning!", "306 graduates live here, and nearly everybody can read.")));
            Assert.That(TitleSheet.BannerTitle(ctx, new TitleGiven(t, "green", true, 85)), Is.EqualTo("Green City, again!"));
            Assert.That(TitleSheet.News(ctx, new TitleLost(t, null, "learning", 94)), Is.EqualTo("No title this year. City of Learning was nearest, at 94%"));
            Assert.That(TitleSheet.News(ctx, new TitleToChoose(t, 3)), Is.EqualTo("It has earned three names. Choose one before the season ends."));
            TitleState s = TitleRules.State(sim);
            s.Nearest = "learning"; s.NearestPercent = 94; s.ReadDay = t / 86400;
            Assert.That(Alerts.Build(ctx).Single(a => a.Action?.Opens?.Kind == TitleSheet.Kind).Text, Is.EqualTo("No title this year. City of Learning was nearest, at 94%"));
            s.ReadDay--;
            Assert.That(Alerts.Build(ctx).Any(a => a.Action?.Opens?.Kind == TitleSheet.Kind), Is.False, "told on its day");
        }

        // What it gives is named where it is felt, and the words "a tenth" are what the content gives.
        [Test]
        public void NamedWhereItIsFelt()
        {
            ViewContext ctx = Context(Situations.Titled("farms"));
            Simulation sim = ctx.Sim;
            int wheat = sim.Config.Game.Market.IndexOf("wheat"), atta = sim.Config.Game.Market.IndexOf("atta");
            Assert.That(WhyView.Build(ctx, "price", wheat).Rows.Any(r => r.Label == "City of Farms"), Is.True);
            Assert.That(WhyView.Build(ctx, "price", atta).Rows.Any(r => r.Label == "City of Farms"), Is.False);
            TitleRules.State(sim).Held = "learning";
            Assert.That(WhyView.Build(ctx, "townHappiness", 0).Rows.Any(r => r.Label == "City of Learning, counted in every family"), Is.True);
            Assert.That(WhyView.Build(ctx, "clinic", ClinicSheet.EffSick).Rows.Any(r => r.Label == "Green City"), Is.False);
            TitleRules.State(sim).Held = "green";
            Assert.That(WhyView.Build(ctx, "clinic", ClinicSheet.EffSick).Rows.Single(r => r.Label == "Green City").Value, Is.EqualTo("10% fewer, on top of this"));
            // A full City draws no more families: its page promises only what it gives.
            TitleDef learning = TitleRules.Defs(sim).Of("learning");
            Assert.That(TitleSheet.Now(ctx, learning), Is.EqualTo("Every family is 2 points happier, and more families come."));
            sim.State.Township.GrowthPeople = 2_600;
            Assert.That((GrowthRules.Full(sim), TitleSheet.Now(ctx, learning)), Is.EqualTo((true, "Every family is 2 points happier.")));
            TitleDef green = TitleRules.Defs(sim).Of("green");
            Assert.That((green.Sickness, green.Guests), Is.EqualTo((Fixed.Parse("0.1"), Fixed.Parse("0.1"))));
        }
    }
}
