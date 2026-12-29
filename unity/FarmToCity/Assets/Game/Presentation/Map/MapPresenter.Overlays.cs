using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>The overlay hues (spec 024 §3.8, G7): one hue per overlay in five light-to-dark steps, never blue-to-red, so the key reads for colour-blind players too.</summary>
    public static class OverlayColours
    {
        private static readonly int[][] Ramps =
        {
            new[] { 0xEEF6D8, 0xCDE5A0, 0x9FCB62, 0x5FA23A, 0x2C6A26 }, // fertility: green
            new[] { 0xFDF1CF, 0xF8DC92, 0xEFBD4C, 0xD38A16, 0x9A5A05 }, // land value: amber
            new[] { 0xE6EEF8, 0xC1D6EE, 0x8FB4DE, 0x4F84C0, 0x1F4F8F }, // coverage: blue
            new[] { 0xF0E8F7, 0xD9C6EC, 0xB996D8, 0x8F5CBF, 0x5E2D95 }, // happiness: violet
            new[] { 0xF9E3DA, 0xF1C0AD, 0xE59470, 0xCB5E3C, 0x93321D }, // crime: terracotta red, once the town is read (spec 026)
            new[] { 0xCDE5A0, 0x5FA23A, 0xEFBD4C, 0x4F84C0, 0x8F5CBF }, // land use: kinds, not amounts (farmland, in the plan, homes, shops, industry; ADR 0233)
            new[] { 0xE7D3A6, 0xD2AE72, 0xB98748, 0x8F5E2E, 0x5F3817 }, // pollution: soot brown, one hue (spec 042 §3.3, Preview 38)
            new[] { 0xD9EBC0, 0xF0A63A, 0xB3261E }, // traffic: clear, busy, jammed, each darker than the last (spec 053 §3.5, Preview 90)
        };

        private const int CrimeGrey = 0xCFCFC8;

        /// <param name="live">False for crime before the town's first reading: one grey step, nothing to read.</param>
        public static Color Step(OverlayKind kind, int step, bool live = true)
        {
            if (kind == OverlayKind.Crime && !live) return Painter.Hex(CrimeGrey);
            int[] ramp = Ramps[(int)kind - 1];
            return Painter.Hex(ramp[Mathf.Clamp(step, 0, ramp.Length - 1)]);
        }
    }

    /// <summary>
    /// The overlay on the map (US-153): every acre it tints gets its step's colour over the ground and every other acre is dimmed, drawn as ONE
    /// mesh of 432 coloured diamonds (vertex colours). The map's sprites do not
    /// batch (a draw call each), so 432 tint sprites would have cost 430 draw calls; the mesh costs one. It is made once and recoloured.
    /// </summary>
    public sealed partial class MapPresenter
    {
        /// <summary>On the ground: above every crop (CropBase + a tile's order, at most about −4,000) and below everything that stands on it (from about −600), so a house is seen on its colour (ADR 0328).</summary>
        private const int OverlayOrder = -2500;
        private static readonly Color32 Dimmed = new Color32(26, 31, 15, 92);
        private const float TintAlpha = 0.92f, Inset = 0.965f;
        private static readonly Color PlainTeal = new Color(0.13f, 0.62f, 0.66f); // the flood plain, marked on the coverage overlay (spec 043 §3.3)
        private Mesh _tintMesh;
        private MeshRenderer _tintRenderer;
        private Color32[] _tintColours;

        public bool OverlayShown { get; private set; }

        private MeshRenderer NewMesh(string name, Mesh mesh, Texture texture, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(SpriteMaterial()) { mainTexture = texture }; // the sprite shader is always in the build; Shader.Find might not be
            r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        private void BuildOverlay()
        {
            int n = _width * _height;
            float hw = _grid.HalfWidth * Inset, hh = _grid.HalfHeight * Inset;
            var verts = new Vector3[n * 4];
            var uvs = new Vector2[n * 4];
            var tris = new int[n * 6];
            for (int t = 0; t < n; t++)
            {
                Vector3 c = TileCentre(t);
                int v = t * 4;
                verts[v] = new Vector3(c.x, c.y + hh, 0); verts[v + 1] = new Vector3(c.x + hw, c.y, 0);
                verts[v + 2] = new Vector3(c.x, c.y - hh, 0); verts[v + 3] = new Vector3(c.x - hw, c.y, 0);
                for (int k = 0; k < 4; k++) uvs[v + k] = new Vector2(0.5f, 0.5f);
                int i = t * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
            _tintMesh = new Mesh { name = "overlayTint" };
            _tintMesh.vertices = verts;
            _tintMesh.uv = uvs;
            _tintMesh.triangles = tris;
            _tintMesh.RecalculateBounds();
            _tintColours = new Color32[n * 4];
            _tintRenderer = NewMesh("overlayTint", _tintMesh, Texture2D.whiteTexture, OverlayOrder);
        }

        public void ShowOverlay(OverlayVm vm)
        {
            if (_tintMesh == null) BuildOverlay();
            OverlayShown = true;
            int n = _width * _height;
            for (int t = 0; t < n; t++)
            {
                int step = t < vm.Steps.Length ? vm.Steps[t] : OverlayVm.NoStep;
                Color32 c = Dimmed;
                if (step >= 0) { Color col = OverlayColours.Step(vm.Kind, step, vm.Labels.Count > 0); if (vm.Plain.Contains(t)) col = Color.Lerp(col, PlainTeal, 0.55f); col = col.linear; col.a = TintAlpha; c = col; } // a mesh's own colours are read as linear: unconverted, every step was a shade paler than its key (the Phase 3 Editor check, C3)
                for (int k = 0; k < 4; k++) _tintColours[t * 4 + k] = c;
            }
            _tintMesh.colors32 = _tintColours;
            _tintRenderer.enabled = true;
        }

        public void HideOverlay()
        {
            OverlayShown = false;
            if (_tintRenderer == null) return;
            _tintRenderer.enabled = false;
        }

        /// <summary>The tile under a world point, or -1 (an acre's own sheet is not what an overlay's tap opens).</summary>
        public int TileAt(Vector2 world) { return TileOfCell(_grid.Pick(world.x, world.y)); }

        /// <summary>Where a tile is on screen's world plane, for the tap card.</summary>
        public Vector2 TileWorld(int tile) { Vector3 c = TileCentre(tile); return new Vector2(c.x, c.y); }
    }
}
