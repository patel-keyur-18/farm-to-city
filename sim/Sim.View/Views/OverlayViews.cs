using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The map overlays (US-153, spec 024 §3.8): one at a time, from the Township. An overlay reads the sim and changes nothing.</summary>
    public enum OverlayKind
    {
        None = 0,
        Fertility = 1,
        LandValue = 2,
        Coverage = 3,
        Happiness = 4,

        /// <summary>Crime as the town was read at the last close (spec 026 §3.5); grey, "Read at the first close", until the first reading.</summary>
        Crime = 5,

        /// <summary>Each acre's land use and the town plan (spec 036, ADR 0233): kinds, not amounts, so a colour each.</summary>
        LandUse = 6,

        /// <summary>The worse of the smoke and the noise on each acre, from the first source (spec 042 §3.3, US-312).</summary>
        Pollution = 7,

        /// <summary>The six named roads clear, busy or jammed (spec 053 §3.5, US-328), from the City.</summary>
        Traffic = 8,
    }

    /// <summary>One line of the chooser: the overlay's name and what it shows.</summary>
    public sealed class OverlayChoiceVm
    {
        public OverlayKind Kind { get; internal set; }
        public string Name { get; internal set; }
        public string Sub { get; internal set; }

        /// <summary>Crime is drawn greyed (nothing to show yet) but opens: its key says it is read at the first close.</summary>
        public bool Muted { get; internal set; }
    }

    /// <summary>
    /// An overlay as the map draws it: for every acre a step 0..4 of one hue (the presentation picks the hue), or <see cref="NoStep"/> for an acre
    /// the overlay does not tint. <see cref="Labels"/> are the key's five numbers.
    /// </summary>
    public sealed class OverlayVm
    {
        public const int NoStep = -1;

        public OverlayKind Kind { get; internal set; }
        public string Title { get; internal set; }
        public string Note { get; internal set; }

        /// <summary>The key's five steps, lightest first; empty for crime (one grey step on the land, no key to read).</summary>
        public List<string> Labels { get; } = new List<string>();

        /// <summary>By tile id: 0..4 or <see cref="NoStep"/>.</summary>
        public int[] Steps { get; internal set; }

        /// <summary>Acres the coverage overlay marks as the flood plain (spec 043 §3.3), from the Town.</summary>
        public HashSet<int> Plain { get; } = new HashSet<int>();
    }

    /// <summary>The small card a tap opens while an overlay is up (spec 024 §3.8): the acre's number, a ? for its Why?, <b>Open the acre</b>.</summary>
    public sealed class OverlayCardVm
    {
        public int Tile { get; internal set; }
        public string Title { get; internal set; }
        public string Value { get; internal set; }
        public string Line { get; internal set; }
        public string OpenLabel { get; internal set; }

        /// <summary>Rows between the value and the line: the pollution card's source by source (label, what it takes there).</summary>
        public List<KeyValuePair<string, string>> Rows { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>The Why? source and id behind the ?, or null when the acre has no number (not tinted, or no crime yet).</summary>
        public string WhyKey { get; internal set; }
        public long WhyId { get; internal set; }
    }

    /// <summary>Which services reach an acre, and how far each is (metres): four, and from the Town the fire station makes five (spec 043 §3.1).</summary>
    public sealed class CoverageAt
    {
        public bool School, Clinic, Watchman, Water;
        /// <summary>A working hospital cares for the whole map (spec 049 §3.3).</summary>
        public bool Hospital;
        public int SchoolM, SchoolReach, ClinicM, ClinicReach, WatchmanM, WatchmanReach;

        /// <summary>From the Town: the fire station counts, and the watchman's place is the police station's once it is open.</summary>
        public bool Town, Police, Fire;
        public int FireM, FireReach;
        public int Max { get { return Town ? 5 : 4; } }

        /// <summary>The map's shade, 0 to 4: from the Town none, 1 or 2, 3, 4, all 5.</summary>
        public int Step { get { return !Town ? Count : Count == 0 ? 0 : Count <= 2 ? 1 : Count - 1; } }

        /// <summary>What gives the water: <c>pond</c>, <c>well</c>, <c>tower</c>, or null.</summary>
        public string WaterFrom;

        public int Count { get { return (School ? 1 : 0) + (Clinic ? 1 : 0) + (Watchman ? 1 : 0) + (Water ? 1 : 0) + (Fire ? 1 : 0); } }
    }

    public static class OverlayView
    {
        public const string CoverageWhyKey = "overlayCoverage", HappinessWhyKey = "overlayHappiness", PollutionWhyKey = "overlayPollution"; // Why? sources, not string rows

        // The key's edges are display scales, not balance: the land value's fourth step starts where a pucca house is offered (ADR 0131).
        private static readonly string[] CoverageSteps = { "overlay.coverage.step0", "overlay.coverage.step1", "overlay.coverage.step2", "overlay.coverage.step3", "overlay.coverage.step4" };
        private static readonly string[] TownCoverageSteps = { "overlay.coverage.step0", "overlay.coverage.town1", "overlay.coverage.town2", "overlay.coverage.town3", "overlay.coverage.town4" };
        private static readonly string[] PollutionSteps = { "overlay.pollution.step0", "overlay.pollution.step1", "overlay.pollution.step2", "overlay.pollution.step3", "overlay.pollution.step4" };
        private static readonly string[] PollutionLevels = { "overlay.pollution.level0", "overlay.pollution.level1", "overlay.pollution.level2", "overlay.pollution.level3", "overlay.pollution.level4", "overlay.pollution.level5" };
        private static readonly string[] LandUseSteps = { "overlay.landUse.step0", "overlay.landUse.step1", "overlay.landUse.step2", "overlay.landUse.step3", "overlay.landUse.step4" };
        private static readonly Fixed[] FertilityEdges = { Fixed.FromInt(20), Fixed.FromInt(40), Fixed.FromInt(60), Fixed.FromInt(80) };
        private static readonly Fixed[] HappinessEdges = { Fixed.FromInt(50), Fixed.FromInt(60), Fixed.FromInt(70), Fixed.FromInt(80) };
        private static readonly Fixed[] CrimeEdges = { Fixed.FromInt(20), Fixed.FromInt(35), Fixed.FromInt(50), Fixed.FromInt(65) };

        /// <summary>The button is there from the Township, when land value exists to be read.</summary>
        public static bool Available(Simulation sim) { return LandValueRules.On(sim); }

        private static string Key(OverlayKind k)
        {
            switch (k)
            {
                case OverlayKind.Fertility: return "fertility";
                case OverlayKind.LandValue: return "landValue";
                case OverlayKind.Coverage: return "coverage";
                case OverlayKind.Happiness: return "happiness";
                case OverlayKind.LandUse: return "landUse";
                case OverlayKind.Pollution: return "pollution";
                case OverlayKind.Traffic: return "traffic";
                default: return "crime";
            }
        }

        public static List<OverlayChoiceVm> Choices(ViewContext ctx)
        {
            var list = new List<OverlayChoiceVm>();
            foreach (OverlayKind k in new[] { OverlayKind.Fertility, OverlayKind.LandValue, OverlayKind.Coverage, OverlayKind.Happiness, OverlayKind.Crime })
                list.Add(new OverlayChoiceVm { Kind = k, Name = ctx.Strings.Get("overlay." + Key(k) + ".name"), Sub = ctx.Strings.Get(k == OverlayKind.Crime && TownLifeRules.Known(ctx.Sim) ? "overlay.crime.subLive" : k == OverlayKind.Coverage && TownshipRules.TownReached(ctx.Sim) ? "overlay.coverage.subTown" : "overlay." + Key(k) + ".sub"), Muted = k == OverlayKind.Crime && !TownLifeRules.Known(ctx.Sim) });
            if (LandUseRules.On(ctx.Sim)) list.Add(new OverlayChoiceVm { Kind = OverlayKind.LandUse, Name = ctx.Strings.Get("overlay.landUse.name"), Sub = ctx.Strings.Get("overlay.landUse.sub") });
            if (SmokeRules.Def(ctx.Sim) != null) // locked (greyed, it still opens and says why) until the first source stands (spec 042 §3.3, G17)
            {
                bool any = SmokeRules.Sources(ctx.Sim).Count > 0;
                list.Add(new OverlayChoiceVm { Kind = OverlayKind.Pollution, Name = ctx.Strings.Get("overlay.pollution.name"), Sub = ctx.Strings.Get(any ? "overlay.pollution.sub" : "overlay.pollution.subNone"), Muted = !any });
            }
            if (TrafficRules.On(ctx.Sim)) list.Add(new OverlayChoiceVm { Kind = OverlayKind.Traffic, Name = ctx.Strings.Get("overlay.traffic.name"), Sub = ctx.Strings.Get("overlay.traffic.sub") });
            return list;
        }

        /// <summary>The acres the overlays tint at all: land that can be farmed, built on or sold (not roads, the river, hills, the highway or a closed parcel).</summary>
        public static bool IsLand(Simulation sim, Tile t)
        {
            switch (t.Terrain)
            {
                case Terrain.Farm: case Terrain.Yard: case Terrain.Quarters: case Terrain.Village: case Terrain.Commons: case Terrain.Bank: case Terrain.Cattle:
                    return !LandRules.Locked(sim, t.ParcelId);
                default:
                    return false;
            }
        }

        /// <summary>Acres with a home on them: yours, a builder's, or the old village's.</summary>
        private static bool[] HomeAcres(Simulation sim)
        {
            var home = new bool[sim.State.Land.Tiles.Count];
            foreach (Building b in sim.State.Land.Buildings) if (b.TileId >= 0 && HouseRules.IsHouse(sim, b)) home[b.TileId] = true;
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Kind == "old_house") home[p.Tile] = true;
            return home;
        }

        private static int StepOf(Fixed v, Fixed[] edges)
        {
            int n = 0;
            foreach (Fixed e in edges) if (v >= e) n++;
            return n;
        }

        private static Fixed[] LandValueEdges(Simulation sim)
        {
            return new[] { Fixed.One, Fixed.FromRatio(110, 100), sim.Config.Game.Township.Upgrade.PuccaMinLandValue, Fixed.FromRatio(125, 100) };
        }

        public static OverlayVm Build(ViewContext ctx, OverlayKind kind)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LandState land = sim.State.Land;
            int n = land.Tiles.Count;
            var vm = new OverlayVm { Kind = kind, Title = s.Get("overlay." + Key(kind) + ".title"), Note = kind == OverlayKind.LandValue ? null : s.Get("overlay." + Key(kind) + ".note"), Steps = new int[n] };
            for (int i = 0; i < n; i++) vm.Steps[i] = OverlayVm.NoStep;
            switch (kind)
            {
                case OverlayKind.Fertility:
                    foreach (Tile t in land.Tiles) if (t.Terrain == Terrain.Farm && !LandRules.Locked(sim, t.ParcelId)) vm.Steps[t.Id] = StepOf(t.Fertility, FertilityEdges);
                    Ranges(ctx, vm, FertilityEdges);
                    break;
                case OverlayKind.LandValue:
                    Fixed[] lv = LandValueEdges(sim);
                    foreach (Tile t in land.Tiles) if (IsLand(sim, t)) vm.Steps[t.Id] = StepOf(LandValueRules.Of(sim, t.Id), lv);
                    vm.Labels.Add(s.Get("overlay.landValue.under", "n", Over(ctx, lv[0])));
                    for (int i = 0; i < 3; i++) vm.Labels.Add(s.Get("overlay.landValue.range", "a", Over(ctx, lv[i]), "b", Over(ctx, lv[i + 1] - Fixed.FromRatio(1, 100))));
                    vm.Labels.Add(s.Get("overlay.landValue.over", "n", Over(ctx, lv[3])));
                    vm.Note = s.Get("overlay.landValue.note", "edge", Over(ctx, lv[2]));
                    break;
                case OverlayKind.Coverage:
                    foreach (Tile t in land.Tiles) if (IsLand(sim, t)) vm.Steps[t.Id] = Services(sim, t.Id).Step;
                    bool town = TownshipRules.TownReached(sim);
                    if (town) vm.Note = s.Get("overlay.coverage.noteTown");
                    if (town && sim.Config.Game.Events?.FloodDef != null)
                    {
                        foreach (Tile t in land.Tiles) if (IsLand(sim, t) && FloodRules.OnPlain(sim, t.Id)) vm.Plain.Add(t.Id);
                        vm.Note += " " + s.Get("overlay.coverage.plainKey");
                    }
                    foreach (string step in town ? TownCoverageSteps : CoverageSteps) vm.Labels.Add(s.Get(step));
                    break;
                case OverlayKind.Pollution: // 0..4 of the worse of smoke and noise; a clean acre is not tinted (spec 042 §3.3)
                    if (SmokeRules.Sources(sim).Count == 0) { vm.Note = s.Get("overlay.pollution.noteNone"); break; }
                    foreach (Tile t in land.Tiles)
                    {
                        bool shown = IsLand(sim, t) || (t.Terrain == Terrain.Estate && !LandRules.Locked(sim, t.ParcelId));
                        int step = shown ? SmokeRules.Step(sim, t.Id) : 0;
                        if (step > 0) vm.Steps[t.Id] = step - 1;
                    }
                    foreach (string step in PollutionSteps) vm.Labels.Add(s.Get(step));
                    break;
                case OverlayKind.Traffic: TrafficViews.Layer(ctx, vm); break;
                case OverlayKind.Crime: // from the first reading: crime at each acre (the watchman's reach is lower); before it one grey step, no number yet
                    bool known = TownLifeRules.Known(sim);
                    foreach (Tile t in land.Tiles) if (IsLand(sim, t)) vm.Steps[t.Id] = known ? StepOf(TownLifeRules.CrimeAtTile(sim, t.Id), CrimeEdges) : 0;
                    if (known) { Ranges(ctx, vm, CrimeEdges); vm.Note = s.Get(StationRules.IsOpen(sim, StationRules.Police) ? "overlay.crime.notePolice" : "overlay.crime.noteLive"); }
                    break;
                case OverlayKind.LandUse: // 0 farmland outside the plan, 1 farmland inside it, 2 homes, 3 shops, 4 industry
                    bool[] lived = HomeAcres(sim);
                    foreach (Tile t in land.Tiles)
                    {
                        bool shown = IsLand(sim, t) || (t.Terrain == Terrain.Estate && !LandRules.Locked(sim, t.ParcelId));
                        if (!shown) continue;
                        Zone use = LandUseRules.UseOf(sim, t.ParcelId);
                        vm.Steps[t.Id] = use == Zone.Industrial ? 4 : use == Zone.Commercial ? 3 : use == Zone.Residential || lived[t.Id] || t.Terrain == Terrain.Village ? 2 : land.Parcels[t.ParcelId].InPlan ? 1 : 0;
                    }
                    foreach (string step in LandUseSteps) vm.Labels.Add(s.Get(step));
                    break;
                case OverlayKind.Happiness:
                    var sum = new Fixed[n];
                    var count = new int[n];
                    foreach (Household x in sim.State.Citizens.Households)
                    {
                        Building home = land.FindBuilding(x.HomeId);
                        if (home == null || home.TileId < 0) continue;
                        sum[home.TileId] += x.Happiness;
                        count[home.TileId]++;
                    }
                    for (int i = 0; i < n; i++) if (count[i] > 0) vm.Steps[i] = StepOf(sum[i] / Fixed.FromInt(count[i]), HappinessEdges);
                    Ranges(ctx, vm, HappinessEdges);
                    break;
            }
            return vm;
        }

        /// <summary>"under 20", "20–39", "40–59", "60–79", "80+" for edges 20, 40, 60, 80.</summary>
        private static void Ranges(ViewContext ctx, OverlayVm vm, Fixed[] edges)
        {
            var s = ctx.Strings;
            vm.Labels.Add(s.Get("overlay.under", "n", ctx.Fmt.Integer(edges[0].RoundToLong())));
            for (int i = 0; i < edges.Length - 1; i++) vm.Labels.Add(s.Get("overlay.range", "a", ctx.Fmt.Integer(edges[i].RoundToLong()), "b", ctx.Fmt.Integer(edges[i + 1].RoundToLong() - 1)));
            vm.Labels.Add(s.Get("overlay.over", "n", ctx.Fmt.Integer(edges[edges.Length - 1].RoundToLong())));
        }

        /// <summary>The four services at an acre: the school, the clinic, the watchman and clean water (spec 024 §3.8). The same rules the land value and the households use.</summary>
        public static CoverageAt Services(Simulation sim, int tile)
        {
            var c = new CoverageAt();
            SchoolDef school = SchoolRules.Def(sim);
            if (school != null)
            {
                c.SchoolM = CoverageRules.Metres(sim, tile, school.Tile);
                c.SchoolReach = school.Reach;
                c.School = SchoolRules.IsOpen(sim) && c.SchoolM <= school.Reach;
            }
            ClinicDef clinic = ClinicRules.Def(sim);
            if (clinic != null)
            {
                c.ClinicM = CoverageRules.Metres(sim, tile, clinic.Tile);
                c.ClinicReach = clinic.Reach;
                c.Hospital = HospitalRules.Working(sim);
                c.Clinic = c.Hospital || (ClinicRules.IsOpen(sim) && c.ClinicM <= clinic.Reach);
            }
            c.Town = StationRules.On(sim) && TownshipRules.TownReached(sim);
            if (c.Town)
            {
                StationDef f = StationRules.Def(sim, StationRules.Fire);
                c.FireM = CoverageRules.Metres(sim, tile, f.Tile);
                c.FireReach = f.Reach;
                c.Fire = StationRules.IsOpen(sim, StationRules.Fire) && c.FireM <= f.Reach;
            }
            if (StationRules.IsOpen(sim, StationRules.Police))
            {
                StationDef police = StationRules.Def(sim, StationRules.Police);
                c.Police = true;
                c.WatchmanM = CoverageRules.Metres(sim, tile, police.Tile);
                c.WatchmanReach = police.Reach;
                c.Watchman = c.WatchmanM <= police.Reach;
            }
            else if (CivicRules.On(sim))
            {
                CivicDef w = CivicRules.Def(sim, CivicDef.Watchman);
                c.WatchmanM = CoverageRules.Metres(sim, tile, w.Tile);
                c.WatchmanReach = w.Reach;
                c.Watchman = CivicRules.Staffed(sim, CivicDef.Watchman) && CivicRules.Covered(sim, CivicDef.Watchman, tile);
            }
            LandValueDef d = LandValueRules.Def(sim);
            if (CoverageRules.Within(sim, tile, d.WaterTile, d.WaterReach)) c.WaterFrom = "pond";
            else if (LandValueRules.PondOrWell(sim, tile)) c.WaterFrom = "well";
            else if (UtilityRules.Covers(sim, UtilityDef.Tower, tile)) c.WaterFrom = "tower";
            else if (UtilityRules.HasWater(sim, tile)) c.WaterFrom = "plant";
            c.Water = c.WaterFrom != null;
            return c;
        }

        private static List<Household> HouseholdsOn(Simulation sim, int tile)
        {
            var list = new List<Household>();
            foreach (Household x in sim.State.Citizens.Households)
            {
                Building home = sim.State.Land.FindBuilding(x.HomeId);
                if (home != null && home.TileId == tile) list.Add(x);
            }
            return list;
        }

        private static Fixed Mean(List<Household> hh)
        {
            Fixed sum = Fixed.Zero;
            foreach (Household x in hh) sum += x.Happiness;
            return sum / Fixed.FromInt(hh.Count);
        }

        /// <summary>A land value over a plain acre's, the percent alone: "15" for 1.15.</summary>
        private static string Over(ViewContext ctx, Fixed lv) { return ctx.Fmt.Integer(((lv - Fixed.One) * Fixed.FromInt(100)).RoundToLong()); }

        /// <summary>The card a tap opens on an acre while <paramref name="kind"/> is up: its number, a line in words, and where the ? goes.</summary>
        public static OverlayCardVm Card(ViewContext ctx, OverlayKind kind, int tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Tile t = sim.State.Land.Tiles[tile];
            string key = Key(kind);
            var card = new OverlayCardVm { Tile = tile, Title = s.Get("overlay." + key + ".card", "where", LandRules.Tillable(t.Terrain) && sim.State.Land.Parcels[t.ParcelId].Owned ? PeopleWords.Field(ctx, tile) : s.Get("overlay.thisAcre")), OpenLabel = s.Get("overlay.open"), Line = s.Get("overlay." + key + ".none") };
            switch (kind)
            {
                case OverlayKind.Crime:
                    if (!TownLifeRules.Known(sim)) { card.Value = s.Get("overlay.crime.value"); break; }
                    if (!IsLand(sim, t)) break;
                    Fixed here = TownLifeRules.CrimeAtTile(sim, tile), town = TownLifeRules.State(sim).Crime;
                    card.Value = ctx.Fmt.Integer(here.RoundToLong()) + " · " + s.Get(here < Fixed.FromInt(35) ? "overlay.crime.low" : here < Fixed.FromInt(50) ? "overlay.crime.mid" : "overlay.crime.high");
                    card.Line = s.Get(here >= town ? "overlay.crime.line" : StationRules.IsOpen(sim, StationRules.Police) ? "overlay.crime.linePolice" : "overlay.crime.lineWatched", "town", ctx.Fmt.Integer(town.RoundToLong()), "less", ctx.Fmt.Integer((town - here).RoundToLong()));
                    card.WhyKey = "lifeCrimeAcre"; card.WhyId = tile;
                    break;
                case OverlayKind.Fertility:
                    if (t.Terrain != Terrain.Farm || LandRules.Locked(sim, t.ParcelId)) break;
                    card.Value = ctx.Fmt.Integer(t.Fertility.RoundToLong());
                    card.Line = s.Get("overlay.fertility.line", "soil", s.Get(sim.Config.Game.Soils[t.Soil].NameKey));
                    card.WhyKey = "fertility"; card.WhyId = tile;
                    break;
                case OverlayKind.LandValue:
                    if (!IsLand(sim, t)) break;
                    Fixed lv = LandValueRules.Of(sim, tile), edge = sim.Config.Game.Township.Upgrade.PuccaMinLandValue;
                    card.Value = ctx.Fmt.Coins(LandRules.PriceAt(sim, t, lv));
                    card.Line = s.Get(lv >= edge ? "overlay.landValue.lineHigh" : "overlay.landValue.lineLow", "against", LandValueViews.Cap(LandValueViews.Against(ctx, lv)), "edge", Over(ctx, edge));
                    card.WhyKey = "landValue"; card.WhyId = tile;
                    break;
                case OverlayKind.LandUse:
                    if (!LandUseRules.On(sim) || (!IsLand(sim, t) && t.Terrain != Terrain.Estate)) break;
                    card.Value = s.Get("use." + (int)LandUseRules.UseOf(sim, t.ParcelId));
                    card.Line = s.Get(sim.State.Land.Parcels[t.ParcelId].InPlan ? "overlay.landUse.in" : "overlay.landUse.out");
                    card.WhyKey = ZoningViews.UseWhy; card.WhyId = t.ParcelId;
                    break;
                case OverlayKind.Coverage:
                    if (!IsLand(sim, t)) break;
                    CoverageAt c = Services(sim, tile);
                    card.Value = s.Get("overlay.coverage.value", "n", ctx.Fmt.Integer(c.Count), "max", ctx.Fmt.Integer(c.Max));
                    card.Line = CoverageLine(ctx, c, tile);
                    if (TownshipRules.TownReached(sim) && sim.Config.Game.Events?.FloodDef != null && FloodRules.OnPlain(sim, tile)) card.Line += " " + s.Get(FloodRules.Protects(sim) ? "overlay.coverage.plainBank" : "overlay.coverage.plain");
                    card.WhyKey = CoverageWhyKey; card.WhyId = tile;
                    break;
                case OverlayKind.Traffic: TrafficViews.LayerCard(ctx, card, tile); break;
                case OverlayKind.Pollution:
                    if (!IsLand(sim, t) && !(t.Terrain == Terrain.Estate && !LandRules.Locked(sim, t.ParcelId))) break;
                    PollutionCard(ctx, card, tile);
                    break;
                case OverlayKind.Happiness:
                    List<Household> hh = HouseholdsOn(sim, tile);
                    if (hh.Count == 0) break;
                    card.Value = ctx.Fmt.Integer(Mean(hh).RoundToLong());
                    card.Line = hh.Count == 1 ? s.Get("overlay.happiness.lineOne", "name", TownWords.HouseholdMid(ctx, hh[0])) : s.Get("overlay.happiness.lineMany", "n", ctx.Fmt.Integer(hh.Count));
                    card.WhyKey = HappinessWhyKey; card.WhyId = tile;
                    break;
            }
            return card;
        }

        private static string CoverageLine(ViewContext ctx, CoverageAt c, int tile)
        {
            var s = ctx.Strings;
            var yes = new List<string>();
            var no = new List<string>();
            (c.School ? yes : no).Add(s.Get("overlay.coverage.school"));
            (c.Clinic ? yes : no).Add(s.Get(c.Hospital ? "overlay.coverage.hospital" : "overlay.coverage.clinic"));
            (c.Watchman ? yes : no).Add(s.Get(c.Police ? "overlay.coverage.police" : "overlay.coverage.watchman"));
            if (c.Town) (c.Fire ? yes : no).Add(s.Get("overlay.coverage.fire"));
            (c.Water ? yes : no).Add(s.Get("overlay.coverage.water"));
            string line = yes.Count == 0 ? s.Get("overlay.coverage.lineNone") : no.Count == 0 ? s.Get(c.Town ? "overlay.coverage.lineAllTown" : "overlay.coverage.lineAll") : s.Get("overlay.coverage.line", "yes", string.Join(", ", yes), "no", string.Join(", ", no));
            return line;
        }

        private static string WholePoints(ViewContext ctx, Fixed share) { return ctx.Fmt.Integer((share * Fixed.FromInt(100)).RoundToLong()); }

        /// <summary>A share as points of one decimal: 0.036 is "3.6".</summary>
        private static string Points(ViewContext ctx, Fixed share) { return ctx.Fmt.Decimal1(share * Fixed.FromInt(100)); }

        /// <summary>
        /// The pollution card (spec 042 §3.3, Preview 38 screen 3): one row for each source's smoke and each source's noise at the acre, as the bands and the
        /// limits' cut leave them; the line is the acre's total after the caps.
        /// </summary>
        private static void PollutionCard(ViewContext ctx, OverlayCardVm card, int tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            SmokeDef d = SmokeRules.Def(sim);
            Fixed cut = SmokeRules.Cut(sim);
            int step = SmokeRules.Step(sim, tile);
            card.Value = s.Get(PollutionLevels[step]);
            card.WhyKey = PollutionWhyKey; card.WhyId = tile;
            List<SmokeRules.Source> hit = SmokeRules.Reaching(sim, tile);
            if (hit.Count == 0) { card.Line = s.Get("overlay.pollution.clean"); return; }
            foreach (SmokeRules.Source src in hit)
            {
                Fixed band = SmokeRules.Band(sim, src, tile) * cut;
                string name = SourceName(ctx, src);
                if (src.Def.LandValue > Fixed.Zero || src.Def.Health > Fixed.Zero)
                    card.Rows.Add(new KeyValuePair<string, string>(s.Get("overlay.pollution.smokeRow", "name", name), s.Get("overlay.pollution.smokeValue", "lv", Points(ctx, src.Def.LandValue * band), "health", Points(ctx, src.Def.Health * band))));
                if (src.Def.NoiseLandValue > Fixed.Zero || src.Def.NoiseHappiness > Fixed.Zero)
                    card.Rows.Add(new KeyValuePair<string, string>(s.Get("overlay.pollution.noiseRow", "name", name), s.Get("overlay.pollution.noiseValue", "lv", Points(ctx, src.Def.NoiseLandValue * band), "happy", ctx.Fmt.Decimal1(src.Def.NoiseHappiness * band))));
            }
            Fixed lv = SmokeRules.LandValue(sim, tile, out _) + SmokeRules.NoiseLandValue(sim, tile, out _);
            Fixed health = Fixed.Zero, happy = Fixed.Zero;
            foreach (SmokeRules.Source src in hit) { Fixed b = SmokeRules.Band(sim, src, tile) * cut; health += src.Def.Health * b; happy += src.Def.NoiseHappiness * b; }
            health = health > d.HealthCap ? d.HealthCap : health;
            happy = happy > d.HappinessCap ? d.HappinessCap : happy;
            card.Line = s.Get("overlay.pollution.total", "lv", Points(ctx, lv), "health", Points(ctx, health), "happy", ctx.Fmt.Decimal1(happy), "cut", cut < Fixed.One ? s.Get("overlay.pollution.halved") : "");
        }

        /// <summary>"Your brick kiln", "The food plant", "The diesel generator".</summary>
        internal static string SourceName(ViewContext ctx, SmokeRules.Source src)
        {
            if (src.BusinessId < 0) return ctx.Strings.Get("overlay.pollution.generator");
            Sim.Core.Business.Business b = ctx.Sim.State.Businesses.Find(src.BusinessId);
            return BusinessWords.Name(ctx, Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, b));
        }

        // ---- the Why? of a card's number ----

        /// <summary>Why? of the coverage overlay: each service with Yes or No and its distance, then the smoke with its cost (words, never a factor: ADR 0043).</summary>
        internal static WhyVm CoverageWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int tile = (int)id;
            CoverageAt c = Services(sim, tile);
            var vm = new WhyVm { Title = s.Get("why.coverage.title"), Value = s.Get("overlay.coverage.value", "n", ctx.Fmt.Integer(c.Count), "max", ctx.Fmt.Integer(c.Max)) };
            vm.Rows.Add(new WhyRowVm(s.Get("overlay.coverage.school"), Reach(ctx, c.School, c.SchoolM, c.SchoolReach, SchoolRules.Def(sim) != null && SchoolRules.IsOpen(sim))));
            if (c.Hospital) vm.Rows.Add(new WhyRowVm(s.Get("overlay.coverage.hospital"), s.Get("why.coverage.whole")));
            else vm.Rows.Add(new WhyRowVm(s.Get("overlay.coverage.clinic"), Reach(ctx, c.Clinic, c.ClinicM, c.ClinicReach, ClinicRules.Def(sim) != null && ClinicRules.IsOpen(sim))));
            vm.Rows.Add(new WhyRowVm(s.Get(c.Police ? "overlay.coverage.police" : "overlay.coverage.watchman"), Reach(ctx, c.Watchman, c.WatchmanM, c.WatchmanReach, c.Police || CivicRules.Staffed(sim, CivicDef.Watchman))));
            if (c.Town) vm.Rows.Add(new WhyRowVm(s.Get("overlay.coverage.fire"), Reach(ctx, c.Fire, c.FireM, c.FireReach, StationRules.IsOpen(sim, StationRules.Fire))));
            vm.Rows.Add(new WhyRowVm(s.Get("overlay.coverage.water"), c.Water ? s.Get("why.coverage.waterYes", "from", s.Get("why.coverage.from." + c.WaterFrom)) : s.Get("why.coverage.waterNo")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.coverage.how"), null));
            vm.Footnote = s.Get("why.coverage.lesson");
            return vm;
        }

        /// <summary>Why? of an acre's pollution: each source reaching it with its distance and band, the caps and what the limits do (words, never a factor: ADR 0043).</summary>
        internal static WhyVm PollutionWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int tile = (int)id;
            SmokeDef d = SmokeRules.Def(sim);
            var vm = new WhyVm { Title = s.Get("why.pollution.title"), Value = s.Get(PollutionLevels[SmokeRules.Step(sim, tile)]) };
            foreach (SmokeRules.Source src in SmokeRules.Reaching(sim, tile))
                vm.Rows.Add(new WhyRowVm(SourceName(ctx, src), s.Get("why.pollution.row", "m", ctx.Fmt.Integer(CoverageRules.Metres(sim, tile, src.Tile)), "reach", ctx.Fmt.Integer(src.Def.Reach), "share", ctx.Fmt.Percent(SmokeRules.Band(sim, src, tile)))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.pollution.capSmokeAcre"), s.Get("why.pollution.landValuePoints", "n", WholePoints(ctx, d.LandValueCap))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.pollution.capNoiseAcre"), s.Get("why.pollution.landValuePoints", "n", WholePoints(ctx, d.NoiseLandValueCap))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.pollution.capHealth"), s.Get("why.pollution.healthPoints", "n", WholePoints(ctx, d.HealthCap))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.pollution.capHappiness"), s.Get("why.pollution.happinessPoints", "n", ctx.Fmt.Integer(d.HappinessCap.RoundToLong()))));
            if (SmokeRules.Cut(sim) < Fixed.One) vm.Rows.Add(new WhyRowVm(s.Get("why.pollution.limits"), s.Get("why.pollution.limitsValue", "cut", ctx.Fmt.Percent(SmokeRules.Cut(sim)))));
            vm.Footnote = s.Get("why.pollution.lesson", "first", ctx.Fmt.Percent(d.Bands[0]), "second", ctx.Fmt.Percent(d.Bands[1]), "third", ctx.Fmt.Percent(d.Bands[2]));
            return vm;
        }

        private static string Reach(ViewContext ctx, bool covered, int metres, int reach, bool open)
        {
            var s = ctx.Strings;
            if (!open) return s.Get("why.coverage.notOpen");
            return covered ? s.Get("why.coverage.yes", "m", ctx.Fmt.Integer(metres), "reach", ctx.Fmt.Integer(reach)) : s.Get("why.coverage.no", "m", ctx.Fmt.Integer(metres), "reach", ctx.Fmt.Integer(reach));
        }

        /// <summary>Why? of an acre's happiness on the overlay: each household there with its happiness, and the mean.</summary>
        internal static WhyVm HappinessWhy(ViewContext ctx, long id)
        {
            var s = ctx.Strings;
            List<Household> hh = HouseholdsOn(ctx.Sim, (int)id);
            var vm = new WhyVm { Title = s.Get("why.acreHappiness.title"), Value = hh.Count == 0 ? s.Get("why.acreHappiness.none") : ctx.Fmt.Integer(Mean(hh).RoundToLong()) };
            foreach (Household x in hh) vm.Rows.Add(new WhyRowVm(TownWords.Household(ctx, x, hh), ctx.Fmt.Integer(x.Happiness.RoundToLong())));
            vm.Rows.Add(new WhyRowVm(s.Get("why.acreHappiness.how"), null));
            vm.Footnote = s.Get("why.acreHappiness.lesson");
            return vm;
        }
    }
}
