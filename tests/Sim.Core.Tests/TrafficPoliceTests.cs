using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-366 (ADR 0381): traffic police on a full road: when, where, what they do, what the town pays, and what happens when it can't.</summary>
    public class TrafficPoliceTests
    {
        private const int Main = 0, Lane = 1, Farm = 2, West = 3;

        private static LineDef Line(Simulation sim) { return TreasuryRules.Def(sim).Lines.Single(l => l.Id == "trafficPolice"); }

        private static void Open(Simulation sim) { StationRules.State(sim, StationRules.Police).Status = DistrictBuildStatus.Open; }

        /// <summary>A City with its police station open and the village lane jammed at this many people an acre.</summary>
        internal static Simulation Jam(int anAcre = 64)
        {
            Simulation sim = TrafficTests.City();
            Open(sim);
            TrafficTests.Close(sim, anAcre);
            TrafficTests.Close(sim, anAcre);
            Assert.That((TrafficRules.Step(sim, Lane), TrafficRules.Today(sim, Lane).AnAcre), Is.EqualTo((TrafficRules.Jammed, anAcre)));
            sim.DrainEvents();
            return sim;
        }

        /// <summary>Lorries that keep a road this full until the next close and after it.</summary>
        private static void Keep(Simulation sim, int road, int anAcre)
        {
            TrafficDef d = TrafficRules.Def(sim);
            RoadWayState w = RoadWayRules.Of(sim, road);
            w.Hauled = w.HauledLast = System.Math.Max(0, (long)anAcre * RoadWayRules.OpenAcres(sim, road) - TrafficRules.People(sim)[road] + 4) * d.LoadGrams * sim.Clock.DaysPerSeason / d.LoadPeople;
        }

        // They start at 6:00 the next morning, the road takes a quarter more, and a jam they have room for ends then.
        [Test]
        public void Help()
        {
            Simulation sim = Jam();
            long now = Uses.T(sim), day = ClockDef.SecondsPerDay;
            Ok(sim, new PostTrafficPolice(now, Lane));
            Assert.That(RoadWayRules.Of(sim, Lane).PoliceAt, Is.EqualTo(TrafficPoliceRules.Starts(sim)).And.GreaterThan(now).And.LessThanOrEqualTo(now + day));
            Assert.That(RoadWayRules.Of(sim, Lane).PoliceAt % day, Is.EqualTo(6 * Hour));
            Assert.That((TrafficRules.BusyFrom(sim, Lane), TrafficRules.JammedFrom(sim, Lane), TrafficRules.Step(sim, Lane)), Is.EqualTo((40, 60, TrafficRules.Jammed)), "not before they stand there");
            sim.AdvanceTo(RoadWayRules.Of(sim, Lane).PoliceAt);
            Assert.That((TrafficRules.BusyFrom(sim, Lane), TrafficRules.JammedFrom(sim, Lane), TrafficRules.Step(sim, Lane)), Is.EqualTo((50, 75, TrafficRules.Busy)));
            Assert.That(sim.PendingEvents.OfType<TrafficChanged>().Single(e => e.Road == Lane).Worse, Is.False);
            Assert.That(sim.PendingEvents.OfType<TrafficPoliceChanged>().Select(e => e.How), Is.EqualTo(new[] { TrafficPoliceChange.Posted, TrafficPoliceChange.Started }));

            RoadWayRules.Of(sim, Lane).Avenue = true;
            Assert.That((TrafficRules.BusyFrom(sim, Lane), TrafficRules.JammedFrom(sim, Lane)), Is.EqualTo((100, 150)), "an avenue with them");
            RoadWayRules.Of(sim, Lane).Avenue = false;
            Keep(sim, Lane, 64);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Busy), "and it doesn't jam again while they stand there");
            Ok(sim, new StopTrafficPolice(Uses.T(sim), Lane));
            Assert.That((TrafficRules.JammedFrom(sim, Lane), TrafficRules.Step(sim, Lane)), Is.EqualTo((60, TrafficRules.Busy)), "gone at once; the word waits for the close");
            Keep(sim, Lane, 64);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Jammed));
        }

        // Only from the City, with the station open, on a laid road that needs them and that they are enough for, on two roads at a time.
        [Test]
        public void Where()
        {
            Assert.That(TrafficPoliceRules.CanPost(SolarKit.Town(), Lane), Is.EqualTo(RejectReason.EraLocked));
            Simulation sim = TrafficTests.City();
            TrafficTests.Close(sim, 64);
            Assert.That(sim.Execute(new PostTrafficPolice(Uses.T(sim), Lane)).Reason, Is.EqualTo(RejectReason.NoPoliceStation));
            Open(sim);
            Keep(sim, Farm, 0);
            Assert.That(sim.Execute(new PostTrafficPolice(Uses.T(sim), Farm)).Reason, Is.EqualTo(RejectReason.RoadClear));
            Assert.That(sim.Execute(new PostTrafficPolice(Uses.T(sim), 99)).Reason, Is.EqualTo(RejectReason.InvalidArgument));
            Keep(sim, Lane, 75);
            Assert.That(sim.Execute(new PostTrafficPolice(Uses.T(sim), Lane)).Reason, Is.EqualTo(RejectReason.RoadTooFull), "it would jam with them too: no pay for nothing");
            Keep(sim, Lane, 74);
            Ok(sim, new PostTrafficPolice(Uses.T(sim), Lane));
            Assert.That(sim.Execute(new PostTrafficPolice(Uses.T(sim), Lane)).Reason, Is.EqualTo(RejectReason.AlreadyFilled));
            foreach (int road in new[] { Farm, Main }) Keep(sim, road, 45);
            Ok(sim, new PostTrafficPolice(Uses.T(sim), Farm));
            Assert.That(sim.Execute(new PostTrafficPolice(Uses.T(sim), Main)).Reason, Is.EqualTo(RejectReason.TrafficPoliceBusy));
            Ok(sim, new StopTrafficPolice(Uses.T(sim), Farm));
            Ok(sim, new PostTrafficPolice(Uses.T(sim), Main));
            Assert.That(sim.Execute(new StopTrafficPolice(Uses.T(sim), Farm)).Reason, Is.EqualTo(RejectReason.NoStaff));
        }

        // The town pays at the close for the days they worked: a whole season's fee for a season, a day's for a day, stopped or not.
        [Test]
        public void Pay()
        {
            Simulation sim = Jam();
            long fee = TrafficPoliceRules.Fee(sim), day = ClockDef.SecondsPerDay;
            Assert.That(fee, Is.EqualTo(Sim.Core.Market.MarketRules.Indexed(sim, 6_000 * Coin)));
            Assert.That(TreasuryRules.LineActive(sim, Line(sim)), Is.False);
            long needs = TreasuryRules.Needs(sim, 4);
            Ok(sim, new PostTrafficPolice(Uses.T(sim), Lane)); // the first minutes of a season: they start at 6:00 today
            Assert.That(TrafficPoliceRules.DaysDue(sim), Is.EqualTo(4));
            Assert.That(TreasuryRules.Needs(sim, 4) - needs, Is.EqualTo(fee), "the budget sees it at once");
            sim.AdvanceTo(RoadWayRules.Of(sim, Lane).PoliceAt + day);
            Assert.That(TrafficPoliceRules.Worked(sim, Lane), Is.EqualTo(2));
            Ok(sim, new StopTrafficPolice(Uses.T(sim), Lane));
            Assert.That((TrafficPoliceRules.DaysDue(sim), TreasuryRules.LineAmount(sim, Line(sim))), Is.EqualTo((2, TrafficPoliceRules.For(sim, 2))));
            long paid = Paid(sim);
            Assert.That(paid, Is.EqualTo(TrafficPoliceRules.For(sim, 2)).Within(TrafficPoliceRules.For(sim, 2) / 20), "half a season, at the prices of the close");
            Assert.That((TrafficPoliceRules.DaysDue(sim), RoadWayRules.Of(sim, Lane).PoliceDays), Is.EqualTo((0, 0)), "and no more after it");

            Keep(sim, Lane, 64);
            Ok(sim, new PostTrafficPolice(Uses.T(sim), Lane));
            Paid(sim);
            Assert.That(Paid(sim), Is.EqualTo(TrafficPoliceRules.Fee(sim)).Within(TrafficPoliceRules.Fee(sim) / 20), "a whole season");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        /// <summary>To the next close; what the town paid them there.</summary>
        private static long Paid(Simulation sim)
        {
            sim.State.Township.Events.Waiting.Clear();
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            return sim.State.Treasury.Ledger.Entries.Where(e => e.Reference != null && e.Reference.StartsWith("line:trafficPolice") && e.Period == sim.Period - 1).Sum(e => e.Postings.Where(p => p.Amount > 0).Sum(p => p.Amount));
        }

        // A close that can't pay them in full sends them back to the station; the bell keeps the day.
        [Test]
        public void Unpaid()
        {
            Simulation sim = Jam();
            Ok(sim, new PostTrafficPolice(Uses.T(sim), Lane));
            sim.AdvanceTo(RoadWayRules.Of(sim, Lane).PoliceAt);
            var amounts = new long[TreasuryRules.Def(sim).Lines.Count];
            var paid = new long[amounts.Length];
            int i = TreasuryRules.Def(sim).Lines.ToList().FindIndex(l => l.Id == "trafficPolice");
            amounts[i] = 100; paid[i] = 99;
            sim.DrainEvents();
            TrafficPoliceRules.NotePaid(sim, amounts, paid);
            Assert.That((TrafficPoliceRules.Posted(sim, Lane), RoadWayRules.Of(sim, Lane).PoliceLeft, TrafficRules.JammedFrom(sim, Lane)), Is.EqualTo((false, Uses.T(sim), 60)));
            Assert.That(sim.PendingEvents.OfType<TrafficPoliceChanged>().Single().How, Is.EqualTo(TrafficPoliceChange.Unpaid));
        }

        // The chair's to give, saved, and hashed only once used.
        [Test]
        public void Saved()
        {
            Simulation other = RivalTests.Opposed(0);
            foreach (Command c in new Command[] { new PostTrafficPolice(Uses.T(other), Lane), new StopTrafficPolice(Uses.T(other), Lane) })
                Assert.That(other.Preview(c).Reason, Is.EqualTo(RejectReason.NotTheChair));
            Simulation sim = Jam();
            Ok(sim, new PostTrafficPolice(Uses.T(sim), Lane));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation again = Simulation.FromState(sim.Config, r.State);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            long later = Uses.T(sim) + 2 * ClockDef.SecondsPerDay;
            foreach (Simulation s in new[] { sim, again }) s.AdvanceTo(later);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(TrafficPoliceRules.Working(again, Lane), Is.True);
        }
    }
}
