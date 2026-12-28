using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        private static TownDefs LoadTown(string json, MapDef map, TreasuryDef treasury)
        {
            const string root = "town";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "landUse", "homes", "estate", "secondary", "gate", "police", "fire", "embankment", "crimeSize", "river", "plants", "growth");
            const string lp = root + ".landUse", ep = root + ".estate", hp = root + ".homes";
            JObject h = Object(Required(o, root, "homes"), hp);
            OnlyFields(h, hp, "flatBaseRent", "floorRent", "bigBuilding", "terraceBelonging", "moveOutBelonging", "puccaValue", "oneFamilyHappiness", "shopRent", "shopJobs", "shopTenantChance", "shopTrades", "roadFrontScore", "shopFitOutShare");
            JObject l = Object(Required(o, root, "landUse"), lp);
            OnlyFields(l, lp, "feeRate", "inPlanValue");
            JObject e = Object(Required(o, root, "estate"), ep);
            OnlyFields(e, ep, "leaseYield");
            const string sp = root + ".secondary";
            JObject sc = Object(Required(o, root, "secondary"), sp);
            OnlyFields(sc, sp, "place", "work", "cost", "share", "buildHours", "upkeep", "reach", "capacity", "pupilsPerTeacher", "minTeachers", "years", "ageMin", "ageMax", "outsideBoost", "landValue");
            string work = String(Required(sc, sp, "work"), Join(sp, "work"));
            long cost = Money(Required(sc, sp, "cost"), Join(sp, "cost"));
            Sim.Core.Maths.Fixed share = Bounded(sc, sp, "share", "0.05", "1");
            if (treasury != null)
            {
                TownWorkDef found = null;
                foreach (TownWorkDef w in treasury.Works) if (w.Id == work) found = w;
                if (found == null) throw new ContentException(Join(sp, "work"), "unknown treasury work '" + work + "'");
                if (found.Cost != Sim.Core.Finance.Money.MulRate(cost, share)) throw new ContentException(Join(sp, "share"), "cost times share must equal the work's price (" + found.Cost + ")");
            }
            int ageMin = BoundedInt(sc, sp, "ageMin", 10, 17), ageMax = BoundedInt(sc, sp, "ageMax", 11, 17);
            if (ageMax < ageMin) throw new ContentException(Join(sp, "ageMax"), "must not be under ageMin");
            var secondary = new SecondaryDef
            {
                Tile = map == null ? 0 : PlotTile(sc, sp, "spare_plot", map), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(sc, sp, "buildHours", 1, 24 * 30), Upkeep = Money(Required(sc, sp, "upkeep"), Join(sp, "upkeep")),
                Reach = BoundedInt(sc, sp, "reach", 100, 10000), Capacity = BoundedInt(sc, sp, "capacity", 1, 1000),
                PupilsPerTeacher = BoundedInt(sc, sp, "pupilsPerTeacher", 1, 100), MinTeachers = BoundedInt(sc, sp, "minTeachers", 1, 10),
                Years = BoundedInt(sc, sp, "years", 1, 8), AgeMin = ageMin, AgeMax = ageMax,
                OutsideBoost = Bounded(sc, sp, "outsideBoost", "0", "1"), LandValue = Bounded(sc, sp, "landValue", "0", "0.3"),
            };
            var stations = new[] { Station(o, root, "police", treasury, map), Station(o, root, "fire", treasury, map) };
            const string xp = root + ".crimeSize";
            JObject x = Object(Required(o, root, "crimeSize"), xp);
            OnlyFields(x, xp, "above", "perResidents", "max");
            RiverDef river = River(o, root);
            const string qp = root + ".plants";
            JObject q = Object(Required(o, root, "plants"), qp);
            OnlyFields(q, qp, "treatmentHealth", "treatmentLandValue", "sewageLandValue");
            const string gp = root + ".gate";
            JObject gj = Object(Required(o, root, "gate"), gp);
            OnlyFields(gj, gp, "population", "jobs", "surplusCloses");
            const string wp = root + ".growth";
            JObject w0 = Object(Required(o, root, "growth"), wp);
            OnlyFields(w0, wp, "from", "span", "max", "slowFrom", "limit");
            var growth = new GrowthDef
            {
                From = BoundedInt(w0, wp, "from", 0, 5000), Span = BoundedInt(w0, wp, "span", 50, 5000), Max = Bounded(w0, wp, "max", "1", "10"),
                SlowFrom = BoundedInt(w0, wp, "slowFrom", 100, 20000), Limit = BoundedInt(w0, wp, "limit", 101, 20000),
            };
            if (growth.Limit <= growth.SlowFrom) throw new ContentException(Join(wp, "limit"), "must be over slowFrom");
            return new TownDefs
            {
                Growth = growth,
                Secondary = secondary,
                Stations = stations,
                Embankment = Embankment(o, root, treasury, map),
                River = river,
                TreatmentHealth = Bounded(q, qp, "treatmentHealth", "0", "0.1"), TreatmentLandValue = Bounded(q, qp, "treatmentLandValue", "0", "0.1"), SewageLandValue = Bounded(q, qp, "sewageLandValue", "0", "0.1"),
                CrimeSizeAbove = BoundedInt(x, xp, "above", 0, 100000), CrimeSizePer = BoundedInt(x, xp, "perResidents", 1, 1000), CrimeSizeMax = BoundedInt(x, xp, "max", 0, 100),
                Gate = new TownGateDef { Population = BoundedInt(gj, gp, "population", 50, 5000), Jobs = BoundedInt(gj, gp, "jobs", 1, 200), SurplusCloses = BoundedInt(gj, gp, "surplusCloses", 1, 8) },
                FeeRate = Bounded(l, lp, "feeRate", "0", "0.25"),
                InPlanValue = Bounded(l, lp, "inPlanValue", "0", "0.30"),
                LeaseYield = Bounded(e, ep, "leaseYield", "0.01", "0.05"),
                Homes = new HomesDef
                {
                    FlatBaseRent = Money(Required(h, hp, "flatBaseRent"), Join(hp, "flatBaseRent")),
                    FloorRent = FloorRent(h, hp),
                    ClearMasonDays = BoundedInt(Object(Required(h, hp, "bigBuilding"), Join(hp, "bigBuilding")), Join(hp, "bigBuilding"), "clearMasonDays", 0, 200),
                    TerraceBelonging = Bounded(h, hp, "terraceBelonging", "0", "0.10"),
                    MoveOutBelonging = Bounded(h, hp, "moveOutBelonging", "0", "0.25"),
                    PuccaValue = Money(Required(h, hp, "puccaValue"), Join(hp, "puccaValue")),
                    OneFamilyHappiness = BoundedInt(h, hp, "oneFamilyHappiness", 0, 5),
                    ShopRent = Money(Required(h, hp, "shopRent"), Join(hp, "shopRent")),
                    ShopJobs = BoundedInt(h, hp, "shopJobs", 0, 10),
                    ShopTenantChance = Bounded(h, hp, "shopTenantChance", "0", "1"),
                    ShopTrades = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(NonEmptyArray(h, hp, "shopTrades"), x => (string)x)),
                    RoadFrontScore = Bounded(h, hp, "roadFrontScore", "0", "0.20"),
                    ShopFitOutShare = Bounded(h, hp, "shopFitOutShare", "0", "1"),
                },
            };
        }

        /// <summary>Each floor's share of the ground floor's rent, from the ground up: four, and the ground floor's is 1.</summary>
        private static System.Collections.Generic.IReadOnlyList<Sim.Core.Maths.Fixed> FloorRent(JObject h, string hp)
        {
            string p = Join(hp, "floorRent");
            var a = Array(Required(h, hp, "floorRent"), p);
            if (a.Count != 4) throw new ContentException(p, "needs four floors");
            var floors = new Sim.Core.Maths.Fixed[4];
            for (int i = 0; i < 4; i++)
            {
                floors[i] = Number(a[i], Join(p, i.ToString()));
                if (floors[i] < Sim.Core.Maths.Fixed.Parse("0.5") || floors[i] > Sim.Core.Maths.Fixed.Parse("1.5")) throw new ContentException(Join(p, i.ToString()), "out of bounds [0.5, 1.5]");
            }
            if (floors[0] != Sim.Core.Maths.Fixed.One) throw new ContentException(p, "the ground floor's share is 1");
            return System.Array.AsReadOnly(floors);
        }

        private static RiverDef River(JObject o, string root)
        {
            string p = root + ".river";
            JObject j = Object(Required(o, root, "river"), p);
            OnlyFields(j, p, "step", "sewageLoad", "drainsShare", "effluent", "murkyBelow", "foulBelow", "environment", "bankLandValue", "canalYield");
            string ep = p + ".effluent";
            JObject e = Object(Required(j, p, "effluent"), ep);
            var loads = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int[]>>();
            foreach (var x in e.Properties())
                loads.Add(new System.Collections.Generic.KeyValuePair<string, int[]>(x.Name, Ints(e, ep, x.Name, 0, 100, 3)));
            int murky = BoundedInt(j, p, "murkyBelow", 1, 100), foul = BoundedInt(j, p, "foulBelow", 0, 100);
            if (foul >= murky) throw new ContentException(Join(p, "foulBelow"), "must be under murkyBelow");
            var bank = new Sim.Core.Maths.Fixed[3];
            var b = Array(Required(j, p, "bankLandValue"), Join(p, "bankLandValue"));
            if (b.Count != 3) throw new ContentException(Join(p, "bankLandValue"), "needs clean, murky and foul");
            for (int i = 0; i < 3; i++) bank[i] = Sim.Core.Maths.Fixed.Parse((string)b[i]);
            return new RiverDef
            {
                Step = BoundedInt(j, p, "step", 1, 100), SewageLoad = BoundedInt(j, p, "sewageLoad", 0, 100), DrainsShare = Bounded(j, p, "drainsShare", "0", "1"),
                Effluents = loads.AsReadOnly(), MurkyBelow = murky, FoulBelow = foul, Environment = Ints(j, p, "environment", 0, 100, 3), BankLandValue = bank,
                CanalYield = Bounded(j, p, "canalYield", "0", "0.5"),
            };
        }

        private static int[] Ints(JObject o, string path, string field, int min, int max, int count)
        {
            var a = Array(Required(o, path, field), Join(path, field));
            if (a.Count != count) throw new ContentException(Join(path, field), "needs " + count + " values");
            var r = new int[count];
            for (int i = 0; i < count; i++)
            {
                r[i] = (int)a[i];
                if (r[i] < min || r[i] > max) throw new ContentException(Index(Join(path, field), i), "must be " + min + " to " + max);
            }
            return r;
        }

        private static EmbankmentDef Embankment(JObject o, string root, TreasuryDef treasury, MapDef map)
        {
            string p = root + ".embankment";
            JObject s = Object(Required(o, root, "embankment"), p);
            OnlyFields(s, p, "place", "work", "cost", "share", "buildHours", "upkeep");
            string work = String(Required(s, p, "work"), Join(p, "work"));
            long cost = Money(Required(s, p, "cost"), Join(p, "cost"));
            Sim.Core.Maths.Fixed share = Bounded(s, p, "share", "0.05", "1");
            if (treasury != null)
            {
                TownWorkDef found = null;
                foreach (TownWorkDef w in treasury.Works) if (w.Id == work) found = w;
                if (found == null) throw new ContentException(Join(p, "work"), "unknown treasury work '" + work + "'");
                if (found.Cost != Sim.Core.Finance.Money.MulRate(cost, share)) throw new ContentException(Join(p, "share"), "cost times share must equal the work's price (" + found.Cost + ")");
            }
            return new EmbankmentDef
            {
                Tile = map == null ? 0 : PlotTile(s, p, "embankment_plot", map), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(s, p, "buildHours", 1, 24 * 30), Upkeep = Money(Required(s, p, "upkeep"), Join(p, "upkeep")),
            };
        }

        private static StationDef Station(JObject o, string root, string kind, TreasuryDef treasury, MapDef map)
        {
            string p = root + "." + kind;
            bool police = kind == "police";
            JObject s = Object(Required(o, root, kind), p);
            OnlyFields(s, p, police ? new[] { "place", "work", "cost", "share", "buildHours", "upkeep", "staff", "reach", "capacity", "gain" }
                : new[] { "place", "work", "cost", "share", "buildHours", "upkeep", "staff", "reach", "damageShare" });
            string work = String(Required(s, p, "work"), Join(p, "work"));
            long cost = Money(Required(s, p, "cost"), Join(p, "cost"));
            Sim.Core.Maths.Fixed share = Bounded(s, p, "share", "0.05", "1");
            if (treasury != null)
            {
                TownWorkDef found = null;
                foreach (TownWorkDef w in treasury.Works) if (w.Id == work) found = w;
                if (found == null) throw new ContentException(Join(p, "work"), "unknown treasury work '" + work + "'");
                if (found.Cost != Sim.Core.Finance.Money.MulRate(cost, share)) throw new ContentException(Join(p, "share"), "cost times share must equal the work's price (" + found.Cost + ")");
            }
            return new StationDef
            {
                Tile = map == null ? 0 : PlotTile(s, p, kind + "_plot", map), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(s, p, "buildHours", 1, 24 * 30), Upkeep = Money(Required(s, p, "upkeep"), Join(p, "upkeep")),
                Staff = BoundedInt(s, p, "staff", 1, 50), Reach = BoundedInt(s, p, "reach", 100, 10000),
                Capacity = police ? BoundedInt(s, p, "capacity", 1, 100000) : 0,
                Gain = police ? Bounded(s, p, "gain", "0", "1") : Sim.Core.Maths.Fixed.Zero,
                DamageShare = police ? Sim.Core.Maths.Fixed.Zero : Bounded(s, p, "damageShare", "0", "1"),
            };
        }
    }
}
