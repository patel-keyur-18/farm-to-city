using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.Core.Time;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-279 (spec 032 §3.11): which picture a business draws, and when its chimney smokes.</summary>
    public class BusinessPictureTests
    {
        private static MapVm Map(Simulation sim) { return MapView.Build(ViewKit2.Context(sim)); }

        private static BusinessVm On(Simulation sim, long id) { return Map(sim).Businesses.Single(v => v.Id == id); }

        private static int FreeAcre(Simulation sim)
        {
            return sim.State.Land.Tiles.First(t => BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
        }

        private static Business Found(Simulation sim, string type, int pitch)
        {
            Situations.SetCash(sim, 3_000_000_00);
            var result = sim.Execute(new FoundBusiness(sim.State.Clock.SimTime, type, pitch < 0 ? FreeAcre(sim) : 0, 400_000_00, true, null, pitch));
            Assert.That(result.Accepted, Is.True, type + " pitch " + pitch + ": " + result.Reason);
            return sim.State.Businesses.Businesses.Last();
        }

        /// <summary>The next time the clock reads <paramref name="hour"/> o'clock, a minute past.</summary>
        private static void ToHour(Simulation sim, int hour)
        {
            long day = sim.State.Clock.SimTime / 86_400 * 86_400, at = day + hour * 3600 + 60;
            sim.AdvanceTo(at > sim.State.Clock.SimTime ? at : at + 86_400);
        }

        private static void ToSeason(Simulation sim, Season season)
        {
            while (Calendar.SeasonAt(sim.State.Clock.SimTime + 1, sim.Clock) != season)
                sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason);
        }

        // AC-27: a shop or business being built draws its half-built or set-up picture, on your acre and on each pitch.
        [TestCase("flour_mill", -1, "flour_mill_building_s", "flour_mill_s")]
        [TestCase("bakery", -1, "bakery_building_s", "bakery_s")]
        [TestCase("dairy", -1, "dairy_building_s", "dairy_s")]
        [TestCase("brick_kiln", -1, "brick_kiln_building_s", "brick_kiln_s")]
        [TestCase("tuition", -1, "tuition_building_s", "tuition_s")]
        [TestCase("veg_stall", -1, "veg_stall_building_s", "veg_stall_s")]
        [TestCase("tea_stall", -1, "tea_stall_building_s", "tea_stall_s")]
        [TestCase("sweet_shop", -1, "sweet_shop_building_s", "sweet_shop_s")]
        [TestCase("restaurant", -1, "restaurant_building_s", "restaurant_s")]
        [TestCase("kirana", -1, "kirana_building_s", "kirana_s")]
        [TestCase("veg_stall", 0, "pitch_building_1", "veg_stall_pitch_1")]
        [TestCase("tea_stall", 1, "pitch_building_2", "tea_stall_pitch_2")]
        [TestCase("sweet_shop", 2, "pitch_building_3", "sweet_shop_pitch_3")]
        [TestCase("restaurant", 1, "pitch_building_2", "restaurant_pitch_2")]
        [TestCase("kirana", 2, "pitch_building_3", "kirana_pitch_3")]
        [TestCase("tailor", -1, "tailor_building_s", "tailor_s")]
        [TestCase("carpenter", -1, "carpenter_building_s", "carpenter_s")]
        [TestCase("tailor", 0, "pitch_building_1", "tailor_pitch_1")]
        [TestCase("carpenter", 2, "pitch_building_3", "carpenter_pitch_3")]
        public void NothingBeingBuiltLooksFinished(string type, int pitch, string building, string finished)
        {
            Simulation sim = Situations.Township();
            Business b = Found(sim, type, pitch);
            Assert.That(On(sim, b.Id).Picture, Is.EqualTo(building));
            sim.AdvanceTo(b.ReadyAt - 60);
            Assert.That(On(sim, b.Id).Picture, Is.EqualTo(building), "a minute before it opens");
            sim.AdvanceTo(b.ReadyAt + 60);
            Assert.That(On(sim, b.Id).Picture, Is.EqualTo(finished));
            Dictionary<string, double> drawn = CropArtTests.PpuByName();
            Assert.That(drawn.Keys, Does.Contain(building).And.Contain(finished), "both are pictures the game has: no fallback to the finished one");
        }

        // US-304: the rice and oil mill's picture follows its size, half built while it grows or is founded, and it smokes only while open.
        [Test]
        public void RiceMillPictureFollowsItsSize()
        {
            Simulation sim = Situations.RiceMill();
            Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(On(sim, b.Id).Picture, Is.EqualTo("rice_oil_mill_s"));
            Assert.That(sim.Execute(new EnlargeBusiness(sim.State.Clock.SimTime, b.Id, 1)).Accepted, Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            Assert.That(On(sim, b.Id).Picture, Is.EqualTo("rice_oil_mill_s"), "it keeps its old size while the new one is built");
            sim.AdvanceTo(sim.State.Clock.SimTime + 3 * 86_400);
            Assert.That(b.Crewed.Size, Is.EqualTo(1));
            Assert.That(On(sim, b.Id).Picture, Is.EqualTo("rice_oil_mill_1_s"));
            Dictionary<string, double> drawn = CropArtTests.PpuByName();
            Assert.That(drawn.Keys, Does.Contain("rice_oil_mill_1_s").And.Contain("rice_mill_smoke_1"));
        }

        // AC-26: the kiln smokes only while it can fire.
        [Test]
        public void KilnSmokesOnlyWhileItCanFire()
        {
            Simulation sim = Situations.Kiln();
            ToSeason(sim, Season.Winter);
            ToHour(sim, 10);
            Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(On(sim, b.Id).Smoke, Is.EqualTo("kiln_smoke"), "a winter morning with its hand at work");

            long yard = b.Yard;
            b.Yard = KilnRules.Def(sim, b).YardMax;
            Assert.That(On(sim, b.Id).Smoke, Is.Null, "the yard is full");
            b.Yard = yard;

            WorkerKind who = b.Worker;
            b.Worker = WorkerKind.None;
            Assert.That(On(sim, b.Id).Smoke, Is.Null, "nobody works it");
            b.Worker = who;

            BusinessStatus was = b.Status;
            b.Status = BusinessStatus.Building;
            Assert.That(On(sim, b.Id).Smoke, Is.Null, "being built");
            b.Status = was;

            long cash = b.Ledger.Cash, room = BusinessBooks.OverdraftLimit(sim, b) - BusinessBooks.Overdrawn(b);
            long now = sim.State.Clock.SimTime;
            b.Ledger.Post(now, sim.Period, "ledger.fuel", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.BusinessStock, cash), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -cash));
            if (room > 0) b.Ledger.Post(now, sim.Period, "ledger.fuel", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.BusinessStock, room), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Overdraft, -room));
            Assert.That(BusinessBooks.CanSpend(sim, b), Is.EqualTo(0));
            Assert.That(On(sim, b.Id).Smoke, Is.Null, "no money for fuel");

            Simulation night = Situations.Kiln();
            ToSeason(night, Season.Winter);
            ToHour(night, 23);
            Assert.That(On(night, night.State.Businesses.Businesses.Last().Id).Smoke, Is.Null, "at night");

            Simulation wet = Situations.Kiln();
            ToSeason(wet, Season.Monsoon);
            ToHour(wet, 10);
            Business k = wet.State.Businesses.Businesses.Last();
            Assert.That(On(wet, k.Id).Working, Is.True, "open and manned");
            Assert.That(On(wet, k.Id).Smoke, Is.Null, "nothing is fired in the Monsoon");
        }

        // AC-26: a restaurant smokes only on your own acre while it serves lunch or dinner.
        [Test]
        public void RestaurantSmokesOnlyWhileServingOnYourAcre()
        {
            Simulation sim = Situations.Township();
            Business b = Found(sim, "restaurant", -1);
            Assert.That(On(sim, b.Id).Smoke, Is.Null, "being built");
            sim.AdvanceTo(b.ReadyAt + 60);
            var t = BusinessRules.TypeOf(sim, b);
            ToHour(sim, b.OpenHour);
            Assert.That(On(sim, b.Id).Smoke, Is.EqualTo("kitchen_smoke"), "serving");
            ToHour(sim, t.Meals.BreakFrom);
            Assert.That(On(sim, b.Id).Smoke, Is.Null, "between lunch and dinner");
            ToHour(sim, 23);
            Assert.That(On(sim, b.Id).Smoke, Is.Null, "closed for the night");

            Simulation square = Situations.Township();
            Business kiosk = Found(square, "restaurant", 0);
            square.AdvanceTo(kiosk.ReadyAt + 60);
            ToHour(square, kiosk.OpenHour);
            Assert.That(On(square, kiosk.Id).Working, Is.True);
            Assert.That(On(square, kiosk.Id).Smoke, Is.Null, "no chimney on a pitch");

            Simulation mill = Situations.Township();
            Business m = Found(mill, "flour_mill", -1);
            mill.AdvanceTo(m.ReadyAt + 60);
            ToHour(mill, m.OpenHour);
            Assert.That(On(mill, m.Id).Smoke, Is.Null, "no other business smokes");
        }
    }
}
