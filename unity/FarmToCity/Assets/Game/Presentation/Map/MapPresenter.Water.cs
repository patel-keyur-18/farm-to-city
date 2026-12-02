using Game.Presentation.Art;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// The river and the canal flow (US-273, ADR 0184; US-278): their sprites are a loop of <see cref="SpriteBank.WaterFrames"/> frames rendered so each leads
    /// into the next and neighbouring pieces meet; all show the same frame, so each kind shares a texture and batches. Reduced motion holds frame 0. Which
    /// pictures move is <see cref="Sim.View.Views.WaterFlow.FrameName"/>'s rule.
    /// </summary>
    public sealed partial class MapPresenter
    {
        private int _waterShown = -1;

        private void AnimateWater()
        {
            int frame = Sim.View.Views.WaterFlow.Frame(Time.unscaledTime, _tweens != null && _tweens.ReducedMotion);
            if (frame == _waterShown) return;
            _waterShown = frame;
            SpriteBank.WaterFrame = frame;
            foreach (SpriteRenderer r in _ground) SetWater(r, frame);
            foreach (EdgeSpot e in _edge) SetWater(e.Ground, frame);
            foreach (SpriteRenderer r in _bunds) SetWater(r, frame); // the canal lies along the bunds' edges
        }

        private static void SetWater(SpriteRenderer r, int frame)
        {
            Sprite s = r != null ? r.sprite : null;
            if (s == null) return;
            string name = Sim.View.Views.WaterFlow.FrameName(s.name, frame);
            if (name == null || name == s.name) return;
            Sprite next = SpriteBank.Rendered(name);
            if (next != null) r.sprite = next;
        }
    }
}
