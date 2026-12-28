using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        private static TownDefs LoadTown(string json, MapDef map, TreasuryDef treasury, TownshipDef township)
        {
            const string root = "town";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "landUse", "homes", "estate", "secondary", "gate", "cityGate", "police", "fire", "embankment", "crimeSize", "river", "plants", "growth", "enlarge", "solarPark", "college", "hospital");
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
            const string cp = root + ".cityGate";
            JObject cj = Object(Required(o, root, "cityGate"), cp);
            OnlyFields(cj, cp, "population");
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
                Enlarge = Enlarge(o, root, treasury, township, secondary, stations[0]),
                SolarPark = SolarPark(o, root, treasury, map),
                College = College(o, root, treasury, map),
                Hospital = Hospital(o, root, treasury, map),
                Secondary = secondary,
                Stations = stations,
                Embankment = Embankment(o, root, treasury, map),
                River = river,
                TreatmentHealth = Bounded(q, qp, "treatmentHealth", "0", "0.1"), TreatmentLandValue = Bounded(q, qp, "treatmentLandValue", "0", "0.1"), SewageLandValue = Bounded(q, qp, "sewageLandValue", "0", "0.1"),
                CrimeSizeAbove = BoundedInt(x, xp, "above", 0, 100000), CrimeSizePer = BoundedInt(x, xp, "perResidents", 1, 1000), CrimeSizeMax = BoundedInt(x, xp, "max", 0, 100),
                Gate = new TownGateDef { Population = BoundedInt(gj, gp, "population", 50, 5000), Jobs = BoundedInt(gj, gp, "jobs", 1, 200), SurplusCloses = BoundedInt(gj, gp, "surplusCloses", 1, 8) },
                CityPopulation = BoundedInt(cj, cp, "population", 50, 5000),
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

        /// <summary>
        /// The buildings' steps (spec 047 §3.5). Each step becomes a work of the treasury, <c>share</c> of the building's price for its added places; a building the town makes itself also
        /// gets a construction kind with its materials and mason-days in the same proportion, and what the whole numbers leave over as fittings, so its price is exact.
        /// </summary>
        private static EnlargeDef Enlarge(JObject o, string root, TreasuryDef treasury, TownshipDef township, SecondaryDef secondary, StationDef police)
        {
            string p = root + ".enlarge";
            JObject j = Object(Required(o, root, "enlarge"), p);
            OnlyFields(j, p, "share", "hours", "suggestAt", "buildings");
            Sim.Core.Maths.Fixed share = Bounded(j, p, "share", "0.1", "1");
            int hours = BoundedInt(j, p, "hours", 1, 24 * 30);
            var works = new System.Collections.Generic.List<TownWorkDef>(treasury.Works);
            var kinds = new System.Collections.Generic.List<BuildKindDef>(township.Construction.Kinds);
            var list = new System.Collections.Generic.List<EnlargeBuildingDef>();
            var a = NonEmptyArray(j, p, "buildings");
            for (int n = 0; n < a.Count; n++)
            {
                string bp = Index(Join(p, "buildings"), n);
                JObject b = Object(a[n], bp);
                OnlyFields(b, bp, "id", "steps");
                string id = String(Required(b, bp, "id"), Join(bp, "id"));
                int building = System.Array.IndexOf(System.Linq.Enumerable.ToArray(Sim.Core.Town.RepairRules.Ids), id), built;
                string work;
                switch (building)
                {
                    case Sim.Core.Town.RepairRules.Clinic: work = "clinic"; built = township.Clinic.Capacity; break; // your gift built it: the town pays for its step from here on
                    case Sim.Core.Town.RepairRules.Hall: work = township.Civic[CivicDef.Hall].Work; built = township.Civic[CivicDef.Hall].Capacity; break;
                    case Sim.Core.Town.RepairRules.Playground: work = township.Civic[CivicDef.Playground].Work; built = township.Civic[CivicDef.Playground].Capacity; break;
                    case Sim.Core.Town.RepairRules.Police: work = police.Work; built = police.Capacity; break;
                    case Sim.Core.Town.RepairRules.Secondary: work = secondary.Work; built = secondary.Capacity; break;
                    case Sim.Core.Town.RepairRules.Recycling: work = township.Utilities.Steps[UtilityDef.Recycling].Work; built = township.Utilities.Steps[UtilityDef.Recycling].Capacity; break;
                    case Sim.Core.Town.RepairRules.Treatment: work = township.Utilities.Steps[UtilityDef.Treatment].Work; built = township.Utilities.Steps[UtilityDef.Treatment].Capacity; break;
                    case Sim.Core.Town.RepairRules.Sewage: work = township.Utilities.Steps[UtilityDef.Sewage].Work; built = township.Utilities.Steps[UtilityDef.Sewage].Capacity; break;
                    default: throw new ContentException(Join(bp, "id"), "no building '" + id + "' that can be enlarged");
                }
                TownWorkDef first = null;
                foreach (TownWorkDef w in treasury.Works) if (w.Id == work) first = w;
                long price = first == null ? township.Clinic.Share : first.Cost;
                BuildKindDef made = township.Construction.KindOfWork(work);
                var sa = NonEmptyArray(b, bp, "steps");
                var steps = new int[sa.Count];
                var ids = new string[sa.Count];
                for (int i = 0; i < steps.Length; i++)
                {
                    int before = i == 0 ? built : steps[i - 1];
                    steps[i] = (int)sa[i];
                    if (steps[i] <= before || steps[i] > 100000) throw new ContentException(Index(Join(bp, "steps"), i), "must be over " + before);
                    ids[i] = work + "_" + (i + 2);
                    long added = steps[i] - before, cost = Sim.Core.Finance.Money.MulRate(price * added / built, share);
                    works.Add(new TownWorkDef(ids[i], cost, first == null ? 100 : first.LifeSeasons));
                    if (made == null) continue;
                    Sim.Core.Maths.Fixed part = share.MulRatio(added, built);
                    System.Func<long, long> of = q => (part * Sim.Core.Maths.Fixed.FromRatio(q, 1)).FloorToLong();
                    var k = new BuildKindDef { Id = ids[i], Work = ids[i], Bricks = of(made.Bricks), Cement = of(made.Cement), Timber = of(made.Timber), Steel = of(made.Steel), MasonDays = System.Math.Max(1, (int)of(made.MasonDays)), Hours = hours };
                    ConstructionDef c = township.Construction;
                    long materials = 0;
                    for (int g = 0; g < Sim.Core.Town.ConstructionRules.Goods; g++) materials += Sim.Core.Town.ConstructionRules.Value(c, g, g == 0 ? k.Bricks : g == 1 ? k.Cement : g == 2 ? k.Timber : k.Steel);
                    k.Fittings = cost - materials - k.MasonDays * c.MasonDay;
                    if (k.Fittings < 0) throw new ContentException(Index(Join(bp, "steps"), i), "its materials and masons cost more than the step");
                    kinds.Add(k);
                }
                list.Add(new EnlargeBuildingDef { Building = building, Built = built, Steps = System.Array.AsReadOnly(steps), Works = System.Array.AsReadOnly(ids) });
            }
            treasury.Works = works.AsReadOnly();
            township.Construction.Kinds = kinds;
            return new EnlargeDef { Share = share, Hours = hours, SuggestAt = Bounded(j, p, "suggestAt", "0.5", "1"), Buildings = list.AsReadOnly() };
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

        private static SolarParkDef SolarPark(JObject o, string root, TreasuryDef treasury, MapDef map)
        {
            string p = root + ".solarPark";
            JObject s = Object(Required(o, root, "solarPark"), p);
            OnlyFields(s, p, "place", "work", "cost", "share", "buildHours", "upkeep", "powerCut", "makes", "sellShare", "environment");
            string work = DistrictWork(s, p, treasury, out long cost, out Sim.Core.Maths.Fixed share);
            return new SolarParkDef
            {
                Tile = map == null ? 0 : PlotTile(s, p, "solar_plot", map), Tiles = Acres(map, "solar_plot"), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(s, p, "buildHours", 1, 24 * 30), Upkeep = Money(Required(s, p, "upkeep"), Join(p, "upkeep")),
                PowerCut = Bounded(s, p, "powerCut", "0", "0.8"), Makes = Money(Required(s, p, "makes"), Join(p, "makes")), SellShare = Bounded(s, p, "sellShare", "0", "1"),
                Environment = BoundedInt(s, p, "environment", 0, 100),
            };
        }

        /// <summary>A district build's work, its whole cost and the town's share, which must be the treasury work's price.</summary>
        private static string DistrictWork(JObject s, string p, TreasuryDef treasury, out long cost, out Sim.Core.Maths.Fixed share)
        {
            string work = String(Required(s, p, "work"), Join(p, "work"));
            cost = Money(Required(s, p, "cost"), Join(p, "cost"));
            share = Bounded(s, p, "share", "0.05", "1");
            if (treasury == null) return work;
            TownWorkDef found = null;
            foreach (TownWorkDef w in treasury.Works) if (w.Id == work) found = w;
            if (found == null) throw new ContentException(Join(p, "work"), "unknown treasury work '" + work + "'");
            if (found.Cost != Sim.Core.Finance.Money.MulRate(cost, share)) throw new ContentException(Join(p, "share"), "cost times share must equal the work's price (" + found.Cost + ")");
            return work;
        }

        /// <summary>Every acre of a building of more than one: each carries a place of its kind, west to east.</summary>
        private static System.Collections.Generic.IReadOnlyList<int> Acres(MapDef map, string kind)
        {
            var tiles = new System.Collections.Generic.List<int>();
            if (map != null) foreach (PlaceDef x in map.Places) if (x.Kind == kind) tiles.Add(x.Tile);
            tiles.Sort();
            return tiles.AsReadOnly();
        }

        private static CollegeDef College(JObject o, string root, TreasuryDef treasury, MapDef map)
        {
            string p = root + ".college";
            JObject s = Object(Required(o, root, "college"), p);
            OnlyFields(s, p, "place", "work", "cost", "share", "buildHours", "upkeep", "places", "intake", "years", "ageMin", "ageMax", "familyFee", "familyAgeMax", "outsideBoost", "trainedSkill", "subjects", "landValue", "landReach");
            string work = DistrictWork(s, p, treasury, out long cost, out Sim.Core.Maths.Fixed share);
            int[] subjects = Ints(s, p, "subjects", 0, 100, 3);
            if (subjects[0] + subjects[1] + subjects[2] != 100) throw new ContentException(Join(p, "subjects"), "must add up to 100");
            int from = BoundedInt(s, p, "ageMin", 18, 60), to = BoundedInt(s, p, "ageMax", 18, 60);
            if (to < from) throw new ContentException(Join(p, "ageMax"), "must not be under ageMin");
            return new CollegeDef
            {
                Tile = map == null ? 0 : PlotTile(s, p, "college_plot", map), Tiles = Acres(map, "college_plot"), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(s, p, "buildHours", 1, 24 * 30), Upkeep = Money(Required(s, p, "upkeep"), Join(p, "upkeep")),
                Places = BoundedInt(s, p, "places", 1, 1000), Intake = BoundedInt(s, p, "intake", 1, 1000), Years = BoundedInt(s, p, "years", 1, 8), AgeMin = from, AgeMax = to,
                FamilyFee = Money(Required(s, p, "familyFee"), Join(p, "familyFee")), FamilyAgeMax = BoundedInt(s, p, "familyAgeMax", from, 60),
                OutsideBoost = Bounded(s, p, "outsideBoost", "0", "2"), TrainedSkill = BoundedInt(s, p, "trainedSkill", 0, 100),
                TeacherShare = subjects[0], EngineerShare = subjects[1], DoctorShare = subjects[2], LandValue = Bounded(s, p, "landValue", "0", "0.2"), LandReach = BoundedInt(s, p, "landReach", 100, 100000),
            };
        }

        private static HospitalDef Hospital(JObject o, string root, TreasuryDef treasury, MapDef map)
        {
            string p = root + ".hospital";
            JObject s = Object(Required(o, root, "hospital"), p);
            OnlyFields(s, p, "place", "work", "cost", "share", "buildHours", "upkeep", "places", "minCondition", "sickCut", "lossCut", "gainBoost", "deathCut", "epidemicDays", "epidemicFactor");
            string work = DistrictWork(s, p, treasury, out long cost, out Sim.Core.Maths.Fixed share);
            return new HospitalDef
            {
                Tile = map == null ? 0 : PlotTile(s, p, "hospital_plot", map), Tiles = Acres(map, "hospital_plot"), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(s, p, "buildHours", 1, 24 * 30), Upkeep = Money(Required(s, p, "upkeep"), Join(p, "upkeep")),
                Places = BoundedInt(s, p, "places", 1, 100000), MinCondition = Bounded(s, p, "minCondition", "0", "1"),
                SickCut = Bounded(s, p, "sickCut", "0", "0.9"), LossCut = Bounded(s, p, "lossCut", "0", "0.9"), GainBoost = Bounded(s, p, "gainBoost", "0", "2"), DeathCut = Bounded(s, p, "deathCut", "0", "0.9"),
                EpidemicDays = BoundedInt(s, p, "epidemicDays", 1, 30), EpidemicFactor = Bounded(s, p, "epidemicFactor", "0", "1"),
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
