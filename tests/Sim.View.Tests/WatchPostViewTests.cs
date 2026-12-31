using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-365 (ADR 0380, Preview 97): the watchman's posts on the pages, while one is placed, on the cards and wherever the town says who keeps watch.</summary>
    public class WatchPostViewTests
    {
        private const int Watchman = CivicDef.Watchman;

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Until(Simulation sim, System.Func<bool> done) { for (int i = 0; i < 200 && !done(); i++) sim.AdvanceTo(Now(sim) + 6 * 3600); Assert.That(done(), Is.True); }

        /// <summary>A Township with money, the first post built and its watchman in it, and one family's home out of its reach.</summary>
        private static Simulation Town(out int far, bool town = false, Simulation from = null)
        {
            Simulation sim = from ?? Situations.Township();
            if (town) sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            Situations.SetCash(sim, 600_000_000_00);
            Ok(sim, new GiveToTreasury(Now(sim), 5_000_000 * 100));
            if (!CivicRules.Built(sim, Watchman)) Ok(sim, new CommissionWorks(Now(sim), "watchman_post"));
            Until(sim, () => CivicRules.Built(sim, Watchman));
            if (CivicRules.CanPost(sim, Watchman) == RejectReason.None) Ok(sim, new PostCivicJob(Now(sim), Watchman));
            Until(sim, () => CivicRules.Staffed(sim, Watchman));
            far = sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm && !LandRules.Locked(sim, t.ParcelId) && !CivicRules.Covered(sim, Watchman, t.Id) && RoadWayRules.Def(sim).Roads.SelectMany(r => r.Tiles).Any(s => WatchPostRules.CanPlace(sim, s) == RejectReason.None && CoverageRules.Within(sim, t.Id, s, 1000))).Id;
            foreach (Household x in TownLifeRules.Yours(sim).Take(2)) sim.State.Land.Buildings.Add(new Building { Id = x.HomeId = 90_000 + x.Id, Def = sim.Config.Game.Population.House, TileId = far });
            sim.DrainEvents();
            return sim;
        }

        private static SheetVm Page(Simulation sim, int tile) { return FieldSheets.ForTile(ViewKit2.Context(sim), tile); }

        private static void AssertWhys(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null))
            {
                WhyVm why = WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId);
                Assert.That(why, Is.Not.Null, l.Label);
                WhyTests.AssertWords(l.Label, why);
            }
        }

        [Test]
        public void Pages()
        {
            Simulation sim = Town(out int far);
            SheetVm first = Page(sim, CivicRules.Def(sim, Watchman).Tile);
            LineVm count = first.Lines.Single(l => l.Label == "Posts"), another = first.Lines.Single(l => l.Label == "Another watchman's post");
            int homes = sim.State.Citizens.Households.Count(x => sim.State.Land.FindBuilding(x.HomeId) is Building b && b.TileId >= 0);
            Assert.That(count.Value, Is.EqualTo("1 of 4"));
            Assert.That(count.Note, Is.EqualTo((homes - 2) + " of " + homes + " homes are watched now"));
            Assert.That(another.Action.Opens.Value.Kind, Is.EqualTo(WatchPostSheet.Placement));
            Assert.That(first.Actions.Count, Is.LessThanOrEqualTo(3), "one line of buttons");
            AssertWhys(sim, first);

            int site = WatchPostSheet.Places(ViewKit2.Context(sim))[0].TileId;
            Ok(sim, new BuildWatchPost(Now(sim), site));
            int i = WatchPostRules.At(sim, site);
            Assert.That(Page(sim, site).Subtitle, Is.Not.Empty, "being built");
            Assert.That(Page(sim, CivicRules.Def(sim, Watchman).Tile).Lines.Single(l => l.Label.StartsWith("Post 2")).Value, Does.StartWith("Being built"));
            Until(sim, () => CivicRules.Post(sim, i).Built);
            Assert.That(AlertCentre(sim), Has.Some.Contains("Post the job"), "the bell says the new post waits");
            SheetVm page = Page(sim, site);
            Assert.That(page.Title, Does.StartWith("Post 2 · "));
            Assert.That(page.Actions.Select(a => a.Id), Is.EqualTo(new[] { "postJob", "takeDown" }));
            Ok(sim, page.Actions[0].Create(Now(sim)));
            Until(sim, () => CivicRules.Staffed(sim, i));
            page = Page(sim, site);
            Assert.That(page.Lines.Single(l => l.Label == "Posts").Note, Is.EqualTo(homes + " of " + homes + " homes are watched now"));
            Assert.That(page.Lines.Single(l => l.Label == "Capacity").Value, Does.StartWith("600 people from 2 posts"));
            Assert.That(page.Lines.Single(l => l.Label == "Beside the road").Action.Opens.Value.Arg, Is.EqualTo(WatchPostSheet.RoadArg));
            Assert.That(FieldSheets.Road(ViewKit2.Context(sim), site).Title, Is.Not.EqualTo(page.Title));
            AssertWhys(sim, page);

            ConfirmCardVm down = ConfirmCards.For(ViewKit2.Context(sim), new TakeDownWatchPost(Now(sim), i));
            Assert.That(down.Hold, Is.True);
            Assert.That(down.Rows.Single(r => r.Label == "Homes only this post reaches").Value, Is.EqualTo(sim.State.Citizens.Households.Count(x => sim.State.Land.FindBuilding(x.HomeId)?.TileId == far).ToString()));
        }

        private static List<string> AlertCentre(Simulation sim) { return Alerts.Build(ViewKit2.Context(sim)).Select(a => a.Text).ToList(); }

        // The place shown first reaches the most homes nobody watches; the bar's words are the counts, and the card's sums are the sim's.
        [Test]
        public void Placing()
        {
            Simulation sim = Town(out int far);
            ViewContext ctx = ViewKit2.Context(sim);
            List<HutPlaceVm> places = WatchPostSheet.Places(ctx);
            Assert.That(places, Is.Not.Empty.And.All.Matches<HutPlaceVm>(p => p.Allowed));
            int site = places[0].TileId;
            Assert.That(CoverageRules.Within(sim, far, site, 1000), Is.True, "the homes out of reach come first");
            Assert.That(WatchPostSheet.Hint(ctx, site), Does.Contain("2 more homes in reach"));
            WatchPostSheet.Reach(ctx, site, out List<int> more, out List<int> already);
            Assert.That(more, Is.EqualTo(new[] { far }));
            Assert.That(already, Has.None.EqualTo(far));
            Assert.That(WatchPostSheet.ReasonFor(ctx, site), Is.Null);
            Assert.That(WatchPostSheet.ReasonFor(ctx, far), Is.EqualTo("Tap one of the lit spots beside a road."));

            ConfirmCardVm card = ConfirmCards.For(ctx, WatchPostSheet.Confirm(ctx, site).Create(Now(sim)));
            Assert.That(card.Title, Does.StartWith("Build a post beside the "));
            Assert.That(card.Warning, Does.Contain("wage"));
            Assert.That(card.GoLabel, Does.Contain(ctx.Fmt.Coins(WatchPostRules.Cost(sim))));

            // Without the money the button is greyed in the town's words.
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -sim.State.Treasury.Cash), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, sim.State.Treasury.Cash));
            LineVm another = Page(sim, CivicRules.Def(sim, Watchman).Tile).Lines.Single(l => l.Label == "Another watchman's post");
            Assert.That(another.Action.Enabled, Is.False);
            Assert.That(another.Action.DisabledReason, Does.StartWith("The town has 0").And.Contain(ctx.Fmt.Coins(WatchPostRules.Cost(sim))));
        }

        // Families past the first post's reach: the petition's answer is another post, with the road and the count, and the button that places it.
        [Test]
        public void Petition()
        {
            Simulation sim = Town(out int far, from: Situations.TownshipBuilt());
            foreach (Household x in TownLifeRules.Yours(sim)) sim.State.Land.Buildings.Add(new Building { Id = x.HomeId = 95_000 + x.Id, Def = sim.Config.Game.Population.House, TileId = far });
            ViewContext ctx = ViewKit2.Context(sim);
            string line = TownLifeSheet.Reach(ctx, PetitionDef.Watchman, out bool keeps);
            int n = TownLifeRules.Yours(sim).Count;
            Assert.That(line, Does.StartWith("Another post beside the ").And.Contain(n + " of these " + n + " families"));
            Assert.That(keeps, Is.True);
            LineVm answer = TownLifeSheet.Answer(ctx, PetitionDef.Watchman);
            Assert.That(answer.Value, Is.EqualTo("Another watchman's post"));
            Assert.That(answer.Action.Opens.Value.Kind, Is.EqualTo(WatchPostSheet.Placement));
        }

        // Once the police station is open the posts are its outposts, on their pages, on the station's and in the budget.
        [Test]
        public void Police()
        {
            Simulation sim = Town(out int far, town: true);
            int site = WatchPostSheet.Places(ViewKit2.Context(sim))[0].TileId;
            Ok(sim, new BuildWatchPost(Now(sim), site));
            Until(sim, () => CivicRules.Post(sim, WatchPostRules.At(sim, site)).Built);
            Until(sim, () => sim.Preview(new CommissionWorks(Now(sim), "police_station")).Accepted); // past any poll
            Ok(sim, new CommissionWorks(Now(sim), "police_station"));
            Until(sim, () => StationRules.IsOpen(sim, StationRules.Police));
            SheetVm post = Page(sim, site), station = Page(sim, StationRules.Def(sim, StationRules.Police).Tile);
            Assert.That(post.Lines.Single(l => l.Label == "Status").Value, Is.EqualTo("Police outpost, no watchman"));
            Assert.That(post.Actions.Select(a => a.Id), Is.EqualTo(new[] { "takeDown", "station" }));
            Assert.That(station.Lines.Single(l => l.Label == "Reach").Value, Does.StartWith("1,500 m, and 1,000 m around 2 outposts"));
            Assert.That(station.Lines.Single(l => l.Label == "Outposts").Value, Is.EqualTo("2 of 4"));
            Assert.That(station.Lines.Any(l => l.Label == "Another police outpost"), Is.True);
            WhyVm safety = WhyView.Build(ViewKit2.Context(sim), "treasuryDept", 4);
            Assert.That(safety.Rows.Select(r => r.Label), Has.Some.EqualTo("The 2 police outposts, upkeep"));
            foreach (SheetVm vm in new[] { post, station }) AssertWhys(sim, vm);
            CoverageAt there = OverlayView.Services(sim, far);
            Assert.That((there.Watchman, there.WatchmanReach), Is.EqualTo((true, StationRules.Within(sim, StationRules.Police, far) ? 1500 : 1000)));
        }

        // A town that went straight to the police station numbers its outposts from 1, and the first post's plot lists them.
        [Test]
        public void PoliceFirst()
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            Situations.SetCash(sim, 600_000_000_00);
            Ok(sim, new GiveToTreasury(Now(sim), 5_000_000 * 100));
            Ok(sim, new CommissionWorks(Now(sim), "police_station"));
            Until(sim, () => StationRules.IsOpen(sim, StationRules.Police));
            Ok(sim, new BuildWatchPost(Now(sim), WatchPostSheet.Places(ViewKit2.Context(sim))[0].TileId));
            SheetVm plot = Page(sim, CivicRules.Def(sim, Watchman).Tile);
            Assert.That(plot.Lines.Count(l => l.Label.StartsWith("Post 1 · ")), Is.EqualTo(1));
            Assert.That(plot.Actions.Any(a => a.Id == "commission"), Is.False, "no watchman is needed there");
            AssertWhys(sim, plot);
        }

        // The map shows each further post where it stands, and a tap on its road acre opens its page.
        [Test]
        public void OnTheMap()
        {
            Simulation sim = Town(out _);
            int site = WatchPostSheet.Places(ViewKit2.Context(sim))[0].TileId;
            Assert.That(MapView.Build(ViewKit2.Context(sim)).WatchPosts, Is.Empty);
            Ok(sim, new BuildWatchPost(Now(sim), site));
            Assert.That(MapView.Build(ViewKit2.Context(sim)).HouseSites.Select(h => h.TileId), Has.None.EqualTo(site), "its site stands on the verge only, not on the road");
            Assert.That(MapView.Build(ViewKit2.Context(sim)).WatchPosts, Is.EquivalentTo(new Dictionary<int, int> { { site, 1 } }));
            Until(sim, () => CivicRules.Post(sim, WatchPostRules.At(sim, site)).Built);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).WatchPosts[site], Is.EqualTo(2));
        }
    }
}
