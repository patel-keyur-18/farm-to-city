using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town39Fixture { get { return Path.Combine(Dir, "schema39-town.ftc"); } }
        private static string Farm39Fixture { get { return Path.Combine(Dir, "schema39-farm.ftc"); } }

        /// <summary>
        /// Sprint 48 (US-321 to US-324): a general manager over a mill and a bakery with a report, a nurse studying and a graduate still on the card, your
        /// vegetable stall in a shop-house, another shop-house offered to let, the founder's bungalow and a sown field's seed cost (US-325). Written while schema 39 is current
        /// (<c>FTC_UPDATE_SAVES=1</c>).
        /// </summary>
        private static void WriteTown39Fixture()
        {
            Simulation sim = Uses.Town();
            long Now() { return sim.State.Clock.SimTime; }
            CreditKit.AddCash(sim, 1_00_00_000);
            ClinicState clinic = ClinicRules.State(sim);
            typeof(ClinicState).GetProperty("Status").GetSetMethod(true).Invoke(clinic, new object[] { ClinicStatus.Open });
            Business.Business mill = InvoiceTests.Found(sim, "flour_mill");
            Business.Business bakery = InvoiceTests.Found(sim, "bakery", mill.TileId);
            Ok(sim, new PostJob(Now(), HiringRules.HoldingPlace, false));
            Ok(sim, new HireGeneralManager(Now(), P(sim).ApplicantsFor(HiringRules.HoldingPlace).First().Id, OfferLevel.High));
            Ok(sim, new JoinHolding(Now(), mill.Id));
            Ok(sim, new JoinHolding(Now(), bakery.Id));

            Building shop = null, let = null;
            foreach (Tile tile in sim.State.Land.Tiles)
            {
                if (tile.Terrain != Terrain.Farm || !ShopHouseRules.RoadFront(sim, tile.Id) || sim.State.Farm.CropOn(tile.Id) != null || BusinessRules.On(sim, tile.Id) != null || HouseRules.HousesOn(sim, tile.Id) != 0) continue;
                sim.State.Land.Parcels[tile.ParcelId].Owned = true;
                sim.State.Land.Parcels[tile.ParcelId].Zone = (int)Zone.Residential;
                Building h = UpgradeTests.House(sim, tile.Id);
                h.Pucca = true;
                h.Layout = HouseLayout.ShopHouse;
                if (shop == null) shop = h;
                else { let = h; break; }
            }
            Ok(sim, new FoundBusiness(Now(), "veg_stall", 0, 100_000_00, false, null, -1, house: shop.Id));
            BusinessTests.Staff(sim, sim.State.Businesses.Businesses.Last());
            Ok(sim, new LetShop(Now(), let.Id));
            sim.State.Farm.Founder.HomeStep = 4;

            Household x = AddFamily(sim, 0, 45, 42, 17, 17);
            x.Savings = 1_000_000 * Coin;
            foreach (long id in x.Members.Skip(2)) sim.State.Citizens.Citizen(id).Education = SecondarySchoolRules.Level;
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Ok(sim, new SponsorStudent(Now(), sim.State.Citizens.ScholarOffers[0], ScholarSubject.Nurse));
            sim.AdvanceTo((Now() / 86_400 + 1) * 86_400 + 17 * Hour); // past the stall's evening round
            bool sown = false; // a field with what its seed cost, for its takings (US-325)
            foreach (Tile tile in sim.State.Land.Tiles)
                if (tile.Terrain == Terrain.Farm && sim.Execute(new Sow(Now(), tile.Id, "radish", SeedSource.Certified, "none")).Accepted) { sown = true; break; }
            Assert.That(sown, Is.True);
            sim.DrainEvents();
            File.WriteAllBytes(Town39Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        /// <summary>Sprint 48 (US-325): the milk round switched on with a morning's sales.</summary>
        private static void WriteFarm39Fixture()
        {
            Simulation sim = LivestockKit.WithShed();
            for (int i = 0; i < 4; i++) LivestockKit.Buy(sim);
            Ok(sim, new Buy(sim.State.Clock.SimTime, "straw", 500_000));
            Ok(sim, new Buy(sim.State.Clock.SimTime, "cattle_feed", 500_000));
            LivestockKit.ToMorning(sim);
            for (int i = 0; i < 40; i++) AddFamily(sim, 0, 30, 30).FoodMet = Fixed.One;
            Ok(sim, new SetMilkRound(sim.State.Clock.SimTime, true));
            LivestockKit.ToMorning(sim);
            sim.DrainEvents();
            File.WriteAllBytes(Farm39Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        // Sprint 48: everything the sprint added loads as it was, and the town carries on.
        [Test]
        public void Schema39_Town()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = Uses.Town().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town39Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(HoldingRules.Members(sim).Count, Is.EqualTo(2));
            Assert.That(HoldingRules.Of(sim).ReportPeriod, Is.GreaterThan(0));
            Assert.That(sim.State.Citizens.Scholars.Single().Subject, Is.EqualTo(ScholarSubject.Nurse));
            Assert.That(sim.State.Citizens.ScholarOffers, Has.Count.EqualTo(1));
            Assert.That(Of(sim, "veg_stall").House, Is.Not.Zero);
            Assert.That(sim.State.Land.Buildings.Count(b => b.Layout == HouseLayout.ShopHouse), Is.EqualTo(2));
            Assert.That(sim.State.Farm.Founder.HomeStep, Is.EqualTo(4));
            Assert.That(sim.State.Farm.Crops.Any(c => c.Spent > 0), Is.True, "what a field's seed cost");
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");

            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void Schema39_Farm()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = LivestockKit.WithShed().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Farm39Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(sim.State.Livestock.MilkRound, Is.True);
            Assert.That(sim.State.Livestock.RoundMl, Is.GreaterThan(0));
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");
            sim.AdvanceTo(sim.State.Clock.SimTime + Day);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
