using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-353 (spec 050 §7, AC-11; Preview 85): the textile mill's screens, every number with its Why? and no word of the food plant's.</summary>
    public class TextileViewTests
    {
        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null && l.Label != "Output"))
            {
                WhyVm why = WhyView.Build(ctx, l.WhyKey, l.WhyId);
                WhyTests.AssertWords(l.Label ?? l.WhyKey, why);
                foreach (string text in why.Rows.SelectMany(r => new[] { r.Label, r.Value })) Assert.That((text ?? "").ToLowerInvariant(), Does.Not.Contain("chips").And.Not.Contain("food plant").And.Not.Contain("potato").And.Not.Contain("fruit"), l.Label);
            }
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("textile.").And.Not.Contain("⟦"));
        }

        private static Business Mill(Simulation sim) { return sim.State.Businesses.Businesses.Last(); }

        [Test]
        public void Research()
        {
            Simulation sim = Situations.Textile();
            ViewContext ctx = ViewKit2.Context(sim);
            int type = BusinessRules.Defs(sim).IndexOfType("textile_mill");
            SheetVm vm = BusinessResearchSheet.Build(ctx, type);
            Assert.That((vm.Lines[0].Label, vm.Lines[0].Value), Is.EqualTo(("Where it goes", "The industrial estate")));
            Assert.That(vm.Lines[0].Note, Does.Contain("a plot of 2 acres"));
            Assert.That(vm.Lines[1].Value, Is.EqualTo("Both working"));
            LineVm still = vm.Lines.Single(l => l.Label == "A day standing still");
            Assert.That((still.NoteTone, still.Value.StartsWith("about ")), Is.EqualTo((Tone.Warn, true)));
            var sizes = vm.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("plan:")).ToList();
            Assert.That(sizes.Select(l => l.Label), Is.EqualTo(new[] { "Small · 40 workers", "Medium · 70 workers", "Large · 100 workers" }));
            Assert.That(sizes.Select(l => l.Value.Split(' ')[0]), Is.EqualTo(new[] { "5.6", "9.8", "14" }), "tonnes a day");
            Words(ctx, vm);
            Words(ctx, BusinessPlanSheet.Build(ctx, type, false));

            sim.State.Township.Solar.Status = DistrictBuildStatus.None;
            Assert.That(BusinessResearchSheet.Build(ctx, type).Lines[1].Value, Is.EqualTo("The solar park isn't working"));
        }

        [Test]
        public void TheDay()
        {
            Simulation sim = Situations.Textile();
            Business b = Mill(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessSheet.Build(ctx, b.Id, null);
            Assert.That(vm.Lines.Single(l => l.Label == "Made").Value, Does.Match(@"^[\d,]+ m of cloth · [\d,]+ kg of cottonseed$"));
            Assert.That(vm.Lines.Any(l => l.Label == "Stars" || l.Label == "Lines"), Is.False);
            LineVm own = vm.Lines.Single(l => l.Tabs != null);
            Assert.That((own.Tabs.Select(t => t.Label), own.TabOn), Is.EqualTo((new[] { "None", "500 kg", "2,000 kg", "All" }, "own:500000")));
            sim.Execute(own.Tabs[2].Create(sim.State.Clock.SimTime));
            Assert.That(BusinessSheet.Build(ctx, b.Id, null).Lines.Single(l => l.Tabs != null).TabOn, Is.EqualTo("own:2000000"));
            Words(ctx, vm);
            Words(ctx, BusinessSheet.Build(ctx, b.Id, "settings"));
            Words(ctx, BusinessSheet.Build(ctx, b.Id, "books"));

            sim.State.Township.Solar.Status = DistrictBuildStatus.None;
            b.Plant.Idle = true;
            LineVm idle = BusinessSheet.Build(ctx, b.Id, null).Lines.First(l => l.Banner && l.Label != null && l.Label.StartsWith("No power"));
            Assert.That((idle.Label, idle.Note.Contains("solar park")), Is.EqualTo(("No power: the mill is idle", true)));
        }

        // The river's row, its card and its state after.
        [Test]
        public void ItsWater()
        {
            Simulation sim = Situations.Textile(2);
            Business b = Mill(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm river = BusinessSheet.Build(ctx, b.Id, null).Lines.Single(l => l.Label == "The river");
            Assert.That((river.Value, river.Action.Enabled), Is.EqualTo(("The mill takes 35 off it", true)));
            ConfirmCardVm card = ConfirmCards.For(ctx, river.Action.Create(sim.State.Clock.SimTime));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "The mill's cash now", "The cleaning plant", "Off the river", "Its upkeep a season", "The mill's cash after" }));
            Assert.That((card.Rows[2].Value, card.Rows[4].Total, card.Reassure, card.GoLabel.StartsWith("Build it")), Is.EqualTo(("7, not 35", true, true, true)));
            sim.Execute(river.Action.Create(sim.State.Clock.SimTime));
            river = BusinessSheet.Build(ctx, b.Id, null).Lines.Single(l => l.Label == "The river");
            Assert.That((river.Value, river.Action), Is.EqualTo(("The mill takes 7 off it", (ActionVm)null)));
        }

        // Spec 050 G7: the card says what waiting costs, the head's choice is the green button, and the away card says who dealt with it.
        [TestCase("breakdown", "rush", "has it repaired")]
        [TestCase("supplier_strike", "second", "finds a second supplier")]
        public void HeadsCard(string id, string choice, string words)
        {
            Simulation sim = Situations.Textile();
            ViewContext ctx = ViewKit2.Context(sim);
            EventsState st = EventRules.State(sim);
            int def = sim.Config.Game.Events.IndexOf(id);
            st.Waiting.Clear();
            st.Waiting.Add(new PendingEvent { Id = 9001, Def = def, RaisedAt = sim.State.Clock.SimTime, ExpiresAt = sim.State.Clock.SimTime + 20 * 3600, Target = Mill(sim).Id, Target2 = 1 });
            SheetVm vm = EventSheet.Card(ctx, 9001);
            LineVm green = vm.Lines.Single(l => l.Action != null && l.Action.Kind == ActionKind.Primary);
            Assert.That(green.Tag, Is.EqualTo("The head's choice"));
            Assert.That(vm.Lines.Last().Label, Is.EqualTo("If you don't answer in 20 h, the mill's head " + words + " and the mill pays."));
            if (id == "breakdown") Assert.That(vm.Lines.Single(l => l.Label == "Wait").Note, Does.EndWith(" coins lost"));
            int pick = sim.Config.Game.Events.Events[def].Choices.ToList().FindIndex(c => c.Id == choice);
            Assert.That(EventSheet.ByHead(ctx, new EventDefaulted(0, 9001, def, pick, 0)), Is.True);
            Assert.That(EventSheet.ByHead(ctx, new EventDefaulted(0, 9001, def, pick, -100)), Is.False, "you paid");
            Assert.That(EventSheet.ByHead(ctx, new EventDefaulted(0, 9001, def, sim.Config.Game.Events.Events[def].Default, 0)), Is.False, "the free choice");
        }

        // Spec 050 G8: both acres are the mill's on the map, its picture follows how they lie, and a one-acre plot says why not.
        [Test]
        public void OnTheMap()
        {
            Simulation sim = Situations.Textile();
            ViewContext ctx = ViewKit2.Context(sim);
            BusinessVm vm = MapView.Build(ctx).Businesses.Single(x => x.TypeId == "textile_mill");
            Assert.That((vm.SecondTile, vm.AlongY, vm.Picture), Is.EqualTo((Mill(sim).SecondTile, true, "textile_mill_e")));
            sim.Execute(new BuyEstatePlot(sim.State.Clock.SimTime, "est2"));
            int one = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("est2")].Tiles[0];
            Assert.That(BusinessPlacement.ReasonFor(ctx, one, BusinessRules.Defs(sim).IndexOfType("textile_mill")), Does.StartWith("It covers two acres"));
        }
    }
}
