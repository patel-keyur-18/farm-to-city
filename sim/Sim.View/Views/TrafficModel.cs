using System;
using System.Collections.Generic;

namespace Sim.View.Views
{
    /// <summary>A vehicle on the map (US-367): where it is in acres, which way it points, and which picture it has.</summary>
    public sealed class TrafficCar
    {
        /// <summary>Its picture's name without the facing: "traffic_auto", "bus".</summary>
        public string Picture { get; internal set; }
        public float U { get; internal set; }
        public float V { get; internal set; }

        /// <summary>The way its nose points (it may be backing).</summary>
        public float NoseU { get { return Backing ? -Du : Du; } }
        public float NoseV { get { return Backing ? -Dv : Dv; } }
        public float Length { get; internal set; }
        public float Width { get; internal set; }

        /// <summary>The business it visits (index in <see cref="TrafficVm.Yards"/>), or −1; it is drawn over that business's picture while it is before it.</summary>
        public int Yard { get { return At == null ? -1 : At.Index; } }
        public bool Parked { get { return Stage == Visit.Stay; } }
        public float Speed { get; internal set; }

        /// <summary>Seconds it has stood still.</summary>
        public float Still { get; internal set; }

        /// <summary>A number of its own that stays, for whoever draws it.</summary>
        public int Id { get; internal set; }

        internal enum Visit { None, In, BackIn, Stay, BackOut, Out }

        internal float Du = 1f, Dv, Off, Want = 1f, S, Wait, Held;
        internal bool Backing, Gone, Back;
        internal int Kind, Bus = -1, Bay;
        internal Visit Stage;
        internal TrafficModel.Yard At;

        /// <summary>The pieces of its way, each with the acre it lies in: the one it is on first.</summary>
        internal readonly List<(Leg Leg, float U, float V)> Way = new List<(Leg, float, float)>(6);
    }

    /// <summary>
    /// The moving traffic (US-367, ADR 0382, Preview 99): vehicles that keep left, follow each other, take turns at crossings, drive into the mall, the export house and the IT
    /// firm, park and leave. Only the acres the camera sees (and a little round them) have any. A picture only: it reads <see cref="MapVm"/>, never the sim, and nothing reads it but the map.
    /// </summary>
    public sealed class TrafficModel
    {
        // ---- the vehicles ----

        private sealed class KindDef
        {
            public string Picture;
            public float Length, Width, Often;
            public KindDef(string picture, float length, float width, float often) { Picture = picture; Length = length; Width = width; Often = often; }
        }

        private const int White = 0, Red = 1, Blue = 2, Grey = 3, Auto = 4, Bike = 5, Truck = 6, Lorry = 7, Tempo = 8, BusKind = 9;

        /// <summary>Length and width on the road in acres, and how often each comes.</summary>
        private static readonly KindDef[] Kinds =
        {
            new KindDef("traffic_car_white", 0.165f, 0.074f, 16), new KindDef("traffic_car_red", 0.165f, 0.074f, 9), new KindDef("traffic_car_blue", 0.18f, 0.074f, 9), new KindDef("traffic_car_grey", 0.18f, 0.074f, 9),
            new KindDef("traffic_auto", 0.14f, 0.07f, 20), new KindDef("traffic_bike", 0.10f, 0.026f, 24), new KindDef("truck", 0.29f, 0.118f, 5), new KindDef("traffic_lorry", 0.29f, 0.118f, 5),
            new KindDef("traffic_tempo", 0.19f, 0.068f, 6), new KindDef("bus", 0.325f, 0.12f, 0),
        };

        /// <summary>The pictures it draws, each with "_front" and "_back".</summary>
        public static IEnumerable<string> Pictures { get { foreach (KindDef k in Kinds) yield return k.Picture; } }

        // ---- how full and how fast: clear, busy, jammed, and full but moved along by traffic police ----

        private const int Clear = 0, Busy = 1, Jam = 2, Helped = 3;
        private static readonly float[] AnAcre = { 0.6f, 2.4f, 8.6f, 3.8f }, TopSpeed = { 0.52f, 0.36f, 0.24f, 0.36f };

        /// <summary>The highway is a busy road that never jams.</summary>
        private const float HighwayAnAcre = 1.7f, HighwaySpeed = 0.5f;

        /// <summary>At most so many at once, and from far out: there they are a few pixels long, and drawing each costs the same (US-367 measured a third more draw calls with 225).</summary>
        public const int Most = 200, MostFarOut = 110;

        /// <summary>Far out: more than so many acres across.</summary>
        private const float FarOut = 6f;

        // ---- the roads ----

        private sealed class Acre
        {
            public bool Road, Avenue, Active, Crossing, Police, Highway;
            public int Arms, Named = -1, Mode;
            public float Density, Speed;
            public readonly float[] Next = new float[4];
            public readonly List<TrafficCar> Cars = new List<TrafficCar>(), Middle = new List<TrafficCar>();
            public Leg Last;
            public float LastAt = -10f;

            /// <summary>Who has waited longest with room to go, its way over the crossing and when it last asked: the others let it go first.</summary>
            public TrafficCar First;
            public Leg FirstWay;
            public float FirstAt;
            public bool FirstRoom;
        }

        internal sealed class Yard
        {
            public int Index;
            public string Type;
            public long Business;
            public float C, Row, In, Out, LaneV, WallV, Next, Held;
            public bool Open, Dock, Seen;
            public float[] Bays;
            public float BayV;
            public TrafficCar[] Who;
            public TrafficCar Lock, Was;
        }

        /// <summary>The road goes on this far past the map's edge.</summary>
        private const int Past = 2;

        private Acre[] _acres = new Acre[0];
        private int _w, _h;
        private readonly List<int> _active = new List<int>();
        private readonly List<TrafficCar> _cars = new List<TrafficCar>(), _near = new List<TrafficCar>();
        private readonly List<Yard> _yards = new List<Yard>();
        private readonly List<float> _busWait = new List<float>();
        private readonly List<int> _busRoads = new List<int>();
        private TrafficVm _vm;
        private float _flow, _room = 1f, _time;
        private int _most = Most;

        /// <summary>By named road (the first: the highway and the streets without a name), how many it should have in view and how many it has.</summary>
        private float[] _should = new float[1];
        private int[] _has = new int[1];
        private uint _seed;
        private int _nextId, _last = -1;

        public TrafficModel(uint seed = 20261231) { _seed = seed == 0 ? 1 : seed; }

        public IReadOnlyList<TrafficCar> Cars { get { return _cars; } }

        /// <summary>The seconds it has run: the constables signal by it.</summary>
        public float Time { get { return _time; } }

        private float Random(float from, float to)
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return from + (to - from) * (_seed & 0xFFFFFF) / 16777216f;
        }

        private Acre At(int x, int y) { return x < -Past || y < -Past || x >= _w + Past || y >= _h + Past || _acres.Length == 0 ? null : _acres[(y + Past) * (_w + 2 * Past) + x + Past]; }

        private Acre AtPlace(float u, float v) { return At((int)Math.Floor(u + 0.5f), (int)Math.Floor(v + 0.5f)); }

        private static int Opposite(int arm) { return arm ^ 1; }

        private Acre Beside(int x, int y, int arm) { return At(x + (int)Leg.Du[arm], y + (int)Leg.Dv[arm]); }

        // ---- what the map says ----

        /// <summary>The map as it is now: the roads, their words, the hour, who is open. Cheap; called at every refresh of the map.</summary>
        public void Read(MapVm map)
        {
            _vm = map.Traffic;
            _flow = _vm.Flow;
            if (_should.Length != _vm.Word.Length + 1) { _should = new float[_vm.Word.Length + 1]; _has = new int[_vm.Word.Length + 1]; }
            if (_acres.Length == 0 || _w != map.Width || _h != map.Height)
            {
                _w = map.Width; _h = map.Height;
                _acres = new Acre[(_w + 2 * Past) * (_h + 2 * Past)];
                for (int i = 0; i < _acres.Length; i++) _acres[i] = new Acre();
                _active.Clear(); _cars.Clear();
            }
            foreach (TileVm t in map.Tiles)
            {
                Acre a = At(t.X, t.Y);
                a.Road = t.RoadLinks != 0 && !(t.Locked && t.Kind != TileKind.Road);
                if (!a.Road) continue;
                a.Avenue = t.Avenue;
                a.Highway = t.Kind == TileKind.Highway;
                a.Arms = t.RoadLinks;
                a.Named = t.Id < _vm.RoadOfTile.Length ? _vm.RoadOfTile[t.Id] : -1;
                a.Mode = a.Named < 0 ? Clear : _vm.Police[a.Named] ? Helped : _vm.Word[a.Named];
                float by = Math.Min(1.5f, _flow); // over 1: a festival's evening (ADR 0386)
                if (a.Mode != Clear && by < 0.7f) a.Mode = by < 0.3f ? Clear : Busy; // a full road is empty enough at night
                a.Density = (a.Highway ? HighwayAnAcre : AnAcre[a.Mode]) * (a.Avenue ? 1.8f : 1f) * (a.Mode == Jam || a.Mode == Helped ? 1f : by);
                a.Speed = a.Highway ? HighwaySpeed : TopSpeed[a.Mode];
                a.Police = false;
            }
            foreach ((int tile, int _) in map.TrafficPolice) At(map.Tiles[tile].X, map.Tiles[tile].Y).Police = true;
            // On past the map's edges, and only arms that lead somewhere.
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    Acre a = At(x, y);
                    if (!a.Road) continue;
                    for (int arm = 0; arm < 4; arm++)
                    {
                        if ((a.Arms & 1 << arm) == 0) continue;
                        int nx = x + (int)Leg.Du[arm], ny = y + (int)Leg.Dv[arm];
                        if (nx >= 0 && ny >= 0 && nx < _w && ny < _h) { if (!At(nx, ny).Road) a.Arms &= ~(1 << arm); continue; }
                        for (int k = 1; k <= Past; k++)
                        {
                            Acre o = At(x + k * (int)Leg.Du[arm], y + k * (int)Leg.Dv[arm]);
                            o.Road = true; o.Avenue = a.Avenue; o.Highway = a.Highway; o.Named = a.Named; o.Mode = a.Mode; o.Density = a.Density; o.Speed = a.Speed;
                            o.Arms = 1 << arm | 1 << Opposite(arm);
                        }
                    }
                }
            foreach (Acre a in _acres) a.Crossing = a.Road && Count(a.Arms) > 2;
            ReadYards();
            if (_busWait.Count != _vm.Buses.Count) foreach (TrafficCar c in _cars) if (c.Bus >= _vm.Buses.Count) { c.Bus = -1; }
            while (_busWait.Count < _vm.Buses.Count) _busWait.Add(0f);
            if (_busWait.Count > _vm.Buses.Count) _busWait.RemoveRange(_vm.Buses.Count, _busWait.Count - _vm.Buses.Count);
            _busRoads.Clear();
            _busRoads.AddRange(_vm.Buses);
        }

        private static int Count(int arms) { return (arms & 1) + (arms >> 1 & 1) + (arms >> 2 & 1) + (arms >> 3 & 1); }

        private void ReadYards()
        {
            foreach (Yard y in _yards) y.Seen = false;
            for (int i = 0; i < _vm.Yards.Count; i++)
            {
                YardVm v = _vm.Yards[i];
                Yard y = _yards.Find(q => q.Business == v.Business);
                if (y == null)
                {
                    bool dock = v.TypeId == "export_house";
                    _yards.Add(y = new Yard { Business = v.Business, Type = v.TypeId, Dock = dock, C = v.Centre, Row = v.Row, In = v.Centre - Forecourt.Gate, Out = v.Centre + Forecourt.Gate, LaneV = v.Row + (dock ? Forecourt.DockLane : Forecourt.Lane), WallV = v.Row + Forecourt.Wall, BayV = v.Row + (dock ? 0.095f : 0.175f) });
                    y.Bays = new float[0];
                    y.Who = new TrafficCar[0];
                }
                y.Index = i;
                y.Seen = true;
                y.Open = v.Open && _flow > 0f; // at night who is inside drives home
                if (y.Bays.Length != v.Bays)
                {
                    y.Bays = new float[v.Bays];
                    for (int b = 0; b < v.Bays; b++) y.Bays[b] = v.Centre + (y.Dock ? -0.415f + 0.15f * b : -0.437f + 0.076f * b) * Forecourt.Scale;
                    Array.Resize(ref y.Who, v.Bays);
                }
            }
            for (int i = _yards.Count - 1; i >= 0; i--)
                if (!_yards[i].Seen)
                {
                    foreach (TrafficCar c in _cars) if (c.At == _yards[i]) Leave(c);
                    _yards.RemoveAt(i);
                }
            _cars.RemoveAll(c => c.Gone);
        }

        // ---- what the camera sees ----

        /// <summary>
        /// The camera's view as a box in the map's own world units (an acre is 1 wide and half as high). Acres that come into it, a little before they show, get their vehicles at once;
        /// what drives out of it is gone.
        /// </summary>
        public void Look(float left, float bottom, float right, float top)
        {
            if (_acres.Length == 0) return;
            float total = 0f;
            for (int y = -Past; y < _h + Past; y++)
                for (int x = -Past; x < _w + Past; x++)
                    if (At(x, y).Road && Sees(x, y, left, bottom, right, top)) total += At(x, y).Density;
            _most = right - left > FarOut ? MostFarOut : Most;
            _room = _flow <= 0f ? 0f : total > _most ? _most / total : 1f;
            _fresh.Clear();
            _active.Clear();
            for (int y = -Past; y < _h + Past; y++)
                for (int x = -Past; x < _w + Past; x++)
                {
                    Acre a = At(x, y);
                    bool sees = a.Road && Sees(x, y, left, bottom, right, top);
                    if (sees && !a.Active) _fresh.Add((x, y));
                    a.Active = sees;
                    if (sees) _active.Add((y + Past) * (_w + 2 * Past) + x + Past); else { a.Middle.Clear(); a.Last = null; a.First = null; }
                }
            foreach (TrafficCar c in _cars) { Acre a = AtPlace(c.U, c.V); if (c.At == null && (a == null || !a.Active)) Leave(c); else if (c.At != null && !Watched(c.At)) Leave(c); }
            Sweep();
            foreach ((int x, int y) in _fresh) Fill(x, y);
            foreach (Yard y in _yards) if (_fresh.Contains(((int)Math.Floor(y.C), (int)y.Row + 1)) || _fresh.Contains(((int)Math.Ceiling(y.C), (int)y.Row + 1))) Park(y);
        }

        private readonly List<(int X, int Y)> _fresh = new List<(int, int)>();

        private static bool Sees(int x, int y, float left, float bottom, float right, float top)
        {
            float wx = (x - y) * 0.5f, wy = -(x + y) * 0.25f;
            return wx > left - 0.65f && wx < right + 0.65f && wy > bottom - 0.42f && wy < top + 0.35f;
        }

        private bool Watched(Yard y)
        {
            Acre a = At((int)Math.Floor(y.C), (int)y.Row + 1), b = At((int)Math.Ceiling(y.C), (int)y.Row + 1);
            return a != null && b != null && (a.Active || b.Active);
        }

        private void Sweep()
        {
            for (int i = _cars.Count - 1; i >= 0; i--) if (_cars[i].Gone) _cars.RemoveAt(i);
            foreach (Acre a in _acres) a.Cars.Clear();
            foreach (TrafficCar c in _cars) AtPlace(c.U, c.V)?.Cars.Add(c);
            if (_guestHere) AtPlace(_guest.U, _guest.V)?.Cars.Add(_guest);
        }

        private void Leave(TrafficCar c)
        {
            if (c.Gone) return;
            c.Gone = true;
            foreach ((Leg _, float u, float v) in c.Way) AtPlace(u, v)?.Middle.Remove(c);
            if (c.At != null)
            {
                for (int i = 0; i < c.At.Who.Length; i++) if (c.At.Who[i] == c) c.At.Who[i] = null;
                if (c.At.Lock == c) c.At.Lock = null;
            }
            if (c.Bus >= 0 && c.Bus < _busWait.Count) _busWait[c.Bus] = Random(4f, 10f);
        }

        private readonly TrafficCar _guest = new TrafficCar { Length = Kinds[Truck].Length, Width = Kinds[Truck].Width, Id = -1 };
        private bool _guestHere;

        /// <summary>The trader's truck on its own way through the traffic: the others stop behind it. True while the road ahead of it is free.</summary>
        public bool Guest(float u, float v, float du, float dv)
        {
            _guest.U = u; _guest.V = v; _guest.Du = du; _guest.Dv = dv;
            _guestHere = true;
            return _acres.Length == 0 || LaneFree(u, v, du, dv, _guest.Length / 2 + 0.08f, -_guest.Length / 2, _guest);
        }

        public void GuestGone() { _guestHere = false; }

        /// <summary>Everybody gone: the next look fills the roads again (a clock that jumped, or a still picture whose hour has changed).</summary>
        public void Reset()
        {
            foreach (TrafficCar c in _cars) Leave(c);
            _cars.Clear();
            foreach (Acre a in _acres) { a.Active = false; a.Middle.Clear(); a.First = null; }
            _active.Clear();
        }

        // ---- a road as you find it ----

        private void Fill(int x, int y)
        {
            Acre a = At(x, y);
            float density = a.Density * _room;
            if (density <= 0f) return;
            int arms = Count(a.Arms);
            for (int arm = 0; arm < 4; arm++)
            {
                if ((a.Arms & 1 << arm) == 0) continue;
                int lanes = a.Avenue ? 2 : 1;
                for (int lane = 0; lane < lanes; lane++)
                {
                    float apart = Math.Max(2, arms) * lanes / density, s = a.Mode == Jam ? Random(0f, 0.12f) : Random(0f, apart);
                    while (s < 1f)
                    {
                        TrafficCar c = Make(Pick(a), x, y, arm);
                        if (a.Avenue && c.Kind != Bike) c.Off = lane == 0 ? -0.052f : 0.052f;
                        Leg leg = c.Way[0].Leg;
                        c.S = s;
                        Place(c);
                        bool inMiddle = a.Crossing && s + c.Length / 2 > leg.From - 0.04f && s - c.Length / 2 < leg.To + 0.04f;
                        if (s < leg.Length && !inMiddle && Free(c)) Enter(c);
                        s += a.Mode == Jam && _room >= 1f ? c.Length + Random(0.03f, 0.07f) : Math.Max(c.Length + 0.05f, apart * Random(0.6f, 1.4f));
                    }
                }
            }
            for (int b = 0; b < _busRoads.Count; b++)
                if (_busRoads[b] == a.Named && _busWait[b] <= 0f && !_cars.Exists(c => c.Bus == b) && !a.Crossing && Random(0f, 1f) < 0.5f) PutBus(b, x, y, Random(0f, 1f) < 0.5f ? First(a.Arms) : LastArm(a.Arms), 0.5f);
        }

        private static int First(int arms) { for (int i = 0; i < 4; i++) if ((arms & 1 << i) != 0) return i; return 0; }
        private static int LastArm(int arms) { for (int i = 3; i >= 0; i--) if ((arms & 1 << i) != 0) return i; return 0; }

        private bool PutBus(int bus, int x, int y, int arm, float s)
        {
            TrafficCar c = Make(BusKind, x, y, arm);
            c.Bus = bus;
            c.S = s;
            Place(c);
            foreach (TrafficCar o in Near(c.U, c.V)) if (o.At == null && Touch(c, o, 0.03f) && (s <= 0f || o.Bus >= 0)) return false; // never onto another bus, nor onto anybody at the view's edge
            foreach (TrafficCar o in Near(c.U, c.V)) if (o.At == null && Touch(c, o, 0.03f)) Leave(o);
            Enter(c);
            Sweep();
            return true;
        }

        private void Park(Yard y)
        {
            if (!y.Open || _flow <= 0f) return;
            for (int i = 0; i < y.Bays.Length; i++)
            {
                if (y.Who[i] != null || i == 1 && y.Type != "it_firm") continue;
                TrafficCar c = Visitor(y, i);
                c.Back = y.Dock || i == 2;
                c.Backing = c.Back;
                c.Stage = TrafficCar.Visit.Stay;
                c.Way.Add((Leg.Through(0f, (y.Bays[i], y.LaneV), (y.Bays[i], y.BayV)), 0f, 0f));
                c.S = c.Way[0].Leg.Length;
                c.Wait = Random(2f, 16f);
                Place(c);
                Enter(c);
            }
        }

        // ---- making one ----

        /// <summary>Which comes next: the same as the last one only now and then, so no long row is alike.</summary>
        private int Pick(Acre a)
        {
            int k = Draw(a);
            if (k == _last) k = Draw(a);
            return _last = k;
        }

        private int Draw(Acre a)
        {
            float all = 0f;
            for (int k = 0; k < Kinds.Length; k++) all += Often(k, a);
            float r = Random(0f, all);
            for (int k = 0; k < Kinds.Length; k++) if ((r -= Often(k, a)) < 0f) return k;
            return Bike;
        }

        private float Often(int kind, Acre a)
        {
            switch (kind)
            {
                case Bike: case Tempo: return Kinds[kind].Often;
                case Truck: return _vm.OwnTrucks ? Kinds[kind].Often : 0f;
                case Lorry: return _vm.Lorries ? Kinds[kind].Often * (a.Highway ? 3f : 1f) : 0f;
                case BusKind: return a.Highway && _vm.Lorries ? 4f : 0f; // the district's, passing by; your own keep to their roads
                default: return _vm.Cars ? Kinds[kind].Often : 0f;
            }
        }

        private TrafficCar New(int kind)
        {
            KindDef k = Kinds[kind];
            return new TrafficCar { Id = _nextId++, Kind = kind, Picture = k.Picture, Length = k.Length, Width = k.Width, Want = Random(0.86f, 1.12f), Off = kind == Bike ? Random(0.045f, 0.06f) : kind == Auto ? Random(-0.005f, 0.02f) : Random(-0.02f, -0.008f) };
        }

        private TrafficCar Make(int kind, int x, int y, int arm)
        {
            TrafficCar c = New(kind);
            Acre a = At(x, y);
            if (a.Avenue && kind != Bike) c.Off = Random(0f, 1f) < 0.5f ? -0.052f : 0.052f;
            c.Way.Add((WayThrough(x, y, arm, Turn(c, x, y, arm)), x, y));
            c.Speed = a.Speed * 0.8f;
            Place(c);
            return c;
        }

        private void Enter(TrafficCar c) { _cars.Add(c); AtPlace(c.U, c.V)?.Cars.Add(c); }

        private Leg WayThrough(int x, int y, int a, int b)
        {
            Acre at = At(x, y);
            return Leg.Of(a, b, at.Avenue && (Beside(x, y, a)?.Avenue ?? false), at.Avenue && (Beside(x, y, b)?.Avenue ?? false), at.Avenue);
        }

        /// <summary>Where it goes next: on a full road more turn in than on an empty one; a bus keeps to its road and turns round at the crossing where it ends; others only where there is no way on.</summary>
        private int Turn(TrafficCar c, int x, int y, int from)
        {
            Acre a = At(x, y);
            int own = c.Bus >= 0 && c.Bus < _busRoads.Count && _flow > 0f ? _busRoads[c.Bus] : -1; // at night a bus drives on, out of sight
            if (own >= 0)
            {
                for (int arm = 0; arm < 4; arm++) if (arm != from && (a.Arms & 1 << arm) != 0 && Beside(x, y, arm)?.Named == own) return arm;
                if (a.Crossing && Beside(x, y, from)?.Named == own) return from;
            }
            float all = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                float r = pass == 0 ? 0f : Random(0f, all);
                for (int arm = 0; arm < 4; arm++)
                {
                    if (arm == from || (a.Arms & 1 << arm) == 0) continue;
                    Acre to = Beside(x, y, arm);
                    float w = Math.Max(0.05f, to == null ? 0f : to.Density * to.Speed) * (arm == Opposite(from) ? 2f : 1f);
                    if (pass == 0) all += w; else if ((r -= w) <= 0f) return arm;
                }
                if (all <= 0f) return from;
            }
            return Opposite(from);
        }

        // ---- where it is ----

        private static void On(TrafficCar c, float s, out float u, out float v, out float du, out float dv)
        {
            int i = 0;
            while (i < c.Way.Count - 1 && s > c.Way[i].Leg.Length) { s -= c.Way[i].Leg.Length; i++; }
            (Leg leg, float x, float y) = c.Way[i];
            leg.At(s, out u, out v, out du, out dv);
            u += x + dv * c.Off;
            v += y - du * c.Off;
        }

        private static float WayLength(TrafficCar c) { float l = 0f; for (int i = 0; i < c.Way.Count; i++) l += c.Way[i].Leg.Length; return l; }

        private static void Place(TrafficCar c)
        {
            On(c, c.S, out float u, out float v, out c.Du, out c.Dv);
            c.U = u;
            c.V = v;
        }

        private List<TrafficCar> Near(float u, float v)
        {
            _near.Clear();
            int x = (int)Math.Floor(u + 0.5f), y = (int)Math.Floor(v + 0.5f);
            for (int j = y - 1; j <= y + 1; j++)
                for (int i = x - 1; i <= x + 1; i++)
                {
                    Acre a = At(i, j);
                    if (a == null) continue;
                    foreach (TrafficCar o in a.Cars)
                        if (!o.Gone && (o.U - u) * (o.U - u) + (o.V - v) * (o.V - v) < 1f) _near.Add(o);
                }
            return _near;
        }

        /// <summary>Two vehicles lie over each other, or closer than <paramref name="gap"/>: neither's box may be parted from the other's along any of their sides.</summary>
        public static bool Touch(TrafficCar a, TrafficCar b, float gap)
        {
            float x = b.U - a.U, y = b.V - a.V;
            return !Parted(a, b, x, y, a.Du, a.Dv, gap) && !Parted(a, b, x, y, -a.Dv, a.Du, gap) && !Parted(a, b, x, y, b.Du, b.Dv, gap) && !Parted(a, b, x, y, -b.Dv, b.Du, gap);
        }

        private static bool Parted(TrafficCar a, TrafficCar b, float x, float y, float ax, float ay, float gap)
        {
            float Half(TrafficCar c) { return Math.Abs(c.Du * ax + c.Dv * ay) * c.Length / 2 + Math.Abs(-c.Dv * ax + c.Du * ay) * c.Width / 2; }
            return Math.Abs(x * ax + y * ay) > Half(a) + Half(b) + gap;
        }

        private bool Free(TrafficCar c)
        {
            foreach (TrafficCar o in Near(c.U, c.V)) if (o != c && Touch(c, o, 0.02f)) return false;
            return true;
        }

        /// <summary>This stretch of a lane is free, so far on and so far back, whoever stands across it.</summary>
        private bool LaneFree(float u, float v, float du, float dv, float on, float back, TrafficCar not)
        {
            foreach (TrafficCar o in Near(u, v))
            {
                if (o == not) continue;
                float x = o.U - u, y = o.V - v, l = x * du + y * dv, w = Math.Abs(-x * dv + y * du);
                if (w < 0.09f && l - o.Length / 2 < on && l + o.Length / 2 > -back) return false;
            }
            return true;
        }

        /// <summary>How far ahead is free, by looking along its own way.</summary>
        private float Ahead(TrafficCar c, float far, float end)
        {
            List<TrafficCar> near = Near(c.U, c.V);
            for (float d = c.Length / 2 + 0.012f; d < c.Length / 2 + far; d += 0.035f)
            {
                if (c.S + d > end + 0.3f) break;
                On(c, c.S + d, out float u, out float v, out float du, out float dv);
                foreach (TrafficCar o in near)
                {
                    if (o == c) continue;
                    float x = u - o.U, y = v - o.V;
                    if (x * x + y * y > 0.09f) continue;
                    bool both = c.At != null && o.At != null;
                    if (Math.Abs(x * o.Du + y * o.Dv) >= o.Length / 2 + (both ? 0.002f : 0.012f) || Math.Abs(-x * o.Dv + y * o.Du) >= o.Width / 2 + c.Width / 2 + (both ? -0.004f : 0.004f)) continue;
                    // Two that have already met at an angle: the first of them drives on, the other waits.
                    if (!o.Parked && c.Id < o.Id && o.Du * c.Du + o.Dv * c.Dv < 0.6f && Touch(c, o, 0.012f)) continue;
                    // Whoever has stood a while eases round what stands across its way, so two never wait for each other for good.
                    if (!o.Parked && c.Still > 4f && (o.Du * du + o.Dv * dv < 0.6f || o.Kind == Bike)) continue;
                    return d - c.Length / 2;
                }
            }
            return far;
        }

        // ---- a step ----

        /// <summary>The traffic moves on by so many seconds (at most a tenth at a time).</summary>
        public void Step(float dt)
        {
            if (_acres.Length == 0 || _vm == null) return;
            dt = Math.Min(0.1f, dt);
            _time += dt;
            Array.Clear(_should, 0, _should.Length);
            Array.Clear(_has, 0, _has.Length);
            foreach (int i in _active) { _should[_acres[i].Named + 1] += _acres[i].Density * _room; _has[_acres[i].Named + 1] += _acres[i].Cars.Count; }
            foreach (int i in _active) ComeIn(i, dt);
            foreach (Yard y in _yards) if (Watched(y)) Attend(y, dt);
            for (int i = 0; i < _busWait.Count; i++) _busWait[i] -= dt;
            for (int i = 0; i < _cars.Count; i++) if (!_cars[i].Gone) Drive(_cars[i], dt);
            Sweep();
        }

        /// <summary>Vehicles come in where a road leaves the view.</summary>
        private void ComeIn(int index, float dt)
        {
            Acre a = _acres[index];
            int x = index % (_w + 2 * Past) - Past, y = index / (_w + 2 * Past) - Past;
            for (int arm = 0; arm < 4; arm++)
            {
                if ((a.Arms & 1 << arm) == 0) continue;
                Acre from = Beside(x, y, arm);
                if (from != null && from.Active) continue;
                for (int b = 0; b < _busRoads.Count && _flow > 0f; b++)
                    if (_busRoads[b] == a.Named && _busWait[b] <= 0f && !_cars.Exists(c => c.Bus == b) && PutBus(b, x, y, arm, 0f)) return;
                if ((a.Next[arm] -= dt) > 0f) continue;
                a.Next[arm] = 0.4f;
                if (_cars.Count >= _most + 20) continue;
                float flow = a.Density * _room / 2f * a.Speed * (a.Mode == Jam ? 0.6f : 1f);
                if (flow <= 0f || _has[a.Named + 1] > _should[a.Named + 1] * 1.1f + 1f) continue; // as full as it should be: a queue doesn't grow out of the view
                TrafficCar n = Make(Pick(a), x, y, arm);
                if (!LaneFree(n.U, n.V, n.Du, n.Dv, n.Length / 2 + 0.06f, n.Length / 2 + 0.02f, null)) continue;
                Enter(n);
                a.Next[arm] = Random(0.5f, 1.5f) / flow;
            }
        }

        private void Drive(TrafficCar c, float dt)
        {
            if (c.At != null && !Visiting(c, dt)) return;
            if (c.Stage == TrafficCar.Visit.None) Plan(c);
            float end = WayLength(c), gap = Ahead(c, 0.5f, end);
            Acre a = AtPlace(c.U, c.V);
            float top = (a != null && a.Road ? a.Speed : HighwaySpeed) * c.Want;
            if (c.At != null) InYard(c, end, ref top, ref gap);
            else if (a != null && a.Mode == Jam && !a.Crossing) // stop and go: a wave runs back through the queue
                top = Math.Max(0.02f, 0.13f * (float)Math.Sin(_time * 0.9f + (c.U * c.Du + c.V * c.Dv) * 2.2f)) * c.Want;
            Crossings(c, ref gap);
            LetThemOut(c, ref gap);
            float want = Math.Max(0f, Math.Min(top, (gap - (c.Kind == Bike ? 0.02f : 0.035f)) * 1.7f));
            c.Speed = Math.Max(0f, c.Speed + (want > c.Speed ? Math.Min(want - c.Speed, 0.42f * dt) : Math.Max(want - c.Speed, -1.6f * dt)));
            c.Still = c.Speed < 0.01f ? c.Still + dt : 0f;
            c.S += c.Speed * dt;
            Place(c);
            if (c.At == null && c.S >= end - 0.01f) Leave(c);
            a = AtPlace(c.U, c.V);
            if (c.At == null && !c.Gone && (a == null || !a.Active)) Leave(c);
        }

        /// <summary>Its way is known a little ahead; what lies behind it is forgotten.</summary>
        private void Plan(TrafficCar c)
        {
            while (c.Way.Count > 1 && c.S - c.Length / 2 > c.Way[0].Leg.Length + 0.05f)
            {
                AtPlace(c.Way[0].U, c.Way[0].V)?.Middle.Remove(c);
                c.S -= c.Way[0].Leg.Length;
                c.Way.RemoveAt(0);
            }
            while (WayLength(c) - c.S < 1.1f)
            {
                (Leg last, float u, float v) = c.Way[c.Way.Count - 1];
                int x, y, arm;
                if (last.Key >= 0) { x = (int)u + (int)Leg.Du[last.Out]; y = (int)v + (int)Leg.Dv[last.Out]; arm = Opposite(last.Out); }
                else { x = (int)Math.Floor(last.U[last.U.Length - 1] + 0.55f); y = (int)Math.Floor(last.V[last.V.Length - 1] + 0.5f); arm = 1; } // out of a forecourt, on along the highway
                Acre to = At(x, y);
                if (to == null || !to.Road || !to.Active) return;
                c.Way.Add((WayThrough(x, y, arm, Turn(c, x, y, arm)), x, y));
            }
        }

        /// <summary>One stream at a time over a crossing, or as the constable waves; and only with room to clear it.</summary>
        private void Crossings(TrafficCar c, ref float gap)
        {
            float before = 0f, nose = c.S + c.Length / 2;
            foreach ((Leg leg, float u, float v) in c.Way)
            {
                Acre a = leg.Key < 0 ? null : At((int)u, (int)v);
                float from = before + leg.From - 0.03f, to = before + leg.To;
                before += leg.Length;
                if (a == null || !a.Crossing) continue;
                if (c.S - c.Length / 2 > to + 0.02f) { a.Middle.Remove(c); continue; }
                float d = from - nose;
                if (d > 0.02f && gap < d) a.Middle.Remove(c); // somebody squeezed in before it: it waits in line again
                if (a.Middle.Contains(c) || d < -0.07f) return;
                if (d >= 0.5f) return;
                bool go = d < 0.16f && gap >= d; // the first in line, never one behind it
                bool room = false;
                if (go)
                {
                    On(c, to + c.Length / 2 + 0.08f, out float x, out float y, out float du, out float dv);
                    room = LaneFree(x, y, du, dv, c.Length / 2 + 0.02f, c.Length / 2, c);
                }
                if (a.First != null && (a.First.Gone || _time - a.FirstAt > 0.5f)) a.First = null;
                if (go && (room && c.Still > 5f || c.Still > 12f) && (a.First == null || a.First == c || c.Still > a.First.Still)) { a.First = c; a.FirstWay = leg; a.FirstAt = _time; a.FirstRoom = room; }
                go &= room && (!a.Police || PoliceBeat.Goes(_time, leg.In < 2));
                if (go && a.First != null && a.First != c && (a.FirstRoom ? Leg.Conflict(leg, a.FirstWay) : leg.Out == a.FirstWay.Out)) go = false;
                for (int i = 0; go && i < a.Middle.Count; i++) go = !Leg.Conflict(leg, InMiddle(a.Middle[i], u, v) ?? leg);
                if (go && !a.Police && a.Last != null && a.Last != leg && _time - a.LastAt < (a.Mode == Jam ? 1.3f : 0.25f) && Leg.Conflict(leg, a.Last)) go = false;
                if (!go) { gap = Math.Min(gap, Math.Max(0f, d)); return; }
                a.Middle.Add(c);
                if (a.First == c) a.First = null;
                a.Last = leg;
                a.LastAt = _time;
                return;
            }
        }

        private static Leg InMiddle(TrafficCar c, float u, float v)
        {
            foreach ((Leg leg, float x, float y) in c.Way) if (x == u && y == v) return leg;
            return null;
        }

        // ---- the forecourts ----

        /// <summary>Somebody on the highway turns in, now and then, while there is a place.</summary>
        private void Attend(Yard y, float dt)
        {
            y.Held = y.Lock != null && y.Lock == y.Was ? y.Held + dt : 0f;
            y.Was = y.Lock;
            if (y.Held > 45f || y.Lock != null && y.Lock.Gone) y.Lock = null;
            if ((y.Next -= dt) > 0f || !y.Open || _flow <= 0f) return;
            int bay = -1, free = 0;
            for (int i = 0; i < y.Who.Length; i++) if (y.Who[i] == null && Random(0f, ++free) < 1f) bay = i;
            if (bay < 0) return;
            foreach (TrafficCar c in Near(y.In - 1f, y.Row + 0.9f))
            {
                if (c.At != null || c.Bus >= 0 || c.Du < 0.9f || Math.Abs(c.V - c.Dv - (y.Row + 0.9f)) > 0.08f || c.U < y.In - 1.5f || c.U > y.In - 0.5f || c.Way.Count == 0 || c.Way[0].Leg.In != 1 || !Comes(y, c.Kind)) continue;
                y.Next = Random(2f, 6f) / Math.Max(0.3f, _flow);
                foreach ((Leg _, float u, float v) in c.Way) AtPlace(u, v)?.Middle.Remove(c);
                y.Who[bay] = c;
                c.At = y; c.Bay = bay; c.Stage = TrafficCar.Visit.In; c.Back = y.Dock || Random(0f, 1f) < 0.35f;
                float line = y.Row + 0.9f, at = c.U;
                c.Way.Clear();
                c.Way.Add((c.Back ? Leg.Through(0.09f, (at, line), (y.In, line), (y.In, y.LaneV), (y.Bays[bay] + (y.Dock ? 0.2f : 0.13f), y.LaneV))
                    : Leg.Through(0.042f, (at, line), (y.In, line), (y.In, y.LaneV), (y.Bays[bay], y.LaneV), (y.Bays[bay], y.BayV)), 0f, 0f));
                c.S = 0f;
                return;
            }
        }

        private static bool Comes(Yard y, int kind)
        {
            return y.Dock ? kind == Lorry || kind == Truck || kind == Tempo : kind <= Grey || kind == Bike || kind == Auto && y.Type == "mall";
        }

        private TrafficCar Visitor(Yard y, int bay)
        {
            int kind;
            do kind = (int)Random(0f, Kinds.Length); while (!Comes(y, kind) || kind == Truck && !_vm.OwnTrucks);
            TrafficCar c = New(kind);
            c.Off = 0f;
            c.At = y;
            c.Bay = bay;
            y.Who[bay] = c;
            return c;
        }

        private void Go(TrafficCar c, TrafficCar.Visit stage, bool backing, Leg way)
        {
            c.Way.Clear();
            c.Way.Add((way, 0f, 0f));
            c.S = 0f;
            c.Speed = 0f;
            c.Stage = stage;
            c.Backing = backing;
        }

        /// <summary>In, stay, out again, and onto the highway when there is a gap. False: it stands parked.</summary>
        private bool Visiting(TrafficCar c, float dt)
        {
            Yard y = c.At;
            float bay = y.Bays[Math.Min(c.Bay, y.Bays.Length - 1)], line = y.Row + 0.9f, stop = y.Row + 0.815f - c.Length / 2;
            bool end = c.S >= WayLength(c) - 0.02f;
            if (Math.Abs(c.Off) > 0.0005f) c.Off *= Math.Max(0f, 1f - 2.5f * dt);
            else c.Off = 0f;
            switch (c.Stage)
            {
                case TrafficCar.Visit.In when end && c.Back:
                    Go(c, TrafficCar.Visit.BackIn, true, Leg.Through(y.Dock ? 0.09f : 0.042f, (c.U, y.LaneV), (bay, y.LaneV), (bay, y.BayV)));
                    break;
                case TrafficCar.Visit.In when end:
                case TrafficCar.Visit.BackIn when end:
                    c.Stage = TrafficCar.Visit.Stay;
                    c.Speed = 0f;
                    c.Still = 0f;
                    c.Wait = y.Dock ? Random(9f, 18f) : y.Type == "it_firm" ? Random(10f, 24f) : Random(7f, 16f);
                    if (y.Lock == c) y.Lock = null;
                    break;
                case TrafficCar.Visit.Stay:
                    if (y.Lock == c) y.Lock = null;
                    c.Wait -= dt;
                    if (c.Wait > 0f && y.Open || y.Lock != null || !LaneFree(bay, y.LaneV, 1f, 0f, 0.24f, 0.3f, c)) return false;
                    y.Lock = c;
                    if (c.Back) Go(c, TrafficCar.Visit.Out, false, Leg.Through(y.Dock ? 0.09f : 0.05f, (bay, y.BayV), (bay, y.LaneV), (y.Out, y.LaneV), (y.Out, stop)));
                    else Go(c, TrafficCar.Visit.BackOut, true, Leg.Through(0.042f, (bay, y.BayV), (bay, y.LaneV), (bay - 0.10f, y.LaneV)));
                    break;
                case TrafficCar.Visit.BackOut when end:
                    Go(c, TrafficCar.Visit.Out, false, Leg.Through(0.09f, (c.U, y.LaneV), (y.Out, y.LaneV), (y.Out, stop)));
                    break;
                case TrafficCar.Visit.Out:
                    if (y.Lock == c && (c.U > y.Bays[y.Bays.Length - 1] + 0.12f || c.V > y.WallV)) y.Lock = null;
                    if (c.S > 0.3f && y.Who[Math.Min(c.Bay, y.Who.Length - 1)] == c) y.Who[c.Bay] = null;
                    c.Held = end ? c.Held + dt : 0f;
                    if (!end || !LaneFree(y.Out, line, 1f, 0f, 0.3f, c.Held > 1.5f ? 0.26f : 0.75f, c)) break;
                    Go(c, TrafficCar.Visit.None, false, Leg.Through(0.11f, (y.Out, stop), (y.Out, line), ((float)Math.Ceiling(y.C) + 0.5f, line)));
                    c.At = null;
                    c.Held = 0f;
                    break;
            }
            return c.Stage != TrafficCar.Visit.Stay;
        }

        /// <summary>Slowly over the forecourt, one at a time past the bays.</summary>
        private static void InYard(TrafficCar c, float end, ref float top, ref float gap)
        {
            Yard y = c.At;
            if (c.Stage != TrafficCar.Visit.In || c.V >= y.Row + 0.86f) top = c.Stage == TrafficCar.Visit.In ? top : c.Backing ? 0.10f : 0.20f;
            else top = 0.20f;
            if (c.Stage == TrafficCar.Visit.In)
            {
                Leg leg = c.Way[0].Leg;
                int i = 0;
                while (i < leg.V.Length - 1 && leg.V[i] >= y.Row + 0.60f) i++;
                float hold = i * leg.Step;
                if (y.Lock != c && c.S <= hold + 0.05f)
                {
                    if (hold - c.S < 0.12f && y.Lock == null && gap >= 0.15f) y.Lock = c;
                    else gap = Math.Min(gap, Math.Max(0f, hold - c.S + 0.03f));
                }
            }
            gap = Math.Min(gap, end - c.S + 0.03f);
        }

        /// <summary>On the highway before a way out: who has waited there is let in.</summary>
        private void LetThemOut(TrafficCar c, ref float gap)
        {
            if (c.Du < 0.9f || c.Stage != TrafficCar.Visit.None) return;
            foreach (Yard y in _yards)
            {
                if (Math.Abs(c.V - (y.Row + 0.9f)) > 0.08f || c.U + c.Length / 2 >= y.Out - 0.24f || c.U < y.Out - 1f) continue;
                foreach (TrafficCar o in _cars) if (o.At == y && o.Stage == TrafficCar.Visit.Out && o.Held > 1.5f) { gap = Math.Min(gap, y.Out - 0.24f - c.U - c.Length / 2); return; }
            }
        }
    }

    /// <summary>The forecourt of a business on two acres by the highway, in acres from its middle and its row (tools/blender/real_business.py: the way in, the way out, the drive and the wall).</summary>
    public static class Forecourt
    {
        public const float Scale = 1.334f, Gate = 0.545f * Scale, Lane = 0.317f, DockLane = 0.328f, Wall = 0.392f;
    }

    /// <summary>Whose turn a constable waves: the road down the map's columns stands, then a pause, then it goes, then a pause (US-366's signals, one clock for the picture and the vehicles).</summary>
    public static class PoliceBeat
    {
        public const float Round = 11f;

        /// <summary>0 the other road goes, 1 and 3 nobody new, 2 the road along the columns goes.</summary>
        public static int At(float time)
        {
            float t = time % Round;
            return t < 4.5f ? 0 : t < 5.5f ? 1 : t < 10f ? 2 : 3;
        }

        public static bool Goes(float time, bool alongColumns) { int b = At(time); return b == (alongColumns ? 2 : 0); }
    }
}
