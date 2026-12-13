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
            OnlyFields(o, root, "councilShare", "sanctionDays", "renewalSeasons", "repairHours", "lifeSeasons", "petitionReach", "conditions", "roads");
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
            return new RoadsDef(share, sanction, renewal, repair, life, reach, conditions, roads);
        }
    }
}
