using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// The village redrawn (ADR 0061, US-206), as the owner approved it (docs/art/s12-village-preview-*.png): a main street from the
    /// village lane to the fields between the centre's second and third rows, a side lane across it, every building off-centre in
    /// its acre facing its street, front and back yards with haystacks, charpais, tethered cattle, a handpump and trees. What stands
    /// where is <see cref="VillagePictures"/>, which the screens read too (spec 032 §3.12). Offsets are render.py's world units
    /// (+x lower right, +y upper right on screen) from the acre's centre.
    /// </summary>
    public sealed partial class MapPresenter
    {
        private readonly List<SpriteRenderer> _villageProps = new List<SpriteRenderer>();

        /// <summary>A point on an acre in render.py's world units, in the map's space.</summary>
        private Vector3 OnTile(int tile, Vector2 p) { return TileCentre(tile) + new Vector3((p.x + p.y) * HalfWidth, (p.y - p.x) * _grid.HalfHeight, 0f); }

        private void BuildVillage(MapVm map)
        {
            foreach (TileVm t in map.Tiles)
            {
                if (t.Kind != TileKind.Village || t.Place == null) continue;
                IReadOnlyList<VillagePiece> pieces = VillagePictures.Pieces(t.PlaceId, t.Place);
                for (int i = 0; i < pieces.Count; i++)
                {
                    Vector3 pos = OnTile(t.Id, new Vector2(pieces[i].X, pieces[i].Y));
                    float offY = pos.y - TileCentre(t.Id).y;
                    SpriteRenderer r = NewRenderer(pieces[i].Sprite, SpriteBank.Rendered(pieces[i].Sprite), pos, Order(t.Id, _width, 45, offY));
                    r.transform.localScale = Vector3.one * FigureSizes.For(pieces[i].Sprite);
                    if (pieces[i].Sprite.Contains("tree")) _swayers.Add(r.transform);
                    if (i == 0) _places[t.Id] = r; else _villageProps.Add(r);
                }
            }
            foreach (StreetPiece street in VillagePictures.Streets(map))
            {
                int tile = TileAt(street.X, street.Y);
                _villageProps.Add(NewRenderer(street.Sprite, SpriteBank.Rendered(street.Sprite), OnTile(tile, new Vector2(street.OffsetX, street.OffsetY)), GroundBase + Order(tile, _width, 3)));
            }
        }

        /// <summary>A village acre's ground: worn grass in two variants, the banyan's earth square.</summary>
        private static Sprite VillageGround(TileVm t)
        {
            return SpriteBank.Rendered(t.Place == "banyan" ? "ground_square" : "ground_village_" + ((t.X + t.Y) % 2)) ?? SpriteBank.Sand;
        }
    }
}
