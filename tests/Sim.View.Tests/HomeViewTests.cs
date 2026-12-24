using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-290 (spec 034 §3.3, §7; Preview 46): <i>Your home</i> on <i>You and your family</i>, its <i>Why?</i>s, the confirm card and the map's picture.</summary>
    public class HomeViewTests
    {
        private static LineVm[] Home(ViewContext ctx)
        {
            SheetVm vm = FounderSheet.Build(ctx);
            return vm.Lines.Where(l => l.WhyKey == "home").ToArray();
        }

        private static void Era(Simulation sim, string id)
        {
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == id) sim.State.Era.Current = i;
        }

        // Preview 46: the home lived in, then the next step with its price and time; Build, or why not; Building while it goes up; the top alone.
        [Test]
        public void Rows()
        {
            Simulation sim = Situations.Rich();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm sheet = FounderSheet.Build(ctx);
            Assert.That(sheet.Lines.Any(l => l.IsHeader && l.Label == "Your home"), Is.True);
            LineVm[] rows = Home(ctx);
            Assert.That(rows.Select(r => r.Label), Is.EqualTo(new[] { "Mud hut, thatch", "Khaprail, a clay-tile roof" }));
            Assert.That(rows[0].Value, Is.EqualTo("Store 2,000 kg · rest 80% · 2 garden beds"));
            Assert.That((rows[0].Icon, rows[1].Icon), Is.EqualTo(("hut", "home_khaprail")));
            Assert.That(rows[1].Value, Is.EqualTo("45,000 coins · builds in 24 h"));
            Assert.That(rows[1].Note, Is.EqualTo("Store 2,500 kg · rest 85% · 2 garden beds"));
            Assert.That((rows[1].Action.Label, rows[1].Action.Enabled, rows[1].Action.DisabledReason), Is.EqualTo(("Build", false, "Opens with the Hamlet")));

            Era(sim, "hamlet");
            rows = Home(ctx);
            Assert.That(rows[1].Action.Enabled, Is.True);
            Command c = rows[1].Action.Create(sim.State.Clock.SimTime);
            Assert.That(c, Is.InstanceOf<UpgradeHome>());
            ConfirmCardVm card = ConfirmCards.For(ctx, c);
            Assert.That((card.Title, card.Subtitle), Is.EqualTo(("Build your new home?", "Khaprail, a clay-tile roof")));
            Assert.That(sim.Execute(c).Accepted, Is.True);
            rows = Home(ctx);
            Assert.That(rows[0].Icon, Is.EqualTo("home_khaprail_building"), "the site while it goes up");
            Assert.That(rows[0].Note, Is.EqualTo("You live here while the khaprail house goes up"));
            Assert.That((rows[1].Action.Label, rows[1].Action.Enabled), Is.EqualTo(("Building", false)));
            Assert.That(rows[1].Action.DisabledReason, Does.StartWith("Ready"));
            Assert.That(HomeView.Picture(sim), Is.EqualTo("home_khaprail_building"));
            sim.AdvanceTo(sim.State.Farm.Founder.HomeBuildReadyAt + 60);
            Assert.That(HomeView.Picture(sim), Is.EqualTo("home_khaprail"));
            LineVm built = ChronicleSheet.Build(ctx).Lines.Single(l => l.Label == "Your khaprail house is built.");
            Assert.That(built.Icon, Is.EqualTo("home_khaprail"), "the Chronicle shows the step built, not one hut for every step");
            rows = Home(ctx);
            Assert.That(rows[1].Label, Is.EqualTo("Pucca brick house"));
            Assert.That(rows[1].Note, Does.StartWith("8,000 bricks in the price"));
            Assert.That(rows[1].Action.DisabledReason, Is.EqualTo("Opens with the Village"));

            sim.State.Farm.Founder.HomeStep = 3;
            rows = Home(ctx);
            Assert.That(rows[1].Label, Is.EqualTo("Bungalow with a porch and lawn"));
            Assert.That(rows[1].Action.DisabledReason, Is.EqualTo("Opens with the Town"));

            sim.State.Farm.Founder.HomeStep = 4;
            rows = Home(ctx);
            Assert.That(rows.Length, Is.EqualTo(1), "the top: no next row");
            Assert.That(rows[0].Note, Is.EqualTo("Livability +8 · The top of the ladder"));
            Assert.That(HomeView.Picture(sim), Is.EqualTo("home_bungalow"));
        }

        // Preview 52 (US-323, ADR 0291): the bungalow's card has a fittings row, says everything comes from the district and that it earns nothing;
        // its Why? says the same.
        [Test]
        public void Bungalow_Card_And_Why()
        {
            Simulation sim = Situations.Township();
            Situations.SetCash(sim, 30_00_000_00);
            Era(sim, "town");
            sim.State.Farm.Founder.HomeStep = 3;
            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm card = ConfirmCards.For(ctx, new UpgradeHome(ctx.Now));
            Assert.That(card.Subtitle, Is.EqualTo("Bungalow with a porch and lawn"));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("Fittings: marble, bathrooms, wiring").And.No.Member("Your firm"), "your firm never builds your home");
            Assert.That(card.Warning, Does.Contain("straight from the district").And.Contain("ready in about").And.Contain("It earns nothing: the same money in pucca flats would let for about"));
            string value = FounderSheet.Build(ctx).Lines.Single(l => l.WhyKey == "home" && l.WhyId == 4).Value;
            Assert.That(value, Does.Not.Contain("About").And.Not.Contain("materials are in").And.Contain("builds in"), "its materials come at once, so the price is the price");
            WhyVm why = WhyView.Build(ctx, "home", 4);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Fittings: marble, bathrooms, wiring"));
            string words = string.Join(" ", why.Rows.Select(r => r.Label));
            Assert.That(words, Does.Contain("straight from the district").And.Contain("You live in your haveli").And.Contain("It earns nothing."));
        }

        // Every step's Why? names what it gives; the next one's price is made of the builder's price, less your kiln's bricks.
        [Test]
        public void Whys()
        {
            Simulation sim = Situations.Rich();
            ViewContext ctx = ViewKit2.Context(sim);
            Era(sim, "hamlet");
            for (int i = 0; i < sim.Config.Game.Home.Steps.Count; i++)
            {
                WhyVm why = WhyView.Build(ctx, "home", i);
                Assert.That(why.Rows.Count, Is.GreaterThanOrEqualTo(3), "store, rest and beds");
                Assert.That(why.Footnote, Is.Not.Empty);
                Assert.That(why.Value == null || !why.Value.Contains("·"), Is.True, "the headline is one short figure, not the row of numbers (it ran over the title)");
            }
            WhyVm next = WhyView.Build(ctx, "home", 1);
            Assert.That(next.Rows.Any(r => r.Label == "You pay now" && r.Value == "45,000 coins"), Is.True, string.Join(" | ", next.Rows.Select(r => r.Label + "=" + r.Value)));
            Assert.That(next.Value, Is.EqualTo("45,000 coins"), "the next step's headline is its price");
            Assert.That(WhyView.Build(ctx, "home", 0).Value, Is.EqualTo(ctx.Fmt.Coins(HomeRules.Hut(sim).BookValue)), "the home lived in: its book value");
            WhyVm store = WhyView.Build(ctx, "store", 0);
            Assert.That(store.Rows.Any(r => r.Label == "Your hut holds" && r.Value == "2,000 kg"), Is.True, string.Join(" | ", store.Rows.Select(r => r.Label + "=" + r.Value)));
        }

        // AC-14: in the Township a haveli adds a +5 row to Livability's Why?.
        [Test]
        public void LivabilityRow()
        {
            Simulation sim = Situations.TownshipBuilt();
            sim.State.Farm.Founder.HomeStep = 3;
            TownLifeRules.AtClose(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            WhyVm why = WhyView.Build(ctx, "lifeScore", TownLifeDef.Livability);
            Assert.That(why.Rows.Count, Is.EqualTo(TownLifeDef.PartsEach + 1));
            Assert.That((why.Rows.Last().Label, why.Rows.Last().Value), Is.EqualTo(("Your haveli", "5.0 points")));
            Assert.That(WhyView.Build(ctx, "lifeScore", TownLifeDef.Health).Rows.Count, Is.EqualTo(TownLifeDef.PartsEach), "only Livability");

            // A step finished since the reading counts from the next close: the rows keep adding up to the score shown (the sprint's review).
            sim.State.Farm.Founder.HomeStep = 2;
            TownLifeRules.AtClose(sim);
            sim.State.Farm.Founder.HomeStep = 3;
            why = WhyView.Build(ViewKit2.Context(sim), "lifeScore", TownLifeDef.Livability);
            Assert.That((why.Rows.Last().Label, why.Rows.Last().Value), Is.EqualTo(("Your pucca house", "2.0 points")), "the pucca's points until the next reading");
        }
    }
}
