using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// Businesses (spec 016 §7): the mill's shed at the back of its acre, its front towards the camera (ADR 0065), the acre drawn as
    /// its work yard with a shade tree behind; while it grinds for the area, people wait in the yard with their grain. Offsets are
    /// render.py's world units from the acre's centre (+x lower right, +y upper right).
    /// </summary>
    public sealed partial class MapPresenter
    {
        private static readonly Vector2 MillAt = new Vector2(0.06f, 0.16f);

        /// <summary>On a walled estate plot it stands further forward, off the back wall (the owner, 2026-12-29).</summary>
        private static readonly Vector2 EstateAt = new Vector2(0.03f, 0.05f);

        private readonly HashSet<int> _estateTiles = new HashSet<int>();

        /// <summary>Where a business's picture stands on its acre.</summary>
        private Vector3 BusinessSpot(int tile) { return OnTile(tile, _estateTiles.Contains(tile) ? EstateAt : MillAt); }

        /// <summary>Where people wait their turn: in the yard before the shed, a little apart (the first nearest the door).</summary>
        private static readonly Vector2[] MillQueueAt = { new Vector2(-0.04f, -0.10f), new Vector2(-0.16f, -0.18f), new Vector2(-0.28f, -0.26f) };

        /// <summary>Where whoever works a business moves about: before its front, clear of the queue (spec 016 AC-16).</summary>
        private static readonly Vector2[] BusinessWorkAt = { new Vector2(0.10f, -0.12f), new Vector2(0.18f, -0.06f), new Vector2(0.24f, -0.14f) };

        private static readonly VillagePiece[] MillProps = { new VillagePiece("village_tree", -0.38f, 0.36f) };

        private readonly HashSet<int> _businessTiles = new HashSet<int>();

        /// <summary>A business on two acres (the textile mill, spec 050 G8), by each of its acres: the middle of the two, and whether they lie down the map's rows.</summary>
        private readonly Dictionary<int, (Vector3 Middle, bool AlongY)> _wide = new Dictionary<int, (Vector3, bool)>();

        /// <summary>The acre of a pair nearer the camera: the picture is drawn in its place in the order.</summary>
        private int Nearer(int a, int b) { return TX(a) + TY(a) >= TX(b) + TY(b) ? a : b; }

        /// <summary>A place in the yard before a business on two acres: the yard runs along its long front, which always looks at the camera.</summary>
        private Vector3 WideYard((Vector3 Middle, bool AlongY) w, float along)
        {
            Vector2 p = w.AlongY ? new Vector2(0.31f, along) : new Vector2(along, -0.31f);
            return w.Middle + new Vector3((p.x + p.y) * HalfWidth, (p.y - p.x) * _grid.HalfHeight, 0f);
        }

        private readonly Dictionary<long, SpriteRenderer> _businesses = new Dictionary<long, SpriteRenderer>();
        private readonly Dictionary<long, int> _businessTile = new Dictionary<long, int>();
        /// <summary>The smoke over a working chimney (spec 032 §3.11), by business: its picture was modelled at the chimney's own place.</summary>
        private readonly Dictionary<long, SpriteRenderer> _businessSmoke = new Dictionary<long, SpriteRenderer>();
        private readonly Dictionary<long, List<SpriteRenderer>> _businessProps = new Dictionary<long, List<SpriteRenderer>>();

        private void RefreshBusinesses(MapVm map, bool animate)
        {
            var seen = new HashSet<long>();
            _businessTiles.Clear();
            _wide.Clear();
            if (_estateTiles.Count == 0) foreach (TileVm t in map.Tiles) if (t.Kind == TileKind.Estate) _estateTiles.Add(t.Id);
            foreach (BusinessVm b in map.Businesses)
            {
                if (b.Pitch >= 0) continue; // a shop on a pitch is drawn with the square (MapPresenter.Shops)
                if (b.InShopHouse) { _businessTile[b.Id] = b.TileId; continue; } // drawn as its house (spec 037 §3.5); its keeper and customers stand there
                seen.Add(b.Id);
                _businessTile[b.Id] = b.TileId;
                _businessTiles.Add(b.TileId);
                bool wide = b.SecondTile >= 0;
                Vector3 pos = wide ? (TileCentre(b.TileId) + TileCentre(b.SecondTile)) / 2f : BusinessSpot(b.TileId);
                if (wide)
                {
                    _businessTiles.Add(b.SecondTile);
                    _wide[b.TileId] = _wide[b.SecondTile] = (pos, b.AlongY);
                }
                int order = wide ? Order(Nearer(b.TileId, b.SecondTile), _width, 45, 0f) : Order(b.TileId, _width, 45, pos.y - TileCentre(b.TileId).y);
                if (!_businesses.TryGetValue(b.Id, out SpriteRenderer r))
                {
                    _businesses[b.Id] = r = NewRenderer("business" + b.Id, SpriteBank.Rendered(b.Picture) ?? SpriteBank.Hut, pos, order);
                    SpriteRenderer shadow = NewRenderer("business" + b.Id + "Shadow", SpriteBank.ContactShadow, pos, order - 1, r.transform);
                    shadow.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
                    shadow.enabled = !wide; // its yard and plinth stand on the ground themselves
                    if (animate) Pop(r.transform, 1f);
                    var props = new List<SpriteRenderer>();
                    if (!wide) foreach (VillagePiece piece in MillProps)
                    {
                        Vector3 at = OnTile(b.TileId, new Vector2(piece.X, piece.Y));
                        props.Add(NewRenderer("business" + b.Id + piece.Sprite, SpriteBank.Rendered(piece.Sprite), at, Order(b.TileId, _width, 45, at.y - TileCentre(b.TileId).y)));
                    }
                    _businessProps[b.Id] = props;
                }
                r.sprite = SpriteBank.Rendered(b.Picture) ?? r.sprite;
                r.color = _tint;
                RefreshSmoke(b, r, order);
                foreach (SpriteRenderer p in _businessProps[b.Id]) p.color = _tint;
            }
            foreach (long id in new List<long>(_businesses.Keys))
            {
                if (seen.Contains(id)) continue;
                Destroy(_businesses[id].gameObject);
                foreach (SpriteRenderer p in _businessProps[id]) Destroy(p.gameObject);
                _businesses.Remove(id);
                _businessTile.Remove(id);
                _businessSmoke.Remove(id); // its smoke is a child of the building: destroyed with it
                _businessProps.Remove(id);
            }
        }

        /// <summary>Smoke while the chimney is in use, none otherwise (spec 032 §3.11): a still picture just over its building.</summary>
        private void RefreshSmoke(BusinessVm b, SpriteRenderer building, int order)
        {
            bool has = _businessSmoke.TryGetValue(b.Id, out SpriteRenderer smoke);
            if (b.Smoke == null)
            {
                if (has) smoke.enabled = false;
                return;
            }
            if (!has) _businessSmoke[b.Id] = smoke = NewRenderer("business" + b.Id + "Smoke", SpriteBank.Rendered(b.Smoke), building.transform.position, order + 1, building.transform);
            smoke.enabled = true;
            smoke.color = _tint;
        }

        private Vector3 MillQueue(long businessId, int tile, int place)
        {
            Vector3? atPitch = PitchCustomer(businessId, tile, place); // a shop's customers at its counter (spec 017 §7)
            if (atPitch.HasValue) return atPitch.Value;
            if (_wide.TryGetValue(tile, out (Vector3, bool) w)) return WideYard(w, 0.1f * place);
            return OnTile(tile, MillQueueAt[Mathf.Clamp(place, 0, MillQueueAt.Length - 1)]);
        }
    }
}
