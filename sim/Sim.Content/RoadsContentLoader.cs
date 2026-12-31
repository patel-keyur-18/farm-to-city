using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        private static readonly string[] RoadConditionIds = { "paved", "worn", "potholed", "gravel" };

        /// <summary><c>roads.json</c> (spec 039 §4): the six roads' acres, upkeep and renewal, the district's share and wait, and what each condition changes.</summary>
        public static RoadsDef LoadRoads(string json, MapDef map, TreasuryDef treasury)
        {
            const string root = "roads";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "councilShare", "sanctionDays", "renewalSeasons", "repairHours", "lifeSeasons", "petitionReach", "traffic", "avenue", "conditions", "roads");
            Fixed share = Number(Required(o, root, "councilShare"), Join(root, "councilShare"));
            Range(share, Fixed.Zero, Fixed.One, Join(root, "councilShare"));
            int sanction = Int(Required(o, root, "sanctionDays"), Join(root, "sanctionDays")), renewal = Int(Required(o, root, "renewalSeasons"), Join(root, "renewalSeasons"));
            int repair = Int(Required(o, root, "repairHours"), Join(root, "repairHours")), life = Int(Required(o, root, "lifeSeasons"), Join(root, "lifeSeasons"));
            Range(sanction, 0, 30, Join(root, "sanctionDays"));
            Range(renewal, 1, 40, Join(root, "renewalSeasons"));
            Range(repair, 1, 240, Join(root, "repairHours"));
            Range(life, renewal, 400, Join(root, "lifeSeasons"));
            int reach = Int(Required(o, root, "petitionReach"), Join(root, "petitionReach"));
            Range(reach, 1, 6, Join(root, "petitionReach"));

            List<JToken> cs = NonEmptyArray(o, root, "conditions");
            if (cs.Count != RoadConditionIds.Length) throw new ContentException(Join(root, "conditions"), "must be paved, worn, potholed and gravel, in that order");
            var conditions = new List<RoadConditionDef>();
            for (int i = 0; i < cs.Count; i++)
            {
                string p = Index(Join(root, "conditions"), i);
                JObject c = Object(cs[i], p);
                OnlyFields(c, p, "id", "haulage", "bus", "landValue", "trader");
                string id = String(Required(c, p, "id"), Join(p, "id"));
                if (id != RoadConditionIds[i]) throw new ContentException(Join(p, "id"), "must be '" + RoadConditionIds[i] + "'");
                Fixed haulage = Number(Required(c, p, "haulage"), Join(p, "haulage")), bus = Number(Required(c, p, "bus"), Join(p, "bus"));
                Fixed land = Number(Required(c, p, "landValue"), Join(p, "landValue")), trader = Number(Required(c, p, "trader"), Join(p, "trader"));
                Range(haulage, Fixed.One, Fixed.FromInt(4), Join(p, "haulage"));
                Range(bus, Fixed.FromRatio(1, 10), Fixed.One, Join(p, "bus"));
                Range(land, Fixed.Zero, Fixed.FromRatio(1, 2), Join(p, "landValue"));
                Range(trader, Fixed.One, Fixed.FromInt(4), Join(p, "trader"));
                conditions.Add(new RoadConditionDef(id, haulage, bus, land, trader));
            }

            List<JToken> rs = NonEmptyArray(o, root, "roads");
            var roads = new List<RoadWayDef>();
            var seenTiles = new HashSet<int>();
            for (int i = 0; i < rs.Count; i++)
            {
                string p = Index(Join(root, "roads"), i);
                JObject r = Object(rs[i], p);
                OnlyFields(r, p, "id", "nameKey", "tiles", "upkeep", "renewalPerAcre", "lane", "paved");
                string id = UniqueId(r, p, roads.ConvertAll(x => x.Id));
                var tiles = new List<int>();
                foreach (JToken t in NonEmptyArray(r, p, "tiles"))
                {
                    int tile = Int(t, Join(p, "tiles"));
                    if (tile < 0 || tile >= map.Tiles.Count) throw new ContentException(Join(p, "tiles"), "tile " + tile + " is not on the map");
                    if (map.Tiles[tile].Terrain == Terrain.Highway) throw new ContentException(Join(p, "tiles"), "the highway is the district's, not one of the six roads");
                    if (!seenTiles.Add(tile)) throw new ContentException(Join(p, "tiles"), "tile " + tile + " is on two roads");
                    tiles.Add(tile);
                }
                long upkeep = r["upkeep"] == null ? 0 : Money(r["upkeep"], Join(p, "upkeep"));
                long renewalAcre = Money(Required(r, p, "renewalPerAcre"), Join(p, "renewalPerAcre"));
                string lane = r["lane"] == null ? null : String(r["lane"], Join(p, "lane"));
                string paved = r["paved"] == null ? null : String(r["paved"], Join(p, "paved"));
                if (paved != null && paved != "link" && paved != "town") throw new ContentException(Join(p, "paved"), "must be link or town");
                if (lane != null && !System.Linq.Enumerable.Any(map.Lanes, x => x.Id.StartsWith(lane))) throw new ContentException(Join(p, "lane"), "no lane sections named '" + lane + "' on the map");
                roads.Add(new RoadWayDef(id, String(Required(r, p, "nameKey"), Join(p, "nameKey")), tiles, upkeep, renewalAcre, lane, paved));
            }
            if (roads.Count != 6 || roads[0].Id != RoadsDef.MainId) throw new ContentException(Join(root, "roads"), "must be the six roads, the main road first");
            if (treasury != null)
                foreach (LineDef l in treasury.Lines)
                    if (l.RoadId != null && roads.FindIndex(x => x.Id == l.RoadId) < 0) throw new ContentException("treasury.lines." + l.Id + ".road", "unknown road '" + l.RoadId + "' (roads.json)");
            return new RoadsDef(share, sanction, renewal, repair, life, reach, conditions, roads) { Traffic = Traffic(o, root), Avenue = Avenue(o, root) };
        }

        /// <summary>When a road is busy or jammed and what a jam costs (spec 053 §4).</summary>
        private static TrafficDef Traffic(JObject o, string root)
        {
            if (o["traffic"] == null) return null;
            string p = Join(root, "traffic");
            JObject t = Object(o["traffic"], p);
            OnlyFields(t, p, "busy", "jammed", "loadPeople", "loadKg", "busShare", "jamHaulage", "jamBus", "police");
            var d = new TrafficDef
            {
                Busy = Int(Required(t, p, "busy"), Join(p, "busy")), Jammed = Int(Required(t, p, "jammed"), Join(p, "jammed")), LoadPeople = Int(Required(t, p, "loadPeople"), Join(p, "loadPeople")),
                LoadGrams = Int(Required(t, p, "loadKg"), Join(p, "loadKg")) * 1000L, BusShare = Number(Required(t, p, "busShare"), Join(p, "busShare")),
                JamHaulage = Number(Required(t, p, "jamHaulage"), Join(p, "jamHaulage")), JamBus = Number(Required(t, p, "jamBus"), Join(p, "jamBus")),
            };
            Range(d.Busy, 1, 1000, Join(p, "busy"));
            Range(d.Jammed, d.Busy + 1, 2000, Join(p, "jammed"));
            Range(d.LoadPeople, 0, 1000, Join(p, "loadPeople"));
            if (d.LoadGrams < 1000) throw new ContentException(Join(p, "loadKg"), "must be at least 1");
            Range(d.BusShare, Fixed.Zero, Fixed.One, Join(p, "busShare"));
            Range(d.JamHaulage, Fixed.Zero, Fixed.One, Join(p, "jamHaulage"));
            Range(d.JamBus, Fixed.Zero, Fixed.One, Join(p, "jamBus"));
            if (t["police"] == null) return d; // traffic police (ADR 0381)
            string q = Join(p, "police");
            JObject c = Object(t["police"], q);
            OnlyFields(c, q, "room", "roads", "hour");
            d.Police = new TrafficPoliceDef { Room = Number(Required(c, q, "room"), Join(q, "room")), Roads = Int(Required(c, q, "roads"), Join(q, "roads")), Hour = Int(Required(c, q, "hour"), Join(q, "hour")) };
            Range(d.Police.Room, Fixed.Zero, Fixed.One, Join(q, "room"));
            Range(d.Police.Roads, 1, 100, Join(q, "roads"));
            Range(d.Police.Hour, 0, 23, Join(q, "hour"));
            return d;
        }

        /// <summary>An avenue's price, room, upkeep and time (spec 053 §4).</summary>
        private static AvenueDef Avenue(JObject o, string root)
        {
            if (o["avenue"] == null) return null;
            string p = Join(root, "avenue");
            JObject a = Object(o["avenue"], p);
            OnlyFields(a, p, "pricePerAcre", "times", "upkeepTimes", "hoursPerAcre", "minHours");
            var d = new AvenueDef
            {
                PricePerAcre = Money(Required(a, p, "pricePerAcre"), Join(p, "pricePerAcre")), Times = Int(Required(a, p, "times"), Join(p, "times")), UpkeepTimes = Int(Required(a, p, "upkeepTimes"), Join(p, "upkeepTimes")),
                HoursPerAcre = Int(Required(a, p, "hoursPerAcre"), Join(p, "hoursPerAcre")), MinHours = Int(Required(a, p, "minHours"), Join(p, "minHours")),
            };
            Range(d.Times, 2, 10, Join(p, "times"));
            Range(d.UpkeepTimes, 1, 10, Join(p, "upkeepTimes"));
            Range(d.HoursPerAcre, 1, 240, Join(p, "hoursPerAcre"));
            Range(d.MinHours, 1, 240, Join(p, "minHours"));
            return d;
        }
    }
}
