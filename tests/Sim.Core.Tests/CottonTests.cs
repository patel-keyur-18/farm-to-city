using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-352 (spec 050 §3.1; AC-1, AC-2): cotton, a Monsoon crop of 48 hours from the Village.</summary>
    public class CottonTests
    {
        private static CropDef Def(Simulation sim, string id = "cotton") { return sim.Config.Game.Farm.Crops[sim.Config.Game.Farm.IndexOfCrop(id)]; }

        private static int Era(Simulation sim, string id) { return sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == id); }

        private static RejectReason Ask(Simulation sim, int tile, SeedSource seed = SeedSource.Certified) { return sim.Execute(new Sow(sim.State.Clock.SimTime, tile, "cotton", seed, "none")).Reason; }

        /// <summary>A game in this season, with cash and an empty field.</summary>
        private static Simulation At(Season season, string era, out int tile)
        {
            Simulation sim = TestSim.NewFarm();
            sim.AdvanceTo((int)season * sim.Clock.SecondsPerSeason + 3600);
            CashTo(sim, 1_000_000 * Coin);
            sim.State.Era.Current = Era(sim, era);
            tile = sim.State.Land.Tiles.First(t => sim.State.Land.Parcels[t.ParcelId].Owned && t.Terrain == Terrain.Farm && !t.Occupied).Id;
            return sim;
        }

        // AC-1: not before the Village; the Monsoon only; 48 hours; 225 kg a crop and 450 a season an acre at every factor 1; its seed is never saved.
        [Test]
        public void Season()
        {
            Simulation young = At(Time.Season.Monsoon, "hamlet", out int field);
            Assert.That(Ask(young, field), Is.EqualTo(RejectReason.EraLocked));
            Assert.That(FarmRules.Opened(young, Def(young)), Is.False);
            Assert.That(FarmRules.Opened(young, Def(young, "rice")), Is.True, "every other crop from the first day");
            foreach (Season s in new[] { Time.Season.Spring, Time.Season.Summer, Time.Season.Winter })
            {
                Simulation other = At(s, "village", out int t);
                Assert.That(Ask(other, t), Is.EqualTo(RejectReason.OutOfSeason), s.ToString());
            }
            Simulation sim = At(Time.Season.Monsoon, "village", out int tile);
            CropDef c = Def(sim);
            Assert.That(Ask(sim, tile, SeedSource.Saved), Is.Not.EqualTo(RejectReason.None), "no seed of your own");
            Assert.That(Ask(sim, tile), Is.EqualTo(RejectReason.None));
            Assert.That((c.GrowthSeconds, FarmRules.CycleGrams(sim.Clock, c, c.SeasonYieldPerAcre)), Is.EqualTo((48 * 3600L, 225_000L)));
            long sown = sim.State.Clock.SimTime;
            sim.AdvanceTo(sown + 48 * 3600 - 60);
            Assert.That(sim.State.Farm.CropOn(tile).ReadyAt, Is.GreaterThan(sim.State.Clock.SimTime));
            sim.AdvanceTo(sown + 48 * 3600 + 60);
            Assert.That(sim.State.Farm.CropOn(tile).ReadyAt, Is.LessThanOrEqualTo(sim.State.Clock.SimTime));
        }

        // AC-1: two days away, the field is ripe on return; and a hand's own pick never names it before its era.
        [Test]
        public void Away_AndAHandsPick()
        {
            Simulation sim = At(Time.Season.Monsoon, "village", out int tile);
            Assert.That(Ask(sim, tile), Is.EqualTo(RejectReason.None));
            sim.AdvanceTo(sim.State.Clock.SimTime + 72 * 3600, AdvanceMode.Away);
            Assert.That(sim.State.Farm.CropOn(tile).ReadyAt, Is.LessThanOrEqualTo(sim.State.Clock.SimTime));

            Simulation young = At(Time.Season.Monsoon, "hamlet", out int field);
            Assert.That(FarmRules.BestCrop(young, young.State.Land.Tiles[field], young.Config.Game.Farm.Fertilisers[0]), Is.Not.EqualTo(young.Config.Game.Farm.IndexOfCrop("cotton")));
        }

        // AC-2: an acre a season earns within 15% of rice's, seed paid, at the trader's own prices.
        [Test]
        public void Margin()
        {
            Simulation sim = At(Time.Season.Monsoon, "village", out _);
            double D(Fixed f) { return f.Raw / 4294967296.0; }
            double Earns(string id)
            {
                CropDef c = Def(sim, id);
                double kg = D(c.SeasonYieldPerAcre), price = D(MarketRules.Floor(sim, c.OutputGood)), seed = D(c.SeedPerAcrePerSeason) * D(MarketRules.InputPrice(sim, c.SeedGood));
                return kg * price - seed;
            }
            TestContext.Out.WriteLine("cotton " + Earns("cotton") + " rice " + Earns("rice"));
            Assert.That(Earns("cotton") / Earns("rice"), Is.InRange(0.85, 1.15));
        }
    }
}
