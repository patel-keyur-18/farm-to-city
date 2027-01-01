using System.Collections.Generic;
using Game.Presentation.Art;
using Game.Presentation.Motion;
using Sim.View.Content;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    public enum HitKind
    {
        None = 0,
        Tile = 1,
        Slot = 2,
        Bed = 3,
        Hut = 4,

        /// <summary>A hand's hut (Id = building id) or one being built (Id = −construction id).</summary>
        HandHut = 5,

        /// <summary>The trader's truck (opens the Store) and the supermarket's van (opens the Orders), spec 011 §7.</summary>
        Truck = 6,
        Van = 7,
    }

    /// <summary>What a tap landed on: a tile, a tree slot, a garden bed or the hut (the store).</summary>
    public readonly struct Hit
    {
        public HitKind Kind { get; }
        public long Id { get; }

        public Hit(HitKind kind, long id)
        {
            Kind = kind;
            Id = id;
        }

        public static readonly Hit None = new Hit(HitKind.None, 0);
    }

    /// <summary>
    /// Draws the isometric homestead from the map view model (spec 008 §3.4): Kenney ground tiles with painted detail, crops in three
    /// stages, trees, the kitchen-garden beds, the hut and the well, markers for ready, spoiling and pests, a selection ring, and the
    /// day and season tint. Sprites are created once and updated in place each refresh; motion (pop-in, bobbing markers, the tap
    /// squash) is code-driven tweens. The simulation never waits for any of it.
    /// </summary>
    public sealed partial class MapPresenter : MonoBehaviour
    {
        private const float HalfWidth = 0.5f;

        // Where things sit inside a tile, in world units from the tile centre (y up).
        private static readonly Vector2[] EdgeSlots = { new Vector2(-0.36f, -0.02f), new Vector2(0.36f, -0.02f) }; // the acre's left and right corners
        // The 2-acre yard (ADR 0040). The back acre: the house, the well beside it, two trees. The front acre, where the door faces:
        // the kitchen garden, the tulsi planter, the woodpile and two more trees (the straw lives on the cattle acre, ADR 0064). Offsets are from each tile's centre.
        private static readonly Vector2 HutSpot = new Vector2(-0.04f, 0.04f), WellSpot = new Vector2(0.35f, 0.0f);
        private static readonly int[] YardTreeTile = { 0, 0, 1, 1 }; // which yard acre each of the 4 yard tree places is drawn on
        // The house acre: its left corner, and in front of the house beside the well (never behind the roof). The front acre: its
        // left corner, and its bottom corner clear of the beds and the woodpile.
        private static readonly Vector2[] YardSlots = { new Vector2(-0.42f, -0.04f), new Vector2(0.22f, -0.15f), new Vector2(-0.40f, 0.02f), new Vector2(-0.10f, -0.21f) };
        private static readonly Vector2[] BedSpots = { new Vector2(-0.16f, 0.06f), new Vector2(0.06f, -0.05f) }; // every home keeps two (ADR 0292)
        private static readonly Vector2 TulsiSpot = new Vector2(0.10f, 0.15f), WoodpileSpot = new Vector2(0.20f, -0.14f);

        /// <summary>The two hut places of the labour quarters (ADR 0040).</summary>
        // A hand's hut is a one-room hut: drawn at 75% so it reads smaller than the founder's house, and the two places sit apart along
        // the quarters' long axis so two huts never crowd each other (owner, device run 1).
        private const float HandHutScale = 0.75f;
        private static readonly Vector2[] QuartersPlaces = { new Vector2(-0.25f, 0.03f), new Vector2(0.25f, -0.03f) };

        // Edge midpoints from a tile's centre: NE and SW edges run along the tile's x axis (fence_x), SE and NW along y (fence_y).
        private static readonly Vector2 EdgeNE = new Vector2(0.25f, 0.125f), EdgeSE = new Vector2(0.25f, -0.125f), EdgeSW = new Vector2(-0.25f, -0.125f), EdgeNW = new Vector2(-0.25f, 0.125f);

        private sealed class PersonView
        {
            public SpriteRenderer Body, Shadow;
            public string Sprite; // person_<kind>
            public string Facing = "_front";
            public Vector3 Pos, Target, Home;
            public readonly List<int> Patrol = new List<int>();
            public int PatrolIndex, PointsLeft;
            public long Business; // a business worker's own business (0 for everyone else): its counter, never a hoe
            public int WorkTile = -1; // the field being worked, or −1 at home
            public float WorkStart = -1f, WorkFor;
            public bool Leaving, Festival; // Festival: standing in the festival's crowd (spec 026 §3.1)
            public Vector3? LeaveTo; // the way out: the west edge for a neighbour, their door for your people; null: in where they stand (a shop's customer)
            public float Phase;

            // Going in and coming out (spec 034 §3.4): a fade over FadeSeconds from FadeStart, in or out; −1 none.
            public float FadeStart = -1f;
            public bool FadingIn;
            public bool AtBuilding; // at a business, the school or a shop's counter: the weather sends them in where they stand

            // A walk to the well or the shop and back: 0 none, 1 going, 2 there, 3 coming back; once per errand hour.
            public int ErrandStep;
            public long ErrandDone = -1;
            public float ErrandUntil;
        }

        /// <summary>Going in or coming out of a door takes this long (spec 034 §3.4).</summary>
        private const float FadeSeconds = 0.3f;

        private readonly Dictionary<long, SpriteRenderer> _handHuts = new Dictionary<long, SpriteRenderer>();
        private readonly Dictionary<long, int> _hutTile = new Dictionary<long, int>();
        private readonly List<SpriteRenderer> _props = new List<SpriteRenderer>();
        private readonly List<int> _yardTiles = new List<int>();
        private readonly Dictionary<long, SpriteRenderer> _sites = new Dictionary<long, SpriteRenderer>();
        private readonly Dictionary<string, PersonView> _people = new Dictionary<string, PersonView>();
        private SpriteRenderer _ghost, _ghostRing;

        private sealed class Spot
        {
            public SpriteRenderer Renderer;
            public SpriteRenderer Marker;
            public Vector3 Home;
            public Sprite Last;
            public string LastKey;
            public bool Empty; // a tree place with no tree (drawn as a planting spot when on the player's land)
        }

        private Tweens _tweens;
        private UiDef _ui;
        private IsoGrid _grid;
        private int _width, _height, _highwayRow, _legacyX;
        private bool _riverInside;
        private readonly List<SpriteRenderer> _ground = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _detail = new List<SpriteRenderer>();
        private readonly List<Spot> _crops = new List<Spot>();
        private readonly List<SpriteRenderer> _signs = new List<SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> _places = new Dictionary<int, SpriteRenderer>();
        private readonly List<SpriteRenderer> _bunds = new List<SpriteRenderer>();
        private int _bundsFor = -1; // the owned acres the bunds were drawn for

        // The valley past the map (spec 010 §3.6): flat tiles sorted with the map's own (so the front ones hide its block sides),
        // the season's crop on the edge fields, hills and scrub; the camera's background is the meadow.
        private sealed class EdgeSpot
        {
            public EdgeTile Tile;
            public SpriteRenderer Ground, Crop, Decor;
        }
        private readonly List<EdgeSpot> _edge = new List<EdgeSpot>();
        private static readonly Color Meadow = new Color(138 / 255f, 179 / 255f, 71 / 255f, 1f);
        private readonly Dictionary<long, Spot> _slots = new Dictionary<long, Spot>();
        private readonly Dictionary<long, Spot> _beds = new Dictionary<long, Spot>();
        private readonly List<SpriteRenderer> _buildings = new List<SpriteRenderer>();
        private readonly Dictionary<long, Vector2> _slotWorld = new Dictionary<long, Vector2>(), _bedWorld = new Dictionary<long, Vector2>();
        private Vector2 _hutWorld, _wellWorld;
        private int _wellTile = -1;
        private SpriteRenderer _ring;
        private SpriteRenderer _arrow;
        private Hit _arrowHit = Hit.None;
        private int _ringTile = -1;
        private Color _tint = Color.white;
        private bool _built;

        public IsoGrid Grid { get { return _grid; } }

        /// <summary>The storm's wind now, from the weather (−1 to 1 times its gust; 0 when still): trees lean, crops ripple (ADR 0083, US-222).</summary>
        public float Gust { get; set; }
        private bool _swaying;

        /// <summary>Everything the map draws, valley edge included: where the weather's ground layers (rime, cloud shadows) lie.</summary>
        public Bounds WorldBounds()
        {
            var b = new Bounds(TileCentre(0), Vector3.zero);
            foreach (EdgeSpot e in _edge) b.Encapsulate(e.Ground.bounds);
            foreach (Spot s in _crops) if (s.Renderer != null) b.Encapsulate(s.Renderer.bounds);
            return b;
        }

        /// <summary>The material map sprites draw with (the 2D renderer's default), for the weather's particles.</summary>
        public Material SpriteMaterial() { return _ring.sharedMaterial; }

        /// <summary>
        /// Gusts (spec 008 §3.4): each tree leans from its base by up to 4° and each crop's rows ripple a little, every one a little out of
        /// step; set back upright when the wind drops.
        /// </summary>
        private void Sway()
        {
            if (Gust == 0f && !_swaying) return;
            _swaying = Gust != 0f;
            float t = Time.unscaledTime;
            int i = 0;
            foreach (KeyValuePair<long, Spot> kv in _slots)
            {
                Transform tr = kv.Value.Renderer.transform;
                float lean = Gust * 4f * (0.8f + 0.2f * Mathf.Sin(t * 3f + i++ * 1.7f));
                tr.localRotation = Quaternion.Euler(0, 0, -lean);
            }
            _swayers.RemoveAll(x => x == null); // a valley acre redrawn since
            foreach (Transform tr in _swayers) { float lean = Gust * 4f * (0.8f + 0.2f * Mathf.Sin(t * 3f + i++ * 1.3f)); tr.localRotation = Quaternion.Euler(0, 0, -lean); }
            foreach (Spot s in _crops)
            {
                if (s.Renderer == null) continue;
                float ripple = 1f - Mathf.Abs(Gust) * 0.12f * (0.5f + 0.5f * Mathf.Sin(t * 4f + i++ * 0.9f));
                s.Renderer.transform.localScale = new Vector3(1f, ripple, 1f);
            }
        }

        /// <summary>The valley's and village's own trees (neem, mango, babul), leaning with the farm's.</summary>
        private readonly List<Transform> _swayers = new List<Transform>();

        public static MapPresenter Create(Transform parent, Tweens tweens, UiDef ui)
        {
            var go = new GameObject("Map");
            go.transform.SetParent(parent, false);
            MapPresenter m = go.AddComponent<MapPresenter>();
            m._tweens = tweens;
            m._ui = ui;
            return m;
        }

        private Vector3 TileCentre(int tile)
        {
            (float x, float y) = _grid.Centre(TX(tile), TY(tile));
            return new Vector3(x, y, 0);
        }

        private const int GroundBase = -20000;

        /// <summary>Crops grow on the land: above all of it, below everyone and everything that stands on it (owner, Sprint 10 review).</summary>
        private const int CropBase = -10000;

        // Tile ids are stable and no longer y × width + x (the ring's tiles follow the 16 × 12 map's, ADR 0125): where a tile stands comes from the map.
        private static int[] s_tx = new int[0], s_ty = new int[0];
        private int[] _tileAt = new int[0];
        private static int TX(int tile) { return s_tx[tile]; }
        private static int TY(int tile) { return s_ty[tile]; }

        /// <summary>The tile at a place on the grid, or −1.</summary>
        /// <summary>The tile in a grid cell (<c>y × width + x</c>, what <see cref="IsoGrid.Pick"/> returns), or −1.</summary>
        public int TileOfCell(int cell) { return cell < 0 || cell >= _tileAt.Length ? -1 : _tileAt[cell]; }

        private int TileAt(int x, int y) { return x < 0 || y < 0 || x >= _width || y >= _height ? -1 : _tileAt[y * _width + x]; }

        private static int Order(int tile, int width, int offset = 0, float offY = 0f) { return (TX(tile) + TY(tile)) * 100 + offset - Mathf.RoundToInt(offY * 100f); }

        private SpriteRenderer NewRenderer(string name, Sprite sprite, Vector3 position, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.position = position;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        private void Build(MapVm map)
        {
            _width = map.Width;
            _height = map.Height;
            _highwayRow = map.HighwayRow;
            _legacyX = map.LegacyX;
            _riverInside = map.TownRingMap;
            s_tx = new int[map.Tiles.Count];
            s_ty = new int[map.Tiles.Count];
            _tileAt = new int[map.Width * map.Height];
            foreach (TileVm t in map.Tiles) { s_tx[t.Id] = t.X; s_ty[t.Id] = t.Y; _tileAt[t.Y * map.Width + t.X] = t.Id; }
            _grid = new IsoGrid(map.Width, map.Height, HalfWidth);
            foreach (TileVm t in map.Tiles) if (t.Kind == TileKind.Yard) _yardTiles.Add(t.Id);
            foreach (TileVm t in map.Tiles)
            {
                Vector3 c = TileCentre(t.Id);
                // The land is drawn below everything that stands on it (owner, device run): a person on a tile's back half, or at
                // the map's edge, sorts above the row behind but would otherwise go under the land of their own tile.
                _ground.Add(NewRenderer("ground" + t.Id, SpriteBank.Grass, c, GroundBase + Order(t.Id, _width)));
                _detail.Add(NewRenderer("detail" + t.Id, null, c, GroundBase + Order(t.Id, _width, 1)));
                _signs.Add(NewRenderer("sign" + t.Id, SpriteBank.Sign, c + new Vector3(0.0f, 0.06f, 0), Order(t.Id, _width, 30)));
                _signs[_signs.Count - 1].transform.localScale = Vector3.one * 0.5f;
                _signs[_signs.Count - 1].gameObject.SetActive(false);
                var crop = new Spot { Home = c, Renderer = NewRenderer("crop" + t.Id, null, c, CropBase + Order(t.Id, _width, 20)) };
                crop.Marker = NewRenderer("mark" + t.Id, null, c + new Vector3(0.02f, 0.34f, 0), Order(t.Id, _width, 90));
                _crops.Add(crop);
            }
            BuildVillage(map);
            BuildEstateWalls(map);
            BuildEdge();
            foreach (SlotVm s in map.Slots) NewSlot(s);
            foreach (BedVm b in map.Beds) NewBed(b);
            foreach (BuildingVm b in map.Buildings)
            {
                // Only the house and the well are fixed here; hands' huts (already built in a loaded town) are RefreshHandHuts' job,
                // or each would be drawn twice, full size, at the well's spot.
                if (b.DefId != "hut" && b.DefId != "well") continue;
                bool hut = b.DefId == "hut";
                Vector2 off = hut ? HutSpot : WellSpot;
                Vector3 pos = TileCentre(b.TileId) + (Vector3)off;
                Sprite rendered = SpriteBank.Rendered(b.DefId);
                SpriteRenderer r = NewRenderer(b.DefId, rendered != null ? rendered : hut ? SpriteBank.Hut : SpriteBank.Well, pos, Order(b.TileId, _width, 45, off.y));
                r.transform.localScale = Vector3.one * (rendered != null ? 1f : hut ? 0.62f : 0.5f);
                if (rendered != null)
                {
                    SpriteRenderer shadow = NewRenderer(b.DefId + "Shadow", SpriteBank.ContactShadow, pos, Order(b.TileId, _width, 44, off.y));
                    shadow.transform.localScale = new Vector3(hut ? 0.62f : 0.26f, hut ? 0.62f : 0.26f, 1f);
                }
                _buildings.Add(r);
                if (hut) _hutWorld = pos; else { _wellWorld = pos; _wellTile = b.TileId; }
            }
            BuildYardDressing(map);
            BuildCattleAcre(map);
            _ring = NewRenderer("ring", SpriteBank.SelectionRing, Vector3.zero, 9000);
            _ring.gameObject.SetActive(false);
            _arrow = NewRenderer("guideArrow", SpriteBank.GuideArrow, Vector3.zero, 9500);
            _arrow.gameObject.SetActive(false);
            _built = true;
        }

        /// <summary>A garden bed's spot on the front yard acre, beside the hut.</summary>
        private Spot NewBed(BedVm b)
        {
            int yard = _yardTiles[_yardTiles.Count - 1]; // the front yard acre
            Vector2 off = BedSpots[Mathf.Min(_beds.Count, BedSpots.Length - 1)];
            Vector3 pos = TileCentre(yard) + (Vector3)off;
            var spot = new Spot { Home = pos, Renderer = NewRenderer("bed" + b.Id, SpriteBank.Bed(null, CropStage.None), pos, Order(yard, _width, 40, off.y)) };
            spot.Renderer.transform.localScale = Vector3.one * 0.64f;
            spot.Marker = NewRenderer("bedMark" + b.Id, null, pos + new Vector3(0, 0.3f, 0), Order(yard, _width, 93, off.y)); // nearer markers in front
            _beds[b.Id] = spot;
            _bedWorld[b.Id] = pos;
            return spot;
        }

        /// <summary>The founder's home as its step, or the next step's site while it is built (spec 034 §3.3, US-290); the contact shadow stays the hut's.</summary>
        private void RefreshHome(MapVm map)
        {
            if (map.HomePicture == _homeFor) return;
            foreach (SpriteRenderer r in _buildings)
            {
                if (r.name != "hut") continue;
                Sprite s = SpriteBank.Rendered(map.HomePicture) ?? SpriteBank.Rendered("hut");
                if (s == null) return;
                r.sprite = s;
                _homeFor = map.HomePicture;
            }
        }

        private string _homeFor = "hut";

        /// <summary>A tree place's spot: at the start, and for each new field-edge place when you buy land.</summary>
        private Spot NewSlot(SlotVm s)
        {
            int i = Mathf.Min(s.Index, YardSlots.Length - 1);
            Vector2 off = s.Yard ? YardSlots[i] : EdgeSlots[Mathf.Min(s.Index, EdgeSlots.Length - 1)];
            int drawTile = s.Yard ? _yardTiles[Mathf.Min(YardTreeTile[i], _yardTiles.Count - 1)] : s.TileId;
            Vector3 pos = TileCentre(drawTile) + (Vector3)off;
            var spot = new Spot { Home = pos, Renderer = NewRenderer("slot" + s.Id, null, pos, Order(drawTile, _width, 50, off.y)) };
            spot.Renderer.transform.localScale = Vector3.one * (s.Yard ? 0.62f : 0.5f);
            spot.Marker = NewRenderer("slotMark" + s.Id, null, pos + new Vector3(0, s.Yard ? 0.5f : 0.42f, 0), Order(drawTile, _width, 92, off.y));
            _slots[s.Id] = spot;
            _slotWorld[s.Id] = pos;
            return spot;
        }

        private static int EdgeOrder(int x, int y, int offset = 0) { return (x + y) * 100 + offset; }

        private void BuildEdge()
        {
            foreach (EdgeTile e in Sim.View.Views.EdgeView.Tiles(_width, _height, _riverInside, _highwayRow))
            {
                (float wx, float wy) = _grid.Centre(e.X, e.Y);
                var c = new Vector3(wx, wy, 0);
                string ground = e.Kind == EdgeKind.River ? "edge_water" : e.Kind == EdgeKind.Field ? "edge_soil" : e.Kind == EdgeKind.Road ? "edge_road" : "edge_grass";
                var v = new EdgeSpot { Tile = e, Ground = NewRenderer("edge" + e.X + "_" + e.Y, SpriteBank.Rendered(ground), c, GroundBase + EdgeOrder(e.X, e.Y)) };
                if (e.Kind == EdgeKind.Field) v.Crop = NewRenderer("edgeCrop", null, c, CropBase + EdgeOrder(e.X, e.Y, 20));
                string decor = null;
                float scale = 1f;
                if (e.Kind == EdgeKind.Hill && e.X <= -2 && ((e.Y - e.X * 2) % 4 + 4) % 4 == 0) decor = "hill_" + ((e.Y + 30) % 3);
                if (e.Kind == EdgeKind.Scrub) decor = "scrub";
                if (e.Kind == EdgeKind.Farmstead) EdgeFarmstead(e, c);
                if (e.Kind == EdgeKind.FarBank && (e.X + e.Y) % 3 == 0) { decor = "tree_mango_mature"; scale = 0.55f * Sim.View.Views.TreeSizes.Factor(e.X, e.Y); }
                if (decor != null)
                {
                    v.Decor = NewRenderer("edgeDecor", SpriteBank.Rendered(decor), c, EdgeOrder(e.X, e.Y, 50));
                    if (decor.StartsWith("tree", System.StringComparison.Ordinal)) _swayers.Add(v.Decor.transform);
                    v.Decor.transform.localScale = Vector3.one * scale;
                }
                _edge.Add(v);
            }
        }

        public void Refresh(MapVm map, bool animate)
        {
            if (!_built) Build(map);
            Rgb t = Tint.Map(_ui, map.Season, map.SecondOfDay);
            _tint = new Color(t.R, t.G, t.B, 1f);
            if (Camera.main != null) Camera.main.backgroundColor = _tint * Meadow; // never sky-blue past the map (spec 010 §3.6)
            foreach (EdgeSpot e in _edge)
            {
                e.Ground.color = _tint;
                if (e.Tile.Kind == EdgeKind.Road && e.Tile.Y == _highwayRow) e.Ground.sprite = SpriteBank.Rendered("edge_paved"); // the highway on past the map's ends, paved as inside it (the Town ring, spec 036 §3.1)
                if (e.Crop != null)
                {
                    string crop = Sim.View.Views.EdgeView.Crop(e.Tile.X, e.Tile.Y, map.Season);
                    e.Crop.sprite = crop == null ? null : SpriteBank.Crop(crop, CropStage.Growing2);
                    e.Ground.sprite = SpriteBank.Rendered(crop == null ? "edge_grass" : "edge_soil"); // fallow lies under grass
                    e.Crop.color = _tint;
                }
                if (e.Decor != null) e.Decor.color = _tint;
            }
            foreach (KeyValuePair<int, SpriteRenderer> p in _places) p.Value.color = _tint;
            foreach (SpriteRenderer r in _villageProps) r.color = _tint;
            RefreshBunds(map);
            RefreshValley(map);

            foreach (TileVm tv in map.Tiles)
            {
                SpriteRenderer ground = _ground[tv.Id], detail = _detail[tv.Id];
                switch (tv.Kind)
                {
                    case TileKind.Unowned:
                        // A neighbour's acre (spec 010 §3.7, ADR 0062): by its look, never greyed out.
                        NeighbourGround(tv, ground, detail);
                        break;
                    case TileKind.Road:
                        if (tv.Avenue) { Avenue(ground, detail, tv, SpriteBank.Rendered("ground_avenue_" + tv.RoadLinks) ?? SpriteBank.Rendered("ground_avenue_3")); break; }
                        ground.sprite = (tv.Surface > 0 ? SpriteBank.Rendered(SurfacePicture(tv.Surface) + tv.RoadLinks) : tv.Paved ? SpriteBank.Rendered("ground_paved_" + tv.RoadLinks) : null) ?? SpriteBank.Rendered("ground_road_" + tv.RoadLinks) ?? SpriteBank.Rendered("ground_road_3");
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Village:
                        ground.sprite = VillageGround(tv); // worn grass, streets and yards (ADR 0061)
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Commons:
                        ground.sprite = SpriteBank.Rendered("ground_commons");
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Bank:
                        ground.sprite = SpriteBank.Rendered(tv.X == _legacyX + 8 ? "ground_bank_1" : "ground_bank_0"); // the ghat, up from the village
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    // The ring (spec 025 §3.4): the same ground as the valley's edge, so the new land reads as the same country.
                    case TileKind.Hill:
                    case TileKind.Scrub:
                    case TileKind.Forest:
                        ground.sprite = SpriteBank.Rendered("edge_grass");
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Estate:
                        // The industrial estate (spec 036 §3.1): a paved street down its middle, bare earth plots either side.
                        ground.sprite = tv.ParcelKey == "est_street" ? SpriteBank.Rendered("ground_paved_12") ?? SpriteBank.Rendered("edge_earth") : SpriteBank.Rendered("edge_earth");
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.River:
                        ground.sprite = SpriteBank.Rendered("edge_water");
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Highway:
                        // Where a road comes down to it, a junction; else the same strip as beyond the map's edge.
                        ground.sprite = (tv.RoadLinks == 3 ? null : SpriteBank.Rendered("ground_paved_" + tv.RoadLinks)) ?? SpriteBank.Rendered("edge_paved") ?? SpriteBank.Rendered("edge_road");
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Lane:
                        // A track until the town builds the section, then a dirt road along the lane (links down the column: y + 1 and y − 1).
                        if (tv.Avenue) { Avenue(ground, detail, tv, SpriteBank.Rendered("ground_avenue_12")); break; }
                        ground.sprite = tv.Surface > 0 ? SpriteBank.Rendered(SurfacePicture(tv.Surface) + "12") ?? SpriteBank.Rendered("ground_road_12") : tv.LaneBuilt ? SpriteBank.Rendered("ground_road_12") ?? SpriteBank.Rendered("ground_road_3") : SpriteBank.Rendered("ground_commons");
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Quarters:
                        // Beaten earth: the hands' compound.
                        ground.sprite = SpriteBank.GroundVariant("ground_earth", tv.X, tv.Y);
                        ground.color = _tint * new Color(0.95f, 0.86f, 0.70f, 1f);
                        detail.sprite = null;
                        break;
                    case TileKind.Cattle:
                        // Poor, sandy land under thin grass (ADR 0064); its pieces are MapPresenter.Cattle's.
                        ground.sprite = SpriteBank.Rendered("ground_cattle") ?? SpriteBank.Grass;
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    case TileKind.Yard:
                        ground.sprite = SpriteBank.GroundVariant("ground_grass", tv.X, tv.Y);
                        ground.color = _tint * new Color(1.02f, 1.0f, 0.9f, 1f);
                        detail.sprite = SpriteBank.GrassDetail(tv.Id);
                        detail.color = _tint;
                        break;
                    case TileKind.Farm when tv.Houses > 0 || tv.Business:
                        // A homestead acre (spec 014): grass and beaten earth round the houses, no furrows.
                        ground.sprite = SpriteBank.Rendered("ground_village_" + ((tv.X + tv.Y) % 2)) ?? SpriteBank.Grass;
                        ground.color = _tint;
                        detail.sprite = null;
                        break;
                    default:
                        ground.sprite = SpriteBank.GroundVariant("ground_soil", tv.X, tv.Y);
                        ground.color = _tint * SoilColour(tv);
                        detail.sprite = null; // the furrows are modelled on the Blender soil
                        detail.color = _tint;
                        break;
                }
                _signs[tv.Id].gameObject.SetActive(tv.ForSaleSign);
                _signs[tv.Id].color = _tint;

                Spot crop = _crops[tv.Id];
                Sprite cs = tv.CropId != null ? SpriteBank.Crop(tv.CropId, tv.Stage, tv.FodderCut) : tv.NeighbourCrop != null ? SpriteBank.Crop(tv.NeighbourCrop, CropStage.Growing2) : null;
                Apply(crop.Renderer, crop, cs, (tv.CropId ?? "n" + tv.NeighbourCrop) + ":" + tv.Stage, animate);
                crop.Renderer.color = _tint;
                Sprite ms = tv.Stage == CropStage.Ready ? SpriteBank.MarkerReady : tv.Stage == CropStage.Spoiling ? SpriteBank.MarkerSpoiling
                    : tv.PestWarning ? SpriteBank.MarkerPest : null;
                Apply(crop.Marker, crop, ms, "m:" + ms?.name, animate, markerOnly: true);
                crop.Marker.color = Color.white;
            }

            // Places come with land you buy and go with land you sell.
            var slotIds = new HashSet<long>();
            foreach (SlotVm s in map.Slots) slotIds.Add(s.Id);
            var goneSlots = new List<long>();
            foreach (KeyValuePair<long, Spot> kv in _slots) if (!slotIds.Contains(kv.Key)) goneSlots.Add(kv.Key);
            foreach (long id in goneSlots)
            {
                Destroy(_slots[id].Renderer.gameObject);
                Destroy(_slots[id].Marker.gameObject);
                _slots.Remove(id);
                _slotWorld.Remove(id);
            }
            foreach (SlotVm s in map.Slots)
            {
                if (!_slots.TryGetValue(s.Id, out Spot spot)) spot = NewSlot(s);
                bool empty = s.Stage == TreeStage.Empty;
                Sprite ts = empty ? (s.Owned ? SpriteBank.PlantingSpot : null) : SpriteBank.Tree(s.TreeId, s.Stage);
                bool planted = spot.Empty && !empty && spot.Renderer.sprite != null;
                Apply(spot.Renderer, spot, ts, s.TreeId + ":" + s.Stage, animate);
                if (animate && planted) Pop(spot.Renderer.transform, spot.Renderer.transform.localScale.x); // the sapling pops in over the spot
                spot.Empty = empty;
                spot.Renderer.color = _tint;
                Sprite ms = s.Stage == TreeStage.Ripe ? SpriteBank.MarkerReady : s.Stage == TreeStage.Spoiling ? SpriteBank.MarkerSpoiling : null;
                Apply(spot.Marker, spot, ms, "m:" + ms?.name, animate, markerOnly: true);
            }

            // A town switch, New game or import can bring beds with other ids: the gone ones are destroyed.
            var bedIds = new HashSet<long>();
            foreach (BedVm b in map.Beds) bedIds.Add(b.Id);
            var goneBeds = new List<long>();
            foreach (KeyValuePair<long, Spot> kv in _beds) if (!bedIds.Contains(kv.Key)) goneBeds.Add(kv.Key);
            foreach (long id in goneBeds)
            {
                Destroy(_beds[id].Renderer.gameObject);
                Destroy(_beds[id].Marker.gameObject);
                _beds.Remove(id);
                _bedWorld.Remove(id);
            }
            foreach (BedVm b in map.Beds)
            {
                if (!_beds.TryGetValue(b.Id, out Spot spot)) spot = NewBed(b);
                Sprite bs = SpriteBank.Bed(b.CropId, b.Stage);
                if (spot.Renderer.sprite != bs)
                {
                    bool grew = spot.Renderer.sprite != null && b.Stage != CropStage.None && spot.LastKey != null && spot.LastKey.EndsWith("None");
                    spot.Renderer.sprite = bs;
                    if (animate && grew) Pop(spot.Renderer.transform, 0.5f);
                }
                spot.LastKey = b.CropId + ":" + b.Stage;
                spot.Renderer.color = _tint;
                Sprite ms = b.Stage == CropStage.Ready ? SpriteBank.MarkerReady : b.Stage == CropStage.Spoiling ? SpriteBank.MarkerSpoiling : null;
                Apply(spot.Marker, spot, ms, "m:" + ms?.name, animate, markerOnly: true);
            }
            foreach (SpriteRenderer r in _buildings) r.color = _tint;
            foreach (SpriteRenderer r in _props) r.color = _tint;
            RefreshHome(map);
            RefreshIrrigation(map);
            RefreshMachines(map);
            RefreshOrchards(map, animate);
            RefreshHandHuts(map, animate);
            RefreshFires(map);
            RefreshHouses(map, animate);
            RefreshBusinesses(map, animate);
            RefreshPitches(map, animate);
            RefreshLamps(map);
            RefreshSchool(map);
            RefreshClinic(map);
            RefreshPeople(map, animate);
            RefreshVehicles(map, animate);
            RefreshCattleAcre(map, animate);
        }

        // ---- hands' huts, building sites and people (ADR 0039 §2, §8) ----

        /// <summary>
        /// The yard's props and the fence (ADR 0040): a tulsi planter by the door and a woodpile on the front acre (the straw lives on the
        /// cattle acre, ADR 0064, so the yard keeps no haystack), and a
        /// low bamboo fence wherever the yard or the quarters meet land that isn't yours (open to your fields and between them).
        /// </summary>
        private void BuildYardDressing(MapVm map)
        {
            if (_yardTiles.Count == 0) return;
            int front = _yardTiles[_yardTiles.Count - 1];
            Prop("tulsi", front, TulsiSpot, 46);
            Prop("woodpile", front, WoodpileSpot, 46);
            foreach (TileVm t in map.Tiles)
            {
                if (t.Kind != TileKind.Yard && t.Kind != TileKind.Quarters) continue;
                int x = t.X, y = t.Y;
                Fence(map, t.Id, x, y - 1, "fence_x", EdgeNE, 4);
                Fence(map, t.Id, x + 1, y, "fence_y", EdgeSE, 88);
                Fence(map, t.Id, x, y + 1, "fence_x", EdgeSW, 88);
                Fence(map, t.Id, x - 1, y, "fence_y", EdgeNW, 4);
            }
        }

        private static bool Yours(TileKind k) { return k == TileKind.Farm || k == TileKind.Yard || k == TileKind.Quarters || k == TileKind.Cattle; }

        private void Prop(string sprite, int tile, Vector2 off, int order)
        {
            Sprite s = SpriteBank.Rendered(sprite);
            if (s == null) return;
            Vector3 pos = TileCentre(tile) + (Vector3)off;
            _props.Add(NewRenderer(sprite, s, pos, Order(tile, _width, order, off.y)));
        }

        private void Fence(MapVm map, int tile, int nx, int ny, string sprite, Vector2 edge, int order)
        {
            bool inside = nx >= 0 && ny >= 0 && nx < _width && ny < _height;
            if (inside && map.At(nx, ny).Kind != TileKind.Unowned) return; // open to your own land
            Prop(sprite, tile, edge, order);
        }

        /// <summary>An avenue's acre (spec 053 §3.6): its picture by its shape, with cracks or potholes laid over the tar when it is worn.</summary>
        private void Avenue(SpriteRenderer ground, SpriteRenderer detail, TileVm tv, Sprite picture)
        {
            ground.sprite = picture;
            ground.color = _tint;
            detail.sprite = tv.Surface == 1 ? null : SpriteBank.Rendered(tv.Surface == 2 ? "avenue_worn" : "avenue_potholed");
            detail.color = _tint;
        }

        /// <summary>The picture of a named road's surface (spec 039 §3.3): paved, worn or potholed, each by its shape.</summary>
        private static string SurfacePicture(int surface) { return surface == 1 ? "ground_paved_" : surface == 2 ? "ground_worn_" : "ground_potholed_"; }

        private Vector3 HandHutWorld(int tile, int place) { return TileCentre(tile) + (Vector3)QuartersPlaces[Mathf.Clamp(place, 0, QuartersPlaces.Length - 1)]; }

        private SpriteRenderer NewHutRenderer(string name, string sprite, int tile)
        {
            SpriteRenderer r = NewRenderer(name, SpriteBank.Rendered(sprite) ?? SpriteBank.Hut, TileCentre(tile), 0);
            r.transform.localScale = Vector3.one * HandHutScale;
            SpriteRenderer shadow = NewRenderer(name + "Shadow", SpriteBank.ContactShadow, TileCentre(tile), 0, r.transform);
            shadow.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            return r;
        }

        /// <summary>Puts a hut (or a building site) on its place: huts in id order first, then sites, on each quarters acre.</summary>
        private void Place(SpriteRenderer r, int tile, int place)
        {
            Vector2 off = QuartersPlaces[Mathf.Clamp(place, 0, QuartersPlaces.Length - 1)];
            r.transform.position = HandHutWorld(tile, place);
            r.sortingOrder = Order(tile, _width, 45, off.y);
            SpriteRenderer shadow = r.transform.childCount > 0 ? r.transform.GetChild(0).GetComponent<SpriteRenderer>() : null;
            if (shadow != null) shadow.sortingOrder = r.sortingOrder - 1;
        }

        private int PlacesUsed(int tile)
        {
            int n = 0;
            foreach (KeyValuePair<long, int> kv in _hutTile) if (kv.Value == tile) n++;
            return n;
        }

        /// <summary>Where a hand lives: just in front of their hut's door (the quarters' middle if the hut is gone).</summary>
        private Vector3 HutDoor(long hutId, int tile)
        {
            return _handHuts.TryGetValue(hutId, out SpriteRenderer r) ? r.transform.position + new Vector3(-0.04f, -0.09f, 0) * HandHutScale : TileCentre(tile);
        }

        // ---- a fire (spec 027 §3.4): flames and rising smoke on the acre of a building a fire has shut ----

        private readonly Dictionary<long, SpriteRenderer[]> _fires = new Dictionary<long, SpriteRenderer[]>();
        private readonly Dictionary<long, Vector3> _fireAt = new Dictionary<long, Vector3>();

        /// <summary>Where a fire burns: on the burning house or business sprite (US-154.T7), the acre's centre if its sprite isn't drawn.</summary>
        private Vector3 FireSpot(FireVm f)
        {
            if (f.BuildingId != 0 && _houses.TryGetValue(f.BuildingId, out SpriteRenderer house)) return house.transform.position + new Vector3(0f, 0.12f, 0f);
            if (f.BusinessId != 0 && _businesses.TryGetValue(f.BusinessId, out SpriteRenderer shop)) return shop.transform.position + new Vector3(0f, 0.12f, 0f);
            return TileCentre(f.TileId) + new Vector3(0f, 0.1f, 0f);
        }

        private void RefreshFires(MapVm map)
        {
            var burning = new HashSet<long>();
            foreach (FireVm f in map.Fires)
            {
                burning.Add(f.Key);
                Vector3 at = FireSpot(f);
                if (_fires.ContainsKey(f.Key))
                {
                    _fireAt[f.Key] = at;
                    continue;
                }
                SpriteRenderer flames = NewRenderer("fire" + f.Key, SpriteBank.Rendered(FireFlicker.Picture(0)), at, Order(f.TileId, _width, 90));
                flames.transform.localScale = Vector3.one * 0.75f;
                SpriteRenderer smoke = NewRenderer("fireSmoke" + f.Key, SpriteBank.Rendered("fire_smoke"), at + new Vector3(0f, 0.25f, 0f), Order(f.TileId, _width, 91));
                _fires[f.Key] = new[] { flames, smoke };
                _fireAt[f.Key] = at;
            }
            var gone = new List<long>();
            foreach (long key in _fires.Keys) if (!burning.Contains(key)) gone.Add(key);
            foreach (long key in gone)
            {
                foreach (SpriteRenderer r in _fires[key]) Destroy(r.gameObject);
                _fires.Remove(key);
                _fireAt.Remove(key);
            }
        }

        /// <summary>A fire's flames flicker through their 8 frames and its smoke rises and fades (spec 032 §3.14); reduced motion holds both still.</summary>
        private void AnimateFires()
        {
            float t = Time.unscaledTime;
            bool still = _tweens != null && _tweens.ReducedMotion;
            foreach (KeyValuePair<long, SpriteRenderer[]> kv in _fires)
            {
                SpriteRenderer flames = kv.Value[0], smoke = kv.Value[1];
                flames.transform.position = _fireAt[kv.Key];
                Sprite frame = SpriteBank.Rendered(FireFlicker.Picture(FireFlicker.Frame(t, kv.Key, still)));
                if (frame != null && flames.sprite != frame) flames.sprite = frame;
                float loop = still ? 0.25f : (t * 0.35f + (kv.Key % 97) * 0.37f) % 1f; // smoke drifts up and fades, then starts again
                Vector3 baseAt = _fireAt[kv.Key] + new Vector3(0f, 0.25f, 0f);
                smoke.transform.position = baseAt + new Vector3(0.05f * Mathf.Sin(loop * 6f), loop * 0.6f, 0f);
                smoke.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - loop) * 0.85f);
                smoke.transform.localScale = Vector3.one * (0.8f + loop * 0.6f);
            }
        }

        private void RefreshHandHuts(MapVm map, bool animate)
        {
            var seen = new HashSet<long>();
            var used = new Dictionary<int, int>();
            foreach (BuildingVm b in map.Buildings)
            {
                if (b.DefId != "hand_hut") continue;
                seen.Add(b.Id);
                if (!_handHuts.TryGetValue(b.Id, out SpriteRenderer r))
                {
                    _handHuts[b.Id] = r = NewHutRenderer("handHut" + b.Id, "hand_hut", b.TileId);
                    if (animate) Pop(r.transform, HandHutScale);
                }
                used.TryGetValue(b.TileId, out int place);
                used[b.TileId] = place + 1;
                Place(r, b.TileId, place);
                _hutTile[b.Id] = b.TileId;
                r.color = _tint;
            }
            foreach (long id in new List<long>(_handHuts.Keys)) if (!seen.Contains(id)) { Destroy(_handHuts[id].gameObject); _handHuts.Remove(id); _hutTile.Remove(id); }

            var sites = new HashSet<long>();
            foreach (ConstructionVm c in map.Constructions)
            {
                sites.Add(c.Id);
                if (!_sites.TryGetValue(c.Id, out SpriteRenderer r))
                {
                    _sites[c.Id] = r = NewHutRenderer("site" + c.Id, "hand_hut_building", c.TileId);
                    if (animate) Pop(r.transform, HandHutScale);
                }
                used.TryGetValue(c.TileId, out int place);
                used[c.TileId] = place + 1;
                Place(r, c.TileId, place);
                _hutTile[-c.Id] = c.TileId;
                r.color = _tint;
            }
            foreach (long id in new List<long>(_sites.Keys)) if (!sites.Contains(id)) { Destroy(_sites[id].gameObject); _sites.Remove(id); _hutTile.Remove(-id); }
        }

        /// <summary>The oval under a person, and how fast they walk (world units a second), both by their size (ADR 0385).</summary>
        private const float PersonOval = 0.11f * FigureSizes.Living, WalkSpeed = 0.55f * FigureSizes.Living;

        private static string PersonSprite(PersonVm p)
        {
            switch (p.Kind)
            {
                case PersonKind.Founder: return "person_founder";
                case PersonKind.Hand: return p.Female ? "person_hand_f" : "person_hand_m";
                case PersonKind.Citizen: case PersonKind.Customer: case PersonKind.Pupil: return "person_" + p.Look;
                case PersonKind.Worker when p.Look == null: return p.Female ? "person_hand_f" : "person_hand_m"; // as their card shows them
                default: return p.Look != null ? "person_" + p.Look : p.Female ? "person_labourer_f" : "person_labourer_m"; // your townspeople as themselves (ADR 0083)
            }
        }

        private void RefreshPeople(MapVm map, bool animate)
        {
            var seen = new HashSet<string>();
            float now = Time.unscaledTime;
            bool still = _tweens == null || _tweens.ReducedMotion;
            foreach (PersonVm p in map.People)
            {
                if (p.TileId < 0) continue;
                seen.Add(p.Key);
                Vector3 home = HomeOf(p);
                bool comes = !p.Festival && (p.Kind == PersonKind.Labourer || p.Kind == PersonKind.Worker || (p.Kind == PersonKind.Pupil && p.HomeHut != 0));
                Vector3 fromHome = p.Kind == PersonKind.Pupil && p.HomeHut != 0 ? HouseYard(p.HomeHut, p.HomeTile) : home; // a pupil walks from home and back
                if (!_people.TryGetValue(p.Key, out PersonView v))
                {
                    v = new PersonView { Sprite = PersonSprite(p), Phase = Random.value * 6f };
                    Vector3 start = p.Patrol.Count > 0 ? WorkPoint(p.Patrol[0], p.Business) : home;
                    v.Body = NewRenderer("person:" + p.Key, SpriteBank.Rendered(v.Sprite + "_front"), start, 0);
                    v.Shadow = NewRenderer("personShadow:" + p.Key, SpriteBank.ContactShadow, start, 0);
                    v.Body.transform.localScale = Vector3.one * FigureSizes.Living;
                    v.Shadow.transform.localScale = new Vector3(PersonOval, PersonOval, 1f);
                    // A neighbour hired for the day walks in from the west edge of the valley, one of your people from their house (ADR
                    // 0083 §5), a business's worker the same; the founder, a hand or a family comes out of their door (spec 034 §3.4).
                    bool town = comes && p.HomeHut != 0;
                    bool door = animate && !comes && !p.Festival && (p.Kind == PersonKind.Founder || p.Kind == PersonKind.Hand || p.Kind == PersonKind.Citizen);
                    v.Pos = animate && comes ? (town ? fromHome : WestEdge(p.TileId)) : door ? DoorOf(p) : start;
                    if (animate && (door || town) && !still) { v.FadeStart = now; v.FadingIn = true; }
                    v.Target = start;
                    if (p.Patrol.Count > 0) { v.WorkTile = p.Patrol[0]; v.PointsLeft = 2; }
                    _people[p.Key] = v;
                }
                v.Home = home;
                v.Business = p.Business;
                // The way out (spec 034 §3.4): your people to their door, a neighbour to the west edge, a shop's customer in where they stand.
                v.LeaveTo = p.Festival && p.HomeHut != 0 ? HouseYard(p.HomeHut, p.HomeTile) : p.Kind == PersonKind.Pupil && p.HomeHut == 0 ? SchoolSpot(p)
                    : p.Kind == PersonKind.Customer ? (Vector3?)null
                    : !comes ? DoorOf(p) : p.HomeHut != 0 ? fromHome : WestEdge(p.TileId);
                v.AtBuilding = p.Kind == PersonKind.Worker || p.Kind == PersonKind.Pupil || p.Kind == PersonKind.Customer;
                if (v.FadeStart >= 0f && !v.FadingIn) { v.FadeStart = still ? -1f : now; v.FadingIn = !still; } // back out before they were in
                v.Leaving = false;
                bool changed = !SamePatrol(v.Patrol, p.Patrol) || v.Festival != p.Festival; // going to, or leaving, the festival is a change of place
                v.Festival = p.Festival;
                v.Patrol.Clear();
                v.Patrol.AddRange(p.Patrol);
                if (v.Patrol.Count == 0)
                {
                    // Nothing to do: home.
                    if (v.WorkTile >= 0 || changed) { v.WorkTile = -1; v.Target = home; v.WorkStart = -1f; }
                }
                else if ((p.Working && v.WorkTile != v.Patrol[0]) || !v.Patrol.Contains(v.WorkTile))
                {
                    // A new order (or the field they were on needs nothing now): straight to the first field with work.
                    GoWork(v, 0);
                }
                if (p.ErrandTile >= 0 && v.ErrandDone != p.ErrandAt && v.ErrandStep == 0 && v.Patrol.Count == 0)
                {
                    // The hour's walk to the well or the shop (spec 034 §3.4), once.
                    v.ErrandDone = p.ErrandAt;
                    v.ErrandStep = 1;
                    v.Target = ErrandSpot(p);
                }
            }
            foreach (KeyValuePair<string, PersonView> kv in _people)
                if (!seen.Contains(kv.Key) && !kv.Value.Leaving)
                {
                    kv.Value.Leaving = true;
                    kv.Value.WorkTile = -1;
                    kv.Value.ErrandStep = 0;
                    // Walk to the door, then go in; at a shop, the school or a business when the weather sends people in, in where they stand.
                    kv.Value.Target = map.WeatherKeepsIn && kv.Value.AtBuilding ? kv.Value.Pos : kv.Value.LeaveTo ?? kv.Value.Pos;
                }
        }

        /// <summary>Where someone goes in: the founder's and a hand's door, a family's house; a sheltering labourer is from outside (the west edge).</summary>
        private Vector3 DoorOf(PersonVm p)
        {
            if (p.Sheltering) return WestEdge(p.TileId);
            return HomeOf(p, false);
        }

        /// <summary>The well's side or the shop's front: an errand's stop (spec 034 §3.4).</summary>
        private Vector3 ErrandSpot(PersonVm p)
        {
            if (p.ErrandWell && p.ErrandTile == _wellTile) return (Vector3)_wellWorld + new Vector3(0.07f, -0.05f, 0);
            return TileCentre(p.ErrandTile) + (p.ErrandWell ? new Vector3(0.1f, -0.06f, 0) : new Vector3(0.04f, -0.2f, 0));
        }

        /// <summary>A labourer from outside sheltering from a storm or the heat (spec 034 §3.4): a row along the front of your home, beside its door.</summary>
        private Vector3 ShelterSpot(int spot)
        {
            return (Vector3)_hutWorld + new Vector3(-0.2f + 0.07f * spot, -0.07f - 0.035f * spot, 0);
        }

        /// <summary>Just past the valley's west edge on <paramref name="tile"/>'s row: where neighbours hired for the day come and go.</summary>
        private Vector3 WestEdge(int tile) { return TileCentre(TileAt(0, TY(tile))) + new Vector3(-1.2f, -0.6f, 0); }

        private static bool SamePatrol(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>A place in the festival's crowd (spec 026 §3.1): a ring round the venue's acre, spread by the golden angle so no two stand together.</summary>
        private Vector3 VenueSpot(PersonVm p)
        {
            if (p.AtHall) // rows of eight along the lane, before the council hall's steps, filled from the middle
            {
                int row = p.Spot / 8, col = p.Spot % 8;
                float along = (col % 2 == 0 ? -(col / 2) : col / 2 + 1) * 0.17f + (row % 2) * 0.085f;
                return OnTile(p.TileId, new Vector2(-0.04f + along - row * 0.10f, -0.42f - along * 0.5f - row * 0.05f));
            }
            float k = Mathf.Max(0, p.Spot), r = 0.07f + 0.21f * Mathf.Sqrt((k + 0.5f) / MapView.FestivalDrawn), a = k * 2.39996f;
            return OnTile(p.TileId, new Vector2(r * Mathf.Cos(a), r * Mathf.Sin(a) * 0.8f));
        }

        private Vector3 HomeOf(PersonVm p, bool festival = true)
        {
            if (festival && p.Festival) return VenueSpot(p); // a festival's day: everyone rests at the venue
            if (p.Sheltering) return ShelterSpot(p.Spot);
            switch (p.Kind)
            {
                case PersonKind.Founder: return _hutWorld + new Vector2(-0.12f, -0.12f);
                case PersonKind.Hand: return _handHuts.ContainsKey(p.HomeHut) ? HutDoor(p.HomeHut, p.HomeTile) : HouseYard(p.HomeHut, p.HomeTile); // a hand whose family has a house
                case PersonKind.Citizen when _bigHouses.Contains(p.HomeHut) && _houses.ContainsKey(p.HomeHut): return BigYard(p, p.Look == "boy" || p.Look == "girl");
                case PersonKind.Citizen: return HouseYard(p.HomeHut, p.HomeTile) + new Vector3(p.Look == "boy" || p.Look == "girl" ? 0.06f : -0.03f, 0.01f, 0);
                case PersonKind.Customer: return MillQueue(p.HomeHut, p.HomeTile, p.Key[p.Key.Length - 1] - '0');
                case PersonKind.Pupil: return SchoolSpot(p);
                case PersonKind.Labourer when p.HomeHut != 0: case PersonKind.Worker when p.HomeHut != 0: return HouseYard(p.HomeHut, p.HomeTile); // one of your people: their house
                default: return TileCentre(p.HomeTile) + new Vector3(-0.1f, -0.08f, 0);
            }
        }

        /// <summary>A spot to work inside a field, kept clear of its edges.</summary>
        private Vector3 WorkPoint(int tile, long business)
        {
            if (_wide.TryGetValue(tile, out (Vector3, bool) w)) return WideYard(w, Random.Range(-0.45f, 0.45f));
            if (_side.TryGetValue(business, out int side)) return OnTile(tile, PairWorkAt[side]);
            if (_businessTiles.Contains(tile)) return OnTile(tile, BusinessWorkAt[Random.Range(0, BusinessWorkAt.Length)]);
            Vector3? counter = PitchWork(tile, business);
            if (counter.HasValue) return counter.Value;
            float u = Random.Range(-0.3f, 0.3f), v = Random.Range(-0.3f, 0.3f);
            return TileCentre(tile) + new Vector3((u - v) * HalfWidth, -(u + v) * _grid.HalfHeight, 0);
        }

        private void GoWork(PersonView v, int index)
        {
            v.PatrolIndex = index % Mathf.Max(1, v.Patrol.Count);
            v.WorkTile = v.Patrol[v.PatrolIndex];
            v.Target = WorkPoint(v.WorkTile, v.Business);
            v.PointsLeft = 2;
            v.WorkStart = -1f;
        }

        /// <summary>
        /// People walk between the fields with work, hoe a while at two spots on each (the stand and work
        /// frames alternate), then move on round their fields; with nothing to do they stand at home and breathe (ADR 0040).
        /// </summary>
        private void AnimatePeople()
        {
            float t = Time.unscaledTime;
            var gone = new List<string>();
            foreach (KeyValuePair<string, PersonView> kv in _people)
            {
                PersonView v = kv.Value;
                Vector3 d = v.Target - v.Pos;
                bool walking = d.magnitude > 0.01f;
                bool hoeing = false;
                if (walking)
                {
                    float step = Mathf.Min(d.magnitude, WalkSpeed * Time.unscaledDeltaTime);
                    v.Pos += d.normalized * step;
                    // Two facings rendered, mirrored for the other two: down-left (front), up-left (back).
                    v.Facing = d.y > 0 ? "_back" : "_front";
                    v.Body.flipX = d.x > 0;
                }
                else if (v.Leaving)
                {
                    // At the door: in, over a moment; with reduced motion at once (spec 034 §3.4).
                    if (_tweens == null || _tweens.ReducedMotion || (v.FadeStart >= 0f && !v.FadingIn && t - v.FadeStart >= FadeSeconds)) { gone.Add(kv.Key); continue; }
                    if (v.FadeStart < 0f || v.FadingIn) { v.FadeStart = t; v.FadingIn = false; }
                }
                else if (v.ErrandStep == 1) { v.ErrandStep = 2; v.ErrandUntil = t + Random.Range(3f, 5f); v.Facing = "_back"; }
                else if (v.ErrandStep == 2) { if (t >= v.ErrandUntil) { v.ErrandStep = 3; v.Target = v.Home; } }
                else if (v.ErrandStep == 3) v.ErrandStep = 0;
                else if (v.WorkTile >= 0)
                {
                    if (v.WorkStart < 0f) { v.WorkStart = t; v.WorkFor = Random.Range(4f, 8f); v.Facing = Random.value < 0.5f ? "_front" : "_back"; v.Body.flipX = Random.value < 0.5f; }
                    hoeing = true;
                    if (t - v.WorkStart > v.WorkFor)
                    {
                        if (--v.PointsLeft > 0) { v.Target = WorkPoint(v.WorkTile, v.Business); v.WorkStart = -1f; }
                        else GoWork(v, v.PatrolIndex + 1);
                    }
                }
                else { v.Facing = "_front"; v.Body.flipX = false; }

                // Walking: four frames at 8 a second (ADR 0041 §8). Hoeing: the stand and work frames alternate, a stroke every 0.7 s.
                bool down = hoeing && v.Business == 0 && !_businessTiles.Contains(v.WorkTile) && Mathf.Repeat(t + v.Phase, 0.7f) < 0.35f; // no hoe at a business
                string frame = walking ? "_walk" + (int)Mathf.Repeat((t + v.Phase) * 8f, 4f) : down ? "_work" : "";
                v.Body.sprite = SpriteBank.Rendered(v.Sprite + v.Facing + frame) ?? SpriteBank.Rendered(v.Sprite + v.Facing);
                float bob = walking ? Mathf.Abs(Mathf.Sin((t + v.Phase) * 12.6f)) * 0.004f : hoeing ? 0f : Mathf.Sin((t + v.Phase) * 2.2f) * 0.003f;
                v.Body.transform.position = v.Pos + new Vector3(0, bob * FigureSizes.Living, 0);
                v.Shadow.transform.position = v.Pos;
                int order = Mathf.RoundToInt(-v.Pos.y / _grid.HalfHeight * 100f) + 60;
                v.Body.sortingOrder = order;
                v.Shadow.sortingOrder = order - 1;
                float alpha = 1f;
                if (v.FadeStart >= 0f)
                {
                    float k = Mathf.Clamp01((t - v.FadeStart) / FadeSeconds);
                    alpha = v.FadingIn ? k : 1f - k;
                    if (v.FadingIn && k >= 1f) v.FadeStart = -1f;
                }
                v.Body.color = new Color(_tint.r, _tint.g, _tint.b, _tint.a * alpha);
                v.Shadow.color = new Color(1f, 1f, 1f, alpha);
            }
            foreach (string k in gone) { Destroy(_people[k].Body.gameObject); Destroy(_people[k].Shadow.gameObject); _people.Remove(k); }
        }

        /// <summary>The placement ghost (ADR 0040): the hut, see-through, green where it can go and red where it can't.</summary>
        public void ShowGhost(int tile, bool allowed)
        {
            int place = PlacesUsed(tile);
            PlaceGhost(SpriteBank.Rendered("hand_hut") ?? SpriteBank.Hut, HandHutScale, HandHutWorld(tile, place < QuartersPlaces.Length ? place : 0), tile, allowed);
        }

        /// <summary>A family house's ghost (spec 014 §3.13) on the acre's next plot (<paramref name="n"/> houses there already), or the quarters' next place.</summary>
        public void ShowHouseGhost(int tile, bool allowed, int n, bool quarters)
        {
            Vector3 pos = quarters ? HandHutWorld(tile, PlacesUsed(tile) + n) : OnTile(tile, HousePlots[Mathf.Clamp(n, 0, HousePlots.Length - 1)].At);
            PlaceGhost(SpriteBank.Rendered("family_house_s") ?? SpriteBank.Hut, 1f, pos, tile, allowed);
        }

        /// <summary>A business's ghost (spec 016 §3.3) where it will stand on the acre.</summary>
        /// <param name="side">Beside a small shop already there (ADR 0387): the free side, or −1.</param>
        public void ShowBusinessGhost(int tile, bool allowed, string typeId, int second = -1, int side = -1)
        {
            if (side >= 0) { PlaceGhost(SpriteBank.Rendered(typeId + "_s") ?? SpriteBank.Hut, PairScale, OnTile(tile, PairAt[side]), tile, allowed); return; }
            if (second >= 0) // on two acres (spec 050 G8)
            {
                PlaceGhost(SpriteBank.Rendered(typeId + (TY(second) != TY(tile) ? "_e" : "_s")) ?? SpriteBank.Hut, 1f, (TileCentre(tile) + TileCentre(second)) / 2f, tile, allowed);
                return;
            }
            PlaceGhost(SpriteBank.Rendered(typeId + "_s") ?? SpriteBank.Hut, 1f, BusinessSpot(tile), tile, allowed);
        }

        /// <summary>The second cattle shed's ghost (ADR 0088) where it will stand at the back of the acre.</summary>
        public void ShowShedGhost(int tile, bool allowed)
        {
            PlaceGhost(SpriteBank.Rendered("cattle_shed") ?? SpriteBank.Hut, 1f, OnAcre(tile, CattleShed), tile, allowed);
        }

        private void PlaceGhost(Sprite sprite, float scale, Vector3 pos, int tile, bool allowed)
        {
            if (_ghost == null)
            {
                _ghost = NewRenderer("ghost", sprite, Vector3.zero, 9100);
                _ghostRing = NewRenderer("ghostRing", SpriteBank.SelectionRing, Vector3.zero, 9099);
            }
            _ghost.sprite = sprite;
            _ghost.transform.localScale = Vector3.one * scale;
            _ghost.gameObject.SetActive(true);
            _ghostRing.gameObject.SetActive(true);
            _ghost.transform.position = pos;
            _ghostRing.transform.position = TileCentre(tile);
            Color c = allowed ? new Color(0.55f, 1f, 0.55f, 0.75f) : new Color(1f, 0.45f, 0.4f, 0.7f);
            _ghost.color = c;
            _ghostRing.color = c;
        }

        private readonly List<SpriteRenderer> _lit = new List<SpriteRenderer>();

        /// <summary>While placing: a soft green glow on every acre the building may go on (spec 014 §3.13, spec 032 §3.13).</summary>
        public void LightPlaces(IEnumerable<int> tiles)
        {
            ClearLit();
            foreach (int t in tiles)
            {
                SpriteRenderer r = NewRenderer("lit" + t, SpriteBank.TileFill, TileCentre(t), 9098);
                r.color = new Color(0.55f, 1f, 0.45f, 0.8f);
                _lit.Add(r);
            }
        }

        private void ClearLit()
        {
            foreach (SpriteRenderer r in _lit) Destroy(r.gameObject);
            _lit.Clear();
            foreach (SpriteRenderer r in _smoke) Destroy(r.gameObject);
            _smoke.Clear();
        }

        private readonly List<SpriteRenderer> _smoke = new List<SpriteRenderer>();

        /// <summary>While placing a kiln (US-243): a smoky veil with a red edge on every acre its smoke would reach, so the player sees what it touches before building (spec 032 §3.13).</summary>
        public void ShowSmoke(IEnumerable<int> tiles)
        {
            foreach (SpriteRenderer r in _smoke) Destroy(r.gameObject);
            _smoke.Clear();
            foreach (int t in tiles)
            {
                _smoke.Add(NewRenderer("smoke" + t, SpriteBank.KilnSmoke, TileCentre(t), 9099));
            }
        }

        /// <summary>While placing a watchman's post (ADR 0380): the home acres it would newly reach in blue, those another post already reaches in a fainter one.</summary>
        public void ShowReach(IEnumerable<int> more, IEnumerable<int> already)
        {
            foreach (SpriteRenderer r in _smoke) Destroy(r.gameObject);
            _smoke.Clear();
            void Tint(IEnumerable<int> tiles, float alpha)
            {
                foreach (int t in tiles)
                {
                    SpriteRenderer r = NewRenderer("reach" + t, SpriteBank.TileFill, TileCentre(t), 9099);
                    r.color = new Color(0.35f, 0.65f, 1f, alpha);
                    _smoke.Add(r);
                }
            }
            Tint(more, 0.85f);
            Tint(already, 0.3f);
        }

        public void HideGhost()
        {
            ClearLit();
            if (_ghost == null) return;
            _ghost.gameObject.SetActive(false);
            _ghostRing.gameObject.SetActive(false);
        }

        private static Color SoilColour(TileVm t)
        {
            // Clay is redder and heavier, sandy paler; low fertility fades towards a dry, tired brown.
            Color c;
            switch (t.SoilId)
            {
                case "clay": c = new Color(0.86f, 0.62f, 0.52f); break;
                case "sandy": c = new Color(1.04f, 0.92f, 0.70f); break;
                default: c = new Color(0.90f, 0.72f, 0.56f); break;
            }
            float tired = Mathf.Clamp01(1f - t.Fertility * 1.2f);
            return Color.Lerp(c, new Color(1.0f, 0.88f, 0.70f), tired * 0.5f);
        }

        private void Apply(SpriteRenderer r, Spot spot, Sprite sprite, string key, bool animate, bool markerOnly = false)
        {
            bool had = r.sprite != null;
            if (r.sprite != sprite) r.sprite = sprite;
            r.enabled = sprite != null;
            if (animate && !had && sprite != null) Pop(r.transform, markerOnly ? 1f : r.transform.localScale.x);
        }

        private void Pop(Transform t, float scale)
        {
            Vector3 target = Vector3.one * scale;
            _tweens.Run(t, 0.25f, Ease.OutBack, k => t.localScale = target * Mathf.LerpUnclamped(0.6f, 1f, k));
        }

        /// <summary>
        /// A marker stands just on top of what it marks (a bed, a field's plants, a tree's crown): the rendered bubble's pivot is
        /// the foot of its stand, so it goes at the top of the marked sprite, whatever its size or stage.
        /// </summary>
        private static Vector3 MarkerAt(Spot s, float dx, float bob)
        {
            float top = s.Renderer.sprite != null ? s.Renderer.bounds.max.y - 0.03f : s.Home.y + 0.1f;
            return new Vector3(s.Home.x + dx, top + bob, s.Home.z);
        }

        private void LateUpdate()
        {
            if (!_built) return;
            // Ready markers bob, the selection ring pulses, the guide arrow bobs, the ghost pulses; reduced motion holds each still (spec 008 §3.12).
            float now = Time.unscaledTime;
            bool still = _tweens != null && _tweens.ReducedMotion;
            float bob = MapPulse.MarkerBob(now, still);
            foreach (Spot s in _crops) if (s.Marker.enabled) s.Marker.transform.position = MarkerAt(s, 0.02f, bob);
            foreach (KeyValuePair<long, Spot> kv in _slots) if (kv.Value.Marker.enabled) kv.Value.Marker.transform.position = MarkerAt(kv.Value, 0f, bob);
            foreach (KeyValuePair<long, Spot> kv in _beds) if (kv.Value.Marker.enabled) kv.Value.Marker.transform.position = MarkerAt(kv.Value, 0f, bob);
            if (_ring.gameObject.activeSelf) _ring.color = new Color(1f, 1f, 1f, MapPulse.RingAlpha(now, still));
            if (_arrow.gameObject.activeSelf) _arrow.transform.position = ArrowAt(_arrowHit) + new Vector3(0, MapPulse.ArrowLift(now, still), 0);
            AnimatePeople();
            AnimateFires();
            AnimateVehicles();
            Sway();
            AnimateWater();
            if (_ghost != null && _ghost.gameObject.activeSelf)
                _ghost.transform.localScale = Vector3.one * MapPulse.GhostScale(now, still);
        }

        // ---- picking and selection ----

        public Vector2 WorldOf(Hit hit)
        {
            switch (hit.Kind)
            {
                case HitKind.Slot: return _slotWorld[hit.Id];
                case HitKind.Bed: return _bedWorld[hit.Id];
                case HitKind.Hut: return _hutWorld;
                case HitKind.HandHut: return hit.Id > 0 ? (Vector2)_handHuts[hit.Id].transform.position : (Vector2)_sites[-hit.Id].transform.position;
                case HitKind.Truck: return _truck.transform.position;
                case HitKind.Van: return VanWorld;
                default: return TileCentre((int)hit.Id);
            }
        }

        private readonly List<PictureBox> _pictureBoxes = new List<PictureBox>();

        private static IReadOnlyList<PictureBox> OneBox(SpriteRenderer r, int tile)
        {
            Bounds b = r.bounds;
            return new[] { MapTaps.Box(b.center.x, b.min.y, b.size.x, b.size.y, r.sortingOrder, tile) };
        }

        /// <summary>The tile of the frontmost business, village building or house whose picture holds the point, or -1 (<see cref="MapTaps"/>). Houses since US-345: a tall one stands over the acre behind it, and a low one in front of it must still win.</summary>
        private int PickPicture(Vector2 w, out int order)
        {
            _pictureBoxes.Clear();
            foreach (KeyValuePair<long, SpriteRenderer> kv in _businesses)
                if (kv.Value.enabled && kv.Value.sprite != null && _businessTile.TryGetValue(kv.Key, out int bt)) _pictureBoxes.AddRange(OneBox(kv.Value, bt));
            foreach (KeyValuePair<int, SpriteRenderer> kv in _places)
                if (kv.Value.enabled && kv.Value.sprite != null) _pictureBoxes.AddRange(OneBox(kv.Value, kv.Key));
            foreach (Dictionary<long, SpriteRenderer> homes in new[] { _houses, _houseSites })
                foreach (KeyValuePair<long, SpriteRenderer> kv in homes)
                    if (kv.Value.enabled && kv.Value.sprite != null && _houseTile.TryGetValue(kv.Value, out int ht)) _pictureBoxes.AddRange(OneBox(kv.Value, ht));
            return MapTaps.Pick(_pictureBoxes, w.x, w.y, out order);
        }

        /// <summary>What is under a world point: trees, beds, the hut, then the tile.</summary>
        public Hit Pick(Vector2 w)
        {
            if (!_built) return Hit.None;
            Hit panel = PickRoofPanel(w);
            if (panel.Kind != HitKind.None) return panel;
            // A building's whole picture is its tap area (US-299): the frontmost of the boxes, against a tree drawn in front of it below.
            int pictureTile = PickPicture(w, out int pictureOrder);
            // A tree is hit on its canopy; an empty planting spot (only drawn on the player's land) on the ground ring and its peg.
            foreach (KeyValuePair<long, Spot> kv in _slots)
                if (kv.Value.Renderer.enabled && (pictureTile < 0 || kv.Value.Renderer.sortingOrder > pictureOrder) && Vector2.Distance(w, _slotWorld[kv.Key] + new Vector2(0, kv.Value.Empty ? 0.02f : 0.17f)) < (kv.Value.Empty ? 0.11f : 0.16f))
                    return new Hit(HitKind.Slot, kv.Key);
            foreach (KeyValuePair<long, Spot> kv in _beds)
                if (Mathf.Abs(w.x - _bedWorld[kv.Key].x) / 0.17f + Mathf.Abs(w.y - _bedWorld[kv.Key].y) / 0.085f < 1f) return new Hit(HitKind.Bed, kv.Key);
            Hit vehicle = PickVehicle(w);
            if (vehicle.Kind != HitKind.None) return vehicle;
            if (Vector2.Distance(w, _hutWorld + new Vector2(0, 0.12f)) < 0.24f || Vector2.Distance(w, _wellWorld + new Vector2(0, 0.08f)) < 0.13f) return new Hit(HitKind.Hut, 0);
            foreach (KeyValuePair<long, SpriteRenderer> kv in _handHuts)
                if (Vector2.Distance(w, (Vector2)kv.Value.transform.position + new Vector2(0, 0.12f * HandHutScale)) < 0.16f * HandHutScale) return new Hit(HitKind.HandHut, kv.Key);
            foreach (KeyValuePair<long, SpriteRenderer> kv in _sites)
                if (Vector2.Distance(w, (Vector2)kv.Value.transform.position + new Vector2(0, 0.12f * HandHutScale)) < 0.16f * HandHutScale) return new Hit(HitKind.HandHut, -kv.Key);
            Hit stall = PickPitch(w);
            if (stall.Kind != HitKind.None) return stall;
            if (pictureTile >= 0) return new Hit(HitKind.Tile, pictureTile); // a tall picture over a neighbour's circle (US-299)
            // A village building is hit on its walls and roof, which stand over the acre behind it (spec 010 §3.3): the nearest wins.
            int place = -1;
            float best = 0.24f;
            foreach (KeyValuePair<int, SpriteRenderer> kv in _places)
            {
                if (_watchStage.ContainsKey(kv.Key)) continue; // a watchman's post on the verge is small: only its picture and its own road acre are its (ADR 0380)
                float d = Vector2.Distance(w, (Vector2)kv.Value.transform.position + new Vector2(0, 0.12f)); // where it stands (ADR 0061)
                if (d < best) { best = d; place = kv.Key; }
            }
            if (place >= 0) return new Hit(HitKind.Tile, place);
            int tile = TileOfCell(_grid.Pick(w.x, w.y));
            return tile < 0 ? Hit.None : new Hit(HitKind.Tile, tile);
        }

        /// <summary>The ring marks the tile of the selection.</summary>
        public void Select(Hit hit, MapVm map)
        {
            int tile = -1;
            switch (hit.Kind)
            {
                case HitKind.Tile: tile = (int)hit.Id; break;
                case HitKind.Slot: tile = map.Slots.Find(s => s.Id == hit.Id).TileId; break;
                case HitKind.Bed:
                case HitKind.Hut: tile = map.Tiles.Find(t => t.Kind == TileKind.Yard).Id; break;
                case HitKind.HandHut: tile = _hutTile.TryGetValue(hit.Id, out int t) ? t : -1; break;
            }
            _ringTile = tile;
            _ring.gameObject.SetActive(tile >= 0);
            if (tile >= 0)
            {
                _ring.transform.position = TileCentre(tile);
                _ring.sortingOrder = OverlayShown ? 9010 : Order(tile, _width, 95); // above an overlay's tint
            }
        }

        public void ClearSelection() { _ringTile = -1; _ring.gameObject.SetActive(false); }

        /// <summary>
        /// The first session's highlight (spec 009 §7): the target bounces once and a gold arrow bobs over it until the step is
        /// done. Hit.None hides it.
        /// </summary>
        public void Guide(Hit hit)
        {
            if (!_built || (hit.Kind == _arrowHit.Kind && hit.Id == _arrowHit.Id)) return;
            _arrowHit = hit;
            _arrow.gameObject.SetActive(hit.Kind != HitKind.None);
            if (hit.Kind == HitKind.None) return;
            _arrow.transform.position = ArrowAt(hit);
            Bounce(hit);
            Pop(_arrow.transform, 1f);
        }

        /// <summary>Just above what the arrow points at: a field's middle, a bed, the hut's roof.</summary>
        private Vector3 ArrowAt(Hit hit)
        {
            Vector2 w = WorldOf(hit);
            float up = hit.Kind == HitKind.Hut ? 0.42f : hit.Kind == HitKind.Bed ? 0.3f : 0.2f; // above a ready marker
            return new Vector3(w.x, w.y + up, 0);
        }

        /// <summary>The tap squash (spec 008 §3.12): 1 → 1.15 → 1, up in 0.12 s and back in 0.23 s with a little overshoot.</summary>
        public void Bounce(Hit hit)
        {
            Transform t = TransformOf(hit);
            if (t == null) return;
            Vector3 baseScale = t.localScale;
            _tweens.Run(t, 0.12f, Ease.OutCubic, k => t.localScale = baseScale * (1f + 0.15f * k),
                () => _tweens.Run(t, 0.23f, Ease.OutBack, k => t.localScale = baseScale * (1.15f - 0.15f * k)));
        }

        private Transform TransformOf(Hit hit)
        {
            switch (hit.Kind)
            {
                case HitKind.Slot: return _slots[hit.Id].Renderer.transform;
                case HitKind.Bed: return _beds[hit.Id].Renderer.transform;
                case HitKind.Hut: return _buildings.Count > 0 ? _buildings[0].transform : null;
                case HitKind.HandHut: return hit.Id > 0 ? _handHuts[hit.Id].transform : _sites[-hit.Id].transform;
                case HitKind.Truck: return _truck.transform;
                case HitKind.Van: return _van.transform;
                case HitKind.Tile:
                {
                    Spot crop = _crops[(int)hit.Id];
                    return crop.Renderer.enabled ? crop.Renderer.transform : _ground[(int)hit.Id].transform;
                }
                default: return null;
            }
        }

        /// <summary>A square pop on a crop or tree that was just sown or planted is done in <see cref="Refresh"/>; this is for a command's reply.</summary>
        public void Shake(int tile)
        {
            Transform t = _crops[tile].Renderer.transform;
            Vector3 home = _crops[tile].Home;
            _tweens.Run(t, 0.3f, Ease.Linear, k => t.position = home + new Vector3(Mathf.Sin(k * Mathf.PI * 6f) * 0.03f * (1f - k), 0, 0), () => t.position = home);
        }
    }
}
