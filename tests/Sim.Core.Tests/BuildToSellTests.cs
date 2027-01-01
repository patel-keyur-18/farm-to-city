using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>Build to sell (spec 038 §3.5, G9, G10, AC-11, AC-16).</summary>
    public class BuildToSellTests
    {
        private static void Families(Simulation sim, int n) { typeof(TownshipState).GetProperty("TurnedAway").GetSetMethod(true).Invoke(sim.State.Township, new object[] { n }); }

        /// <summary>A Town with your firm open and the parcel e1 bought, zoned and ready for a house.</summary>
        internal static (Simulation Sim, int Tile) Ready()
        {
            Simulation sim = Uses.Town();
            FirmKit.Open(sim);
            Ok(sim, new BuyParcel(sim.State.Clock.SimTime, "e1"));
            int tile = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("e1")].Tiles[0];
            Uses.Zoned(sim, tile, Zone.Residential);
            return (sim, tile);
        }

        /// <summary>The house is built to sell and finished (its works completed at once).</summary>
        private static Building Built(Simulation sim, int tile)
        {
            CommandResult r = sim.Execute(new BuildToSell(sim.State.Clock.SimTime, tile));
            Assert.That(r.Accepted, Is.True, r.Reason.ToString());
            foreach (BuildProject p in ConstructionRules.Projects(sim).ToList())
            {
                if (p.Working) sim.CompleteJob(sim.State.Jobs.Find(p.JobId));
                else ConstructionRules.Finish(sim, p);
            }
            Building b = sim.State.Land.Buildings.Last(x => x.TileId == tile);
            Assert.That(b.ForSale, Is.True);
            return b;
        }

        private static void ToClose(Simulation sim, int waiting)
        {
            sim.AdvanceTo(TreasuryTests.NextClose(sim) - 1);
            Families(sim, waiting);
            sim.AdvanceTo(sim.State.Clock.SimTime + Hour);
        }

        // AC-11: at the close a waiting family buys the house with its half acre: you receive the price, the family are residents (not your tenants).
        [Test]
        public void Sells()
        {
            (Simulation sim, int tile) = Ready();
            Building b = Built(sim, tile);
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            long cash = sim.State.Ledger.Cash, expected = BuildToSellRules.Price(sim, b);
            ToClose(sim, 1);
            Assert.That((b.Owner, b.ForSale, p.SoldHalves), Is.EqualTo((1, false, 1)));
            Assert.That(b.Builders, Is.True, "a resident's house: no rent to you");
            Assert.That(TownshipRules.State(sim).TurnedAway, Is.LessThanOrEqualTo(1), "that family is housed");
            JournalEntry sale = sim.State.Ledger.Entries.Single(e => e.DescriptionKey == "ledger.sellHouse");
            long received = sale.Postings.Single(x => x.Account == Account.Cash).Amount;
            Assert.That(received, Is.InRange(expected * 9 / 10, expected * 11 / 10), "the price read at the sale, within what land value moves at the close");
            Assert.That(sale.Postings.Any(x => x.Account == Account.GainOnAssetSales), Is.True, "the margin is a gain on the sale");
            Assert.That(cash, Is.GreaterThan(0));
        }

        // AC-11: the house and half acre leave your books; the difference is the gain; both ledgers reconcile and land at cost matches the parcels.
        [Test]
        public void Books()
        {
            (Simulation sim, int tile) = Ready();
            Building b = Built(sim, tile);
            long landBefore = sim.State.Ledger.Balance(Account.Land);
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            long basis = p.CostBasis;
            long price = BuildToSellRules.Price(sim, b);
            ToClose(sim, 1);
            Assert.That(p.CostBasis, Is.EqualTo(basis - basis / (2 * sim.Config.Game.Map.Parcels[p.Id].Tiles.Count)), "half the acre's book value left");
            Assert.That(sim.State.Ledger.Balance(Account.Land), Is.EqualTo(sim.State.Land.Parcels.Where(x => x.Owned).Sum(x => x.CostBasis)), "land at cost still matches the parcels");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(landBefore - sim.State.Ledger.Balance(Account.Land), Is.GreaterThan(0));
            Assert.That(price, Is.GreaterThan(0));
        }

        // AC-11: never on the inherited land, and not without an open firm.
        [Test]
        public void Protected()
        {
            (Simulation sim, int tile) = Ready();
            int inherited = sim.Config.Game.Map.Parcels[sim.Config.Game.Start.InheritedParcels[0]].Tiles[0];
            Assert.That(sim.Execute(new BuildToSell(sim.State.Clock.SimTime, inherited)).Reason, Is.EqualTo(RejectReason.Protected));
            Simulation none = Uses.Town();
            Ok(none, new BuyParcel(none.State.Clock.SimTime, "e1"));
            Assert.That(none.Execute(new BuildToSell(none.State.Clock.SimTime, none.Config.Game.Map.Parcels[none.Config.Game.Map.IndexOfParcel("e1")].Tiles[0])).Reason, Is.EqualTo(RejectReason.NoFirm));
        }

        // AC-11: with nobody waiting the house stays for sale; Let it instead makes it your rental.
        [Test]
        public void Unsold()
        {
            (Simulation sim, int tile) = Ready();
            Building b = Built(sim, tile);
            ToClose(sim, 0);
            Assert.That((b.ForSale, b.Owner), Is.EqualTo((true, 0)), "it waits, your money tied in it");
            Ok(sim, new LetToSell(sim.State.Clock.SimTime, b.Id));
            Assert.That((b.ForSale, b.Owner), Is.EqualTo((false, 0)), "your rental now");
            ToClose(sim, 3);
            Assert.That(b.Owner, Is.EqualTo(0), "a let house is never sold");
        }

        // Sprint 51, A2: a house for sale is nobody's free home, so no new family rents it before it sells; let instead, it is free.
        [Test]
        public void NobodyRentsIt()
        {
            (Simulation sim, int tile) = Ready();
            Building b = Built(sim, tile);
            Assert.That(FlatRules.FreeFlat(sim, b), Is.EqualTo(-1), "for sale");
            Ok(sim, new LetToSell(sim.State.Clock.SimTime, b.Id));
            Assert.That(FlatRules.FreeFlat(sim, b), Is.GreaterThanOrEqualTo(0), "let");
        }

        // Sprint 51, A2: a town saved with a family already in a house for sale keeps the family: the house is let, never sold under them.
        [Test]
        public void SavedWithATenant()
        {
            (Simulation sim, int tile) = Ready();
            Building b = Built(sim, tile);
            var x = new Sim.Core.People.Household { Id = 900001, HomeId = b.Id };
            sim.State.Citizens.Households.Add(x);
            BuildToSellRules.Close(sim);
            Assert.That((b.ForSale, b.Owner), Is.EqualTo((false, 0)));
        }

        // AC-16: a parcel with a sold house is priced, sold and booked for the rest only; the family keeps their house.
        [Test]
        public void RestOfParcel()
        {
            (Simulation sim, int tile) = Ready();
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            long whole = LandRules.ParcelPrice(sim, p);
            Building b = Built(sim, tile);
            ToClose(sim, 1);
            int halves = 2 * sim.Config.Game.Map.Parcels[p.Id].Tiles.Count;
            Assert.That(LandRules.ParcelPrice(sim, p), Is.LessThan(whole), "priced without the sold half acre");
            long rest = LandRules.ParcelPrice(sim, p), basis = p.CostBasis;
            CommandResult sold = sim.Execute(new SellParcel(sim.State.Clock.SimTime, "e1"));
            Assert.That(sold.Accepted, Is.True, sold.Reason.ToString());
            Assert.That(sim.State.Land.Buildings.Contains(b), Is.True, "the family keeps their house");
            Assert.That((b.Owner, b.Cost), Is.EqualTo((1, 0L)));
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(halves, Is.GreaterThan(1));
            Assert.That(rest, Is.GreaterThan(0));
            Assert.That(basis, Is.GreaterThan(0));
        }

        // Save schema 32: the house for sale and the sold half acre survive a save and a load.
        [Test]
        public void SavesAndLoads()
        {
            (Simulation sim, int tile) = Ready();
            Building b = Built(sim, tile);
            ToClose(sim, 1);
            ulong hash = sim.State.ComputeHash();
            Sim.Core.Saves.LoadResult r = Sim.Core.Saves.SaveCodec.Read(Sim.Core.Saves.SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(Sim.Core.Saves.SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(hash));
            Assert.That(r.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId].SoldHalves, Is.EqualTo(1));
            Assert.That(b.Owner, Is.EqualTo(1));
        }
    }
}
