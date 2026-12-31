using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// The village clinic and the doctor's quarters on their plots (spec 023 §3.1, US-148), as the school: the empty plot, the site while
    /// it is built, then the building facing the camera with its gate on the main street.
    /// </summary>
    public sealed partial class MapPresenter
    {
        private int _clinicStage = -1, _quartersStage = -1, _secondaryStage = -1;
        private readonly int[] _stationStage = { -1, -1 };
        private int _embankmentStage = -1, _solarStage = -1, _collegeStage = -1, _hospitalStage = -1, _mallPlot = -1, _mallSign = -1, _itPlot = -1, _itSign = -1, _exportPlot = -1, _exportSign = -1;
        private readonly System.Collections.Generic.List<SpriteRenderer> _bankPieces = new System.Collections.Generic.List<SpriteRenderer>(), _water = new System.Collections.Generic.List<SpriteRenderer>();
        private readonly int[] _civicStage = { -1, -1, -1 };
        private static readonly string[] CivicBuilt = { "village_watchman_e", "village_hall_e", "village_playground_e" };
        private readonly int[] _utilityStage = { -1, -1, -1, -1, -1, -1, -1, -1 };
        private static readonly string[] UtilityIds = { "tower", "generator", "grid", "drains", "collection", "treatment", "sewage", "recycling" };
        private static readonly string[] CivicPlot = { "place_watchman_plot", "place_hall_plot", "place_playground_plot" };

        private readonly System.Collections.Generic.Dictionary<int, SpriteRenderer> _enlarging = new System.Collections.Generic.Dictionary<int, SpriteRenderer>();

        /// <summary>Public buildings at their size (spec 047 §3.5, Preview 78), after their stages are drawn; while the next step is built, its materials and scaffolding over the picture.</summary>
        private void RefreshEnlarged(MapVm map)
        {
            foreach (EnlargedVm e in map.Enlarged)
            {
                if (!_places.TryGetValue(e.Tile, out SpriteRenderer place)) continue;
                Sprite at = SpriteBank.Rendered(e.Picture);
                if (at != null && place.sprite != at) place.sprite = at;
                if (e.Works && !_enlarging.ContainsKey(e.Tile))
                    _enlarging[e.Tile] = NewRenderer("enlarging" + e.Tile, SpriteBank.Rendered(e.Walled ? "village_enlarging_e" : "village_enlarging_yard_e"), place.transform.position, place.sortingOrder + 1);
            }
            foreach (int tile in new System.Collections.Generic.List<int>(_enlarging.Keys))
            {
                if (map.Enlarged.Exists(e => e.Tile == tile && e.Works)) { _enlarging[tile].color = _tint; continue; }
                Destroy(_enlarging[tile].gameObject);
                _enlarging.Remove(tile);
            }
        }

        private readonly System.Collections.Generic.Dictionary<int, int> _watchStage = new System.Collections.Generic.Dictionary<int, int>();

        /// <summary>The watchman's further posts (ADR 0380): a small cabin on the road's verge, facing the road, its walls half up while it is built. They are places like the village's, so a tap opens their page.</summary>
        private void RefreshWatchPosts(MapVm map)
        {
            foreach (System.Collections.Generic.KeyValuePair<int, int> p in map.WatchPosts)
            {
                if (_watchStage.TryGetValue(p.Key, out int stage) && stage == p.Value) continue;
                RemoveWatchPost(p.Key);
                bool rows = AlongRows(map, p.Key);
                string name = "village_watch_post_" + (p.Value == 2 ? "" : "building_") + (rows ? "s" : "e");
                _places[p.Key] = NewRenderer(name, SpriteBank.Rendered(name), WatchPostAt(p.Key, rows), AcreOrder(p.Key, rows ? VergeBehind : VergeBeside));
                _watchStage[p.Key] = p.Value;
            }
            foreach (int tile in new System.Collections.Generic.List<int>(_watchStage.Keys)) if (!map.WatchPosts.ContainsKey(tile)) RemoveWatchPost(tile);
        }

        private void RemoveWatchPost(int tile)
        {
            if (!_watchStage.Remove(tile)) return;
            Destroy(_places[tile].gameObject);
            _places.Remove(tile);
        }

        // Near a corner of the acre, so the post is clear of every road that meets there.
        private static readonly Vector2 VergeBehind = new Vector2(-0.3f, 0.38f), VergeBeside = new Vector2(-0.38f, 0.3f);

        /// <summary>The road here runs along the map's rows (or crosses one that does).</summary>
        private static bool AlongRows(MapVm map, int tile) { return (map.Tiles[tile].RoadLinks & 3) != 0; }

        private Vector3 WatchPostAt(int tile, bool rows) { return OnAcre(tile, rows ? VergeBehind : VergeBeside); }

        /// <summary>The post's ghost where it will stand beside this road acre; anywhere else in the acre's middle, red.</summary>
        public void ShowWatchPostGhost(MapVm map, int tile, bool allowed)
        {
            bool rows = AlongRows(map, tile);
            PlaceGhost(SpriteBank.Rendered("village_watch_post_" + (rows ? "s" : "e")), 2.2f, allowed ? WatchPostAt(tile, rows) : TileCentre(tile), tile, allowed); // larger than it will be: the map is far out here
            if (!allowed) return;
            _ghost.color = Color.white; // among the lit places: in its own colours, on a gold acre
            _ghostRing.color = new Color(1f, 0.8f, 0.15f, 1f);
        }

        private void RefreshClinic(MapVm map)
        {
            if (map.ClinicTile >= 0 && map.ClinicStage != _clinicStage && _places.TryGetValue(map.ClinicTile, out SpriteRenderer c))
            {
                _clinicStage = map.ClinicStage;
                c.sprite = SpriteBank.Rendered(map.ClinicStage == 2 ? "village_clinic_e" : map.ClinicStage == 1 ? "village_clinic_building_e" : "place_clinic_plot");
            }
            if (map.QuartersTile >= 0 && map.QuartersStage != _quartersStage && _places.TryGetValue(map.QuartersTile, out SpriteRenderer q))
            {
                _quartersStage = map.QuartersStage;
                q.sprite = SpriteBank.Rendered(map.QuartersStage == 2 ? "village_quarters_e" : map.QuartersStage == 1 ? "village_quarters_building_e" : "place_quarters_plot");
            }
            if (map.SecondaryTile >= 0 && map.SecondaryStage != _secondaryStage) // the secondary school on the spare plot (spec 036 §3.6): the plot's sign, the site, the school
            {
                _secondaryStage = map.SecondaryStage;
                string name = map.SecondaryStage == 2 ? "village_secondary_e" : map.SecondaryStage == 1 ? "village_secondary_building_e" : "place_secondary_plot";
                if (_places.TryGetValue(map.SecondaryTile, out SpriteRenderer sp)) sp.sprite = SpriteBank.Rendered(name);
                else
                {
                    Vector3 pos = TileCentre(map.SecondaryTile);
                    _places[map.SecondaryTile] = NewRenderer(name, SpriteBank.Rendered(name), pos, Order(map.SecondaryTile, _width, 45, 0f));
                }
            }
            for (int i = 0; i < 2; i++) // the police and fire stations (spec 043 §3.1): from the Town the plot, the site, the station
                if (map.StationTile[i] >= 0 && map.StationStage[i] != _stationStage[i])
                {
                    _stationStage[i] = map.StationStage[i];
                    string id = i == 0 ? "police" : "fire", name = map.StationStage[i] == 2 ? "village_" + id + "_e" : map.StationStage[i] == 1 ? "village_" + id + "_building_e" : "place_" + id + "_plot";
                    if (_places.TryGetValue(map.StationTile[i], out SpriteRenderer st)) st.sprite = SpriteBank.Rendered(name);
                    else _places[map.StationTile[i]] = NewRenderer(name, SpriteBank.Rendered(name), TileCentre(map.StationTile[i]), Order(map.StationTile[i], _width, 45, 0f));
                }
            if (map.EmbankmentTile >= 0 && map.EmbankmentStage != _embankmentStage) // the embankment (spec 043 §3.3): the plot's sign, the site, then the bank along the river
            {
                _embankmentStage = map.EmbankmentStage;
                string name = map.EmbankmentStage == 2 ? "village_embankment_e" : map.EmbankmentStage == 1 ? "village_embankment_building_e" : "place_embankment_plot";
                if (_places.TryGetValue(map.EmbankmentTile, out SpriteRenderer em)) em.sprite = SpriteBank.Rendered(name);
                else _places[map.EmbankmentTile] = NewRenderer(name, SpriteBank.Rendered(name), TileCentre(map.EmbankmentTile), Order(map.EmbankmentTile, _width, 45, 0f));
                foreach (SpriteRenderer r in _bankPieces) Destroy(r.gameObject);
                _bankPieces.Clear();
                if (map.EmbankmentStage == 2)
                    foreach (int t in map.Banks)
                        if (t != map.EmbankmentTile) _bankPieces.Add(NewRenderer("bank" + t, SpriteBank.Rendered("village_embankment_e"), TileCentre(t), Order(t, _width, 45, 0f)));
            }
            if (map.SolarTiles != null && map.SolarStage != _solarStage) // the solar park (spec 049 §3.4): its sign on the acre with the gate, then the works or the park on all of them
            {
                _solarStage = map.SolarStage;
                for (int i = 0; i < map.SolarTiles.Count; i++)
                {
                    int t = map.SolarTiles[i];
                    bool last = i == map.SolarTiles.Count - 1;
                    string name = map.SolarStage == 0 ? (last ? "place_solar_plot" : null) : map.SolarStage == 1 ? "village_solar_site" : i == 0 ? "village_solar_w" : last ? "village_solar_e" : "village_solar_m";
                    Sprite at = name == null ? null : SpriteBank.Rendered(name);
                    if (_places.TryGetValue(t, out SpriteRenderer acre)) acre.sprite = at;
                    else _places[t] = NewRenderer("solar" + t, at, TileCentre(t), Order(t, _width, 45, 0f));
                }
            }
            TwoAcres("college", map.CollegeTiles, map.CollegeStage, ref _collegeStage); // spec 049 §3.2, §3.3
            TwoAcres("hospital", map.HospitalTiles, map.HospitalStage, ref _hospitalStage);
            if (map.MallPlot != null) _mallSign = map.MallPlot[map.MallPlot.Count - 1]; // spec 051 §3.1: the sign on the town's plot until your mall stands there
            if (map.MallPlot == null && _mallPlot == 0) { _mallPlot = -1; _places[_mallSign].sprite = null; }
            TwoAcres("mall", map.MallPlot, 0, ref _mallPlot);
            if (map.ItPlot != null) _itSign = map.ItPlot[map.ItPlot.Count - 1]; // the IT firm's, the same (§3.5)
            if (map.ItPlot == null && _itPlot == 0) { _itPlot = -1; _places[_itSign].sprite = null; }
            TwoAcres("it", map.ItPlot, 0, ref _itPlot);
            if (map.ExportPlot != null) _exportSign = map.ExportPlot[map.ExportPlot.Count - 1]; // and the export house's (spec 052 §3.1)
            if (map.ExportPlot == null && _exportPlot == 0) { _exportPlot = -1; _places[_exportSign].sprite = null; }
            TwoAcres("export", map.ExportPlot, 0, ref _exportPlot);
            foreach (SpriteRenderer r in _bankPieces) r.color = _tint;
            if (map.Flooded.Count != _water.Count) // flood water over the low ground (the river's own picture, see-through)
            {
                foreach (SpriteRenderer r in _water) Destroy(r.gameObject);
                _water.Clear();
                foreach (int t in map.Flooded)
                {
                    SpriteRenderer w = NewRenderer("flood" + t, SpriteBank.Rendered("edge_water"), TileCentre(t), Order(t, _width, 30, 0f));
                    _water.Add(w);
                }
            }
            foreach (SpriteRenderer r in _water) r.color = new Color(_tint.r, _tint.g, _tint.b, 0.55f);
            for (int i = 0; i < _civicStage.Length; i++) // the civic buildings (spec 023 §3.7): the plot, then the building
                if (map.CivicTile[i] >= 0 && map.CivicStage[i] != _civicStage[i] && _places.TryGetValue(map.CivicTile[i], out SpriteRenderer p))
                {
                    _civicStage[i] = map.CivicStage[i];
                    p.sprite = SpriteBank.Rendered(map.CivicStage[i] == 2 ? CivicBuilt[i] : CivicPlot[i]);
                }
            for (int u = 0; u < _utilityStage.Length; u++) // the utilities (spec 025 §3.1): the plot, then what stands; the generator without smoke once the grid came
                if (map.UtilityTile[u] >= 0 && map.UtilityStage[u] != _utilityStage[u])
                {
                    _utilityStage[u] = map.UtilityStage[u];
                    string name = map.UtilityStage[u] == 3 ? "village_generator_off_e" : map.UtilityStage[u] == 2 ? "village_" + UtilityIds[u] + "_e"
                        : map.UtilityStage[u] == 1 ? "village_" + UtilityIds[u] + "_building_e" : "place_" + UtilityIds[u] + "_plot";
                    if (_places.TryGetValue(map.UtilityTile[u], out SpriteRenderer w)) w.sprite = SpriteBank.Rendered(name);
                    else _places[map.UtilityTile[u]] = NewRenderer(name, SpriteBank.Rendered(name), TileCentre(map.UtilityTile[u]), Order(map.UtilityTile[u], _width, 45, 0f)); // the plants' plots show from the Town
                }
            RefreshWatchPosts(map);
            RefreshEnlarged(map);
        }

        /// <summary>A district building over two acres, one picture: its plot's sign, the works, the building.</summary>
        private void TwoAcres(string id, IReadOnlyList<int> tiles, int stage, ref int shown)
        {
            if (tiles == null || stage == shown) return;
            shown = stage;
            Sprite sprite = SpriteBank.Rendered(stage == 0 ? "place_" + id + "_plot" : stage == 1 ? "village_" + id + "_site" : "village_" + id);
            int front = tiles[tiles.Count - 1];
            if (_places.TryGetValue(front, out SpriteRenderer at)) at.sprite = sprite;
            else _places[front] = NewRenderer(id, sprite, (TileCentre(tiles[0]) + TileCentre(front)) / 2f, Order(front, _width, 45, 0f));
        }
    }
}
