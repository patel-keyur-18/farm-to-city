using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>One of the watchman's further posts (ADR 0380): beside a road the player chose. A free place keeps its number, so the names drawn for it never repeat.</summary>
    public sealed class WatchPost
    {
        /// <summary>The road acre it stands beside, or −1 for a free place.</summary>
        public int Tile { get; internal set; } = -1;

        /// <summary>When the town paid for it: its line in the town's books.</summary>
        public long CommissionedAt { get; internal set; }

        public CivicPost Post { get; internal set; } = new CivicPost();

        internal WatchPost Clone() { return new WatchPost { Tile = Tile, CommissionedAt = CommissionedAt, Post = Post.Clone() }; }

        internal void WriteTo(IStateWriter h) { h.WriteInt(Tile); h.WriteLong(CommissionedAt); Post.WriteTo(h); }

        internal static WatchPost ReadFrom(SaveReader r) { return new WatchPost { Tile = r.ReadInt(), CommissionedAt = r.ReadLong(), Post = CivicPost.ReadFrom(r) }; }
    }

    /// <summary>
    /// The watchman's posts (US-365, ADR 0380): the first on its own plot, the others beside any road of the town, where the player chooses, up to the content's
    /// <c>posts</c> in all. Each staffed post watches the homes within its reach and brings its own capacity. Once the police station opens the watchmen go, and every
    /// post that stands carries the station's protection to the homes within its own reach, for its upkeep only. In <see cref="CivicRules"/> a further post is the
    /// building <c>CivicDef.Count + its place in the list</c>.
    /// </summary>
    public static class WatchPostRules
    {
        private static List<WatchPost> List(Simulation sim) { return sim.State.Township.Posts; }

        /// <summary>Every post by its building number: the first, then the others that stand or are being built.</summary>
        public static IEnumerable<int> All(Simulation sim)
        {
            if (!CivicRules.On(sim)) yield break;
            for (int i = 0; i < CivicRules.End(sim); i++) if (IsPost(sim, i)) yield return i;
        }

        private static bool IsPost(Simulation sim, int i) { return CivicRules.KindOf(i) == CivicDef.Watchman && CivicRules.TileOf(sim, i) >= 0; }

        public static bool IsExtra(int civic) { return civic >= CivicDef.Count; }

        /// <summary>The further post beside this road acre (standing or being built), or −1.</summary>
        public static int At(Simulation sim, int tile)
        {
            foreach (int i in All(sim)) if (IsExtra(i) && CivicRules.TileOf(sim, i) == tile) return i;
            return -1;
        }

        /// <summary>The posts that stand, the first with them.</summary>
        public static int Built(Simulation sim)
        {
            int n = 0;
            foreach (int i in All(sim)) if (CivicRules.Post(sim, i).Built) n++;
            return n;
        }

        /// <summary>The posts with a watchman in them.</summary>
        public static int Staffed(Simulation sim)
        {
            int n = 0;
            for (int i = 0; CivicRules.On(sim) && i < CivicRules.End(sim); i++) if (IsPost(sim, i) && CivicRules.Staffed(sim, i)) n++; // read for every home: no list is made
            return n;
        }

        /// <summary>The posts that stand or are being built: what counts against <see cref="Most"/>.</summary>
        public static int Taken(Simulation sim)
        {
            int n = 0;
            foreach (int i in All(sim)) if (IsExtra(i) || CivicRules.Post(sim, i).Built) n++;
            return n;
        }

        public static int Most(Simulation sim) { return CivicRules.Def(sim, CivicDef.Watchman).Posts; }

        /// <summary>
        /// The post that answers for an acre: a working one it is within reach of, else the nearest working one, else −1. Working is a watchman in post, or, once the
        /// police station is open, a post that stands.
        /// </summary>
        public static int Nearest(Simulation sim, int tile)
        {
            bool police = StationRules.IsOpen(sim, StationRules.Police);
            int best = -1, least = int.MaxValue;
            for (int i = 0; CivicRules.On(sim) && i < CivicRules.End(sim); i++)
            {
                if (!IsPost(sim, i) || (police ? !CivicRules.Post(sim, i).Built : !CivicRules.Staffed(sim, i))) continue;
                int m = CoverageRules.Metres(sim, tile, CivicRules.TileOf(sim, i));
                if (m < least) { least = m; best = i; }
            }
            return best;
        }

        /// <summary>The acre is within reach of a working post.</summary>
        public static bool Covers(Simulation sim, int tile)
        {
            int i = Nearest(sim, tile);
            return i >= 0 && CivicRules.Covered(sim, i, tile);
        }

        // ---- building one ----

        /// <summary>Whether a further post can be built at all now, apart from its place and the money.</summary>
        public static RejectReason CanBuild(Simulation sim)
        {
            if (!CivicRules.On(sim) || !ConstructionRules.On(sim) || !TreasuryRules.IsOpen(sim)) return RejectReason.EraLocked;
            if (!CivicRules.Built(sim, CivicDef.Watchman) && !StationRules.IsOpen(sim, StationRules.Police)) return RejectReason.WatchPostFirst;
            return Taken(sim) >= Most(sim) ? RejectReason.WatchPostsFull : RejectReason.None;
        }

        /// <summary>Whether a post can stand here: beside one of the town's named roads that is open, with nothing standing there yet.</summary>
        public static RejectReason CanPlace(Simulation sim, int tile)
        {
            if (tile < 0 || tile >= sim.State.Land.Tiles.Count) return RejectReason.WatchPostSite;
            if (At(sim, tile) >= 0) return RejectReason.PlotTaken;
            if (RoadWayRules.Def(sim) == null || Land.LandRules.Locked(sim, sim.State.Land.Tiles[tile].ParcelId)) return RejectReason.WatchPostSite;
            if (tile == sim.Config.Game.Township.Highway?.TerminalTile) return RejectReason.WatchPostSite; // the truck terminal stands there
            foreach (RoadWayDef road in RoadWayRules.Def(sim).Roads)
                foreach (int t in road.Tiles) if (t == tile) return LaneRules.Built(sim, tile) ? RejectReason.None : RejectReason.WatchPostSite;
            return RejectReason.WatchPostSite;
        }

        public static long Cost(Simulation sim) { return CivicRules.Cost(sim, CivicDef.Watchman); }

        /// <summary>What one more post adds to Safety a season: its upkeep, and a watchman's wage while there is no police station.</summary>
        public static long Adds(Simulation sim)
        {
            return CivicRules.Upkeep(sim, CivicDef.Watchman) + (StationRules.IsOpen(sim, StationRules.Police) ? 0 : CivicRules.Wage(sim, CivicDef.Watchman));
        }

        internal static RejectReason Build(Simulation sim, int tile)
        {
            RejectReason r = CanBuild(sim);
            if (r == RejectReason.None) r = CanPlace(sim, tile);
            if (r != RejectReason.None) return r;
            r = TreasuryRules.Commission(sim, CivicRules.Def(sim, CivicDef.Watchman).Work, site: tile);
            if (r != RejectReason.None) return r;
            WatchPost p = List(sim).Find(x => x.Tile < 0);
            if (p == null) List(sim).Add(p = new WatchPost());
            p.Tile = tile;
            p.CommissionedAt = sim.State.Clock.SimTime;
            return RejectReason.None;
        }

        // ---- taking one down ----

        public static RejectReason CanTakeDown(Simulation sim, int i)
        {
            return !CivicRules.On(sim) || !IsExtra(i) || !CivicRules.Known(sim, i) || !CivicRules.Post(sim, i).Built ? RejectReason.NoBuilding : RejectReason.None;
        }

        /// <summary>The post goes and its place in the count is free. Nothing comes back: what is left of its cost is written off in the town's books.</summary>
        internal static RejectReason TakeDown(Simulation sim, int i)
        {
            RejectReason r = CanTakeDown(sim, i);
            if (r != RejectReason.None) return r;
            WatchPost p = List(sim)[i - CivicDef.Count];
            CivicPost post = p.Post;
            long now = sim.State.Clock.SimTime;
            if (post.JobId != 0) sim.CancelJob(post.JobId);
            TreasuryState t = TreasuryRules.State(sim);
            string work = CivicRules.Def(sim, i).Work;
            WorkRecord w = t.Works.Find(x => x.WorkId == work && x.At == p.CommissionedAt && x.Depreciated < x.Cost);
            if (w != null)
            {
                t.Ledger.Post(now, sim.Period, "ledger.townWriteOff", "works:" + work, new Posting(Account.Depreciation, w.Cost - w.Depreciated), new Posting(Account.AccumulatedDepreciation, w.Depreciated - w.Cost));
                w.Depreciated = w.Cost;
                w.SeasonsDepreciated = w.LifeSeasons;
            }
            int tile = p.Tile;
            p.Tile = -1;
            p.CommissionedAt = 0;
            p.Post = new CivicPost { Hired = post.Hired }; // the names drawn for this place go on from here
            sim.Emit(new WatchPostTakenDown(now, i, tile));
            return RejectReason.None;
        }
    }
}
