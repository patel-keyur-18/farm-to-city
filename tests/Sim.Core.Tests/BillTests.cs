using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-341 (spec 045, ADR 0337): the families pay the town their electricity and water, never the player.</summary>
    public class BillTests
    {
        private const long Coin = 100;

        /// <summary>A Town whose twelve families each have a house of their own: <paramref name="dry"/> of them past the pond and wells.</summary>
        internal static Simulation Start(int dry = 3, System.Func<string, string, string> edit = null)
        {
            Simulation sim = PoliceTests.Start(edit);
            LandState land = sim.State.Land;
            var far = land.Tiles.Where(t => t.Terrain == Terrain.Farm && !LandValueRules.PondOrWell(sim, t.Id)).Select(t => t.Id).ToList();
            var near = land.Tiles.Where(t => t.Terrain == Terrain.Farm && LandValueRules.PondOrWell(sim, t.Id)).Select(t => t.Id).ToList();
            int k = 0;
            foreach (Household x in sim.State.Citizens.Households)
            {
                var b = new Building { Id = land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = k < dry ? far[k] : near[k % near.Count] };
                k++;
                land.Buildings.Add(b);
                x.HomeId = b.Id;
            }
            return sim;
        }

        /// <summary>Every family has <paramref name="left"/> coins left after its basics and sets its bills aside from that.</summary>
        private static void Rebudget(Simulation sim, long left = 1000)
        {
            foreach (Household x in sim.State.Citizens.Households) { x.Saved = 0; x.Leisure = BillRules.SetAside(sim, x, left * Coin); }
        }

        private static long InBooks(Simulation sim, Account a) { return -sim.State.Treasury.Reports.Last().Balance(a); }

        // AC-1, AC-3: every family the grid reaches pays from what it set aside; the town gets exactly that, and nothing is yours.
        [Test]
        public void Electricity()
        {
            Simulation sim = Start();
            LadderTests.Build(sim, "grid_connection");
            Rebudget(sim);
            long price = BillRules.PowerPrice(sim);
            var homes = sim.State.Citizens.Households;
            Assert.That(price, Is.EqualTo(Sim.Core.Market.MarketRules.Indexed(sim, 100 * Coin)));
            Assert.That(homes.All(x => x.PowerBill <= price && x.WaterBill == 0), Is.True, "no tower: no water bill");
            Assert.That(homes.Any(x => x.PowerBill == price), Is.True);
            BillRules.Bills b = BillRules.Expected(sim);
            Assert.That(b.PowerPaid + b.PowerLetOff, Is.EqualTo(homes.Count + CohortRules.Households(sim)), "yours and the old village, each once");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 1);
            Assert.That(InBooks(sim, Account.ElectricityBills), Is.GreaterThan(0));
            Assert.That(InBooks(sim, Account.WaterBills), Is.Zero);
            Assert.That(sim.State.Ledger.Entries.Any(e => e.DescriptionKey.StartsWith("ledger.townPower") || e.DescriptionKey.StartsWith("ledger.townWater")), Is.False, "never in your books");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        // AC-3: rents are the same with the bills and without them.
        [Test]
        public void NeverYours()
        {
            Simulation with = Start(), without = Start(edit: (f, j) => f == "township.json" ? j.Replace("\"electricityBill\": 100, \"waterBill\": 100", "\"electricityBill\": 0, \"waterBill\": 0") : j);
            foreach (Simulation sim in new[] { with, without })
            {
                LadderTests.Build(sim, "grid_connection");
                foreach (Household x in sim.State.Citizens.Households) HouseholdRules.SetBudget(sim, x);
            }
            Assert.That(with.State.Citizens.Households.Select(x => x.Rent), Is.EqualTo(without.State.Citizens.Households.Select(x => x.Rent)));
            Assert.That(with.State.Ledger.Cash, Is.EqualTo(without.State.Ledger.Cash));
            Assert.That(with.State.Citizens.Households.Select(x => x.Food), Is.EqualTo(without.State.Citizens.Households.Select(x => x.Food)), "food comes first");
        }

        // AC-2 (G1): a tower bills only the homes past the pond and wells; a treatment plant everybody, the old village too.
        [Test]
        public void Water()
        {
            Simulation sim = Start(dry: 3);
            LadderTests.Build(sim, "water_tower");
            Rebudget(sim);
            foreach (Household x in sim.State.Citizens.Households)
            {
                BillRules.Due(sim, x, out _, out long water);
                bool near = LandValueRules.PondOrWell(sim, sim.State.Land.Buildings.Find(b => b.Id == x.HomeId).TileId);
                Assert.That(water > 0, Is.EqualTo(!near));
            }
            Assert.That(BillRules.Expected(sim).WaterPaid + BillRules.Expected(sim).WaterLetOff, Is.EqualTo(3));
            LadderTests.Build(sim, "grid_connection");
            LadderTests.Build(sim, "water_treatment");
            Rebudget(sim);
            BillRules.Bills b = BillRules.Expected(sim);
            Assert.That(b.WaterPaid + b.WaterLetOff, Is.EqualTo(sim.State.Citizens.Households.Count + CohortRules.Households(sim)));
        }

        // AC-4 (G3): short of money a family pays what is left, then nothing is owed; its rent and food are untouched.
        [Test]
        public void LetOff()
        {
            Simulation sim = Start();
            LadderTests.Build(sim, "grid_connection");
            Household x = sim.State.Citizens.Households[0];
            long price = BillRules.PowerPrice(sim);
            Assert.That(BillRules.SetAside(sim, x, 60 * Coin), Is.Zero);
            Assert.That((x.PowerBill, x.WaterBill), Is.EqualTo((60 * Coin, 0L)));
            Assert.That(BillRules.SetAside(sim, x, price + 5), Is.EqualTo(5));
            BillRules.SetAside(sim, x, 0);
            Assert.That(x.PowerBill, Is.Zero);
            int off = BillRules.Expected(sim).PowerLetOff;
            x.Leisure = 500 * Coin; // the grid came after its budget: billed from the next season, not let off
            Assert.That(BillRules.Expected(sim).PowerLetOff, Is.EqualTo(off - 1));
            x.Leisure = 0;
            int behind = x.RentBehind;
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 1);
            Assert.That(x.RentBehind, Is.EqualTo(behind));
        }

        // AC-5: a service that has stopped bills nothing and the money set aside is saved; a weaker one bills less.
        [Test]
        public void Strength()
        {
            Simulation sim = Start();
            LadderTests.Build(sim, "grid_connection");
            Rebudget(sim);
            Household x = sim.State.Citizens.Households.First(h => h.PowerBill > 0);
            RepairRules.Of(sim, RepairRules.Grid).Step = 1;
            BillRules.Due(sim, x, out long worn, out _);
            Assert.That(worn, Is.EqualTo(Money.MulRate(BillRules.PowerPrice(sim), Fixed.Parse("0.75"))));
            RepairRules.Of(sim, RepairRules.Grid).Step = 0;
            sim.State.Treasury.Condition[5] = Fixed.Parse("0.4"); // Utilities under its floor: the grid stops
            long saved = x.Savings, aside = x.PowerBill;
            BillRules.Collect(sim);
            Assert.That(x.Savings, Is.EqualTo(saved + aside));
            Assert.That(sim.State.Treasury.Ledger.Balance(Account.ElectricityBills), Is.Zero);
        }

        // AC-6: the bills are in the town's season income, its own income and the card of what isn't built yet.
        [Test]
        public void Treasury()
        {
            Simulation sim = Start();
            Rebudget(sim);
            UtilityRules.Guard(sim, "grid_connection", out long added, out _);
            Assert.That(BillRules.WouldBring(sim, UtilityDef.Grid), Is.GreaterThan(added), "the grid more than pays for itself");
            Assert.That(BillRules.WouldBring(sim, UtilityDef.Tower), Is.InRange(1, 3 * BillRules.WaterPrice(sim)));
            Assert.That(BillRules.WouldBring(sim, UtilityDef.Drains), Is.Zero);
            LadderTests.Build(sim, "grid_connection");
            Rebudget(sim);
            TreasuryRules.SeasonIncome r = TreasuryRules.Income(sim);
            Assert.That(r.Bills.Total, Is.EqualTo(BillRules.Expected(sim).Total).And.GreaterThan(0));
            Assert.That(r.Total, Is.GreaterThanOrEqualTo(r.Bills.Total));
            Assert.That(BillRules.WouldBring(sim, UtilityDef.Generator), Is.Zero, "the grid is there already");
        }
    }
}
