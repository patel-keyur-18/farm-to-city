using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-290 (spec 034 §3.3, ADR 0210): the founder's home becomes a khaprail, a pucca house and a haveli, one step at a time.</summary>
    public class HomeTests
    {
        private const long Hour = 3600;

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static HomeStepDef StepDef(Simulation sim, int i) { return sim.Config.Game.Home.Steps[i]; }

        // AC-10: in the Hamlet the khaprail is paid upfront (45,000); the store holds 2,000 until its 24 h pass, then 2,500, and rest 0.85;
        // one step at a time; the pucca is refused before the Village.
        [Test]
        public void Ladder()
        {
            Simulation sim = Start();
            CreditKit.AddCash(sim, 3_00_000);
            Assert.That(HomeRules.Check(sim, out _), Is.EqualTo(HomeWhy.NotOpenYet), "the Homestead: the khaprail opens with the Hamlet");
            Assert.That(sim.Execute(new UpgradeHome(Now(sim))).Reason, Is.EqualTo(RejectReason.EraLocked));
            EquipmentTests.Era(sim, "hamlet");
            long store = Store.CapacityGrams(sim), cash = sim.State.Ledger.Cash;
            Assert.That(FounderRules.RestRecovery(sim), Is.EqualTo(Fixed.Parse("0.80")));
            Ok(sim, new UpgradeHome(Now(sim)));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - MarketRules.Indexed(sim, 45_000 * Coin)), "paid upfront");
            Assert.That(sim.PendingEvents.OfType<HomeUpgradeStarted>().Single().Step, Is.EqualTo(1));
            Assert.That(sim.Execute(new UpgradeHome(Now(sim))).Reason, Is.EqualTo(RejectReason.HomeBuilding), "one step at a time");
            long ready = sim.State.Farm.Founder.HomeBuildReadyAt;
            Assert.That(ready, Is.EqualTo(Now(sim) + 24 * Hour));
            sim.AdvanceTo(ready - 60);
            Assert.That((HomeRules.StepIndex(sim), Store.CapacityGrams(sim)), Is.EqualTo((0, store)), "you live in the hut until it is ready");
            Assert.That(FounderRules.RestRecovery(sim), Is.EqualTo(Fixed.Parse("0.80")));
            sim.AdvanceTo(ready + 60);
            Assert.That(HomeRules.StepIndex(sim), Is.EqualTo(1));
            Assert.That(Store.CapacityGrams(sim), Is.EqualTo(store + 500_000), "2,000 kg to 2,500");
            Assert.That(FounderRules.RestRecovery(sim), Is.EqualTo(Fixed.Parse("0.85")));
            Assert.That(sim.PendingEvents.OfType<HomeUpgraded>().Single().Step, Is.EqualTo(1));
            Assert.That(HomeRules.Check(sim, out _), Is.EqualTo(HomeWhy.NotOpenYet), "the pucca waits for the Village");
            Assert.That(sim.Execute(new UpgradeHome(Now(sim))).Reason, Is.EqualTo(RejectReason.EraLocked));
            EquipmentTests.Era(sim, "village");
            Burn(sim, MarketRules.Indexed(sim, 1_40_000 * Coin) - 1);
            Assert.That(sim.Execute(new UpgradeHome(Now(sim))).Reason, Is.EqualTo(RejectReason.InsufficientFunds), "a coin short");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        private static void Burn(Simulation sim, long keep)
        {
            long burn = sim.State.Ledger.Cash - keep;
            sim.State.Ledger.Post(Now(sim), sim.Period, "test.burn", null, new Posting(Account.SeedsAndPlanting, burn), new Posting(Account.Cash, -burn));
        }

        // AC-11: bricks in your kiln's yard go into the pucca at what they cost the kiln, and the price falls by their trader price.
        [Test]
        public void PuccaBricks()
        {
            Simulation sim = KilnTests.Township();
            Business.Business kiln = KilnTests.Kiln(sim);
            kiln.Yard = 5_000;
            kiln.YardCost = 5_000 * 3 * Coin;
            sim.State.Farm.Founder.HomeStep = 1;
            ConstructionDef c = ConstructionRules.Def(sim);
            HomeQuote q = HomeRules.Quote(sim, StepDef(sim, 2));
            Assert.That(q.KilnBricks, Is.EqualTo(5_000), "all the yard has (the pucca takes 8,000)");
            Assert.That(q.KilnCost, Is.EqualTo(KilnRules.CostOf(sim, 5_000)));
            Assert.That(q.TraderPrice, Is.EqualTo(MarketRules.Indexed(sim, 5_000 * c.BrickPrice)));
            Assert.That(q.Cost, Is.EqualTo(MarketRules.Indexed(sim, 1_40_000 * Coin) - q.TraderPrice + q.KilnCost));
            Assert.That(q.Cost, Is.LessThan(MarketRules.Indexed(sim, 1_40_000 * Coin)), "cheaper than the builder's bricks");
            long cash = sim.State.Ledger.Cash, kilnCash = kiln.Ledger.Cash, kilnCost = q.KilnCost;
            Ok(sim, new UpgradeHome(Now(sim)));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - q.Cost));
            Assert.That(kiln.Yard, Is.EqualTo(0));
            Assert.That(kiln.Ledger.Cash - kilnCash, Is.EqualTo(kilnCost), "your kiln is paid what the bricks cost it");
            sim.AdvanceTo(sim.State.Farm.Founder.HomeBuildReadyAt + 60);
            Assert.That(HomeRules.StepIndex(sim), Is.EqualTo(2));
            Assert.That(sim.State.Farm.Beds.Count, Is.EqualTo(2), "the yard keeps its two beds (ADR 0292)");
            Assert.That(kiln.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-12: in the Township the haveli is a construction project: paid at the start, it waits for its materials and builds in 96 h.
        [Test]
        public void Haveli()
        {
            Simulation sim = KilnTests.Township();
            CreditKit.AddCash(sim, 10_00_000);
            sim.State.Farm.Founder.HomeStep = 2;
            HomeStepDef haveli = StepDef(sim, 3);
            Assert.That(HomeRules.Check(sim, out HomeQuote q), Is.EqualTo(HomeWhy.Offered));
            Assert.That(q.Build, Is.Not.Null);
            Assert.That(ConstructionRules.Def(sim).Kind(haveli.Project).Hours, Is.EqualTo(96), "96 h for one mason");
            Assert.That(q.Hours, Is.EqualTo(q.Build.Hours), "the build's own hours: shared by your masons, or a hired gang's 1.5×");
            long cash = sim.State.Ledger.Cash, start = Now(sim);
            Ok(sim, new UpgradeHome(start));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - q.Cost), "paid at the start, like any build of yours");
            BuildProject p = HomeRules.Project(sim);
            Assert.That(p, Is.Not.Null);
            Assert.That((p.Kind, p.Owner, p.House), Is.EqualTo(("founder_haveli", BuildProject.Yours, 0L)));
            Assert.That(HomeRules.Building(sim), Is.True);
            Assert.That(sim.Execute(new UpgradeHome(Now(sim))).Reason, Is.EqualTo(RejectReason.HomeBuilding));
            sim.AdvanceTo(start + 96 * Hour + 60);
            Assert.That(HomeRules.StepIndex(sim), Is.EqualTo(2), "16,000 bricks are more than the trader's day: it waits for them");
            long working = -1, ready = -1;
            bool gang = p.Gang;
            for (int h = 0; h < 40 * 24 && HomeRules.StepIndex(sim) < 3; h++)
            {
                sim.AdvanceTo(Now(sim) + Hour);
                BuildProject now = HomeRules.Project(sim);
                if (now != null && now.Working && working < 0) { working = now.StartedAt; ready = now.ReadyAt; }
            }
            Assert.That(HomeRules.StepIndex(sim), Is.EqualTo(3), "built");
            // Its hours count once the materials are in: 96 h for your masons, 144 h (1.5×) for a hired gang (the sprint's review).
            Assert.That(working, Is.GreaterThan(start), "it waited for its materials");
            Assert.That(ready - working, Is.EqualTo((gang ? 144 : 96) * Hour));
            Assert.That(q.Hours, Is.EqualTo(gang ? 144 : 96));
            Assert.That(HomeRules.Building(sim), Is.False);
            Assert.That(HomeRules.Check(sim, out _), Is.EqualTo(HomeWhy.NotOpenYet), "the bungalow waits for the Town");
            Assert.That(sim.Execute(new UpgradeHome(Now(sim))).Reason, Is.EqualTo(RejectReason.EraLocked));
            Assert.That(HomeRules.Livability(sim), Is.EqualTo(haveli.Livability));
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // ADR 0292: a town saved while its home had four beds loads with the first two, even with something growing in the third.
        [Test]
        public void FourBedTownLoadsWithTwo()
        {
            Simulation sim = Start();
            EquipmentTests.Era(sim, "village");
            sim.State.Farm.Founder.HomeStep = 2;
            foreach (long id in new long[] { 3, 4 })
                sim.State.Farm.Beds.Add(new GardenBed { Id = id, RemainingGrams = sim.Config.Game.Farm.Farm.GardenSeasonOutputGrams });
            Ok(sim, new SowGarden(Now(sim), 3, sim.Config.Game.Farm.GardenCrops[0].Id));
            Simulation loaded = Simulation.FromState(sim.Config, sim.State.Clone());
            Assert.That(loaded.State.Farm.Beds.Select(b => b.Id).ToArray(), Is.EqualTo(new long[] { 1, 2 }));
            loaded.AdvanceTo(Now(loaded) + 48 * Hour); // the dropped bed's growing is cancelled with it
            Assert.That(loaded.State.Farm.Beds.Count, Is.EqualTo(2));
        }

        // Spec 037 §3.7: a balance bot builds the bungalow only with 10,00,000 left over, not the 1,50,000 it keeps for the other steps.
        [Test]
        public void BotsKeepTenLakhBeforeTheBungalow()
        {
            Simulation sim = Uses.Town();
            sim.State.Farm.Founder.HomeStep = 3;
            sim.AdvanceTo((Now(sim) / 86_400 + 1) * 86_400 + 10 * Hour);
            long price = HomeRules.Quote(sim, StepDef(sim, 4)).Cost;
            Burn(sim, price + 5_00_000 * Coin);
            Tools.Balancer.FounderHome.Upgrade(sim, Now(sim));
            Assert.That(HomeRules.Building(sim), Is.False, "5,00,000 spare is not enough");
            CreditKit.AddCash(sim, 5_00_000);
            Tools.Balancer.FounderHome.Upgrade(sim, Now(sim));
            Assert.That(HomeRules.Building(sim), Is.True);
        }

        // Spec 037 AC-16 (US-323, ADR 0291): after the haveli, from the Town. Materials come straight from the district when you pay (the town
        // trader's day is untouched), steel is its own material, and the finished home is store 5,000, rest 1.00, room 16, Livability +8.
        [Test]
        public void Bungalow()
        {
            Simulation sim = Uses.Town();
            CreditKit.AddCash(sim, 50_00_000);
            sim.State.Farm.Founder.HomeStep = 3;
            EquipmentTests.Era(sim, "township");
            Assert.That(HomeRules.Check(sim, out _), Is.EqualTo(HomeWhy.NotOpenYet), "before the Town");
            Assert.That(sim.Execute(new UpgradeHome(Now(sim))).Reason, Is.EqualTo(RejectReason.EraLocked));
            EquipmentTests.Era(sim, "town");
            Assert.That(HomeRules.Check(sim, out HomeQuote q), Is.EqualTo(HomeWhy.Offered));
            Assert.That((q.Build.Bricks, q.Build.Cement, q.Build.Timber, q.Build.Steel), Is.EqualTo((14_000L, 600L, 20L, 2_000_000L)));
            Assert.That(q.Build.Fittings, Is.EqualTo(MarketRules.Indexed(sim, 2_55_000 * Coin)));
            Assert.That(q.Cost, Is.EqualTo(q.Build.Materials + q.Build.MasonPay + q.Build.Fittings));
            long cement = ConstructionRules.Left(sim, 1), cash = sim.State.Ledger.Cash;
            Ok(sim, new UpgradeHome(Now(sim)));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - q.Cost));
            BuildProject p = HomeRules.Project(sim);
            Assert.That(p.Working, Is.True, "all of it arrives at once: no waiting on the trader");
            Assert.That(ConstructionRules.Left(sim, 1), Is.EqualTo(cement), "the town's cement is left for the town");
            sim.AdvanceTo(p.ReadyAt + 60);
            Assert.That(HomeRules.StepIndex(sim), Is.EqualTo(4));
            Building hut = HomeRules.Hut(sim);
            HomeStepDef now = HomeRules.Step(sim);
            Assert.That((now.StoreCapacityKg, now.RestRecovery, now.FamilyRoom, now.Livability, now.UsefulLifeSeasons), Is.EqualTo((5_000L, Fixed.One, 16, 8, 200)));
            Assert.That(HomeRules.TaxValue(sim, sim.Config.Game.Buildings[hut.Def]), Is.EqualTo(14_75_000 * Coin));
            Assert.That(HomeRules.Check(sim, out _), Is.EqualTo(HomeWhy.TopStep));
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // ADR 0291: your open hardware store makes the fittings cheaper by its own margin; shut, they are full price.
        [Test]
        public void BungalowFittings_YourStore()
        {
            Simulation sim = Uses.Town();
            Business.Business store = HardwareKit.Open(sim);
            sim.State.Farm.Founder.HomeStep = 3;
            long full = MarketRules.Indexed(sim, 2_55_000 * Coin);
            Assert.That(HomeRules.Quote(sim, StepDef(sim, 4)).Build.Fittings, Is.EqualTo(HardwareRules.Cost(sim, full)).And.LessThan(full));
            store.Status = BusinessStatus.Closed;
            Assert.That(HomeRules.Quote(sim, StepDef(sim, 4)).Build.Fittings, Is.EqualTo(full));
        }

        // AC-13: the home's book value adds each step's cost (account 1600), and it is spread over the step's life from its completion.
        [Test]
        public void Books()
        {
            Simulation sim = Start();
            CreditKit.AddCash(sim, 3_00_000);
            EquipmentTests.Era(sim, "hamlet");
            Building hut = HomeRules.Hut(sim);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60); // a season of the hut's straight line first
            Assert.That(hut.Depreciated, Is.GreaterThan(0));
            long cost = hut.Cost, buildings = sim.State.Ledger.Balance(Account.Buildings);
            Ok(sim, new UpgradeHome(Now(sim)));
            long price = MarketRules.Indexed(sim, 45_000 * Coin);
            Assert.That(hut.Cost, Is.EqualTo(cost + price), "capitalised onto the home");
            Assert.That(sim.State.Ledger.Balance(Account.Buildings), Is.EqualTo(buildings + price));
            Assert.That(sim.State.Ledger.Entries.Last().DescriptionKey, Is.EqualTo("ledger.upgradeHome"));
            sim.AdvanceTo(sim.State.Farm.Founder.HomeBuildReadyAt + 60);
            Assert.That(hut.SeasonsDepreciated, Is.EqualTo(0), "the step's life counts from its completion");
            long left = hut.BookValue, depreciated = hut.Depreciated;
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            Assert.That(hut.Depreciated - depreciated, Is.EqualTo(left / StepDef(sim, 1).UsefulLifeSeasons), "what is left over the khaprail's 100 seasons");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-13 (as amended by ADR 0210): the home is never seized and never collateral; it is taxed by its step and can burn (insurable).
        [Test]
        public void Protected()
        {
            Simulation sim = Start();
            CreditKit.AddCash(sim, 3_00_000);
            EquipmentTests.Era(sim, "hamlet");
            Building hut = HomeRules.Hut(sim);
            Assert.That(sim.State.Land.Parcels[sim.State.Land.Tiles[hut.TileId].ParcelId].Protected, Is.True, "on inherited land: never seized");
            long collateral = CreditRules.Collateral(sim);
            Ok(sim, new UpgradeHome(Now(sim)));
            sim.AdvanceTo(sim.State.Farm.Founder.HomeBuildReadyAt + 60);
            Assert.That(CreditRules.Collateral(sim), Is.EqualTo(collateral), "never collateral");

            // Taxed by the step: the khaprail at 85,000, not the hut's 40,000.
            Fixed rate = Fixed.Parse("0.016");
            long khaprail = TaxRules.HouseTax(sim, hut, rate);
            Assert.That(khaprail, Is.EqualTo(Money.MulRate(Money.MulRate(MarketRules.Indexed(sim, StepDef(sim, 1).Value), LandValueRules.Of(sim, hut.TileId)), rate) / 4));
            sim.State.Farm.Founder.HomeStep = 0;
            Assert.That(TaxRules.HouseTax(sim, hut, rate), Is.LessThan(khaprail));

            // It can burn: a fire on the home bills its book value, steps and all.
            Simulation town = DisasterTests.AtSix();
            Building home = HomeRules.Hut(town);
            home.Cost += 1_40_000 * Coin;
            EventEngineTests.Force(town, "fire", home.Id);
            town.AdvanceTo(EventRules.State(town).DisasterStrikeAt + 1);
            FireStruck f = town.PendingEvents.OfType<FireStruck>().Single();
            Assert.That(f.Building, Is.EqualTo(home.Id));
            Assert.That(f.Bill, Is.EqualTo(Money.MulRate(home.BookValue, Fixed.FromRatio(35, 100))));

            // Never seized: a foreclosure takes the bought acre and leaves the khaprail standing, its step kept (the sprint's review).
            Simulation debt = CreditKit.NewSim(cash: 1_000_000, freeBank: false);
            Assert.That(debt.Execute(new BuyParcel(0, "w1", new Financing("coop_bank", CreditKit.Coins(60_000), 8))).Accepted, Is.True);
            Assert.That(CreditKit.Take(debt, "moneylender", 20_000, 1).Accepted, Is.True);
            EquipmentTests.Era(debt, "hamlet");
            Ok(debt, new UpgradeHome(Now(debt)));
            debt.AdvanceTo(debt.State.Farm.Founder.HomeBuildReadyAt + 60);
            Building mine = HomeRules.Hut(debt);
            for (int i = 0; i < 4 && !debt.State.Credit.PendingForeclosure; i++)
            {
                CreditKit.Burn(debt);
                debt.AdvanceTo(BusinessTests.NextClose(debt)); // unpaid closes: default
            }
            Assert.That(debt.State.Credit.PendingForeclosure, Is.True);
            debt.DrainEvents();
            debt.AdvanceTo(Now(debt) + 24 * Hour);
            Assert.That(debt.DrainEvents().OfType<ParcelSeized>().Single().ParcelId, Is.EqualTo("w1"));
            Assert.That((HomeRules.Hut(debt)?.Id, HomeRules.StepIndex(debt)), Is.EqualTo((mine.Id, 1)), "the home and its step stay");
            Assert.That(debt.State.Ledger.Reconcile(), Is.Null);
        }
    
        // AC-14: a haveli adds 5 to the Township's Livability at the next reading (and nothing before it is built).
        [Test]
        public void Livability()
        {
            Simulation plain = TownLifeTests.Township(), haveli = TownLifeTests.Township();
            haveli.State.Farm.Founder.HomeStep = 3;
            TownLifeRules.AtClose(plain);
            TownLifeRules.AtClose(haveli);
            Fixed a = TownLifeRules.State(plain).Reputation[TownLifeDef.Livability], b = TownLifeRules.State(haveli).Reputation[TownLifeDef.Livability];
            Assert.That(a, Is.LessThan(Fixed.FromInt(95)), "room under the cap");
            Assert.That(b - a, Is.EqualTo(Fixed.FromInt(5)));
            Assert.That(TownLifeRules.State(haveli).Reputation[TownLifeDef.Health], Is.EqualTo(TownLifeRules.State(plain).Reputation[TownLifeDef.Health]), "only Livability");
        }
}
}
