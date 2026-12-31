using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>The kit the land-use tests share (US-302, spec 036 §3.2–§3.5).</summary>
    internal static class Uses
    {
        public static Simulation Township(ulong seed = 42)
        {
            Simulation sim = TownshipTests.Start(cohort: true, seed: seed);
            TownshipTests.Families(sim, 2);
            TreasuryTests.Township(sim);
            sim.DrainEvents();
            return sim;
        }

        public static Simulation Town(ulong seed = 42)
        {
            Simulation sim = Township(seed);
            Ok(sim, new DebugNextEra());
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A town of this many people (<see cref="BigTown"/>).</summary>
        public static Simulation City(int people, ulong seed = 42)
        {
            Simulation sim = Town(seed);
            BigTown.Fill(sim, people);
            sim.DrainEvents();
            return sim;
        }

        public static long T(Simulation sim) { return sim.State.Clock.SimTime; }

        public static int Id(Simulation sim, string parcel) { return sim.Config.Game.Map.IndexOfParcel(parcel); }

        public static Parcel P(Simulation sim, string parcel) { return sim.State.Land.Parcels[Id(sim, parcel)]; }

        public static string Name(Simulation sim, int parcelId) { return sim.Config.Game.Map.Parcels[parcelId].Id; }

        public static int Tile(Simulation sim, string parcel) { return sim.Config.Game.Map.Parcels[Id(sim, parcel)].Tiles[0]; }

        /// <summary>Makes a parcel yours without walking the map to it.</summary>
        public static string Own(Simulation sim, string parcel)
        {
            P(sim, parcel).Owned = true;
            return parcel;
        }

        /// <summary>For tests about something else: the tile's parcel is planned and has this use, with no fee and no questions.</summary>
        public static int Zoned(Simulation sim, int tile, Zone use)
        {
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            p.InPlan = true;
            p.Zone = (int)use;
            return tile;
        }

        /// <summary>The first free farm parcel, open to you, that satisfies <paramref name="where"/>.</summary>
        public static string Farm(Simulation sim, System.Func<int, bool> where)
        {
            for (int i = 0; i < sim.State.Land.Parcels.Count; i++)
            {
                Parcel p = sim.State.Land.Parcels[i];
                ParcelDef d = sim.Config.Game.Map.Parcels[i];
                if (p.Owned || !d.ForSale || LandRules.Locked(sim, i) || d.Tiles.Any(t => sim.State.Land.Tiles[t].Terrain != Terrain.Farm)) continue;
                if (where(i)) return d.Id;
            }
            Assert.Fail("no such parcel on the map");
            return null;
        }

        /// <summary>A field well away from every home, so industry may stand on it.</summary>
        public static string Clear(Simulation sim, System.Func<int, bool> where = null)
        {
            return Farm(sim, i => LandUseRules.BufferBlocker(sim, i, Zone.Industrial) < 0 && (where == null || where(i)));
        }

        public static bool[] Built(Simulation sim)
        {
            var built = new bool[sim.State.Land.Tiles.Count];
            foreach (Building b in sim.State.Land.Buildings)
            {
                string id = sim.Config.Game.Buildings[b.Def].Id;
                if (b.TileId >= 0 && (id == "family_house" || id == "hut" || id == "hand_hut" || id == "doctor_quarters")) built[b.TileId] = true;
            }
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Kind == "old_house") built[p.Tile] = true;
            foreach (Tile t in sim.State.Land.Tiles) if (t.Terrain == Terrain.Village) built[t.Id] = true;
            return built;
        }

        public static bool Touches(Simulation sim, int parcel, bool[] marked)
        {
            MapDef map = sim.Config.Game.Map;
            foreach (int t in map.Parcels[parcel].Tiles)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int n = map.TileAt(map.X(t) + dx, map.Y(t) + dy);
                        if (n >= 0 && marked[n]) return true;
                    }
            return false;
        }
    }

    /// <summary>AC-3, AC-5, AC-11.</summary>
    public class TownPlanTests
    {
        [Test]
        public void DrawnAtTownship()
        {
            Simulation before = TownshipTests.Start(cohort: true);
            Assert.That(before.State.Land.Parcels.Any(p => p.InPlan), Is.False, "no plan before the Township");

            Simulation sim = Uses.Township();
            bool[] built = Uses.Built(sim);
            for (int i = 0; i < sim.State.Land.Parcels.Count; i++)
            {
                ParcelDef d = sim.Config.Game.Map.Parcels[i];
                bool way = d.Tiles.All(t => sim.State.Land.Tiles[t].Terrain is Terrain.Road or Terrain.Lane or Terrain.Highway or Terrain.River);
                bool expected = !way && !d.Estate && Uses.Touches(sim, i, built);
                Assert.That(sim.State.Land.Parcels[i].InPlan, Is.EqualTo(expected), d.Id);
            }
        }

        [Test]
        public void OlderTownDrawnAtLoad()
        {
            Simulation sim = Uses.Township();
            var was = sim.State.Land.Parcels.Select(p => p.InPlan).ToArray();
            foreach (Parcel p in sim.State.Land.Parcels) p.InPlan = false;
            Simulation loaded = Simulation.FromState(sim.Config, sim.State);
            Assert.That(loaded.State.Land.Parcels.Select(p => p.InPlan), Is.EqualTo(was));
        }

        [Test]
        public void BuildersOnlyInside()
        {
            Simulation sim = Uses.Township();
            List<int> candidates = ZoningRules.Candidates(sim);
            Assert.That(candidates, Is.Not.Empty);
            Assert.That(candidates.All(i => sim.State.Land.Parcels[i].InPlan), Is.True, "only inside the plan");

            sim.State.Township.TurnedAway = 12;
            long fees = sim.State.Treasury.Ledger.Balance(Account.LandUseFees);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Parcel bought = sim.State.Land.Parcels.Single(p => p.BuilderOwned);
            Assert.That(bought.InPlan, Is.True);
            Assert.That(bought.Zone, Is.EqualTo((int)Zone.Residential));
            long paid = -(sim.State.Treasury.Reports.Last().Balance(Account.LandUseFees) + sim.State.Treasury.Ledger.Balance(Account.LandUseFees)) + fees;
            Assert.That(paid, Is.EqualTo(Money.MulRate(LandRules.ParcelPrice(sim, bought), sim.Config.Game.Town.FeeRate)), "the builder paid 4% of the price");
        }

        [Test]
        public void WidenShare()
        {
            Simulation sim = Uses.Township();
            string id = Uses.Own(sim, Uses.Farm(sim, i => LandUseRules.CanWiden(sim, i) == RejectReason.None));
            Assert.That(sim.Execute(new ZoneParcel(Uses.T(sim), id)).Reason, Is.EqualTo(RejectReason.NotInPlan));
            long value = LandRules.ParcelPrice(sim, Uses.P(sim, id)), share = LandUseRules.YourShare(sim, Uses.Id(sim, id));
            Fixed lv = LandValueRules.Of(sim, Uses.Tile(sim, id));
            Assert.That(share, Is.GreaterThan(0));

            // ADR 0310: the gain on your own land is paid to the town as a betterment charge, so planning it makes no money.
            CashTo(sim, share - 1);
            Assert.That(sim.Execute(new WidenTownPlan(Uses.T(sim), id)).Reason, Is.EqualTo(RejectReason.InsufficientFunds));
            CashTo(sim, share + 1_000 * Money.Coin);
            long cash = sim.State.Ledger.Cash, book = Uses.P(sim, id).CostBasis, fees = sim.State.Treasury.Ledger.Balance(Account.LandUseFees), gifts = sim.State.Treasury.Ledger.Balance(Account.GiftsFromFounder);

            Ok(sim, new WidenTownPlan(Uses.T(sim), id));
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(share), "you pay the gain");
            Assert.That(Uses.P(sim, id).CostBasis - book, Is.EqualTo(share), "part of what the land cost");
            Assert.That(gifts - sim.State.Treasury.Ledger.Balance(Account.GiftsFromFounder), Is.EqualTo(share), "the town is paid, as from you");
            Assert.That(sim.State.Treasury.Ledger.Balance(Account.LandUseFees), Is.EqualTo(fees), "it is not regular income: taking the field out and widening again buys no surplus");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(LandValueRules.Of(sim, Uses.Tile(sim, id)), Is.EqualTo(lv + sim.Config.Game.Town.InPlanValue), "at once");
            Assert.That(LandRules.ParcelPrice(sim, Uses.P(sim, id)) - value, Is.EqualTo(share), "the card's share is the gain");
            Assert.That(sim.DrainEvents().OfType<TownPlanChanged>().Single().YourShare, Is.EqualTo(share));
            Assert.That(sim.Execute(new WidenTownPlan(Uses.T(sim), id)).Reason, Is.EqualTo(RejectReason.AlreadyInPlan));

            Ok(sim, new NarrowTownPlan(Uses.T(sim), id));
            Assert.That(LandRules.ParcelPrice(sim, Uses.P(sim, id)), Is.EqualTo(value));
            string far = Uses.Farm(sim, i => LandUseRules.CanWiden(sim, i) == RejectReason.NotTouchingPlan);
            Assert.That(sim.Execute(new WidenTownPlan(Uses.T(sim), far)).Reason, Is.EqualTo(RejectReason.NotTouchingPlan));
        }
    }

    /// <summary>AC-4, AC-7, AC-9.</summary>
    public class LandUseTests
    {
        [Test]
        public void FeeAndBookValue()
        {
            Simulation sim = Uses.Township();
            Ok(sim, new BuyParcel(Uses.T(sim), "e1"));
            long price = LandRules.ParcelPrice(sim, Uses.P(sim, "e1")), cash = sim.State.Ledger.Cash, basis = Uses.P(sim, "e1").CostBasis;
            long fee = Money.MulRate(price, sim.Config.Game.Town.FeeRate);
            Ok(sim, new ZoneParcel(Uses.T(sim), "e1", Zone.Commercial));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - fee));
            Assert.That(Uses.P(sim, "e1").CostBasis, Is.EqualTo(basis + fee), "part of what the land cost");
            // ADR 0313: your own fee is filed like a gift, never the town's regular income, or changing a field back and forth would buy its surplus.
            Assert.That(-sim.State.Treasury.Ledger.Balance(Account.GiftsFromFounder), Is.EqualTo(fee));
            Assert.That(sim.State.Treasury.Ledger.Balance(Account.LandUseFees), Is.Zero, "builders' fees alone are income");

            long after = sim.State.Ledger.Cash;
            Ok(sim, new ZoneParcel(Uses.T(sim), "e1")); // between town uses: free
            Ok(sim, new UnzoneParcel(Uses.T(sim), "e1"));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(after));
        }

        [Test]
        public void OutsidePlan()
        {
            Simulation sim = Uses.Township();
            string id = Uses.Own(sim, Uses.Farm(sim, i => !sim.State.Land.Parcels[i].InPlan));
            Assert.That(sim.Execute(new ZoneParcel(Uses.T(sim), id, Zone.Residential)).Reason, Is.EqualTo(RejectReason.NotInPlan));
            Assert.That(sim.Execute(new ZoneParcel(Uses.T(sim), id, Zone.Commercial)).Reason, Is.EqualTo(RejectReason.NotInPlan));
            Assert.That(ZoningRules.Candidates(sim), Does.Not.Contain(Uses.Id(sim, id)));
        }

        [Test]
        public void WrongUse()
        {
            Simulation sim = Uses.Township();
            Ok(sim, new BuyParcel(Uses.T(sim), "e1"));
            long t = Uses.T(sim);
            Assert.That(sim.Execute(new FoundBusiness(t, "bakery", Uses.Tile(sim, "e1"), 400_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.WrongUse));
            Assert.That(sim.Execute(new BuildFamilyHouse(t, Uses.Tile(sim, "e1"))).Reason, Is.EqualTo(RejectReason.WrongUse));
            Ok(sim, new ZoneParcel(t, "e1", Zone.Commercial));
            Ok(sim, new FoundBusiness(t, "bakery", Uses.Tile(sim, "e1"), 400_000 * Coin, false));
            Assert.That(sim.Execute(new UnzoneParcel(t, "e1")).Reason, Is.EqualTo(RejectReason.Built), "a bakery stands");
        }

        [Test]
        public void BeforePlan()
        {
            Simulation sim = TownshipTests.Start(cohort: true);
            TownshipTests.Families(sim, 2);
            Ok(sim, new BuyParcel(Uses.T(sim), "e1"));
            Ok(sim, new FoundBusiness(Uses.T(sim), "brick_kiln", Uses.Tile(sim, "e1"), 400_000 * Coin, false));
            TreasuryTests.Township(sim);
            Business.Business kiln = sim.State.Businesses.Businesses.Single();
            Assert.That(LandUseRules.BeforePlan(sim, kiln), Is.True);
            Assert.That(Uses.P(sim, "e1").InPlan, Is.True);
            Assert.That(sim.Execute(new ZoneParcel(Uses.T(sim), "e1")).Reason, Is.EqualTo(RejectReason.Built), "it stays what it is");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(kiln.Status, Is.EqualTo(Business.BusinessStatus.Open), "it keeps working");
            int other = sim.Config.Game.Map.Parcels[Uses.Id(sim, "e1")].Tiles[1];
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "brick_kiln", other, 400_000 * Coin, false)).Accepted, Is.False, "nothing new of the kind there");
        }
    }

    /// <summary>AC-6.</summary>
    public class BufferTests
    {
        [Test]
        public void TouchRule()
        {
            Simulation sim = Uses.Township();
            Ok(sim, new BuyParcel(Uses.T(sim), "e1"));
            int blocker = LandUseRules.BufferBlocker(sim, Uses.Id(sim, "e1"), Zone.Industrial);
            Assert.That(blocker, Is.GreaterThanOrEqualTo(0), "e1 is by the old houses");
            Assert.That(sim.Execute(new ZoneParcel(Uses.T(sim), "e1", Zone.Industrial)).Reason, Is.EqualTo(RejectReason.BufferTouches));

            string clear = Uses.Own(sim, Uses.Clear(sim));
            Ok(sim, new ZoneParcel(Uses.T(sim), clear, Zone.Industrial));
        }

        [Test]
        public void BothWays()
        {
            Simulation sim = Uses.Township();
            string works = Uses.Own(sim, Uses.Clear(sim));
            Ok(sim, new ZoneParcel(Uses.T(sim), works, Zone.Industrial));
            var industrial = new bool[sim.State.Land.Tiles.Count];
            foreach (int t in sim.Config.Game.Map.Parcels[Uses.Id(sim, works)].Tiles) industrial[t] = true;
            string beside = Uses.Own(sim, Uses.Farm(sim, i => Uses.Name(sim, i) != works && Uses.Touches(sim, i, industrial)));
            Uses.P(sim, beside).InPlan = true; // planned, so only the buffer stands in the way
            Assert.That(sim.Execute(new ZoneParcel(Uses.T(sim), beside, Zone.Residential)).Reason, Is.EqualTo(RejectReason.BufferTouches));
            Assert.That(ZoningRules.Candidates(sim), Does.Not.Contain(Uses.Id(sim, beside)), "builders keep off too");
        }

        // A residential parcel partly beside industry: builders count and use only the acres that don't touch it.
        [Test]
        public void BuildersKeepOffTheTouchingAcres()
        {
            Simulation sim = Uses.Township();
            string works = Uses.Own(sim, Uses.Clear(sim));
            Ok(sim, new ZoneParcel(Uses.T(sim), works, Zone.Industrial));
            int mixed = Enumerable.Range(0, sim.State.Land.Parcels.Count).First(i =>
            {
                if (Uses.Name(sim, i) == works) return false;
                List<int> all = ZoningRules.HomeTiles(sim, i);
                int touching = all.Count(t => LandUseRules.TouchesIndustry(sim, t));
                return touching > 0 && touching < all.Count;
            });
            Uses.Zoned(sim, sim.Config.Game.Map.Parcels[mixed].Tiles[0], Zone.Residential);
            List<int> build = ZoningRules.BuildTiles(sim, mixed);
            Assert.That(build.Any(t => LandUseRules.TouchesIndustry(sim, t)), Is.False);
            Assert.That(ZoningRules.Need(sim, mixed), Is.EqualTo(build.Count * 2), "families for the acres they may use");
        }

        // Industry back to homes: the parcel's own acres are not "industry beside it".
        [Test]
        public void OwnAcresNeverBlock()
        {
            Simulation sim = Uses.Township();
            string works = Uses.Own(sim, Uses.Clear(sim, i => sim.Config.Game.Map.Parcels[i].Tiles.Count > 1));
            Ok(sim, new ZoneParcel(Uses.T(sim), works, Zone.Industrial));
            Uses.P(sim, works).InPlan = true;
            Ok(sim, new ZoneParcel(Uses.T(sim), works, Zone.Residential));
        }
    }

    /// <summary>AC-8 (the mill's and the depot's own part close with US-304 and US-161, ADR 0232).</summary>
    public class ReadyPlotTests
    {
        [Test]
        public void Needs()
        {
            Simulation sim = Uses.Township();
            string id = Uses.Own(sim, Uses.Clear(sim, i => LandUseRules.Missing(sim, i, PlotNeed.Water) != PlotNeed.None && LandUseRules.Missing(sim, i, PlotNeed.Road) == PlotNeed.None));
            Ok(sim, new ZoneParcel(Uses.T(sim), id, Zone.Industrial));
            PlotNeed missing = LandUseRules.Missing(sim, Uses.Id(sim, id), PlotNeed.Road | PlotNeed.Power | PlotNeed.Water);
            Assert.That(missing & PlotNeed.Power, Is.EqualTo(PlotNeed.Power), "no generator or grid yet");
            Assert.That(missing & PlotNeed.Water, Is.EqualTo(PlotNeed.Water));
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "brick_kiln", Uses.Tile(sim, id), 400_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.PlotNotReady));
            Assert.That(LandUseRules.Missing(sim, Uses.Id(sim, id), PlotNeed.None), Is.EqualTo(PlotNeed.None), "a kind that needs nothing");
            sim.State.Land.Buildings.Add(new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Buildings.ToList().FindIndex(b => b.Id == "borewell"), TileId = Uses.Tile(sim, id) });
            Assert.That(LandUseRules.Missing(sim, Uses.Id(sim, id), PlotNeed.Water), Is.EqualTo(PlotNeed.None), "a borewell waters the plot");
            int free = sim.Config.Game.Map.Parcels[Uses.Id(sim, id)].Tiles.Last();
            // The rice and oil mill needs power too (spec 038 §3.3): refused until the town's generator reaches the plot.
            CashTo(sim, 5_000_000 * Coin);
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "rice_oil_mill", free, 3_000_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.PlotNotReady));
            Ok(sim, new FoundBusiness(Uses.T(sim), "brick_kiln", free, 400_000 * Coin, false));
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid;
            string other = Uses.Own(sim, Uses.Clear(sim, i => Uses.Name(sim, i) != id && LandUseRules.Missing(sim, i, PlotNeed.Road) == PlotNeed.None));
            Ok(sim, new ZoneParcel(Uses.T(sim), other, Zone.Industrial));
            sim.State.Land.Buildings.Add(new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Buildings.ToList().FindIndex(b => b.Id == "borewell"), TileId = Uses.Tile(sim, other) });
            Ok(sim, new FoundBusiness(Uses.T(sim), "rice_oil_mill", sim.Config.Game.Map.Parcels[Uses.Id(sim, other)].Tiles.Last(), 3_000_000 * Coin, false));
        }
    }

    /// <summary>AC-10.</summary>
    public class EstateTests
    {
        // ADR 0379: from the Town new industry goes on the estate only; before it, on your own industrial land; what stands there stays and grows.
        [Test]
        public void Only_The_Estate_From_The_Town()
        {
            Simulation sim = Uses.Township();
            CashTo(sim, 20_000_000 * Coin);
            string own = Uses.Own(sim, Uses.Clear(sim, i => sim.Config.Game.Map.Parcels[i].Tiles.Count > 1 && LandUseRules.Missing(sim, i, PlotNeed.Road) == PlotNeed.None));
            Ok(sim, new ZoneParcel(Uses.T(sim), own, Zone.Industrial));
            sim.State.Land.Buildings.Add(new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Buildings.ToList().FindIndex(b => b.Id == "borewell"), TileId = Uses.Tile(sim, own) });
            int[] acres = sim.Config.Game.Map.Parcels[Uses.Id(sim, own)].Tiles.ToArray();
            Assert.That(LandUseRules.EstateOnly(sim), Is.False);
            Ok(sim, new FoundBusiness(Uses.T(sim), "construction_firm", acres[acres.Length - 1], 3_000_000 * Coin, false));
            Business.Business firm = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(firm.ReadyAt + 60);

            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            Assert.That(LandUseRules.EstateOnly(sim), Is.True);
            var types = Business.BusinessRules.Defs(sim).Types;
            foreach (var t in types.Where(t => t.Use == (int)Zone.Industrial))
            {
                foreach (int tile in acres) Assert.That(LandUseRules.CanFound(sim, t, tile), Is.EqualTo(RejectReason.EstateOnly), t.Id);
                Assert.That(LandUseRules.CanFound(sim, t, Uses.Tile(sim, "est1")), Is.EqualTo(RejectReason.None).Or.EqualTo(RejectReason.PlotNotReady), t.Id);
            }
            string field = Uses.Own(sim, Uses.Clear(sim, i => Uses.Name(sim, i) != own));
            Assert.That(sim.Execute(new ZoneParcel(Uses.T(sim), field, Zone.Industrial)).Reason, Is.EqualTo(RejectReason.EstateOnly));
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "truck_company", Uses.Tile(sim, field), 3_000_000 * Coin, false)).Accepted, Is.False);
            // What stands there works on and is made larger where it is.
            Assert.That((firm.Status, LandUseRules.BeforePlan(sim, firm)), Is.EqualTo((Business.BusinessStatus.Open, false)));
            Ok(sim, new EnlargeBusiness(Uses.T(sim), firm.Id, 1));
            // And on the estate a leased plot takes it.
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est1"));
            Ok(sim, new FoundBusiness(Uses.T(sim), "truck_company", Uses.Tile(sim, "est1"), 3_000_000 * Coin, false));
        }

        [Test]
        public void Lease()
        {
            Assert.That(Uses.Township().Execute(new LeaseEstatePlot(Uses.T(Uses.Township()), "est1")).Reason, Is.EqualTo(RejectReason.LandClosed), "the district opens it at the Town");

            Simulation sim = Uses.Town();
            long rent = LandUseRules.PlotRent(sim, Uses.Id(sim, "est1")), cash = sim.State.Ledger.Cash;
            Assert.That(rent, Is.EqualTo(Money.MulRate(LandRules.ParcelPrice(sim, Uses.P(sim, "est1")), sim.Config.Game.Town.LeaseYield)));
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est1"));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - rent), "the first season upfront");
            Assert.That(sim.Execute(new BuyEstatePlot(Uses.T(sim), "est1")).Reason, Is.EqualTo(RejectReason.EstatePlotTaken));

            sim.DrainEvents();
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.plotRent"), Is.EqualTo(2), "and again at the close");

            Ok(sim, new EndEstateLease(Uses.T(sim), "est1"));
            Assert.That(Uses.P(sim, "est1").EstateLease, Is.EqualTo((int)LeaseStatus.Ending), "ends at a close");
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "brick_kiln", Uses.Tile(sim, "est1"), 400_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.NotOwned), "not on a lease given up");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(Uses.P(sim, "est1").EstateLease, Is.EqualTo(0));
        }

        // A business on a leased plot pays the plot's rent from its own books, like a pitch's.
        [Test]
        public void RentInTheBusinessBooks()
        {
            Simulation sim = Uses.Town();
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est1"));
            Ok(sim, new FoundBusiness(Uses.T(sim), "brick_kiln", Uses.Tile(sim, "est1"), 400_000 * Coin, false));
            int yours = sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.plotRent");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(sim.State.Businesses.Businesses.Single().Ledger.Entries.Count(e => e.DescriptionKey == "ledger.plotRent"), Is.EqualTo(1));
            Assert.That(sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.plotRent"), Is.EqualTo(yours), "not from your own");
        }

        [Test]
        public void OwnedPlot_StrandsNothing()
        {
            Simulation sim = Uses.Town();
            Ok(sim, new BuyEstatePlot(Uses.T(sim), "est1"));
            string field = Uses.Farm(sim, i => sim.Execute(new BuyParcel(Uses.T(sim), Uses.Name(sim, i), null)).Accepted);
            Ok(sim, new SellParcel(Uses.T(sim), field));
            Ok(sim, new SellParcel(Uses.T(sim), "est1"));
        }

        [Test]
        public void Ready()
        {
            Simulation sim = Uses.Town();
            List<string> plots = sim.Config.Game.Map.Parcels.Where(p => p.Estate).Select(p => p.Id).ToList();
            Assert.That(plots, Has.Count.EqualTo(6));
            foreach (string plot in plots)
                Assert.That(LandUseRules.Missing(sim, Uses.Id(sim, plot), PlotNeed.Road | PlotNeed.Power | PlotNeed.Water), Is.EqualTo(PlotNeed.None), plot);

            Ok(sim, new BuyEstatePlot(Uses.T(sim), "est1"));
            Ok(sim, new FoundBusiness(Uses.T(sim), "brick_kiln", Uses.Tile(sim, "est1"), 400_000 * Coin, false));
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "bakery", sim.Config.Game.Map.Parcels[Uses.Id(sim, "est1")].Tiles[1], 400_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.WrongUse));
        }
    }
}
