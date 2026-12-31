using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-365 (ADR 0380): more watchman's posts, beside the roads the player chooses, and what they become once the police station opens.</summary>
    public class WatchPostTests
    {
        private const int Watchman = CivicDef.Watchman, Extra = CivicDef.Count;

        private static long T(Simulation sim) { return sim.State.Clock.SimTime; }

        private static LineDef Line(Simulation sim, string id) { return TreasuryRules.Def(sim).Lines.Single(l => l.Id == id); }

        /// <summary>The first post, built and with its watchman.</summary>
        private static Simulation Town(bool town = false)
        {
            Simulation sim = PoliceTests.Start(town: town);
            Ok(sim, new CommissionWorks(T(sim), "watchman_post"));
            Until(sim, () => CivicRules.Built(sim, Watchman));
            Staff(sim, Watchman);
            return sim;
        }

        /// <summary>With a second post, both with their watchmen.</summary>
        internal static Simulation WithSecond()
        {
            Simulation sim = Town();
            Staff(sim, Build(sim, Sites(sim)[0]));
            return sim;
        }

        private static void Until(Simulation sim, System.Func<bool> done) { for (int i = 0; i < 400 && !done(); i++) sim.AdvanceTo(T(sim) + 6 * Hour); Assert.That(done(), Is.True); }

        private static void Staff(Simulation sim, int civic)
        {
            Ok(sim, new PostCivicJob(T(sim), civic));
            sim.AdvanceTo(T(sim) + 24 * Hour);
            Assert.That(CivicRules.Post(sim, civic).Status, Is.EqualTo(PostStatus.InPost));
        }

        /// <summary>Another post beside <paramref name="tile"/>, built; its building number.</summary>
        private static int Build(Simulation sim, int tile)
        {
            Ok(sim, new BuildWatchPost(T(sim), tile));
            int i = WatchPostRules.At(sim, tile);
            Until(sim, () => CivicRules.Post(sim, i).Built);
            return i;
        }

        /// <summary>The open road acres a post can stand beside, the farthest from the first post first.</summary>
        private static List<int> Sites(Simulation sim)
        {
            return RoadWayRules.Def(sim).Roads.SelectMany(r => r.Tiles).Distinct().Where(t => WatchPostRules.CanPlace(sim, t) == RejectReason.None)
                .OrderByDescending(t => CoverageRules.Metres(sim, t, CivicRules.Def(sim, Watchman).Tile)).ThenBy(t => t).ToList();
        }

        /// <summary>A farm acre past the first post's reach and within <paramref name="site"/>'s.</summary>
        private static int Beyond(Simulation sim, int site)
        {
            return sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm && !CivicRules.Covered(sim, Watchman, t.Id) && CoverageRules.Within(sim, t.Id, site, 1000)).Id;
        }

        // Another post stands where the player puts it: for the first one's price and time, only beside an open road, only after the first, and four at most.
        [Test]
        public void Build()
        {
            Simulation bare = PoliceTests.Start(town: false);
            int any = Sites(bare)[0];
            Assert.That(bare.Execute(new BuildWatchPost(T(bare), any)).Reason, Is.EqualTo(RejectReason.WatchPostFirst));

            Simulation sim = Town();
            List<int> sites = Sites(sim);
            int site = sites[0], field = sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm).Id;
            int laid = sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Lane && !LaneRules.Built(sim, t.Id)).Id;
            foreach (int no in new[] { field, laid, CivicRules.Def(sim, Watchman).Tile, -1, 100_000 })
                Assert.That(sim.Execute(new BuildWatchPost(T(sim), no)).Reason, Is.EqualTo(RejectReason.WatchPostSite), "tile " + no);

            long cash = sim.State.Treasury.Cash, cost = WatchPostRules.Cost(sim);
            Ok(sim, new BuildWatchPost(T(sim), site));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(cost));
            Assert.That(cost, Is.EqualTo(CivicRules.Cost(sim, Watchman)), "the first one's price");
            int i = WatchPostRules.At(sim, site);
            Assert.That((i, CivicRules.Post(sim, i).Built, CivicRules.TileOf(sim, i)), Is.EqualTo((Extra, false, site)));
            Assert.That(sim.Execute(new BuildWatchPost(T(sim), site)).Reason, Is.EqualTo(RejectReason.PlotTaken));
            Assert.That(sim.Execute(new PostCivicJob(T(sim), i)).Reason, Is.EqualTo(RejectReason.NoBuilding), "not before it stands");
            sim.DrainEvents();
            Until(sim, () => CivicRules.Post(sim, i).Built);
            Assert.That(sim.PendingEvents.OfType<CivicBuilt>().Single().Civic, Is.EqualTo(i));
            Assert.That(CivicRules.Post(sim, Watchman).Built, Is.True, "the first is as it was");

            foreach (int t in Sites(sim).Take(2)) Ok(sim, new BuildWatchPost(T(sim), t));
            Assert.That(WatchPostRules.Taken(sim), Is.EqualTo(4));
            Assert.That(sim.Execute(new BuildWatchPost(T(sim), Sites(sim)[0])).Reason, Is.EqualTo(RejectReason.WatchPostsFull));
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        // Each staffed post watches the homes within 1,000 m of it and serves 300 more people; an empty one does nothing.
        [Test]
        public void Watches()
        {
            Simulation sim = Town();
            int site = Sites(sim)[0], home = Beyond(sim, site), near = CivicRules.Def(sim, Watchman).Tile;
            Fixed town = TownLifeRules.State(sim).Crime;
            Assert.That(town, Is.GreaterThan(Fixed.Zero));
            Assert.That(TownLifeRules.CrimeAtTile(sim, home), Is.EqualTo(town), "out of reach");
            int i = Build(sim, site);
            town = TownLifeRules.State(sim).Crime;
            Assert.That(TownLifeRules.CrimeAtTile(sim, home), Is.EqualTo(town), "nobody in it yet");
            Fixed one = CivicRules.Scale(sim, Watchman);
            Assert.That(CivicRules.Capacity(sim, Watchman), Is.EqualTo(300));
            Staff(sim, i);
            Assert.That(CivicRules.Capacity(sim, Watchman), Is.EqualTo(600));
            Assert.That(CivicRules.Scale(sim, i), Is.EqualTo(CivicRules.Scale(sim, Watchman)).And.GreaterThanOrEqualTo(one));
            Assert.That(TownLifeRules.CrimeAtTile(sim, home), Is.LessThan(town));
            Assert.That(TownLifeRules.CrimeAtTile(sim, home), Is.EqualTo(TownLifeRules.CrimeAtTile(sim, near)), "as well as beside the first");
            Assert.That(WatchPostRules.Nearest(sim, home), Is.EqualTo(i));
            Assert.That(CivicRules.Post(sim, i).StaffName, Is.Not.EqualTo(CivicRules.Post(sim, Watchman).StaffName));

            // A family living there has its Safety need met, and doesn't ask for a watchman any more.
            Household x = TownLifeRules.Yours(sim)[0];
            sim.State.Land.Buildings.Add(new Building { Id = x.HomeId = 90_000, Def = sim.Config.Game.Population.House, TileId = home });
            Assert.That(PetitionRules.Needs(sim, PetitionRules.Def(sim), PetitionDef.Watchman, x), Is.False);
            Ok(sim, new DismissStaff(T(sim), i));
            Assert.That(PetitionRules.Needs(sim, PetitionRules.Def(sim), PetitionDef.Watchman, x), Is.True);
            Assert.That(CivicRules.Staffed(sim, Watchman), Is.True, "only that one went");
        }

        // The Safety budget pays every post and every watchman; when it can't pay them all the first is paid first, and the unpaid one leaves after two closes.
        [Test]
        public void Paid()
        {
            Simulation sim = Town();
            long upkeep = TreasuryRules.LineAmount(sim, Line(sim, "watchmanPost")), wage = TreasuryRules.LineAmount(sim, Line(sim, "watchman"));
            int i = Build(sim, Sites(sim)[0]);
            upkeep = CivicRules.Upkeep(sim, i);
            Assert.That(TreasuryRules.LineAmount(sim, Line(sim, "watchmanPost")), Is.EqualTo(2 * upkeep));
            Assert.That(TreasuryRules.LineAmount(sim, Line(sim, "watchman")), Is.EqualTo(CivicRules.Wage(sim, i)), "one watchman so far");
            Staff(sim, i);
            wage = CivicRules.Wage(sim, i);
            Assert.That(TreasuryRules.LineAmount(sim, Line(sim, "watchman")), Is.EqualTo(2 * wage));
            Assert.That(RepairRules.Unenlarged(sim, RepairRules.OfCivic(Watchman)), Is.EqualTo(2 * WatchPostRules.Cost(sim)), "a big repair is every post's");

            var amounts = new long[TreasuryRules.Def(sim).Lines.Count];
            var paid = new long[amounts.Length];
            int line = CivicRules.Def(sim, Watchman).WageLine;
            amounts[line] = 2 * wage;
            paid[line] = wage + 10;
            CivicRules.NotePaid(sim, amounts, paid);
            Assert.That((CivicRules.Post(sim, Watchman).WageLast, CivicRules.Post(sim, i).WageLast), Is.EqualTo((wage, 10L)));
            Assert.That((CivicRules.Post(sim, Watchman).UnpaidCloses, CivicRules.Post(sim, i).UnpaidCloses), Is.EqualTo((0, 1)));
            CivicRules.NotePaid(sim, amounts, paid);
            Assert.That((CivicRules.Staffed(sim, Watchman), CivicRules.Staffed(sim, i)), Is.EqualTo((true, false)));

            ToClose(sim);
            Assert.That(CivicRules.Post(sim, Watchman).WageLast, Is.EqualTo(wage), "a real close pays the one in post in full");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        private static void ToClose(Simulation sim)
        {
            long period = sim.Period;
            for (int k = 0; k < 40 && sim.Period == period; k++) sim.AdvanceTo(T(sim) + 6 * Hour);
            Assert.That(sim.Period, Is.EqualTo(period + 1));
        }

        // Once the police station opens every post is an outpost: the station's protection reaches 1,000 m around it, for its upkeep only.
        [Test]
        public void Outposts()
        {
            Simulation sim = Town(town: true);
            int police = StationRules.Def(sim, StationRules.Police).Tile;
            int site = Sites(sim).First(t => sim.State.Land.Tiles.Any(x => x.Terrain == Terrain.Farm && CoverageRules.Within(sim, x.Id, t, 1000) && !CoverageRules.Within(sim, x.Id, police, 1500) && !CivicRules.Covered(sim, Watchman, x.Id)));
            int home = sim.State.Land.Tiles.First(x => x.Terrain == Terrain.Farm && CoverageRules.Within(sim, x.Id, site, 1000) && !CoverageRules.Within(sim, x.Id, police, 1500) && !CivicRules.Covered(sim, Watchman, x.Id)).Id;
            int i = Build(sim, site);
            Staff(sim, i);
            PoliceTests.Open(sim, "police_station");
            Assert.That(CivicRules.Staffed(sim, i) || CivicRules.Staffed(sim, Watchman), Is.False, "the watchmen went home");
            Assert.That(StationRules.Within(sim, StationRules.Police, home), Is.False);
            Assert.That(StationRules.Covered(sim, StationRules.Police, home), Is.True, "through the outpost");
            Assert.That(TownLifeRules.CrimeAtTile(sim, home), Is.EqualTo(TownLifeRules.CrimeAtTile(sim, police)), "as well as at the station");
            Assert.That(TreasuryRules.LineActive(sim, Line(sim, "watchman")), Is.False, "no wages");
            Assert.That(TreasuryRules.LineActive(sim, Line(sim, "watchmanPost")), Is.True);
            Assert.That(TreasuryRules.LineAmount(sim, Line(sim, "watchmanPost")), Is.EqualTo(2 * CivicRules.Upkeep(sim, i)));
            Assert.That(WatchPostRules.Adds(sim), Is.EqualTo(CivicRules.Upkeep(sim, i)), "a new outpost costs its upkeep only");
            Assert.That(sim.Execute(new PostCivicJob(T(sim), i)).Reason, Is.EqualTo(RejectReason.AlreadyFilled), "nobody to post");
            ToClose(sim);
            Assert.That(CivicRules.Post(sim, i).UnpaidCloses, Is.Zero);
            Ok(sim, new TakeDownWatchPost(T(sim), i));
            Assert.That(StationRules.Covered(sim, StationRules.Police, home), Is.False);

            // A town that went straight to the police station can still build outposts.
            Simulation late = PoliceTests.Start();
            PoliceTests.Open(late, "police_station");
            Assert.That(late.Execute(new CommissionWorks(T(late), "watchman_post")).Reason, Is.EqualTo(RejectReason.PlotTaken));
            int o = Build(late, site);
            Assert.That(StationRules.Covered(late, StationRules.Police, home), Is.True);
            Assert.That(TreasuryRules.LineActive(late, Line(late, "watchmanPost")), Is.True);
            Assert.That(CivicRules.Post(late, Watchman).Built, Is.False);
            Assert.That(CivicRules.Post(late, o).Built, Is.True);
        }

        // A post in the wrong place can be taken down: its watchman, its upkeep and its place in the count go, and what is left of its cost is written off.
        [Test]
        public void TakenDown()
        {
            Simulation sim = Town();
            int site = Sites(sim)[0], i = Build(sim, site);
            Ok(sim, new PostCivicJob(T(sim), i));
            Assert.That(sim.Execute(new TakeDownWatchPost(T(sim), Watchman)).Reason, Is.EqualTo(RejectReason.NoBuilding), "the first stays on its plot");
            TreasuryState t = sim.State.Treasury;
            long cash = t.Cash, book = t.Ledger.Balance(Account.Buildings) + t.Ledger.Balance(Account.AccumulatedDepreciation), cost = t.Works.Last().Cost, left = cost - t.Works.Last().Depreciated;
            Ok(sim, new TakeDownWatchPost(T(sim), i));
            Assert.That(t.Cash, Is.EqualTo(cash), "nothing comes back");
            Assert.That(book - t.Ledger.Balance(Account.Buildings) - t.Ledger.Balance(Account.AccumulatedDepreciation), Is.EqualTo(left).And.GreaterThan(0));
            Assert.That(sim.PendingEvents.OfType<WatchPostTakenDown>().Single().TileId, Is.EqualTo(site));
            Assert.That((WatchPostRules.At(sim, site), WatchPostRules.Taken(sim)), Is.EqualTo((-1, 1)));
            sim.AdvanceTo(T(sim) + 48 * Hour);
            Assert.That(sim.Execute(new TakeDownWatchPost(T(sim), i)).Reason, Is.EqualTo(RejectReason.NoBuilding));
            Assert.That(sim.Execute(new PostCivicJob(T(sim), i)).Reason, Is.EqualTo(RejectReason.NoBuilding));
            int again = Build(sim, Sites(sim)[1]);
            Assert.That(again, Is.EqualTo(i), "its place is used again");
            Staff(sim, again);
            Assert.That(t.Ledger.Reconcile(), Is.Null);
        }

        // Another post is the chair's to build: not on poll day, and not from opposition.
        [Test]
        public void Chair()
        {
            Simulation sim = RivalTests.Opposed(0);
            foreach (Command c in new Command[] { new BuildWatchPost(T(sim), 177), new TakeDownWatchPost(T(sim), Extra) })
                Assert.That(sim.Preview(c).Reason, Is.EqualTo(RejectReason.NotTheChair));
        }

        // Saved, replayed and hashed: a town with a further post comes back the same, and one without is as it was.
        [Test]
        public void Saved()
        {
            Simulation sim = WithSecond();
            int i = Extra;
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, TestSim.Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Ok, Is.True, r.Detail);
            Simulation back = Simulation.FromState(sim.Config, r.State);
            Assert.That(back.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(CivicRules.Post(back, i).StaffName, Is.EqualTo(CivicRules.Post(sim, i).StaffName));
            long later = T(sim) + 5 * ClockDef.SecondsPerDay;
            foreach (Simulation s in new[] { sim, back }) s.AdvanceTo(later);
            Assert.That(back.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }

        // The numbers the screens and the ADR give: how much of the land for homes one, two, three and four posts can watch.
        [Test]
        public void Reach()
        {
            foreach (bool town in new[] { false, true })
            {
                Simulation sim = PoliceTests.Start(town: town);
                foreach (LaneDef l in sim.Config.Game.Map.Lanes) sim.State.Township.LanesBuilt |= 1 << sim.Config.Game.Map.Lanes.ToList().IndexOf(l);
                List<int> homes = sim.State.Land.Tiles.Where(t => t.Terrain == Terrain.Farm && !LandRules.Locked(sim, t.ParcelId)).Select(t => t.Id).ToList(), sites = Sites(sim);
                var at = new List<int> { CivicRules.Def(sim, Watchman).Tile };
                int police = StationRules.Def(sim, StationRules.Police).Tile;
                int Seen(bool station) { return homes.Count(h => (station && CoverageRules.Within(sim, h, police, 1500)) || at.Any(p => CoverageRules.Within(sim, h, p, 1000))); }
                var seen = new List<string> { Seen(false) + "/" + Seen(true) };
                while (at.Count < 4)
                {
                    int best = sites.OrderByDescending(s => { at.Add(s); int n = Seen(false); at.RemoveAt(at.Count - 1); return n; }).First();
                    at.Add(best);
                    seen.Add(Seen(false) + "/" + Seen(true));
                }
                TestContext.Out.WriteLine((town ? "Town " : "Township ") + homes.Count + " acres: " + string.Join(", ", seen) + "; station alone " + homes.Count(h => CoverageRules.Within(sim, h, police, 1500)) + "; at " + string.Join(",", at));
                Assert.That(Seen(false) * 100 / homes.Count, Is.GreaterThanOrEqualTo(90), "four posts can watch nearly every home");
            }
        }
    }
}
