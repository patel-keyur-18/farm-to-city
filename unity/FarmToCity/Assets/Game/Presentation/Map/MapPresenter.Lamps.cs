using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>The town's street lamps (ADR 0388, Preview 104): a pole for each, and at night its light on the ground and round its head. An avenue's lamps are in its own picture: only their light.</summary>
    public sealed partial class MapPresenter
    {
        private const int LampOrder = 29000;   // light falls on what stands there too; under the weather
        private const float LampHead = 0.205f, LampArm = 0.07f;   // how high the head is on screen, and how far out on its arm
        private static readonly Color PoolLight = new Color(1f, 0.81f, 0.50f, 0.45f), HeadLight = new Color(1f, 0.91f, 0.71f, 0.95f);

        private sealed class LampView { public LampVm Vm; public SpriteRenderer Pole, Pool, Head; }

        private readonly List<LampView> _lamps = new List<LampView>();
        private static Sprite s_soft;

        /// <summary>A round soft light, brightest in the middle.</summary>
        private static Sprite Soft
        {
            get
            {
                if (s_soft != null) return s_soft;
                const int n = 64;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "lampLight" };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 1.8f)));
                    }
                t.SetPixels32(px);
                t.Apply(false, true);
                return s_soft = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            }
        }

        private void RefreshLamps(MapVm map)
        {
            bool same = _lamps.Count == map.Lamps.Count;
            for (int i = 0; same && i < _lamps.Count; i++) same = _lamps[i].Vm.TileId == map.Lamps[i].TileId && _lamps[i].Vm.Arm == map.Lamps[i].Arm;
            if (!same) BuildLamps(map);
            for (int i = 0; i < _lamps.Count; i++)
            {
                LampView v = _lamps[i];
                if (v.Pole != null) v.Pole.color = _tint;
                v.Pool.enabled = v.Head.enabled = map.Lamps[i].Lit;
            }
        }

        private void BuildLamps(MapVm map)
        {
            foreach (LampView v in _lamps)
            {
                if (v.Pole != null) Destroy(v.Pole.gameObject);
                Destroy(v.Pool.gameObject);
                Destroy(v.Head.gameObject);
            }
            _lamps.Clear();
            foreach (LampVm l in map.Lamps)
            {
                Vector3 at = OnTile(l.TileId, new Vector2(l.X, l.Y));
                bool pole = l.Arm != LampVm.Avenue;
                Vector2 arm = l.Arm == "x" ? Vector2.right : l.Arm == "xb" ? Vector2.left : l.Arm == "y" ? Vector2.up : l.Arm == "yb" ? Vector2.down : Vector2.zero;
                var over = new Vector3((arm.x + arm.y) * LampArm * HalfWidth, (arm.y - arm.x) * LampArm * _grid.HalfHeight, 0f);
                var v = new LampView { Vm = l };
                if (pole) v.Pole = NewRenderer("lamp", SpriteBank.Rendered("street_lamp_" + l.Arm), at, Order(l.TileId, _width, 45, at.y - TileCentre(l.TileId).y));
                v.Pool = NewRenderer("lampPool", Soft, at + over * 1.6f, LampOrder);
                v.Pool.transform.localScale = pole ? new Vector3(0.64f, 0.32f, 1f) : new Vector3(0.95f, 0.48f, 1f);
                v.Pool.color = PoolLight;
                v.Head = NewRenderer("lampHead", Soft, at + over + new Vector3(0f, LampHead, 0f), LampOrder + 1);
                v.Head.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
                v.Head.color = HeadLight;
                _lamps.Add(v);
            }
        }
    }
}
