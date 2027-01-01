using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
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
    /// <summary>US-371 and US-372 (ADR 0387, Preview 101): two small shops on an acre, moving to your own acre, a road before it, and more workers.</summary>
    public class SmallShopTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static BusinessTypeDef Type(Simulation sim, string id) { return sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType(id)]; }

        /// <summary>An empty farm acre made yours, on a road or not.</summary>
        private static int Acre(Simulation sim, bool road, int not = -1)
        {
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (t.Id == not || t.Terrain != Terrain.Farm || t.Occupied || ShopHouseRules.RoadFront(sim, t.Id) != road) continue;
                sim.State.Land.Parcels[t.ParcelId].Owned = true;
                sim.State.Land.Parcels[t.ParcelId].Zone = (int)Zone.Commercial; // set for shops, as from the Town (spec 036 §3.2)
                if (BusinessRules.Place(sim, t.Id) == RejectReason.None) return t.Id;
            }
            Assert.Fail("no such acre");
            return -1;
        }

        private static Business.Business Found(Simulation sim, string id, int tile, int pitch = -1, bool staff = true)
        {
            Ok(sim, new FoundBusiness(Now(sim), id, tile, 400_000 * Coin, false, null, pitch));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (staff) BusinessTests.Staff(sim, b);
            return b;
        }

        /// <summary>A tea stall and a vegetable stall on one acre; two helpers at the tea stall, one of them going.</summary>
        internal static Simulation TwoWithHelpers(bool helpers = true)
        {
            Simulation sim = ShopHouseTests.Town();
            int acre = Acre(sim, true);
            Business.Business tea = Found(sim, "tea_stall", acre), veg = Found(sim, "veg_stall", acre);
            sim.AdvanceTo(System.Math.Max(tea.ReadyAt, veg.ReadyAt) + 60);
            if (!helpers) return sim;
            Ok(sim, new HireHelper(Now(sim), tea.Id));
            Ok(sim, new HireHelper(Now(sim), tea.Id));
            Ok(sim, new LetHelpersGo(Now(sim), tea.Id, 1));
            return sim;
        }

        // A button's preview and a saved copy run on a copy of the town: hiring there never hires here (found in the Editor: one tap hired four cooks).
        [Test]
        public void ACopyHasItsOwnHelpers()
        {
            Simulation sim = TwoWithHelpers();
            Business.Business tea = sim.State.Businesses.Businesses.Find(b => b.Helpers != null);
            ulong before = sim.State.ComputeHash();
            int town = tea.Helpers.Members.Count;
            Assert.That(sim.Preview(new HireHelper(Now(sim), tea.Id)).Accepted, Is.True);
            Assert.That(sim.Preview(new LetHelpersGo(Now(sim), tea.Id, 2)).Accepted, Is.True);
            Simulation other = Simulation.FromState(sim.Config, sim.State.Clone());
            other.AdvanceTo(Now(other) + 5 * 86_400);
            Assert.That((tea.Helpers.Count, tea.Helpers.Leaving, tea.Helpers.Members.Count), Is.EqualTo((2, 1, town)));
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(before));
        }

        private static Simulation Crowd(int people = 1200)
        {
            Simulation sim = ShopHouseTests.Town();
            BigTown.Fill(sim, people);
            return sim;
        }

        // Two small shops share an acre, a third never; a restaurant, a bakery and a tuition centre keep theirs to themselves, whoever came first.
        [Test]
        public void TwoSmallShopsShareAnAcre()
        {
            Simulation sim = ShopHouseTests.Town();
            int acre = Acre(sim, true);
            Business.Business tea = Found(sim, "tea_stall", acre);
            Assert.That(BusinessRules.Place(sim, acre), Is.EqualTo(RejectReason.NoRoom), "for a business that needs the acre");
            foreach (string big in new[] { "restaurant", "bakery", "tuition" })
                Assert.That(sim.Execute(new FoundBusiness(Now(sim), big, acre, 400_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.NoRoom), big);
            Business.Business veg = Found(sim, "veg_stall", acre);
            Assert.That((tea.TileId, tea.Spot, veg.TileId, veg.Spot), Is.EqualTo((acre, 0, acre, 1)));
            Assert.That(sim.State.Businesses.AllOn(acre), Is.EqualTo(new[] { tea, veg }));
            Assert.That(sim.Execute(new FoundBusiness(Now(sim), "sweet_shop", acre, 400_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.NoRoom), "a third");

            // One goes: the acre stays taken and its place is free; both gone, it is a field again.
            Ok(sim, new CloseBusiness(Now(sim), tea.Id));
            Assert.That(sim.State.Land.Tiles[acre].Occupied, Is.True);
            Business.Business sweets = Found(sim, "sweet_shop", acre);
            Assert.That(sweets.Spot, Is.Zero, "the place the tea stall left");
            Ok(sim, new CloseBusiness(Now(sim), sweets.Id));
            Ok(sim, new CloseBusiness(Now(sim), veg.Id));
            Assert.That((sim.State.Land.Tiles[acre].Occupied, BusinessRules.Place(sim, acre)), Is.EqualTo((false, RejectReason.None)));

            int kitchen = Acre(sim, true, acre);
            Found(sim, "restaurant", kitchen);
            Assert.That(sim.Execute(new FoundBusiness(Now(sim), "tea_stall", kitchen, 400_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.NoRoom), "not beside a restaurant");
        }

        // A pitch shop moves to your own acre as the same business: stars, worker, stock and books with it, the pitch free, the rent over; and back again.
        [Test]
        public void MoveToYourAcre()
        {
            Simulation sim = ShopHouseTests.Town();
            Business.Business tea = Found(sim, "tea_stall", 0, 0);
            sim.AdvanceTo(tea.ReadyAt + 60);
            tea.Stars = Fixed.FromInt(4);
            WorkerKind worker = tea.Worker;
            int acre = Acre(sim, true);
            Ok(sim, new MoveShop(Now(sim), tea.Id, 0, -1, acre));
            Assert.That((tea.Pitch, tea.House, tea.TileId, tea.Status, tea.Worker), Is.EqualTo((-1, 0L, acre, BusinessStatus.Building, worker)));
            Assert.That((tea.Stars, tea.ReadyAt - Now(sim)), Is.EqualTo((Fixed.FromInt(4), 12 * 3600L)));
            Assert.That((sim.State.Businesses.OnPitch(0), sim.State.Land.Tiles[acre].Occupied), Is.EqualTo(((Business.Business)null, true)));
            sim.AdvanceTo(tea.ReadyAt + 60);
            long rent = tea.Ledger.Balance(Account.Rent);
            Assert.That(sim.Execute(new MoveShop(Now(sim), tea.Id, 0, -1, acre)).Reason, Is.EqualTo(RejectReason.NoRoom), "where it already is");

            Business.Business veg = Found(sim, "veg_stall", 0, 0);
            sim.AdvanceTo(veg.ReadyAt + 60);
            Ok(sim, new MoveShop(Now(sim), veg.Id, 0, -1, acre));
            Assert.That(veg.Spot, Is.EqualTo(1), "beside the tea stall");
            sim.AdvanceTo(veg.ReadyAt + 60);
            Ok(sim, new MoveShop(Now(sim), veg.Id, 0, 1));
            Assert.That((veg.Pitch, veg.Spot, sim.State.Land.Tiles[acre].Occupied), Is.EqualTo((1, 0, true)), "the acre is still the tea stall's");
            Assert.That(tea.Ledger.Balance(Account.Rent), Is.EqualTo(rent), "no more rent");
            Assert.That(sim.Execute(new MoveShop(Now(sim), tea.Id, 0, -1, 0)).Accepted, Is.False, "not onto land that isn't yours");
        }

        // A road before an acre draws more, as at a shop-house; a pitch has the square and gets nothing more.
        [Test]
        public void ARoadBeforeItDrawsMore()
        {
            Simulation sim = ShopHouseTests.Town();
            int road = Acre(sim, true), away = Acre(sim, false);
            Assert.That((ShopRules.FrontAt(sim, road), ShopRules.FrontAt(sim, away), ShopRules.FrontAt(sim, ShopRules.Defs(sim).SquareTile)), Is.EqualTo((FlatRules.Def(sim).RoadFrontScore, Fixed.Zero, Fixed.Zero)));
            Business.Business tea = Found(sim, "tea_stall", road), kitchen = Found(sim, "restaurant", Acre(sim, true, road)), veg = Found(sim, "veg_stall", 0, 0);
            Assert.That((ShopRules.Attract(sim, tea, ShopGroup.Town).Front, ShopRules.Attract(sim, kitchen, ShopGroup.Town).Front, ShopRules.Attract(sim, veg, ShopGroup.Town).Front),
                Is.EqualTo((FlatRules.Def(sim).RoadFrontScore, FlatRules.Def(sim).RoadFrontScore, Fixed.Zero)));
        }

        // A plan promises no more than its worker serves, and the same whatever the season and however long the rivals' queues were last hour.
        [Test]
        public void PlansAreWhatOneWorkerCanDo()
        {
            Simulation sim = Crowd(2400);
            int acre = Acre(sim, true);
            foreach (string id in new[] { "tea_stall", "sweet_shop", "tailor", "veg_stall", "kirana" })
            {
                BusinessTypeDef t = Type(sim, id);
                long asked = ShopRules.KindGoods(sim, t.Kind).Where(g => g < 0 || t.Sells(g) || t.Makes(g)).Sum(g => ShopRules.ExpectedPerDay(sim, t.Kind, g, acre)), can = ShopRules.UsualDay(sim, t);
                long planned = t.Kind == ShopKind.Chai ? ShopRules.DefaultMilk(sim, t, acre) / t.CupMilkMl : t.Kind == ShopKind.Sweets ? ShopRules.DefaultMix(sim, t, acre).Sum() : BazaarRules.Is(t.Kind) ? 0 : ShopRules.DefaultPutOut(sim, t, acre).Sum();
                TestContext.Out.WriteLine(id + ": asked " + asked + ", one serves " + can + ", planned " + planned);
                Assert.That(planned, Is.LessThanOrEqualTo(can), id);
                if (!BazaarRules.Is(t.Kind)) Assert.That(planned, Is.EqualTo(System.Math.Min(asked, can)).Within(ShopRules.KindGoods(sim, t.Kind).Count), id);
            }
            long sales = BusinessRules.Project(sim, Type(sim, "tailor"), false, 0, Fixed.Zero, 0, -1, acre).Sales;
            Assert.That(sales, Is.EqualTo(Money.Value(48 * 4, ShopRules.Reference(sim, ShopKind.Tailor, -1), 1)).Within(Coin), "48 pieces a day, all a tailor can sew");

            long Plan(string id) { return BusinessRules.Project(sim, Type(sim, id), false, 0, Fixed.Zero, 0, -1, acre).Sales; }
            long veg = Plan("veg_stall");
            foreach (Rival r in sim.State.Shops.All()) { r.LastArrivals = 1_000_000; }
            Assert.That(Plan("veg_stall"), Is.EqualTo(veg), "last hour's queue");
        }

        // A tuition centre near the homes is sent more children, never fewer than the stars say; nothing from its reach on.
        [Test]
        public void TuitionNearTheHomes()
        {
            Simulation sim = Crowd(300);
            TuitionDef d = Type(sim, "tuition").Tuition;
            int middle = ShopRules.TownCentre(sim);
            Assert.That(TuitionRules.TakeUp(sim, d, Fixed.FromInt(2), middle) - TuitionRules.TakeUp(d, Fixed.FromInt(2)), Is.EqualTo(d.NearShare));
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Fixed near = TuitionRules.Near(sim, d, t.Id);
                Assert.That(near, Is.GreaterThanOrEqualTo(Fixed.Zero).And.LessThanOrEqualTo(d.NearShare));
                if (ShopRules.Between(sim, middle, t.Id) >= d.NearMetres) Assert.That(near, Is.EqualTo(Fixed.Zero));
            }
            Assert.That(TuitionRules.TakeUp(sim, d, Fixed.FromInt(5), middle), Is.EqualTo(Fixed.One), "never more than all of them");
        }

        // A second cook: paid to the season's end and the stove once; starts tomorrow once it has opened; serves as many again; six at the most.
        [Test]
        public void MoreCooks()
        {
            Simulation sim = Crowd();
            Business.Business b = Found(sim, "restaurant", Acre(sim, true));
            BusinessTypeDef t = Type(sim, "restaurant");
            Assert.That(sim.Execute(new HireHelper(Now(sim), b.Id)).Reason, Is.EqualTo(RejectReason.NotOpen), "while it is built");
            sim.AdvanceTo(b.ReadyAt + 60);
            sim.AdvanceTo((Now(sim) / 86400 + 1) * 86400 + 12 * 3600 + 60); // noon
            long one = ShopRules.Capacity(sim, b), cash = b.Ledger.Cash, equipment = b.Ledger.Balance(Account.Equipment), wage = PeopleRules.RestOfSeason(sim, HelperRules.Wage(sim, t)), stove = HelperRules.PlaceCost(sim, t);
            Ok(sim, new HireHelper(Now(sim), b.Id));
            Assert.That((cash - b.Ledger.Cash, b.Ledger.Balance(Account.Equipment) - equipment), Is.EqualTo((wage + stove, stove)));
            Assert.That(stove, Is.EqualTo(Money.RoundToCoin(MarketRules.Indexed(sim, t.EquipmentValue) / 2)).Within(Coin));
            Assert.That((HelperRules.Team(b), HelperRules.AtWork(b), ShopRules.Capacity(sim, b)), Is.EqualTo((2, 0, one)), "from tomorrow");
            sim.AdvanceTo((Now(sim) / 86400 + 1) * 86400 + 12 * 3600 + 60);
            Assert.That((HelperRules.AtWork(b), ShopRules.Capacity(sim, b)), Is.EqualTo((1, one + t.CapacityPerHour)));
            sim.State.Township.Events.Effects.Clear(); // no accident or fire today
            long before = b.ServedToday;
            sim.AdvanceTo(Now(sim) + 3600);
            Assert.That(b.ServedToday - before, Is.EqualTo(one + t.CapacityPerHour), "both full in a town of " + sim.State.Citizens.Population);

            for (int i = 0; i < 4; i++) Ok(sim, new HireHelper(Now(sim), b.Id));
            Assert.That(HelperRules.Team(b), Is.EqualTo(6));
            Assert.That(sim.Execute(new HireHelper(Now(sim), b.Id)).Reason, Is.EqualTo(RejectReason.TeamFull));
            Assert.That(b.Helpers.Members.Count, Is.LessThanOrEqualTo(5));
            foreach (long id in b.Helpers.Members)
                Assert.That((sim.State.Citizens.Citizen(id).Job, sim.State.Citizens.Citizen(id).Employer), Is.EqualTo((CitizenJob.Business, b.Id)), "your townspeople first");
        }

        // At the season's end those let go leave and the rest are paid ahead; with no money for them all, as many stay as it can pay; closing sends everyone home.
        [Test]
        public void TheSeasonsEnd()
        {
            Simulation sim = Crowd();
            Business.Business b = Found(sim, "tea_stall", Acre(sim, true));
            sim.AdvanceTo(b.ReadyAt + 60);
            for (int i = 0; i < 3; i++) Ok(sim, new HireHelper(Now(sim), b.Id));
            Assert.That(sim.Execute(new LetHelpersGo(Now(sim), b.Id, 4)).Accepted, Is.False, "there are three");
            Ok(sim, new LetHelpersGo(Now(sim), b.Id, 1));
            Assert.That(HelperRules.Team(b), Is.EqualTo(4), "paid to the season's end");
            long wages = HelperRules.NextWages(sim, b);
            Assert.That(CloseDues.Businesses(sim).Single(x => x.BusinessId == b.Id).Wage, Is.GreaterThanOrEqualTo(wages), "what the close will take");
            long season = sim.Clock.DaysPerSeason * 86400L;
            sim.AdvanceTo((Now(sim) / season + 1) * season + 60);
            Assert.That((HelperRules.Team(b), b.Helpers.Leaving), Is.EqualTo((3, 0)));

            long left = b.Ledger.Cash; // now it can pay hardly anyone
            b.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.CostOfGoodsSold, left), new Posting(Account.Cash, -left));
            var members = b.Helpers.Members.ToList();
            HelperRules.Renew(sim, b);
            Assert.That(HelperRules.Count(b) * HelperRules.Wage(sim, Type(sim, "tea_stall")), Is.LessThanOrEqualTo(BusinessBooks.CanSpend(sim, b) + HelperRules.Count(b) * HelperRules.Wage(sim, Type(sim, "tea_stall"))));
            Ok(sim, new CloseBusiness(Now(sim), b.Id));
            Assert.That((HelperRules.Count(b), b.Helpers.Members.Count), Is.EqualTo((0, 0)));
            foreach (long id in members) Assert.That(sim.State.Citizens.Citizen(id).Employer, Is.Not.EqualTo(b.Id));
        }

        // A manager works as one of them and sets the whole team's day: a bad day cuts everybody's. He neither hires nor lets go.
        [Test]
        public void AManagerLeadsTheTeam()
        {
            Simulation sim = Crowd();
            Business.Business b = Found(sim, "tea_stall", Acre(sim, true), -1, false);
            sim.AdvanceTo(b.ReadyAt + 60);
            ManagerTests.Manage(sim, b);
            long alone = ShopRules.Capacity(sim, b);
            Ok(sim, new HireHelper(Now(sim), b.Id));
            sim.AdvanceTo((Now(sim) / 86400 + 1) * 86400 + 9 * 3600 + 60);
            Worker m = ManagerRules.Of(sim, b.Id);
            m.Mgr.MisToday = false;
            long good = ShopRules.Capacity(sim, b);
            Assert.That(good, Is.EqualTo(alone + Type(sim, "tea_stall").CapacityPerHour).Within(2));
            m.Mgr.MisToday = true;
            Assert.That(ShopRules.Capacity(sim, b), Is.EqualTo(Money.MulRate(good, ManagerRules.Defs(sim).MissOutput)).Within(1));
            for (int day = 0; day < 6; day++) sim.AdvanceTo(Now(sim) + 86400);
            Assert.That(HelperRules.Team(b), Is.EqualTo(2), "he never hires");
        }

        // What the page says one more leaves is what they bring: with the customers there it is worth it, with nobody left to serve it is their wage lost.
        [Test]
        public void IsOneMoreWorthIt()
        {
            Simulation big = Crowd(2400), small = ShopHouseTests.Town();
            Business.Business busy = Found(big, "restaurant", Acre(big, true)), quiet = Found(small, "tea_stall", 0, 0);
            big.AdvanceTo(busy.ReadyAt + 60);
            small.AdvanceTo(quiet.ReadyAt + 60);
            long more = HelperRules.OneMore(big, busy, out long sales, out long goods, out long wage);
            TestContext.Out.WriteLine("one more cook: " + more / 100 + " = " + sales / 100 + " - " + goods / 100 + " - " + wage / 100 + "; wanted " + HelperRules.Wanted(big, busy) + ", serves " + HelperRules.Serves(big, busy, 1));
            Assert.That(more, Is.GreaterThan(0).And.EqualTo(sales - goods - wage));
            Assert.That(HelperRules.Wanted(big, busy), Is.GreaterThan(HelperRules.Serves(big, busy, 2)));
            Assert.That(HelperRules.OneMore(small, quiet, out _, out _, out long lost), Is.EqualTo(-lost));
        }

        // A save keeps the shared acre and the team, and the town plays on the same.
        [Test]
        public void SavedAndReplayed()
        {
            Simulation sim = Crowd(600);
            int acre = Acre(sim, true);
            Business.Business tea = Found(sim, "tea_stall", acre), veg = Found(sim, "veg_stall", acre);
            sim.AdvanceTo(tea.ReadyAt + 60);
            Ok(sim, new HireHelper(Now(sim), tea.Id));
            Ok(sim, new LetHelpersGo(Now(sim), tea.Id, 1));
            LoadResult load = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, 1_800_000_000), sim.Config);
            Assert.That(load.Ok, Is.True, load.Detail);
            Assert.That(load.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Simulation again = Simulation.FromState(sim.Config, load.State);
            sim.AdvanceTo(Now(sim) + 3 * 86400);
            again.AdvanceTo(Now(sim));
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(veg.Spot, Is.EqualTo(1));
        }
    }
}
