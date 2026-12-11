using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// A living valley (ADR 0062, US-207): each neighbour's acre drawn by its look (a field, ploughed or fallow land, scrub with a
    /// babul, a mango grove, a farmstead), tube-well rooms and haystacks, worn bunds between neighbours' fields; and round
    /// everything you own a hedge on a low mud wall with a gate onto each road, whitewashed corner stones, and fresh bunds between
    /// your fields. Offsets are render.py's world units from the acre's centre (+x lower right, +y upper right on screen).
    /// </summary>
    public sealed partial class MapPresenter
    {
        private readonly struct Piece
        {
            public readonly string Sprite;
            public readonly Vector2 At;
            public readonly float Scale;
            public Piece(string sprite, float x, float y, float scale = 1f) { Sprite = sprite; At = new Vector2(x, y); Scale = scale; }
        }

        /// <summary>
        /// Four farmsteads, each a house at the back of its acre with its yard in front: a mud house with a thatched cattle shelter and a
        /// cow; a lime-washed one with a buffalo; a mud house turned to the lane with two haystacks; a bigger farmer's two-storey house.
        /// The yard's things stand clear of the house (spec 032 §3.12, US-280's preview).
        /// </summary>
        private static readonly Piece[][] Farmsteads =
        {
            new[] { new Piece("village_house_0_s", -0.1f, 0.18f), new Piece("chhappar", 0.34f, 0.26f), new Piece("village_cow", 0.3f, -0.06f),
                    new Piece("village_haystack", -0.3f, -0.22f), new Piece("village_charpai", -0.06f, -0.22f), new Piece("village_tree", -0.38f, -0.34f) },
            new[] { new Piece("village_house_1_e", -0.18f, 0.05f), new Piece("chhappar", 0.14f, 0.3f), new Piece("village_buffalo", 0.26f, 0.06f),
                    new Piece("village_haystack", -0.3f, -0.38f), new Piece("village_tree", 0.34f, 0.34f) },
            new[] { new Piece("village_house_0_e", -0.2f, 0.12f), new Piece("village_haystack", 0.22f, 0.3f), new Piece("village_haystack", 0.3f, -0.38f),
                    new Piece("village_buffalo", 0.06f, -0.3f), new Piece("village_charpai", -0.22f, -0.18f), new Piece("tree_neem", -0.18f, -0.38f, 0.8f) },
            new[] { new Piece("village_house_2_s", -0.06f, 0.2f), new Piece("chhappar", -0.34f, -0.18f), new Piece("village_cow", -0.22f, -0.34f),
                    new Piece("village_haystack", 0.38f, 0.38f), new Piece("village_tree", -0.38f, -0.34f) },
        };

        private static readonly Piece[] Grove =
        {
            new Piece("tree_mango_mature", -0.22f, 0.22f, 0.55f), new Piece("tree_mango_mature", 0.22f, 0.2f, 0.55f), new Piece("tree_mango_mature", 0f, 0f, 0.55f),
            new Piece("tree_mango_mature", -0.2f, -0.22f, 0.55f), new Piece("tree_mango_mature", 0.22f, -0.2f, 0.55f),
        };

        private readonly Dictionary<int, List<SpriteRenderer>> _valley = new Dictionary<int, List<SpriteRenderer>>();
        private readonly Dictionary<int, string> _valleyKey = new Dictionary<int, string>();
        private readonly List<SpriteRenderer> _edgeFarmsteads = new List<SpriteRenderer>();

        /// <summary>A neighbour's acre's ground by its look.</summary>
        private void NeighbourGround(TileVm tv, SpriteRenderer ground, SpriteRenderer detail)
        {
            detail.sprite = null;
            ground.color = _tint;
            switch (tv.Neighbour)
            {
                case NeighbourLand.Field:
                case NeighbourLand.Ploughed:
                    ground.sprite = SpriteBank.GroundVariant("ground_soil", tv.X, tv.Y);
                    ground.color = _tint * SoilColour(tv);
                    break;
                case NeighbourLand.Scrub:
                    ground.sprite = SpriteBank.GroundVariant("ground_scrub", tv.X, tv.Y) ?? SpriteBank.Grass;
                    break;
                case NeighbourLand.Farmstead:
                    ground.sprite = SpriteBank.Rendered("ground_village_" + (tv.Draw % 2)) ?? SpriteBank.Grass;
                    break;
                default:
                    ground.sprite = SpriteBank.GroundVariant("ground_grass", tv.X, tv.Y);
                    detail.sprite = SpriteBank.GrassDetail(tv.Id);
                    detail.color = _tint;
                    break;
            }
        }

        /// <summary>What stands on each neighbour's acre, rebuilt only when its look changes (a new season, a purchase).</summary>
        private void RefreshValley(MapVm map)
        {
            foreach (TileVm tv in map.Tiles)
            {
                string key = tv.Kind == TileKind.Hill || tv.Kind == TileKind.Scrub || tv.Kind == TileKind.Forest ? "ring" : tv.Kind == TileKind.Estate ? (tv.Locked ? "estateClosed" : "estate") : tv.Meadow ? "meadow" : tv.Kind != TileKind.Unowned ? "" : tv.Locked ? "closed" : tv.Neighbour + ":" + tv.TubeWell + ":" + tv.Haystack;
                _valleyKey.TryGetValue(tv.Id, out string was);
                if (key != (was ?? ""))
                {
                    if (_valley.TryGetValue(tv.Id, out List<SpriteRenderer> old)) foreach (SpriteRenderer r in old) Destroy(r.gameObject);
                    _valley[tv.Id] = Pieces(tv);
                    _valleyKey[tv.Id] = key;
                }
                if (_valley.TryGetValue(tv.Id, out List<SpriteRenderer> list)) foreach (SpriteRenderer r in list) r.color = _tint;
            }
            foreach (SpriteRenderer r in _edgeFarmsteads) r.color = _tint;
            foreach (SpriteRenderer r in _estateWalls) r.color = _tint;
        }

        private readonly List<SpriteRenderer> _estateWalls = new List<SpriteRenderer>();

        /// <summary>The industrial estate's wall (spec 036 §3.1): along every edge of its acres that meets land that isn't the estate's, with a gate where its street meets the spur road. A field fence and hedge gate stand in until the estate's pictures are drawn (spec 036 §12).</summary>
        private void BuildEstateWalls(MapVm map)
        {
            foreach (TileVm t in map.Tiles)
            {
                if (t.Kind != TileKind.Estate) continue;
                EstateWall(map, t, t.X, t.Y - 1, "x", EdgeNE, 4);
                EstateWall(map, t, t.X + 1, t.Y, "y", EdgeSE, 88);
                EstateWall(map, t, t.X, t.Y + 1, "x", EdgeSW, 88);
                EstateWall(map, t, t.X - 1, t.Y, "y", EdgeNW, 4);
            }
        }

        private void EstateWall(MapVm map, TileVm t, int nx, int ny, string axis, Vector2 edge, int order)
        {
            TileVm n = map.At(nx, ny);
            if (n != null && n.Kind == TileKind.Estate) return;
            string sprite = n != null && n.Kind == TileKind.Road ? "hedge_gate_" + axis : "fence_" + axis;
            SpriteRenderer r = NewRenderer("estateWall", SpriteBank.Rendered(sprite), TileCentre(t.Id) + (Vector3)edge, Order(t.Id, _width, order, edge.y));
            r.color = _tint;
            _estateWalls.Add(r);
        }

        /// <summary>One sign for each estate plot, on the plot's first acre (est1 to est6 stand on one or two acres).</summary>
        private bool Plot(string parcelKey) { return parcelKey != null && parcelKey.StartsWith("est", System.StringComparison.Ordinal) && parcelKey != "est_street"; }

        private List<SpriteRenderer> Pieces(TileVm tv)
        {
            var list = new List<SpriteRenderer>();
            var pieces = new List<Piece>();
            // The ring's hills and scrub (spec 025 §3.4): a mound, or a bush and a tree; and closed land waiting for the Township is plain scrub.
            // A mound on one hill acre in three, as the valley's edge does: the render statistics showed a mound on every acre doubled the triangles.
            if (tv.Kind == TileKind.Forest)
            {
                // The tree belt (spec 036 §3.1): a neem and a mango an acre.
                list.Add(PieceOn(tv.Id, new Piece("tree_neem", -0.1f, 0.05f, 0.62f), 0));
                list.Add(PieceOn(tv.Id, new Piece("tree_mango_mature", 0.12f, -0.06f, 0.5f), 1));
                return list;
            }
            if (tv.Kind == TileKind.Estate)
            {
                // An estate plot carries a sign once the Town opens it (the plots' pictures come with US-302; the street none).
                if (!tv.Locked && tv.ParcelFirst && Plot(tv.ParcelKey)) list.Add(PieceOn(tv.Id, new Piece("sign_sale", 0f, 0.02f, 0.9f)));
                return list;
            }
            if (tv.Kind == TileKind.Hill) { if ((tv.X + tv.Y * 2) % 3 == 0) list.Add(PieceOn(tv.Id, new Piece("hill_" + (tv.Id % 3), 0f, 0f))); return list; }
            if (tv.Kind == TileKind.Scrub || tv.Kind == TileKind.Unowned && tv.Locked)
            {
                pieces.Add(new Piece("scrub", 0.2f, -0.12f));
                if (tv.Draw % 2 == 0 || tv.Kind == TileKind.Scrub) pieces.Add(new Piece("tree_babul", -0.12f, -0.18f));
                foreach (Piece q in pieces) list.Add(PieceOn(tv.Id, q, list.Count));
                return list;
            }
            if (tv.Kind != TileKind.Unowned) return list;
            if (tv.Meadow) { if (tv.Draw % 4 == 0) list.Add(PieceOn(tv.Id, new Piece("scrub", 0.2f, -0.12f))); return list; } // the ring's meadow: a bush on one acre in four (the render statistics)
            switch (tv.Neighbour)
            {
                case NeighbourLand.Farmstead: pieces.AddRange(Farmsteads[tv.Draw % Farmsteads.Length]); break;
                case NeighbourLand.Grove: pieces.AddRange(Grove); break;
                case NeighbourLand.Scrub:
                    pieces.Add(new Piece("scrub", 0.2f, -0.12f));
                    pieces.Add(new Piece("scrub", -0.22f, 0.2f));
                    pieces.Add(tv.Draw % 2 == 0 ? new Piece("tree_babul", -0.12f, -0.18f) : new Piece("tree_babul", 0.16f, 0.18f));
                    break;
            }
            if (tv.TubeWell) pieces.Add(new Piece("tubewell", 0.3f, 0.3f, 0.8f));
            if (tv.Haystack) pieces.Add(new Piece("village_haystack", -0.3f, 0.3f));
            foreach (Piece p in pieces) list.Add(PieceOn(tv.Id, p, list.Count));
            return list;
        }

        /// <summary>Groves of mango and the babul on scrub repeat across the valley, so each is drawn a little bigger or smaller (ADR 0186).</summary>
        private SpriteRenderer PieceOn(int tile, Piece p, int n = 0)
        {
            Vector3 pos = OnTile(tile, p.At);
            SpriteRenderer r = NewRenderer(p.Sprite, SpriteBank.Rendered(p.Sprite), pos, Order(tile, _width, 45, pos.y - TileCentre(tile).y));
            if (p.Sprite.Contains("tree")) _swayers.Add(r.transform);
            bool repeated = p.Sprite == "tree_babul" || p.Sprite == "tree_mango_mature";
            r.transform.localScale = Vector3.one * (repeated ? p.Scale * TreeSizes.Factor(tile, n) : p.Scale);
            r.color = _tint;
            OvalUnder(r);
            return r;
        }

        /// <summary>Farmsteads on the near edge's scrub too (ADR 0062 §2: the edge of the map).</summary>
        private void EdgeFarmstead(EdgeTile e, Vector3 centre)
        {
            Piece[] layout = Farmsteads[((e.X * 7 + e.Y * 3) % 4 + 4) % 4];
            foreach (Piece p in layout)
            {
                Vector3 pos = centre + new Vector3((p.At.x + p.At.y) * HalfWidth, (p.At.y - p.At.x) * _grid.HalfHeight, 0f);
                SpriteRenderer r = NewRenderer("edge" + p.Sprite, SpriteBank.Rendered(p.Sprite), pos, EdgeOrder(e.X, e.Y, 50) - Mathf.RoundToInt((pos.y - centre.y) * 100f));
                if (p.Sprite.Contains("tree")) _swayers.Add(r.transform);
                r.transform.localScale = Vector3.one * p.Scale;
                OvalUnder(r);
                _edgeFarmsteads.Add(r);
            }
        }

        // ---- your land at a glance (ADR 0062 §3) ----

        /// <summary>
        /// Round your land, redrawn when you buy or sell and with the season (the worn bunds follow the neighbours' fields): on each
        /// field's edge to land not yours, the hedge on its mud wall (a gate onto a road); a fresh bund between two of your fields;
        /// a corner stone at each corner of the boundary; worn bunds between neighbours' fields. The yard and the quarters keep their
        /// fence, the cattle acre its own hedge.
        /// </summary>
        private void RefreshBunds(MapVm map)
        {
            int owned = map.Season;
            foreach (TileVm t in map.Tiles) if (Yours(t.Kind)) owned = owned * 31 + t.Id + 1;
            _channels.Clear();
            foreach (BuildingVm b in map.Buildings) if (b.DefId == ChannelId) { _channels.Add(b.TileId); owned = owned * 37 + b.TileId + (map.Tiles[b.TileId].ChannelDry ? 11 : 7); }
            if (map.CanalDry) owned = owned * 41 + 3;
            if (owned == _bundsFor) { foreach (SpriteRenderer b in _bunds) b.color = _tint; return; }
            _bundsFor = owned;
            foreach (SpriteRenderer b in _bunds) Destroy(b.gameObject);
            _bunds.Clear();
            var stones = new HashSet<int>();
            foreach (TileVm t in map.Tiles)
            {
                int x = t.X, y = t.Y;
                if (t.Kind == TileKind.Farm)
                {
                    Edge(map, t.Id, x, y - 1, "x", EdgeNE, 4, false);
                    Edge(map, t.Id, x + 1, y, "y", EdgeSE, 88, true);
                    Edge(map, t.Id, x, y + 1, "x", EdgeSW, 88, true);
                    Edge(map, t.Id, x - 1, y, "y", EdgeNW, 4, false);
                }
                if (Yours(t.Kind))
                {
                    // The corners: N (x, y), E (x+1, y), S (x+1, y+1), W (x, y+1) in the grid of acre corners.
                    Stone(map, stones, t.Id, x, y, -1, -1, new Vector2(-0.5f, 0.5f));
                    Stone(map, stones, t.Id, x + 1, y, 1, -1, new Vector2(0.5f, 0.5f));
                    Stone(map, stones, t.Id, x + 1, y + 1, 1, 1, new Vector2(0.5f, -0.5f));
                    Stone(map, stones, t.Id, x, y + 1, -1, 1, new Vector2(-0.5f, -0.5f));
                }
                if (t.Kind == TileKind.Unowned)
                {
                    Worn(map, t, x + 1, y, "bund_worn_y", EdgeSE);
                    Worn(map, t, x, y + 1, "bund_worn_x", EdgeSW);
                }
            }
            DrawCanal(map);
        }

        private TileVm At(MapVm map, int x, int y) { return map.At(x, y); }

        /// <summary>One edge of your field: nothing to your yard, quarters or cattle acre; a fresh bund to your next field (drawn once, from the field behind); the hedge to anything else.</summary>
        private void Edge(MapVm map, int tile, int nx, int ny, string axis, Vector2 edge, int order, bool front)
        {
            if (WaterEdge(map, tile, nx, ny)) return; // the canal or a field channel runs here instead (spec 013 §3.1)
            TileVm n = At(map, nx, ny);
            if (n != null && Yours(n.Kind))
            {
                if (n.Kind != TileKind.Farm || !front) return;
                AddBund("bund_" + axis, tile, edge, CropBase + Order(tile, _width, order, edge.y));
                return;
            }
            string sprite = n != null && n.Kind == TileKind.Road ? "hedge_gate_" + axis : "hedge_" + axis;
            AddBund(sprite, tile, edge, Order(tile, _width, order, edge.y));
        }

        /// <summary>A corner stone where your land's corner meets land that isn't yours (once a corner).</summary>
        private void Stone(MapVm map, HashSet<int> stones, int tile, int vx, int vy, int dx, int dy, Vector2 corner)
        {
            int x = TX(tile), y = TY(tile);
            TileVm a = At(map, x + dx, y), b = At(map, x, y + dy), c = At(map, x + dx, y + dy);
            bool inside = a != null && Yours(a.Kind) && b != null && Yours(b.Kind) && c != null && Yours(c.Kind);
            if (inside || !stones.Add(vx * 1000 + vy)) return;
            Vector3 pos = OnTile(tile, corner);
            AddBund("corner_stone", tile, (Vector2)(pos - TileCentre(tile)), Order(tile, _width, 89, pos.y - TileCentre(tile).y));
        }

        /// <summary>A neighbour's old, grassed-over bund between two neighbours' acres when either is a field.</summary>
        private void Worn(MapVm map, TileVm t, int nx, int ny, string sprite, Vector2 edge)
        {
            if (WaterEdge(map, t.Id, nx, ny)) return;
            TileVm n = At(map, nx, ny);
            if (n == null || n.Kind != TileKind.Unowned || !Tilled(t) && !Tilled(n)) return;
            AddBund(sprite, t.Id, edge, CropBase + Order(t.Id, _width, 87, edge.y));
        }

        private static bool Tilled(TileVm t) { return t.Neighbour == NeighbourLand.Field || t.Neighbour == NeighbourLand.Ploughed; }

        private void AddBund(string sprite, int tile, Vector2 edge, int order)
        {
            SpriteRenderer r = NewRenderer(sprite, SpriteBank.Rendered(sprite), TileCentre(tile) + (Vector3)edge, order);
            r.color = _tint;
            _bunds.Add(r);
        }
    }
}
