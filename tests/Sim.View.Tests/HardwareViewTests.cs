using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The hardware store's screens (spec 038 §3.6, ADR 0276, Preview 45).</summary>
    public class HardwareViewTests
    {
        private static Business Store(Simulation sim) { return sim.State.Businesses.Businesses.Last(); }

        [Test]
        public void Research_AndPlan_CountTheVillagesOnly()
        {
            Simulation sim = Situations.Hardware();
            ViewContext ctx = ViewKit2.Context(sim);
            int type = BusinessRules.Defs(sim).IndexOfType("hardware_store");
            SheetVm research = BusinessResearchSheet.Build(ctx, type);
            Assert.That(research.Lines.Single(l => l.Label == "Your town").Value, Is.EqualTo("your builds and the builders' homes"));
            SheetVm plan = BusinessPlanSheet.Build(ctx, type, false);
            Assert.That(plan.Lines.Any(l => l.Label == "A season (villages only; your town's builds add to it)"));
            Assert.That(plan.Lines.Any(l => l.Label.StartsWith("Power")), Is.False);
            BusinessRules.Projection p = BusinessRules.Projected(sim, sim.Config.Game.Businesses.Types[type], false, 0, Sim.Core.Maths.Fixed.One);
            Assert.That(plan.Lines.Single(l => l.Label == "Profit").Value, Is.EqualTo(ctx.Fmt.Coins(p.Profit)));
        }

        [Test]
        public void Today_ShowsTheDaysSupplyAndWhoChoosesIt()
        {
            Simulation sim = Situations.Hardware();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm today = BusinessSheet.Build(ctx, Store(sim).Id);
            foreach (string good in new[] { "Bricks", "Cement", "Timber", "Steel" })
                Assert.That(today.Lines.Single(l => l.Label == good).Value, Does.EndWith("left"), good);
            Assert.That(today.Lines.Single(l => l.Label == "Builders and villages choosing you").Value, Does.Contain("%"));
        }

        [Test]
        public void Settings_HasFourPriceButtons_TheCurrentOneMarked()
        {
            Simulation sim = Situations.Hardware();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm settings = BusinessSheet.Build(ctx, Store(sim).Id, "settings");
            var row = settings.Lines.Single(l => l.Buttons != null).Buttons;
            Assert.That(row.Select(x => x.Label), Is.EqualTo(new[] { "5% cheaper", "Market price", "5% dearer", "10% dearer" }));
            Assert.That(row.Single(x => x.Chosen).Label, Is.EqualTo("Market price"));
        }

        [Test]
        public void BuildCard_SaysWhatComesFromYourStore()
        {
            Simulation sim = Situations.Hardware();
            ViewContext ctx = ViewKit2.Context(sim);
            int tile = -1;
            foreach (Sim.Core.Land.Tile t in sim.State.Land.Tiles)
            {
                Sim.Core.Land.Parcel p = sim.State.Land.Parcels[t.ParcelId];
                if (!p.Owned || t.Terrain != Sim.Core.Definitions.Terrain.Farm || sim.State.Farm.CropOn(t.Id) != null) continue;
                p.InPlan = true;
                p.Zone = (int)Zone.Residential;
                if (Sim.Core.People.HouseRules.Place(sim, t.Id) == RejectReason.None) { tile = t.Id; break; }
            }
            ConfirmCardVm card = ConfirmCards.For(ctx, new Sim.Core.Commands.BuildFamilyHouse(sim.State.Clock.SimTime, tile));
            Assert.That(card.Rows.Select(r => r.Label), Has.Some.StartsWith("From your store, at its cost: 2,400 bricks"));
        }
    }
}
