using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;
using U = Sim.View.Tests.UpgradeViewTests;

namespace Sim.View.Tests
{
    /// <summary>US-345 (spec 047 §3.3, Preview 76): the acre's offer, the card, the works, the finished building, Build a home's choice, and every number's Why?.</summary>
    public class BigBuildingViewTests
    {
        /// <summary>A Town with its services, and an acre of yours for homes with these houses, each home let.</summary>
        private static Simulation Town(out int tile, params HouseLayout[] houses)
        {
            Simulation sim = U.Township();
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "town") sim.State.Era.Current = i;
            tile = U.WaterTile(sim, "1.20");
            foreach (Building old in sim.State.Land.Buildings.Where(b => HouseRules.IsHouse(sim, b)).ToList()) sim.State.Land.Buildings.Remove(old);
            sim.State.Citizens.Households.RemoveAll(x => sim.State.Land.FindBuilding(x.HomeId) == null);
            Parcel parcel = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            parcel.InPlan = true;
            parcel.Zone = (int)Zone.Residential;
            sim.State.Township.UtilitiesBuilt = 1 << UtilityDef.Tower | 1 << UtilityDef.Drains | 1 << UtilityDef.Grid;
            foreach (HouseLayout layout in houses) Let(sim, tile, layout);
            sim.DrainEvents();
            return sim;
        }

        private static Building Let(Simulation sim, int tile, HouseLayout layout)
        {
            var b = new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = tile, Cost = 24_000_000, Pucca = true, Layout = layout };
            sim.State.Land.Buildings.Add(b);
            for (int i = 0; i < FlatRules.Homes(b); i++)
            {
                Household x = Family(sim, b.Id);
                x.Flat = FlatRules.FlatNumber(b, i);
                x.LeaseStart = LeaseRules.Season(sim);
                x.LeaseRent = x.Rent = LeaseRules.MarketRentFor(sim, x);
            }
            return b;
        }

        private static Household Family(Simulation sim, long home)
        {
            CitizensState town = sim.State.Citizens;
            var x = new Household { Id = town.NextHouseholdId++, HomeId = home, Income = 100_000_000 };
            int family = NameRules.Family(sim, NameRules.OfCitizen | (ulong)town.NextCitizenId);
            foreach (int age in new[] { 32, 30 })
            {
                var c = new Citizen { Id = town.NextCitizenId, Name = NameRules.Draw(sim, NameRules.OfCitizen | (ulong)town.NextCitizenId++, false, family), BornSeason = CitizenRules.BornFor(sim, age), HouseholdId = x.Id, Health = Fixed.One };
                town.Citizens.Add(c);
                x.Members.Add(c.Id);
            }
            town.Households.Add(x);
            return x;
        }

        private static string Text(SheetVm vm) { return string.Join(" | ", vm.Lines.Select(l => l.Label + ": " + l.Value)); }

        // Preview 76, 1 to 4: the offer first on the page, the card's price and words, and the acre while it goes up.
        [Test]
        public void Offer_Card_Works()
        {
            Simulation sim = Town(out int tile, HouseLayout.Flats, HouseLayout.Flats);
            SheetVm vm = U.Acre(sim, tile);
            LineVm offer = vm.Lines[0];
            Assert.That(vm.Subtitle, Is.EqualTo("2 houses on this acre"));
            Assert.That(offer.Label, Is.EqualTo("One big building · 16 flats"));
            Assert.That(offer.Value, Does.StartWith("8 more flats · "));
            Assert.That(offer.Action.Enabled, Is.True, offer.Action.DisabledReason);
            ViewContext ctx = ViewKit2.Context(sim);
            BuildQuote q = BigBuildingRules.Quote(sim, tile, BuildProject.Yours);
            Assert.That(offer.Action.Detail, Is.EqualTo(ctx.Fmt.Integer(q.Total / Money.Coin)));
            U.AssertWhys(sim, vm);

            ConfirmCardVm card = ConfirmCards.For(ctx, offer.Action.Create(ctx.Now));
            Assert.That(card.Title, Is.EqualTo("Build 16 flats in place of these 8?"));
            Assert.That(card.Rows.Last().Label, Is.EqualTo("Your cash after"));
            Assert.That(card.GoLabel, Does.Contain(ctx.Fmt.Coins(q.Total)));
            Assert.That(card.Warning, Does.StartWith("The 8 families move out for ").And.Contain("You lose about").And.Contain("Ready in about"));
            Assert.That(card.Warning.Length, Is.LessThan(150), "short enough to leave the price rows in sight at 125%");
            long lost = BigBuildingSheet.RentLost(sim, tile, q.Hours), rents = sim.State.Citizens.Households.Where(x => BigBuildingRules.Standing(sim, tile).Any(b => b.Id == x.HomeId)).Sum(x => x.Rent);
            Assert.That(lost, Is.EqualTo(Money.MulRate(rents, Fixed.FromRatio(q.Hours * 3600, sim.Clock.SecondsPerSeason))).Within(800), "no empty home of yours: every rent for the hours away");

            Assert.That(sim.Execute(offer.Action.Create(ctx.Now)).Accepted, Is.True);
            BuildProject p = BigBuildingRules.Underway(sim, tile);
            if (!p.Working)
            {
                vm = U.Acre(sim, tile);
                Assert.That(Text(vm), Does.Contain("Waiting for").And.Contain("Still at home"));
                U.AssertWhys(sim, vm);
            }
            for (int i = 0; i < 400 && !p.Working; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            vm = U.Acre(sim, tile);
            Assert.That(vm.Subtitle, Is.EqualTo("One big building is going up"));
            Assert.That(Text(vm), Does.Contain("Being built · ready in").And.Contain("The 8 families").And.Contain("With relatives: 8 families"));
            Assert.That(vm.Actions, Is.Empty, "its materials are in: no Materials today");
            Assert.That(vm.Lines.Count, Is.LessThan(10), "families in lines, not one by one");
            U.AssertWhys(sim, vm);
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.Buildings.Count(b => b.TileId == tile && b.BigSite), Is.EqualTo(1));
            Assert.That(map.Buildings.Count(b => b.TileId == tile && b.Hidden), Is.EqualTo(1));

            sim.DrainEvents();
            sim.AdvanceTo(p.ReadyAt + 60);
            vm = U.Acre(sim, tile);
            Assert.That(vm.Subtitle, Is.EqualTo("One big building on this acre"));
            Assert.That(vm.Lines[0].Label, Does.StartWith("Big building ").And.EndWith("· 16 flats"));
            Assert.That(vm.Lines[0].Action, Is.Null, "it stays one");
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Ground floor 4").And.Contain("First floor 4").And.Contain("Second floor 1").And.Contain("Third floor 4"));
            Assert.That(vm.Lines.Count(l => l.Value != null && l.Value.StartsWith("Empty")), Is.EqualTo(8));
            Assert.That(vm.Actions, Is.Empty, "no room for another house");
            U.AssertWhys(sim, vm);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).Buildings.Single(b => b.TileId == tile).Big, Is.True);
            Assert.That(sim.State.Chronicle.Entries.Count(e => e.Kind == ChronicleKind.FirstBigBuilding), Is.EqualTo(1));
        }

        // The button, the card's rows and what is left add up to the coin at any prices and with odd hundredths in your cash (US-359: 22,32,739 on the button, 22,32,740 on the card).
        [Test]
        public void Card_AddsUpToTheCoin()
        {
            foreach (string index in new[] { "2.4808218", "1.0371", "3.465122" })
            {
                Simulation sim = Town(out int tile, HouseLayout.Flats, HouseLayout.Flats);
                typeof(Sim.Core.Market.MarketState).GetProperty("PriceIndex").GetSetMethod(true).Invoke(sim.State.Market, new object[] { Fixed.Parse(index) });
                Situations.SetCash(sim, 5_64_55_343_37L);
                LineVm offer = U.Acre(sim, tile).Lines[0];
                ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), offer.Action.Create(ViewKit2.Context(sim).Now));
                long Whole(string text) { return long.Parse(new string(text.Where(char.IsDigit).ToArray())); }
                long spent = card.Rows.Where(r => r.Value.StartsWith("− ")).Sum(r => Whole(r.Value));
                Assert.That(spent, Is.EqualTo(Whole(offer.Action.Detail)), index + ": the rows and the button");
                Assert.That(Whole(card.Rows[0].Value) - spent, Is.EqualTo(Whole(card.Rows.Last().Value)), index + ": what is left");
                Assert.That(card.GoLabel, Does.Contain(offer.Action.Detail), index);
            }
        }

        // Preview 76, 6: the new flats' rents, each with its floor's reason.
        [Test]
        public void EveryFloorSaysWhy()
        {
            Simulation sim = Town(out int tile, HouseLayout.BigBuilding);
            Building b = BigBuildingRules.Standing(sim, tile).Single();
            ViewContext ctx = ViewKit2.Context(sim);
            string Rows(int flat) { return string.Join(" | ", WhyView.Build(ctx, FlatViews.FlatWhy, b.Id * 100 + flat).Rows.Select(r => r.Label + ": " + r.Value)); }
            Assert.That(Rows(4), Does.Not.Contain("floor:").And.Not.Contain("stairs"));
            Assert.That(Rows(5), Does.Contain("First floor").And.Contain("8.0% more"));
            Assert.That(Rows(9), Does.Contain("as the ground floor"));
            Assert.That(Rows(16), Does.Contain("hot under the roof").And.Contain("5.0% less"));
            foreach (Household x in sim.State.Citizens.Households.Where(h => h.HomeId == b.Id)) U.AssertWhys(sim, HouseholdSheet.Build(ctx, x.Id));
            Assert.That(FlatViews.Where(ctx, sim.State.Citizens.Households.Single(h => h.HomeId == b.Id && h.Flat == 16)), Does.EndWith("third floor 4"));
        }

        // Preview 76, 7: with a shop the button is grey, its reason under it and what to do beside it.
        [Test]
        public void WithAShop()
        {
            Simulation sim = Town(out int tile, HouseLayout.ShopHouse);
            LineVm offer = U.Acre(sim, tile).Lines[0];
            Assert.That((offer.Action.Enabled, offer.Action.DisabledReason, offer.Value), Is.EqualTo((false, "A shop stands here.", "First turn the shop-house back into flats")));
        }

        // Preview 76, 8: Build a home's choice on an empty acre; one house: 12 more flats; a kutcha one: its page offers it too.
        [Test]
        public void EmptyAcre_AndOneHouse()
        {
            Simulation sim = Town(out int tile);
            SheetVm vm = FlatViews.Build(ViewKit2.Context(sim), tile);
            Assert.That(vm.Lines.Select(l => l.Label).Take(4), Is.EqualTo(new[] { "Family house", "Pucca, four flats", "One big building, 16 flats", "Pucca, one family" }));
            Assert.That(vm.Subtitle, Does.EndWith("or one big building"));
            U.AssertWhys(sim, vm);
            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm card = ConfirmCards.For(ctx, vm.Lines[2].Action.Create(ctx.Now));
            Assert.That(card.Title, Is.EqualTo("Build one big building of 16 flats?"));
            Assert.That(card.Warning, Does.StartWith("Ready in about"));
            Assert.That(sim.Execute(vm.Lines[2].Action.Create(ctx.Now)).Accepted, Is.True);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).HouseSites.Single(c => c.TileId == tile).Big, Is.True);
            U.AssertWhys(sim, U.Acre(sim, tile));

            sim = Town(out tile, HouseLayout.Flats);
            Assert.That(U.Acre(sim, tile).Lines[0].Value, Does.StartWith("12 more flats"));
            Assert.That(FlatViews.Build(ViewKit2.Context(sim), tile).Lines.Select(l => l.Label), Does.Not.Contain("One big building, 16 flats"), "beside a house it is offered on the acre's own page");
        }

        // Before the Town nothing changes: no offer, no choice.
        [Test]
        public void NotBeforeTheTown()
        {
            Simulation sim = U.Township();
            U.TheHouse(sim, "1.20", out Household _, out int tile);
            Assert.That(Text(U.Acre(sim, tile)), Does.Not.Contain("big building"));
        }

        // The growth line counts the homes it adds and knows the builders could.
        [Test]
        public void GrowthLineCounts()
        {
            Simulation sim = Town(out int tile, HouseLayout.Flats, HouseLayout.Flats);
            int before = GrowthLine.Read(sim).Homes;
            Assert.That(sim.Execute(new PutUpBigBuilding(sim.State.Clock.SimTime, tile)).Accepted, Is.True);
            Assert.That(GrowthLine.Read(sim).Homes - before, Is.EqualTo(8));
        }
    }
}
