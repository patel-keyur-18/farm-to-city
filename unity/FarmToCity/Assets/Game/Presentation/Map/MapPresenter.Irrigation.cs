using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// Irrigation on the map (spec 013 §3.1, ADR 0087; art approved by the owner 2026-11-04): the minor canal along its tile edge,
    /// ending in a headwall at the village lane, in place of the bunds and hedges there; a lined channel on a channelled field's west
    /// edge with a low gate where it leaves the canal; drip lines under a field's crop; a cement outlet at the back corner of each
    /// pumped field; the borewell's small pump room at its field's back corner; the pump on the well's parapet; a solar panel on a roof
    /// (the well pump's on yours, the borewell's on its pump room). Offsets are
    /// render.py's world units from the acre's centre (+x lower right, +y upper right on screen). The canal and a channel are drawn
    /// dry when they carry no water (the canal's dry season; a channel's fee unpaid or cut off; owner, 2026-11-04).
    /// </summary>
    public sealed partial class MapPresenter
    {
        private const string ChannelId = "canal_channel";
        private readonly HashSet<int> _channels = new HashSet<int>();
        private readonly List<SpriteRenderer> _irrigation = new List<SpriteRenderer>();
        private string _irrigationFor;
        private SpriteRenderer _well;

        /// <summary>The edge between two acres carries water: the canal, or a channel on the east acre's west edge.</summary>
        private bool WaterEdge(MapVm map, int tile, int nx, int ny)
        {
            int x = TX(tile), y = TY(tile);
            if (map.CanalRow >= 0 && nx == x && System.Math.Min(y, ny) == map.CanalRow && System.Math.Max(y, ny) == map.CanalRow + 1
                && x >= map.CanalFrom && x <= map.CanalTo) return true;
            if (ny != y) return false;
            if (nx == x - 1) return _channels.Contains(tile);
            return nx == x + 1 && _channels.Contains(TileAt(nx, y));
        }

        /// <summary>The canal's segments and its headwall at the lane, and each field channel with its gate (drawn with the bunds).</summary>
        private void DrawCanal(MapVm map)
        {
            if (map.CanalRow < 0) return;
            for (int x = map.CanalFrom; x <= map.CanalTo; x++)
            {
                int t = TileAt(x, map.CanalRow);
                AddBund(map.CanalDry ? "canal_x_dry" : "canal_x", t, EdgeSW, CropBase + Order(t, _width, 88, EdgeSW.y));
            }
            int end = TileAt(map.CanalTo, map.CanalRow);
            Vector3 head = OnTile(end, new Vector2(0.5f, -0.5f));
            AddBund("canal_end", end, (Vector2)(head - TileCentre(end)), Order(end, _width, 89, head.y - TileCentre(end).y));
            foreach (int t in _channels)
            {
                AddBund(map.Tiles[t].ChannelDry ? "channel_y_dry" : "channel_y", t, EdgeNW, CropBase + Order(t, _width, 4, EdgeNW.y));
                int y = TY(t);
                if (y != map.CanalRow && y != map.CanalRow + 1) continue;
                // The gate at the channel's head, on the field's own edge where it meets the canal: the north corner below the canal,
                // the west corner above it.
                Vector3 gate = OnTile(t, y == map.CanalRow + 1 ? new Vector2(-0.5f, 0.42f) : new Vector2(-0.5f, -0.42f));
                AddBund("channel_gate", t, (Vector2)(gate - TileCentre(t)), Order(t, _width, 5, gate.y - TileCentre(t).y));
            }
        }

        /// <summary>Drip under the crops, outlets on pumped fields, the borewell's room and the pump on the well: redrawn when they change.</summary>
        private void RefreshIrrigation(MapVm map)
        {
            var key = new System.Text.StringBuilder();
            foreach (TileVm t in map.Tiles) if (t.Pumped) key.Append('p').Append(t.Id);
            foreach (BuildingVm b in map.Buildings)
                if (b.DefId == "drip" || b.DefId == "borewell" || b.DefId == "pump") key.Append(b.DefId[0]).Append(b.TileId);
            if (map.SolarPump) key.Append("sp").Append(map.HomePicture); // the panel lies on the home's roof, which changes with its step
            if (map.SolarBorewell) key.Append("sb");
            string k = key.ToString();
            if (k == _irrigationFor) { foreach (SpriteRenderer r in _irrigation) r.color = _tint; return; }
            _irrigationFor = k;
            foreach (SpriteRenderer r in _irrigation) Destroy(r.gameObject);
            _irrigation.Clear();
            _roofPanels.Clear();

            bool pump = false;
            foreach (BuildingVm b in map.Buildings)
            {
                if (b.DefId == "pump") pump = true;
                if (b.DefId == "drip") Irrigation("drip", b.TileId, Vector2.zero, CropBase + Order(b.TileId, _width, 19), 1f);
                if (b.DefId == "borewell")
                {
                    Irrigation("tubewell", b.TileId, BorewellRoom, 0, 0.8f);
                    if (map.SolarBorewell) { Vector3 room = OnTile(b.TileId, BorewellRoom); RoofPanel(room + (Vector3)PanelOnPumpRoom, Order(b.TileId, _width, 45, room.y - TileCentre(b.TileId).y), 0.75f, new Hit(HitKind.Tile, b.TileId)); }
                }
            }
            if (pump && map.SolarPump) // the well pump's panel lies on your roof (the owner, 2026-11-29)
                foreach (SpriteRenderer r in _buildings) if (r.name == "hut") RoofPanel(r.transform.position + (Vector3)PanelOn(map.HomePicture), r.sortingOrder, 1f, new Hit(HitKind.Hut, 0));
            foreach (TileVm t in map.Tiles)
                if (t.Pumped && !HasBorewell(map, t.Id)) Irrigation("pump_outlet", t.Id, new Vector2(-0.24f, 0.24f), 0, 1f);
            if (_well == null) foreach (SpriteRenderer r in _buildings) if (r.name == "well") _well = r;
            Sprite well = SpriteBank.Rendered(pump ? "well_pump" : "well");
            if (_well != null && well != null) _well.sprite = well;
        }

        private static readonly Vector2 BorewellRoom = new Vector2(-0.34f, 0.34f);

        // Where a solar panel lies on a roof, in world units from the building's own spot: on the founder's front thatch, on the pump room's slab.
        private static readonly Vector2 PanelOnHut = new Vector2(-0.124f, 0.233f), PanelOnPumpRoom = new Vector2(0.017f, 0.084f);

        // The home's steps (US-290): the khaprail's front tiles, the pucca's slab clear of the tank, the haveli's left wing clear of the courtyard.
        // A site keeps the old home's place: the scaffolding stands round it.
        private static Vector2 PanelOn(string home)
        {
            if (home == null) return PanelOnHut;
            if (home.StartsWith("home_khaprail", System.StringComparison.Ordinal)) return home.EndsWith("_building", System.StringComparison.Ordinal) ? PanelOnHut : new Vector2(-0.124f, 0.26f);
            if (home.StartsWith("home_pucca", System.StringComparison.Ordinal)) return home.EndsWith("_building", System.StringComparison.Ordinal) ? new Vector2(-0.124f, 0.26f) : new Vector2(-0.06f, 0.30f);
            if (home.StartsWith("home_haveli", System.StringComparison.Ordinal)) return home.EndsWith("_building", System.StringComparison.Ordinal) ? new Vector2(-0.06f, 0.30f) : new Vector2(-0.16f, 0.30f);
            return PanelOnHut;
        }

        // A tap on a roof panel opens what it lies on: it stands high, over a tree place or the acre behind.
        private readonly List<KeyValuePair<Vector3, Hit>> _roofPanels = new List<KeyValuePair<Vector3, Hit>>();
        private const float PanelMiddle = 0.054f, PanelReach = 0.10f; // above its anchor, and how near a tap counts, at full size

        private Hit PickRoofPanel(Vector2 w)
        {
            foreach (KeyValuePair<Vector3, Hit> p in _roofPanels) // z holds the panel's scale
                if (Vector2.Distance(w, new Vector2(p.Key.x, p.Key.y + PanelMiddle * p.Key.z)) < PanelReach * p.Key.z) return p.Value;
            return Hit.None;
        }

        /// <summary>A solar panel on a roof, drawn just over the building under it.</summary>
        private void RoofPanel(Vector3 pos, int under, float scale, Hit opens)
        {
            _roofPanels.Add(new KeyValuePair<Vector3, Hit>(new Vector3(pos.x, pos.y, scale), opens));
            SpriteRenderer r = NewRenderer("solar_panel", SpriteBank.Rendered("solar_panel"), pos, under + 1);
            r.transform.localScale = Vector3.one * scale;
            r.color = _tint;
            _irrigation.Add(r);
        }

        private static bool HasBorewell(MapVm map, int tile)
        {
            foreach (BuildingVm b in map.Buildings) if (b.DefId == "borewell" && b.TileId == tile) return true;
            return false;
        }

        /// <summary>One piece on a tile; order 0 sorts it by its own depth on the tile.</summary>
        private void Irrigation(string sprite, int tile, Vector2 at, int order, float scale)
        {
            Vector3 pos = at == Vector2.zero ? TileCentre(tile) : OnTile(tile, at);
            SpriteRenderer r = NewRenderer(sprite, SpriteBank.Rendered(sprite), pos, order != 0 ? order : Order(tile, _width, 45, pos.y - TileCentre(tile).y));
            r.transform.localScale = Vector3.one * scale;
            r.color = _tint;
            _irrigation.Add(r);
        }
    }
}
