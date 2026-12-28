using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.View.Content;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Who the map draws where (spec 008 §3.4, spec 014 §3.6, ADR 0083 §5–6).</summary>
    public class MapViewTests
    {
        private const long Hour = 3600, Day = 86400;

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        /// <summary>Manoj's town at the next <paramref name="hour"/>:00, rice sown and three labourers hired (Manoj and Usha from the family house first, then a neighbour).</summary>
        internal static Simulation Hired(int hour)
        {
            Simulation sim = Situations.Town();
            long t = sim.State.Clock.SimTime, at = t / Day * Day + hour * Hour;
            sim.AdvanceTo(at <= t ? at + Day : at);
            Ok(sim, new Sow(sim.State.Clock.SimTime, 102, "rice", SeedSource.Certified, "none"));
            Ok(sim, new HireLabourers(sim.State.Clock.SimTime, 3));
            return sim;
        }

        private static Citizen Named(Simulation sim, ViewContext ctx, string name)
        {
            return sim.State.Citizens.Citizens.Single(c => c.Living && PeopleWords.First(ctx, c.Name) == name);
        }

        // Spec 020 G19 (US-230): some neighbours grow maize in Spring and the Monsoon, stable per parcel; sandy Monsoon land maize
        // rather than fallow; the parcels that grew potato, radish or rice before still do; Summer and Winter unchanged.
        [Test]
        public void Neighbours_LadderCrops()
        {
            var maize = new System.Collections.Generic.Dictionary<int, int>();
            for (int parcel = 0; parcel < 60; parcel++)
                foreach (string soil in new[] { "loam", "clay", "sandy" })
                    for (int season = 0; season < 4; season++)
                    {
                        string crop = MapView.NeighbourCrop(soil, parcel, season);
                        Assert.That(crop, Is.EqualTo(MapView.NeighbourCrop(soil, parcel, season)), "stable");
                        int k = ((parcel * 7 + season * 3) % 3 + 3) % 3;
                        string before = season == 0 ? (k == 0 ? "potato" : k == 1 ? "radish" : null)
                            : season == 1 ? (k == 0 ? "lentils" : null)
                            : season == 2 ? (soil == "sandy" || k == 2 ? null : "rice")
                            : (k == 1 ? "potato" : "wheat");
                        if (before != null) Assert.That(crop, Is.EqualTo(before), "an old crop stays: parcel " + parcel + " season " + season);
                        else Assert.That(crop == null || (crop == "maize" && (season == 0 || season == 2)), Is.True, "only maize, only in Spring and the Monsoon");
                        if (crop == "maize") maize[season] = maize.TryGetValue(season, out int n) ? n + 1 : 1;
                        if (season == 2 && soil == "sandy") Assert.That(crop, Is.EqualTo("maize"), "sandy Monsoon land grows maize");
                        Assert.That(new[] { "potato", "radish", "lentils", "rice", "wheat", "maize", null }, Does.Contain(crop));
                    }
            Assert.That(maize.Keys.OrderBy(k => k), Is.EqualTo(new[] { 0, 2 }));
            Assert.That(maize[0], Is.InRange(20, 40), "about a sixth of Spring's parcels (of 180 parcel-soils)");
            // Some loam parcels still lie fallow in Spring and the Monsoon: not every acre is sown.
            Assert.That(Enumerable.Range(0, 60).Count(p => MapView.NeighbourCrop("loam", p, 0) == null), Is.GreaterThan(5));
            Assert.That(Enumerable.Range(0, 60).Count(p => MapView.NeighbourCrop("loam", p, 2) == null), Is.GreaterThan(5));

            // On the map in Spring: some neighbours' fields show maize.
            Simulation sim = ViewKit.NewGame();
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Unowned && t.NeighbourCrop == "maize"), Is.GreaterThan(0));
        }

        // Spec 014 AC-17: a townsperson hired as a labourer is drawn as that citizen, from their family house, and not also at home.
        [Test]
        public void TownLabourers()
        {
            Simulation sim = Hired(10);
            ViewContext ctx = ViewKit2.Context(sim);
            Citizen manoj = Named(sim, ctx, "Manoj"), usha = Named(sim, ctx, "Usha");
            Assert.That(manoj.Labouring(ctx.Now) && usha.Labouring(ctx.Now), Is.True, "your townspeople are hired first");
            Building house = sim.State.Land.Buildings.Single(b => HouseRules.IsHouse(sim, b));
            MapVm map = MapView.Build(ctx);

            PersonVm m = map.People.Single(p => p.Key == "labourer:town:" + manoj.Id), u = map.People.Single(p => p.Key == "labourer:town:" + usha.Id);
            Assert.That((m.Kind, m.Look, m.HomeHut, m.HomeTile), Is.EqualTo((PersonKind.Labourer, "town_m", house.Id, house.TileId)));
            Assert.That((u.Look, u.Female), Is.EqualTo(("town_f", true)));
            Assert.That(m.Patrol, Is.Not.Empty, "at work on the growing fields");
            Assert.That(map.People.Any(p => p.Key == "citizen:" + manoj.Id || p.Key == "citizen:" + usha.Id), Is.False, "not also at home");
            Assert.That(map.People.Count(p => p.Kind == PersonKind.Labourer && p.HomeHut == 0), Is.EqualTo(1), "the neighbour walks in from the edge");
        }

        // Spec 008 AC-18: people are on the fields from 7:00 to 19:00 and home outside it; labourers aren't drawn at night (neighbours
        // walk out to the west edge, townspeople home).
        [Test]
        public void WorkingDay()
        {
            Simulation sim = Hired(10);
            MapVm day = MapView.Build(ViewKit2.Context(sim));
            Assert.That(day.People.Single(p => p.Kind == PersonKind.Founder).Patrol, Is.Not.Empty);
            Assert.That(day.People.Where(p => p.Kind == PersonKind.Hand).All(p => p.Patrol.Count > 0), Is.True);
            Assert.That(day.People.Count(p => p.Kind == PersonKind.Labourer), Is.EqualTo(3));

            sim = Hired(21);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(Named(sim, ctx, "Manoj").Labouring(ctx.Now), Is.True, "still hired: only gone home for the night");
            MapVm night = MapView.Build(ctx);
            // At night the founder and the hands are indoors (spec 034 §3.4): not drawn, no longer standing at the door.
            Assert.That(night.People.Any(p => p.Kind == PersonKind.Founder || p.Kind == PersonKind.Hand), Is.False);
            Assert.That(night.People.Any(p => p.Kind == PersonKind.Labourer), Is.False);

            // A hand whose order acted this hour stays in at night too (seen in the Editor: he walked out to the field he'd harvested).
            Hand h = sim.State.People.Hands[0];
            Ok(sim, new SetStandingOrder(sim.State.Clock.SimTime, h.Id, OrderSpec.KeepCrop(86, "rice", SeedSource.Certified, "none", SellRule.Store)));
            Assert.That(sim.State.People.Orders.Single(o => o.HandId == h.Id && o.Target == 86).LastAt, Is.EqualTo(sim.State.Clock.SimTime), "the order acted at once");
            Assert.That(MapView.Build(ViewKit2.Context(sim)).People.Any(p => p.Key == "hand:" + h.Id), Is.False);
            Assert.That(MapView.WorkingHours(7 * Hour) && !MapView.WorkingHours(19 * Hour) && !MapView.WorkingHours(6 * Hour + 3599), Is.True);
        }

        private static MapVm Shown(Simulation sim, string weather)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            ctx.WeatherShown = weather;
            return MapView.Build(ctx);
        }

        private static void To(Simulation sim, int hour, int minute = 0)
        {
            long t = sim.State.Clock.SimTime, at = t / Day * Day + hour * Hour + minute * 60;
            sim.AdvanceTo(at <= t ? at + Day : at);
        }

        // Spec 034 AC-15 (US-291; amended by the owner 2026-12-05): who is drawn outside follows the hour and the weather the map shows.
        // At night nobody but people at an open shop (and a festival's crowd: FestivalViewTests.Crowd_AtVenue); a storm or the heatwave's
        // midday sends everyone in but labourers from outside, who shelter by your home; light rain keeps the family in while work goes on;
        // by day about one house in three has someone out; a frost morning keeps everyone in till 8:00; animals go into their shed.
        [Test]
        public void Indoors()
        {
            IndoorsDef d = ViewKit2.Ui().Indoors;

            Simulation sim = Hired(21);
            Assert.That(Shown(sim, "sun").People, Is.Empty, "21:00: everyone in, the founder and the hands too");
            To(sim, 23);
            Assert.That(Shown(sim, "sun").People, Is.Empty, "23:00");

            sim = Hired(12);
            Citizen manoj = Named(sim, ViewKit2.Context(sim), "Manoj");
            foreach (string storm in new[] { "storm", "heavy_rain" })
            {
                MapVm m = Shown(sim, storm);
                PersonVm shelter = m.People.Single();
                Assert.That((shelter.Kind, shelter.Sheltering, shelter.HomeHut, shelter.Patrol.Count, shelter.Spot), Is.EqualTo((PersonKind.Labourer, true, 0L, 0, 0)),
                    storm + ": only the neighbour, sheltering by your home; Manoj and Usha are in their house");
                Assert.That(m.Machines.Any(x => !x.Parked), Is.False, "no machine out");
            }
            MapVm rain = Shown(sim, "rain");
            Assert.That(rain.People.Count(p => p.Kind == PersonKind.Founder) + rain.People.Count(p => p.Kind == PersonKind.Labourer), Is.EqualTo(4), "light rain: the work goes on");
            Assert.That(rain.People.Any(p => p.Kind == PersonKind.Citizen || p.Sheltering), Is.False, "the family is in");

            // A clear noon: the house is out as the pick says, and over many houses and hours about one in three is.
            Household x = sim.State.Citizens.Household(manoj.HouseholdId);
            MapVm sun = Shown(sim, "sun");
            Assert.That(sun.People.Any(p => p.Kind == PersonKind.Citizen), Is.EqualTo(MapIndoors.FamilyOut(d, "sun", sun.HourStamp, x.Id)));
            Assert.That(sun.People.Count(p => p.Kind == PersonKind.Labourer && p.Key == "labourer:town:" + manoj.Id), Is.EqualTo(1));
            int outs = 0, n = 0;
            for (long house = 1; house <= 400; house++)
                for (long stamp = 24 * 30 + 10; stamp < 24 * 30 + 16; stamp++, n++) if (MapIndoors.FamilyOut(d, "sun", stamp, house)) outs++;
            Assert.That(outs / (double)n, Is.InRange(0.28, 0.39), "about one house in three by day");
            Assert.That(MapIndoors.FamilyOut(d, "sun", 24 * 30 + 8, 1) && MapIndoors.FamilyOut(d, "sun", 24 * 30 + 17, 1), Is.True, "morning and evening: out by the door");
            Assert.That(MapIndoors.FamilyOut(d, "rain", 24 * 30 + 8, 1) || MapIndoors.FamilyOut(d, "rain", 24 * 30 + 17, 1), Is.False, "light rain: in, morning and evening too");

            To(sim, 13);
            MapVm heat = Shown(sim, "heatwave");
            Assert.That(heat.People.Count, Is.EqualTo(1));
            Assert.That(heat.People.All(p => p.Sheltering), Is.True, "13:00 in a heatwave: nobody but the sheltering neighbour");
            To(sim, 16);
            Assert.That(Shown(sim, "heatwave").People.Any(p => p.Kind == PersonKind.Founder), Is.True, "out again once the heat's midday has passed");

            To(sim, 7);
            Assert.That(Shown(sim, "frost").People, Is.Empty, "a frost morning: nobody out at 7:00");
            To(sim, 8);
            Assert.That(Shown(sim, "frost").People.Any(p => p.Kind == PersonKind.Founder), Is.True, "out from 8:00");

            // The morning walk goes to the well (before the Township only your farm well), the evening walk to the village grocer.
            Building well = sim.State.Land.Buildings.Single(b => sim.Config.Game.Buildings[b.Def].Id == "well");
            int grocer = sim.Config.Game.Map.Places.Single(p => p.Id == "grocery").Tile;
            foreach (bool morning in new[] { true, false })
            {
                long stamp = sim.State.Clock.SimTime / Hour + 1;
                while (!(MapIndoors.Errand(d, "sun", stamp, x.Id) && (stamp % 24 < d.MorningTo) == morning)) stamp++;
                sim.AdvanceTo(stamp * Hour);
                PersonVm walker = Shown(sim, "sun").People.Single(p => p.Kind == PersonKind.Citizen && p.ErrandTile >= 0);
                Assert.That((walker.ErrandTile, walker.ErrandWell, walker.ErrandAt), Is.EqualTo((morning ? well.TileId : grocer, morning, stamp)));
            }
            Assert.That(Enumerable.Range(0, 24 * 3).Count(h => MapIndoors.Errand(d, "sun", 24 * 30 + h, x.Id)), Is.InRange(2, 12), "now and then, not every hour");

            // Animals: in their shed at night and in a storm, one lying in each of its two bays, the third inside unseen; out in light rain.
            sim = Situations.Dairy();
            Ok(sim, new BuyAnimal(sim.State.Clock.SimTime, "buffalo"));
            To(sim, 12);
            Assert.That(Shown(sim, "rain").Cattle.Animals.All(a => a.Bay < 0), Is.True);
            foreach (string w in new[] { "storm", "heavy_rain" })
            {
                CattleAcreVm acre = Shown(sim, w).Cattle;
                Assert.That(acre.Animals.Select(a => (a.Bay, a.Pose)), Is.EqualTo(new[] { (0, "lie"), (1, "lie") }), w);
            }
            To(sim, 21);
            Assert.That(Shown(sim, "sun").Cattle.Animals.Select(a => a.Bay), Is.EqualTo(new[] { 0, 1 }), "at night");
            To(sim, 13);
            Assert.That(Shown(sim, "heatwave").Cattle.Animals.Count, Is.EqualTo(2), "the heat's midday");

            // An open shop keeps its people out after 19:00 (the stalls till 20:00); a storm sends them in too.
            sim = Situations.Shops();
            To(sim, 19, 30);
            MapVm evening = Shown(sim, "sun");
            Assert.That(evening.People.Count(p => p.Kind == PersonKind.Worker), Is.EqualTo(3), "the two stalls' and the sweet shop's keepers");
            Assert.That(evening.People.All(p => p.Kind == PersonKind.Worker || p.Kind == PersonKind.Customer), Is.True, "nobody else");
            Assert.That(Shown(sim, "storm").People, Is.Empty);
            To(sim, 20, 30);
            Assert.That(Shown(sim, "sun").People, Is.Empty, "the stalls are shut");
        }

        // Spec 035 AC-13 (US-295): the founder's family on the map. By day the wife is at work on your fields from 7:00 for her hours (4 h)
        // and a grown son 7:00–19:00, drawn like a labourer from town from your home; one who works outside is away; after her hours the
        // wife is at home by US-291's rhythm, in her own look; a baby under 2 is never drawn walking; in at night and in a storm.
        [Test]
        public void FounderFamily()
        {
            Simulation sim = Hired(10);
            ViewContext ctx = ViewKit2.Context(sim);
            IndoorsDef d = ViewKit2.Ui().Indoors;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 100_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Sales, -100_000_00));
            Ok(sim, new Marry(sim.State.Clock.SimTime, "Sita"));
            CitizensState s = sim.State.Citizens;
            Citizen wife = FamilyRules.Wife(sim);
            var son = new Citizen { Id = s.NextCitizenId++, Female = false, BornSeason = CitizenRules.BornFor(sim, 20), Health = Sim.Core.Maths.Fixed.One, Father = Citizen.FounderId,
                Mother = wife.Id, HouseholdId = s.Family.Id, Village = -1, GivenName = "Arjun" };
            s.Citizens.Add(son);
            s.Family.Members.Add(son.Id);
            var baby = new Citizen { Id = s.NextCitizenId++, Female = true, BornSeason = CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime) - 1, // a year old: past nursing, still carried
               Health = Sim.Core.Maths.Fixed.One,
                Father = Citizen.FounderId, Mother = wife.Id, HouseholdId = s.Family.Id, Village = -1, GivenName = "Meera" };
            s.Citizens.Add(baby);
            s.Family.Members.Add(baby.Id);
            Building home = sim.State.Land.Buildings.Single(b => b.Id == s.Family.HomeId);

            MapVm map = Shown(sim, "sun");
            PersonVm her = map.People.Single(p => p.Key == "family:" + wife.Id), him = map.People.Single(p => p.Key == "family:" + son.Id);
            Assert.That((her.Kind, her.Look, her.Female, her.HomeHut, her.HomeTile), Is.EqualTo((PersonKind.Labourer, "wife", true, home.Id, home.TileId)), "10:00: on your fields, in her own look");
            Assert.That((him.Kind, him.Look), Is.EqualTo((PersonKind.Labourer, "town_m")));
            Assert.That(her.Patrol.Count > 0 && him.Patrol.Count > 0, Is.True, "at work on the growing fields");

            Ok(sim, new SetFamilyWork(sim.State.Clock.SimTime, son.Id, FamilyWork.Outside));
            Assert.That(Shown(sim, "sun").People.Any(p => p.Key.EndsWith(":" + son.Id)), Is.False, "away at work outside");
            Ok(sim, new SetFamilyWork(sim.State.Clock.SimTime, son.Id, FamilyWork.Fields));
            Assert.That(Shown(sim, "storm").People.Any(p => p.Key.StartsWith("family:") || p.Key == "citizen:" + wife.Id), Is.False, "in, in a storm");

            To(sim, 12);
            map = Shown(sim, "sun");
            Assert.That(map.People.Any(p => p.Key == "family:" + wife.Id), Is.False, "her 4 h are done by 11:00");
            Assert.That(map.People.Single(p => p.Key == "family:" + son.Id).Patrol, Is.Not.Empty, "he works till 19:00");
            Assert.That(map.People.Any(p => p.Key == "citizen:" + wife.Id), Is.EqualTo(MapIndoors.FamilyOut(d, "sun", map.HourStamp, s.Family.Id)), "at home by the rhythm");
            long stamp = sim.State.Clock.SimTime / Hour;
            while (!MapIndoors.FamilyOut(d, "sun", stamp, s.Family.Id) || stamp % 24 < 12 || stamp % 24 >= 19) stamp++;
            sim.AdvanceTo(stamp * Hour);
            PersonVm home2 = Shown(sim, "sun").People.Single(p => p.Key == "citizen:" + wife.Id);
            Assert.That((home2.Kind, home2.Look, home2.TileId, home2.HomeHut), Is.EqualTo((PersonKind.Citizen, "wife", home.TileId, home.Id)), "out by your home's door");
            Assert.That(Shown(sim, "sun").People.Any(p => p.Key == "citizen:" + baby.Id), Is.False, "a baby is carried indoors, never drawn walking");

            To(sim, 21);
            Assert.That(Shown(sim, "sun").People.Any(p => p.Key.StartsWith("family:") || p.Key == "citizen:" + wife.Id || p.Key == "citizen:" + son.Id), Is.False, "in at night");
        }
    }
}
