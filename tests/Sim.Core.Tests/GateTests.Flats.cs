using System;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.Core.People;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>Spec 037 AC-17 (US-303, US-325): flats and the milk round open no money loop: nothing comes of either without the town's demand.</summary>
    public partial class GateTests
    {
        private static int FlatSeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 16; } }

        [Test]
        public void FlatsExploits()
        {
            for (int i = 0; i < FlatSeeds; i++) // in turn: the test kit builds a town through static switches
            {
                // The milk round with no home to drink it: the same cash, to the coin, as never switching it on.
                long with = MilkWorth((ulong)(i + 1), true), without = MilkWorth((ulong)(i + 1), false);
                Assert.That(with, Is.EqualTo(without), "seed " + (i + 1));
            }

            // Flats with nobody to let them to: the works only cost. Beside the same town left alone for the same hours.
            Simulation sim = Flats.Township(), alone = Flats.Township();
            Building b = Flats.Pucca(sim, UpgradeTests.WaterTile(sim), HouseLayout.OneFamily);
            Flats.Pucca(alone, UpgradeTests.WaterTile(alone), HouseLayout.OneFamily);
            Ok(sim, new SetHouseLayout(Flats.T(sim), b.Id, HouseLayout.Flats));
            Flats.Done(sim, Flats.Supply(sim, b.Id));
            alone.AdvanceTo(Flats.T(sim));
            Assert.That(Worth(sim), Is.LessThanOrEqualTo(Worth(alone)), "building adds no worth by itself");
            GrowthReconciles(sim);
        }

        private static long MilkWorth(ulong seed, bool round)
        {
            Simulation sim = LivestockKit.WithShed(PeopleKit.Game());
            for (int i = 0; i < 4; i++) LivestockKit.Buy(sim);
            Ok(sim, new Buy(sim.State.Clock.SimTime, "straw", 500_000));
            Ok(sim, new Buy(sim.State.Clock.SimTime, "cattle_feed", 500_000));
            if (round) Ok(sim, new SetMilkRound(sim.State.Clock.SimTime, true));
            for (int i = 0; i < 4; i++) LivestockKit.ToMorning(sim);
            Assert.That(sim.State.Citizens == null || sim.State.Citizens.Households.Count == 0, Is.True, "no home drinks it");
            return sim.State.Ledger.Cash;
        }
    }
}
