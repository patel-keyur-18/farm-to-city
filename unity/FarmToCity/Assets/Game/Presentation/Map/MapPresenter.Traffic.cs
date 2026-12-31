using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// The moving traffic (US-367, ADR 0382, Preview 99): what <see cref="TrafficModel"/> drives, drawn. Two pictures a vehicle, front and back, mirrored for the other two ways.
    /// Whoever is before the mall, the export house or the IT firm is drawn over that building's picture, whose drive and gates are part of it; its front wall is drawn again over whoever
    /// is inside. With reduced motion everything stands still.
    /// </summary>
    public sealed partial class MapPresenter
    {
        /// <summary>Shadows lie on the ground, under everything that stands on it: one group, drawn together.</summary>
        private const int ShadowsOrder = GroundBase + 8000;

        private static readonly (float Length, float Width) Truck = (0.29f, 0.118f), Van = (0.21f, 0.096f);

        private readonly TrafficModel _traffic = new TrafficModel((uint)System.Environment.TickCount | 1u);
        private readonly List<(SpriteRenderer Car, SpriteRenderer Shadow)> _vehicles = new List<(SpriteRenderer, SpriteRenderer)>();
        private readonly Dictionary<string, (Sprite Front, Sprite Back)> _facings = new Dictionary<string, (Sprite, Sprite)>();
        private readonly List<Vector2Int> _yardOrders = new List<Vector2Int>();
        private readonly Dictionary<long, (Sprite Of, GameObject Root, List<SpriteRenderer> Pieces)> _fronts = new Dictionary<long, (Sprite, GameObject, List<SpriteRenderer>)>();
        private List<YardVm> _yardsShown = new List<YardVm>();
        private Camera _eye;
        private Rect _seen;
        private bool _look;
        private float _stillFlow = -1f;

        /// <summary>What the moving traffic is now (the developer's checks read it).</summary>
        public TrafficModel Traffic { get { return _traffic; } }

        private (SpriteRenderer, SpriteRenderer) NewVehicle(string name)
        {
            SpriteRenderer shadow = NewRenderer(name + "Shadow", SpriteBank.ContactShadow, Vector3.zero, ShadowsOrder), car = NewRenderer(name, null, Vector3.zero, 0);
            car.transform.localScale = new Vector3(RoadScale, RoadScale, 1f);
            return (car, shadow);
        }

        private void PlaceVehicle(SpriteRenderer car, SpriteRenderer shadow, string picture, float u, float v, float du, float dv, float length, float width, int order, int shadowOrder)
        {
            if (!_facings.TryGetValue(picture, out (Sprite Front, Sprite Back) f) || f.Front == null) _facings[picture] = f = (SpriteBank.Rendered(picture + "_front"), SpriteBank.Rendered(picture + "_back"));
            bool alongU = Mathf.Abs(du) >= Mathf.Abs(dv);
            Vector3 at = OnRoad(u, v);
            car.sprite = (alongU ? du >= 0f : dv > 0f) ? f.Front : f.Back;
            car.flipX = alongU ? du > 0f : dv < 0f;
            car.color = _tint;
            car.transform.position = at;
            car.sortingOrder = order;
            // The oval is an acre wide on the ground: laid along the way the vehicle points, a little larger than it.
            float x = (du - dv) * HalfWidth, y = -(du + dv) * _grid.HalfHeight;
            shadow.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, Mathf.Atan2(y, x) * Mathf.Rad2Deg));
            shadow.transform.localScale = new Vector3(length * 1.25f * Mathf.Sqrt(x * x + y * y), width * 1.35f, 1f);
            shadow.sortingOrder = shadowOrder;
        }

        private void RefreshTraffic(MapVm map)
        {
            _traffic.Read(map);
            _yardsShown = map.Traffic.Yards;
            _look = true;
            float flow = map.Traffic.Flow + 10f * System.Linq.Enumerable.Sum(map.Traffic.Word);
            if (_tweens != null && _tweens.ReducedMotion && _stillFlow >= 0f && Mathf.Abs(flow - _stillFlow) > 0.05f) _traffic.Reset(); // a still picture shows the hour it is
            _stillFlow = flow;
            RefreshFronts();
        }

        private void AnimateTraffic(bool still)
        {
            if (_eye == null) _eye = Camera.main;
            if (_eye == null) return;
            float h = _eye.orthographicSize, w = h * _eye.aspect;
            Vector3 c = _eye.transform.position;
            var seen = new Rect(c.x - w, c.y - h, 2f * w, 2f * h);
            if (_look || (seen.min - _seen.min).sqrMagnitude + (seen.max - _seen.max).sqrMagnitude > 0.0004f)
            {
                _look = false;
                _seen = seen;
                _traffic.Look(seen.xMin, seen.yMin, seen.xMax, seen.yMax);
            }
            if (!still) _traffic.Step(Mathf.Min(0.1f, Time.unscaledDeltaTime));
            IReadOnlyList<TrafficCar> cars = _traffic.Cars;
            while (_vehicles.Count < cars.Count) _vehicles.Add(NewVehicle("vehicle"));
            for (int i = 0; i < _vehicles.Count; i++)
            {
                (SpriteRenderer car, SpriteRenderer shadow) = _vehicles[i];
                bool shown = i < cars.Count;
                if (car.enabled != shown) car.enabled = shadow.enabled = shown;
                if (!shown) continue;
                TrafficCar t = cars[i];
                Vector2Int order = OrderOf(t);
                PlaceVehicle(car, shadow, t.Picture, t.U, t.V, t.NoseU, t.NoseV, t.Length, t.Width, order.x, order.y);
            }
        }

        // ---- before a business ----

        /// <summary>In the building's place in the order, over its picture: the shadows and vehicles inside its wall, the wall, whoever is in a gate, the gates' near pillars, the road before it.</summary>
        private const int InsideFrom = 1, WallAt = 10, GateFrom = 11, PillarAt = 13, RoadFrom = 14, RoadTo = 40;

        private int YardOrder(YardVm y) { return (Mathf.CeilToInt(y.Centre) + y.Row) * 100 + 45; }

        /// <summary>A vehicle's place in the order, and its shadow's.</summary>
        private Vector2Int OrderOf(TrafficCar t)
        {
            int own = RoadOrder(t.U, t.V);
            foreach (YardVm y in _yardsShown)
            {
                if (Mathf.Abs(t.U - y.Centre) > 1.15f || t.V < y.Row - 0.2f || t.V > y.Row + 1.4f) continue;
                int from = YardOrder(y);
                float wall = y.Row + Forecourt.Wall;
                if (t.V < wall - 0.03f) return new Vector2Int(from + InsideFrom + 1 + Mathf.Clamp(Mathf.RoundToInt((t.U + t.V - y.Centre - y.Row + 0.75f) * 5f), 0, 7), from + InsideFrom);
                if (t.V < wall + 0.09f) return new Vector2Int(from + GateFrom + 1, from + GateFrom);
                // On the road before it: over the building, and still in line with each other.
                if (own < from + RoadTo) own = from + RoadFrom + 1 + Mathf.Clamp((own - from + 80) * (RoadTo - RoadFrom - 1) / (80 + RoadTo), 0, RoadTo - RoadFrom - 1);
                return new Vector2Int(own, from + RoadFrom);
            }
            return new Vector2Int(own, ShadowsOrder);
        }

        /// <summary>The front wall and the gates' near pillars, cut from the building's own picture and drawn again over whoever is behind them.</summary>
        private void RefreshFronts()
        {
            foreach (YardVm y in _yardsShown)
            {
                if (!_businesses.TryGetValue(y.Business, out SpriteRenderer building) || building == null) continue;
                bool has = _fronts.TryGetValue(y.Business, out var f) && f.Root != null;
                if (!has || f.Of != building.sprite)
                {
                    if (has) Destroy(f.Root);
                    f = (building.sprite, new GameObject("front" + y.Business), new List<SpriteRenderer>());
                    f.Root.transform.SetParent(building.transform, false);
                    float wall = y.Row + Forecourt.Wall, near = 0.058f * Forecourt.Scale, tall = 0.612f * Forecourt.Scale;
                    Vector3 a = OnRoad(y.Centre - Forecourt.Gate + near + 0.02f, wall + 0.012f), b = OnRoad(y.Centre + Forecourt.Gate - near - 0.02f, wall + 0.012f), up = new Vector3(0f, 0.034f * tall + 0.005f, 0f);
                    f.Pieces.Add(Cut(building, f.Root.transform, YardOrder(y) + WallAt, a, b, b + up, a + up));
                    foreach ((float u, int order) in new[] { (y.Centre + Forecourt.Gate - near, WallAt), (y.Centre + Forecourt.Gate + near, PillarAt), (y.Centre - Forecourt.Gate + near, PillarAt) })
                    {
                        Vector3 p = OnRoad(u, wall), side = new Vector3(0.035f, 0f, 0f), low = new Vector3(0f, -0.02f, 0f), high = new Vector3(0f, 0.108f * tall, 0f);
                        f.Pieces.Add(Cut(building, f.Root.transform, YardOrder(y) + order, p - side + low, p + side + low, p + side + high, p - side + high));
                    }
                    _fronts[y.Business] = f;
                }
                foreach (SpriteRenderer r in f.Pieces) r.color = _tint;
            }
        }

        private static readonly ushort[] TwoTriangles = { 0, 2, 1, 0, 3, 2 };

        /// <summary>A four-cornered piece of a building's picture, in its own place.</summary>
        private SpriteRenderer Cut(SpriteRenderer building, Transform parent, int order, params Vector3[] corners)
        {
            Sprite whole = building.sprite;
            var at = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = whole.pivot + (Vector2)(corners[i] - building.transform.position) * whole.pixelsPerUnit;
                at[i] = new Vector2(Mathf.Clamp(p.x, 0f, whole.rect.width), Mathf.Clamp(p.y, 0f, whole.rect.height));
            }
            Sprite piece = Sprite.Create(whole.texture, whole.rect, new Vector2(whole.pivot.x / whole.rect.width, whole.pivot.y / whole.rect.height), whole.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            piece.name = whole.name + "_front";
            piece.OverrideGeometry(at, TwoTriangles);
            return NewRenderer("frontPiece", piece, building.transform.position, order, parent);
        }
    }
}
