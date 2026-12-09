using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// The square's pitches (spec 017 §3.4, layout D approved 2026-11-05): round the banyan, pitch I at the acre's left corner, II on its
    /// front edge, III at its right corner, at 85%. Each is drawn empty, or with the shop of yours on it; its customers stand at the
    /// counter in front. Positions are tile-local (−0.5 to 0.5; +x lower right, +y upper right).
    /// </summary>
    public sealed partial class MapPresenter
    {
        private static readonly Vector2[] PitchAt = { new Vector2(-0.36f, -0.34f), new Vector2(0.12f, -0.36f), new Vector2(0.36f, 0.32f) };
        private const float PitchScale = 0.85f;

        /// <summary>Where a pitch's customers stand: before its counter (its front faces −y, pitch III's +x), a little apart.</summary>
        private static readonly Vector2[][] PitchCustomersAt =
        {
            new[] { new Vector2(-0.30f, -0.46f), new Vector2(-0.22f, -0.44f) },
            new[] { new Vector2(0.10f, -0.47f), new Vector2(0.18f, -0.46f) },
            new[] { new Vector2(0.46f, 0.26f), new Vector2(0.45f, 0.36f) },
        };

        /// <summary>Where whoever runs a pitch's shop stands: behind its counter.</summary>
        private static readonly Vector2[] PitchWorkAt = { new Vector2(-0.38f, -0.24f), new Vector2(0.10f, -0.26f), new Vector2(0.26f, 0.30f) };

        private int _squareTile = -1;
        private readonly List<SpriteRenderer> _pitches = new List<SpriteRenderer>();
        private readonly Dictionary<long, int> _pitchOf = new Dictionary<long, int>();

        private void RefreshPitches(MapVm map, bool animate)
        {
            _pitchOf.Clear();
            _squareTile = map.SquareTile;
            if (map.SquareTile < 0) return;
            var on = new string[map.Pitches];
            foreach (BusinessVm b in map.Businesses)
                if (b.Pitch >= 0 && b.Pitch < on.Length)
                {
                    on[b.Pitch] = b.Picture; // half set up while it is being built (spec 032 §3.11)
                    _pitchOf[b.Id] = b.Pitch;
                }
            for (int p = 0; p < map.Pitches && p < PitchAt.Length; p++)
            {
                string newcomer = p < map.NewcomerOnPitch.Length ? map.NewcomerOnPitch[p] : null;
                string name = on[p] != null ? on[p] : newcomer != null ? "newcomer_" + newcomer + "_pitch_" + (p + 1) : "pitch_empty_" + (p + 1);
                Sprite s = SpriteBank.Rendered(name) ?? SpriteBank.Rendered("pitch_empty_" + (p + 1));
                if (p == _pitches.Count)
                {
                    SpriteRenderer r = NewRenderer("pitch" + p, s, OnAcre(map.SquareTile, PitchAt[p]), AcreOrder(map.SquareTile, PitchAt[p]));
                    r.transform.localScale = Vector3.one * PitchScale;
                    _pitches.Add(r);
                }
                SpriteRenderer pitch = _pitches[p];
                if (pitch.sprite != s)
                {
                    pitch.sprite = s;
                    if (animate && (on[p] != null || newcomer != null)) Pop(pitch.transform, PitchScale);
                }
                pitch.color = _tint;
            }
            RefreshCart(map, animate);
        }

        /// <summary>
        /// A tap on a pitch's picture (empty, yours or a newcomer's) opens the square, as its ground does (spec 032 AC-28). It is
        /// checked before the village buildings: their wide circles reach over pitch I, which stands in front of the village tea stall.
        /// The box is the stalls' drawn area from the pitch's spot; an empty pitch is only a low plinth.
        /// </summary>
        private Hit PickPitch(Vector2 w)
        {
            for (int p = 0; p < _pitches.Count; p++)
            {
                Vector2 d = w - (Vector2)_pitches[p].transform.position;
                float top = _pitches[p].sprite != null && _pitches[p].sprite.name.StartsWith("pitch_empty_") ? 0.09f : 0.24f;
                if (Mathf.Abs(d.x) < 0.14f && d.y > -0.07f && d.y < top) return new Hit(HitKind.Tile, _squareTile);
            }
            // the newcomer's cart on the verge opens the square, which lists it (US-299)
            if (_cart != null && _cartOpens >= 0 && MapTaps.Pick(OneBox(_cart, _cartOpens), w.x, w.y, out _) >= 0) return new Hit(HitKind.Tile, _cartOpens);
            return Hit.None;
        }

        /// <summary>
        /// A newcomer's cart by the square when every pitch was taken (ADR 0095 §2, previewed 2026-11-08): on the verge of the lane
        /// between the village tea stall and the temple, off the lane itself.
        /// </summary>
        private static readonly Vector2 CartAt = new Vector2(-0.12f, 0.36f);
        private SpriteRenderer _cart;
        private int _cartOpens = -1;
        private string _cartKind;

        private void RefreshCart(MapVm map, bool animate)
        {
            if (map.NewcomerCart == _cartKind) { if (_cart != null) _cart.color = _tint; return; }
            _cartKind = map.NewcomerCart;
            _cartOpens = MapTaps.CartOpens(map);
            if (_cart != null) { Destroy(_cart.gameObject); _cart = null; }
            if (_cartKind == null || map.CartTile < 0) return;
            _cart = NewRenderer("newcomerCart", SpriteBank.Rendered("newcomer_" + _cartKind + "_cart_s"), OnAcre(map.CartTile, CartAt), AcreOrder(map.CartTile, CartAt));
            _cart.transform.localScale = Vector3.one * PitchScale;
            _cart.color = _tint;
            if (animate) Pop(_cart.transform, PitchScale);
        }

        /// <summary>
        /// A spot behind the counter of a shop on the square, or null off the square: a worker's own shop's (they stay at it), else, for
        /// the founder, one of yours.
        /// </summary>
        private Vector3? PitchWork(int tile, long business)
        {
            if (tile != _squareTile || _pitchOf.Count == 0) return null;
            int p;
            if (!_pitchOf.TryGetValue(business, out p))
            {
                var mine = new List<int>(_pitchOf.Values);
                p = mine[Random.Range(0, mine.Count)];
            }
            return p < PitchWorkAt.Length ? OnAcre(tile, PitchWorkAt[p]) : (Vector3?)null;
        }

        /// <summary>A customer's spot at a shop on a pitch, or null for one on an acre.</summary>
        private Vector3? PitchCustomer(long businessId, int tile, int place)
        {
            if (!_pitchOf.TryGetValue(businessId, out int p) || p >= PitchCustomersAt.Length) return null;
            Vector2[] at = PitchCustomersAt[p];
            return OnAcre(tile, at[Mathf.Clamp(place, 0, at.Length - 1)]);
        }
    }
}
