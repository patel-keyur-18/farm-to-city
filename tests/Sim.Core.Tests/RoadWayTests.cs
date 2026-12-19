using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.Core.Time;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>The six roads (spec 039 §3.1–§3.3, US-306): petition, building, upkeep, renewal, wear, repair and what a condition changes.</summary>
    public class RoadWayTests
    {
        private const int Main = 0, Lane = 1, Farm = 2, West = 3, East = 4, Estate = 5;

        private static Simulation Start(bool town = true, long treasuryCoins = 3_000_000)
        {
            Simulation sim = town ? Uses.Town() : Uses.Township();
            if (town) sim.State.Township.Politics.NextPoll = long.MaxValue / 2; // these tests run many days: poll day's code of conduct is not what they test
            if (treasuryCoins > 0) Fund(sim, treasuryCoins * Coin);
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600); // the first hour mends the roads' state
            sim.DrainEvents();
            return sim;
        }

        private static void Fund(Simulation sim, long amount)
        {
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, amount), new Posting(Account.GiftsFromFounder, -amount));
        }

        private static void Drain(Simulation sim)
        {
            long cash = sim.State.Treasury.Cash;
            if (cash > 0) sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Depreciation, cash), new Posting(Account.Cash, -cash));
        }

        private static void Close(Simulation sim) { sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600); }

        /// <summary>Waits until the road is paved (materials from the day's supply, then the hours).</summary>
        private static void Paved(Simulation sim, int road)
        {
            for (int i = 0; i < 400 && RoadWayRules.Of(sim, road).Status != WayStatus.Paved; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * 3600);
            Assert.That(RoadWayRules.Of(sim, road).Status, Is.EqualTo(WayStatus.Paved));
        }

        // AC-7: a household within two acres of a paved road at Potholed or worse joins *Fix the road* (petition topic 8); Worn raises none, and a repair ends the need.
        [Test]
        public void Petitioned()
        {
            Simulation sim = Start();
            RoadsDef d = RoadWayRules.Def(sim);
            for (int i = 0; i < d.Roads.Count; i++) { RoadWayRules.Of(sim, i).Status = WayStatus.Paved; RoadWayRules.Of(sim, i).Condition = (int)RoadCondition.Worn; }
            var house = new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = d.Roads[Lane].Tiles[0] };
            sim.State.Land.Buildings.Add(house);
            Household near = PeopleKit.AddFamily(sim, house.Id, 30, 28);
            Assert.That(RoadWayRules.NeedsFixing(sim, near), Is.False, "worn is the renewal's business, not a petition");
            for (int i = 0; i < d.Roads.Count; i++) RoadWayRules.Of(sim, i).Condition = (int)RoadCondition.Potholed;
            Assert.That(RoadWayRules.NeedsFixing(sim, near), Is.True, "a household beside a potholed road");
            Assert.That(PetitionRules.Needs(sim, PetitionRules.Def(sim), PetitionDef.Road, near), Is.True, "topic 8");
            for (int i = 0; i < d.Roads.Count; i++) RoadWayRules.Of(sim, i).Condition = (int)RoadCondition.Paved;
            Assert.That(RoadWayRules.NeedsFixing(sim, near), Is.False, "a repair ends the need");
            for (int i = 0; i < d.Roads.Count; i++) { RoadWayRules.Of(sim, i).Status = WayStatus.Unpaved; RoadWayRules.Of(sim, i).Condition = (int)RoadCondition.Potholed; }
            Assert.That(RoadWayRules.NeedsFixing(sim, near), Is.False, "a dirt road is not a paved road gone bad");
        }

        // AC-1: six roads with the spec's acres, none on the highway; the main road counts open acres only (26 before the Town, 34 after, G9).
        [Test]
        public void Six()
        {
            Simulation sim = Start();
            RoadsDef d = RoadWayRules.Def(sim);
            Assert.That(d.Roads.Select(r => r.Tiles.Count), Is.EqualTo(new[] { 34, 8, 3, 8, 6, 6 }));
            Assert.That(d.Roads.SelectMany(r => r.Tiles).Distinct().Count(), Is.EqualTo(65), "no acre on two roads");
            Assert.That(d.Roads.SelectMany(r => r.Tiles).Any(t => sim.State.Land.Tiles[t].Terrain == Terrain.Highway), Is.False);
            Assert.That(RoadWayRules.OpenAcres(sim, Main), Is.EqualTo(34));
            Simulation township = Start(town: false);
            Assert.That(RoadWayRules.OpenAcres(township, Main), Is.EqualTo(26), "the 8 acres at the map's ends are locked until the Town");
            Assert.That(RoadWayRules.RenewalCost(township, Main), Is.EqualTo(Market.MarketRules.Indexed(township, 20_800 * Coin)));
            Assert.That(RoadWayRules.RenewalCost(sim, Main), Is.EqualTo(Market.MarketRules.Indexed(sim, 27_200 * Coin)));
        }

        // AC-2: a share charges 30% of the paving and builds after 4 days; paying in full starts at once; unbuilt lane sections are charged.
        [Test]
        public void Petition()
        {
            Simulation sim = Start();
            long cash = sim.State.Treasury.Cash, paving = RoadWayRules.Quote(sim, Lane).Total;
            Assert.That(RoadWayRules.Quote(sim, Lane).Bricks, Is.EqualTo(1600), "8 acres: 200 bricks and 8 bags an acre");
            Assert.That(RoadWayRules.Quote(sim, Lane).Cement, Is.EqualTo(64));
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, false));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(Money.MulRate(paving, Fixed.Parse("0.30"))), "the council's 30%");
            Assert.That(RoadWayRules.Of(sim, Lane).Status, Is.EqualTo(WayStatus.Sanctioning));
            sim.AdvanceTo(sim.State.Clock.SimTime + 4 * 86400 - 60);
            Assert.That(RoadWayRules.Of(sim, Lane).Status, Is.EqualTo(WayStatus.Sanctioning), "the district takes its 4 days");
            sim.AdvanceTo(sim.State.Clock.SimTime + 120);
            Assert.That(RoadWayRules.Of(sim, Lane).Status, Is.EqualTo(WayStatus.Building));
            Paved(sim, Lane);
            Assert.That(RoadWayRules.Condition(sim, Lane), Is.EqualTo(RoadCondition.Paved));
            Assert.That(RoadWayRules.Of(sim, Lane).RenewalDue, Is.EqualTo(sim.Period + 8));
            Assert.That(sim.PendingEvents.OfType<RoadPaved>().Single().Road, Is.EqualTo(Lane));
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);

            long before = sim.State.Treasury.Cash;
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Farm, true));
            Assert.That(RoadWayRules.Of(sim, Farm).Status, Is.EqualTo(WayStatus.Building), "in full: no wait");
            Assert.That(before - sim.State.Treasury.Cash, Is.EqualTo(RoadWayRules.Quote(sim, Farm).Total));
            Assert.That(sim.Execute(new PaveRoad(sim.State.Clock.SimTime, Farm, true)).Reason, Is.EqualTo(RejectReason.RoadBusy));
            Paved(sim, Farm);
            Assert.That(sim.Execute(new PaveRoad(sim.State.Clock.SimTime, Farm, true)).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            Assert.That(sim.Execute(new PaveRoad(sim.State.Clock.SimTime, Main, true)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "the main road has the link road's petition");

            long beforeWest = sim.State.Treasury.Cash;
            long lanes = RoadWayRules.LaneCost(sim, West);
            Assert.That(lanes, Is.EqualTo(4 * Market.MarketRules.Indexed(sim, 20_000 * Coin)), "the west lane's four sections are charged");
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, West, true));
            Assert.That(beforeWest - sim.State.Treasury.Cash, Is.EqualTo(lanes + RoadWayRules.Quote(sim, West).Total));
            Assert.That(Enumerable.Range(0, 4).All(i => LaneRules.BuiltSection(sim, i)), Is.True, "the sections are built");
        }

        [Test]
        public void PetitionNeedsTheTreasury()
        {
            Simulation sim = Start(treasuryCoins: 0);
            Drain(sim);
            Assert.That(sim.Execute(new PaveRoad(sim.State.Clock.SimTime, Lane, true)).Reason, Is.EqualTo(RejectReason.InsufficientFunds));
            Assert.That(RoadWayRules.Of(sim, Lane).Status, Is.EqualTo(WayStatus.Unpaved), "nothing started");
            long cost = RoadWayRules.Charge(sim, Lane, false);
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, false, cost)); // a gift tops it up in the same tap
            Assert.That(RoadWayRules.Of(sim, Lane).Status, Is.EqualTo(WayStatus.Sanctioning));
        }

        // AC-3: routine upkeep at each close, a renewal every 8 seasons, on the budget a season ahead.
        [Test]
        public void Renewal()
        {
            Simulation sim = Start();
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, true));
            Paved(sim, Lane);
            long due = RoadWayRules.Of(sim, Lane).RenewalDue;
            Assert.That(due, Is.EqualTo(sim.Period + 8));
            sim.DrainEvents();
            Close(sim);
            Assert.That(RoadWayRules.Condition(sim, Lane), Is.EqualTo(RoadCondition.Paved));
            Assert.That(sim.State.Treasury.Ledger.Entries.Any(e => e.Period == sim.Period - 1 && e.Reference == "line:road_village_lane"), Is.True, "upkeep paid at the close");
            Assert.That(RoadWayRules.RenewalOn(sim, Lane), Is.False, "far off");
            while (sim.Period < due - 1) Close(sim);
            Assert.That(RoadWayRules.RenewalOn(sim, Lane), Is.True, "a season ahead it is on the budget");
            Assert.That(TreasuryRules.Needs(sim, 3), Is.GreaterThanOrEqualTo(RoadWayRules.RenewalCost(sim, Lane)));
            sim.DrainEvents();
            Close(sim);
            Assert.That(sim.PendingEvents.OfType<RoadRenewed>().Any(x => x.Road == Lane), Is.True);
            Assert.That(RoadWayRules.Of(sim, Lane).RenewalDue, Is.EqualTo(sim.Period + 8), "the clock restarts");
            Assert.That(RoadWayRules.RenewalOn(sim, Lane), Is.False);
        }

        /// <summary>The Roads department's lines for one close, with the given road's lines unpaid (or paid in full).</summary>
        private static void AtClose(Simulation sim, bool pay, out long[] amounts, out long[] paid)
        {
            TreasuryDef d = TreasuryRules.Def(sim);
            amounts = new long[d.Lines.Count];
            paid = new long[d.Lines.Count];
            for (int i = 0; i < d.Lines.Count; i++)
            {
                if (!TreasuryRules.LineActive(sim, d.Lines[i])) continue;
                amounts[i] = TreasuryRules.LineAmount(sim, d.Lines[i]);
                paid[i] = pay ? amounts[i] : 0;
            }
            RoadWayRules.AtClose(sim, amounts, paid);
        }

        // AC-4: unpaid, a road drops a step a close, never below gravel.
        [Test]
        public void Wear()
        {
            Simulation sim = Start();
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, true));
            Paved(sim, Lane);
            sim.DrainEvents();
            var steps = new System.Collections.Generic.List<RoadCondition>();
            for (int i = 0; i < 5; i++)
            {
                AtClose(sim, false, out _, out _);
                steps.Add(RoadWayRules.Condition(sim, Lane));
            }
            Assert.That(steps, Is.EqualTo(new[] { RoadCondition.Worn, RoadCondition.Potholed, RoadCondition.Gravel, RoadCondition.Gravel, RoadCondition.Gravel }), "one step a close, never below gravel");
            Assert.That(sim.PendingEvents.OfType<RoadWorn>().Count(x => x.Road == Lane), Is.EqualTo(3));
            Assert.That(sim.PendingEvents.OfType<RoadWorn>().First(x => x.Road == Lane).Why, Is.EqualTo(1), "upkeep");
            AtClose(sim, true, out _, out _);
            Assert.That(RoadWayRules.Condition(sim, Lane), Is.EqualTo(RoadCondition.Gravel), "paid upkeep does not mend it: repair or the renewal does");
        }

        // AC-4: a close that falls while you are away holds the step (one at most, however many closes); it lands at your return; a close that paid cancels it.
        [Test]
        public void HeldWhileAway()
        {
            Simulation sim = Start();
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, true));
            Paved(sim, Lane);
            sim.DrainEvents();
            sim.State.Clock.IsAway = true;
            for (int i = 0; i < 3; i++) AtClose(sim, false, out _, out _); // three closes missed
            sim.State.Clock.IsAway = false;
            Assert.That(RoadWayRules.Condition(sim, Lane), Is.EqualTo(RoadCondition.Paved), "nothing wears while you are away");
            Assert.That(RoadWayRules.Of(sim, Lane).Held, Is.True);
            RoadWayRules.OnReturn(sim);
            Assert.That(RoadWayRules.Condition(sim, Lane), Is.EqualTo(RoadCondition.Worn), "one step lands at your return, not three");
            WornEvent(sim, held: true);
            RoadWayRules.OnReturn(sim);
            Assert.That(RoadWayRules.Condition(sim, Lane), Is.EqualTo(RoadCondition.Worn), "and only once");

            sim.State.Clock.IsAway = true;
            AtClose(sim, false, out _, out _);
            AtClose(sim, true, out _, out _); // a later close paid what was owed
            sim.State.Clock.IsAway = false;
            Assert.That(RoadWayRules.Of(sim, Lane).Held, Is.False, "cancelled");
            RoadWayRules.OnReturn(sim);
            Assert.That(RoadWayRules.Condition(sim, Lane), Is.EqualTo(RoadCondition.Worn));
        }

        private static void WornEvent(Simulation sim, bool held)
        {
            Assert.That(sim.PendingEvents.OfType<RoadWorn>().Any(x => x.Road == Lane && x.Held == held), Is.True);
        }

        [Test]
        public void HeldStepCancelledByAPaidClose()
        {
            Simulation sim = Start();
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, true));
            Paved(sim, Lane);
            RoadWayState w = RoadWayRules.Of(sim, Lane);
            w.Held = true; w.HeldWhy = 1; // a step held from an earlier close away
            Close(sim); // a live close with the town's cash: upkeep is paid
            Assert.That((w.Held, w.Condition), Is.EqualTo((false, 0)), "paid: the held step is gone");
        }

        // AC-5: Repair now pays the renewal, takes 24 hours, restores Paved and restarts the clock.
        [Test]
        public void Repair()
        {
            Simulation sim = Start();
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, true));
            Paved(sim, Lane);
            Assert.That(sim.Execute(new RepairRoad(sim.State.Clock.SimTime, Lane)).Reason, Is.EqualTo(RejectReason.NotWorn));
            RoadWayRules.Of(sim, Lane).Condition = (int)RoadCondition.Potholed;
            long cash = sim.State.Treasury.Cash, cost = RoadWayRules.RenewalCost(sim, Lane);
            Ok(sim, new RepairRoad(sim.State.Clock.SimTime, Lane));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(cost));
            Assert.That(RoadWayRules.Of(sim, Lane).Status, Is.EqualTo(WayStatus.Repairing));
            Assert.That(sim.Execute(new RepairRoad(sim.State.Clock.SimTime, Lane)).Reason, Is.EqualTo(RejectReason.RoadBusy));
            sim.AdvanceTo(sim.State.Clock.SimTime + 24 * 3600 - 60);
            Assert.That(RoadWayRules.Of(sim, Lane).Status, Is.EqualTo(WayStatus.Repairing));
            sim.AdvanceTo(sim.State.Clock.SimTime + 120);
            Assert.That((RoadWayRules.Of(sim, Lane).Status, RoadWayRules.Condition(sim, Lane)), Is.EqualTo((WayStatus.Paved, RoadCondition.Paved)));
            Assert.That(RoadWayRules.Of(sim, Lane).RenewalDue, Is.EqualTo(sim.Period + 8));
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        // AC-6: what a condition changes; nothing is worse than before on a road never paved.
        [Test]
        public void Effects()
        {
            Simulation sim = Start();
            RoadsDef d = RoadWayRules.Def(sim);
            Fixed[] F(params string[] v) { return v.Select(Fixed.Parse).ToArray(); }
            Assert.That(d.Conditions.Select(c => c.Haulage), Is.EqualTo(F("1", "1.25", "1.5", "2")));
            Assert.That(d.Conditions.Select(c => c.Bus), Is.EqualTo(F("1", "0.85", "0.7", "0.55")));
            Assert.That(d.Conditions.Select(c => c.LandValue), Is.EqualTo(F("0.05", "0.03", "0", "0")));
            Assert.That(d.Conditions.Select(c => c.Trader), Is.EqualTo(F("1", "1.12", "1.25", "1.4")));
            Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Lane, true));
            Paved(sim, Lane);
            Assert.That(RoadWayRules.HaulageFactor(sim, Lane), Is.EqualTo(Fixed.One));
            Assert.That(RoadWayRules.LandValueGain(sim, Lane), Is.EqualTo(Fixed.Parse("0.05")));
            RoadWayRules.Of(sim, Lane).Condition = (int)RoadCondition.Worn;
            Assert.That(RoadWayRules.HaulageFactor(sim, Lane), Is.EqualTo(Fixed.Parse("1.25")));
            Assert.That(RoadWayRules.BusFactor(sim, Lane), Is.EqualTo(Fixed.Parse("0.85")));
            Assert.That(RoadWayRules.LandValueGain(sim, Lane), Is.EqualTo(Fixed.Parse("0.03")));

            // The land value's "surface" part for an acre beside the lane follows the lane's condition.
            MapDef map = sim.Config.Game.Map;
            int lane = d.Roads[Lane].Tiles[0];
            int beside = new[] { map.TileAt(map.X(lane) - 1, map.Y(lane)), map.TileAt(map.X(lane) + 1, map.Y(lane)), map.TileAt(map.X(lane), map.Y(lane) - 1), map.TileAt(map.X(lane), map.Y(lane) + 1) }
                .First(t => t >= 0 && RoadWayRules.OfTile(sim, t) < 0);
            Fixed Surface() { foreach (LandPart p in LandValueRules.Parts(sim, beside)) if (p.Key == "surface") return p.Value; return Fixed.Zero; }
            Assert.That(Surface(), Is.EqualTo(Fixed.Parse("0.03")), "worn");
            RoadWayRules.Of(sim, Lane).Condition = (int)RoadCondition.Potholed;
            Assert.That(Surface(), Is.EqualTo(Fixed.Zero), "potholed adds nothing");
            RoadWayRules.Of(sim, Lane).Condition = (int)RoadCondition.Paved;
            Assert.That(Surface(), Is.EqualTo(Fixed.Parse("0.05")), "paved");
        }

        [Test]
        public void NothingLost()
        {
            Simulation sim = Start();
            Assert.That(RoadWayRules.Paved(sim, Farm), Is.False);
            Assert.That(RoadWayRules.HaulageFactor(sim, Farm), Is.EqualTo(Fixed.FromInt(2)), "a road never paved reads as gravel, as today");
            Assert.That(RoadWayRules.LandValueGain(sim, Farm), Is.EqualTo(Fixed.Zero), "no gain, no loss");
            Assert.That(RoadWayRules.TraderFactor(sim), Is.EqualTo(Fixed.One), "a track's own cost applies until the link road is built");
            Assert.That(RoadRules.TransportPerKg(sim), Is.EqualTo(sim.Config.Game.Market.Region.TransportCostPerKg), "the trader's transport is today's");
        }

        // AC-12 (part): the estate road comes paved with the Town, the main road with the link road; both start their clocks.
        [Test]
        public void ComesPaved()
        {
            Simulation sim = Start();
            Assert.That(RoadWayRules.Of(sim, Estate).Status, Is.EqualTo(WayStatus.Paved), "the district paved it with the estate");
            Assert.That(RoadWayRules.Of(sim, Estate).RenewalDue, Is.GreaterThan(0));
            Assert.That(RoadWayRules.Of(sim, Main).Status, Is.EqualTo(WayStatus.Unpaved), "no link road yet");
            Simulation township = Start(town: false);
            Assert.That(RoadWayRules.Of(township, Estate).Status, Is.EqualTo(WayStatus.Unpaved), "the estate comes with the Town");
        }
    }
}
