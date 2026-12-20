using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Pollution and noise as the player reads them (spec 042 §3.3, §3.4, US-312, Preview 38; AC-6, AC-7, AC-13).</summary>
    public class EmissionViewTests
    {
        private static Business Plant(Simulation sim) { return sim.State.Businesses.Businesses.Last(); }

        private static void Limits(Simulation sim)
        {
            PolicyState s = PolicyRules.Of(sim, PolicyId.Pollution);
            s.Status = PolicyStatus.Active; s.PaidCloses = 5;
        }

        // Screen 1 and 2: the layer is locked until a source stands, then five steps of one hue on the worse of smoke and noise; a clean acre is not tinted; Coverage has no smoke.
        [Test]
        public void Overlay()
        {
            Simulation none = Situations.Township();
            OverlayChoiceVm locked = OverlayView.Choices(ViewKit2.Context(none)).Single(c => c.Kind == OverlayKind.Pollution);
            Assert.That(locked.Muted, Is.True, "no kiln, factory or generator yet");
            Assert.That(OverlayView.Build(ViewKit2.Context(none), OverlayKind.Pollution).Steps.All(s => s == OverlayVm.NoStep), Is.True);

            Simulation sim = Situations.Plant();
            ViewContext ctx = ViewKit2.Context(sim);
            ulong hash = sim.State.ComputeHash();
            Assert.That(OverlayView.Choices(ctx).Single(c => c.Kind == OverlayKind.Pollution).Muted, Is.False);
            OverlayVm vm = OverlayView.Build(ctx, OverlayKind.Pollution);
            Assert.That(vm.Labels, Is.EqualTo(new[] { "Faint", "Light", "Some", "Heavy", "Severe" }));
            int plant = Plant(sim).TileId;
            Assert.That(vm.Steps[plant], Is.EqualTo(SmokeRules.Step(sim, plant) - 1), "the plant's own acre");
            Assert.That(vm.Steps.Where(s => s >= 0).Min(), Is.GreaterThanOrEqualTo(0));
            Assert.That(vm.Steps.Max(), Is.GreaterThan(0), "the middle is worse than the rim");
            for (int t = 0; t < vm.Steps.Length; t++)
                if (SmokeRules.Step(sim, t) == 0) Assert.That(vm.Steps[t], Is.EqualTo(OverlayVm.NoStep), "a clean acre is not tinted: " + t);
            Assert.That(OverlayView.Build(ctx, OverlayKind.Coverage).Note, Does.Not.Contain("moke"));
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash), "an overlay reads and never changes");
        }

        // Screen 3: a tap lists each source's smoke and noise at the acre, then the acre's total; the ? opens a Why? in words.
        [Test]
        public void Tap()
        {
            Simulation sim = Situations.Plant();
            ViewContext ctx = ViewKit2.Context(sim);
            int plant = Plant(sim).TileId;
            OverlayCardVm card = OverlayView.Card(ctx, OverlayKind.Pollution, plant);
            Assert.That(card.Title, Is.EqualTo("Pollution at acre " + plant));
            Assert.That(card.Value, Is.EqualTo("Heavy"));
            Assert.That(card.Rows.Select(r => r.Key), Is.EqualTo(new[] { "Food processing plant · smoke", "Food processing plant · noise" }));
            Assert.That(card.Rows[0].Value, Is.EqualTo("−6.0 land value, −4.0 health"));
            Assert.That(card.Rows[1].Value, Is.EqualTo("−4.0 land value, −1.0 happiness"));
            Assert.That(card.Line, Is.EqualTo("In all: land value −10.0 points, health −4.0 points a season, happiness −1.0 points."));
            Assert.That(card.WhyKey, Is.EqualTo(OverlayView.PollutionWhyKey));
            WhyVm why = WhyView.Build(ctx, card.WhyKey, card.WhyId);
            WhyTests.AssertWords(card.Title, why);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Food processing plant").And.Contain("Smoke takes at most, from an acre"));

            Limits(sim);
            OverlayCardVm halved = OverlayView.Card(ctx, OverlayKind.Pollution, plant);
            Assert.That(halved.Rows[0].Value, Is.EqualTo("−3.0 land value, −2.0 health"));
            Assert.That(halved.Line, Does.EndWith("The pollution limits halved every figure."));
            Assert.That(WhyView.Build(ctx, card.WhyKey, card.WhyId).Rows.Select(r => r.Label), Does.Contain("The pollution limits"));

            int clean = sim.State.Land.Tiles.First(t => OverlayView.IsLand(sim, t) && SmokeRules.Step(sim, t.Id) == 0).Id;
            OverlayCardVm none = OverlayView.Card(ctx, OverlayKind.Pollution, clean);
            Assert.That((none.Value, none.Rows.Count), Is.EqualTo(("Clean", 0)));
            Assert.That(none.Line, Is.EqualTo("No smoke or noise reaches this acre."));
        }

        // Screen 4: the founding card counts what its smoke and noise reach, for the plant as for the kiln.
        [Test]
        public void FoundingCard()
        {
            Simulation sim = Situations.Plant();
            ViewContext ctx = ViewKit2.Context(sim);
            BusinessTypeDef t = BusinessRules.Defs(sim).Types.First(x => x.Id == "food_plant");
            int tile = Plant(sim).TileId;
            Assert.That(KilnSheet.Footprint(sim, t, tile).Count, Is.GreaterThan(5), "300 m reaches three acres out");
            Assert.That(KilnSheet.Smoke(ctx, t, tile), Does.StartWith("Its smoke and noise lower land value on ").And.Contain("Built in "));
            Assert.That(KilnSheet.Footprint(sim, BusinessRules.Defs(sim).Types.First(x => x.Id == "flour_mill"), tile), Is.Empty, "a business that doesn't pollute has no footprint");
        }

        // Screen 5: the buffer rule's refusal names the source and why it is a buffer.
        [Test]
        public void BufferReason()
        {
            Simulation sim = Situations.Plant();
            ViewContext ctx = ViewKit2.Context(sim);
            Business plant = Plant(sim);
            var map = sim.Config.Game.Map;
            var farms = Enumerable.Range(0, map.Parcels.Count).Where(i => sim.State.Land.Tiles[map.Parcels[i].Tiles[0]].Terrain == Terrain.Farm).ToList();
            int blocked = -1;
            foreach (int f in farms.Where(i => !sim.State.Land.Parcels[i].Protected))
            {
                foreach (int g in farms.Where(g => g != f))
                {
                    sim.State.Land.Parcels[g].Zone = (int)Zone.Industrial; // an industrial parcel beside it, with the plant standing on it
                    int by = LandUseRules.BufferBlocker(sim, f, Zone.Residential);
                    if (by >= 0 && sim.State.Land.Tiles[by].ParcelId == g) { plant.TileId = by; blocked = f; break; }
                    sim.State.Land.Parcels[g].Zone = 0;
                }
                if (blocked >= 0) break;
            }
            Assert.That(blocked, Is.GreaterThanOrEqualTo(0), "two farm parcels side by side");
            sim.State.Land.Parcels[blocked].Owned = true; // yours and in the plan, so only the buffer stands in the way
            sim.State.Land.Parcels[blocked].InPlan = true;
            string reason = ZoningViews_Blocked(ctx, blocked);
            Assert.That(reason, Does.Contain("touches this land: leave a field or a road between").And.Contain("Its smoke and noise reach 300 m"));
        }

        private static string ZoningViews_Blocked(ViewContext ctx, int parcel)
        {
            SheetVm vm = ZoningViews.UseSheet(ctx, parcel);
            return vm.Lines.Where(l => l.Action != null && l.Action.DisabledReason != null).Select(l => l.Action.DisabledReason).FirstOrDefault(r => r.Contains("touches")) ?? "none: " + string.Join(" | ", vm.Lines.Select(l => l.Label + "=" + (l.Action == null ? "-" : l.Action.Enabled + "/" + l.Action.DisabledReason)));
        }

        // Screens 6 and 7: the policy's row and its two lines. With a plant standing it says what the limits keep and cost, each with a ?; with none, the honest note.
        [Test]
        public void PolicyLines()
        {
            Simulation none = Situations.Township();
            SheetVm bare = PolicySheet.Build(ViewKit2.Context(none));
            LineVm note = bare.Lines.Single(l => l.Label == "No factory has opened yet. Nothing to limit.");
            Assert.That(note.Note, Does.Contain("only cost the town").And.Contain("never closes one of yours"));
            Assert.That(bare.Lines.Any(l => l.WhyKey == PolicySheet.PollutionWhyKey), Is.False);

            Simulation sim = Situations.Plant();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = PolicySheet.Build(ctx);
            LineVm row = vm.Lines.Single(l => l.WhyKey == "policy" && l.Label == "Pollution limits");
            Assert.That(row.Action.Label, Is.EqualTo("Enact"));
            Assert.That(row.Note, Does.Contain("Helps: every factory's smoke and noise are halved"));
            LineVm saves = vm.Lines.Single(l => l.Label == "Saves, today"), costs = vm.Lines.Single(l => l.Label == "Costs you, today");
            Assert.That((saves.WhyKey, costs.WhyKey), Is.EqualTo((PolicySheet.PollutionWhyKey, PolicySheet.PollutionWhyKey)));
            Assert.That(costs.Value, Does.EndWith("a season"));
            Assert.That(costs.Note, Does.Contain("Food processing plant ").And.Contain("The town pays the inspector"), "the plant is listed with its estimate");
            foreach (LineVm l in new[] { saves, costs }) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            Assert.That(vm.Lines.Count(l => l.WhyKey == "policy"), Is.EqualTo(6));
        }

        // Screen 8: the compliance line on the plant's books, once it has been charged.
        [Test]
        public void ComplianceInTheBooks()
        {
            Simulation sim = Situations.Plant();
            Business plant = Plant(sim);
            Limits(sim);
            long sales = 400_000_00L;
            plant.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, sales), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Sales, -sales));
            long fee = SmokeRules.Compliance(sim, plant);
            Assert.That(fee, Is.GreaterThan(0));
            plant.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.compliance", "business:" + plant.Id, new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Compliance, fee), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -fee));
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessSheet.Build(ctx, plant.Id, BusinessSheet.Books);
            Assert.That(vm.Lines.Select(l => l.Label), Does.Not.Contain("Grinding fees").And.Contain("Chips, cornflakes, pulp and milk sold"), "the plant's books speak of the plant, not the mill");
            LineVm line = vm.Lines.Single(l => l.Label == "Compliance");
            Assert.That(line.Value, Does.Contain("−").Or.Contain("-").Or.Contain(ctx.Fmt.Coins(fee)));
            WhyTests.AssertWords(line.Label, WhyView.Build(ctx, line.WhyKey, line.WhyId));
        }
    }
}
