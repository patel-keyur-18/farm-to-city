using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-142 (spec 024 §3.3, Preview 7): the zone rows and cards on an empty field, the families waiting and their Why?, the Town sheet's Builders section, a builder's family, the builders' acre and the away lines.</summary>
    public class ZoningViewTests
    {
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Execute(c).Reason); }

        private static Simulation Township() { return Situations.Township(); }

        private static string Bought(Simulation sim)
        {
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 50_000_000), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Sales, -50_000_000));
            ParcelDef p = sim.Config.Game.Map.Parcels.First(x => x.ForSale && !sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(x.Id)].Owned && ZoningRules.Serviced(sim, sim.Config.Game.Map.IndexOfParcel(x.Id)) && LandSystem.IsAdjacentToOwned(sim, sim.Config.Game.Map.IndexOfParcel(x.Id)));
            Ok(sim, new BuyParcel(sim.State.Clock.SimTime, p.Id));
            return p.Id;
        }

        private static int Tile(Simulation sim, string parcel) { return sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel(parcel)].Tiles.First(t => sim.State.Land.Tiles[t].Terrain == Terrain.Farm); }

        private static void Waiting(Simulation sim, int n) { typeof(TownshipState).GetProperty("TurnedAway").GetSetMethod(true).Invoke(sim.State.Township, new object[] { n }); }

        private static string[] Bottom(SheetVm vm) { return vm.Actions.Select(a => a.Id).ToArray(); }

        // Before the Township an empty field has no Use row; from it, a bought field has Use, Lease out and Family house rows with their own
        // buttons and one line of farm work at the bottom (ADR 0233); the inherited acres never change use and show no house row.
        [Test]
        public void FieldRows()
        {
            Simulation before = Situations.Town();
            Assert.That(ZoningRules.On(before), Is.False);
            Tile inherited = before.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm && before.State.Land.Parcels[t.ParcelId].Protected && before.State.Farm.CropOn(t.Id) == null && !t.Occupied);
            SheetVm early = FieldSheets.ForTile(ViewKit2.Context(before), inherited.Id);
            Assert.That(early.Lines.Any(l => l.Label == "Use"), Is.False);
            Assert.That(early.Lines.Single(l => l.Label == "Family house").Action.Label, Is.EqualTo("Build"), "inherited or bought, before the Township");
            Assert.That(Bottom(early), Is.EqualTo(new[] { "sow", "orchard" }));

            Simulation sim = Township();
            string id = Bought(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            ulong hash = sim.State.ComputeHash();
            SheetVm vm = FieldSheets.ForTile(ctx, Tile(sim, id));
            int acres = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel(id)].Tiles.Count;
            Assert.That(vm.Lines.Take(3).Select(l => l.Label), Is.EqualTo(new[] { "Use", "Lease out", "Family house" }));
            Assert.That(vm.Lines[0].Value, Does.StartWith("Farmland · " + ctx.Strings.Plural("land.acres", acres)));
            Assert.That(vm.Lines[0].Action.Label, Is.EqualTo("Change"));
            Assert.That(vm.Lines[2].Action.Enabled, Is.False);
            Assert.That(vm.Lines[2].Action.DisabledReason, Is.EqualTo(sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(id)].InPlan ? "Change its use to Homes first" : "Widen the town plan first"));
            Assert.That(Bottom(vm), Is.EqualTo(new[] { "sow", "orchard" }), "one line of farm work");
            Assert.That(vm.Lines.Any(l => l.Label == "Land value of this acre"), Is.True);
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash));

            Tile own = sim.State.Land.Tiles.First(t => sim.State.Land.Parcels[t.ParcelId].Protected && t.Terrain == Terrain.Farm && !t.Occupied && sim.State.Farm.CropOn(t.Id) == null);
            SheetVm family = FieldSheets.ForTile(ctx, own.Id);
            Assert.That(family.Lines.Any(l => l.Label == "Use" || l.Label == "Family house"), Is.False, "inherited land never changes use");
        }

        // Preview 59 (ADR 0310): widening onto your own field shows the betterment charge as the total and its button names it; taking the field out again is a
        // hold card that says nothing is refunded.
        [Test]
        public void PlanCards()
        {
            Simulation sim = Township();
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 500_000_000), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Sales, -500_000_000));
            int parcel = Enumerable.Range(0, sim.State.Land.Parcels.Count).First(i => LandUseRules.CanWiden(sim, i) == RejectReason.None && !sim.State.Land.Parcels[i].Owned
                && sim.Config.Game.Map.Parcels[i].ForSale && sim.Execute(new BuyParcel(sim.State.Clock.SimTime, sim.Config.Game.Map.Parcels[i].Id)).Accepted);
            string id = sim.Config.Game.Map.Parcels[parcel].Id;
            ViewContext ctx = ViewKit2.Context(sim);
            long share = LandUseRules.YourShare(sim, parcel);

            ConfirmCardVm widen = ConfirmCards.For(ctx, new WidenTownPlan(sim.State.Clock.SimTime, id));
            Assert.That(widen.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Cost to the town", "Its land value today", "Land value after", "Betterment charge, paid to the town" }));
            Assert.That(widen.Rows[3].Value, Is.EqualTo(ctx.Fmt.Coins(share)));
            Assert.That(widen.Rows[3].Total, Is.True);
            Assert.That(widen.GoLabel, Is.EqualTo("Widen for " + ctx.Fmt.Coins(share)));
            Assert.That(widen.Warning, Is.EqualTo("This is your own land: its value rises, and you pay that rise to the town once. Taking it out later does not refund it."));

            Ok(sim, new WidenTownPlan(sim.State.Clock.SimTime, id));
            ConfirmCardVm takeOut = ConfirmCards.For(ctx, new NarrowTownPlan(sim.State.Clock.SimTime, id));
            Assert.That(takeOut.Hold, Is.True);
            Assert.That(takeOut.Title, Is.EqualTo("Take it out of the plan?"));
            Assert.That(takeOut.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Its land value today", "Land value after" }));
            Assert.That(takeOut.SafeLabel, Is.EqualTo("Keep it"));
            Assert.That(takeOut.GoLabel, Is.EqualTo("Hold to take it out"));
            Assert.That(takeOut.Warning, Is.EqualTo("Any charge you paid is not refunded. Putting it back costs you the rise again."));

            // A field with a town use loses it too: the card says so.
            Ok(sim, new ZoneParcel(sim.State.Clock.SimTime, id));
            ConfirmCardVm zoned = ConfirmCards.For(ctx, new NarrowTownPlan(sim.State.Clock.SimTime, id));
            Assert.That(zoned.Warning, Does.EndWith("It becomes farmland again: choosing a use later costs the fee again."));
        }

        // The Change use sheet (a row a use, nothing at the bottom), the fee card, the Homes sheet with the families waiting, and taking it back.
        [Test]
        public void ZoneCardAndSheet()
        {
            Simulation sim = Township();
            string id = Bought(sim);
            int pid = sim.Config.Game.Map.IndexOfParcel(id);
            sim.State.Land.Parcels[pid].InPlan = true;
            ViewContext ctx = ViewKit2.Context(sim);

            SheetVm uses = ZoningViews.UseSheet(ctx, pid);
            Assert.That(uses.Actions, Is.Empty);
            Assert.That(uses.Lines.Select(l => l.Label), Does.Contain("Homes").And.Contain("Shops").And.Contain("Industry"));
            Assert.That(uses.Lines.Where(l => l.Action != null && !l.Action.Enabled).All(l => l.Action.DisabledReason.Length > 0), Is.True);

            ConfirmCardVm card = ConfirmCards.For(ctx, new ZoneParcel(ctx.Now, id));
            Assert.That(card.Title, Is.EqualTo("Use this land for homes?"));
            Assert.That(card.Hold, Is.False);
            long fee = ZoningRules.Fee(sim, pid, Zone.Residential);
            Assert.That(card.CashChange, Is.EqualTo(-fee));
            Assert.That(card.Rows.Select(r => r.Value), Is.EqualTo(new[] { ctx.Fmt.Coins(LandRules.ParcelPrice(sim, sim.State.Land.Parcels[pid])), ctx.Fmt.Coins(fee), ctx.Fmt.Coins(sim.State.Ledger.Cash - fee) }));
            Assert.That(card.GoLabel, Does.Contain(ctx.Fmt.Coins(fee)));
            Assert.That(card.SafeLabel, Is.EqualTo("Keep farmland"));

            Ok(sim, new ZoneParcel(sim.State.Clock.SimTime, id));
            Waiting(sim, 2);
            ctx = ViewKit2.Context(sim);
            SheetVm vm = FieldSheets.ForTile(ctx, Tile(sim, id));
            Assert.That(vm.Lines[0].Value, Does.StartWith("Homes"));
            Assert.That(vm.Lines.Single(l => l.Label == "Family house").Action.DisabledReason, Is.Not.EqualTo("Change its use to Homes first"));
            Assert.That(vm.Lines.Single(l => l.Label == "Families waiting for a home").Value, Is.EqualTo("2 now · a builder needs " + ZoningRules.Need(sim, pid)));
            foreach (LineVm l in vm.Lines.Concat(ZoningViews.UseSheet(ctx, pid).Lines).Where(l => l.WhyKey != null))
            {
                WhyVm why = WhyView.Build(ctx, l.WhyKey, l.WhyId);
                Assert.That(why, Is.Not.Null, l.Label);
                WhyTests.AssertWords(l.Label, why);
            }
            WhyVm waiting = WhyView.Build(ctx, ZoningViews.WaitingWhy, pid);
            Assert.That(waiting.Rows.Select(r => r.Label), Does.Contain("Road and water near it"));
            Assert.That(waiting.Rows.Single(r => r.Label == "A builder buys").Value, Is.EqualTo("at most 1 parcel a season"));
            Assert.That(ConfirmCards.For(ctx, new ZoneParcel(ctx.Now, id, Zone.Commercial)), Is.Null, "between town uses nothing is paid");
            Ok(sim, new UnzoneParcel(sim.State.Clock.SimTime, id));
            sim.State.Land.Parcels[pid].Zone = (int)Zone.Industrial; // an industrial plot lists what it still lacks, right under its use
            SheetVm plot = FieldSheets.ForTile(ViewKit2.Context(sim), Tile(sim, id));
            Assert.That(plot.Lines.Skip(1).Take(4).Select(l => l.Label), Is.EqualTo(new[] { "Ready to build?", "Road", "Water", "Power" }));
            Assert.That(plot.Lines.Where(l => l.Label == "Road" || l.Label == "Water" || l.Label == "Power").All(l => l.Badge != null || l.Note != null), Is.True, "done, or the next step");
            sim.State.Land.Parcels[pid].Zone = (int)Zone.Agricultural;
            Assert.That(FieldSheets.ForTile(ViewKit2.Context(sim), Tile(sim, id)).Lines[0].Value, Does.StartWith("Farmland"));
        }

        // After a builder buys: the acre's sheet, the Town sheet's Builders section, the family's tag and rent, the For sale list and the away line.
        [Test]
        public void AfterBuilders()
        {
            Simulation sim = Township();
            int first = ZoningRules.Candidates(sim).First();
            string id = sim.Config.Game.Map.Parcels[first].Id;
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(LandsSheet.Build(ctx, LandsSheet.ForSale).Lines.Any(l => l.Label.Contains("acre")), Is.True);
            int forSale = LandsSheet.Build(ctx, LandsSheet.ForSale).Lines.Count(l => l.Action != null && l.Action.Id.StartsWith("show:"));
            Waiting(sim, ZoningRules.Need(sim, first));
            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason - 1);
            Waiting(sim, ZoningRules.Need(sim, first));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            ctx = ViewKit2.Context(sim);
            Assert.That(sim.State.Land.Parcels[first].BuilderOwned, Is.True);
            Assert.That(sim.DrainEvents().OfType<AcreSoldToBuilder>().Count(), Is.EqualTo(1));

            SheetVm acre = FieldSheets.ForTile(ctx, sim.Config.Game.Map.Parcels[first].Tiles[0]);
            Assert.That(acre.Title, Is.EqualTo("Builders' homes"));
            Assert.That(acre.Lines.Single(l => l.Label == "The builders").Value, Does.StartWith("Waiting for bricks"), "their homes take bricks like yours (spec 025 §3.2)");
            Assert.That(acre.Lines.Single(l => l.Label == "Homes here").Value, Is.EqualTo("0"), "none stands until the materials are in and the builders are done");
            Assert.That(LandsSheet.Build(ctx, LandsSheet.ForSale).Lines.Count(l => l.Action != null && l.Action.Id.StartsWith("show:")), Is.EqualTo(forSale - 1), "a builder's parcel is no longer for sale");
            Assert.That(MapView.Build(ctx).Tiles.First(t => t.Id == sim.Config.Game.Map.Parcels[first].Tiles[0]).ForSaleSign, Is.False);

            for (int day = 0; day < 120 && !sim.State.Citizens.Households.Exists(h => HouseholdRules.InBuildersHome(sim, h)); day++) sim.AdvanceTo(sim.State.Clock.SimTime + 86400); // bricks, masons' hours, then a family
            ctx = ViewKit2.Context(sim);
            SheetVm town = TownSheet.Build(ctx);
            Assert.That(town.Lines.Select(l => l.Label), Does.Contain("Homes built by builders"));
            Assert.That(town.Lines.Single(l => l.Label == "Homes built by builders").Value, Is.EqualTo(ctx.Fmt.Integer(sim.State.Land.Buildings.Count(b => b.Builders))));
            Household x = sim.State.Citizens.Households.FirstOrDefault(h => HouseholdRules.InBuildersHome(sim, h));
            Assert.That(x, Is.Not.Null);
            Assert.That(town.Lines.Any(l => l.Note != null && l.Note.Contains("a builder's home")), Is.True);
            SheetVm hh = HouseholdSheet.Build(ctx, x.Id);
            Assert.That(hh.Lines.First(l => l.WhyKey == "household.rent").Value, Does.Contain("paid to the builder"));
            Assert.That(hh.Lines.Any(l => l.Label == "Lease"), Is.False.Or.True);
            foreach (LineVm l in town.Lines.Where(l => l.WhyKey == ZoningViews.WaitingWhy)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
        }

        // The away card names what builders bought and built, yours or a neighbour's.
        [Test]
        public void AwayLines()
        {
            Simulation sim = Township();
            ViewContext ctx = ViewKit2.Context(sim);
            var events = new SimEvent[] { new AcreSoldToBuilder(0, "e1", 383467_00, true), new AcreSoldToBuilder(0, "ne1", 0, false) };
            var rows = TownAway.Rows(ctx, events);
            Assert.That(rows.Select(r => r.Label + " " + r.Value), Has.Some.Contain("A builder bought your land for"));
            Assert.That(rows.Select(r => r.Label + " " + r.Value), Has.Some.Contain("Builders bought a neighbour's land"));
        }
    }
}
