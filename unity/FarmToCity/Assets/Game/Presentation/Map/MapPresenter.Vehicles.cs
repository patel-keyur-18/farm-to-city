using System.Collections.Generic;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation.Map
{
    /// <summary>
    /// The trader's truck and the supermarket's van (spec 011 §7): the truck drives in along the district road and up the farm lane at 6:00, keeps left through the traffic
    /// (US-367), waits on the verge at its stop and drives off when it leaves; the van waits behind it while today's orders are open. The motion is presentation only.
    /// </summary>
    public sealed partial class MapPresenter
    {
        private const float TruckSpeed = 1.2f; // acres a second

        /// <summary>Vehicles are drawn at the road's size, so two pass each other (US-367).</summary>
        private const float RoadScale = FigureSizes.Road;

        private SpriteRenderer _truck, _truckShadow, _van, _vanShadow;
        private TruckWay _truckWay;
        private float _truckAt;
        private bool _truckHere, _truckLeaving, _vanHere;
        private int _truckAvenues;

        /// <summary>Where the van stands (the supermarket's collection point at the truck stop).</summary>
        public Vector2 VanWorld { get { return _truckWay == null ? Vector2.zero : (Vector2)OnRoad(_truckWay.Van.U, _truckWay.Van.V); } }

        /// <summary>A place given in acres: along the map's columns and its rows.</summary>
        private Vector3 OnRoad(float u, float v) { return new Vector3((u - v) * HalfWidth, -(u + v) * _grid.HalfHeight, 0f); }

        private static int RoadOrder(float u, float v) { return Mathf.RoundToInt((u + v) * 100f) + 60; }

        private void RefreshVehicles(MapVm map, bool animate)
        {
            RefreshTrafficPolice(map);
            RefreshTraffic(map);
            if (map.TruckRoute.Count < 2) return;
            if (_truck == null)
            {
                (_truck, _truckShadow) = NewVehicle("truck");
                (_van, _vanShadow) = NewVehicle("van");
                animate = false;
            }
            int avenues = 0;
            foreach (int tile in map.TruckRoute) if (map.Tiles[tile].Avenue) avenues++;
            if (_truckWay == null || avenues != _truckAvenues)
            {
                _truckAvenues = avenues;
                var road = new List<(int, int, bool)>();
                foreach (int tile in map.TruckRoute) road.Add((TX(tile), TY(tile), map.Tiles[tile].Avenue));
                _truckWay = new TruckWay(road);
                animate = false;
            }
            if (map.Traffic.Quiet && map.TruckHere != _truckHere) animate = false; // at night it is simply gone: nobody drives (ADR 0386)
            (float u, float v) = _truckWay.Van;
            PlaceVehicle(_van, _vanShadow, "van", u, v, _truckWay.VanHeading.U, _truckWay.VanHeading.V, Van.Length, Van.Width, RoadOrder(u, v), ShadowsOrder);
            if (map.TruckHere != _truckHere || !animate)
            {
                _truckHere = map.TruckHere;
                _truckLeaving = !_truckHere;
                _truckAt = animate ? 0f : _truckWay.Length(_truckLeaving);
            }
            _vanHere = map.VanHere;
            _van.gameObject.SetActive(_vanHere);
            _vanShadow.gameObject.SetActive(_vanHere);
            _van.color = _truck.color = _tint;
            PlaceTruck();
        }

        private readonly List<(SpriteRenderer Man, int Road)> _constables = new List<(SpriteRenderer, int)>();
        private static readonly Vector2 ByTheCrossing = new Vector2(0.36f, 0.36f); // on the grass at the corner, never on the road
        private static readonly string[] Signals = { "traffic_constable_signal0", "traffic_constable", "traffic_constable_signal1", "traffic_constable" };

        /// <summary>Traffic police (ADR 0381): a constable on a small stand at the corner of a crossing. A tap opens the road they were posted on.</summary>
        private void RefreshTrafficPolice(MapVm map)
        {
            while (_constables.Count < map.TrafficPolice.Count) { _constables.Add((NewRenderer("constable", SpriteBank.Rendered(Signals[0]), Vector3.zero, 0), -1)); _constables[_constables.Count - 1].Man.transform.localScale = Vector3.one * FigureSizes.Living; }
            for (int i = 0; i < _constables.Count; i++)
            {
                SpriteRenderer man = _constables[i].Man;
                bool shown = i < map.TrafficPolice.Count;
                man.gameObject.SetActive(shown);
                if (!shown) continue;
                (int tile, int road) = map.TrafficPolice[i];
                man.transform.position = OnAcre(tile, ByTheCrossing);
                man.sortingOrder = AcreOrder(tile, ByTheCrossing) + 10;
                man.color = _tint;
                _constables[i] = (man, road);
            }
        }

        /// <summary>Stop, wait, go this way, wait: a few seconds each, and the vehicles do as they are told (US-367); with reduced motion they hold the first.</summary>
        private void AnimateTrafficPolice()
        {
            bool still = _tweens != null && _tweens.ReducedMotion;
            string signal = Signals[still ? 0 : PoliceBeat.At(_traffic.Time)];
            foreach ((SpriteRenderer man, int _) in _constables) if (man.gameObject.activeSelf) man.sprite = SpriteBank.Rendered(signal);
        }

        private void AnimateVehicles()
        {
            bool still = _tweens != null && _tweens.ReducedMotion;
            AnimateTraffic(still);
            AnimateTrafficPolice();
            if (_truck == null || _truckAt >= _truckWay.Length(_truckLeaving)) { _traffic.GuestGone(); return; }
            _truckWay.At(_truckLeaving, _truckAt, out float u, out float v, out float du, out float dv);
            if (_traffic.Guest(u, v, du, dv) || (_truckWaited += Time.unscaledDeltaTime) > 3f || still)
            {
                _truckWaited = Mathf.Max(0f, _truckWaited - 2f * Time.unscaledDeltaTime);
                _truckAt = still ? _truckWay.Length(_truckLeaving) : Mathf.Min(_truckWay.Length(_truckLeaving), _truckAt + TruckSpeed * Time.unscaledDeltaTime);
            }
            PlaceTruck();
        }

        private float _truckWaited;

        /// <summary>The truck at its place on its way, pointing where it drives; gone once it has driven home.</summary>
        private void PlaceTruck()
        {
            bool shown = !(_truckLeaving && _truckAt >= _truckWay.Length(true));
            _truck.gameObject.SetActive(shown);
            _truckShadow.gameObject.SetActive(shown);
            if (!shown) return;
            _truckWay.At(_truckLeaving, _truckAt, out float u, out float v, out float du, out float dv);
            PlaceVehicle(_truck, _truckShadow, "truck", u, v, du, dv, Truck.Length, Truck.Width, RoadOrder(u, v), ShadowsOrder);
        }

        private Hit PickVehicle(Vector2 w)
        {
            foreach ((SpriteRenderer man, int road) in _constables)
                if (man.gameObject.activeSelf && Mathf.Abs(w.x - man.transform.position.x) < 0.07f && w.y > man.transform.position.y - 0.05f && w.y < man.transform.position.y + 0.15f) return new Hit(HitKind.Tile, road);
            if (_truck != null && _truck.gameObject.activeSelf && Vector2.Distance(w, (Vector2)_truck.transform.position + new Vector2(0, 0.1f)) < 0.2f)
                return new Hit(HitKind.Truck, 0);
            if (_van != null && _van.gameObject.activeSelf && Vector2.Distance(w, (Vector2)_van.transform.position + new Vector2(0, 0.08f)) < 0.16f)
                return new Hit(HitKind.Van, 0);
            // The ploughman's head stands over the acre behind his field: a tap anywhere on him is his field's (spec 032 §3.9).
            if (_ploughman != null && _ploughman.gameObject.activeSelf)
            {
                Vector2 on = w - (Vector2)_ploughman.transform.position;
                if (Mathf.Abs(on.x) < 0.03f && on.y > 0f && on.y < 0.12f) return new Hit(HitKind.Tile, _ploughmanTile);
            }
            return Hit.None;
        }
    }
}
