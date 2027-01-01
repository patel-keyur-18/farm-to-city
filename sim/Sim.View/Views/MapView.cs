using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Land;
using Sim.View.Content;

namespace Sim.View.Views
{
    public enum TileKind
    {
        Unowned = 0,
        Farm = 1,
        Yard = 2,

        /// <summary>The labour quarters: hands' huts (ADR 0040).</summary>
        Quarters = 3,

        /// <summary>The village's land (spec 010): a road acre, the village centre, the grazing commons, the river bank.</summary>
        Road = 4,
        Village = 5,
        Commons = 6,
        Bank = 7,

        /// <summary>The cattle acre (ADR 0064): the shed's place from the Hamlet.</summary>
        Cattle = 8,

        /// <summary>The ring (spec 025 §3.4): hills (locked until Sprint 24), the river, scrub and verge, an unbuilt gravel lane, the highway.</summary>
        Hill = 9,
        River = 10,
        Scrub = 11,
        Lane = 12,
        Highway = 13,

        /// <summary>The Town ring (spec 036 §3.1): the tree belt, and an acre of the industrial estate (street or plot).</summary>
        Forest = 14,
        Estate = 15,
    }

    /// <summary>What stands on a field (spec 008 §3.4): vacant, growing in three stages, ready, or waiting past its grace.</summary>
    public enum CropStage
    {
        None = 0,
        Growing1 = 1,
        Growing2 = 2,
        Growing3 = 3,
        Ready = 4,
        Spoiling = 5,
    }

    public sealed class TileVm
    {
        public int Id { get; internal set; }

        /// <summary>Family houses on the acre, standing or being built (spec 014): it's drawn as a homestead, not a field.</summary>
        public int Houses { get; internal set; }

        /// <summary>A business stands here (spec 016): the acre is drawn as its work yard, not a field.</summary>
        public bool Business { get; internal set; }
        public int X { get; internal set; }
        public int Y { get; internal set; }

        /// <summary>The acre is in the ring or the hills and is closed (spec 025 §3.4): drawn dim, never selectable.</summary>
        public bool Locked { get; internal set; }

        /// <summary>A lane acre whose section the treasury has built (spec 025 §3.4).</summary>
        public bool LaneBuilt { get; internal set; }

        /// <summary>The ring's land for sale (spec 025 §3.4): meadow, drawn with at most a bush so the ring adds few sprites.</summary>
        public bool Meadow { get; internal set; }
        public TileKind Kind { get; internal set; }
        public string SoilId { get; internal set; }
        public int ParcelId { get; internal set; }

        /// <summary>The parcel's id in the content (<c>w1</c>), for buying it.</summary>
        public string ParcelKey { get; internal set; }
        public bool Protected { get; internal set; }

        /// <summary>The crop's id when something grows or waits here, else null.</summary>
        public string CropId { get; internal set; }
        public CropStage Stage { get; internal set; }

        /// <summary>A fodder field cut this morning, drawn half cut till <see cref="MapView.FodderCutUntilHour"/> (spec 032 §3.7).</summary>
        public bool FodderCut { get; internal set; }

        /// <summary>0..1 through the growth; 1 once ready.</summary>
        public float Progress { get; internal set; }

        /// <summary>The well acres show a bucket marker (ADR 0032), until the pump waters them.</summary>
        public bool WellAcre { get; internal set; }

        /// <summary>The pump or the borewell waters the acre: a cement outlet at its back corner (spec 013 §3.1).</summary>
        public bool Pumped { get; internal set; }

        /// <summary>The acre's canal channel carries no water for you now (the canal closed, its fee unpaid, or cut off): drawn dry.</summary>
        public bool ChannelDry { get; internal set; }

        /// <summary>An outbreak was found on the growing crop and it isn't sprayed yet: the field shows a pest marker.</summary>
        public bool PestWarning { get; internal set; }

        /// <summary>The first tile of an unowned parcel next to the founder's land: it shows a "for sale" sign.</summary>
        public bool ForSaleSign { get; internal set; }

        /// <summary>A free estate plot's sign, on its first acre (spec 036 §3.5).</summary>
        public bool PlotSign { get; internal set; }

        /// <summary>The picture of the highway junction that stands on this acre once it is built (spec 040 §3.5), or null.</summary>
        public string Landmark { get; internal set; }

        /// <summary>The first tile of its parcel (an estate plot's sign stands there, spec 036 §3.1).</summary>
        public bool ParcelFirst { get; internal set; }

        /// <summary>Fertility 0..1, for the soil's shade of brown.</summary>
        public float Fertility { get; internal set; }

        /// <summary>A neighbour's field: the season's crop drawn half-grown, or null for fallow (spec 010 §3.7; no sim state).</summary>
        public string NeighbourCrop { get; internal set; }

        /// <summary>A neighbour's acre's look (ADR 0062); <see cref="NeighbourCrop"/> is set only for <see cref="NeighbourLand.Field"/>.</summary>
        public NeighbourLand Neighbour { get; internal set; }

        /// <summary>A stable draw 0..99 per acre, for where its props stand and which farmstead it is.</summary>
        public int Draw { get; internal set; }

        /// <summary>A tube-well room at the field's edge, or a haystack on fallow or ploughed land (neighbours' acres).</summary>
        public bool TubeWell { get; internal set; }
        public bool Haystack { get; internal set; }

        /// <summary>A road acre's arms, to every road beside it and off the map's edge, as its picture is named: 1 = x+1, 2 = x−1, 4 = y−1, 8 = y+1.</summary>
        public int RoadLinks { get; internal set; }

        /// <summary>The district road on the south edge is drawn paved once the link road is built (spec 023 §3.3); lanes stay dirt.</summary>
        public bool Paved { get; internal set; }

        /// <summary>A named road's surface (spec 039 §3.3): 0 dirt or gravel, 1 paved, 2 worn, 3 potholed (a road or a lane acre).</summary>
        public int Surface { get; internal set; }

        /// <summary>The road is an avenue (spec 053 §3.6): wider, with a planted strip and lamps.</summary>
        public bool Avenue { get; internal set; }

        /// <summary>The place on a village tile (<c>house</c>, <c>temple</c>, …), else null (spec 010 §3.3).</summary>
        public string Place { get; internal set; }

        /// <summary>Which look of its place: houses come in two (by tile).</summary>
        public int Variant { get; internal set; }

        /// <summary>The village place's id (content), for its hand-placed layout (ADR 0061).</summary>
        public string PlaceId { get; internal set; }
    }

    /// <summary>What a neighbour's acre looks like (ADR 0062): presentation only, fixed by its soil, fertility and a seeded draw.</summary>
    public enum NeighbourLand
    {
        /// <summary>The season's crop (<see cref="TileVm.NeighbourCrop"/>) on tilled soil.</summary>
        Field = 0,

        /// <summary>Ploughed, waiting for the next sowing.</summary>
        Ploughed = 1,
        Fallow = 2,

        /// <summary>Poor, sandy land gone to scrub, with a babul.</summary>
        Scrub = 3,

        /// <summary>A mango grove.</summary>
        Grove = 4,

        /// <summary>A neighbour's home among the fields: only on acres not for sale (ADR 0062 §2).</summary>
        Farmstead = 5,
    }

    public enum TreeStage
    {
        Empty = 0,
        Sapling = 1,
        Young = 2,
        Mature = 3,
        Ripe = 4,
        Spoiling = 5,
    }

    public sealed class SlotVm
    {
        public long Id { get; internal set; }
        public int TileId { get; internal set; }
        public bool Yard { get; internal set; }

        /// <summary>On the player's land: an empty slot there is drawn as a planting spot and can be tapped.</summary>
        public bool Owned { get; internal set; }

        /// <summary>Which of the tile's slots this is (0, 1, ...), so the sprites sit at different corners.</summary>
        public int Index { get; internal set; }
        public string TreeId { get; internal set; }
        public TreeStage Stage { get; internal set; }
    }

    /// <summary>A whole-acre orchard (spec 013 §3.3, ADR 0090): its tree and stage, drawn as a grid of trees over the acre.</summary>
    public sealed class OrchardVm
    {
        public int TileId { get; internal set; }
        public string TreeId { get; internal set; }

        /// <summary>Sapling, Young, Mature, Ripe or Spoiling, as an edge tree's.</summary>
        public TreeStage Stage { get; internal set; }
    }

    public sealed class BedVm
    {
        public long Id { get; internal set; }
        public string CropId { get; internal set; }

        /// <summary>None when empty, Growing1..3, Ready or Spoiling (the same stages as a field).</summary>
        public CropStage Stage { get; internal set; }
        public bool Rested { get; internal set; }
    }

    /// <summary>A shop-house's ground floor (spec 037 §3.5): not one, or its shutter down or up.</summary>
    public enum ShopShutter { None = 0, Shut = 1, Open = 2 }

    public sealed class BuildingVm
    {
        public long Id { get; internal set; }
        public string DefId { get; internal set; }
        public int TileId { get; internal set; }

        /// <summary>A family house made pucca (US-152), or one being made so (drawn with its scaffolding).</summary>
        public bool Pucca { get; internal set; }
        public bool Upgrading { get; internal set; }

        /// <summary>A pucca house let by the floor (US-303): its own picture.</summary>
        public bool Flats { get; internal set; }

        /// <summary>The acre's one big building (US-345); and while one goes up, its site on the acre's first house and nothing on the second.</summary>
        public bool Big { get; internal set; }
        public bool BigSite { get; internal set; }
        public bool Hidden { get; internal set; }

        /// <summary>A shop-house: its own picture, the shutter up while its shop trades (your shop's hours, or a let shop's 8:00 to 20:00).</summary>
        public ShopShutter Shop { get; internal set; }

        /// <summary>A house Build to sell is holding for a family (US-305): a For sale sign stands in front of it.</summary>
        public bool ForSale { get; internal set; }
    }

    /// <summary>A burning building or business (spec 027 §3.4): the acre it stands on and which of the two it is, so the flames are drawn on it, for the days it is shut (US-154.T7).</summary>
    public sealed class FireVm
    {
        public int TileId { get; internal set; }

        /// <summary>The burning house's building id, or 0.</summary>
        public long BuildingId { get; internal set; }

        /// <summary>The burning business's id, or 0.</summary>
        public long BusinessId { get; internal set; }

        /// <summary>One key for the fire: the building's id, or the business's id negated.</summary>
        public long Key { get { return BuildingId != 0 ? BuildingId : -BusinessId; } }
    }

    /// <summary>A hand's hut being built (spec 006 §3.4): drawn as its building stage on the acre's edge.</summary>
    public sealed class ConstructionVm
    {
        public long Id { get; internal set; }
        public int TileId { get; internal set; }

        /// <summary>0 at the start, 1 when done.</summary>
        public float Progress { get; internal set; }

        /// <summary>A big building going up on an empty acre (US-345): its own site, in the acre's middle.</summary>
        public bool Big { get; internal set; }
    }

    public enum PersonKind
    {
        Founder = 0,
        Hand = 1,
        Labourer = 2,

        /// <summary>One of your people at home in a family house by day (spec 014, US-212): <see cref="PersonVm.Look"/> is their sprite.</summary>
        Citizen = 3,

        /// <summary>Someone from the area waiting with their grain at your mill (spec 016 §7): <see cref="PersonVm.HomeHut"/> is the business, the key ends with their place in the queue.</summary>
        Customer = 4,

        /// <summary>A business's hired worker while it's open (spec 016 AC-16): <see cref="PersonVm.Look"/> is a townsperson's sprite, null for someone from outside.</summary>
        Worker = 5,

        /// <summary>A pupil (or the teacher) in the school's yard in school hours (spec 018, US-131): <see cref="PersonVm.Spot"/> is their place there; home is their house.</summary>
        Pupil = 6,
    }

    /// <summary>A business on the map (spec 016 §7): its type, being built or open, and working now.</summary>
    public sealed class BusinessVm
    {
        public long Id { get; internal set; }
        public int TileId { get; internal set; }
        public string TypeId { get; internal set; }
        public bool Building { get; internal set; }
        public bool Working { get; internal set; }

        /// <summary>A shop's pitch in the square (0-based, spec 017 §3.4), or −1 on its acre.</summary>
        public int Pitch { get; internal set; } = -1;

        /// <summary>The second acre of a business on two (spec 050 G8), or −1; <see cref="AlongY"/>: they lie one behind the other down the map's rows.</summary>
        public int SecondTile { get; internal set; } = -1;
        public bool AlongY { get; internal set; }

        /// <summary>Its side of an acre two small shops share (ADR 0387), or −1 when it has the acre to itself.</summary>
        public int Side { get; internal set; } = -1;

        /// <summary>In a shop-house (spec 037 §3.5): the house's picture shows it, so it has none of its own.</summary>
        public bool InShopHouse { get; internal set; }

        /// <summary>
        /// Its picture (spec 032 §3.11): on your acre its front view, half built while it is being built; on the square that pitch's own,
        /// one set-up picture for any shop while it is being built. Nothing unfinished looks finished.
        /// </summary>
        public string Picture { get { return Pitch >= 0 ? (Building ? "pitch_building_" : TypeId + "_pitch_") + (Pitch + 1) : TypeId + (TypeId == "truck_company" || TypeId == "bus_company" ? "" : MillSheets.PictureSuffix(Size)) + (Building ? "_building" : "") + (AlongY ? "_e" : "_s"); } }

        /// <summary>A crewed business's size (the mill's small, medium or large; 0 for the rest): the picture follows it.</summary>
        public int Size { get; internal set; }

        /// <summary>The smoke drawn over its chimney now, or null (spec 032 §3.11): never part of the building's own picture.</summary>
        public string Smoke { get; internal set; }
    }

    /// <summary>
    /// Someone on the map (ADR 0039 §8; presentation only, never state): where they stand and whether they just went there to
    /// work an order (the presenter walks them over). Key is stable across refreshes ("founder", "hand:3", "labourer:5").
    /// </summary>
    public sealed class PersonVm
    {
        public string Key { get; internal set; }
        public PersonKind Kind { get; internal set; }
        public bool Female { get; internal set; }
        public int TileId { get; internal set; }

        /// <summary>A hand who carried out an order this hour: walks to the tile rather than appearing there.</summary>
        public bool Working { get; internal set; }

        /// <summary>
        /// The fields (or tree tiles) with work for them now, in the order to visit them (ADR 0040): the presenter walks them round,
        /// working a while on each. Empty: nothing to do, so they go home.
        /// </summary>
        public List<int> Patrol { get; } = new List<int>();

        /// <summary>Where home is: a tile, and the hut or family house they go home to (a building id, else 0).</summary>
        public int HomeTile { get; internal set; }
        public long HomeHut { get; internal set; }

        /// <summary>The business a <see cref="PersonKind.Worker"/> works at (else 0): they stay at that one's counter or yard and never take up a hoe.</summary>
        public long Business { get; internal set; }

        /// <summary>A citizen's sprite kind (town_m, town_f, boy, girl, elder_m, elder_f), else null.</summary>
        public string Look { get; internal set; }

        /// <summary>A pupil's place in the school's yard (0 to <see cref="MapView.PupilsDrawn"/>, the teacher last), or a reveller's place in the festival's crowd.</summary>
        public int Spot { get; internal set; }

        /// <summary>At the festival (spec 026 §3.1): on its day nobody works, and everyone is at the venue (<see cref="TileId"/>), at <see cref="Spot"/> in its crowd.</summary>
        public bool Festival { get; internal set; }

        /// <summary>That crowd is before the council hall's steps: voters and protesters (its building fills its plot, so nobody stands on it).</summary>
        public bool AtHall { get; internal set; }

        /// <summary>A labourer from outside sheltering by your home from a storm or the heat (spec 034 §3.4), at <see cref="Spot"/> in the row.</summary>
        public bool Sheltering { get; internal set; }

        /// <summary>A walk this hour to the well or the shop and back (spec 034 §3.4): its acre, else −1; <see cref="ErrandWell"/> when it's a well.</summary>
        public int ErrandTile { get; internal set; } = -1;
        public bool ErrandWell { get; internal set; }

        /// <summary>The hour of the errand (seconds since the start), so it is walked once.</summary>
        public long ErrandAt { get; internal set; }
    }

    /// <summary>Everything the map draws, built from the state: tiles, tree slots, garden beds and buildings (spec 008 §3.4).</summary>
    /// <summary>What the cattle acre shows (ADR 0064): its shed, its stocks as heights, and each animal's place and pose.</summary>
    public sealed class CattleAcreVm
    {
        public int TileId { get; internal set; }

        /// <summary>Before the Hamlet: the padlock sign, no shed.</summary>
        public bool Locked { get; internal set; }

        /// <summary>0 no shed, 1 being built, 2 built.</summary>
        public int Shed { get; internal set; }

        /// <summary>The straw stack: 0 empty, 1 low, 2 mid, 3 high, by how full it is.</summary>
        public int Straw { get; internal set; }

        /// <summary>The compost pit: 0 empty, 1 half, 2 full.</summary>
        public int Compost { get; internal set; }

        /// <summary>The silage pit beside the straw stack is built (US-255, ADR 0136).</summary>
        public bool Silage { get; internal set; }
        public List<AnimalVm> Animals { get; } = new List<AnimalVm>();
    }

    public sealed class AnimalVm
    {
        public long Id { get; internal set; }
        public string Kind { get; internal set; }

        /// <summary>stand, eat or lie.</summary>
        public string Pose { get; internal set; }

        /// <summary>Her place on the acre, 0–3 (place 0 is the neem's shade, with no manger).</summary>
        public int Place { get; internal set; }

        /// <summary>A growing heifer, drawn at 70% (ADR 0135).</summary>
        public bool Young { get; internal set; }

        /// <summary>In the shed (spec 034 §3.4): lying in its open bay 0 or 1; −1 out on the acre.</summary>
        public int Bay { get; internal set; } = -1;
    }

    /// <summary>A machine on the map (ADR 0088): at work on a field by day, or the tractor parked on the farm lane.</summary>
    public sealed class MachineVm
    {
        /// <summary>The sprite: plough_team, tractor_cultivator, or tractor_trolley parked.</summary>
        public string Sprite { get; internal set; }
        public int TileId { get; internal set; }
        public bool Parked { get; internal set; }

        /// <summary>
        /// The person picture drawn walking behind the machine (the ploughman, spec 032 §3.9), or null. A picture only: not one of your
        /// people. The working tractor's driver is in its own sprite.
        /// </summary>
        public string Operator { get; internal set; }

        /// <summary>Where it stands on its acre when parked, from the middle (the tempo beside the tractor): a fraction of the acre's width.</summary>
        public float ParkX { get; internal set; }
        public float ParkY { get; internal set; }
    }

    /// <summary>One public building on the map at its size: its picture, and the works beside it while the next step is built (scaffolding only where there is a wall).</summary>
    public readonly struct EnlargedVm
    {
        public readonly int Tile;
        public readonly string Picture;
        public readonly bool Works, Walled;

        public EnlargedVm(int tile, string picture, bool works, bool walled) { Tile = tile; Picture = picture; Works = works; Walled = walled; }
    }

    public sealed class MapVm
    {
        public int Width { get; internal set; }
        public int Height { get; internal set; }

        /// <summary>The paved link road is built: the district road's row (the last) is tar, here and past the map's edges (spec 023 §3.3).</summary>
        public bool RoadPaved { get; internal set; }

        /// <summary>A solar panel is fitted to the well's pump or to the borewell (US-257): drawn beside it.</summary>
        public bool SolarPump { get; internal set; }

        /// <summary>The founder's home as drawn: <c>hut</c>, <c>home_{step}</c>, or the next step's <c>_building</c> site (spec 034 §3.3, US-290).</summary>
        public string HomePicture { get; internal set; } = "hut";
        public bool SolarBorewell { get; internal set; }

        /// <summary>The ring is open (the Township, spec 025 §3.4) and the 16 × 12 map's place in the grid: the camera stays inside it until then.</summary>
        public bool RingOpen { get; internal set; }

        /// <summary>The Town ring is open (the Town, spec 036 §3.1): the camera reaches the whole 32 × 24 map; before it, the 24 × 18 map (<see cref="RingOneLeft"/>…).</summary>
        public bool TownOpen { get; internal set; }

        /// <summary>The 24 × 18 map's rectangle in the grid (inclusive), or the whole grid when the map has no Town ring.</summary>
        public int RingOneLeft { get; internal set; }
        public int RingOneTop { get; internal set; }
        public int RingOneRight { get; internal set; }
        public int RingOneBottom { get; internal set; }

        /// <summary>The row the highway runs along (spec 036 §3.1): the valley's edge road runs on from it past the map's ends.</summary>
        public int HighwayRow { get; internal set; }

        /// <summary>The map has the Town ring (spec 036 §3.1): the river runs inside it and the far bank lies past its first row.</summary>
        public bool TownRingMap { get; internal set; }
        public int LegacyX { get; internal set; }
        public int LegacyY { get; internal set; }
        public int LegacyW { get; internal set; }
        public int LegacyH { get; internal set; }
        public List<TileVm> Tiles { get; } = new List<TileVm>();

        private TileVm[] _grid;

        /// <summary>The acre at a place on the grid, or null off the map. Tile ids are stable and no longer <c>y × width + x</c> (ADR 0125).</summary>
        public TileVm At(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
            if (_grid == null) { _grid = new TileVm[Width * Height]; foreach (TileVm t in Tiles) _grid[t.Y * Width + t.X] = t; }
            return _grid[y * Width + x];
        }
        public List<SlotVm> Slots { get; } = new List<SlotVm>();
        public List<OrchardVm> Orchards { get; } = new List<OrchardVm>();
        public List<BedVm> Beds { get; } = new List<BedVm>();
        public List<BuildingVm> Buildings { get; } = new List<BuildingVm>();

        /// <summary>The buildings a fire has shut now (spec 027 §3.4).</summary>
        public List<FireVm> Fires { get; } = new List<FireVm>();
        public List<ConstructionVm> Constructions { get; } = new List<ConstructionVm>();

        /// <summary>Family houses being built (spec 014), each with its progress.</summary>
        public List<ConstructionVm> HouseSites { get; } = new List<ConstructionVm>();

        /// <summary>Businesses being built or open (spec 016), in id order.</summary>
        public List<BusinessVm> Businesses { get; } = new List<BusinessVm>();

        /// <summary>The street lamps (ADR 0388).</summary>
        public List<LampVm> Lamps { get; } = new List<LampVm>();

        /// <summary>The school plot (spec 018), or −1; its stage: 0 the empty plot, 1 being built, 2 open.</summary>
        public int SchoolTile { get; internal set; } = -1;
        public int SchoolStage { get; internal set; }

        /// <summary>The clinic's and the doctor's quarters' plots (spec 023 §3.1, from the Village), or −1; their stage: 0 the empty plot, 1 being built, 2 standing.</summary>
        public int ClinicTile { get; internal set; } = -1;
        public int ClinicStage { get; internal set; }

        /// <summary>The solar park's acres, west to east (from the Town), and its stage: the plot's sign, the works, the park (spec 049 §3.4).</summary>
        public IReadOnlyList<int> SolarTiles { get; internal set; }
        public int SolarStage { get; internal set; }

        /// <summary>The college's and the hospital's two acres each, west to east (from the Town), and their stage as the park's (spec 049 §3.2, §3.3).</summary>
        public IReadOnlyList<int> CollegeTiles { get; internal set; }

        /// <summary>The town's plot for a mall while none stands on it (spec 051 §3.1), or null.</summary>
        public IReadOnlyList<int> MallPlot { get; internal set; }

        /// <summary>The town's plot for an IT firm while none stands on it (spec 051 §3.5), or null.</summary>
        public IReadOnlyList<int> ItPlot { get; internal set; }

        /// <summary>The same for the export house (spec 052 §3.1), or null.</summary>
        public IReadOnlyList<int> ExportPlot { get; internal set; }
        public int CollegeStage { get; internal set; }
        public IReadOnlyList<int> HospitalTiles { get; internal set; }
        public int HospitalStage { get; internal set; }

        /// <summary>The standing public buildings that can be enlarged (spec 047 §3.5): the picture of each at its size, and whether the next step is being built.</summary>
        public List<EnlargedVm> Enlarged { get; } = new List<EnlargedVm>();
        public int QuartersTile { get; internal set; } = -1;
        public int QuartersStage { get; internal set; }

        /// <summary>The secondary school on the spare plot (spec 036 §3.6, from the Township), or −1; its stage: 0 the plot with its sign, 1 being built, 2 open.</summary>
        public int SecondaryTile { get; internal set; } = -1;
        public int SecondaryStage { get; internal set; }

        /// <summary>The police and fire stations' acres from the Town (else -1): 0 the empty plot, 1 the site, 2 the station.</summary>
        public int[] StationTile { get; } = { -1, -1 };
        public int[] StationStage { get; } = new int[2];

        /// <summary>The embankment from the Town (spec 043 §3.3): its plot (else -1), 0 the plot, 1 being built, 2 standing along <see cref="Banks"/>; the acres flood water stands on now.</summary>
        public int EmbankmentTile { get; internal set; } = -1;
        public int EmbankmentStage { get; internal set; }
        public List<int> Banks { get; } = new List<int>();
        public List<int> Flooded { get; } = new List<int>();

        /// <summary>The civic plots' tiles (watchman's post, hall, playground; spec 023 §3.7) and whether each stands (0 the empty plot, 2 built), in <c>CivicDef</c> order.</summary>
        public int[] CivicTile { get; internal set; } = { -1, -1, -1 };
        public int[] CivicStage { get; internal set; } = { 0, 0, 0 };

        /// <summary>The crossings where traffic police stand now (ADR 0381), each with an acre of the road they were posted on: by day, and in weather people go out in.</summary>
        public System.Collections.Generic.List<(int Tile, int Road)> TrafficPolice { get; } = new System.Collections.Generic.List<(int, int)>();

        /// <summary>The watchman's further posts (ADR 0380) by the road acre each stands beside: 1 being built, 2 standing.</summary>
        public System.Collections.Generic.Dictionary<int, int> WatchPosts { get; } = new System.Collections.Generic.Dictionary<int, int>();

        /// <summary>The utilities' plots (spec 025 §3.1, spec 042 §3.5) and their stage: 0 the plot, 1 being built, 2 standing, 3 switched off (the generator once the grid is in). The recycling yard has no plot of its own: it shows on the post's acre once started.</summary>
        public int[] UtilityTile { get; internal set; } = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public int[] UtilityStage { get; internal set; } = new int[Sim.Core.Definitions.UtilityDef.Count];

        /// <summary>The square's tile and its pitches (spec 017 §3.4): −1 and 0 in content without shops.</summary>
        public int SquareTile { get; internal set; } = -1;
        public int Pitches { get; internal set; }

        /// <summary>
        /// Newcomers (spec 017 §3.7, ADR 0095 §2) by pitch: the kind ("veg", "chai", "sweets") on each pitch, or null; and the cart by the
        /// square on <see cref="CartTile"/>'s verge, or null.
        /// </summary>
        public string[] NewcomerOnPitch { get; internal set; } = new string[0];
        public string NewcomerCart { get; internal set; }
        public int CartTile { get; internal set; } = -1;
        public List<PersonVm> People { get; } = new List<PersonVm>();
        public long SimTime { get; internal set; }
        public int Season { get; internal set; }
        public long SecondOfDay { get; internal set; }

        /// <summary>The weather the map shows (the dev picker's, else the sim's): who is outside follows it (spec 034 §3.4).</summary>
        public string Weather { get; internal set; }

        public int Hour { get { return (int)(SecondOfDay / 3600); } }

        /// <summary>Hours since the game began: picks who is out this hour (spec 034 §3.4).</summary>
        public long HourStamp { get { return SimTime / 3600; } }

        /// <summary>Rain, a storm, the heat's midday or a frost morning keeps people in: whoever is at a building goes in where they stand (spec 034 §3.4).</summary>
        public bool WeatherKeepsIn { get; internal set; }

        /// <summary>Where the camera opens: the middle of the yard, in tile coordinates (spec 010 §3.5).</summary>
        public float HomeX { get; internal set; }
        public float HomeY { get; internal set; }

        /// <summary>
        /// The trader's truck (spec 011 §7): its road from the district road's east end up to the stop by the labour quarters (tile
        /// ids, the stop last), whether it is here, and the supermarket's van at the stop while today's orders are open.
        /// </summary>
        public List<int> TruckRoute { get; } = new List<int>();
        public bool TruckHere { get; internal set; }
        public bool VanHere { get; internal set; }

        /// <summary>Your buses on the roads they serve (spec 039 §3.6): one a bus while it runs, by two acres of its road; it drives up and down there (US-367).</summary>
        public List<(int From, int To)> Buses { get; } = new List<(int From, int To)>();

        /// <summary>What the moving traffic goes by (US-367, ADR 0382): how much of it, each road's word, and whose visitors drive in.</summary>
        public TrafficVm Traffic { get; } = new TrafficVm();

        /// <summary>The cattle acre, or null when the map has none.</summary>
        public CattleAcreVm Cattle { get; internal set; }

        /// <summary>The second cattle acre on a field of yours (ADR 0088), or null without a second shed.</summary>
        public CattleAcreVm SecondCattle { get; internal set; }

        /// <summary>Machines at work or parked (ADR 0088).</summary>
        public List<MachineVm> Machines { get; } = new List<MachineVm>();

        /// <summary>The minor canal (ADR 0087 §2): along the edge below <see cref="CanalRow"/> from column <see cref="CanalFrom"/> to <see cref="CanalTo"/>; row −1 without one.</summary>
        public int CanalRow { get; internal set; } = -1;
        public int CanalFrom { get; internal set; }
        public int CanalTo { get; internal set; }

        /// <summary>The canal is closed for repairs this season: drawn dry (owner, 2026-11-04).</summary>
        public bool CanalDry { get; internal set; }
    }

    public static class MapView
    {
        /// <summary>
        /// The truck's road: a breadth-first search over road acres from the stop (the road acre beside the labour quarters) to the
        /// road's end on the map's east edge (or any edge), neighbours in a fixed order so it is the same every time.
        /// </summary>
        private static void TruckRoute(MapVm map)
        {
            int w = map.Width, h = map.Height;
            bool Road(int x, int y) { TileVm a = map.At(x, y); return a != null && a.Kind == TileKind.Road; }
            int stop = -1;
            foreach (TileVm t in map.Tiles)
            {
                if (t.Kind != TileKind.Quarters) continue;
                foreach (int[] d in new[] { new[] { 0, 1 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { -1, 0 } })
                    if (stop < 0 && Road(t.X + d[0], t.Y + d[1])) stop = (t.Y + d[1]) * w + t.X + d[0];
            }
            if (stop < 0) return;
            var parent = new int[w * h];
            for (int i = 0; i < parent.Length; i++) parent[i] = -2;
            var queue = new Queue<int>();
            queue.Enqueue(stop);
            parent[stop] = -1;
            int entry = -1, edge = -1;
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                int cx = c % w, cy = c / w;
                if (cx == w - 1 && entry < 0) entry = c;
                if ((cx == 0 || cy == 0 || cx == w - 1 || cy == h - 1) && edge < 0 && c != stop) edge = c;
                foreach (int[] d in new[] { new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 }, new[] { 0, -1 } })
                {
                    int nx = cx + d[0], ny = cy + d[1];
                    if (!Road(nx, ny) || parent[ny * w + nx] != -2) continue;
                    parent[ny * w + nx] = c;
                    queue.Enqueue(ny * w + nx);
                }
            }
            if (entry < 0) entry = edge;
            for (int c = entry; c >= 0; c = parent[c]) map.TruckRoute.Add(map.At(c % w, c / w).Id); // grid places here, tile ids in the list
        }

        private static ShopShutter Shutter(Simulation sim, Building b)
        {
            if (!b.Pucca || b.Layout != HouseLayout.ShopHouse) return ShopShutter.None;
            int hour = (int)(sim.State.Clock.SimTime % 86_400 / 3600);
            Sim.Core.Business.Business mine = Sim.Core.Town.ShopHouseRules.ShopOf(sim, b);
            bool open = mine != null ? mine.Status == Sim.Core.Business.BusinessStatus.Open && hour >= mine.OpenHour && hour < mine.CloseHour
                : Sim.Core.Town.ShopHouseRules.IsLet(b) && hour >= 8 && hour < 20;
            return open ? ShopShutter.Open : ShopShutter.Shut;
        }

        public static MapVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            LandState land = sim.State.Land;
            long now = ctx.Now;
            long grace = defs.Farm.Farm.ReadyGraceSeconds;
            var map = new MapVm
            {
                Width = defs.Map.Width, Height = defs.Map.Height, SimTime = now,
                Season = (int)Sim.Core.Time.Calendar.SeasonAt(now, sim.Clock), SecondOfDay = now % 86400, Weather = ctx.WeatherShown ?? sim.CurrentWeather.Id, RoadPaved = Sim.Core.Town.RoadRules.IsBuilt(sim), SolarPump = sim.State.Irrigation != null && sim.State.Irrigation.PumpSolar > 0, HomePicture = HomeView.Picture(sim), SolarBorewell = sim.State.Irrigation != null && sim.State.Irrigation.BorewellSolar > 0,
                RingOpen = defs.Map.LegacyTiles == 0 || Sim.Core.Town.TownshipRules.Reached(sim),
                TownOpen = defs.Map.RingTwoFromId == 0 || Sim.Core.Town.TownshipRules.TownReached(sim),
                RingOneLeft = defs.Map.RingTwoFromId == 0 ? 0 : defs.Map.RingOne.Left, RingOneTop = defs.Map.RingTwoFromId == 0 ? 0 : defs.Map.RingOne.Top,
                RingOneRight = defs.Map.RingTwoFromId == 0 ? defs.Map.Width - 1 : defs.Map.RingOne.Right, RingOneBottom = defs.Map.RingTwoFromId == 0 ? defs.Map.Height - 1 : defs.Map.RingOne.Bottom,
                HighwayRow = HighwayRowOf(defs.Map), TownRingMap = defs.Map.RingTwoFromId != 0,
                LegacyX = defs.Map.LegacyTiles == 0 ? 0 : defs.Map.X(0), LegacyY = defs.Map.LegacyTiles == 0 ? 0 : defs.Map.Y(0),
                LegacyW = defs.Map.LegacyTiles == 0 ? defs.Map.Width : defs.Map.LegacyWidth, LegacyH = defs.Map.LegacyTiles == 0 ? defs.Map.Height : defs.Map.LegacyTiles / defs.Map.LegacyWidth,
            };

            var places = new Dictionary<int, string>();
            var placeIds = new Dictionary<int, string>();
            foreach (PlaceDef p in defs.Map.Places) { places[p.Tile] = p.Kind; placeIds[p.Tile] = p.Id; }
            int yards = 0, secondShed = Sim.Core.Livestock.LivestockRules.SecondShedTile(sim);
            foreach (Tile t in land.Tiles)
            {
                Parcel parcel = land.Parcels[t.ParcelId];
                ParcelDef pdef = defs.Map.Parcels[t.ParcelId];
                var vm = new TileVm
                {
                    Id = t.Id, X = defs.Map.X(t.Id), Y = defs.Map.Y(t.Id), Locked = LandRules.Locked(sim, t.ParcelId), ParcelFirst = pdef.Tiles[0] == t.Id,
                    Kind = t.Id == secondShed ? TileKind.Cattle : Kind(t.Terrain, parcel.Owned), // the second cattle acre (ADR 0088)
                    SoilId = defs.Soils[t.Soil].Id, ParcelId = t.ParcelId, ParcelKey = defs.Map.Parcels[t.ParcelId].Id, Protected = parcel.Protected,
                    WellAcre = LandSystem.IsWellTile(defs, t.Id) && !IrrigationRules.Pumped(sim, t.Id), Pumped = IrrigationRules.Pumped(sim, t.Id), Fertility = t.Fertility.Raw / (100f * (1L << Sim.Core.Maths.Fixed.FractionBits)),
                };
                // Every neighbour's parcel for sale shows its sign (spec 010 §3.7); a parcel not for sale grows the season's crop.
                if (!parcel.Owned && !parcel.BuilderOwned && pdef.ForSale && !vm.Locked && pdef.Tiles[0] == t.Id) vm.ForSaleSign = true;
                if (pdef.Estate && !vm.Locked && !parcel.Owned && parcel.EstateLease == 0 && pdef.Tiles[0] == t.Id) vm.PlotSign = true;
                if (Sim.Core.Town.HighwayRules.IsBuilt(sim)) vm.Landmark = t.Id == Sim.Core.Town.HighwayRules.Def(sim).Tile ? "highway_gantry" : t.Id == Sim.Core.Town.HighwayRules.Def(sim).TerminalTile ? "highway_terminal" : null;
                if (t.Terrain == Terrain.Lane) { vm.LaneBuilt = Sim.Core.Town.LaneRules.BuiltLane(sim, t.Id); vm.Surface = Surface(sim, t.Id); vm.Paved = vm.Surface == 1; }
                if (vm.Kind == TileKind.Unowned && vm.Locked) { vm.Draw = Draw(vm.Id); vm.Neighbour = NeighbourLand.Scrub; } // closed land is plain scrub (spec 025 §3.4)
                else if (vm.Kind == TileKind.Unowned && pdef.Opens != null)
                {
                    // The ring's land for sale is meadow, not a neighbour's field (preview 1): grass, a bush here and there, never a crop.
                    vm.Draw = Draw(vm.Id);
                    vm.Neighbour = NeighbourLand.Fallow;
                    vm.Meadow = true;
                }
                else if (vm.Kind == TileKind.Unowned) Neighbour(vm, defs.Map, t.ParcelId, !pdef.ForSale, map.Season);
                if (parcel.BuilderOwned) { vm.Neighbour = NeighbourLand.Fallow; vm.NeighbourCrop = null; vm.TubeWell = false; vm.Haystack = false; } // builders' homes stand on bare ground (spec 024 §3.3)
                if (vm.Kind == TileKind.Road || vm.Kind == TileKind.Lane) vm.Avenue = Sim.Core.Town.RoadWayRules.OfTile(sim, t.Id) is int way && way >= 0 && Sim.Core.Town.RoadWayRules.Of(sim, way).Avenue;
                if (IsRoad(sim, t.Id)) vm.RoadLinks = RoadLinks(sim, defs.Map, t.Id);
                if (vm.Kind == TileKind.Road) { vm.Surface = Surface(sim, t.Id); vm.Paved = vm.Surface == 1 || (vm.Surface == 0 && map.RoadPaved && Sim.Core.People.LeaseRules.IsDistrictRoad(sim, t.Id) && !Sim.Core.Town.RoadWayRules.On(sim)); }
                if (places.TryGetValue(t.Id, out string place)) { vm.Place = place; vm.PlaceId = placeIds[t.Id]; vm.Variant = (vm.X + vm.Y) % 2; }
                if (vm.Kind == TileKind.Yard) { map.HomeX += vm.X; map.HomeY += vm.Y; yards++; }
                Crop crop = sim.State.Farm.CropOn(t.Id);
                if (crop != null)
                {
                    vm.PestWarning = crop.State == CropState.Growing && crop.Outbreak != Outbreak.None && crop.Spray == SprayState.None;
                    vm.CropId = defs.Farm.Crops[crop.Def].Id;
                    long span = crop.ReadyAt - crop.SownAt;
                    vm.Progress = crop.State == CropState.Ready || span <= 0 ? 1f : Clamp01((now - crop.SownAt) / (float)span);
                    vm.Stage = crop.State == CropState.Ready ? (now > crop.ReadyAt + grace ? CropStage.Spoiling : CropStage.Ready) : GrowingStage(vm.Progress);
                    CropDef cropDef = defs.Farm.Crops[crop.Def];
                    long firstCut = crop.SownAt + cropDef.GrowthSeconds;
                    if (cropDef.Fodder && crop.State == CropState.Growing && now >= firstCut)
                    {
                        vm.Stage = CropStage.Growing3; // once cutting starts it stands tall, whatever its stand's progress
                        // LastCut moves at every morning pass, so it is a real cut only after the first is due and in a cut season.
                        vm.FodderCut = crop.LastCut > firstCut && crop.LastCut / 86400 == now / 86400 && now % 86400 < FodderCutUntilHour * 3600L
                            && cropDef.CutSeasons[(int)Sim.Core.Time.Calendar.SeasonAt(crop.LastCut - 1, sim.Clock)];
                    }
                }
                map.Tiles.Add(vm);
            }

            Sim.Core.Business.Business bus = Sim.Core.Business.BusRules.Of(sim);
            if (Sim.Core.Business.BusRules.Working(sim, bus))
            {
                var roads = Sim.Core.Town.RoadWayRules.Def(sim).Roads;
                int buses = Sim.Core.Business.BusRules.Buses(sim, bus);
                for (int i = 0; i < roads.Count && map.Buses.Count < buses; i++)
                    if (Sim.Core.Business.BusRules.Has(bus.Bus.Roads, i) && roads[i].Tiles.Count > 1)
                        map.Buses.Add((roads[i].Tiles[roads[i].Tiles.Count / 2 - 1], roads[i].Tiles[roads[i].Tiles.Count / 2]));
            }

            if (defs.Market.Truck != null)
            {
                TruckRoute(map);
                map.TruckHere = sim.State.Market.TruckHere;
                map.VanHere = sim.State.Market.SupermarketOrders.Count > 0 && Sim.Core.Market.Supermarket.DeliveryOpen(sim);
            }

            var perTile = new Dictionary<int, int>();
            foreach (TreeSlot s in land.Slots)
            {
                perTile.TryGetValue(s.TileId, out int index);
                perTile[s.TileId] = index + 1;
                var vm = new SlotVm { Id = s.Id, TileId = s.TileId, Yard = s.Kind == SlotKind.Yard, Index = index, Stage = TreeStage.Empty,
                    Owned = land.Parcels[land.Tiles[s.TileId].ParcelId].Owned };
                Tree tree = sim.State.Farm.TreeIn(s.Id);
                if (tree != null)
                {
                    TreeDef def = defs.Farm.Trees[tree.Def];
                    vm.TreeId = def.Id;
                    long matures = tree.PlantedAt + def.GrowthSeconds;
                    vm.Stage = tree.State == TreeState.Growing ? (now - tree.PlantedAt < def.GrowthSeconds / 2 ? TreeStage.Sapling : TreeStage.Young)
                        : tree.RipeGrams > 0 ? (now > tree.RipeAt + grace ? TreeStage.Spoiling : TreeStage.Ripe) : TreeStage.Mature;
                    if (matures < 0) vm.Stage = TreeStage.Mature;
                }
                map.Slots.Add(vm);
            }
            if (sim.State.Orchards != null)
                foreach (Orchard o in sim.State.Orchards.Orchards)
                {
                    TreeDef def = defs.Farm.Trees[o.Def];
                    map.Orchards.Add(new OrchardVm { TileId = o.TileId, TreeId = def.Id,
                        Stage = o.State == TreeState.Growing ? (now - o.PlantedAt < def.GrowthSeconds / 2 ? TreeStage.Sapling : TreeStage.Young)
                            : o.RipeGrams > 0 ? (now > o.RipeAt + grace ? TreeStage.Spoiling : TreeStage.Ripe) : TreeStage.Mature });
                }

            foreach (GardenBed b in sim.State.Farm.Beds)
            {
                var vm = new BedVm { Id = b.Id, Stage = CropStage.None };
                if (b.State != BedState.Empty)
                {
                    GardenCropDef crop = defs.Farm.GardenCrops[b.Crop];
                    vm.CropId = crop.Id;
                    long span = crop.GrowthMinutes * 60L;
                    long started = b.ReadyAt - span;
                    vm.Stage = b.State == BedState.Ready ? (now > b.ReadyAt + grace ? CropStage.Spoiling : CropStage.Ready)
                        : GrowingStage(Clamp01((now - started) / (float)span));
                }
                vm.Rested = b.State == BedState.Empty && b.RemainingGrams <= 0;
                map.Beds.Add(vm);
            }

            if (IrrigationRules.On(sim))
            {
                CanalDef canal = IrrigationRules.Def(sim).Canal;
                map.CanalRow = canal.Row;
                map.CanalFrom = canal.FromColumn;
                map.CanalTo = canal.ToColumn;
                map.CanalDry = canal.DrySeasons[(int)Sim.Core.Time.Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock)];
                bool[] reached = IrrigationRules.Reached(sim);
                bool flowing = IrrigationRules.CanalFlowing(sim);
                foreach (TileVm t in map.Tiles) t.ChannelDry = IrrigationRules.Channelled(sim, t.Id) && !(flowing && reached[t.Id]);
            }
            if (yards > 0) { map.HomeX /= yards; map.HomeY /= yards; }

            foreach (Building b in land.Buildings)
                if (b.TileId >= 0 && !Sim.Core.Town.ClinicRules.IsQuarters(sim, b)) map.Buildings.Add(new BuildingVm { Id = b.Id, DefId = defs.Buildings[b.Def].Id, TileId = b.TileId, Pucca = b.Pucca, Flats = Sim.Core.Town.FlatRules.Divided(b), Big = b.Layout == HouseLayout.BigBuilding, Shop = Shutter(sim, b), Upgrading = Sim.Core.Town.UpgradeRules.Underway(sim, b.Id) != null, ForSale = b.ForSale }); // the godown is in the mandi town (ADR 0087)
            if (sim.State.Township != null)
                foreach (Sim.Core.Town.BuildProject rising in sim.State.Township.Projects)
                {
                    if (rising.Kind != UpgradeDef.Big || !rising.Upgrade || !rising.Working) continue; // the houses stand till the work starts
                    bool first = true;
                    foreach (BuildingVm b in map.Buildings)
                    {
                        if (b.TileId != rising.Tile || b.DefId != PopulationDefs.HouseId) continue;
                        b.BigSite = first;
                        b.Hidden = !first;
                        first = false;
                    }
                }
            int fireDef = Sim.Core.Town.EventRules.Def(sim)?.IndexOf(Sim.Core.Definitions.EventsDef.Fire) ?? -1;
            foreach (Sim.Core.Town.EventEffect fx in Sim.Core.Town.EventRules.State(sim)?.Effects ?? new List<Sim.Core.Town.EventEffect>())
                if (fx.Def != fireDef) continue; // a breakdown and a flood shut a place too, but nothing burns
                else if (fx.Kind == Sim.Core.Town.EventEffect.Shut && fx.Code == Sim.Core.Town.EventEffect.ShutBuilding && fx.Until > sim.State.Clock.SimTime)
                {
                    Building burning = land.FindBuilding(fx.Target);
                    if (burning != null && burning.TileId >= 0) map.Fires.Add(new FireVm { TileId = burning.TileId, BuildingId = burning.Id });
                }
                else if (fx.Kind == Sim.Core.Town.EventEffect.Shut && fx.Code == Sim.Core.Town.EventEffect.ShutBusiness && fx.Until > sim.State.Clock.SimTime)
                {
                    Sim.Core.Business.Business burningBusiness = sim.State.Businesses?.Businesses.Find(q => q.Id == fx.Target);
                    if (burningBusiness != null && burningBusiness.TileId >= 0) map.Fires.Add(new FireVm { TileId = burningBusiness.TileId, BusinessId = burningBusiness.Id });
                }
            map.WeatherKeepsIn = MapIndoors.Rain(map.Weather) || MapIndoors.WorkersIn(ctx.Ui.Indoors, map.Weather, map.Hour);
            PlaceTrafficPolice(sim, map); // ADR 0381
            AddSchool(ctx, map);
            AddClinic(ctx, map);
            AddEmbankment(ctx, map);
            AddHouses(ctx, map);
            AddBusinesses(ctx, map);
            AddPeople(ctx, map);
            FestivalCrowd(ctx, map);
            ProtestCrowd(ctx, map);
            bool animalsIn = MapIndoors.AnimalsIn(ctx.Ui.Indoors, map.Weather, map.Hour);
            map.Cattle = CattleAcre(sim, map.SecondOfDay, animalsIn);
            // Nobody works on a festival's day, nor in a storm, the heat's midday or a frost morning: the machines stay parked (spec 034 §3.4).
            bool ploughing = AddMachines(sim, map, FestivalHours(ctx, map) || MapIndoors.WorkersIn(ctx.Ui.Indoors, map.Weather, map.Hour));
            map.SecondCattle = SecondCattleAcre(sim, map.SecondOfDay, ploughing, animalsIn);
            MapLamps.Add(sim, map); // ADR 0388
            MapTraffic.Fill(sim, map); // ADR 0382: after the businesses, the buses and the crossings
            return map;
        }

        /// <summary>
        /// The cattle acre (ADR 0064). Animals take places 1, 2, 3, then the neem's shade (0), in id order. Poses: lying at night
        /// (20:00–6:00) and when ill, eating in the morning feed (6:00–9:00), then turn by turn every 3 hours so the yard moves.
        /// </summary>
        public static CattleAcreVm CattleAcre(Simulation sim, long secondOfDay, bool animalsIn = false)
        {
            GameDefs defs = sim.Config.Game;
            int tile = -1;
            for (int i = 0; i < sim.State.Land.Tiles.Count && tile < 0; i++) if (sim.State.Land.Tiles[i].Terrain == Terrain.Cattle) tile = i;
            if (tile < 0) return null;
            var vm = new CattleAcreVm { TileId = tile, Compost = Level(sim, GoodPlace.CompostPit, 2) };
            Sim.Core.Livestock.LivestockState s = sim.State.Livestock;
            if (s == null) return vm;
            vm.Locked = !Sim.Core.Livestock.LivestockRules.Unlocked(sim);
            vm.Shed = Sim.Core.Livestock.LivestockRules.Shed(sim) != null ? 2 : s.ShedReadyAt > 0 ? 1 : 0;
            if (vm.Shed == 2) vm.Straw = Level(sim, GoodPlace.StrawStack, 3);
            vm.Silage = vm.Shed == 2 && s.SilagePit;
            AddAnimals(sim, vm, 0, secondOfDay, animalsIn && vm.Shed == 2);
            return vm;
        }

        /// <summary>The second cattle acre (ADR 0088): its shed, the farm's straw stack (one store over both), and the animals in it.</summary>
        public static CattleAcreVm SecondCattleAcre(Simulation sim, long secondOfDay, bool ploughing = false, bool animalsIn = false)
        {
            int tile = Sim.Core.Livestock.LivestockRules.SecondShedTile(sim);
            if (tile < 0) return null;
            var vm = new CattleAcreVm { TileId = tile, Shed = Sim.Core.Livestock.LivestockRules.SecondShed(sim) != null ? 2 : 1 };
            if (vm.Shed == 2) vm.Straw = Level(sim, GoodPlace.StrawStack, 3);
            AddAnimals(sim, vm, 1, secondOfDay, animalsIn && vm.Shed == 2);
            if (ploughing) vm.Animals.RemoveAll(a => sim.Config.Game.Livestock.Animals[sim.Config.Game.Livestock.IndexOfAnimal(a.Kind)].Draught); // out at the plough
            return vm;
        }

        /// <summary>
        /// The machines (ADR 0088): by day (workFromHour–workToHour) each working machine of yours, or hired today, works the fields it
        /// covers that have a crop growing, a field an hour; at night, or with nothing growing, your tractor parks on the farm lane's
        /// acre with its trolley and the bullocks rest in their shed. Nobody works on a festival's day (ADR 0147), so no machine is out.
        /// Returns whether the ox plough is out at work.
        /// </summary>
        private static bool AddMachines(Simulation sim, MapVm map, bool festival)
        {
            if (!Sim.Core.Equipment.EquipmentRules.On(sim)) return false;
            EquipmentDefs defs = sim.Config.Game.Equipment;
            int hour = (int)(map.SecondOfDay / 3600);
            bool day = hour >= defs.WorkFromHour && hour < defs.WorkToHour, ploughing = false;
            int[] cover = Sim.Core.Equipment.EquipmentRules.Cover(sim);
            for (int k = 0; k < defs.Machines.Count; k++)
            {
                MachineDef d = defs.Machines[k];
                Sim.Core.Equipment.Machine m = Sim.Core.Equipment.EquipmentRules.OfKind(sim, k);
                if (d.IsTempo) // US-245: parked on the farm lane beside the tractor, away while a trip of its legs is on
                {
                    if (m != null && !(sim.State.Market.Trip != null && sim.State.Market.Trip.Legs > 0)) map.Machines.Add(new MachineVm { Sprite = "tempo", TileId = defs.ParkTile, Parked = true, ParkX = 0.22f, ParkY = 0.12f });
                    continue;
                }
                bool hired = Sim.Core.Equipment.EquipmentRules.Hired(sim, k);
                if (m == null && !hired) continue;
                var fields = new List<int>();
                for (int t = 0; t < cover.Length; t++)
                {
                    Crop c = cover[t] == k ? sim.State.Farm.CropOn(t) : null;
                    if (c != null && c.State == CropState.Growing) fields.Add(t);
                }
                if (day && !festival && fields.Count > 0)
                {
                    map.Machines.Add(new MachineVm { Sprite = d.Bullocks > 0 ? "plough_team" : "tractor_cultivator", TileId = fields[hour % fields.Count], Operator = d.Bullocks > 0 ? "person_hand_m" : null });
                    if (d.Bullocks > 0 && !hired) ploughing = true;
                }
                else if (m != null && d.Bullocks == 0) map.Machines.Add(new MachineVm { Sprite = "tractor_trolley", TileId = defs.ParkTile, Parked = true });
            }
            return ploughing;
        }

        /// <summary>
        /// A shed's animals take places 1, 2, 3, then 0, in id order. Poses: lying at night (20:00–6:00) and when ill, eating in the morning
        /// feed (6:00–9:00), then turn by turn every 3 hours so the yard moves.
        /// </summary>
        private static void AddAnimals(Simulation sim, CattleAcreVm vm, int shed, long secondOfDay, bool inShed)
        {
            int hour = (int)(secondOfDay / 3600);
            int n = 0;
            foreach (Sim.Core.Livestock.Animal a in sim.State.Livestock.Animals)
            {
                if (a.Shed != shed) continue;
                if (inShed) // spec 034 §3.4: one lies in each of the shed's two open bays, the others inside unseen
                {
                    if (n < 2) vm.Animals.Add(new AnimalVm { Id = a.Id, Kind = sim.Config.Game.Livestock.Animals[a.Kind].Id, Pose = "lie", Place = (n + 1) % 4, Bay = n, Young = a.Stage == Sim.Core.Livestock.AnimalStage.Heifer });
                    n++;
                    continue;
                }
                string pose = a.SickDays > 0 || hour >= 20 || hour < 6 ? "lie" : hour < 9 ? "eat" : new[] { "stand", "eat", "lie" }[(int)((a.Id + hour / 3) % 3)];
                vm.Animals.Add(new AnimalVm { Id = a.Id, Kind = sim.Config.Game.Livestock.Animals[a.Kind].Id, Pose = pose, Place = (n + 1) % 4, Young = a.Stage == Sim.Core.Livestock.AnimalStage.Heifer });
                n++;
            }
        }

        /// <summary>How full a place is in steps: 0 under 1% full, then 1..top in equal bands of what it holds.</summary>
        internal static int Level(Simulation sim, GoodPlace place, int top)
        {
            long cap = Sim.Core.Market.Store.CapacityGrams(sim, place);
            long used = Sim.Core.Market.Store.UsedGrams(sim, place);
            if (cap <= 0 || used * 100 < cap) return 0;
            return (int)System.Math.Min(top, 1 + used * top / cap);
        }

        /// <summary>The row of the first highway acre (the map's last row when it has none): the valley's edge road continues from it.</summary>
        private static int HighwayRowOf(MapDef map)
        {
            for (int i = 0; i < map.Tiles.Count; i++) if (map.Tiles[i].Terrain == Terrain.Highway) return map.Y(i);
            return map.Height - 1;
        }

        private static TileKind Kind(Terrain t, bool owned)
        {
            switch (t)
            {
                case Terrain.Road: return TileKind.Road;
                case Terrain.Village: return TileKind.Village;
                case Terrain.Commons: return TileKind.Commons;
                case Terrain.Bank: return TileKind.Bank;
                case Terrain.Hill: if (owned) break; return TileKind.Hill; // an acre you own is a field (spec 025 §3.5)
                case Terrain.River: return TileKind.River;
                case Terrain.Scrub: return TileKind.Scrub;
                case Terrain.Lane: return TileKind.Lane;
                case Terrain.Highway: return TileKind.Highway;
                case Terrain.Forest: return TileKind.Forest;
                case Terrain.Estate: return TileKind.Estate;
            }
            if (!owned) return TileKind.Unowned;
            return t == Terrain.Yard ? TileKind.Yard : t == Terrain.Quarters ? TileKind.Quarters : t == Terrain.Cattle ? TileKind.Cattle : TileKind.Farm;
        }

        /// <summary>A stable draw 0..99 for an acre (a multiplicative hash: no RNG, no state).</summary>
        public static int Draw(int tile)
        {
            uint h = (uint)(tile + 1) * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (int)(h % 100u);
        }

        /// <summary>
        /// A neighbour's acre (ADR 0062), from its soil, fertility and its draw: sandy land mostly scrub or fallow, weak land (fertility
        /// under 45) half sown, good loam and clay sown, with sugarcane and a mango grove here and there; mustard in a third of
        /// Winter's fields; good land between crops lies ploughed or fallow. Farmsteads only on acres not for sale, scattered so no two are side by side.
        /// </summary>
        public static NeighbourLand Look(int tile, int x, int y, int width, int height, string soil, float fertility, int parcel, bool notForSale, int season, out string crop)
        {
            int h = Draw(tile);
            crop = null;
            if (notForSale && LocalPeak(x, y, width, height)) return NeighbourLand.Farmstead;
            bool sandy = soil == "sandy", weak = fertility < 0.45f;
            if (sandy && h < 55 || !sandy && weak && h < 25) return NeighbourLand.Scrub;
            if (sandy && h < 80 || !sandy && weak && h < 50) return NeighbourLand.Fallow;
            if (!sandy && !weak && h < 7) return NeighbourLand.Grove;
            crop = !sandy && !weak && h < 17 ? "sugarcane" : season == 3 && h % 3 == 0 ? "mustard" : NeighbourCrop(soil, parcel, season);
            return crop != null ? NeighbourLand.Field : sandy || weak || h % 2 == 0 ? NeighbourLand.Fallow : NeighbourLand.Ploughed;
        }

        /// <summary>
        /// An acre whose draw beats its four neighbours' (by id on a tie): an irregular scatter, never two side by side, about one acre in five.
        /// </summary>
        public static bool LocalPeak(int x, int y, int width, int height)
        {
            int id = y * width + x, h = Draw(id);
            if (x > 0 && !Beats(h, id, id - 1)) return false;
            if (x < width - 1 && !Beats(h, id, id + 1)) return false;
            if (y > 0 && !Beats(h, id, id - width)) return false;
            return y >= height - 1 || Beats(h, id, id + width);
        }

        private static bool Beats(int h, int id, int other) { int o = Draw(other); return h > o || h == o && id > other; }

        private static void Neighbour(TileVm vm, MapDef map, int parcel, bool notForSale, int season)
        {
            vm.Draw = Draw(vm.Id);
            // The 16 × 12 map's acres keep the look they had (a scatter of farmsteads and fields drawn from their id and place in it); the ring's use their own place.
            bool legacy = vm.Id < map.LegacyTiles;
            int lw = legacy ? map.LegacyWidth : map.Width, lh = legacy ? map.LegacyTiles / map.LegacyWidth : map.Height;
            int lx = legacy ? vm.Id % lw : vm.X, ly = legacy ? vm.Id / lw : vm.Y;
            vm.Neighbour = Look(vm.Id, lx, ly, lw, lh, vm.SoilId, vm.Fertility, parcel, notForSale, season, out string crop);
            vm.NeighbourCrop = crop;
            bool good = vm.SoilId != "sandy" && vm.Fertility >= 0.45f;
            vm.TubeWell = good && vm.Neighbour != NeighbourLand.Grove && vm.Neighbour != NeighbourLand.Farmstead && vm.Draw % 25 == 4;
            vm.Haystack = (vm.Neighbour == NeighbourLand.Fallow || vm.Neighbour == NeighbourLand.Ploughed) && vm.Draw % 6 == 1;
        }

        /// <summary>
        /// What a neighbour grows this season (spec 010 §3.7, spec 020 G19), stable per parcel, null for fallow: Spring potato, radish,
        /// maize or fallow; the dry Summer mostly fallow, some lentils; the Monsoon mostly rice, with maize on sandy land (it drains, as
        /// maize likes) and on some of the rest, a sixth fallow; Winter wheat or potato (and mustard, drawn in <see cref="Look"/>).
        /// The parcels that grew potato, radish or rice before still do: maize takes half of the fallow ones.
        /// </summary>
        public static string NeighbourCrop(string soil, int parcel, int season)
        {
            int k6 = ((parcel * 7 + season * 3) % 6 + 6) % 6, k = k6 % 3;
            switch (season)
            {
                case 0: return k == 0 ? "potato" : k == 1 ? "radish" : k6 == 2 ? "maize" : null;
                case 1: return k == 0 ? "lentils" : null;
                case 2: return soil == "sandy" ? "maize" : k != 2 ? "rice" : k6 == 2 ? "maize" : null;
                default: return k == 1 ? "potato" : "wheat";
            }
        }

        /// <summary>How a named road's acre is drawn: 1 paved, 2 worn, 3 potholed, else 0 (dirt; a paved road worn all the way down is gravel, drawn as the dirt road).</summary>
        private static int Surface(Simulation sim, int tile)
        {
            int road = Sim.Core.Town.RoadWayRules.OfTile(sim, tile);
            if (road < 0 || !Sim.Core.Town.RoadWayRules.Paved(sim, road)) return 0;
            switch (Sim.Core.Town.RoadWayRules.Condition(sim, road))
            {
                case Sim.Core.Definitions.RoadCondition.Paved: return 1;
                case Sim.Core.Definitions.RoadCondition.Worn: return 2;
                case Sim.Core.Definitions.RoadCondition.Potholed: return 3;
                default: return 0;
            }
        }

        /// <summary>A tar or dirt road runs on this acre: a road, a lane section the town has built, the industrial estate's street, the highway. Beside each other they join (the owner, 2026-12-30).</summary>
        private static bool IsRoad(Simulation sim, int tile)
        {
            Tile t = sim.State.Land.Tiles[tile];
            return t.Terrain == Terrain.Road || t.Terrain == Terrain.Highway || t.Terrain == Terrain.Lane && Sim.Core.Town.LaneRules.BuiltLane(sim, tile) || sim.Config.Game.Map.Parcels[t.ParcelId].Id == EstateStreet;
        }

        /// <summary>Where a road's traffic police stand: at a crossing with another of the six roads, a different one for each road.</summary>
        private static void PlaceTrafficPolice(Simulation sim, MapVm map)
        {
            if (!Sim.Core.Town.TrafficPoliceRules.On(sim) || map.WeatherKeepsIn || map.SecondOfDay < 7 * 3600 || map.SecondOfDay >= 19 * 3600) return;
            MapDef def = sim.Config.Game.Map;
            for (int road = 0; road < Sim.Core.Town.RoadWayRules.Count(sim); road++)
            {
                if (!Sim.Core.Town.TrafficPoliceRules.Working(sim, road)) continue;
                var own = Sim.Core.Town.RoadWayRules.Def(sim).Roads[road].Tiles;
                int at = -1;
                foreach (int t in own)
                    foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int c = def.TileAt(def.X(t) + dx, def.Y(t) + dy);
                        if (at < 0 && c >= 0 && Meets(sim, map, def, c, road) && !map.TrafficPolice.Exists(p => p.Tile == c)) at = c;
                    }
                map.TrafficPolice.Add((at >= 0 ? at : own[own.Count / 2], own[0]));
            }
        }

        /// <summary>The acre is a crossing where this road and another of the six meet.</summary>
        private static bool Meets(Simulation sim, MapVm map, MapDef def, int c, int road)
        {
            int links = map.Tiles[c].RoadLinks;
            if ((links & 3) == 0 || (links & 12) == 0) return false;
            bool mine = false, other = false;
            foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int n = def.TileAt(def.X(c) + dx, def.Y(c) + dy), r = n < 0 ? -1 : Sim.Core.Town.RoadWayRules.OfTile(sim, n);
                if (r == road) mine = true; else if (r >= 0) other = true;
            }
            return mine && other;
        }

        private const string EstateStreet = "est_street";

        /// <summary>A road acre's arms, named as its picture's (tools/blender/render_real.py): 1 = x+1, 2 = x−1, 4 = y−1 (to the upper right on screen), 8 = y+1 (to the lower left). To every road beside it, and on through the map's edge.</summary>
        private static int RoadLinks(Simulation sim, MapDef map, int id)
        {
            Terrain own = sim.State.Land.Tiles[id].Terrain;
            if (own == Terrain.Lane || map.Parcels[sim.State.Land.Tiles[id].ParcelId].Id == EstateStreet) return 4 | 8; // these run straight, down the column
            int x = map.X(id), y = map.Y(id), links = 0, n;
            if (x + 1 >= map.Width || (n = map.TileAt(x + 1, y)) >= 0 && IsRoad(sim, n)) links |= 1;
            if (x - 1 < 0 || (n = map.TileAt(x - 1, y)) >= 0 && IsRoad(sim, n)) links |= 2;
            if (y - 1 >= 0 && (n = map.TileAt(x, y - 1)) >= 0 && IsRoad(sim, n)) links |= 4;
            if (y + 1 < map.Height && (n = map.TileAt(x, y + 1)) >= 0 && IsRoad(sim, n)) links |= 8;
            return links;
        }

        /// <summary>
        /// Businesses (spec 016 §7): each on its acre, with its hired worker there while it's open (AC-16); while the mill grinds the
        /// area's grain, three people from the area wait in its yard with their sacks (the bakery and the dairy sell at the morning round,
        /// so nobody waits at theirs).
        /// </summary>
        private static void AddBusinesses(ViewContext ctx, MapVm map)
        {
            Simulation sim = ctx.Sim;
            if (sim.State.Businesses == null) return;
            if (sim.Config.Game.Shops != null)
            {
                map.SquareTile = sim.Config.Game.Shops.SquareTile;
                map.Pitches = sim.Config.Game.Shops.Pitches;
                map.CartTile = sim.Config.Game.Shops.CartTile;
                map.NewcomerOnPitch = new string[map.Pitches];
                foreach (Sim.Core.Business.Rival r in sim.State.Shops?.Newcomers ?? new List<Sim.Core.Business.Rival>())
                    if (r.Pitch >= 0 && r.Pitch < map.Pitches) map.NewcomerOnPitch[r.Pitch] = ShopWords.KindKey(r.Kind);
                    else if (r.Pitch < 0) map.NewcomerCart = ShopWords.KindKey(r.Kind);
            }
            int hour = (int)(map.SecondOfDay / 3600);
            foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status == Sim.Core.Business.BusinessStatus.Closed) continue;
                var t = Sim.Core.Business.BusinessRules.TypeOf(sim, b);
                bool working = b.Status == Sim.Core.Business.BusinessStatus.Open && Sim.Core.Business.BusinessRules.OpenAt(sim, b, hour);
                map.Businesses.Add(new BusinessVm { Id = b.Id, TileId = b.TileId, SecondTile = b.SecondTile, AlongY = b.SecondTile >= 0 && sim.Config.Game.Map.Y(b.SecondTile) != sim.Config.Game.Map.Y(b.TileId), TypeId = t.Id, Building = b.Status == Sim.Core.Business.BusinessStatus.Building, Working = working, Pitch = b.Pitch, InShopHouse = b.House > 0, Side = b.Pitch < 0 && b.House == 0 && sim.State.Businesses.AllOn(b.TileId).Count > 1 ? b.Spot : -1, Size = t.Crew != null ? b.Crewed?.Size ?? 0 : 0,
                    Smoke = working ? Smoke(sim, b, t) : null });
                if (b.SecondTile >= 0) map.Tiles[b.SecondTile].Business = true;
                if (b.Pitch < 0 && b.House == 0) map.Tiles[b.TileId].Business = true; // a pitch is the village's square, not your acre; a shop-house is the house's
                // A storm, the heat's midday or a frost morning keeps them inside (spec 034 §3.4); an open shop keeps its people out at night.
                bool inside = MapIndoors.WorkersIn(ctx.Ui.Indoors, map.Weather, hour);
                if (working && !inside && !t.IsIt && !t.IsExport && !t.IsMall) AddWorker(sim, b, map); // nobody stands on the drive of an office, the export house or the mall: vehicles come and go there (US-367)
                if (inside) continue;
                if (working && t.IsShop && b.LastArrivals > 0) // spec 017 §7: customers at the counter while it's serving, under its awning in light rain
                {
                    string[] shoppers = { "town_f", "town_m" };
                    for (int i = 0; i < shoppers.Length; i++)
                        map.People.Add(new PersonVm { Key = "customer:" + b.Id + ":" + i, Kind = PersonKind.Customer, Look = shoppers[i], Female = shoppers[i] == "town_f",
                            HomeTile = b.TileId, HomeHut = b.Id, TileId = b.TileId });
                    continue;
                }
                bool grinds = t.IsMillTrade || t.GramsPerHour > 0 && !t.ByRecipe; // only a mill has grain to wait with: a new kind of business never gets the queue by default
                if (!working || !grinds || hour < t.OpenHour || hour >= t.CloseHour || Sim.Core.Business.ShopRules.MillShare(sim, b) < Sim.Core.Maths.Fixed.FromRatio(1, 2)) continue; // most of the area grinds at the chakki: nobody waits
                if (MapIndoors.Rain(map.Weather)) continue; // nobody waits in the rain with grain
                string[] looks = { "town_m", "town_f", "elder_m" };
                for (int i = 0; i < looks.Length; i++)
                    map.People.Add(new PersonVm { Key = "customer:" + b.Id + ":" + i, Kind = PersonKind.Customer, Look = looks[i], Female = looks[i] == "town_f",
                        HomeTile = b.TileId, HomeHut = b.Id, TileId = b.TileId });
            }
        }

        /// <summary>
        /// A working business's smoke: the kiln's while it can fire (as <c>KilnRules.Fire</c>: not the Monsoon, room in the yard, money
        /// for fuel), a restaurant's while it serves on your own acre (a pitch has no chimney).
        /// </summary>
        private static string Smoke(Simulation sim, Sim.Core.Business.Business b, Sim.Core.Definitions.BusinessTypeDef t)
        {
            if (t.IsMeals) return b.Pitch < 0 ? "kitchen_smoke" : null;
            if (t.IsMillTrade) return b.Pitch < 0 ? "rice_mill_smoke" + MillSheets.PictureSuffix(b.Crewed?.Size ?? 0) : null; // the husk fire runs while the mill is open
            if (!t.IsKiln || !Sim.Core.Business.KilnRules.Fires(sim)) return null;
            var k = Sim.Core.Business.KilnRules.Def(sim, b);
            if (b.Yard >= k.YardMax || Sim.Core.Business.KilnRules.FuelCost(sim, b, k, 1) > Sim.Core.Business.BusinessBooks.CanSpend(sim, b)) return null;
            return "kiln_smoke";
        }

        /// <summary>The hired worker at their work: a townsperson as themselves, from their house; someone from outside walks in from the edge.</summary>
        private static void AddWorker(Simulation sim, Sim.Core.Business.Business b, MapVm map)
        {
            Sim.Core.People.Worker w = Sim.Core.Business.BusinessRules.HiredWorker(sim, b);
            if (w == null) return;
            var vm = new PersonVm { Key = "worker:" + w.Id, Kind = PersonKind.Worker, Female = sim.Config.Game.People.Names[w.Name.First].Female, TileId = b.TileId, HomeTile = b.TileId, Business = b.Id };
            Sim.Core.People.Citizen c = sim.State.Citizens?.Citizen(b.WorkerCitizen);
            Building home = c == null ? null : HomeOfCitizen(sim, c);
            if (c != null) vm.Look = Look(sim, c);
            if (home != null) { vm.HomeTile = home.TileId; vm.HomeHut = home.Id; }
            vm.Patrol.Add(b.TileId);
            map.People.Add(vm);
        }

        /// <summary>
        /// Family houses (spec 014, US-212): each acre's count, the sites being built, and by day (7:00 to 19:00) one or two of each
        /// family at home: a woman or an elder, and a child.
        /// </summary>
        private static void AddHouses(ViewContext ctx, MapVm map)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.People.CitizensState s = sim.State.Citizens;
            if (s == null) return;
            foreach (BuildingVm b in map.Buildings) if (b.DefId == Sim.Core.Definitions.PopulationDefs.HouseId) map.Tiles[b.TileId].Houses++;
            long total = System.Math.Max(1, sim.Config.Game.Buildings[sim.Config.Game.Population.House].BuildHours * 3600L);
            foreach (Sim.Core.People.Construction c in s.Constructions)
            {
                float progress = c.ReadyAt == 0 ? 0f : 1f - (c.ReadyAt - ctx.Now) / (float)total; // 0: still waiting for its materials (spec 025 §3.2)
                Sim.Core.Town.BuildProject made = Sim.Core.Town.ConstructionRules.On(sim) ? BuildingSheet.Of(sim, c) : null;
                if (made != null && made.Working) progress = 1f - (made.ReadyAt - ctx.Now) / (float)System.Math.Max(1, made.ReadyAt - made.StartedAt);
                map.HouseSites.Add(new ConstructionVm { Id = c.Id, TileId = c.TileId, Progress = progress < 0 ? 0 : progress > 1 ? 1 : progress, Big = c.Layout == HouseLayout.BigBuilding });
                map.Tiles[c.TileId].Houses++;
            }
            if (Sim.Core.Town.ConstructionRules.On(sim)) // a civic building being made shows its site on its plot
                foreach (Sim.Core.Town.BuildProject bp in sim.State.Township.Projects)
                {
                    if (bp.Owner != Sim.Core.Town.BuildProject.Town || bp.Road > 0 || Sim.Core.Town.WatchPostRules.At(sim, bp.Tile) >= 0) continue; // never a site on a road: not while it is paved, and a watchman's further post has its own on the verge (ADR 0380)
                    float progress = bp.Working ? 1f - (bp.ReadyAt - ctx.Now) / (float)System.Math.Max(1, bp.ReadyAt - bp.StartedAt) : 0f;
                    map.HouseSites.Add(new ConstructionVm { Id = -bp.Id, TileId = bp.Tile, Progress = progress < 0 ? 0 : progress > 1 ? 1 : progress });
                }
            bool fest = Crowd(ctx, map); // a festival's day: everyone is out and about, resting, workers included
            IndoorsDef d = ctx.Ui.Indoors;
            if (!fest && MapIndoors.Night(d, map.Hour)) return;
            foreach (Sim.Core.People.Household x in s.Households)
            {
                if (!Sim.Core.People.HouseholdRules.InFamilyHouse(sim, x)) continue;
                if (!fest && !MapIndoors.FamilyOut(d, map.Weather, map.HourStamp, x.Id)) continue; // in: the rain, the hour (spec 034 §3.4)
                Building home = HomeNow(sim, x);
                if (home == null) continue; // with relatives in the old village while their home is worked on (US-303)
                if (!fest && home.Layout == HouseLayout.BigBuilding && !Sim.Core.Town.FlatRules.Ground(home, x.Away ? x.AwayFlat : x.Flat)) continue; // of 16 families the ground floor's four are seen in the courtyard (US-345)
                Sim.Core.People.Citizen grown = null, child = null;
                foreach (long id in x.Members)
                {
                    Sim.Core.People.Citizen c = s.Citizen(id);
                    if (Sim.Core.Town.ScholarshipRules.Studying(sim, c)) continue; // away studying (spec 043 §3.7)
                    if (!fest && Sim.Core.Town.ScholarshipRules.IsNurse(sim, c)) continue; // at the clinic
                    if (!fest && (c.Job == Sim.Core.People.CitizenJob.Hand || c.Job == Sim.Core.People.CitizenJob.Business || c.Job == Sim.Core.People.CitizenJob.Machine || c.Labouring(ctx.Now))) continue; // at work
                    if (fest && (c.Job == Sim.Core.People.CitizenJob.Hand || StallKeeper(sim, c, map))) continue; // the hand is drawn as himself; a stall's keeper stays at his stall
                    if (map.People.Exists(p => p.Key == "pupil:" + c.Id)) continue; // at school
                    if (Sim.Core.People.HouseholdRules.IsChild(sim, c)) { if (child == null && !Infant(sim, c)) child = c; }
                    else if (grown == null && (c.Female || Sim.Core.People.HouseholdRules.IsElder(sim, c))) grown = c;
                }
                foreach (Sim.Core.People.Citizen c in new[] { grown, child })
                    if (c != null)
                    {
                        var vm = new PersonVm { Key = "citizen:" + c.Id, Kind = PersonKind.Citizen, Female = c.Female, TileId = home.TileId, HomeTile = home.TileId,
                            HomeHut = home.Id, Look = Look(sim, c) };
                        if (home.Layout == HouseLayout.BigBuilding) vm.Spot = System.Math.Max(0, (x.Away ? x.AwayFlat : x.Flat) - 1) % 4;
                        if (!fest && c == grown && MapIndoors.Errand(d, map.Weather, map.HourStamp, x.Id)) Errand(ctx, map, vm, home.TileId);
                        map.People.Add(vm);
                    }
            }
        }

        /// <summary>
        /// The founder's family (spec 035 §7, AC-13), at his home by US-291's rhythm, as a town family is at theirs: by day one grown woman (or
        /// an elder) and one child at home, a walk to the well or the shop, in at night and out of the rain. A grown member on your fields is
        /// drawn at work there 7:00–19:00 like a labourer from town; the wife from 7:00 for her hours (4 h, 2 h while nursing). Whoever works
        /// outside is away by day. Nobody works on a festival's day: everyone at home joins the crowd.
        /// </summary>
        private static void AddFamily(ViewContext ctx, MapVm map, List<int> fields, bool day, bool workersIn)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.People.CitizensState s = sim.State.Citizens;
            Sim.Core.Definitions.FamilyDefs d = Sim.Core.People.FamilyRules.Defs(sim);
            if (s == null || s.Family == null || d == null) return;
            Building home = sim.State.Land.FindBuilding(s.Family.HomeId);
            if (home == null) return;
            IndoorsDef indoors = ctx.Ui.Indoors;
            bool fest = Crowd(ctx, map), festDay = Holiday(ctx, map);
            Sim.Core.People.Citizen grown = null, child = null;
            int k = 0;
            foreach (Sim.Core.People.Citizen c in Sim.Core.People.FamilyRules.Members(sim))
            {
                if (map.People.Exists(q => q.Key == "pupil:" + c.Id)) continue; // at school
                bool young = Sim.Core.People.HouseholdRules.IsChild(sim, c), old = !c.Ageless && Sim.Core.People.HouseholdRules.IsElder(sim, c);
                if (!young && !old && day && !festDay)
                {
                    if (c.FamilyWork == Sim.Core.People.FamilyWork.Outside) continue; // away at work
                    long hours = c.Ageless ? ((Sim.Core.People.FamilyRules.Nursing(sim, c) ? d.NursingHours : d.WifeHours) * Sim.Core.Maths.Fixed.FromInt(3600)).RoundToLong() : 12 * 3600;
                    if (c.FamilyWork == Sim.Core.People.FamilyWork.Fields && fields.Count > 0 && map.SecondOfDay < 7 * 3600 + hours)
                    {
                        if (workersIn) continue; // indoors till the storm, the heat or the frost passes
                        var vm = new PersonVm { Key = "family:" + c.Id, Kind = PersonKind.Labourer, Female = c.Female, Look = Look(sim, c), HomeTile = home.TileId, HomeHut = home.Id };
                        for (int i = 0; i < fields.Count; i++) vm.Patrol.Add(fields[(i + k) % fields.Count]);
                        vm.TileId = vm.Patrol[0];
                        map.People.Add(vm);
                        k++;
                        continue;
                    }
                }
                if (young) { if (child == null && !Infant(sim, c)) child = c; }
                else if (grown == null && (c.Female || old)) grown = c;
            }
            if (!fest && (MapIndoors.Night(indoors, map.Hour) || !MapIndoors.FamilyOut(indoors, map.Weather, map.HourStamp, s.Family.Id))) return;
            foreach (Sim.Core.People.Citizen c in new[] { grown, child })
                if (c != null)
                {
                    var vm = new PersonVm { Key = "citizen:" + c.Id, Kind = PersonKind.Citizen, Female = c.Female, TileId = home.TileId, HomeTile = home.TileId, HomeHut = home.Id, Look = Look(sim, c) };
                    if (!fest && c == grown && MapIndoors.Errand(indoors, map.Weather, map.HourStamp, s.Family.Id)) Errand(ctx, map, vm, home.TileId);
                    map.People.Add(vm);
                }
        }

        /// <summary>
        /// A walk to the well (morning) or the shop (evening) and back (spec 034 §3.4, owner 2026-12-05): the nearest of the old village's
        /// wells and your farm well, or of the village grocer and your open vegetable stall or kirana.
        /// </summary>
        private static void Errand(ViewContext ctx, MapVm map, PersonVm vm, int from)
        {
            Simulation sim = ctx.Sim;
            bool well = map.Hour < ctx.Ui.Indoors.MorningTo;
            var near = new List<int>();
            if (well)
            {
                foreach (TileVm t in map.Tiles) if (!t.Locked && (t.PlaceId == "village_well" || t.PlaceId == "tea_stall_well")) near.Add(t.Id);
                foreach (BuildingVm b in map.Buildings) if (b.DefId == "well") near.Add(b.TileId);
            }
            else
            {
                foreach (TileVm t in map.Tiles) if (!t.Locked && t.PlaceId == "grocery") near.Add(t.Id);
                if (sim.State.Businesses != null)
                    foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                    {
                        if (b.Status != Sim.Core.Business.BusinessStatus.Open || !Sim.Core.Business.BusinessRules.OpenAt(sim, b, map.Hour)) continue;
                        ShopKind kind = Sim.Core.Business.BusinessRules.TypeOf(sim, b).Kind;
                        if (kind == ShopKind.Veg || kind == ShopKind.Grocery) near.Add(b.TileId);
                    }
            }
            int best = -1;
            long bestD = long.MaxValue;
            foreach (int t in near)
            {
                long dx = map.Tiles[t].X - map.Tiles[from].X, dy = map.Tiles[t].Y - map.Tiles[from].Y, dist = dx * dx + dy * dy;
                if (dist < bestD || (dist == bestD && t < best)) { best = t; bestD = dist; }
            }
            if (best < 0) return;
            vm.ErrandTile = best;
            vm.ErrandWell = well;
            vm.ErrandAt = map.HourStamp;
        }

        /// <summary>Festival hours on the map, 7:00 to 22:00 on the festival's day (spec 026 §3.1).</summary>
        private static bool Crowd(ViewContext ctx, MapVm map)
        {
            // rain, a storm, the heat's midday or a frost morning sends the crowd home, back when it passes (spec 034 §3.4)
            return FestivalHours(ctx, map) && !MapIndoors.Rain(map.Weather) && !MapIndoors.WorkersIn(ctx.Ui.Indoors, map.Weather, map.Hour);
        }

        private static bool FestivalHours(ViewContext ctx, MapVm map)
        {
            return (Sim.Core.Town.FestivalRules.IsDay(ctx.Sim) && map.SecondOfDay >= 7 * 3600 && map.SecondOfDay < 22 * 3600) || Voting(ctx, map);
        }

        /// <summary>Poll day's voting morning, 7:00 to 13:00 (spec 041 §3.3, G20): the people who work gather at the council hall to vote.</summary>
        private static bool Voting(ViewContext ctx, MapVm map)
        {
            return Sim.Core.Town.ElectionRules.Conduct(ctx.Sim) && map.SecondOfDay >= 7 * 3600 && map.SecondOfDay < Sim.Core.Town.ElectionRules.Def(ctx.Sim).VoteUntilHour * 3600L;
        }

        /// <summary>A festival's day, or poll day's voting morning: nobody works the fields.</summary>
        private static bool Holiday(ViewContext ctx, MapVm map)
        {
            return Sim.Core.Town.FestivalRules.IsDay(ctx.Sim) || (Sim.Core.Town.ElectionRules.Conduct(ctx.Sim) && map.SecondOfDay < Sim.Core.Town.ElectionRules.Def(ctx.Sim).VoteUntilHour * 3600L);
        }

        /// <summary>The citizen works a stall that is open now: he is drawn at it, not in the crowd.</summary>
        private static bool StallKeeper(Simulation sim, Sim.Core.People.Citizen c, MapVm map)
        {
            if (c.Job != Sim.Core.People.CitizenJob.Business || sim.State.Businesses == null) return false;
            foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                if (b.WorkerCitizen == c.Id) return b.Status == Sim.Core.Business.BusinessStatus.Open && Sim.Core.Business.BusinessRules.OpenAt(sim, b, (int)(map.SecondOfDay / 3600));
            return false;
        }

        /// <summary>The most people drawn in the festival's crowd (more would crowd the venue; its sheet counts them all).</summary>
        public const int FestivalDrawn = 24;

        /// <summary>
        /// A festival's day (owner, 2026-11-20): nobody works, everyone rests and enjoys the festival at its venue. The founder, the hands, your labourers and your people all
        /// stand in the venue's crowd, except the founder at his own stall; the stalls' keepers and customers stay at the stalls. Presentation only.
        /// </summary>
        private static void FestivalCrowd(ViewContext ctx, MapVm map)
        {
            if (!Crowd(ctx, map)) return;
            Simulation sim = ctx.Sim;
            bool vote = !Sim.Core.Town.FestivalRules.IsDay(sim); // the vote is at the council hall
            int venue = vote ? RivalSheet.HallTile(sim) : Sim.Core.Town.FestivalRules.Tile(sim, Sim.Core.Town.TownLifeRules.State(sim).FestivalVenue);
            var crowd = new List<PersonVm>();
            foreach (PersonVm p in map.People)
            {
                if (p.Kind == PersonKind.Customer || p.Kind == PersonKind.Worker) continue; // at the stalls
                if (p.Kind == PersonKind.Founder && p.Patrol.Exists(tile => map.Tiles[tile].Business)) continue; // he keeps his own stall
                crowd.Add(p);
            }
            crowd.Sort((a, b) => CrowdOrder(a.Kind).CompareTo(CrowdOrder(b.Kind)));
            int spot = 0;
            foreach (PersonVm p in crowd)
            {
                if (spot >= FestivalDrawn) { map.People.Remove(p); continue; }
                p.Festival = true;
                p.Working = false;
                p.Patrol.Clear();
                p.TileId = venue;
                p.AtHall = vote;
                p.Spot = spot++;
            }
        }

        /// <summary>The embankment's plot from the Town and the water a flood leaves on the plain (spec 043 §3.3, US-318).</summary>
        private static void AddEmbankment(ViewContext ctx, MapVm map)
        {
            Simulation sim = ctx.Sim;
            if (Sim.Core.Town.FloodRules.On(sim) && Sim.Core.Town.TownshipRules.TownReached(sim))
            {
                Sim.Core.Town.DistrictBuildStatus em = Sim.Core.Town.FloodRules.State(sim).Status;
                map.EmbankmentTile = Sim.Core.Town.FloodRules.Embankment(sim).Tile;
                if (Sim.Core.Town.SolarRules.On(sim))
                {
                    map.SolarTiles = Sim.Core.Town.SolarRules.Def(sim).Tiles;
                    map.SolarStage = (int)Sim.Core.Town.SolarRules.State(sim).Status;
                }
                if (sim.State.Businesses != null && Sim.Core.Business.MallRules.Plot(sim) is IReadOnlyList<int> plot && plot.Count > 0 && sim.State.Businesses.On(plot[0]) == null) map.MallPlot = plot;
                if (sim.State.Businesses != null && Sim.Core.Town.LandUseRules.TownPlot(sim, ItSheets.Place) is IReadOnlyList<int> desks && desks.Count > 0 && sim.State.Businesses.On(desks[0]) == null) map.ItPlot = desks;
                if (sim.State.Businesses != null && Sim.Core.Town.LandUseRules.TownPlot(sim, ExportSheets.Place) is IReadOnlyList<int> docks && docks.Count > 0 && sim.State.Businesses.On(docks[0]) == null) map.ExportPlot = docks;
                if (Sim.Core.Town.CollegeRules.On(sim))
                {
                    map.CollegeTiles = Sim.Core.Town.CollegeRules.Def(sim).Tiles;
                    map.CollegeStage = (int)Sim.Core.Town.CollegeRules.State(sim).Status;
                }
                if (Sim.Core.Town.HospitalRules.On(sim))
                {
                    map.HospitalTiles = Sim.Core.Town.HospitalRules.Def(sim).Tiles;
                    map.HospitalStage = (int)Sim.Core.Town.HospitalRules.State(sim).Status;
                }
                map.EmbankmentStage = em == Sim.Core.Town.DistrictBuildStatus.Open ? 2 : em == Sim.Core.Town.DistrictBuildStatus.Building ? 1 : 0;
                foreach (Sim.Core.Land.Tile bank in sim.State.Land.Tiles) if (bank.Terrain == Sim.Core.Definitions.Terrain.Bank) map.Banks.Add(bank.Id);
                if (Sim.Core.Town.EventRules.PlantsFloodedUntil(sim) > 0) // water stands on the plain while a flood has the plants stopped
                    foreach (Sim.Core.Land.Tile low in sim.State.Land.Tiles) if (low.Terrain != Sim.Core.Definitions.Terrain.River && Sim.Core.Town.FloodRules.OnPlain(sim, low.Id)) map.Flooded.Add(low.Id);
            }
        }

        /// <summary>The most protesters drawn at the council hall (spec 041 §3.10, G33).</summary>
        public const int ProtestDrawn = 6;

        /// <summary>
        /// While a protest runs under a hostile council, up to 6 adults of the households that share its need stand before the council hall in daylight (7:00 to 19:00, not in rain or
        /// the day's worst heat), each need in turn. A tap opens their household. Presentation only; a festival's or poll day's crowd comes first.
        /// </summary>
        private static void ProtestCrowd(ViewContext ctx, MapVm map)
        {
            Simulation sim = ctx.Sim;
            if (!Sim.Core.Town.CouncilRules.ProtestRunning(sim) || Crowd(ctx, map) || map.WeatherKeepsIn || map.SecondOfDay < 7 * 3600 || map.SecondOfDay >= 19 * 3600) return;
            if (!Sim.Core.Town.CivicRules.On(sim)) return;
            int hall = RivalSheet.HallTile(sim);
            Sim.Core.Definitions.PetitionDef d = Sim.Core.Town.PetitionRules.Def(sim);
            int spot = 0;
            Sim.Core.People.CitizensState s = sim.State.Citizens;
            foreach (Sim.Core.Town.TownPetition t in Sim.Core.Town.TownLifeRules.State(sim).Petitions)
            {
                if (!t.Protest || t.Ended) continue;
                foreach (Sim.Core.People.Household x in Sim.Core.Town.TownLifeRules.Yours(sim))
                {
                    if (spot >= ProtestDrawn) return;
                    if (!Sim.Core.Town.PetitionRules.Needs(sim, d, t.Topic, x)) continue;
                    Building home = HomeNow(sim, x);
                    if (home == null) continue;
                    Sim.Core.People.Citizen c = null; // one adult of the family: not at his own post, not a child
                    foreach (long id in x.Members)
                    {
                        Sim.Core.People.Citizen m = s.Citizen(id);
                        if (m.Job == Sim.Core.People.CitizenJob.Hand || StallKeeper(sim, m, map) || Sim.Core.People.HouseholdRules.IsChild(sim, m) || Sim.Core.Town.ScholarshipRules.Studying(sim, m)) continue;
                        c = m;
                        break;
                    }
                    if (c == null) continue;
                    PersonVm p = map.People.Find(q => q.Key == "citizen:" + c.Id);
                    if (p == null) { p = new PersonVm { Key = "citizen:" + c.Id, Kind = PersonKind.Citizen, Female = c.Female, HomeTile = home.TileId, HomeHut = home.Id, Look = Look(sim, c) }; map.People.Add(p); }
                    p.Festival = true; // stands in the venue's ring, as a festival's crowd does
                    p.Working = false;
                    p.Patrol.Clear();
                    p.TileId = hall;
                    p.AtHall = true;
                    p.Spot = spot++;
                }
            }
        }

        private static int CrowdOrder(PersonKind kind) { return kind == PersonKind.Founder ? 0 : kind == PersonKind.Hand ? 1 : kind == PersonKind.Citizen ? 2 : 3; }

        /// <summary>The town's pupils drawn in the school's yard at most (owner, 2026-11-07: more crowds the yard; the school sheet counts them all).</summary>
        public const int PupilsDrawn = 6;

        /// <summary>School hours on the map, 9:00 to 14:00 (spec 018 preview, owner 2026-11-07).</summary>
        public static bool SchoolHours(long secondOfDay) { return secondOfDay >= 9 * 3600 && secondOfDay < 14 * 3600; }

        /// <summary>The clinic's and the quarters' plots and stages (spec 023 §3.1): the empty plot, the site, the building.</summary>
        private static void AddClinic(ViewContext ctx, MapVm map)
        {
            Simulation sim = ctx.Sim;
            if (!Sim.Core.Town.ClinicRules.On(sim)) return;
            Sim.Core.Town.ClinicState st = Sim.Core.Town.ClinicRules.State(sim);
            map.ClinicTile = Sim.Core.Town.ClinicRules.Def(sim).Tile;
            map.ClinicStage = st.Status == Sim.Core.Town.ClinicStatus.Open ? 2 : st.Status == Sim.Core.Town.ClinicStatus.Building ? 1 : 0;
            map.QuartersTile = Sim.Core.Town.ClinicRules.QuartersDef(sim).Tile;
            map.QuartersStage = st.Quarters == Sim.Core.Town.QuartersStatus.Built ? 2 : st.Quarters == Sim.Core.Town.QuartersStatus.Building ? 1 : 0;
            if (Sim.Core.Town.SecondarySchoolRules.On(sim) && Sim.Core.Town.TownshipRules.Reached(sim))
            {
                Sim.Core.Town.DistrictBuildStatus ss = Sim.Core.Town.SecondarySchoolRules.Status(sim);
                map.SecondaryTile = Sim.Core.Town.SecondarySchoolRules.Def(sim).Tile;
                map.SecondaryStage = ss == Sim.Core.Town.DistrictBuildStatus.Open ? 2 : ss == Sim.Core.Town.DistrictBuildStatus.Building ? 1 : 0;
            }
            if (Sim.Core.Town.StationRules.On(sim) && Sim.Core.Town.TownshipRules.TownReached(sim))
                for (int i = 0; i < Sim.Core.Town.StationRules.Count; i++)
                {
                    Sim.Core.Town.DistrictBuildStatus st2 = Sim.Core.Town.StationRules.Status(sim, i);
                    map.StationTile[i] = Sim.Core.Town.StationRules.Def(sim, i).Tile;
                    map.StationStage[i] = st2 == Sim.Core.Town.DistrictBuildStatus.Open ? 2 : st2 == Sim.Core.Town.DistrictBuildStatus.Building ? 1 : 0;
                }
            if (Sim.Core.Town.EnlargeRules.Def(sim) != null)
                foreach (Sim.Core.Definitions.EnlargeBuildingDef d in Sim.Core.Town.EnlargeRules.Def(sim).Buildings)
                    if (Sim.Core.Town.RepairRules.Stands(sim, d.Building))
                        map.Enlarged.Add(new EnlargedVm(Sim.Core.Town.EnlargeRules.Tile(sim, d.Building), EnlargeSheet.Picture(sim, d.Building), Sim.Core.Town.EnlargeRules.Underway(sim, d.Building), EnlargeSheet.Walled(d.Building)));
            if (!Sim.Core.Town.CivicRules.On(sim)) return;
            for (int i = 0; i < Sim.Core.Definitions.CivicDef.Count; i++)
            {
                map.CivicTile[i] = Sim.Core.Town.CivicRules.Def(sim, i).Tile;
                map.CivicStage[i] = Sim.Core.Town.CivicRules.Post(sim, i).Built ? 2 : 0;
            }
            foreach (int i in Sim.Core.Town.WatchPostRules.All(sim))
                if (Sim.Core.Town.WatchPostRules.IsExtra(i)) map.WatchPosts[Sim.Core.Town.CivicRules.TileOf(sim, i)] = Sim.Core.Town.CivicRules.Post(sim, i).Built ? 2 : 1;
            if (Sim.Core.Town.UtilityRules.Defs(sim) == null) return;
            for (int u = 0; u < Sim.Core.Definitions.UtilityDef.Count; u++)
            {
                map.UtilityTile[u] = Sim.Core.Town.UtilityRules.Def(sim, u).Tile;
                map.UtilityStage[u] = Sim.Core.Town.UtilityRules.SwitchedOff(sim, u) ? 3 : Sim.Core.Town.UtilityRules.Built(sim, u) ? 2 : 0;
                if (u == Sim.Core.Definitions.UtilityDef.Treatment || u == Sim.Core.Definitions.UtilityDef.Sewage)
                {
                    if (!Sim.Core.Town.TownshipRules.TownReached(sim)) map.UtilityTile[u] = -1; // the plants' plots show from the Town (spec 042 §3.5)
                    else if (map.UtilityStage[u] == 0 && Sim.Core.Town.ConstructionRules.OfWork(sim, Sim.Core.Town.UtilityRules.Def(sim, u).Work) != null) map.UtilityStage[u] = 1;
                }
                if (u == Sim.Core.Definitions.UtilityDef.Recycling && map.UtilityStage[u] == 0)
                {
                    if (Sim.Core.Town.ConstructionRules.OfWork(sim, Sim.Core.Town.UtilityRules.Def(sim, u).Work) != null) map.UtilityStage[u] = 1;
                    else map.UtilityTile[u] = -1; // the post's acre keeps the post's picture
                }
            }
        }

        /// <summary>The school plot and its stage, and in school hours the first pupils (by id) and the teacher in its yard.</summary>
        private static void AddSchool(ViewContext ctx, MapVm map)
        {
            Simulation sim = ctx.Sim;
            if (!Sim.Core.People.SchoolRules.On(sim)) return;
            map.SchoolTile = Sim.Core.People.SchoolRules.Def(sim).Tile;
            Sim.Core.People.SchoolStatus st = Sim.Core.People.SchoolRules.State(sim).Status;
            map.SchoolStage = st == Sim.Core.People.SchoolStatus.Open ? 2 : st == Sim.Core.People.SchoolStatus.Building ? 1 : 0;
            if (map.SchoolStage != 2 || !SchoolHours(map.SecondOfDay)) return;
            if (MapIndoors.Rain(map.Weather) || MapIndoors.WorkersIn(ctx.Ui.Indoors, map.Weather, map.Hour)) return; // in the schoolroom (spec 034 §3.4)
            int n = 0;
            foreach (Sim.Core.People.Citizen c in Sim.Core.People.SchoolRules.Pupils(sim))
            {
                if (n == PupilsDrawn) break;
                Building home = HomeOfCitizen(sim, c);
                map.People.Add(new PersonVm { Key = "pupil:" + c.Id, Kind = PersonKind.Pupil, Female = c.Female, TileId = map.SchoolTile, Spot = n++,
                    HomeTile = home?.TileId ?? map.SchoolTile, HomeHut = home?.Id ?? 0, Look = Look(sim, c) });
            }
            map.People.Add(new PersonVm { Key = "teacher", Kind = PersonKind.Pupil, Female = true, TileId = map.SchoolTile, HomeTile = map.SchoolTile, Spot = PupilsDrawn, Look = "town_f" });
        }

        private static Building HomeOfCitizen(Simulation sim, Sim.Core.People.Citizen c)
        {
            Sim.Core.People.Household x = sim.State.Citizens.Household(c.HouseholdId);
            return x == null ? null : HomeNow(sim, x);
        }

        /// <summary>Where a household sleeps tonight: its home, or where it lodges while the home is worked on; null with relatives.</summary>
        private static Building HomeNow(Simulation sim, Sim.Core.People.Household x)
        {
            long id = x.Away ? x.AwayHomeId : x.HomeId;
            return sim.State.Land.FindBuilding(id);
        }

        /// <summary>The village's working day on the map, 7:00 to 19:00 (ADR 0083 §5): people are on the fields, or at home outside it.</summary>
        public static bool WorkingHours(long secondOfDay) { return secondOfDay >= 7 * 3600 && secondOfDay < 19 * 3600; }

        /// <summary>A baby under this many life-years is carried indoors: never drawn walking about (the boy and girl figures are about 8).</summary>
        public const int InfantYears = 2;

        private static bool Infant(Simulation sim, Sim.Core.People.Citizen c) { return Sim.Core.People.CitizenRules.Age(sim, c) < InfantYears; }

        /// <summary>A citizen's sprite: a child, an elder, or a grown man or woman.</summary>
        public static string Look(Simulation sim, Sim.Core.People.Citizen c)
        {
            if (c.Ageless) return "wife"; // the founder's wife, in her own saree (spec 035 G10, Preview 49)
            if (Sim.Core.People.HouseholdRules.IsChild(sim, c)) return c.Female ? "girl" : "boy";
            if (Sim.Core.People.HouseholdRules.IsElder(sim, c)) return c.Female ? "elder_f" : "elder_m";
            return c.Female ? "town_f" : "town_m";
        }

        /// <summary>
        /// Constructions and people (ADR 0039 §8): the founder on the first growing field (else the yard), each hand on the target of
        /// their last order if it was this hour (else another growing field), and today's day labourers spread over the growing fields.
        /// </summary>
        private static void AddPeople(ViewContext ctx, MapVm map)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.People.PeopleState p = sim.State.People;
            var growing = new List<int>();
            foreach (Crop c in sim.State.Farm.Crops) if (c.State == CropState.Growing) growing.Add(c.TileId);
            growing.Sort();
            int yard = -1, frontYard = -1;
            foreach (TileVm t in map.Tiles)
                if (t.Kind == TileKind.Yard) { if (yard < 0) yard = t.Id; else frontYard = t.Id; }
            if (frontYard < 0) frontYard = yard;

            // Work given to a hand is theirs: the founder (and day labourers, when there's other work) keep off those fields (owner,
            // 2026-10-19). In the sim the Care pool is still shared; this is who walks where.
            var free = new List<int>(growing);
            if (p != null) foreach (Sim.Core.People.StandingOrder o in p.Orders) if (o.Kind == Sim.Core.People.OrderTargetKind.Field) free.Remove((int)o.Target);

            // The founder tends the growing fields nobody else looks after; home is the house door. Out of working hours everyone is home
            // (ADR 0083 §5): an empty patrol, and day labourers aren't drawn (neighbours walk out west, your people home).
            bool day = WorkingHours(map.SecondOfDay);
            var founder = new PersonVm { Key = "founder", Kind = PersonKind.Founder, TileId = free.Count > 0 && day ? free[0] : yard, HomeTile = yard };
            if (day) founder.Patrol.AddRange(free);
            // A business you run yourself takes your hours while it's open (spec 016 AC-11, AC-16): that's where you are.
            var running = new List<int>();
            if (sim.State.Businesses != null)
                foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                    if (b.Status == Sim.Core.Business.BusinessStatus.Open && b.Worker == Sim.Core.Business.WorkerKind.Founder
                        && Sim.Core.Business.BusinessRules.OpenAt(sim, b, (int)(map.SecondOfDay / 3600))) running.Add(b.TileId);
            if (running.Count > 0)
            {
                founder.Patrol.Clear();
                founder.Patrol.AddRange(running);
                founder.TileId = running[0];
            }
            // In at night unless at a shop you run that's open or a festival, and in a storm, the heat's midday or a frost morning (spec 034 §3.4).
            IndoorsDef d = ctx.Ui.Indoors;
            bool workersIn = MapIndoors.WorkersIn(d, map.Weather, map.Hour), outside = (!MapIndoors.Night(d, map.Hour) || Crowd(ctx, map)) && !workersIn; // a festival's evening: at the venue
            if (FestivalHours(ctx, map) && !Crowd(ctx, map)) outside = false; // a festival's day in the rain: nobody works, so the crowd waits at home (the founder still keeps a stall he runs)
            if ((outside || running.Count > 0) && !workersIn) map.People.Add(founder);
            AddFamily(ctx, map, free.Count > 0 ? free : growing, day, workersIn);
            if (p == null) return;
            foreach (Sim.Core.People.Construction c in p.Constructions)
            {
                long total = System.Math.Max(1, sim.Config.Game.Buildings[sim.Config.Game.People.HandHut].BuildHours * 3600L);
                float progress = 1f - (c.ReadyAt - ctx.Now) / (float)total;
                map.Constructions.Add(new ConstructionVm { Id = c.Id, TileId = c.TileId, Progress = progress < 0 ? 0 : progress > 1 ? 1 : progress });
            }
            int k = 1;
            foreach (Sim.Core.People.Hand h in p.Hands)
            {
                // A hand works their own orders: fields with a crop or due a sowing, trees with fruit; nothing to do means home.
                Sim.Core.People.StandingOrder last = null;
                var patrol = new List<int>();
                foreach (Sim.Core.People.StandingOrder o in p.Orders)
                {
                    if (o.HandId != h.Id) continue;
                    if (o.LastAction != Sim.Core.People.OrderAction.None && (last == null || o.LastAt > last.LastAt)) last = o;
                    int tile;
                    if (o.Kind == Sim.Core.People.OrderTargetKind.Field)
                    {
                        tile = (int)o.Target;
                        bool work = sim.State.Farm.CropOn(tile) != null || o.Waiting == Sim.Core.People.OrderWait.None;
                        if (!work) continue;
                    }
                    else
                    {
                        Tree tree = sim.State.Farm.TreeIn(o.Target);
                        if (tree == null) continue;
                        tile = sim.State.Land.Slots.Find(x => x.Id == o.Target).TileId;
                    }
                    if (!patrol.Contains(tile)) patrol.Add(tile);
                }
                bool working = last != null && ctx.Now - last.LastAt < 3600 && h.Contract == Sim.Core.People.ContractState.Active;
                // His hours tend every growing field, so after his own he walks round the rest (ADR 0048 §2); home only when nothing
                // grows or while unpaid.
                foreach (int tile in growing) if (!patrol.Contains(tile)) patrol.Add(tile);
                if (h.Contract != Sim.Core.People.ContractState.Active || !day) patrol.Clear();
                if (day && working && last.Kind == Sim.Core.People.OrderTargetKind.Field)
                {
                    // The field they just worked comes first, so they walk straight there.
                    patrol.Remove((int)last.Target);
                    patrol.Insert(0, (int)last.Target);
                }
                // His hut, or the family house his family lives in (spec 014 §3.10).
                Sim.Core.People.Citizen me = sim.State.Citizens?.OfHand(h.Id);
                long homeId = h.HutId != 0 || me == null ? h.HutId : sim.State.Citizens.Household(me.HouseholdId)?.HomeId ?? 0;
                Building hut = sim.State.Land.FindBuilding(homeId);
                var vm = new PersonVm
                {
                    Key = "hand:" + h.Id, Kind = PersonKind.Hand, Female = sim.Config.Game.People.Names[h.Name.First].Female, Working = working,
                    HomeTile = hut != null ? hut.TileId : frontYard, HomeHut = homeId,
                };
                vm.Patrol.AddRange(patrol);
                vm.TileId = patrol.Count > 0 ? patrol[0] : vm.HomeTile;
                if (outside) map.People.Add(vm); // in his hut at night, in a storm, the heat and a frost morning
                k++;
            }
            if (!day) return;
            List<int> fields = free.Count > 0 ? free : growing;
            int shelter = 0;
            // Your townspeople hired as labourers (spec 014 §3.6, ADR 0083 §6): drawn as themselves, from their family house.
            if (sim.State.Citizens != null)
                foreach (Sim.Core.People.Citizen c in Sim.Core.People.PeopleRules.TownLabourers(sim))
                {
                    if (!c.Labouring(ctx.Now) || Holiday(ctx, map)) continue; // a festival's day: they rest, in the crowd as one of your people
                    if (workersIn) continue; // in their own house till it passes
                    Building house = HomeOfCitizen(sim, c);
                    if (house == null) continue;
                    var vm = new PersonVm { Key = "labourer:town:" + c.Id, Kind = PersonKind.Labourer, Female = c.Female, Look = Look(sim, c), HomeTile = house.TileId, HomeHut = house.Id };
                    for (int i = 0; i < fields.Count; i++) vm.Patrol.Add(fields[(i + k) % fields.Count]);
                    vm.TileId = vm.Patrol.Count > 0 ? vm.Patrol[0] : vm.HomeTile;
                    map.People.Add(vm);
                    k++;
                }
            foreach (Sim.Core.People.Neighbour n in p.Roster)
            {
                if (!n.Hired || Holiday(ctx, map)) continue; // a festival's day: the neighbours hired for the day rest too
                if (MapIndoors.FrostMorning(d, map.Weather, map.Hour)) break; // they come once the frost lifts
                var vm = new PersonVm { Key = "labourer:" + n.Id, Kind = PersonKind.Labourer, Female = sim.Config.Game.People.Names[n.Name.First].Female, HomeTile = frontYard };
                if (workersIn) // a storm or the heat: they shelter by the front of your home, beside its door (spec 034 §3.4, owner 2026-12-05)
                {
                    if (shelter < d.ShelterDrawn) map.People.Add(new PersonVm { Key = vm.Key, Kind = vm.Kind, Female = vm.Female, HomeTile = yard, TileId = yard, Sheltering = true, Spot = shelter });
                    shelter++;
                    k++;
                    continue;
                }
                // Labourers tend the growing fields too, each starting at a different one.
                List<int> theirs = fields;
                for (int i = 0; i < theirs.Count; i++) vm.Patrol.Add(theirs[(i + k) % theirs.Count]);
                vm.TileId = vm.Patrol.Count > 0 ? vm.Patrol[0] : frontYard;
                map.People.Add(vm);
                k++;
            }
        }

        private static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        /// <summary>The hour a cut fodder field looks tall again (owner, 2026-11-28).</summary>
        public const int FodderCutUntilHour = 12;

        /// <summary>Under a third, under two thirds, beyond (spec 008 §3.4).</summary>
        public static CropStage GrowingStage(float progress)
        {
            return progress < 1f / 3f ? CropStage.Growing1 : progress < 2f / 3f ? CropStage.Growing2 : CropStage.Growing3;
        }
    }

    /// <summary>The day and season colour of the map (spec 008 §3.4): the day tint at the sim hour × the season × the valley.</summary>
    public static class Tint
    {
        /// <summary>The colour every map sprite is multiplied by.</summary>
        public static Rgb Map(UiDef ui, int season, long secondOfDay)
        {
            return ui.TintAt(secondOfDay) * ui.SeasonTint[season] * ui.ValleyTint;
        }

        /// <summary>The ground tint without the time of day (for the HUD's backdrop).</summary>
        public static Rgb Ground(UiDef ui, int season) { return ui.SeasonTint[season] * ui.ValleyTint; }
    
    }
}
