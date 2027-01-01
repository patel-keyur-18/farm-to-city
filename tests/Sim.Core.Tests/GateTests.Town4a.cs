using System;
using System.Collections.Concurrent;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.Core.Equipment;
using Sim.Core.Land;
using Tools.Balancer;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-331 (ADR 0226 §15 A7): command sequences of Phase 4A's commands at one instant never raise your net worth.</summary>
    public partial class GateTests
    {
        private const int Town4aCommands = 44;

        /// <summary>Commands the random sequences don't reach a state for. MoveShop only spends; the others move none of your money.</summary>
        private static readonly string[] NotReached = { "AnswerScholarPost", "FileMotion", "LetToSell", "MoveShop", "RenewShopLease", "SeeCount" };

        private static T AnyOf<T>(int pick) where T : struct, Enum
        {
            T[] all = (T[])Enum.GetValues(typeof(T));
            return all[pick % all.Length];
        }

        /// <summary>A seeded random command among Phase 4A's 44.</summary>
        private static Command Town4aCommand(Simulation sim, long t, ulong r, int which = -1)
        {
            int Pick(int k, int n) { return n <= 0 ? 0 : (int)Rng.Below(Rng.Next(r, (RngStream)(980 + k), 0, 0), (ulong)n); }
            var map = sim.Config.Game.Map;
            var bs = sim.State.Businesses.Businesses;
            long bid = bs.Count == 0 ? 1 : bs[Pick(1, bs.Count)].Id;
            string pid = map.Parcels[Pick(2, map.Parcels.Count)].Id;
            var mine = sim.State.Land.Tiles.Where(x => sim.State.Land.Parcels[x.ParcelId].Owned).Select(x => x.Id).ToList();
            int tile = mine.Count == 0 ? Pick(3, sim.State.Land.Tiles.Count) : mine[Pick(3, mine.Count)];
            var houses = sim.State.Land.Buildings;
            long house = houses.Count == 0 ? 1 : houses[Pick(4, houses.Count)].Id;
            var people = sim.State.Citizens.Households.SelectMany(h => h.Members).ToList();
            var offered = ScholarshipRules.Offers(sim);
            if (offered.Count > 0 && Pick(19, 2) == 0) people = offered;
            long citizen = people.Count == 0 ? 1 : people[Pick(5, people.Count)];
            var works = sim.Config.Game.Treasury.Works;
            string work = works[Pick(6, works.Count)].Id;
            long grams = Pick(7, 500) * 1000L;
            long id = Pick(8, 8) + 1;
            // Real ids where the town has the thing, so a command can be accepted: a machine of yours, an applicant waiting.
            var machines = sim.State.Equipment?.Machines;
            long machine = machines == null || machines.Count == 0 ? id : machines[Pick(17, machines.Count)].Id;
            var waiting = sim.State.People?.Applicants;
            long applicant = waiting == null || waiting.Count == 0 ? id : waiting[Pick(18, waiting.Count)].Id;
            bool on = Pick(9, 2) == 0;
            int n = Pick(10, 6);
            long money = (Pick(11, 200) + 1) * 1000 * Money.Coin;
            switch (which >= 0 ? which : Pick(0, Town4aCommands))
            {
                case 0: return new LetShop(t, house);
                case 1: return new EndShopLease(t, house);
                case 2: return new RenewShopLease(t, house, AnyOf<LeaseChoice>(n));
                case 3: return new MoveShop(t, bid, house);
                case 4: return new SetMachineOperator(t, machine, AnyOf<OperatorKind>(n), sim.State.People?.Hands.Count > 0 ? sim.State.People.Hands[0].Id : 0);
                case 5: return new ClearMachineOperator(t, machine);
                case 6: return new EnlargeBusiness(t, bid, Pick(12, 3));
                case 7: return new SetTruckRate(t, Pick(13, 3));
                case 8: return new SetBusFare(t, Pick(13, 4));
                case 9: return new SetBusRoads(t, Pick(14, 64));
                case 10: return new SetMillShare(t, bid, Pick(13, 101));
                case 11: return new SetBuyOnlyIfPays(t, bid, on);
                case 12: return new SetMustardGrain(t, bid, grams);
                case 13: return new SetPlantLine(t, bid, n, on);
                case 14: return new SetPlantOwn(t, bid, n, grams);
                case 15: return new HireGeneralManager(t, applicant);
                case 16: return new DismissGeneralManager(t);
                case 17: return new JoinHolding(t, bid);
                case 18: return new LeaveHolding(t, bid);
                case 19: return new SetHoldingTarget(t, AnyOf<ManagerTarget>(n));
                case 20: return new SetFeePreset(t, bid, Pick(13, 3));
                case 21: return new SetMilkRound(t, on);
                case 22: return new WidenTownPlan(t, pid);
                case 23: return new NarrowTownPlan(t, pid);
                case 24: return new BuyEstatePlot(t, "est" + (Pick(15, 6) + 1));
                case 25: return new LeaseEstatePlot(t, "est" + (Pick(15, 6) + 1));
                case 26: return new EndEstateLease(t, "est" + (Pick(15, 6) + 1));
                case 27: return new PaveRoad(t, n, on, on ? 0 : money);
                case 28: return new RepairRoad(t, n);
                case 29: return new BuyTownBond(t, id, Pick(16, 5) + 1);
                case 30: return new SellTownBond(t, id, Pick(16, 5) + 1);
                case 31: return new SeeCount(t);
                case 32: return new PayPlanShare(t, work);
                case 33: return new FileMotion(t);
                case 34: return new SeeScandal(t);
                case 35: return new PutRevision(t);
                case 36: return new SponsorStudent(t, citizen, AnyOf<ScholarSubject>(n));
                case 37: return new DeclineScholarship(t, citizen);
                case 38: return new StopScholarship(t, citizen);
                case 39: return new AnswerScholarPost(t, citizen, on);
                case 40: return new BuildToSell(t, tile, on);
                case 41: return new LetToSell(t, house);
                case 42: return new SetHouseLayout(t, house, AnyOf<HouseLayout>(n));
                default: return new GiftSecondarySchool(t);
            }
        }

        /// <summary>4A's new forms of older commands: a work borrowed, bonded or tendered, a road tendered, a sized business founded.</summary>
        private static Command Town4aVariant(Simulation sim, long t, ulong r)
        {
            int Pick(int k, int n) { return n <= 0 ? 0 : (int)Rng.Below(Rng.Next(r, (RngStream)(1010 + k), 0, 0), (ulong)n); }
            var works = sim.Config.Game.Treasury.Works;
            var types = sim.Config.Game.Businesses.Types;
            long money = (Pick(1, 200) + 1) * 1000 * Money.Coin;
            switch (Pick(0, 3))
            {
                case 0: return new CommissionWorks(t, works[Pick(2, works.Count)].Id, borrow: Pick(3, 2) == 0 ? money : 0, bond: Pick(4, 2) == 0, seasons: 8, lots: Pick(5, 3), tender: Pick(6, 2) == 0 ? 85 : 0);
                case 1: return new PaveRoad(t, Pick(2, 6), Pick(3, 2) == 0, 0, 85);
                default:
                    var mine = sim.State.Land.Tiles.Where(x => sim.State.Land.Parcels[x.ParcelId].Owned).Select(x => x.Id).ToList();
                    return new FoundBusiness(t, types[Pick(2, types.Count)].Id, mine.Count == 0 ? 0 : mine[Pick(3, mine.Count)], money, Pick(4, 2) == 0, size: Pick(5, 3));
            }
        }

        /// <summary>Towns the Town bot doesn't reach: a bond with lots, a shop-house with a stall, the bus company and food plant, and graduates waiting on a scholarship.</summary>
        private static Simulation[] Town4aKitTowns()
        {
            Simulation bond = YourBondTests.Ready();
            YourBondTests.Issue(bond, 3);
            Simulation shop = ShopHouseTests.Town();
            ShopHouseTests.Stall(shop, ShopHouseTests.ShopHouse(shop).Id);
            Simulation works = Uses.Town(2);
            BusKit.Open(works);
            FoodPlant.Open(works);
            Simulation scholars = ScholarshipTests.Offered(out _, "construction_firm");
            CashTo(scholars, 5_000_000 * Money.Coin);
            Simulation sponsored = ScholarshipTests.Offered(out People.Citizen student, "construction_firm"); // one already studying, to stop
            CashTo(sponsored, 5_000_000 * Money.Coin);
            Ok(sponsored, new SponsorStudent(sponsored.State.Clock.SimTime, student.Id, ScholarSubject.Engineer));
            Simulation holding = Uses.Town(3);
            CashTo(holding, 5_000_000 * Money.Coin);
            HoldingTests.Open(holding, "bakery", "dairy");
            HoldingTests.Posted(holding); // a manager to hire
            Simulation joined = Uses.Town(3); // a holding with its businesses in, to leave
            CashTo(joined, 5_000_000 * Money.Coin);
            Sim.Core.Business.Business[] two = HoldingTests.Open(joined, "bakery", "dairy");
            Ok(joined, new HireGeneralManager(joined.State.Clock.SimTime, HoldingTests.Posted(joined).Id, OfferLevel.High));
            foreach (Sim.Core.Business.Business b in two) Ok(joined, new JoinHolding(joined.State.Clock.SimTime, b.Id));
            Simulation hotel = HotelKit.Town();
            HotelKit.Open(hotel);
            HotelKit.Paved(hotel, Sim.Core.Definitions.RoadCondition.Potholed);
            Simulation trucks = Uses.Town(4);
            CashTo(trucks, 5_000_000 * Money.Coin);
            TruckKit.PaveAll(trucks);
            TruckKit.Open(trucks);
            Simulation machines = EquipmentTests.WithSheds();
            EquipmentTests.Era(machines, "town");
            Ok(machines, new BuyMachine(machines.State.Clock.SimTime, "tractor"));
            Simulation firm = TenderTests.Town(out _);
            CashTo(firm, 5_000_000 * Money.Coin);
            Simulation flats = Flats.Township();
            CashTo(flats, 5_000_000 * Money.Coin);
            Flats.Pucca(flats, Uses.Tile(flats, Uses.Own(flats, Uses.Farm(flats, i => true))), HouseLayout.OneFamily);
            Simulation out_ = ElectionTests.Ready();
            typeof(PoliticsState).GetProperty("Rival").GetSetMethod(true).Invoke(out_.State.Township.Politics, new object[] { 0 });
            ShopHouseTests.ShopHouse(shop); // a second, empty shop-house: one to let
            Simulation council = CouncilTests.Revision(40);
            Ok(council, new SetBudget(council.State.Clock.SimTime, 0, council.State.Treasury.Budget[0] + 1_000 * Money.Coin)); // a staged change, to put to the vote
            Simulation scandal = ElectionTests.Ready();
            typeof(PoliticsState).GetProperty("ScandalUnseen").GetSetMethod(true).Invoke(scandal.State.Township.Politics, new object[] { true });
            typeof(PoliticsState).GetProperty("OutSince").GetSetMethod(true).Invoke(out_.State.Township.Politics, new object[] { out_.State.Clock.SimTime - 40 * out_.Clock.SecondsPerSeason });
            return new[] { bond, shop, works, scholars, holding, hotel, trucks, machines, firm, flats, out_, council, scandal, joined, sponsored, BuildToSellTests.Ready().Sim }; // the last: a field of yours and a firm at work, so building to sell is never left to the bot towns' luck
        }

        /// <summary>
        /// What an accepted command earned in the ordinary way, which the zero-time checks set aside: a closing sells the shelf's goods at the trader's price (once for a business that stood before the
        /// sequence; one founded in it has nothing on its shelf), and a tender your firm wins pays for mason-days it then owes. Neither comes round again, so a loop still shows (ADR 0374).
        /// </summary>
        private static long Ordinary(Command cmd, long by, long lastBefore)
        {
            bool ordinary = cmd is CloseBusiness c ? c.BusinessId <= lastBefore : cmd is CommissionWorks w ? w.Tender > 0 : cmd is PaveRoad p && p.Tender > 0;
            return ordinary && by > 0 ? by : 0;
        }

        // ADR 0226 §15 A7: from the Town bot's town, 20 long sequences of random commands at one instant: net worth never rises by more than a coin a command
        // accepted (rounding), and every ledger still reconciles. FTC_SEEDS towns (default 3). The accepted commands are tallied, so a command never reached shows.
        [Test, Category("Balance")]
        public void Town4aZeroTime()
        {
            string env = System.Environment.GetEnvironmentVariable("FTC_SEEDS");
            int states = env == null ? 3 : int.Parse(env);
            var failures = new ConcurrentBag<string>();
            var tally = new ConcurrentDictionary<string, int>();
            SimConfig config = LiveTownship();
            Simulation[] kits = Town4aKitTowns(); // built one at a time: the kits assert
            Runs.Each(states + kits.Length, i =>
            {
                ulong seed = i < states ? (ulong)(i + 1) : (ulong)(1001 + i - states); // the kit towns draw the same commands however many bot towns run
                Simulation sim = i < states ? Economy.RunBot(config, new TownBot(false), 70 + i % 4, seed, null).Sim : kits[i - states];
                long t = sim.State.Clock.SimTime;
                for (int q = 0; q < 20; q++)
                {
                    long before = Reporting.NetWorth(sim).Total, ordinary = 0, last = sim.State.Businesses?.Businesses.Select(b => b.Id).DefaultIfEmpty().Max() ?? 0;
                    int accepted = 0;
                    var ran = new System.Collections.Generic.List<string>();
                    for (int c = 0; c < 600; c++)
                    {
                        ulong r = Rng.Next(seed, (RngStream)976, (ulong)q, (ulong)c);
                        // Ten sequences of 4A's commands alone, then ten half mixed with what they could loop with: buying, selling, zoning, founding and the town's works (ADR 0226 §15 A7).
                        bool town = sim.State.Treasury != null && sim.State.Businesses != null;
                        // The first sequence walks all 44 from the last to the first (so a manager is used before he is dismissed), so no command is left to luck.
                        Command cmd = q == 0 ? Town4aCommand(sim, t, r, Town4aCommands - 1 - c % Town4aCommands) : q < 10 || !town || r % 2 == 0 ? Town4aCommand(sim, t, r / 2) : r % 8 == 1 ? Town4aVariant(sim, t, r / 8) : TownshipCommand(sim, t, r / 8);
                        long was = Reporting.NetWorth(sim).Total;
                        if (sim.Execute(cmd).Accepted) { accepted++; ordinary += Ordinary(cmd, Reporting.NetWorth(sim).Total - was, last); ran.Add(cmd.GetType().Name + " " + (Reporting.NetWorth(sim).Total - was)); tally.AddOrUpdate(cmd.GetType().Name, 1, (k, v) => v + 1); }
                    }
                    long gain = Reporting.NetWorth(sim).Total - before - ordinary;
                    if (gain > accepted) failures.Add("town " + seed + " sequence " + q + ": net worth +" + gain + " with " + ran.Count + " accepted: " + string.Join(", ", ran.Where(x => !x.EndsWith(" 0")).Take(12)));
                }
                Assert.That(sim.State.Ledger.Reconcile(), Is.Null, "town " + seed);
                foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses) Assert.That(b.Ledger.Reconcile(), Is.Null, "town " + seed + " business " + b.Id);
                Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null, "town " + seed + " treasury");
            });
            TestContext.Out.WriteLine("ZEROTIME4A " + (states + kits.Length) + " towns; accepted by kind (" + tally.Count + " of " + Town4aCommands + "): "
                + string.Join(", ", tally.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + " " + k.Value)));
            Assert.That(failures.OrderBy(f => f, StringComparer.Ordinal).ToList(), Is.Empty);
            // Every one of the 44 is accepted somewhere, except those named here: each has its own test, and none pays you anything at the instant it is run.
            string[] all = { "LetShop", "EndShopLease", "RenewShopLease", "MoveShop", "SetMachineOperator", "ClearMachineOperator", "EnlargeBusiness", "SetTruckRate", "SetBusFare", "SetBusRoads", "SetMillShare",
                "SetBuyOnlyIfPays", "SetMustardGrain", "SetPlantLine", "SetPlantOwn", "HireGeneralManager", "DismissGeneralManager", "JoinHolding", "LeaveHolding", "SetHoldingTarget", "SetFeePreset", "SetMilkRound",
                "WidenTownPlan", "NarrowTownPlan", "BuyEstatePlot", "LeaseEstatePlot", "EndEstateLease", "PaveRoad", "RepairRoad", "BuyTownBond", "SellTownBond", "SeeCount", "PayPlanShare", "FileMotion", "SeeScandal",
                "PutRevision", "SponsorStudent", "DeclineScholarship", "StopScholarship", "AnswerScholarPost", "BuildToSell", "LetToSell", "SetHouseLayout", "GiftSecondarySchool" };
            Assert.That(all.Length, Is.EqualTo(Town4aCommands));
            string[] unreached = all.Where(n => !tally.ContainsKey(n)).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            TestContext.Out.WriteLine("ZEROTIME4A not reached: " + string.Join(", ", unreached));
            Assert.That(unreached, Is.SubsetOf(NotReached), "a command dropped out of the check");
        }

        // ADR 0226 §15 A7: buy a field, widen the town plan onto it, sell it slowly, narrow the plan, buy it back: six rounds make no money over doing nothing.
        [Test, Category("Balance")]
        public void WidenAndSellMakesNoMoney()
        {
            Simulation sim = Uses.Town(), still = Uses.Town();
            CashTo(sim, 5_000_000 * Money.Coin);
            CashTo(still, 5_000_000 * Money.Coin);
            int parcel = Enumerable.Range(0, sim.State.Land.Parcels.Count)
                .First(i => !sim.State.Land.Parcels[i].Owned && sim.Config.Game.Map.Parcels[i].ForSale && LandUseRules.CanWiden(sim, i) == RejectReason.None && sim.Execute(new BuyParcel(Uses.T(sim), sim.Config.Game.Map.Parcels[i].Id)).Accepted);
            string id = sim.Config.Game.Map.Parcels[parcel].Id;
            for (int round = 0; round < 6; round++)
            {
                if (round > 0) Ok(sim, new BuyParcel(Uses.T(sim), id));
                Ok(sim, new WidenTownPlan(Uses.T(sim), id));
                Ok(sim, new ListParcel(Uses.T(sim), id));
                sim.AdvanceTo(Uses.T(sim) + sim.Config.Game.Township.LandValue.SlowSaleSeconds + 3600);
                Assert.That(sim.State.Land.Parcels[parcel].Owned, Is.False, "sold");
                Ok(sim, new NarrowTownPlan(Uses.T(sim), id));
            }
            still.AdvanceTo(Uses.T(sim));
            long gain = sim.State.Ledger.Cash - still.State.Ledger.Cash;
            TestContext.Out.WriteLine("WIDEN loop: " + sim.Config.Game.Map.Parcels[parcel].Tiles.Count + " acre(s), 6 rounds over " + 6 * sim.Config.Game.Township.LandValue.SlowSaleSeconds / 86400 + " days, cash gained " + gain / Money.Coin);
            Assert.That(gain, Is.LessThanOrEqualTo(0));
        }
    }
}
