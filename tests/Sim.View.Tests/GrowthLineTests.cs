using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Tests;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-344 (spec 047 §3.2, Preview 73): the Town page's first row says what holds growth back, in each of its states, with the way to do something about it.</summary>
    public class GrowthLineTests
    {
        private static Simulation Town(int people = 60, int eras = 4)
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < eras; i++) Assert.That(sim.Execute(new DebugNextEra()).Accepted, Is.True);
            BigTown.Fill(sim, people);
            // Every home let, so that a test starts from "Every family has a home".
            foreach (Building b in sim.State.Land.Buildings.Where(b => HouseRules.IsHouse(sim, b)).ToList())
                while (FlatRules.FreeFlat(sim, b, keepOffer: false) >= 0) MigrationRules.Arrive(sim, b);
            sim.DrainEvents();
            sim.State.Township.TurnedAway = 0;
            return sim;
        }

        private static LineVm Row(Simulation sim) { return GrowthLine.Row(ViewKit2.Context(sim)); }

        private static Building Empty(Simulation sim)
        {
            var b = new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = sim.State.Land.Buildings.Last().TileId, Owner = 1, Pucca = true, Layout = HouseLayout.Flats };
            sim.State.Land.Buildings.Add(b);
            return b;
        }

        private static int Tile(Simulation sim) { return sim.State.Land.Buildings.Last().TileId; }

        private static BuildProject Homes(Simulation sim, int units)
        {
            return ConstructionRules.Start(sim, "family_house", BuildProject.Builders, Tile(sim), units, -1, ConstructionRules.Quote(sim, "family_house", BuildProject.Builders, units), 0, 0);
        }

        [Test]
        public void FirstOnTheTownPage_FromTheTownship()
        {
            Simulation sim = Town();
            SheetVm vm = TownSheet.Build(ViewKit2.Context(sim));
            Assert.That(vm.Lines[0].WhyKey, Is.EqualTo(GrowthLine.Why));
            Assert.That(vm.Lines[0].Label, Is.EqualTo(Row(sim).Label));
            Simulation village = ViewKit.NewGame(options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 2; i++) village.Execute(new DebugNextEra());
            Assert.That(Row(village), Is.Null);
        }

        [Test]
        public void HomesEmpty()
        {
            Simulation sim = Town();
            Empty(sim);
            Assert.That(GrowthLine.Read(sim).State, Is.EqualTo(GrowthState.HomesEmpty));
            sim.State.Citizens.NextFamilyAt = sim.State.Clock.SimTime + 5 * 3600 + 60;
            LineVm row = Row(sim);
            Assert.That(row.Label, Is.EqualTo("4 homes stand empty"));
            Assert.That(row.Value, Is.EqualTo("The next family comes in about 6 hours."));
            Assert.That(row.Action, Is.Null);

            // People unhappy with the council, then a poor name: the line says which, in amber, and leads to Town life.
            TownLifeState life = TownLifeRules.State(sim);
            life.Read = true;
            for (int i = 0; i < life.Reputation.Length; i++) life.Reputation[i] = Fixed.FromInt(45);
            life.Approval = Fixed.FromInt(20);
            row = Row(sim);
            Assert.That(row.Note, Is.EqualTo("Fewer families come: approval is 20. The next family comes in about 6 hours."));
            Assert.That(row.NoteTone, Is.EqualTo(Tone.Warn));
            Assert.That(row.Action.Opens.Value.Arg, Is.EqualTo(TreasurySheet.LifeTab));
            life.Approval = Fixed.FromInt(48);
            Assert.That(Row(sim).Note, Does.StartWith("Fewer families come: the town's name is poor (45)."));

            sim.State.Township.GrowthPeople = 2600;
            Assert.That(Row(sim).Value, Is.EqualTo("The town is as big as the valley can feed: nobody new comes from outside."));
        }

        [Test]
        public void Building_AndWhatItWaitsFor()
        {
            Simulation sim = Town();
            sim.State.Township.TurnedAway = 14;
            BuildProject p = Homes(sim, 9);
            Assert.That(p.Working, Is.False, "nine houses need days of bricks");
            LineVm row = Row(sim);
            Assert.That(row.Label, Is.EqualTo("14 families are waiting"));
            Assert.That(row.Value, Does.Match("^9 homes are being built\\. The next (bricks come|(cement|timber|steel) comes) at .*\\.$"));
            Assert.That(row.Action.Opens.Value.Kind, Is.EqualTo(BuildingSheet.Kind));
            p.Bricks = p.Cement = p.Timber = p.Steel = 1_000_000_000;
            Assert.That(Row(sim).Value, Is.EqualTo("9 homes are being built."));
        }

        [Test]
        public void NoPlot_SeasonEnd_TooFew()
        {
            Simulation sim = Town();
            foreach (Parcel p in sim.State.Land.Parcels) if (!p.BuilderOwned) p.InPlan = false;
            sim.State.Township.TurnedAway = 14;
            Assert.That(GrowthLine.Read(sim).Plots, Is.Zero);
            LineVm row = Row(sim);
            Assert.That(row.Note, Is.EqualTo("No free plot in the town plan has a road and water."));
            Assert.That(row.Action.Opens.Value.Kind, Is.EqualTo("Overlay"));
            Assert.That(row.Action.Opens.Value.Id, Is.EqualTo((long)OverlayKind.LandUse));

            // One plot by a road with water: enough families, then too few.
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Tower;
            Parcel plot = sim.State.Land.Parcels.First(p => { p.InPlan = !p.BuilderOwned || p.InPlan; bool ok = ZoningRules.Candidates(sim).Contains(p.Id); if (!ok && !p.BuilderOwned) p.InPlan = false; return ok; });
            int need = ZoningRules.Need(sim, plot.Id);
            sim.State.Township.TurnedAway = need;
            Assert.That(Row(sim).Value, Is.EqualTo("Builders start new homes at the season's end."));
            sim.State.Township.TurnedAway = need - 1;
            Assert.That(Row(sim).Value, Is.EqualTo("Builders start when " + need + " are. You can build a house yourself."));
        }

        [Test]
        public void Housed_AndNearlyFull()
        {
            Simulation sim = Town();
            LineVm row = Row(sim);
            Assert.That((row.Label, row.Value), Is.EqualTo(("Every family has a home", "The next families are on their way.")));
            sim.State.Township.GrowthPeople = 2200;
            Assert.That(Row(sim).Value, Does.StartWith("The town is nearly as big as the valley can feed"));
            sim.State.Township.GrowthPeople = 2500;
            Assert.That(Row(sim).Value, Does.Contain("nobody new comes from outside"));
        }

        // The hours are the clock's (spec 047 §3.1's table), and the Why? gives all four things growth needs.
        [TestCase(350, 19)]
        [TestCase(500, 14)]
        [TestCase(1000, 8)]
        [TestCase(1500, 6)]
        [TestCase(1750, 5)]
        [TestCase(2250, 9)]
        public void Why(int people, int hours)
        {
            Simulation sim = Town();
            sim.State.Township.GrowthPeople = people;
            Assert.That(GrowthLine.HoursBetween(sim, withPull: false), Is.EqualTo(hours));
            WhyVm why = WhyView.Build(ViewKit2.Context(sim), GrowthLine.Why, 0);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("A family comes about every").And.Contain("Building materials today").And.Contain("Homes being built").And.Contain("Free plots in the town plan with a road and water"));
        }
    }
}
