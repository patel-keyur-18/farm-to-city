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
    /// <summary>US-345 (spec 047 §3.3 and §3.4, ADR 0349): one big building of 16 flats on an acre, yours and the builders'.</summary>
    public class BigBuildingTests
    {
        private static void Works(Simulation sim, params int[] utilities) { sim.State.Township.UtilitiesBuilt = utilities.Aggregate(0, (sum, u) => sum | 1 << u); }

        /// <summary>A Town with water, drains and power, 50 lakh of cash, and an acre of yours for homes at a land value of 1.20.</summary>
        internal static Simulation Town(out int tile)
        {
            Simulation sim = Uses.Town();
            Works(sim, UtilityDef.Tower, UtilityDef.Drains, UtilityDef.Grid);
            sim.State.Ledger.Post(Flats.T(sim), sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.OpeningEquity, -5_000_000 * Coin));
            string parcel = Uses.Own(sim, Uses.Clear(sim));
            tile = Uses.Zoned(sim, Uses.Tile(sim, parcel), Zone.Residential);
            sim.State.Township.LandValues[tile] = Fixed.Parse("1.20");
            Flats.NewSeason(sim);
            sim.State.Township.LandValues[tile] = Fixed.Parse("1.20");
            sim.DrainEvents();
            return sim;
        }

        private static Building House(Simulation sim, int tile, HouseLayout layout = HouseLayout.Flats, int owner = 0)
        {
            Building b = Flats.Pucca(sim, tile, layout, owner);
            LandSystem.SetOccupied(sim, tile, true);
            return b;
        }

        /// <summary>Another farm acre of yours.</summary>
        private static int Other(Simulation sim, int tile) { return sim.State.Land.Tiles.First(t => t.Id != tile && t.Terrain == Terrain.Farm && sim.State.Land.Parcels[t.ParcelId].Owned).Id; }

        private static CommandResult Put(Simulation sim, int tile, Financing loan = null) { return sim.Execute(new PutUpBigBuilding(Flats.T(sim), tile, loan)); }

        private static Building Finish(Simulation sim, int tile)
        {
            BuildProject p = BigBuildingRules.Underway(sim, tile);
            if (!p.Working)
            {
                p.Bricks = ConstructionRules.Need(sim, p, 0); p.Cement = ConstructionRules.Need(sim, p, 1); p.Timber = ConstructionRules.Need(sim, p, 2); p.Steel = ConstructionRules.Need(sim, p, 3);
                ConstructionRules.Draw(sim);
            }
            Flats.Done(sim, p);
            return BigBuildingRules.Standing(sim, tile).Single();
        }

        /// <summary>A Town with one big building fully let and a second going up in place of two houses, their three families away (the schema 43 fixture).</summary>
        internal static Simulation TwoOfThem()
        {
            Simulation sim = Town(out int tile);
            Assert.That(Put(sim, tile).Accepted, Is.True);
            Building up = Finish(sim, tile);
            for (int flat = 1; flat <= 16; flat++) Flats.In(sim, up, flat);
            string parcel = Uses.Own(sim, Uses.Clear(sim));
            int second = Uses.Zoned(sim, Uses.Tile(sim, parcel), Zone.Residential);
            sim.State.Township.LandValues[second] = Fixed.Parse("1.20");
            Building a = House(sim, second), c = House(sim, second);
            Flats.In(sim, a, 1); Flats.In(sim, a, 4); Flats.In(sim, c, 2);
            CommandResult r = Put(sim, second);
            Assert.That(r.Accepted, Is.True, r.Reason.ToString());
            Flats.Supply(sim, a.Id);
            return sim;
        }

        // AC-4: the three prices, a kutcha house gives nothing back, and what is paid.
        [TestCase(new[] { 1, 1 }, 498_400)]
        [TestCase(new[] { 1 }, 688_200)]
        [TestCase(new int[0], 878_000)]
        [TestCase(new[] { 0 }, 928_000)]
        [TestCase(new[] { 0, 1 }, 738_200)]
        public void Prices(int[] pucca, int coins)
        {
            Simulation sim = Town(out int tile);
            foreach (int p in pucca) { if (p == 1) House(sim, tile); else UpgradeTests.House(sim, tile); }
            BuildQuote q = BigBuildingRules.Quote(sim, tile, BuildProject.Yours);
            ConstructionDef d = ConstructionRules.Def(sim);
            long value = ConstructionRules.Value(d, 0, q.Bricks) + ConstructionRules.Value(d, 1, q.Cement) + ConstructionRules.Value(d, 2, q.Timber) + ConstructionRules.Value(d, 3, q.Steel) + d.MasonDay * q.MasonDays;
            Assert.That(value, Is.EqualTo(coins * Coin), "at the first year's prices");
            long pay = q.Gang ? Money.MulRate(MarketRules.Indexed(sim, d.MasonDay * q.MasonDays), d.GangPrice) : MarketRules.Indexed(sim, d.MasonDay * q.MasonDays);
            Assert.That(q.Total, Is.EqualTo(q.Materials + pay));
            long cash = sim.State.Ledger.Cash;
            Assert.That(Put(sim, tile).Accepted, Is.True);
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(q.Total), "in full at the start");
            BuildProject works = BigBuildingRules.Underway(sim, tile);
            Assert.That(ConstructionRules.Need(sim, works, 0), Is.EqualTo(q.Bricks), "the old houses' bricks are used again, not drawn");
            Assert.That(works.Hours, Is.EqualTo(q.Gang ? 144 : (96 + q.Masons.Count - 1) / q.Masons.Count));
        }

        // AC-4: 16 flats, four a floor, each floor at its own rent; the whole at 44,330 coins at place 1 and base prices.
        [Test]
        public void SixteenFlats()
        {
            Simulation sim = Town(out int tile);
            Assert.That(Put(sim, tile).Accepted, Is.True);
            Assert.That(HouseRules.HousesOn(sim, tile), Is.EqualTo(2), "it fills the acre while it goes up");
            Building b = Finish(sim, tile);
            Assert.That((b.Pucca, b.Layout, FlatRules.Homes(b)), Is.EqualTo((true, HouseLayout.BigBuilding, 16)));
            Assert.That(sim.PendingEvents.OfType<BigBuildingDone>().Count(), Is.EqualTo(1));
            long index = MarketRules.Indexed(sim, 2_750 * Coin);
            Fixed place = LeaseRules.Place(sim, tile);
            string[] share = { "1", "1.08", "1", "0.95" };
            for (int flat = 1; flat <= 16; flat++)
            {
                int floor = (flat - 1) / 4;
                Assert.That(FlatRules.Floor(b, flat), Is.EqualTo(floor));
                Assert.That(FlatRules.HomeRent(sim, b, flat), Is.EqualTo(Flats.Whole(Money.MulRate(Money.MulRate(index, Fixed.Parse(share[floor])), place))), "flat " + flat);
            }
            Assert.That(BigBuildingRules.YieldNow(sim, tile), Is.EqualTo(BigBuildingRules.Yield(sim, tile)));
            Assert.That(4 * (2_750 + 2_970 + 2_750 + 2_612.5), Is.EqualTo(44_330));

            // Every flat fills, one family each, and each tells itself from the building next in number.
            Building next = House(sim, Other(sim, tile));
            var flats = new HashSet<int>();
            for (int i = 0; i < 16; i++)
            {
                int flat = FlatRules.FreeFlat(sim, b);
                Assert.That(FlatRules.FreeFlat(sim, b, taken: FlatRules.AllTaken(sim)), Is.EqualTo(flat));
                Assert.That(flats.Add(flat), Is.True);
                Flats.In(sim, b, flat);
            }
            Assert.That(flats.OrderBy(x => x), Is.EqualTo(Enumerable.Range(1, 16)));
            Assert.That(FlatRules.FreeFlat(sim, b), Is.EqualTo(-1));
            Assert.That(FlatRules.Empty(next, FlatRules.AllTaken(sim)), Is.EqualTo(4), "flat 16 is not the next building's");
        }

        // §5: each refusal its own.
        [Test]
        public void Refused()
        {
            Simulation township = Uses.Township();
            Assert.That(Put(township, UpgradeTests.WaterTile(township)).Reason, Is.EqualTo(RejectReason.EraLocked));

            Simulation sim = Town(out int tile);
            RejectReason Why() { return Put(sim, tile).Reason; }
            Parcel parcel = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            parcel.Owned = false; Assert.That(Why(), Is.EqualTo(RejectReason.NotOwned)); parcel.Owned = true;
            parcel.SlowSaleEnds = 1; Assert.That(Why(), Is.EqualTo(RejectReason.Listed)); parcel.SlowSaleEnds = 0;
            parcel.Lease = (int)LeaseStatus.Active; Assert.That(Why(), Is.EqualTo(RejectReason.Leased)); parcel.Lease = 0;
            parcel.Zone = (int)Zone.Agricultural; Assert.That(Why(), Is.EqualTo(RejectReason.WrongUse)); parcel.Zone = (int)Zone.Residential;
            sim.State.Township.LandValues[tile] = Fixed.Parse("1.14"); Assert.That(Why(), Is.EqualTo(RejectReason.LandValueLow)); sim.State.Township.LandValues[tile] = Fixed.Parse("1.20");
            Works(sim, UtilityDef.Drains, UtilityDef.Grid); Assert.That(Why(), Is.EqualTo(RejectReason.NoTownWater));
            Works(sim, UtilityDef.Tower, UtilityDef.Grid); Assert.That(Why(), Is.EqualTo(RejectReason.NoDrains));
            Works(sim, UtilityDef.Tower, UtilityDef.Drains); Assert.That(Why(), Is.EqualTo(RejectReason.NoElectricity));
            Works(sim, UtilityDef.Tower, UtilityDef.Drains, UtilityDef.Grid);
            Building b = House(sim, tile);
            b.ForSale = true; Assert.That(Why(), Is.EqualTo(RejectReason.HouseForSale)); b.ForSale = false;
            Building kutcha = UpgradeTests.House(sim, tile);
            Assert.That(sim.Execute(new UpgradeHouse(Flats.T(sim), kutcha.Id)).Accepted, Is.True);
            Assert.That(Why(), Is.EqualTo(RejectReason.WorksUnderWay));
            UpgradeRules.Cancel(sim, kutcha.Id);
            long cash = sim.State.Ledger.Cash - 1_000 * Coin;
            sim.State.Ledger.Post(Flats.T(sim), sim.Period, "test", "test", new Posting(Account.Cash, -cash), new Posting(Account.OpeningEquity, cash));
            Assert.That(Why(), Is.EqualTo(RejectReason.InsufficientFunds));
            sim.State.Ledger.Post(Flats.T(sim), sim.Period, "test", "test", new Posting(Account.Cash, cash), new Posting(Account.OpeningEquity, -cash));

            Assert.That(Why(), Is.EqualTo(RejectReason.None));
            Assert.That(Why(), Is.EqualTo(RejectReason.WorksUnderWay), "one at a time");
            Assert.That(sim.Execute(new BuildFamilyHouse(Flats.T(sim), tile, null, true)).Reason, Is.EqualTo(RejectReason.NoRoom), "nothing beside it");
            Building big = Finish(sim, tile);
            Assert.That(Why(), Is.EqualTo(RejectReason.StoreysStay));
            Assert.That(sim.Execute(new SetHouseLayout(Flats.T(sim), big.Id, HouseLayout.OneFamily)).Reason, Is.EqualTo(RejectReason.StoreysStay));
            Assert.That(sim.Execute(new BuildFamilyHouse(Flats.T(sim), tile, null, true)).Reason, Is.EqualTo(RejectReason.NoRoom));
        }

        // Only its own command puts one up: the older ones can't be asked for its layout.
        [Test]
        public void OnlyByItsCommand()
        {
            Simulation sim = Town(out int tile);
            Assert.That(sim.Execute(new BuildFamilyHouse(Flats.T(sim), tile, null, true, HouseLayout.BigBuilding)).Accepted, Is.False);
            Building one = House(sim, tile, HouseLayout.OneFamily), kutcha = UpgradeTests.House(sim, tile);
            Assert.That(sim.Execute(new SetHouseLayout(Flats.T(sim), one.Id, HouseLayout.BigBuilding)).Accepted, Is.False);
            Assert.That(sim.Execute(new UpgradeHouse(Flats.T(sim), kutcha.Id, HouseLayout.BigBuilding)).Accepted, Is.False);
        }

        // AC-5: refused on an acre with a shop-house; offered once it is flats again.
        [Test]
        public void ShopHouse()
        {
            Simulation sim = Town(out int tile);
            House(sim, tile);
            Building shop = House(sim, tile, HouseLayout.ShopHouse);
            Assert.That(Put(sim, tile).Reason, Is.EqualTo(RejectReason.ShopStands));
            Assert.That(sim.Execute(new SetHouseLayout(Flats.T(sim), shop.Id, HouseLayout.Flats)).Accepted, Is.True);
            Flats.Done(sim, Flats.Supply(sim, shop.Id));
            sim.State.Township.LandValues[tile] = Fixed.Parse("1.20");
            Assert.That(BigBuildingRules.Check(sim, tile), Is.EqualTo(RejectReason.None));
        }

        // AC-15: out when the materials are in, to your empty homes first, else to relatives with the rent lost by the hour; residents all the while;
        // back on the old lease at no higher rent, elders and babies on the ground floor.
        [Test]
        public void MoveOutAndBack()
        {
            Simulation sim = Town(out int tile);
            foreach (Building other in sim.State.Land.Buildings.Where(y => HouseRules.IsHouse(sim, y)).ToList()) sim.State.Land.Buildings.Remove(other);
            Building a = House(sim, tile), c = House(sim, tile), spare = House(sim, Other(sim, tile));
            Flats.In(sim, spare, 1); // three of its flats are free
            var families = new List<Household>();
            foreach (Building b in new[] { a, c })
                for (int flat = 1; flat <= 4; flat++) families.Add(b == c && flat == 4 ? Flats.In(sim, b, flat, 64, 60) : Flats.In(sim, b, flat));
            Household elder = families.Last();
            var rents = families.ToDictionary(x => x.Id, x => (x.LeaseRent, x.LeaseStart));
            int residents = TreasuryRules.Residents(sim);

            Assert.That(Put(sim, tile).Accepted, Is.True);
            BuildProject p = BigBuildingRules.Underway(sim, tile);
            Assert.That((p.Working, families.Any(x => x.Away)), Is.EqualTo((false, false)), "nobody leaves while the bricks are awaited");
            Assert.That((FlatRules.FreeFlat(sim, a), FlatRules.FreeFlat(sim, c)), Is.EqualTo((-1, -1)));
            Assert.That((UpgradeRules.Underway(sim, a.Id), UpgradeRules.Underway(sim, c.Id)), Is.EqualTo((p, p)));
            Flats.Supply(sim, c.Id);
            Assert.That(families.Count(x => x.AwayHomeId == spare.Id), Is.EqualTo(3), "your empty flats");
            Assert.That(families.Count(x => x.AwayHomeId == 0), Is.EqualTo(5), "relatives");
            Assert.That(TreasuryRules.Residents(sim), Is.EqualTo(residents));
            Household guest = families.First(x => x.AwayHomeId == 0);
            long hours = p.Hours, guestRent = guest.Rent;
            long books = a.Cost + c.Cost;
            Building big = Finish(sim, tile);

            Assert.That(guest.RentCut, Is.EqualTo(Money.MulRate(guestRent, Fixed.FromRatio(hours * Hour, sim.Clock.SecondsPerSeason))).Within(Coin), "the hours away");
            Assert.That(families.All(x => x.HomeId == big.Id && !x.Away), Is.True);
            Assert.That(families.Select(x => x.Flat).OrderBy(x => x), Is.EqualTo(Enumerable.Range(1, 8)), "the lowest flats");
            Assert.That(elder.Flat, Is.EqualTo(1), "an elder to the ground floor first");
            foreach (Household x in families) Assert.That((x.LeaseRent, x.LeaseStart), Is.EqualTo(rents[x.Id]), "the old lease");
            Assert.That(big.Cost, Is.EqualTo(books));
            Assert.That(sim.PendingEvents.OfType<HouseholdMovedBack>().Count(), Is.EqualTo(8));
            Assert.That(sim.PendingEvents.OfType<BigBuildingDone>().Single().TileId, Is.EqualTo(tile));
            Assert.That(FlatRules.FreeFlat(sim, big), Is.EqualTo(9), "eight more to let");
        }

        // A family that had a house to itself pays its flat's rent, never the whole house's (ADR 0235); a home loan may pay part of the price.
        [Test]
        public void WholeHouse_AndALoan()
        {
            Simulation sim = Town(out int tile);
            Building one = House(sim, tile, HouseLayout.OneFamily);
            Household x = Flats.In(sim, one, 0);
            long whole = x.LeaseRent, cash = sim.State.Ledger.Cash, price = BigBuildingRules.Quote(sim, tile, BuildProject.Yours).Total;
            string bank = sim.Config.Game.Credit.Lenders.First(l => l.Id.Contains("bank")).Id;
            Assert.That(Put(sim, tile, new Financing(bank, price + 1, 4)).Reason, Is.EqualTo(RejectReason.InvalidAmount));
            CommandResult r = Put(sim, tile, new Financing(bank, 100_000 * Coin, 4));
            Assert.That(r.Accepted, Is.True, r.Reason.ToString());
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(price - 100_000 * Coin));
            Building big = Finish(sim, tile);
            Assert.That(x.LeaseRent, Is.EqualTo(FlatRules.HomeRent(sim, big, 1)).And.LessThan(whole));
        }

        // The books: the old houses' wear goes with them and the accounts still agree with the buildings.
        [Test]
        public void BookValue()
        {
            Simulation sim = Town(out int tile);
            Building a = House(sim, tile), c = House(sim, tile);
            long Kept() { return sim.State.Land.Buildings.Sum(b => b.BookValue) - sim.State.Ledger.Balance(Account.Buildings) - sim.State.Ledger.Balance(Account.AccumulatedDepreciation); }
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            sim.State.Township.LandValues[tile] = Fixed.Parse("1.20");
            Assert.That(a.Depreciated, Is.GreaterThan(0));
            long off = Kept(), books = a.BookValue + c.BookValue, price = BigBuildingRules.Quote(sim, tile, BuildProject.Yours).Total;
            Assert.That(Put(sim, tile).Accepted, Is.True);
            Building big = Finish(sim, tile);
            Assert.That((big.BookValue, big.Depreciated, big.SeasonsDepreciated), Is.EqualTo((books + price, 0L, 0)));
            Assert.That(Kept(), Is.EqualTo(off), "the ledger agrees as before");
        }

        // Spec 047 §9: a slow, safe investment: 4 to 5% a season wherever it is put up, better than a new acre with two houses and than the savings deposit, and never quick money.
        [TestCase(2)]
        [TestCase(1)]
        [TestCase(0)]
        public void AsAnInvestment(int houses)
        {
            Simulation sim = Town(out int tile);
            for (int i = 0; i < houses; i++) House(sim, tile);
            double place = (double)LeaseRules.Place(sim, tile).MulRatio(1_000_000, 1).RoundToLong() / 1_000_000; // the spec's table is at place 1
            double more = (BigBuildingRules.Yield(sim, tile) - BigBuildingRules.YieldNow(sim, tile)) / place, price = MarketRules.Indexed(sim, (houses == 2 ? 498_400 : houses == 1 ? 688_200 : 878_000) * Coin);
            Assert.That(more / price, Is.InRange(0.042, 0.051));
            double flats = 2 * 2 * (FlatRules.Rent(sim, tile, 1) + FlatRules.Rent(sim, tile, 3)) / place, acre = MarketRules.Indexed(sim, (120_000 + 2 * 239_800) * Coin);
            Assert.That(more / price, Is.GreaterThan(flats / acre));
        }

        // AC-14: sixteen bills of 60,000, a flood on the ground floor's four flats only.
        [Test]
        public void TaxFireFlood()
        {
            Simulation sim = Town(out int tile);
            Assert.That(Put(sim, tile).Accepted, Is.True);
            Building b = Finish(sim, tile);
            Fixed rate = Fixed.Parse("0.016");
            TaxRules.YourHouseBill(sim, rate, out int bills);
            long each = Money.MulRate(Money.MulRate(MarketRules.Indexed(sim, 60_000 * Coin), LandValueRules.Of(sim, tile)), rate) / 4;
            var homes = Enumerable.Range(1, 16).Select(flat => Flats.In(sim, b, flat)).ToList();
            Assert.That(TaxRules.HouseTax(sim, b, rate), Is.EqualTo(homes.Sum(x => System.Math.Min(each, Money.MulRate(x.LeaseRent, Fixed.Parse("0.15"))))));
            sim.State.Land.Buildings.Remove(b);
            TaxRules.YourHouseBill(sim, rate, out int without);
            Assert.That(bills - without, Is.EqualTo(16));
            sim.State.Land.Buildings.Add(b);

            int plain = sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm && FloodRules.OnPlain(sim, t.Id)).Id;
            FloodRules.AtRisk(sim, out int before, out _, out _);
            b.TileId = plain;
            FloodRules.AtRisk(sim, out int after, out _, out _);
            b.TileId = tile;
            FloodRules.AtRisk(sim, out int here, out _, out _);
            Assert.That(after - (here - before) - before + (FloodRules.OnPlain(sim, tile) ? 4 : 0), Is.EqualTo(4), "the ground floor only");

            Household[] families = homes.ToArray();
            PendingEvent fire = EventEngineTests.Force(sim, "fire", b.Id);
            Assert.That(fire.Target, Is.EqualTo(b.Id));
            Assert.That(EventRules.State(sim).Waiting.Count(e => e.Target == b.Id), Is.EqualTo(1), "one fire for the building, not one a flat");
            sim.AdvanceTo(Flats.T(sim) + Day);
            Assert.That(sim.State.Land.Buildings, Does.Contain(b));
            Assert.That(families.All(x => x.HomeId == b.Id), Is.True, "the families stay");
        }

        // AC-14: the acre is taken while the work goes on: the build ends, the families leave with the land, and nothing is left behind.
        [Test]
        public void Seized()
        {
            Simulation sim = Town(out int tile);
            Building a = House(sim, tile), c = House(sim, tile);
            Household x = Flats.In(sim, a, 1), y = Flats.In(sim, c, 3);
            Assert.That(Put(sim, tile).Accepted, Is.True);
            Flats.Supply(sim, a.Id);
            HouseRules.Seize(sim, sim.State.Land.Tiles[tile].ParcelId, sim.Period);
            Assert.That(BigBuildingRules.Underway(sim, tile), Is.Null);
            Assert.That(BigBuildingRules.Standing(sim, tile), Is.Empty);
            Assert.That(sim.State.Citizens.Households, Does.Not.Contain(x).And.Not.Contain(y));
            sim.AdvanceTo(Flats.T(sim) + 8 * Day);
            Assert.That(sim.State.Land.Buildings.Any(b => b.Layout == HouseLayout.BigBuilding), Is.False);
        }

        // AC-6: the builders raise their kutcha homes first, then put up one big building for every 8 families still waiting, within the works of a close.
        [TestCase(350, 80, 2, 0)]
        [TestCase(1050, 80, 2, 3)]
        [TestCase(1050, 7, 2, 1)]
        [TestCase(1050, 6, 2, 0)]
        public void BuildersOrder(int people, int waiting, int raised, int big)
        {
            Simulation sim = Town(out int _);
            var acres = sim.State.Land.Tiles.Where(t => t.Terrain == Terrain.Farm && !sim.State.Land.Parcels[t.ParcelId].Owned && !LandUseRules.TouchesIndustry(sim, t.Id)).Take(4).ToList();
            foreach (Tile t in acres)
            {
                sim.State.Township.LandValues[t.Id] = Fixed.Parse("1.60");
                sim.State.Land.Parcels[t.ParcelId].BuilderOwned = true;
            }
            for (int i = 0; i < 2; i++) UpgradeTests.House(sim, acres[0].Id, 1);
            foreach (Tile t in acres.Skip(1)) for (int i = 0; i < 2; i++) House(sim, t.Id, HouseLayout.Flats, 1).Cost = 0;
            Assert.That(BigBuildingRules.BuildersCould(sim), Is.True);
            GrowthTests.People(sim, people);
            sim.State.Township.TurnedAway = waiting;
            UpgradeRules.Close(sim);
            var made = sim.State.Township.Projects.Where(p => p.Owner == BuildProject.Builders).ToList();
            Assert.That((made.Count(p => p.Kind == UpgradeDef.Kind), made.Count(p => p.Kind == UpgradeDef.Big)), Is.EqualTo((raised, big)));
            Assert.That(sim.State.Township.TurnedAway, Is.EqualTo(System.Math.Max(0, waiting - 3 * raised - 8 * big)));
            if (big == 0) return;
            Works(sim, UtilityDef.Tower, UtilityDef.Drains, UtilityDef.Grid);
            int tile = made.First(p => p.Kind == UpgradeDef.Big).Tile;
            Building b = Finish(sim, tile);
            Assert.That((b.Builders, b.Layout, b.Cost), Is.EqualTo((true, HouseLayout.BigBuilding, 0L)));
        }

        // AC-10's sister: a town with one going up and one standing saves and loads the same, and its command replays.
        [Test]
        public void Saves()
        {
            Simulation sim = Town(out int tile);
            House(sim, tile);
            Flats.In(sim, House(sim, tile), 2);
            Assert.That(Put(sim, tile).Accepted, Is.True);
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, config, TestSim.Wall0), config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            BuildProject p = r.State.Township.Projects.Single(x => x.Kind == UpgradeDef.Big);
            Assert.That((p.Cleared, p.Reused, p.Upgrade), Is.EqualTo((2, 2, true)));
            Finish(sim, tile);
            r = SaveCodec.Read(SaveCodec.Write(sim.State, config, TestSim.Wall0), config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
