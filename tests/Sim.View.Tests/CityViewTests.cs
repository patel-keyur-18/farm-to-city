using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-338 (spec 049 §3.6 to §3.8, Preview 82): <i>Becoming a City</i>, <i>Your City</i>, the letter, the Codex card, the Chronicle, the Town page and the rival's plan.</summary>
    public class CityViewTests
    {
        private static int Era(Simulation sim, string id) { return sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == id); }

        private static Simulation Town()
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = Era(sim, "town");
            for (int i = 0; i < TreasuryState.Departments; i++) sim.State.Treasury.Condition[i] = Fixed.One;
            sim.State.Township.UtilitiesBuilt = 1 << UtilityDef.Tower | 1 << UtilityDef.Grid;
            sim.DrainEvents();
            return sim;
        }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.First(l => l.Label == label); }

        // Four goals: what the town has, a way to act on each until it is met, a green Done after, a Why? each, and what comes with the City.
        [Test]
        public void BecomingACity()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ProgressSheet.Build(ctx);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("Becoming a City", "What your town needs to become a City")));
            LineVm[] goals = vm.Lines.Where(l => l.WhyKey == "era").ToArray();
            Assert.That(goals.Select(g => g.Label), Is.EqualTo(new[] { "People living in the town", "The college", "The hospital", "The solar park" }));
            Assert.That(goals.Select(g => g.Action.Label), Is.All.EqualTo("See"));
            Assert.That(goals.Select(g => g.Action.Kind), Is.All.EqualTo(ActionKind.Secondary));
            Assert.That(goals.Select(g => g.Action.Opens.Value.Kind), Is.EqualTo(new[] { "Town", "Tile", "Tile", "Tile" }));
            Assert.That(goals.Skip(1).Select(g => g.Action.Opens.Value.Id), Is.EqualTo(new long[] { CollegeRules.Def(sim).Tile, HospitalRules.Def(sim).Tile, SolarRules.Def(sim).Tile }));
            Assert.That(goals[0].Value, Does.Match(@"^[\d,]+ of 1,500 · 150 of them in the old village$"));
            Assert.That(goals[2].Value, Is.EqualTo("Not yet · the town's share is " + ctx.Fmt.Coins(HospitalRules.Share(sim))));
            foreach (LineVm g in goals) WhyTests.AssertWords(g.Label, WhyView.Build(ctx, g.WhyKey, g.WhyId));
            Assert.That(vm.Lines.SkipWhile(l => !l.IsHeader).Select(l => l.Label), Is.EqualTo(new[] { "When you're a City", "A textile mill, a shopping mall, an IT firm and an export house", "The city goes on growing, to about 2,500 people" }), "the City's businesses join as each is built");

            sim.State.Township.College.Status = DistrictBuildStatus.Open;
            sim.State.Township.Hospital.Status = DistrictBuildStatus.Building;
            sim.State.Township.Hospital.ReadyAt = sim.State.Clock.SimTime + 41 * 3600;
            sim.State.Township.Solar.Status = DistrictBuildStatus.Open;
            sim.State.Treasury.Condition[5] = Fixed.Zero;
            goals = ProgressSheet.Build(ViewKit2.Context(sim)).Lines.Where(l => l.WhyKey == "era").ToArray();
            Assert.That((goals[1].Badge, goals[1].Value, goals[1].Action), Is.EqualTo(("Done", "Open", (ActionVm)null)));
            Assert.That((goals[2].Badge, goals[2].Value), Is.EqualTo(((string)null, "Building, ready in 1 d 17 h")));
            Assert.That((goals[3].Badge, goals[3].Value), Is.EqualTo(((string)null, "Built, but not working")), "unpaid: not counted, and it says so");
        }

        // Afterwards: Your City, the Town page and the words of the banner, the letter, the towns list and the Chronicle.
        [Test]
        public void YourCity()
        {
            Simulation sim = Town();
            Assert.That(TownSheet.Build(ViewKit2.Context(sim)).Subtitle, Does.Not.Contain("City"));
            sim.State.Era.Current = Era(sim, "city");
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ProgressSheet.Build(ctx);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("Your City", "Your Town is a City.")));
            Assert.That(vm.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Now open to you", "A textile mill, a shopping mall, an IT firm and an export house", "The city goes on growing, to about 2,500 people" }));
            Assert.That(TownSheet.Build(ctx).Subtitle, Does.StartWith("A City · "));
            foreach (string key in new[] { "city.banner", "city.bannerSub", "letter.city", "letterTitle.city", "towns.era.city" }) Assert.That(ctx.Strings.Has(key), Is.True, key);
            Assert.That(ChronicleWords.Line(ctx, new Sim.Core.History.ChronicleEntry { Kind = ChronicleKind.City, A = 1503 }), Is.EqualTo("The town became a city: 1,503 people now."));
        }

        // ADR 0358: with no clean water and no grid, both stand in the rival's plan before the solar park, each with a share you can pay.
        [Test]
        public void TheRivalsPlan()
        {
            Simulation sim = Situations.Opposed();
            sim.State.Township.UtilitiesBuilt = 0;
            SheetVm vm = new SheetVm();
            RivalSheet.HallSection(ViewKit2.Context(sim), vm);
            LineVm[] plan = vm.Lines.SkipWhile(l => l.Label != "The council plan").Skip(1).Take(7).ToArray();
            Assert.That(plan.Select(l => l.Label), Is.EqualTo(new[] { "The watchman's post", "The highway junction", "The water tower", "The grid connection", "The solar park", "The hospital", "The college" }));
            Assert.That(plan.Skip(4).Take(2).Select(l => l.Action.DisabledReason), Is.EqualTo(new[] { "It needs the grid first", "It needs clean water first" }));
            Assert.That(plan.Select(l => l.Icon), Does.Contain("village_tower_e").And.Contain("village_grid_e"));
        }

        [Test]
        public void TheCodexCard()
        {
            Simulation sim = Town();
            sim.State.Guidance.Skipped = true; // past the first session
            CollegeRules.State(sim).Status = DistrictBuildStatus.Open;
            var found = CodexWatch.Observe(sim, new SimEvent[] { new EraUnlocked(sim.State.Clock.SimTime, "city") });
            Assert.That(found.Select(f => f.Id), Is.EqualTo(new[] { "aCity" }));
            Assert.That(CodexWatch.Observe(sim, new SimEvent[] { new EraUnlocked(sim.State.Clock.SimTime, "town") }).Any(f => f.Id == "aCity"), Is.False);
            sim.Execute(CodexWatch.Command(sim.State.Clock.SimTime, found));
            WhyVm card = CodexSheet.Card(ViewKit2.Context(sim), sim.Config.Game.Codex.IndexOf("aCity"));
            Assert.That((card.Kicker, card.Title), Is.EqualTo(("Community", "A City")));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("Your city has " + ViewKit2.Context(sim).Fmt.Integer(TownGateRules.Residents(sim)) + " people, and 0 of them study at the college."));
        }
    }
}
