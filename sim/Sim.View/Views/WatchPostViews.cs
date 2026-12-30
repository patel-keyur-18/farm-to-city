using System.Collections.Generic;
using System.Linq;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The watchman's posts together (US-365, ADR 0380, Preview 97): the list on every post's page and on the police station's, with the way to build another; what a post
    /// would reach, for the map while it is placed; and the cards that build one and take one down. A post's own page is <see cref="CivicSheet"/>'s.
    /// </summary>
    public static class WatchPostSheet
    {
        public const string Placement = "WatchPostPlacement", RoadArg = "road";

        private static bool Police(Simulation sim) { return StationRules.IsOpen(sim, StationRules.Police); }

        /// <summary>"Post 1 · the village" for the first, "Post 2 · West road" for one beside a road.</summary>
        public static string Name(ViewContext ctx, int civic)
        {
            var s = ctx.Strings;
            if (!WatchPostRules.IsExtra(civic)) return s.Get("watch.first");
            return s.Get("watch.nth", "n", ctx.Fmt.Integer(civic - CivicDef.Count + (CivicRules.Built(ctx.Sim, CivicDef.Watchman) ? 2 : 1)), // a town that went straight to the police station has no first post
                 "road", RoadName(ctx, CivicRules.TileOf(ctx.Sim, civic)));
        }

        /// <summary>"West road", "Main road".</summary>
        internal static string RoadName(ViewContext ctx, int tile) { return RoadWayViews.Name(ctx, RoadWayRules.OfTile(ctx.Sim, tile)); }

        /// <summary>"the west road", in a sentence.</summary>
        internal static string RoadIn(ViewContext ctx, int tile) { string n = RoadName(ctx, tile); return char.ToLowerInvariant(n[0]) + n.Substring(1); }

        // ---- homes in reach ----

        private static IEnumerable<int> Homes(Simulation sim)
        {
            foreach (Household x in sim.State.Citizens.Households)
                if (sim.State.Land.FindBuilding(x.HomeId) is Building b && b.TileId >= 0) yield return b.TileId;
        }

        /// <summary>The home is watched now: a working post, or the police station and its outposts.</summary>
        internal static bool Watched(Simulation sim, int tile) { return Police(sim) ? StationRules.Covered(sim, StationRules.Police, tile) : CivicRules.Serves(sim, CivicDef.Watchman, tile); }

        /// <summary>In reach of a post that stands or is being built, staffed or not, or of the police station: what another post needn't reach.</summary>
        internal static bool Planned(Simulation sim, int tile)
        {
            if (Police(sim) && StationRules.Within(sim, StationRules.Police, tile)) return true;
            foreach (int i in WatchPostRules.All(sim))
                if ((WatchPostRules.IsExtra(i) || CivicRules.Post(sim, i).Built) && CivicRules.Covered(sim, i, tile)) return true;
            return false;
        }

        private static bool Reaches(Simulation sim, int site, int tile) { return CoverageRules.Within(sim, tile, site, CivicRules.Def(sim, CivicDef.Watchman).Reach); }

        /// <summary>The homes only this post watches or would watch.</summary>
        private static int OnlyFrom(Simulation sim, int civic)
        {
            int tile = CivicRules.TileOf(sim, civic), n = 0;
            foreach (int h in Homes(sim))
            {
                if (!Reaches(sim, tile, h) || (Police(sim) && StationRules.Within(sim, StationRules.Police, h))) continue;
                bool other = false;
                foreach (int i in WatchPostRules.All(sim)) other |= i != civic && CivicRules.Post(sim, i).Built && CivicRules.Covered(sim, i, h);
                if (!other) n++;
            }
            return n;
        }

        /// <summary>The nearest protection to an acre: the police station (−1), or the post with this number, by how far past its reach the acre lies.</summary>
        internal static int From(Simulation sim, int tile, out int metres, out int reach)
        {
            int post = WatchPostRules.Nearest(sim, tile), one = CivicRules.Def(sim, CivicDef.Watchman).Reach;
            if (post < 0) post = CivicDef.Watchman; // nobody keeps watch: from the first post, as it always was
            metres = CoverageRules.Metres(sim, tile, CivicRules.TileOf(sim, post));
            reach = one;
            if (!Police(sim)) return post;
            StationDef d = StationRules.Def(sim, StationRules.Police);
            int station = CoverageRules.Metres(sim, tile, d.Tile);
            if (WatchPostRules.Nearest(sim, tile) >= 0 && station - d.Reach > metres - one && station > d.Reach) return post;
            metres = station;
            reach = d.Reach;
            return -1;
        }

        // ---- the list on a post's page and the police station's ----

        /// <summary>The town's posts: how many and what they watch, each with its keeper and a way to it, and the way to build another. <paramref name="here"/> is the post whose page this is, or −1.</summary>
        internal static void Section(ViewContext ctx, SheetVm vm, int here)
        {
            Simulation sim = ctx.Sim;
            RejectReason can = WatchPostRules.CanBuild(sim);
            int taken = WatchPostRules.Taken(sim), most = WatchPostRules.Most(sim);
            if (can == RejectReason.EraLocked || can == RejectReason.WatchPostFirst || (most < 2)) return;
            var s = ctx.Strings;
            bool police = Police(sim);
            vm.Lines.Add(LineVm.Header(s.Get(police ? "watch.hdrOutposts" : "watch.hdr")));
            vm.Lines.Add(new LineVm(s.Get(police ? "watch.countOutposts" : "watch.count"), s.Get("watch.countValue", "n", ctx.Fmt.Integer(taken), "most", ctx.Fmt.Integer(most)), "civic", CivicSheet.Posts)
                { Note = Counted(ctx), ValueRight = true });
            foreach (int i in WatchPostRules.All(sim))
            {
                CivicPost p = CivicRules.Post(sim, i);
                if (i == here || (!WatchPostRules.IsExtra(i) && !p.Built)) continue;
                int tile = CivicRules.TileOf(sim, i);
                vm.Lines.Add(new LineVm(Name(ctx, i), State(ctx, i)) { NoteTone = p.Built && p.Status == PostStatus.Vacant && !police ? Tone.Warn : Tone.Plain,
                    Action = ActionVm.Open("post:" + i, s.Get("action.see"), new SheetRequest("Tile", tile)) });
            }
            if (can == RejectReason.WatchPostsFull) { vm.Lines.Add(new LineVm(s.Get("watch.full", "most", ctx.Fmt.Integer(most)), null)); return; }
            vm.Lines.Add(new LineVm(s.Get(police ? "watch.anotherOutpost" : "watch.another"), ctx.Fmt.Coins(WatchPostRules.Cost(sim)), "civic", CivicSheet.Another)
            {
                Note = s.Get("watch.anotherNote", "amount", ctx.Fmt.Coins(WatchPostRules.Adds(sim))), Action = Place(ctx, s.Get("watch.choose")),
            });
        }

        /// <summary>"38 of 43 homes are watched now".</summary>
        private static string Counted(ViewContext ctx)
        {
            int all = 0, seen = 0;
            foreach (int h in Homes(ctx.Sim)) { all++; if (Watched(ctx.Sim, h)) seen++; }
            return ctx.Strings.Get("watch.watched", "in", ctx.Fmt.Integer(seen), "of", ctx.Fmt.Integer(all));
        }

        private static string State(ViewContext ctx, int i)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            CivicPost p = CivicRules.Post(sim, i);
            if (!p.Built) return ConstructionRules.OnTile(sim, CivicRules.TileOf(sim, i)) is BuildProject b ? s.Get("watch.building", "time", ctx.Fmt.Duration(ConstructionRules.EstimateReady(sim, b))) : s.Get("build.civicSub");
            if (Police(sim)) return s.Get("watch.outpost");
            return p.Status == PostStatus.InPost ? s.Get("watch.kept", "name", PeopleWords.Name(ctx, p.StaffName)) : p.Status == PostStatus.Coming ? s.Get("watch.coming", "time", ctx.Fmt.Duration(p.ArrivesAt - ctx.Now)) : s.Get("watch.empty");
        }

        /// <summary>The button that starts choosing a place on the map; greyed with the sim's reason (no money, a rival in the chair, poll day).</summary>
        internal static ActionVm Place(ViewContext ctx, string label)
        {
            int best = Best(ctx.Sim);
            long cost = WatchPostRules.Cost(ctx.Sim);
            ActionVm can = ActionVm.Checked(ctx, "placePost", label, null, ActionKind.Primary, at => new BuildWatchPost(at, best)).OfTown(ctx, ctx.Sim.State.Treasury.Cash, cost);
            return can.Enabled ? new ActionVm("placePost", label, null, ActionKind.Primary, true, null, null, new SheetRequest(Placement, 0)) : can;
        }

        // ---- placing one ----

        /// <summary>Every place a post can stand, the one that would reach the most unwatched homes first, then the most unwatched farmland, where homes will come.</summary>
        public static List<HutPlaceVm> Places(ViewContext ctx) { return Ranked(ctx.Sim).ConvertAll(t => new HutPlaceVm { TileId = t, Allowed = true }); }

        private static List<int> Ranked(Simulation sim)
        {
            if (RoadWayRules.Def(sim) == null) return new List<int>();
            var homes = Homes(sim).Where(t => !Planned(sim, t)).ToList();
            var land = sim.State.Land.Tiles.Where(t => t.Terrain == Terrain.Farm && !LandRules.Locked(sim, t.ParcelId) && !Planned(sim, t.Id)).Select(t => t.Id).ToList();
            return RoadWayRules.Def(sim).Roads.SelectMany(r => r.Tiles).Where(t => WatchPostRules.CanPlace(sim, t) == RejectReason.None)
                .OrderByDescending(t => homes.Count(h => Reaches(sim, t, h))).ThenByDescending(t => land.Count(h => Reaches(sim, t, h))).ThenBy(t => t).ToList();
        }

        private static int Best(Simulation sim)
        {
            List<int> places = Ranked(sim);
            return places.Count == 0 ? -1 : places[0];
        }

        public static string ReasonFor(ViewContext ctx, int tile)
        {
            RejectReason r = WatchPostRules.CanPlace(ctx.Sim, tile);
            return r == RejectReason.None ? null : ctx.Strings.Get(r == RejectReason.PlotTaken ? "watch.placeTaken" : "watch.placeWrong");
        }

        /// <summary>What a post here would do: "West road: 9 more homes in reach. With it 41 of 43 are."</summary>
        public static string Hint(ViewContext ctx, int tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int all = 0, before = 0, more = 0;
            foreach (int h in Homes(sim))
            {
                all++;
                if (Planned(sim, h)) before++;
                else if (Reaches(sim, tile, h)) more++;
            }
            string road = RoadName(ctx, tile);
            if (more > 0) return s.Plural("watch.hint", more, "road", road, "with", ctx.Fmt.Integer(before + more), "of", ctx.Fmt.Integer(all));
            return s.Get(before < all ? "watch.hintNone" : Police(sim) ? "watch.hintAllOutpost" : "watch.hintAll", "road", road, "with", ctx.Fmt.Integer(before), "of", ctx.Fmt.Integer(all), "cap", ctx.Fmt.Integer(CivicRules.Def(sim, CivicDef.Watchman).Capacity));
        }

        /// <summary>The acres with homes a post here would reach: those nothing watches yet, and those already in reach of another.</summary>
        public static void Reach(ViewContext ctx, int tile, out List<int> more, out List<int> already)
        {
            more = new List<int>();
            already = new List<int>();
            if (WatchPostRules.CanPlace(ctx.Sim, tile) != RejectReason.None) return;
            foreach (int h in Homes(ctx.Sim).Distinct()) if (Reaches(ctx.Sim, tile, h)) (Planned(ctx.Sim, h) ? already : more).Add(h);
        }

        public static ActionVm Confirm(ViewContext ctx, int tile)
        {
            long cost = WatchPostRules.Cost(ctx.Sim);
            return ActionVm.Checked(ctx, "buildHere", ctx.Strings.Get("action.buildHere"), ctx.Strings.Get("civic.fromTown", "amount", ctx.Fmt.Coins(cost)), ActionKind.Primary, at => new BuildWatchPost(at, tile)).OfTown(ctx, ctx.Sim.State.Treasury.Cash, cost);
        }

        // ---- the cards ----

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, BuildWatchPost c)
        {
            vm.Title = ctx.Strings.Get(Police(sim) ? "watch.cardOutpost" : "watch.cardTitle", "road", RoadIn(ctx, c.TileId));
            vm.Subtitle = ctx.Strings.Get("civic.cardSub");
            BuildingSheet.CardRows(ctx, vm, ConstructionRules.Quote(sim, ConstructionRules.Def(sim).KindOfWork(CivicRules.Def(sim, CivicDef.Watchman).Work).Id, BuildProject.Town, 1), "civic.cardNow", "civic.cardAfter", sim.State.Treasury.Cash, after.State.Treasury.Cash);
        }

        /// <summary>The budget guard, as the first post's: what one more adds to Safety a season, and whether the town can pay it.</summary>
        internal static void Guard(ViewContext ctx, ConfirmCardVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long added = WatchPostRules.Adds(sim), shortBy = TreasuryRules.ShortBy(sim, added);
            vm.Warning = s.Get(Police(sim) ? "civic.guardAdds" : "civic.guardAddsPost", "amount", ctx.Fmt.Coins(added), "upkeep", ctx.Fmt.Coins(CivicRules.Upkeep(sim, CivicDef.Watchman)), "wage", ctx.Fmt.Coins(CivicRules.Wage(sim, CivicDef.Watchman)))
                + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", ctx.Fmt.Coins(shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }

        internal static void DownCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim, TakeDownWatchPost c)
        {
            var s = ctx.Strings;
            long saves = CivicRules.Upkeep(sim, c.Civic) + (CivicRules.Post(sim, c.Civic).Status == PostStatus.InPost && !Police(sim) ? CivicRules.Wage(sim, c.Civic) : 0);
            vm.Subtitle = Name(ctx, c.Civic);
            vm.Rows.Add(new ConfirmRowVm(s.Get("watch.downSaves"), s.Get("watch.aSeason", "amount", ctx.Fmt.Coins(saves))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("watch.downHomes"), ctx.Fmt.Integer(OnlyFrom(sim, c.Civic))));
        }

        // ---- a petition for a watchman (spec 026 §3.2) ----

        /// <summary>
        /// What another post would do for the families asking, once the first stands or the police station is open; null when the first post is still the answer.
        /// </summary>
        internal static string ForPetition(ViewContext ctx, List<Household> asking, int needed, out bool keeps)
        {
            keeps = false;
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            RejectReason can = WatchPostRules.CanBuild(sim);
            if (can == RejectReason.EraLocked || can == RejectReason.WatchPostFirst) return null;
            if (CivicRules.Condition(sim) <= Sim.Core.Maths.Fixed.Zero && (Police(sim) || WatchPostRules.Staffed(sim) > 0)) return s.Get("petition.reach.idle");
            var homes = new List<int>();
            foreach (Household x in asking) if (sim.State.Land.FindBuilding(x.HomeId) is Building b && b.TileId >= 0) homes.Add(b.TileId);
            int planned = homes.Count(t => Planned(sim, t));
            if (planned > 0 && asking.Count - planned < needed) { keeps = true; return s.Get("petition.reach.empty"); } // a post near them is being built or has nobody in it
            if (can == RejectReason.WatchPostsFull) return s.Get("petition.reach.full", "most", ctx.Fmt.Integer(WatchPostRules.Most(sim)));
            int best = -1, k = -1;
            foreach (int p in Ranked(sim)) { int n = homes.Count(t => Reaches(sim, p, t) || Planned(sim, t)); if (n > k) { k = n; best = p; } }
            if (best < 0) return null;
            keeps = asking.Count - k < needed;
            return s.Get(keeps ? "petition.reach.another" : "petition.reach.anotherShort", "road", RoadIn(ctx, best), "k", ctx.Fmt.Integer(k), "n", ctx.Fmt.Integer(asking.Count));
        }

        // ---- the bell and the away card ----

        /// <summary>A post that stands and has never had anybody in it: the job waits to be posted.</summary>
        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!CivicRules.On(sim) || Police(sim) || ElectionRules.InOpposition(sim)) return;
            foreach (int i in WatchPostRules.All(sim))
                if (CivicRules.CanPost(sim, i) == RejectReason.None && CivicRules.Post(sim, i).SinceSeason == 0)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = ctx.Strings.Get("alert.watchPostEmpty", "post", Name(ctx, i)), Action = ActionVm.Open("watchPost:" + i, ctx.Strings.Get("action.see"), new SheetRequest("Tile", CivicRules.TileOf(sim, i))) });
        }

        /// <summary>What a post's event says on the away card, by its name when there are several.</summary>
        internal static string Away(ViewContext ctx, string key, int civic)
        {
            return CivicRules.KindOf(civic) == CivicDef.Watchman && WatchPostRules.Taken(ctx.Sim) > 1 && CivicRules.Known(ctx.Sim, civic) ? ctx.Strings.Get("watch." + key, "post", Name(ctx, civic)) : ctx.Strings.Get("away." + key);
        }

        // ---- the Why? ----

        internal static WhyVm CountWhy(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new WhyVm { Title = s.Get(Police(sim) ? "watch.countOutposts" : "watch.count"), Value = Counted(ctx) };
            if (Police(sim)) vm.Rows.Add(new WhyRowVm(s.Get("station.police.title"), s.Get("watch.whyHomes", "n", ctx.Fmt.Integer(Homes(sim).Count(h => StationRules.Within(sim, StationRules.Police, h))))));
            foreach (int i in WatchPostRules.All(sim))
                if (CivicRules.Post(sim, i).Built) vm.Rows.Add(new WhyRowVm(Name(ctx, i), s.Get("watch.whyHomes", "n", ctx.Fmt.Integer(Homes(sim).Count(h => CivicRules.Covered(sim, i, h))))));
            CivicDef d = CivicRules.Def(sim, CivicDef.Watchman);
            vm.Footnote = s.Get(Police(sim) ? "watch.whyOutposts" : "watch.whyPosts", "m", ctx.Fmt.Integer(d.Reach), "cap", ctx.Fmt.Integer(d.Capacity), "most", ctx.Fmt.Integer(d.Posts));
            return vm;
        }

        internal static WhyVm AnotherWhy(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new WhyVm { Title = s.Get(Police(sim) ? "watch.anotherOutpost" : "watch.another"), Value = ctx.Fmt.Coins(WatchPostRules.Cost(sim)) };
            BuildQuote q = ConstructionRules.Quote(sim, ConstructionRules.Def(sim).KindOfWork(CivicRules.Def(sim, CivicDef.Watchman).Work).Id, BuildProject.Town, 1);
            vm.Rows.Add(new WhyRowVm(s.Get("why.civic.cost.materials"), ctx.Fmt.Coins(q.Materials)));
            vm.Rows.Add(new WhyRowVm(s.Get(q.Gang ? "why.civic.cost.gang" : "why.civic.cost.masons"), ctx.Fmt.Coins(q.MasonPay)));
            vm.Rows.Add(new WhyRowVm(s.Get("civic.upkeep"), ctx.Fmt.Coins(CivicRules.Upkeep(sim, CivicDef.Watchman))));
            if (!Police(sim)) vm.Rows.Add(new WhyRowVm(s.Get("civic.watchman.wage"), ctx.Fmt.Coins(CivicRules.Wage(sim, CivicDef.Watchman))));
            vm.Footnote = s.Get(Police(sim) ? "watch.whyAnotherOutpost" : "watch.whyAnother");
            return vm;
        }
    }
}
