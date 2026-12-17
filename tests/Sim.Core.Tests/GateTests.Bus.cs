using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.Core.Town;
using Tools.Balancer;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-307's target (spec 039 §3.6, AC-13): one bus, hired, at the usual fare, in a town a bot played to the Township and on to the Town, roads paved.</summary>
    public partial class GateTests
    {
        private const int BusSeeds = 16;

        [Test]
        public void BusTargets()
        {
            var profits = new double[BusSeeds];
            var riders = new long[BusSeeds];
            double cost = 0, price = 0, wear = 0;
            for (int i = 0; i < BusSeeds; i++)
            {
                Simulation sim = null;
                Economy.RunBot(LiveTownship(), new TownshipBot(false), 80, (ulong)(i + 1), s => sim = s);
                sim.State.Era.Current = BusinessRules.Defs(sim).Types.First(t => t.IsBus).Era; // the Town unlock itself is US-104's
                // The bot's own acres are all in use: hand it one more empty field for the office.
                foreach (Tile t in sim.State.Land.Tiles)
                    if (t.Terrain.ToString() == "Farm" && !sim.State.Land.Parcels[t.ParcelId].Owned) { sim.State.Land.Parcels[t.ParcelId].Owned = true; if (BusinessRules.Place(sim, t.Id) == RejectReason.None) break; }
                Business.Business b = BusKit.Open(sim);
                TruckKit.PaveAll(sim);
                TruckKit.FreshSeason(sim);
                int skip = b.Reports.Count;
                PlayDays(sim, 16, d => { sim.State.Township.Events.Effects.Clear(); TruckKit.PaveAll(sim); });
                GrowthReconciles(sim);
                double index = sim.State.Market.PriceIndex.RoundToLong() == 0 ? 1 : (sim.State.Market.PriceIndex * Maths.Fixed.FromInt(1000)).RoundToLong() / 1000.0;
                profits[i] = b.Reports.Skip(skip + 1).Average(r => (double)BusinessBooks.NetProfit(r)) / Coin / index; // year-0 coins: the bot town has seen years of prices
                riders[i] = BusRules.Demand(sim, b.Bus.Roads).Total;
                cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, 0) / (double)Coin / index;
                price = Market.MarketRules.Indexed(sim, BusinessRules.TypeOf(sim, b).EquipmentValue) / (double)Coin / index;
                wear = price / BusinessRules.TypeOf(sim, b).EquipmentLifeSeasons;
            }
            double median = profits.OrderBy(p => p).ElementAt(BusSeeds / 2);
            TestContext.Out.WriteLine("BUS profit a season median " + median.ToString("0") + ", min " + profits.Min().ToString("0") + ", max " + profits.Max().ToString("0")
                + "; riders wanting a day " + riders.Min() + " to " + riders.Max() + "; cost " + cost.ToString("0") + ", the bus's cash payback " + (price / (median + wear)).ToString("0.0"));
            Assert.That(median, Is.InRange(5_000.0, 12_000.0));
            Assert.That(price / (median + wear), Is.InRange(10.0, 18.0), "the bus's own payback, as the truck's (spec 039 §3.6)");
        }

        // AC-13 (§9): skipping road upkeep is never cheaper than paying it. A town with a mill and a bus, six roads paved, over four seasons: kept up, against one step of wear a season
        // (paved, worn, potholed, gravel). What the mill and the bus lose is more than the upkeep and renewals saved.
        [TestCase(1)] // a small mill (0) loses 28,000 against 38,000 saved and about breaks even with the farm's dearer carting: accepted (owner, 2026-12-16, ADR 0241)
        [TestCase(2)]
        public void SkippingUpkeepCostsMore(int size)
        {
            double Play(bool kept, out double roadBill)
            {
                Simulation sim = Uses.Town(1);
                Business.Business mill = RiceMill.Open(sim, size), bus = BusKit.Open(sim);
                TruckKit.PaveAll(sim);
                TruckKit.FreshSeason(sim);
                int millSkip = mill.Reports.Count, busSkip = bus.Reports.Count, season = sim.Clock.DaysPerSeason;
                Ok(sim, new SetBusRoads(sim.State.Clock.SimTime, 1 << BusKit.Road(sim, "village_lane") | 1 << BusKit.Road(sim, "estate_road") | 1 | 1 << BusKit.Road(sim, "farm_road")));
                PlayDays(sim, 4 * season, d =>
                {
                    sim.State.Township.Events.Effects.Clear();
                    TruckKit.PaveAll(sim);
                    if (!kept) for (int i = 0; i < RoadWayRules.Count(sim); i++) RoadWayRules.Of(sim, i).Condition = System.Math.Min(3, d / season);
                });
                long upkeep = 0, renewals = 0;
                for (int i = 0; i < RoadWayRules.Count(sim); i++) { upkeep += RoadWayRules.Upkeep(sim, i); renewals += RoadWayRules.RenewalCost(sim, i); }
                roadBill = 4 * (upkeep + renewals / (double)RoadWayRules.Def(sim).RenewalSeasons) / Coin;
                return (mill.Reports.Skip(millSkip + 1).Sum(r => BusinessBooks.NetProfit(r)) + bus.Reports.Skip(busSkip + 1).Sum(r => BusinessBooks.NetProfit(r))) / (double)Coin;
            }
            double keptUp = Play(true, out double bill), neglected = Play(false, out _);
            TestContext.Out.WriteLine("ROADS size " + size + " four seasons: mill and bus " + keptUp.ToString("0") + " kept up, " + neglected.ToString("0") + " neglected; lost " + (keptUp - neglected).ToString("0") + " against " + bill.ToString("0") + " saved");
            Assert.That(keptUp - neglected, Is.GreaterThan(bill));
        }
    }
}
