using System.Collections.Generic;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Art
{
    /// <summary>
    /// Every sprite of the map: Blender renders from <c>tools/blender/render.py</c> (ADR 0039, ADR 0041 §8), looked up by state, so the
    /// map code never names a file. Only the Overlays button's picture is still drawn in code (spec 033's US-285 replaces it).
    /// </summary>
    public static class SpriteBank
    {
        /// <summary>Pixels per world unit at 1x: one tile is 132 px wide, so one world unit is one tile wide.</summary>
        public const float Ppu = 132f;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static Sprite Get(string key, System.Func<Sprite> make)
        {
            // "s == null" is Unity's check for a destroyed object: with fast enter-play-mode (no domain reload) the cache outlives the
            // textures made in the last play session, so re-create them.
            if (!Cache.TryGetValue(key, out Sprite s) || s == null) Cache[key] = s = make();
            return s;
        }

        // ---- Blender renders ----

        /// <summary>One manifest entry. <c>ppu</c> (when set) is this sprite's own pixels per world unit: the realistic redesign renders at 8x (1,056) while the rest is still 4x (528).</summary>
        [System.Serializable] private class RenderedInfo { public string name; public int w, h; public float pivotX, pivotY, ppu; }
        [System.Serializable] private class RenderedManifest { public float pixelsPerUnit; public RenderedInfo[] sprites; }

        private static Dictionary<string, RenderedInfo> _rendered;
        private static float _renderedPpu;

        /// <summary>A sprite rendered by the Blender rig at its true map scale, or null if there is no such render.</summary>
        public static Sprite Rendered(string name)
        {
            LoadManifest();
            string flowing = Sim.View.Views.WaterFlow.FrameName(name, WaterFrame); // the river and the canal flow: 12 frames (US-273, ADR 0184; US-278)
            if (flowing != null && _rendered.ContainsKey(flowing)) name = flowing;
            return Exactly(name);
        }

        private static void LoadManifest()
        {
            if (_rendered != null) return;
            _rendered = new Dictionary<string, RenderedInfo>();
            var json = Resources.Load<TextAsset>("Art/Blender/sprites");
            if (json == null) return;
            var m = JsonUtility.FromJson<RenderedManifest>(json.text);
            _renderedPpu = m.pixelsPerUnit;
            foreach (RenderedInfo i in m.sprites) _rendered[i.name] = i;
        }

        /// <summary>The render of exactly this name (a river frame is not mapped to the frame showing now), loaded once and kept.</summary>
        public static Sprite Exactly(string name)
        {
            LoadManifest();
            if (!_rendered.TryGetValue(name, out RenderedInfo info)) return null;
            return Get("blender:" + name, () =>
            {
                if (IsTile(name))
                {
                    Sprite tile = Resources.Load<Sprite>("Art/Blender/" + name); // imported with a coarse mesh (BlenderSpriteImport)
                    if (tile != null) return tile;
                }
                var tex = Resources.Load<Texture2D>("Art/Blender/" + name);
                if (tex == null) return null;
                // The map's flat marks (mark_*, US-281) and the weather's textures (weather_*, US-282) are soft, mostly see-through pictures: a quad,
                // as Painter drew them, not a tight mesh (141 triangles an oval); the rime is tiled, which needs one.
                SpriteMeshType mesh = name.StartsWith("mark_", System.StringComparison.Ordinal) || name.StartsWith("weather_", System.StringComparison.Ordinal)
                    ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(info.pivotX, info.pivotY), info.ppu > 0f ? info.ppu : _renderedPpu, 0, mesh);
                sprite.name = name;
                return sprite;
            });
        }

        /// <summary>The ground, its edges and the hills are whole tiles: they are imported as sprites with a coarse mesh (US-273, ADR 0184).</summary>
        private static bool IsTile(string name) => name.StartsWith("ground_", System.StringComparison.Ordinal) || name.StartsWith("edge_", System.StringComparison.Ordinal) || name.StartsWith("hill_", System.StringComparison.Ordinal);

        /// <summary>The river's frames in one loop, and how many a second they play (spec 032 §3.6, ADR 0184); reduced motion holds frame 0.</summary>
        public const int WaterFrames = Sim.View.Views.WaterFlow.Frames, WaterFps = Sim.View.Views.WaterFlow.Fps;

        /// <summary>The frame the river's sprites show now (the map presenter advances it).</summary>
        public static int WaterFrame { get; set; }

        /// <summary>
        /// A ground kind's variant for an acre: three variants of the big kinds (grass, earth, soil, scrub) are rendered and one is picked by a fixed hash of
        /// the acre's place, so the same acre always shows the same one and a field of acres doesn't repeat like wallpaper. No sim or save state.
        /// </summary>
        public static Sprite GroundVariant(string baseName, int x, int y)
        {
            int v = Sim.View.Views.GroundVariants.Pick(x, y);
            return (v == 0 ? null : Rendered(baseName + "_" + v)) ?? Rendered(baseName);
        }

        /// <summary>Every rendered sprite's name, each river and canal frame its own (the Editor check that each state has its render; the art check's preload).</summary>
        public static IEnumerable<string> RenderedNames { get { LoadManifest(); return _rendered.Keys; } }

        // ---- ground ----

        public static Sprite Grass { get { return Rendered("ground_grass"); } }
        public static Sprite SoilTile { get { return Rendered("ground_soil"); } }
        public static Sprite Sand { get { return Rendered("ground_earth"); } }
        public static Sprite Water { get { return Rendered("ground_water"); } }

        /// <summary>Tufts and flowers over grass: three variants so the lawn isn't one colour.</summary>
        public static Sprite GrassDetail(int variant) { return Rendered("grass_detail_" + ((variant % 3) + 3) % 3); }

        // ---- crops, beds, trees ----

        /// <summary>The render's name for a stage: g1, g2, g3, ready (tools/blender/render.py STAGES); spoiling looks ready.</summary>
        private static string StageName(CropStage stage)
        {
            switch (stage)
            {
                case CropStage.Growing1: return "g1";
                case CropStage.Growing2: return "g2";
                case CropStage.Growing3: return "g3";
                default: return "ready";
            }
        }

        /// <summary>A field's crop across the whole acre.</summary>
        public static Sprite Crop(string cropId, CropStage stage, bool fodderCut = false)
        {
            return Rendered("crop_" + cropId + "_" + (fodderCut ? "cut" : StageName(stage)));
        }

        public static Sprite Bed(string gardenCropId, CropStage stage)
        {
            return gardenCropId == null || stage == CropStage.None ? Rendered("bed_empty") : Rendered("bed_" + gardenCropId + "_" + StageName(stage));
        }

        public static Sprite Tree(string treeId, TreeStage stage)
        {
            return Rendered("tree_" + treeId + "_" + (stage == TreeStage.Spoiling ? "ripe" : stage.ToString().ToLowerInvariant()));
        }

        /// <summary>An empty tree place on the player's land: a ring of stones.</summary>
        public static Sprite PlantingSpot { get { return Rendered("tree_pit"); } }

        public static Sprite Hut { get { return Rendered("hut"); } }
        public static Sprite Well { get { return Rendered("well"); } }
        public static Sprite Sign { get { return Rendered("sign_sale"); } }

        public static Sprite MarkerReady { get { return Rendered("marker_ready"); } }
        public static Sprite MarkerSpoiling { get { return Rendered("marker_spoil"); } }
        public static Sprite MarkerPest { get { return Rendered("marker_pest"); } }

        // ---- the map's marks (spec 032 §3.13, US-281): rendered once at 8x by tools/blender/marks.py and real_marks.py ----

        /// <summary>The soft contact oval under people, animals, vehicles and buildings: one unit wide, scaled by each caller.</summary>
        public static Sprite ContactShadow { get { return Rendered("mark_oval"); } }

        /// <summary>The first session's highlight (spec 009 §7): a small gold arrow on a cream rim, its pivot at the tip.</summary>
        public static Sprite GuideArrow { get { return Rendered("mark_arrow"); } }

        /// <summary>An acre lit for placing (spec 014 §3.13): a white glow from the acre's edge, tinted green by the map.</summary>
        public static Sprite TileFill { get { return Rendered("mark_lit"); } }

        /// <summary>An acre the kiln's smoke would reach, while placing a kiln (US-243): a grey veil and a red edge, never tinted.</summary>
        public static Sprite KilnSmoke { get { return Rendered("mark_smoke"); } }

        /// <summary>The overlay's smoke hatch (spec 024 §3.8): a smoky red veil on an acre, drawn over an overlay's tint.</summary>
        public static Sprite OverlayHatch { get { return Rendered("mark_hatch"); } }

        /// <summary>The selection ring: a thin feathered cream line on the acre's edge, pulsed and tinted by the map.</summary>
        public static Sprite SelectionRing { get { return Rendered("mark_ring"); } }

        /// <summary>The Overlays button's picture (US-153): two layers of the map's diamond.</summary>
        public static Sprite OverlaysIcon
        {
            get
            {
                return Get("overlaysIcon", () =>
                {
                    var p = new Painter(120, 96);
                    Color wood = Painter.Hex(0x6B4423), cream = Painter.Hex(0xFFF3CF);
                    p.OutlinedPolygon(new[] { new Vector2(60, 30), new Vector2(112, 52), new Vector2(60, 74), new Vector2(8, 52) }, new Color(0, 0, 0, 0), new Color(wood.r, wood.g, wood.b, 0.75f), 2.4f);
                    p.OutlinedPolygon(new[] { new Vector2(60, 46), new Vector2(112, 68), new Vector2(60, 90), new Vector2(8, 68) }, cream, wood, 2.8f);
                    return p.ToSprite(Ppu, new Vector2(0.5f, 0.5f));
                });
            }
        }
    }
}
