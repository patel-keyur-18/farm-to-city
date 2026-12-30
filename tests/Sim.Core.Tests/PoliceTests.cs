using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.EventEngineTests;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-314 (spec 043 §3.1, AC-1, ADR 0270): the police station, the watchman stood down and crime by the town's size.</summary>
    public class PoliceTests
    {
        private const int Police = StationRules.Police, Watchman = CivicDef.Watchman;

        /// <summary>A Town with twelve families, the old village and cash in the treasury; <paramref name="edit"/> changes content.</summary>
        internal static Simulation Start(System.Func<string, string, string> edit = null, bool town = true)
        {
            Simulation sim = TownLifeTests.Township(12, edit);
            if (town) TreasuryTests.Township(sim); // the next era: the Town
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.GiftsFromFounder, -5_000_000 * Coin));
            sim.DrainEvents();
            return sim;
        }

        internal static void Open(Simulation sim, string work)
        {
            Ok(sim, new CommissionWorks(sim.State.Clock.SimTime, work));
            sim.AdvanceTo(sim.State.Clock.SimTime + 96 * Hour);
        }

        private static void BuildWatchman(Simulation sim)
        {
            Ok(sim, new CommissionWorks(sim.State.Clock.SimTime, "watchman_post"));
            for (int i = 0; i < 400 && !CivicRules.Built(sim, Watchman); i++) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * Hour);
            Ok(sim, new PostCivicJob(sim.State.Clock.SimTime, Watchman));
            sim.AdvanceTo(sim.State.Clock.SimTime + 24 * Hour);
        }

        private static bool Active(Simulation sim, string line) { return TreasuryRules.LineActive(sim, TreasuryRules.Def(sim).Lines.Single(l => l.Id == line)); }

        [Test]
        public void Build()
        {
            Simulation township = Start(town: false);
            Assert.That(township.Execute(new CommissionWorks(township.State.Clock.SimTime, "police_station")).Reason, Is.EqualTo(RejectReason.EraLocked), "from the Town");

            Simulation sim = Start();
            long t = sim.State.Clock.SimTime, cash = sim.State.Treasury.Cash, share = StationRules.Share(sim, Police);
            Assert.That(share, Is.EqualTo(Sim.Core.Market.MarketRules.Indexed(sim, 160_000 * Coin)), "40% of 4,00,000");
            Ok(sim, new CommissionWorks(t, "police_station"));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(share));
            Assert.That(sim.Execute(new CommissionWorks(t, "police_station")).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            sim.AdvanceTo(t + 96 * Hour - 1);
            Assert.That(StationRules.IsOpen(sim, Police), Is.False, "not before the 96th hour");
            sim.AdvanceTo(t + 96 * Hour);
            Assert.That(StationRules.IsOpen(sim, Police), Is.True);
            Assert.That(sim.PendingEvents.OfType<StationOpened>().Single().Station, Is.EqualTo(Police));
            Assert.That(Active(sim, "police"), Is.True, "its upkeep is now due");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void Replaces()
        {
            Simulation sim = Start();
            BuildWatchman(sim);
            Assert.That(CivicRules.Staffed(sim, Watchman), Is.True);
            Assert.That(Active(sim, "watchman") && Active(sim, "watchmanPost"), Is.True);
            Open(sim, "police_station");
            Assert.That(CivicRules.Staffed(sim, Watchman), Is.False, "stood down");
            Assert.That((Active(sim, "watchman"), Active(sim, "watchmanPost")), Is.EqualTo((false, true)), "no wage; the post stays as an outpost of the station, for its upkeep (ADR 0380)");
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(sim.State.Township.Civic[Watchman].WageLast, Is.Zero);
            Assert.That(sim.State.Township.Civic[Watchman].UnpaidCloses, Is.Zero, "standing down is not going unpaid");
        }

        // With the police station open nobody petitions for the stood-down watchman in its reach (review I1).
        [Test]
        public void Petition()
        {
            Simulation sim = Start();
            var home = TownLifeRules.Yours(sim)[0];
            PetitionDef d = PetitionRules.Def(sim);
            Assert.That(PetitionRules.Needs(sim, d, PetitionDef.Watchman, home), Is.True, "no watchman yet");
            Open(sim, "police_station");
            Assert.That(PetitionRules.Needs(sim, d, PetitionDef.Watchman, TownLifeRules.Yours(sim)[0]), Is.False);
        }

        // The gain is 0.8 where it reaches, floored at no crime; the watchman's 0.5 is gone.
        [Test]
        public void Gain()
        {
            Simulation sim = Start((f, j) => f == "township.json" ? j.Replace("\"base\": 20", "\"base\": 95") : j);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Fixed crime = TownLifeRules.State(sim).Crime;
            int tile = StationRules.Def(sim, Police).Tile;
            Assert.That(TownLifeRules.CrimeAtTile(sim, tile), Is.EqualTo(crime), "nothing yet");
            Open(sim, "police_station");
            Fixed scale = StationRules.Scale(sim, Police);
            Assert.That(TownLifeRules.CrimeAtTile(sim, tile), Is.EqualTo(crime - Fixed.Parse("0.8") * (CivicRules.Condition(sim) * scale) * Fixed.FromInt(100)));
            Assert.That(TownLifeRules.CrimeTown(sim), Is.EqualTo(TownLifeRules.CrimeAtTile(sim, tile)));
        }

        // From the Town: +1 for every 10 residents above the threshold, at most +30 (ADR 0270); nothing before.
        [Test]
        public void CrimeBySize()
        {
            System.Func<int, System.Func<string, string, string>> max = m => (f, j) => f == "town.json" ? j.Replace("\"above\": 350", "\"above\": 50").Replace("\"max\": 30", "\"max\": " + m) : j;
            Fixed With(int m, bool town, out int residents)
            {
                Simulation sim = Start(max(m), town);
                sim.AdvanceTo(TreasuryTests.NextClose(sim));
                residents = TreasuryRules.Residents(sim);
                return TownLifeRules.State(sim).Crime;
            }
            Fixed none = With(0, true, out int r), capped = With(5, true, out _), full = With(30, true, out _);
            Assert.That(r, Is.GreaterThan(60), "enough residents above 50 for the term to show");
            Assert.That(full - none, Is.EqualTo(Fixed.FromInt(System.Math.Min(30, (r - 50) / 10))));
            Assert.That(capped - none, Is.EqualTo(Fixed.FromInt(System.Math.Min(5, (r - 50) / 10))));
            Assert.That(With(30, false, out _), Is.EqualTo(With(0, false, out _)), "a Township has no size term");
        }
    }

    /// <summary>US-314 (spec 043 §3.1, AC-2): a fire on a building within the fire station's reach.</summary>
    public class FireStationTests
    {
        private const int Fire = StationRules.Fire;

        private static Building Burn(bool station, bool inReach, out long bill, out Simulation sim)
        {
            sim = DisasterTests.AtSix();
            TreasuryTests.Township(sim);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.GiftsFromFounder, -5_000_000 * Coin));
            if (station) PoliceTests.Open(sim, "fire_station");
            StationDef d = StationRules.Def(sim, Fire);
            int tiles = sim.Config.Game.Map.Tiles.Count, tile = -1;
            for (int i = 0; i < tiles && tile < 0; i++) if (i != d.Tile && CoverageRules.Within(sim, i, d.Tile, d.Reach) == inReach) tile = i;
            var b = new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = tile, Cost = 60_000 * Coin };
            sim.State.Land.Buildings.Add(b);
            TownLifeRules.Yours(sim)[0].HomeId = b.Id;
            sim.DrainEvents();
            Force(sim, "fire", b.Id);
            sim.AdvanceTo(EventRules.State(sim).DisasterStrikeAt + 1);
            bill = sim.PendingEvents.OfType<FireStruck>().Single().Bill;
            return b;
        }

        [Test]
        public void Damage()
        {
            Building b = Burn(true, true, out long near, out Simulation sim);
            Assert.That(CivicRules.Condition(sim), Is.EqualTo(Fixed.One));
            Assert.That(near, Is.EqualTo(Money.MulRate(b.BookValue, Fixed.Parse("0.15"))), "15% within reach");
            Assert.That(sim.PendingEvents.OfType<FireStruck>().Single().Station, Is.True, "the card can say the station came");
            Burn(false, true, out long none, out _);
            Assert.That(none, Is.GreaterThan(near * 2), "35% with no station");
        }

        [Test]
        public void Reach()
        {
            Building b = Burn(true, false, out long far, out _);
            Assert.That(far, Is.EqualTo(Money.MulRate(b.BookValue, Fixed.Parse("0.35"))), "out of reach");
        }
    }
}
