using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-315 (spec 042 §3.5, AC-8, AC-9, ADR 0273): the treatment and sewage plants replace the tower and drains, which stand by.</summary>
    public class LadderTests
    {
        private const int Tower = UtilityDef.Tower, Grid = UtilityDef.Grid, Drains = UtilityDef.Drains, Treatment = UtilityDef.Treatment, Sewage = UtilityDef.Sewage;

        internal static void Build(Simulation sim, string work)
        {
            while (sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, work)).Reason == RejectReason.CodeOfConduct) sim.AdvanceTo(sim.State.Clock.SimTime + 24 * Hour); // a poll day: nothing new
            int i = UtilityRules.OfWork(sim, work);
            for (int k = 0; k < 2000 && !UtilityRules.Built(sim, i); k++) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * Hour);
            Assert.That(UtilityRules.Built(sim, i), Is.True, work + " stands");
        }

        private static bool Active(Simulation sim, string line) { return TreasuryRules.LineActive(sim, TreasuryRules.Def(sim).Lines.Single(l => l.Id == line)); }

        private static int Dry(Simulation sim) { return Enumerable.Range(0, sim.State.Land.Tiles.Count).First(t => !LandValueRules.PondOrWell(sim, t)); }

        // Town only; the treatment plant needs the grid; no tower or drains is needed first.
        [Test]
        public void Gates()
        {
            Simulation township = PoliceTests.Start(town: false);
            Assert.That(township.Execute(new CommissionWorks(township.State.Clock.SimTime, "sewage_plant")).Reason, Is.EqualTo(RejectReason.EraLocked));
            Simulation sim = PoliceTests.Start();
            Assert.That(sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "water_treatment")).Reason, Is.EqualTo(RejectReason.NoGrid));
            Assert.That(ConflictRules.Share(sim, "sewage_plant"), Is.GreaterThanOrEqualTo(0), "it lifts your land too (spec 041 §3.9)");
            Build(sim, "sewage_plant");
            Assert.That(UtilityRules.Working(sim, Sewage), Is.True, "with no drains first");
            Assert.That(UtilityRules.HealthCap(sim), Is.EqualTo(Fixed.One), "it drains the town");
            Assert.That(Active(sim, "sewage"), Is.True);
        }

        [Test]
        public void Replace()
        {
            Simulation sim = PoliceTests.Start();
            Build(sim, "water_tower");
            Build(sim, "grid_connection");
            Assert.That(Active(sim, "tower"), Is.True);
            Build(sim, "water_treatment");
            Assert.That(UtilityRules.StandingBy(sim, Tower), Is.True);
            Assert.That(UtilityRules.Working(sim, Tower), Is.False);
            Assert.That(Active(sim, "tower"), Is.False, "its upkeep stops");
            Assert.That(Active(sim, "treatment"), Is.True);
            Assert.That(UtilityRules.HasWater(sim, Dry(sim)), Is.True, "the whole town");
            Assert.That(UtilityRules.PlantHealth(sim), Is.EqualTo(Fixed.Parse("0.02")));
            Assert.That(LandValueRules.Parts(sim, Dry(sim)).Single(p => p.Key == "treatment").Value, Is.EqualTo(Fixed.Parse("0.03")));
        }

        // Short of money the plant stops first (75%), and a tower that stands takes over down to 50% (ADR 0275). Below that nothing works.
        [Test]
        public void Fallback()
        {
            Simulation sim = PoliceTests.Start();
            Build(sim, "water_tower");
            Build(sim, "grid_connection");
            Build(sim, "water_treatment");
            Utilities(sim, "0.6");
            Assert.That(UtilityRules.Working(sim, Treatment), Is.False, "the plant needs 75%");
            Assert.That(UtilityRules.Working(sim, Tower), Is.True, "the tower takes over");
            Assert.That(Active(sim, "tower"), Is.True);
            Assert.That(UtilityRules.PlantHealth(sim), Is.EqualTo(Fixed.Zero));
            Utilities(sim, "0.4");
            Assert.That(UtilityRules.Working(sim, Tower), Is.False);
            Utilities(sim, "0.75");
            Assert.That(UtilityRules.Working(sim, Treatment), Is.True);
        }

        private static void Utilities(Simulation sim, string condition) { sim.State.Treasury.Condition[5] = Fixed.Parse(condition); }

        // The plant waters a plot as the tower did, and the tower's halving of a fire stays while it stands by (spec 043 §3.1).
        [Test]
        public void PlantKeepsWaterAndFire()
        {
            Simulation sim = PoliceTests.Start();
            Build(sim, "water_tower");
            Build(sim, "grid_connection");
            UtilityDef tower = UtilityRules.Def(sim, Tower);
            int parcel = sim.State.Land.Tiles[tower.Tile].ParcelId;
            int near = Enumerable.Range(0, sim.State.Land.Tiles.Count).First(t => CoverageRules.Within(sim, t, tower.Tile, tower.Reach) && !LandValueRules.PondOrWell(sim, t));
            Assert.That(UtilityRules.FireWater(sim, near), Is.True);
            Assert.That(LandUseRules.Missing(sim, parcel, PlotNeed.Water) & PlotNeed.Water, Is.EqualTo((PlotNeed)0));
            Build(sim, "water_treatment");
            Assert.That(UtilityRules.FireWater(sim, near), Is.True, "standing by, still a hydrant");
            Assert.That(LandUseRules.Missing(sim, parcel, PlotNeed.Water) & PlotNeed.Water, Is.EqualTo((PlotNeed)0), "piped water from the plant");
        }

        // Past 400 residents the tower waters each home less; the plant reaches 1,500.
        [Test]
        public void Capacity()
        {
            Simulation sim = PoliceTests.Start((f, j) => f == "township.json" ? j.Replace("\"upkeepLine\": \"tower\", \"reach\": 100000, \"capacity\": 400", "\"upkeepLine\": \"tower\", \"reach\": 100000, \"capacity\": 10") : j);
            Build(sim, "water_tower");
            int dry = Dry(sim);
            Fixed before = UtilityRules.Water(sim, dry);
            Assert.That(before, Is.LessThan(Fixed.One));
            Build(sim, "grid_connection");
            Build(sim, "water_treatment");
            Assert.That(UtilityRules.Water(sim, dry), Is.EqualTo(Fixed.One));
        }

        // AC-9 (ADR 0304): recycling is added to the post: it needs it, works only while it does, lifts Belonging and the people served, and earns.
        [Test]
        public void Recycling()
        {
            Simulation sim = PoliceTests.Start();
            Assert.That(sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "recycling_centre")).Reason, Is.EqualTo(RejectReason.NoCollection));
            Build(sim, "collection_post");
            UtilitiesDef d = UtilityRules.Defs(sim);
            Fixed before = UtilityRules.BelongingTown(sim, Fixed.Parse("0.5"));
            Assert.That(UtilityRules.Cost(sim, UtilityDef.Recycling), Is.InRange(1_00_000_00L, 1_60_000_00L), "about 1,20,000 at today's prices");
            Build(sim, "recycling_centre");
            Assert.That(UtilityRules.Working(sim, UtilityDef.Recycling), Is.True);
            Assert.That(UtilityRules.Working(sim, UtilityDef.Collection), Is.True, "the post goes on");
            Assert.That(Active(sim, "collector"), Is.True);
            Assert.That(Active(sim, "recycling"), Is.True);
            Assert.That(UtilityRules.Scale(sim, UtilityDef.Collection), Is.EqualTo(UtilityRules.Scale(sim, UtilityDef.Recycling)), "1,000 people, not 400");
            Assert.That(UtilityRules.BelongingTown(sim, Fixed.Parse("0.5")) - before, Is.GreaterThanOrEqualTo(Fixed.Parse("0.03")));
            Assert.That(UtilityRules.BelongingTown(sim, Fixed.One), Is.EqualTo(Fixed.One), "never past full");

            long income = UtilityRules.SortedWaste(sim);
            Assert.That(income, Is.GreaterThanOrEqualTo(1_500_00L));
            int closes = TreasuryRules.State(sim).Reports.Count;
            while (TreasuryRules.State(sim).Reports.Count == closes) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * Hour);
            var last = TreasuryRules.State(sim).Reports[TreasuryRules.State(sim).Reports.Count - 1];
            Assert.That(-last.Balance(Sim.Core.Finance.Account.SortedWaste), Is.GreaterThan(0), "at the close");

            Utilities(sim, "0.4");
            Assert.That(UtilityRules.Working(sim, UtilityDef.Recycling), Is.False, "no money, no sorting");
            Assert.That(UtilityRules.SortedWaste(sim), Is.EqualTo(0));
        }
    }

    /// <summary>US-315 (spec 042 §3.6, AC-10): the river.</summary>
    public class RiverTests
    {
        private static void Close(Simulation sim) { sim.AdvanceTo(TreasuryTests.NextClose(sim)); }

        // From the Town the river starts clean and moves 10 points a close towards 100 less what goes in.
        [Test]
        public void Load()
        {
            Simulation township = PoliceTests.Start(town: false);
            Close(township);
            Assert.That(RiverRules.Known(township), Is.False, "nothing before the Town");

            Simulation sim = PoliceTests.Start();
            Assert.That(RiverRules.Sewage(sim), Is.EqualTo(60), "no sewer at all");
            Close(sim);
            Assert.That(RiverRules.State(sim).Quality, Is.EqualTo(90));
            Close(sim);
            Close(sim);
            Assert.That(RiverRules.State(sim).Quality, Is.EqualTo(70));
            LadderTests.Build(sim, "drains");
            Assert.That(RiverRules.Sewage(sim), Is.EqualTo(30), "the drains carry half of it");
            LadderTests.Build(sim, "sewage_plant");
            Assert.That(RiverRules.Sewage(sim), Is.Zero);
            int before = RiverRules.State(sim).Quality;
            Close(sim);
            Assert.That(RiverRules.State(sim).Quality, Is.EqualTo(System.Math.Min(100, before + 10)));
        }

        [Test]
        public void States()
        {
            RiverDef d = PoliceTests.Start().Config.Game.Town.River;
            Assert.That(new[] { RiverRules.StateOf(d, 70), RiverRules.StateOf(d, 69), RiverRules.StateOf(d, 40), RiverRules.StateOf(d, 39) }, Is.EqualTo(new[] { 0, 1, 1, 2 }));
            Simulation sim = PoliceTests.Start();
            for (int i = 0; i < 4; i++) Close(sim);
            Assert.That(RiverRules.StateNow(sim), Is.EqualTo(RiverRules.Murky));
            Assert.That(sim.PendingEvents.OfType<Sim.Core.Events.RiverTurned>().Single().State, Is.EqualTo(RiverRules.Murky));
        }

        // Murky or foul: the environment score, the bank acres' land value, and foul also the canal fields' yield.
        [Test]
        public void Effects()
        {
            Simulation sim = PoliceTests.Start();
            Close(sim);
            int score = TownLifeDef.Scores - 1;
            int bank = Enumerable.Range(0, sim.State.Land.Tiles.Count).First(t => sim.State.Land.Tiles[t].Terrain != Terrain.River && RiverRules.OnBank(sim, t));
            Assert.That(RiverRules.BankLandValue(sim, bank), Is.EqualTo(Fixed.Zero));
            Assert.That(RiverRules.EnvironmentPenalty(sim), Is.EqualTo(Fixed.Zero));
            RiverRules.State(sim).Quality = 30;
            Assert.That(RiverRules.BankLandValue(sim, bank), Is.EqualTo(Fixed.Parse("0.04")));
            Assert.That(LandValueRules.Parts(sim, bank).Single(p => p.Key == "river").Value, Is.EqualTo(Fixed.Parse("-0.04")));
            Assert.That(RiverRules.EnvironmentPenalty(sim), Is.EqualTo(Fixed.FromInt(15)));
            RiverRules.State(sim).Quality = 50;
            Assert.That(RiverRules.BankLandValue(sim, bank), Is.EqualTo(Fixed.Parse("0.02")));
            Assert.That(RiverRules.EnvironmentPenalty(sim), Is.EqualTo(Fixed.FromInt(8)));
            Assert.That(score, Is.EqualTo(4), "the environment score is the last one");

            // A foul river takes 5% off a field on the flowing canal's water, and nothing off others.
            var canal = sim.Config.Game.Irrigation.Canal;
            int field = Enumerable.Range(0, sim.State.Land.Tiles.Count).First(t => IrrigationRules.BordersCanal(sim, t));
            sim.State.Land.Buildings.Add(new Sim.Core.Land.Building { Id = sim.State.Land.NextBuildingId++, Def = canal.Building, TileId = field });
            for (int i = 0; i < 4 && !IrrigationRules.CanalFlowing(sim); i++) Close(sim);
            RiverRules.State(sim).Quality = 30;
            Assert.That(RiverRules.CanalFactor(sim, field), Is.EqualTo(Fixed.Parse("0.95")));
            Assert.That(RiverRules.CanalFactor(sim, bank), Is.EqualTo(Fixed.One), "not on the canal");
        }
    }
}
