using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>The kit the flats tests share (US-303, spec 037 §3.1–§3.4, ADR 0235).</summary>
    internal static class Flats
    {
        public static Simulation Township() { return UpgradeTests.Township(); }

        public static long T(Simulation sim) { return sim.State.Clock.SimTime; }

        public static Building Pucca(Simulation sim, int tile, HouseLayout layout, int owner = 0)
        {
            Building b = UpgradeTests.House(sim, tile, owner);
            b.Pucca = true;
            b.Layout = layout;
            return b;
        }

        public static Household In(Simulation sim, Building b, int flat, params int[] ages)
        {
            Household x = AddFamily(sim, b.Id, ages.Length == 0 ? new[] { 30, 28 } : ages);
            x.Flat = flat;
            x.Income = 1_000_000 * Coin;
            x.LeaseStart = LeaseRules.Season(sim);
            x.LeaseRent = x.Rent = LeaseRules.MarketRentFor(sim, x);
            return x;
        }

        /// <summary>The trader brings the works their materials at once: the build starts now.</summary>
        public static BuildProject Supply(Simulation sim, long houseId)
        {
            BuildProject p = UpgradeRules.Underway(sim, houseId);
            if (p.Working) return p;
            p.Bricks = ConstructionRules.Need(sim, p, 0);
            p.Cement = ConstructionRules.Need(sim, p, 1);
            p.Timber = ConstructionRules.Need(sim, p, 2);
            p.Steel = ConstructionRules.Need(sim, p, 3);
            ConstructionRules.Draw(sim);
            Assert.That(p.Working, Is.True, "materials in: the work starts");
            return p;
        }

        public static void Done(Simulation sim, BuildProject p)
        {
            sim.AdvanceTo(p.ReadyAt + 60);
            Assert.That(sim.State.Township.Projects, Does.Not.Contain(p), "the works are done");
        }

        /// <summary>Just after a close, so works of a day or two stay inside one season.</summary>
        public static void NewSeason(Simulation sim) { sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour); }

        public static long Whole(long amount) { return amount / Money.Coin * Money.Coin; }
    }

    public class FlatsTests
    {
        // AC-2: 2,750 on the ground floor and 8% more above, × place × prices, each household on its own lease.
        [Test]
        public void FloorRents()
        {
            Simulation sim = Flats.Township();
            int tile = UpgradeTests.WaterTile(sim);
            Building b = Flats.Pucca(sim, tile, HouseLayout.Flats);
            Fixed place = LeaseRules.Place(sim, tile);
            long index = MarketRules.Indexed(sim, 2_750 * Coin);
            Assert.That(FlatRules.Rent(sim, tile, 1), Is.EqualTo(Flats.Whole(Money.MulRate(index, place))));
            Assert.That(FlatRules.Rent(sim, tile, 3), Is.EqualTo(Flats.Whole(Money.MulRate(Money.MulRate(index, Fixed.Parse("1.08")), place))));
            Assert.That(FlatRules.Rent(sim, tile, 2), Is.EqualTo(FlatRules.Rent(sim, tile, 1)));
            Assert.That(FlatRules.Rent(sim, tile, 4), Is.EqualTo(FlatRules.Rent(sim, tile, 3)));

            Household ground = Flats.In(sim, b, 1), first = Flats.In(sim, b, 3);
            Assert.That(LeaseRules.MarketRentFor(sim, ground), Is.EqualTo(FlatRules.Rent(sim, tile, 1)));
            Assert.That(first.LeaseRent, Is.GreaterThan(ground.LeaseRent));
            first.LeaseStart -= sim.Config.Game.Population.LeaseSeasons; // only the first floor's lease is due
            long kept = ground.LeaseRent;
            LeaseRules.AtClose(sim, ground);
            LeaseRules.AtClose(sim, first);
            Assert.That(ground.LeaseRent, Is.EqualTo(kept));
            Assert.That(first.LeaseStart, Is.EqualTo(LeaseRules.Season(sim)), "renewed on its own");
        }

        // AC-3: an elder's or a baby's family takes a ground floor while one is free anywhere; nobody is turned away while a home is free.
        [Test]
        public void GroundFirst()
        {
            Simulation sim = Flats.Township();
            int tile = UpgradeTests.WaterTile(sim);
            Building flats = Flats.Pucca(sim, tile, HouseLayout.Flats);
            Flats.In(sim, flats, 1);
            Flats.In(sim, flats, 2);
            Building low = UpgradeTests.House(sim, tile);
            Assert.That(PopulationRules.FreeHouse(sim), Is.SameAs(flats));
            Assert.That(FlatRules.FreeFlat(sim, flats), Is.EqualTo(3));
            Assert.That(PopulationRules.FreeHouse(sim, ground: true), Is.SameAs(low), "the ground floor is elsewhere");
            Assert.That(FlatRules.NeedsGround(sim, AddFamily(sim, 0, 30, 61)), Is.True, "an elder");
            Assert.That(FlatRules.NeedsGround(sim, AddFamily(sim, 0, 30, 1)), Is.True, "a baby");
            Assert.That(FlatRules.NeedsGround(sim, AddFamily(sim, 0, 30, 8)), Is.False);
            sim.State.Citizens.Households.RemoveAll(x => x.HomeId == 0);

            Flats.Pucca(sim, tile, HouseLayout.Flats); // 1 + 2 + 4 homes free
            int free = 0;
            while (MigrationRules.ArriveNow(sim))
            {
                Household x = sim.State.Citizens.Households.Last();
                Assert.That(x.Flat, Is.InRange(0, 4));
                if (!FlatRules.Ground(sim.State.Land.FindBuilding(x.HomeId), x.Flat) && FlatRules.NeedsGround(sim, x))
                    Assert.That(PopulationRules.FreeHouse(sim, ground: true), Is.Null, "no ground floor was left");
                free++;
            }
            Assert.That(free, Is.EqualTo(7), "every free home was taken");
        }

        // AC-4 and ADR 0235: four flats are four households and four tax bills each inside the guard; the terrace adds Belonging; one family's
        // pucca house is one bill on the same 2,40,000.
        [Test]
        public void Counts()
        {
            Simulation sim = Flats.Township();
            int tile = UpgradeTests.WaterTile(sim);
            Fixed rate = Fixed.Parse("0.016");
            int before = 0;
            long billBefore = TaxRules.YourHouseBill(sim, rate, out before);
            int households = Progress.EraRules.Households(sim), residents = TreasuryRules.Residents(sim);
            Building b = Flats.Pucca(sim, tile, HouseLayout.Flats);
            var homes = new List<Household>();
            for (int flat = 1; flat <= 4; flat++) homes.Add(Flats.In(sim, b, flat));
            Assert.That(Progress.EraRules.Households(sim) - households, Is.EqualTo(4), "four of your households for the gates");
            Assert.That(TreasuryRules.Residents(sim) - residents, Is.EqualTo(8), "and their people in the town");
            Assert.That(FlatRules.FreeFlat(sim, b), Is.EqualTo(-1), "four homes, all taken");
            long bill = TaxRules.YourHouseBill(sim, rate, out int after) - billBefore;
            Assert.That(after - before, Is.EqualTo(4));
            long value = Money.MulRate(MarketRules.Indexed(sim, 60_000 * Coin), LandValueRules.Of(sim, tile)), each = Money.MulRate(value, rate) / 4;
            long expected = homes.Sum(x => System.Math.Min(each, Money.MulRate(x.LeaseRent, Fixed.Parse("0.15"))));
            Assert.That(bill, Is.EqualTo(expected));

            sim.State.Citizens.Households.RemoveAll(x => x.HomeId == b.Id);
            b.Layout = HouseLayout.OneFamily;
            Household one = Flats.In(sim, b, 0);
            long whole = Money.MulRate(Money.MulRate(MarketRules.Indexed(sim, 240_000 * Coin), LandValueRules.Of(sim, tile)), rate) / 4;
            Assert.That(TaxRules.HouseTax(sim, b, rate), Is.EqualTo(System.Math.Min(whole, Money.MulRate(one.LeaseRent, Fixed.Parse("0.15")))));

            HappinessRules.Update(sim, one);
            Fixed alone = one.Belonging, happy = one.Happiness;
            b.Pucca = false;
            HappinessRules.Update(sim, one);
            Assert.That(happy - one.Happiness, Is.EqualTo(Fixed.One), "a pucca house to itself: 1 point");
            b.Pucca = true;
            b.Layout = HouseLayout.Flats;
            one.Flat = 1;
            HappinessRules.Update(sim, one);
            Assert.That(one.Belonging - alone, Is.EqualTo(Fixed.One - alone < Fixed.Parse("0.05") ? Fixed.One - alone : Fixed.Parse("0.05")), "the terrace");
        }

        // AC-6 and ADR 0235: a divide is refused with two families; the one family takes ground 1 at the flat's rent; a join never raises it.
        [Test]
        public void DivideAndJoin()
        {
            Simulation sim = Flats.Township();
            Flats.NewSeason(sim);
            int tile = UpgradeTests.WaterTile(sim);
            Building b = Flats.Pucca(sim, tile, HouseLayout.OneFamily);
            Household x = Flats.In(sim, b, 0);
            long whole = x.LeaseRent, start = x.LeaseStart, cash = sim.State.Ledger.Cash;
            Ok(sim, new SetHouseLayout(Flats.T(sim), b.Id, HouseLayout.Flats));
            Assert.That(sim.State.Ledger.Cash, Is.LessThan(cash), "paid at the start");
            BuildProject p = Flats.Supply(sim, b.Id);
            Assert.That(p.Hours, Is.GreaterThanOrEqualTo(24));
            Assert.That(b.Layout, Is.EqualTo(HouseLayout.OneFamily), "not until the works are done");
            Flats.Done(sim, p);
            Assert.That((b.Layout, x.Flat), Is.EqualTo((HouseLayout.Flats, 1)));
            Assert.That(x.LeaseRent, Is.EqualTo(FlatRules.Rent(sim, tile, 1)).And.LessThan(whole), "never charged for rooms taken away");
            Assert.That(x.LeaseStart, Is.EqualTo(start), "the lease keeps its dates");
            Assert.That(x.Rent - x.RentCut, Is.LessThan(whole / 2), "nothing with relatives, a flat's rent for the rest of the season");
            long due = x.Rent - x.RentCut;
            HouseholdRules.SetBudget(sim, x); // someone of theirs is hired mid-season
            Assert.That(x.Rent - x.RentCut, Is.EqualTo(due), "the cut is not taken twice");

            Household y = Flats.In(sim, b, 3);
            Assert.That(sim.Execute(new SetHouseLayout(Flats.T(sim), b.Id, HouseLayout.OneFamily)).Reason, Is.EqualTo(RejectReason.HouseOccupied));
            sim.State.Citizens.Households.Remove(y);
            long flatRent = x.LeaseRent;
            Ok(sim, new SetHouseLayout(Flats.T(sim), b.Id, HouseLayout.OneFamily));
            Flats.Done(sim, Flats.Supply(sim, b.Id));
            Assert.That((b.Layout, x.Flat, x.LeaseRent), Is.EqualTo((HouseLayout.OneFamily, 0, flatRent)));
        }

        // AC-1: a town saved before flats loads with each pucca house one family's, its household and lease unchanged.
        [Test]
        public void Migration()
        {
            Simulation sim = Flats.Township();
            Building b = Flats.Pucca(sim, UpgradeTests.WaterTile(sim), HouseLayout.OneFamily);
            Household x = Flats.In(sim, b, 0);
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, config, TestSim.Wall0, schema: 29), config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Building loaded = r.State.Land.Buildings.Single(y => y.Id == b.Id);
            Household tenant = r.State.Citizens.Households.Single(y => y.Id == x.Id);
            Assert.That((loaded.Pucca, loaded.Layout), Is.EqualTo((true, HouseLayout.OneFamily)));
            Assert.That((tenant.HomeId, tenant.Flat, tenant.Away, tenant.LeaseRent, tenant.LeaseStart), Is.EqualTo((b.Id, 0, false, x.LeaseRent, x.LeaseStart)));
        }

        // A town with flats and a family away saves and loads the same.
        [Test]
        public void Saves()
        {
            Simulation sim = Flats.Township();
            Flats.NewSeason(sim);
            int tile = UpgradeTests.WaterTile(sim);
            Building b = UpgradeTests.House(sim, tile);
            Flats.In(sim, b, 0);
            Ok(sim, new UpgradeHouse(Flats.T(sim), b.Id));
            Flats.Supply(sim, b.Id);
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, config, TestSim.Wall0), config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }

    public class MoveOutTests
    {
        // AC-5: to an empty home of yours at the lower rent, Belonging lower that season, and back to ground 1 on the same lease.
        [Test]
        public void EmptyHome()
        {
            Simulation sim = Flats.Township();
            Flats.NewSeason(sim);
            int tile = UpgradeTests.WaterTile(sim);
            Building b = UpgradeTests.House(sim, tile), empty = UpgradeTests.House(sim, tile);
            Household x = Flats.In(sim, b, 0);
            x.LeaseRent = x.Rent = x.Rent + 1_000 * Coin; // dearer than the empty house: it pays the lower one while away
            long rent = x.LeaseRent;
            HappinessRules.Update(sim, x);
            Fixed settled = x.Belonging;
            Ok(sim, new UpgradeHouse(Flats.T(sim), b.Id));
            BuildProject p = Flats.Supply(sim, b.Id);
            Assert.That((x.HomeId, x.AwayHomeId), Is.EqualTo((b.Id, empty.Id)));
            Assert.That(FlatRules.FreeFlat(sim, empty), Is.EqualTo(-1), "nobody else takes it");
            Assert.That(FlatRules.FreeFlat(sim, b), Is.EqualTo(-1), "nor the house under works");
            HappinessRules.Update(sim, x);
            Assert.That(settled - x.Belonging, Is.EqualTo(Fixed.Parse("0.10")));
            Flats.Done(sim, p);
            Assert.That((x.Away, x.Flat, x.LeaseRent), Is.EqualTo((false, 1, rent)));
            long saved = Money.MulRate(rent - FlatRules.HomeRent(sim, empty, 0), Fixed.FromRatio(p.Hours * Hour, sim.Clock.SecondsPerSeason));
            Assert.That(x.RentCut, Is.EqualTo(saved).Within(Coin), "the lower rent while away");
        }

        // AC-5: with no empty home it lodges with relatives and the season's rent falls pro rata.
        [Test]
        public void Relatives()
        {
            Simulation sim = Flats.Township();
            Flats.NewSeason(sim);
            int tile = UpgradeTests.WaterTile(sim);
            foreach (Building other in sim.State.Land.Buildings.Where(y => HouseRules.IsHouse(sim, y)).ToList()) sim.State.Land.Buildings.Remove(other);
            Building b = UpgradeTests.House(sim, tile);
            Household x = Flats.In(sim, b, 0);
            long rent = x.Rent;
            Ok(sim, new UpgradeHouse(Flats.T(sim), b.Id));
            BuildProject p = Flats.Supply(sim, b.Id);
            Assert.That(x.AwayHomeId, Is.EqualTo(0));
            Assert.That(sim.PendingEvents.OfType<HouseholdMovedOut>().Single().ToBuildingId, Is.EqualTo(0));
            long hours = p.Hours;
            Flats.Done(sim, p);
            long lost = Money.MulRate(rent, Fixed.FromRatio(hours * Hour, sim.Clock.SecondsPerSeason));
            Assert.That(x.RentCut, Is.EqualTo(lost).Within(Coin));
            sim.DrainEvents();
            x.Savings = 1_000_000 * Coin;
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(sim.PendingEvents.OfType<RentPaid>().Single(e => e.HouseholdId == x.Id).Amount, Is.EqualTo(rent - lost).Within(Coin));
        }
    }

    public class BuildersTests
    {
        // AC-7: builders raise their homes to flats before they buy an acre: one for every 3 families waiting, at most 2 a close.
        [Test]
        public void UpFirst()
        {
            Simulation sim = Flats.Township();
            int tile = UpgradeTests.WaterTile(sim);
            Building a = UpgradeTests.House(sim, tile, 1), c = UpgradeTests.House(sim, tile, 1);
            sim.State.Township.TurnedAway = 0;
            UpgradeRules.Close(sim);
            Assert.That(sim.State.Township.Projects.Any(p => p.Upgrade), Is.False, "nobody waits: nothing to raise");

            sim.State.Township.TurnedAway = 5;
            UpgradeRules.Close(sim);
            Assert.That(sim.State.Township.Projects.Count(p => p.Upgrade && p.Owner == BuildProject.Builders && p.Layout == HouseLayout.Flats), Is.EqualTo(2));
            Assert.That(sim.State.Township.TurnedAway, Is.EqualTo(0), "the new flats count as homes at once");
            int parcels = sim.State.Township.BuilderParcels;
            ZoningRules.Close(sim);
            Assert.That(sim.State.Township.BuilderParcels, Is.EqualTo(parcels), "no acre needed");

            Simulation more = Flats.Township();
            int at = UpgradeTests.WaterTile(more);
            Building only = UpgradeTests.House(more, at, 1);
            more.State.Township.BuiltSeason = -1; // no acre bought yet this season
            int need = ZoningRules.Candidates(more).Min(i => ZoningRules.Need(more, i)); // builders buy a whole parcel: 2 families an acre
            more.State.Township.TurnedAway = need + 3;
            UpgradeRules.Close(more);
            Assert.That(more.State.Township.Projects.Count(p => p.Upgrade), Is.EqualTo(1));
            Assert.That(more.State.Township.TurnedAway, Is.EqualTo(need));
            int before = more.State.Township.BuilderParcels;
            ZoningRules.Close(more);
            Assert.That(more.State.Township.BuilderParcels, Is.EqualTo(before + 1), "still waiting: an acre in the plan");
        }
    }

    public class BuildTests
    {
        // AC-8: pucca new from the Township on your residential acre at 1.15 with water, in either layout; before it, or below, refused.
        [Test]
        public void PuccaNew()
        {
            Simulation village = TownshipTests.Start(cohort: true);
            Assert.That(UpgradeRules.CanBuildNew(village, 0), Is.EqualTo(UpgradeWhy.Closed));

            Simulation sim = Flats.Township();
            int tile = UpgradeTests.WaterTile(sim, "1.14");
            Uses.Zoned(sim, tile, Zone.Residential);
            Assert.That(UpgradeRules.CanBuildNew(sim, tile), Is.EqualTo(UpgradeWhy.LandValue));
            Assert.That(sim.Execute(new BuildFamilyHouse(Flats.T(sim), tile, null, pucca: true)).Reason, Is.EqualTo(RejectReason.NotOffered));
            sim.State.Township.LandValues[tile] = Fixed.Parse("1.20");
            long cash = sim.State.Ledger.Cash, quote = ConstructionRules.Quote(sim, UpgradeDef.New, BuildProject.Yours, 1).Total;
            Ok(sim, new BuildFamilyHouse(Flats.T(sim), tile, null, pucca: true));
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(quote), "the pucca house's own price");
            Assert.That(quote, Is.GreaterThan(ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1).Total * 2));
            BuildProject p = sim.State.Township.Projects.Single(x => x.Kind == UpgradeDef.New);
            p.Bricks = ConstructionRules.Need(sim, p, 0);
            p.Cement = ConstructionRules.Need(sim, p, 1);
            p.Timber = ConstructionRules.Need(sim, p, 2);
            ConstructionRules.Draw(sim);
            Assert.That(p.Hours, Is.GreaterThanOrEqualTo(72));
            Flats.Done(sim, p);
            Building b = sim.State.Land.Buildings.Last();
            Assert.That((b.TileId, b.Pucca, b.Layout), Is.EqualTo((tile, true, HouseLayout.Flats)));
            sim.State.Township.LandValues[tile] = Fixed.Parse("1.20"); // a close has read it again since
            Ok(sim, new BuildFamilyHouse(Flats.T(sim), tile, null, pucca: true, layout: HouseLayout.OneFamily));
            Assert.That(sim.State.Township.Projects.Single(x => x.Kind == UpgradeDef.New).Layout, Is.EqualTo(HouseLayout.OneFamily));
        }
    }
}
