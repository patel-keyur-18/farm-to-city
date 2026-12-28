using System.Linq;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-344 (spec 047 §3.1, ADRs 0341 and 0342): from the Town, families and materials follow the residents; the town fills up at about 2,500.</summary>
    public class GrowthTests
    {
        /// <summary>The day's reading set by hand: the rules go by it, whoever lives here.</summary>
        internal static void People(Simulation sim, int n) { sim.State.Township.GrowthPeople = n; }

        // AC-1.
        [TestCase(1, "1")]
        [TestCase(350, "1")]
        [TestCase(700, "2")]
        [TestCase(1050, "3")]
        [TestCase(1750, "5")]
        [TestCase(2500, "5")]
        public void Factor(int people, string expected)
        {
            Simulation sim = Uses.Town();
            People(sim, people);
            Assert.That(GrowthRules.Factor(sim), Is.EqualTo(Fixed.Parse(expected)));
        }

        // AC-1: 1 before the Town, whatever the residents; read once a day at 6:00.
        [Test]
        public void FromTheTown_OnceADay()
        {
            Simulation township = Uses.Township();
            People(township, 2000);
            Assert.That(GrowthRules.Factor(township), Is.EqualTo(Fixed.One));
            Assert.That(ConstructionRules.Limit(township, 1), Is.EqualTo(ConstructionRules.Def(township).DailyCement));

            Simulation town = Uses.City(800);
            Assert.That(GrowthRules.People(town), Is.Zero, "no morning yet");
            Assert.That(GrowthRules.Factor(town), Is.EqualTo(Fixed.One));
            long t = town.State.Clock.SimTime, six = (t / 86400 + (t % 86400 < 6 * Hour ? 0 : 1)) * 86400 + 6 * Hour;
            town.AdvanceTo(six);
            int read = GrowthRules.People(town);
            Assert.That(read, Is.InRange(TreasuryRules.Residents(town) - 10, TreasuryRules.Residents(town) + 10));
            Assert.That(read, Is.GreaterThan(800), "the old village is counted too, as at the Town's gate");
            for (int h = 1; h < 24; h++)
            {
                town.AdvanceTo(six + h * Hour);
                Assert.That(GrowthRules.People(town), Is.EqualTo(read), "never within a day");
            }
        }

        // AC-1 (ADR 0342): from 2,000 fewer families come, at 2,500 none; they come again if the town shrinks; nobody is sent away by it.
        [Test]
        public void FillsUp()
        {
            Simulation sim = Uses.Town();
            foreach (var (people, room) in new[] { (1999, "1"), (2000, "1"), (2250, "0.5"), (2400, "0.2"), (2500, "0"), (3000, "0") })
            {
                People(sim, people);
                Assert.That(GrowthRules.Room(sim), Is.EqualTo(Fixed.Parse(room)), people + " people");
                Assert.That(GrowthRules.Full(sim), Is.EqualTo(room == "0"));
            }
            People(sim, 2250);
            Assert.That(GrowthRules.Wait(sim, 18 * Hour), Is.EqualTo(18 * Hour * 2 / 5), "5 times as often, half as many still come");

            // Full: an empty home stays empty and nobody is counted as turned away; a little room, and they come.
            Simulation city = Uses.City(600);
            var house = new Land.Building { Id = city.State.Land.NextBuildingId++, Def = city.Config.Game.Population.House, TileId = city.State.Land.Buildings.Last().TileId, Owner = 1, Pucca = true, Layout = Land.HouseLayout.Flats };
            city.State.Land.Buildings.Add(house);
            int families = city.State.Citizens.Households.Count;
            for (int h = 0; h < 48; h++) { People(city, 2600); city.AdvanceTo(city.State.Clock.SimTime + 600); People(city, 2600); city.AdvanceTo(city.State.Clock.SimTime + 3000); }
            Assert.That(city.State.Citizens.Households.Count(x => x.HomeId == house.Id), Is.Zero, "nobody came from outside in two days");
            Assert.That(city.State.Citizens.Households.Count, Is.EqualTo(families), "and nobody was sent away");
            Assert.That(city.State.Township.TurnedAway, Is.Zero);
            People(city, 1000);
            for (int h = 0; h < 30 && city.State.Citizens.Households.All(x => x.HomeId != house.Id); h++) { People(city, 1000); city.AdvanceTo(city.State.Clock.SimTime + Hour); }
            Assert.That(city.State.Citizens.Households.Count(x => x.HomeId == house.Id), Is.EqualTo(1));
        }

        // A town that fills up with families still waiting (the sprint's review): they go elsewhere, and builders start nothing for them.
        [Test]
        public void Full_BuildersBuildForNobody()
        {
            Simulation city = Uses.City(2520);
            TownshipState s = city.State.Township;
            s.TurnedAway = 60;
            long day = 86400, six = (city.State.Clock.SimTime / day + 1) * day + 6 * Hour;
            city.AdvanceTo(six);
            Assert.That((GrowthRules.Full(city), s.TurnedAway), Is.EqualTo((true, 0)));
            int homes = city.State.Land.Buildings.Count(b => b.Builders), works = s.Projects.Count;
            city.AdvanceTo((city.Period + 1) * city.Clock.SecondsPerSeason + Hour);
            Assert.That((city.State.Land.Buildings.Count(b => b.Builders), s.Projects.Count), Is.EqualTo((homes, works)), "nothing raised, no plot taken at the close");
        }

        // AC-2: families and materials come G times as fast.
        [Test]
        public void FamiliesAndMaterials()
        {
            Simulation sim = Uses.Town();
            ConstructionDef d = ConstructionRules.Def(sim);
            People(sim, 1050); // three times
            Assert.That(Enumerable.Range(0, 4).Select(g => ConstructionRules.Limit(sim, g)), Is.EqualTo(new[] { d.DailyBricks * 3, d.DailyCement * 3, d.DailyTimber * 3, d.DailySteel * 3 }));
            Assert.That(ConstructionRules.Left(sim, 1), Is.EqualTo(d.DailyCement * 3 - (sim.State.Township.StockDay == ConstructionRules.TraderDay(sim) ? sim.State.Township.TakenCement : 0)));
            Assert.That(GrowthRules.Wait(sim, 18 * Hour), Is.EqualTo(6 * Hour));
            long big = 0, small = 0;
            for (int i = 0; i < 200; i++)
            {
                People(sim, 1050);
                big += MigrationRules.Wait(sim, i * Hour);
                People(sim, 350);
                small += MigrationRules.Wait(sim, i * Hour);
            }
            Assert.That((double)small / big, Is.EqualTo(3).Within(0.01), "the pull still counts, the same on both sides");
            Assert.That(GrowthRules.Scaled(sim, 16), Is.EqualTo(16));
            People(sim, 1750);
            Assert.That(GrowthRules.Scaled(sim, 16), Is.EqualTo(80), "families remembered, so that ten works can be reached");
            Assert.That(GrowthRules.Scaled(sim, ZoningRules.Def(sim).WorksPerClose), Is.EqualTo(10));
        }

        // AC-6: a close raises as many houses as the growth allows and the waiting families fill, 3 more homes each.
        [TestCase(350, 80, 2)]
        [TestCase(1050, 80, 6)]
        [TestCase(1050, 7, 3)]
        public void WorksAtAClose(int people, int waiting, int raised)
        {
            Simulation sim = Uses.Town();
            foreach (var tile in sim.State.Land.Tiles.Where(x => x.Terrain == Terrain.Farm && !sim.State.Land.Parcels[x.ParcelId].Owned).Take(8))
            {
                sim.State.Township.LandValues[tile.Id] = Fixed.Parse("1.60");
                sim.State.Land.Buildings.Add(new Land.Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = tile.Id, Owner = 1 });
                sim.State.Land.Parcels[tile.ParcelId].BuilderOwned = true;
            }
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Tower; // clean water near
            Assert.That(sim.State.Land.Buildings.Count(b => b.Builders && UpgradeRules.Check(sim, b).Offered), Is.EqualTo(8), "eight that can be raised");
            People(sim, people);
            sim.State.Township.TurnedAway = waiting;
            int before = sim.State.Township.Projects.Count;
            UpgradeRules.Close(sim);
            Assert.That(sim.State.Township.Projects.Count - before, Is.EqualTo(raised));
            Assert.That(sim.State.Township.TurnedAway, Is.EqualTo(System.Math.Max(0, waiting - raised * 3)));
        }

        // AC-15: from the Town an offer to a hand holds only its own home; before it, it holds up everyone, as it always did.
        [TestCase(true)]
        [TestCase(false)]
        public void OfferHoldsOne(bool town)
        {
            Simulation sim = town ? Uses.Town() : Uses.Township();
            CitizensState c = sim.State.Citizens;
            Hand hand = PeopleKit.HireHand(sim);
            int free = sim.State.Land.Tiles.First(x => x.Terrain == Terrain.Farm && !sim.State.Land.Parcels[x.ParcelId].Protected && HouseRules.HousesOn(sim, x.Id) == 0).Id;
            for (int i = 0; i < 2; i++)
                sim.State.Land.Buildings.Add(new Land.Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = free });
            for (int h = 0; h < 40 && c.OfferHandId == 0; h++) sim.AdvanceTo(sim.State.Clock.SimTime + Hour);
            Assert.That(c.OfferHandId, Is.EqualTo(hand.Id), "the hand alone is asked first");
            long home = c.OfferHouseId, asked = c.OfferAt;
            c.NextFamilyAt = 0;
            long next = 0;
            for (int h = 0; h < 6; h++) { sim.AdvanceTo(sim.State.Clock.SimTime + Hour); next = System.Math.Max(next, c.NextFamilyAt); }
            Assert.That(c.OfferHouseId, Is.EqualTo(home), "still his to take");
            Assert.That(sim.State.Clock.SimTime - asked, Is.LessThan(18 * Hour));
            Assert.That(next > 0, Is.EqualTo(town), "a family is on its way to the other home");
        }
    }
}
