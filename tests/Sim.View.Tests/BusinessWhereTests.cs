using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>ADR 0379 (Preview 96): which land each business goes on, said in the list, on its page and where the use of land is changed.</summary>
    public class BusinessWhereTests
    {
        private static readonly string[] Industry = { "brick_kiln", "rice_oil_mill", "construction_firm", "truck_company", "food_plant", "textile_mill" };

        private static int Type(Simulation sim, string id) { return BusinessRules.Defs(sim).IndexOfType(id); }

        private static LineVm Where(Simulation sim, string id) { return BusinessResearchSheet.Build(ViewKit2.Context(sim), Type(sim, id)).Lines[0]; }

        /// <summary>The groups of the list: each heading with the kinds under it.</summary>
        private static Dictionary<string, List<string>> Groups(Simulation sim)
        {
            var groups = new Dictionary<string, List<string>>();
            string at = "";
            foreach (LineVm l in BusinessesSheet.Build(ViewKit2.Context(sim)).Lines)
            {
                if (l.IsHeader) at = l.Label;
                else if (l.Buttons != null) (groups.TryGetValue(at, out List<string> g) ? g : groups[at] = new List<string>()).AddRange(l.Buttons.Select(b => b.Id.Substring("start:".Length)));
            }
            return groups;
        }

        [Test]
        public void The_List_From_The_Town()
        {
            Simulation sim = Situations.Estate();
            Dictionary<string, List<string>> g = Groups(sim);
            Assert.That(g.Keys, Is.EqualTo(new[] { "Shops and services · on land you use for shops", "Industry · on the industrial estate only", "On your farmland", "On the town's own plots · rented from the town" }));
            Assert.That(g["Industry · on the industrial estate only"], Is.EqualTo(Industry));
            Assert.That(g["On your farmland"], Is.EqualTo(new[] { "flour_mill", "dairy_farm" }));
            Assert.That(g["On the town's own plots · rented from the town"], Is.EqualTo(new[] { "mall", "it_firm", "export_house" }));
            Assert.That(g.Values.Sum(x => x.Count), Is.EqualTo(BusinessRules.Defs(sim).Types.Count), "every kind once");
        }

        [Test]
        public void The_List_Before_The_Town()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 3; i++) Situations.Ok(sim, new DebugNextEra());
            Assert.That((LandUseRules.On(sim), LandUseRules.EstateOnly(sim)), Is.EqualTo((true, false)), "a Township");
            Dictionary<string, List<string>> g = Groups(sim);
            Assert.That(Where(sim, "rice_oil_mill").Note, Is.EqualTo("Its plot needs a road, power and water. From the Town, industry goes on the industrial estate only."));
            Assert.That(g["Industry · on land you use for industry"], Is.EqualTo(Industry));
            Assert.That(BusinessesSheet.Build(ViewKit2.Context(sim)).Lines.Any(l => l.Label == "Until the Town. Then the industrial estate opens, and new industry goes only there."), Is.True);
            Assert.That(Groups(Situations.Town()).Keys, Is.EqualTo(new[] { "" }), "before the town plan any acre of yours takes any of them");
        }

        // Every kind's page starts with where it goes (those on the town's plots have the plot, its rent and what it waits for).
        [Test]
        public void Every_Page_Says_Where()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (string id in Groups(sim).Where(g => !g.Key.StartsWith("On the town's")).SelectMany(g => g.Value))
            {
                LineVm row = Where(sim, id);
                Assert.That(row.Label, Is.EqualTo("Where it goes"), id);
                Assert.That(row.Value == "The industrial estate", Is.EqualTo(Industry.Contains(id)), id);
                Assert.That(row.Action != null, Is.EqualTo(Industry.Contains(id)), id + ": See opens the estate");
                WhyTests.AssertWords(id, WhyView.Build(ctx, row.WhyKey, row.WhyId));
            }
            Assert.That(Where(sim, "food_plant").Note, Is.EqualTo("3 of its 6 plots are free. Lease or buy one first."), "the grid isn't built, so the empty plots of yours are not ready for it");
            Assert.That(Where(sim, "truck_company").Note, Is.EqualTo("You have a plot ready for it"));
            Assert.That(Where(sim, "tea_stall").Value, Is.EqualTo("A pitch in the square, or land you use for shops"));
            Assert.That(Where(sim, "dairy_farm").Value, Is.EqualTo("Your farmland"));
        }

        // Where to build: from the Town industry is asked on the estate's plots only, and no acre of yours is lit for it.
        [Test]
        public void Only_The_Estate_Is_Lit()
        {
            Simulation sim = Situations.Estate();
            ViewContext ctx = ViewKit2.Context(sim);
            List<HutPlaceVm> places = BusinessPlacement.Places(ctx, Type(sim, "truck_company"));
            Assert.That(places.All(p => sim.State.Land.Tiles[p.TileId].Terrain == Terrain.Estate), Is.True);
            Assert.That(places.Any(p => p.Allowed), Is.True);
            Assert.That(BusinessWhere.Hint(ctx, Type(sim, "truck_company")), Does.StartWith("Tap a lit plot: one of the estate"));
            Assert.That(BusinessWhere.Hint(ctx, Type(sim, "bakery")), Does.StartWith("Tap a lit acre: an empty field you own"));
            Assert.That(places.Where(p => !p.Allowed).All(p => p.Reason.Length > 0), Is.True);
            Assert.That(BusinessPlacement.Places(ctx, Type(sim, "dairy_farm")).Any(p => sim.State.Land.Tiles[p.TileId].Terrain == Terrain.Farm), Is.True);
        }

        // Change use: from the Town industry is a row with See, not a choice; land that is industry already says it is the last of its kind.
        [Test]
        public void Change_Use()
        {
            Simulation sim = Situations.Estate();
            Parcel p = sim.State.Land.Parcels.First(x => sim.Config.Game.Map.Parcels[x.Id].ForSale && !x.Owned && !LandRules.Locked(sim, x.Id) && sim.Config.Game.Map.Parcels[x.Id].Tiles.Count > 1 && sim.Config.Game.Map.Parcels[x.Id].Tiles.All(t => sim.State.Land.Tiles[t].Terrain == Terrain.Farm));
            p.Owned = true;
            LineVm row = ZoningViews.UseSheet(ViewKit2.Context(sim), p.Id).Lines.Single(l => l.Label == "Industry");
            Assert.That((row.Value, row.Action.Label, row.Action.Opens.Value.Kind), Is.EqualTo(("On the industrial estate only", "See", BusinessWhere.EstateKind)));
            Assert.That(sim.Execute(new ZoneParcel(sim.State.Clock.SimTime, sim.Config.Game.Map.Parcels[p.Id].Id, Zone.Industrial)).Reason, Is.EqualTo(RejectReason.EstateOnly));
            p.Zone = (int)Zone.Industrial; // changed before the Town, still empty
            row = ZoningViews.UseSheet(ViewKit2.Context(sim), p.Id).Lines.Single(l => l.Label == "Industry");
            Assert.That((row.Badge, row.Value), Is.EqualTo(("Now", "What stands here stays. New industry goes on the estate")));
            SheetVm field = FieldSheets.ForTile(ViewKit2.Context(sim), sim.Config.Game.Map.Parcels[p.Id].Tiles[0]);
            Assert.That(field.Lines.Single(l => l.Label == "New industry").Note, Is.EqualTo("Change this land to homes, shops or farmland: it is free"));
            Assert.That(field.Lines.Any(l => l.Label == "Ready to build?"), Is.False);
            // Beside a mill of yours on the same land it can't change, and says so (seen in the Editor).
            {
                sim.State.Businesses.Businesses.Single(b => b.Type == Type(sim, "brick_kiln")).TileId = sim.Config.Game.Map.Parcels[p.Id].Tiles[1]; // the kiln, as if from before the Town
                field = FieldSheets.ForTile(ViewKit2.Context(sim), sim.Config.Game.Map.Parcels[p.Id].Tiles[0]);
                Assert.That(field.Lines.Single(l => l.Label == "New industry").Note, Is.EqualTo("What stands beside it keeps this land for industry. You can still farm this acre."));
            }
        }
    }
}
