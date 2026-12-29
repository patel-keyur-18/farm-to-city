using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary>Loads <c>crops.json</c>, <c>farming.json</c>, <c>trees.json</c> and <c>founder.json</c> (spec 003 §4).</summary>
        private static FarmDefs LoadFarmDefs(string cropsJson, string farmingJson, string treesJson, string founderJson,
            MarketDefs market, WeatherSet weather)
        {
            List<CropDef> crops;
            List<GardenCropDef> garden;
            LoadCrops(cropsJson, market, out crops, out garden);
            List<FertiliserDef> fertilisers;
            PestRiskDef pests;
            FarmDef farm = LoadFarming(farmingJson, market, weather, crops, out fertilisers, out pests);
            List<TreeDef> trees = LoadTrees(treesJson, market);
            List<DietPlanDef> plans;
            List<WorkHoursDef> hours;
            FounderDef founder = LoadFounder(founderJson, out plans, out hours);
            return new FarmDefs(crops, garden, farm, fertilisers, trees, founder, plans, hours, pests);
        }

        private static void LoadCrops(string json, MarketDefs market, out List<CropDef> crops, out List<GardenCropDef> garden)
        {
            const string root = "crops";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "crops", "gardenCrops");
            crops = new List<CropDef>();
            List<JToken> tokens = NonEmptyArray(o, root, "crops");
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".crops", i);
                JObject c = Object(tokens[i], p);
                OnlyFields(c, p, "id", "nameKey", "outputGood", "seedGood", "sowSeasons", "growthMinutes", "seasonYieldPerAcre",
                    "seedPerAcrePerSeason", "moistureMin", "moistureMax", "labourPerAcrePerDay", "fertilityPerSeason", "canSaveSeed",
                    "savedSeedLossPerSeason", "savedSeedFloor", "strawPerKg", "fodder", "era");
                string id = UniqueId(c, p, crops.ConvertAll(x => x.Id));
                bool fodder = c["fodder"] != null;
                if (fodder && c["outputGood"] != null) throw new ContentException(p + ".outputGood", "a fodder crop is cut for the animals, never harvested");
                int output = fodder ? -1 : GoodRef(c, p, "outputGood", market, GoodKind.Produce);
                int seed = GoodRef(c, p, "seedGood", market, GoodKind.Input);
                bool[] seasons = Seasons(c, p, "sowSeasons");
                int minutes = Int(Required(c, p, "growthMinutes"), p + ".growthMinutes");
                Range(minutes, 1, 20160, p + ".growthMinutes");
                Fixed yield = Number(Required(c, p, "seasonYieldPerAcre"), p + ".seasonYieldPerAcre");
                if (yield <= Fixed.Zero) throw new ContentException(p + ".seasonYieldPerAcre", "must be more than 0");
                Fixed seedKg = Bounded(c, p, "seedPerAcrePerSeason", "0", "100000");
                Fixed mMin = Bounded(c, p, "moistureMin", "0", "100");
                Fixed mMax = Bounded(c, p, "moistureMax", "0", "100");
                if (mMin <= Fixed.Zero || mMin >= mMax || mMax >= Fixed.FromInt(100))
                    throw new ContentException(p + ".moistureMin", "needs 0 < moistureMin < moistureMax < 100");
                bool canSave = Bool(Required(c, p, "canSaveSeed"), p + ".canSaveSeed");
                Fixed loss = Fixed.Zero, floor = Fixed.One;
                if (canSave)
                {
                    loss = Bounded(c, p, "savedSeedLossPerSeason", "0", "0.5");
                    floor = Bounded(c, p, "savedSeedFloor", "0.5", "1");
                }
                crops.Add(new CropDef(id, String(Required(c, p, "nameKey"), p + ".nameKey"), output, seed, seasons, minutes, yield, seedKg,
                    mMin, mMax, Bounded(c, p, "labourPerAcrePerDay", "0", "24"), Bounded(c, p, "fertilityPerSeason", "-20", "20"),
                    canSave, loss, floor) { StrawPerKg = c["strawPerKg"] == null ? Fixed.Zero : Bounded(c, p, "strawPerKg", "0", "5"),
                    CutSeasons = fodder ? CutSeasons(c, p, seasons) : null, Era = c["era"] == null ? null : String(c["era"], p + ".era") });
            }

            garden = new List<GardenCropDef>();
            List<JToken> gTokens = NonEmptyArray(o, root, "gardenCrops");
            for (int i = 0; i < gTokens.Count; i++)
            {
                string p = Index(root + ".gardenCrops", i);
                JObject g = Object(gTokens[i], p);
                OnlyFields(g, p, "id", "nameKey", "good", "seedGood", "growthMinutes", "harvestKg", "seedGramsPerSowing");
                string id = UniqueId(g, p, garden.ConvertAll(x => x.Id));
                int minutes = Int(Required(g, p, "growthMinutes"), p + ".growthMinutes");
                Range(minutes, 1, 120, p + ".growthMinutes");
                Fixed kg = Number(Required(g, p, "harvestKg"), p + ".harvestKg");
                if (kg <= Fixed.Zero) throw new ContentException(p + ".harvestKg", "must be more than 0");
                int seedGrams = Int(Required(g, p, "seedGramsPerSowing"), p + ".seedGramsPerSowing");
                Range(seedGrams, 0, 100000, p + ".seedGramsPerSowing");
                garden.Add(new GardenCropDef(id, String(Required(g, p, "nameKey"), p + ".nameKey"),
                    GoodRef(g, p, "good", market, GoodKind.Produce), GoodRef(g, p, "seedGood", market, GoodKind.Input),
                    minutes, kg.MulRatio(1000, 1).RoundToLong(), seedGrams));
            }
        }

        private static FarmDef LoadFarming(string json, MarketDefs market, WeatherSet weather, List<CropDef> crops,
            out List<FertiliserDef> fertilisers, out PestRiskDef pests)
        {
            const string root = "farming";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "farm", "fertilisers", "pests", "irrigation", "equipment", "orchard"); // irrigation, equipment, orchard: their own loaders, after the eras
            string fp = root + ".farm";
            JObject f = Object(Required(o, root, "farm"), fp);
            OnlyFields(f, fp, "yieldCap", "careCap", "toolsFactor", "weatherYieldFactor", "waterDryFloor", "waterWetFloor",
                "bucketHoursPerMoisturePoint", "gardenSeasonOutputKg", "readyGraceHours", "wetWeathers");

            // Stored in the declared order of the weather types, never in JSON object order.
            string wp = fp + ".weatherYieldFactor";
            JObject w = Object(Required(f, fp, "weatherYieldFactor"), wp);
            var factors = new Fixed?[weather.Types.Count];
            foreach (JProperty prop in w.Properties())
            {
                int k = weather.IndexOf(prop.Name);
                if (k < 0) throw new ContentException(Join(wp, prop.Name), "unknown weather id");
                factors[k] = Number(prop.Value, Join(wp, prop.Name));
                Range(factors[k].Value, Fixed.Zero, Fixed.Parse("1.2"), Join(wp, prop.Name));
            }
            var list = new List<Fixed>();
            for (int k = 0; k < factors.Length; k++)
            {
                if (factors[k] == null) throw new ContentException(wp, "missing weather id '" + weather.Types[k].Id + "'");
                list.Add(factors[k].Value);
            }
            int grace = Int(Required(f, fp, "readyGraceHours"), fp + ".readyGraceHours");
            Range(grace, 0, 720, fp + ".readyGraceHours");
            Fixed gardenKg = Number(Required(f, fp, "gardenSeasonOutputKg"), fp + ".gardenSeasonOutputKg");
            if (gardenKg <= Fixed.Zero) throw new ContentException(fp + ".gardenSeasonOutputKg", "must be more than 0");
            var farm = new FarmDef(Bounded(f, fp, "yieldCap", "1", "3"), Bounded(f, fp, "careCap", "1", "1.5"),
                Bounded(f, fp, "toolsFactor", "0.5", "2"), list, Bounded(f, fp, "waterDryFloor", "0", "1"),
                Bounded(f, fp, "waterWetFloor", "0", "1"), Bounded(f, fp, "bucketHoursPerMoisturePoint", "0", "2"),
                gardenKg.MulRatio(1000, 1).RoundToLong(), grace * 3600L);

            fertilisers = new List<FertiliserDef>();
            List<JToken> tokens = NonEmptyArray(o, root, "fertilisers");
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".fertilisers", i);
                JObject x = Object(tokens[i], p);
                OnlyFields(x, p, "id", "good", "kgPerAcrePerSeason", "yieldFactor", "fertilityPerSeason", "dryingFactor");
                string id = UniqueId(x, p, fertilisers.ConvertAll(y => y.Id));
                int good = x["good"] == null ? -1 : GoodRef(x, p, "good", market, GoodKind.Input);
                fertilisers.Add(new FertiliserDef(id, good, Bounded(x, p, "kgPerAcrePerSeason", "0", "100000"),
                    Bounded(x, p, "yieldFactor", "0.5", "2"), Bounded(x, p, "fertilityPerSeason", "-20", "20"),
                    x["dryingFactor"] == null ? Fixed.One : Bounded(x, p, "dryingFactor", "0.5", "1")));
            }
            if (fertilisers.Find(x => x.Id == "none" && x.Good < 0) == null)
                throw new ContentException(root + ".fertilisers", "needs 'none' (no good)");

            // Wet weathers (spec 003 §3.8): stored per weather index.
            var wet = new bool[weather.Types.Count];
            List<JToken> wetIds = Array(Required(f, fp, "wetWeathers"), fp + ".wetWeathers");
            for (int i = 0; i < wetIds.Count; i++)
            {
                string id = String(wetIds[i], Index(fp + ".wetWeathers", i));
                int k = weather.IndexOf(id);
                if (k < 0) throw new ContentException(Index(fp + ".wetWeathers", i), "unknown weather id '" + id + "'");
                wet[k] = true;
            }

            string pp = root + ".pests";
            JObject pj = Object(Required(o, root, "pests"), pp);
            OnlyFields(pj, pp, "baseRisk", "monocultureStep", "monocultureMaxRepeats", "wetStep", "sprayGood", "sprayMlPerAcrePerSeason",
                "sprayRiskFactor", "sprayDamageFactor", "outbreakHealthMin", "outbreakHealthMax", "severeShare", "severeHealth");
            string bp = pp + ".baseRisk";
            JObject br = Object(Required(pj, pp, "baseRisk"), bp);
            var risk = new Fixed?[crops.Count];
            foreach (JProperty prop in br.Properties())
            {
                int c = crops.FindIndex(x => x.Id == prop.Name);
                if (c < 0) throw new ContentException(Join(bp, prop.Name), "unknown crop '" + prop.Name + "'");
                risk[c] = Number(prop.Value, Join(bp, prop.Name));
                Range(risk[c].Value, Fixed.Zero, Fixed.One, Join(bp, prop.Name));
            }
            var riskList = new List<Fixed>();
            for (int c = 0; c < crops.Count; c++)
            {
                if (risk[c] == null) throw new ContentException(bp, "missing crop '" + crops[c].Id + "'");
                riskList.Add(risk[c].Value);
            }
            int repeats = Int(Required(pj, pp, "monocultureMaxRepeats"), pp + ".monocultureMaxRepeats");
            Range(repeats, 0, 10, pp + ".monocultureMaxRepeats");
            Fixed min = Bounded(pj, pp, "outbreakHealthMin", "0", "1"), max = Bounded(pj, pp, "outbreakHealthMax", "0", "1");
            if (min > max) throw new ContentException(pp + ".outbreakHealthMax", "must be at least outbreakHealthMin");
            pests = new PestRiskDef(riskList, Bounded(pj, pp, "monocultureStep", "0", "2"), repeats, Bounded(pj, pp, "wetStep", "0", "5"), wet,
                GoodRef(pj, pp, "sprayGood", market, GoodKind.Input), Bounded(pj, pp, "sprayMlPerAcrePerSeason", "0", "100000"),
                Bounded(pj, pp, "sprayRiskFactor", "0", "1"), Bounded(pj, pp, "sprayDamageFactor", "0", "1"), min, max,
                Bounded(pj, pp, "severeShare", "0", "1"), Bounded(pj, pp, "severeHealth", "0", "1"));
            return farm;
        }

        private static List<TreeDef> LoadTrees(string json, MarketDefs market)
        {
            const string root = "trees";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "trees");
            var trees = new List<TreeDef>();
            List<JToken> tokens = NonEmptyArray(o, root, "trees");
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".trees", i);
                JObject t = Object(tokens[i], p);
                OnlyFields(t, p, "id", "nameKey", "saplingGood", "fruitGood", "growthMinutes", "fruitingSeasons", "batchYieldPerTree",
                    "harvestLimit", "terrain", "shade");
                string id = UniqueId(t, p, trees.ConvertAll(x => x.Id));
                int sapling = GoodRef(t, p, "saplingGood", market, GoodKind.Input);
                if (market.Goods[sapling].Unit != GoodUnit.Each) throw new ContentException(p + ".saplingGood", "a sapling is sold each");
                int minutes = Int(Required(t, p, "growthMinutes"), p + ".growthMinutes");
                Range(minutes, 1, 1_000_000, p + ".growthMinutes");
                Fixed kg = Number(Required(t, p, "batchYieldPerTree"), p + ".batchYieldPerTree");
                if (kg <= Fixed.Zero) throw new ContentException(p + ".batchYieldPerTree", "must be more than 0");
                int limit = Int(Required(t, p, "harvestLimit"), p + ".harvestLimit");
                Range(limit, 0, 1000, p + ".harvestLimit");
                string terrain = String(Required(t, p, "terrain"), p + ".terrain");
                if (terrain != "any" && terrain != "hill") throw new ContentException(p + ".terrain", "expected any or hill");
                trees.Add(new TreeDef(id, String(Required(t, p, "nameKey"), p + ".nameKey"), sapling,
                    GoodRef(t, p, "fruitGood", market, GoodKind.Produce), minutes, Seasons(t, p, "fruitingSeasons"),
                    kg.MulRatio(1000, 1).RoundToLong(), limit, terrain == "hill", Bounded(t, p, "shade", "0", "0.3")));
            }
            return trees;
        }

        private static FounderDef LoadFounder(string json, out List<DietPlanDef> plans, out List<WorkHoursDef> hours)
        {
            const string root = "founder";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "founder", "dietPlans", "workHours", "family"); // family: spec 035, LoadFamily

            plans = new List<DietPlanDef>();
            List<JToken> pTokens = NonEmptyArray(o, root, "dietPlans");
            for (int i = 0; i < pTokens.Count; i++)
            {
                string p = Index(root + ".dietPlans", i);
                JObject d = Object(pTokens[i], p);
                OnlyFields(d, p, "id", "nameKey", "costPerSeason", "nutrition", "foodShare");
                string id = UniqueId(d, p, plans.ConvertAll(x => x.Id));
                long cost = Money(Required(d, p, "costPerSeason"), p + ".costPerSeason");
                if (id == DietPlanDef.SubsistenceId && cost != 0) throw new ContentException(p + ".costPerSeason", "subsistence costs 0");
                plans.Add(new DietPlanDef(id, String(Required(d, p, "nameKey"), p + ".nameKey"), cost,
                    Bounded(d, p, "nutrition", "0.8", "1.05"), Bounded(d, p, "foodShare", "0", "1")));
            }
            if (plans.Find(x => x.Id == DietPlanDef.SubsistenceId) == null)
                throw new ContentException(root + ".dietPlans", "needs '" + DietPlanDef.SubsistenceId + "'");

            hours = new List<WorkHoursDef>();
            List<JToken> hTokens = NonEmptyArray(o, root, "workHours");
            for (int i = 0; i < hTokens.Count; i++)
            {
                string p = Index(root + ".workHours", i);
                JObject h = Object(hTokens[i], p);
                OnlyFields(h, p, "id", "hours", "fatigueChange");
                string id = UniqueId(h, p, hours.ConvertAll(x => x.Id));
                hours.Add(new WorkHoursDef(id, Bounded(h, p, "hours", "0", "14"), Bounded(h, p, "fatigueChange", "-1", "1")));
            }
            if (hours.Find(x => x.Id == WorkHoursDef.NormalId) == null)
                throw new ContentException(root + ".workHours", "needs '" + WorkHoursDef.NormalId + "'");

            string fp = root + ".founder";
            JObject f = Object(Required(o, root, "founder"), fp);
            OnlyFields(f, fp, "startDietPlan", "startWorkHours", "maxFatigue", "recoveryPerDay", "goodNutrition", "nutritionPenalty",
                "safeFatigue", "fatiguePenalty", "minHealth", "sickChanceAtMinHealth", "dayLabourWagePerHour", "noWarmClothingPenalty",
                "medicineCost", "medicineHealthGain", "startDayLabourShare", "startEatFromStore");
            int share = Int(Required(f, fp, "startDayLabourShare"), fp + ".startDayLabourShare");
            if (share % 25 != 0 || share < 0 || share > 100) throw new ContentException(fp + ".startDayLabourShare", "must be 0, 25, 50, 75 or 100");
            long wage = Money(Required(f, fp, "dayLabourWagePerHour"), fp + ".dayLabourWagePerHour");
            if (wage <= 0) throw new ContentException(fp + ".dayLabourWagePerHour", "must be more than 0");
            long medicine = Money(Required(f, fp, "medicineCost"), fp + ".medicineCost");
            if (medicine <= 0) throw new ContentException(fp + ".medicineCost", "must be more than 0");
            return new FounderDef(Ref(f, fp, "startDietPlan", plans.ConvertAll(x => x.Id)), Ref(f, fp, "startWorkHours", hours.ConvertAll(x => x.Id)),
                Bounded(f, fp, "maxFatigue", "0", "1"), Bounded(f, fp, "recoveryPerDay", "0", "1"), Bounded(f, fp, "goodNutrition", "0", "1"),
                Bounded(f, fp, "nutritionPenalty", "0", "1"), Bounded(f, fp, "safeFatigue", "0", "1"), Bounded(f, fp, "fatiguePenalty", "0", "1"),
                Bounded(f, fp, "minHealth", "0", "1"), Bounded(f, fp, "sickChanceAtMinHealth", "0", "1"), wage,
                Bounded(f, fp, "noWarmClothingPenalty", "0", "1"), medicine, Bounded(f, fp, "medicineHealthGain", "0", "1"),
                share, Bool(Required(f, fp, "startEatFromStore"), fp + ".startEatFromStore"));
        }

        /// <summary>A good reference that must be of the given kind.</summary>
        private static int GoodRef(JObject o, string path, string name, MarketDefs market, GoodKind kind)
        {
            int g = Ref(o, path, name, GoodIds(market));
            if (market.Goods[g].Kind != kind)
                throw new ContentException(Join(path, name), "'" + market.Goods[g].Id + "' must be " + (kind == GoodKind.Produce ? "a produce" : "an input") + " good");
            return g;
        }

        /// <summary>A fodder crop's cut seasons (spec 012 §3.8b): at least one of its sowing seasons among them.</summary>
        private static bool[] CutSeasons(JObject c, string p, bool[] sow)
        {
            string fp = Join(p, "fodder");
            JObject f = Object(c["fodder"], fp);
            OnlyFields(f, fp, "cutSeasons");
            bool[] cut = Seasons(f, fp, "cutSeasons");
            bool overlap = false;
            for (int s = 0; s < cut.Length; s++) overlap |= sow[s] && cut[s];
            if (!overlap) throw new ContentException(Join(fp, "cutSeasons"), "must include a sowing season");
            if (c["canSaveSeed"] != null && Bool(c["canSaveSeed"], p + ".canSaveSeed")) throw new ContentException(p + ".canSaveSeed", "fodder seed isn't saved");
            return cut;
        }

        /// <summary>
        /// The <c>irrigation</c> block of <c>farming.json</c> (spec 013 §3.1, ADR 0086, ADR 0087), read after the eras it names: the
        /// pump and the borewell (the acres each waters, its floor, power), the canal (fee, floor, dry seasons, where it runs) and drip.
        /// </summary>
        private static IrrigationDef LoadIrrigation(string json, List<BuildingDef> buildings, MapDef map, OnboardingDefs onboarding)
        {
            const string root = "farming";
            JObject o = Object(Parse(json, root), root);
            string p = Join(root, "irrigation");
            JObject d = Object(Required(o, root, "irrigation"), p);
            OnlyFields(d, p, "pump", "borewell", "canal", "drip");
            int Building(JObject x, string xp)
            {
                string id = String(Required(x, xp, "building"), Join(xp, "building"));
                int b = buildings.FindIndex(y => y.Id == id);
                if (b < 0) throw new ContentException(Join(xp, "building"), "unknown building '" + id + "'");
                return b;
            }
            int Era(JObject x, string xp)
            {
                string id = String(Required(x, xp, "unlockEra"), Join(xp, "unlockEra"));
                if (onboarding == null) return 0;
                for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == id) return i;
                throw new ContentException(Join(xp, "unlockEra"), "unknown era '" + id + "'");
            }
            PumpedDef Pumped(string name)
            {
                string xp = Join(p, name);
                JObject x = Object(Required(d, p, name), xp);
                OnlyFields(x, xp, "building", "unlockEra", "acres", "moistureFloor", "powerPerAcreSeason", "solarCost", "solarCut");
                return new PumpedDef
                {
                    Building = Building(x, xp), UnlockEra = Era(x, xp), Acres = BoundedInt(x, xp, "acres", 1, 40),
                    MoistureFloor = Bounded(x, xp, "moistureFloor", "0", "100"), PowerPerAcreSeason = Money(Required(x, xp, "powerPerAcreSeason"), Join(xp, "powerPerAcreSeason")),
                    SolarCost = Money(Required(x, xp, "solarCost"), Join(xp, "solarCost")), SolarCut = Bounded(x, xp, "solarCut", "0", "1"),
                };
            }

            string cp = Join(p, "canal");
            JObject c = Object(Required(d, p, "canal"), cp);
            OnlyFields(c, cp, "building", "unlockEra", "feePerAcreSeason", "moistureFloor", "drySeasons", "row", "fromColumn", "toColumn");
            var canal = new CanalDef
            {
                Building = Building(c, cp), UnlockEra = Era(c, cp), FeePerAcreSeason = Money(Required(c, cp, "feePerAcreSeason"), Join(cp, "feePerAcreSeason")),
                MoistureFloor = Bounded(c, cp, "moistureFloor", "0", "100"), DrySeasons = Seasons(c, cp, "drySeasons"),
                Row = BoundedInt(c, cp, "row", 0, map.Height - 2), FromColumn = BoundedInt(c, cp, "fromColumn", 0, map.Width - 1),
                ToColumn = BoundedInt(c, cp, "toColumn", 0, map.Width - 1),
            };
            if (canal.ToColumn < canal.FromColumn) throw new ContentException(Join(cp, "toColumn"), "must be at least fromColumn");

            string dp = Join(p, "drip");
            JObject r = Object(Required(d, p, "drip"), dp);
            OnlyFields(r, dp, "building", "unlockEra", "subsidyShare", "subsidyAcres", "powerPerAcreSeason", "upkeepShare", "fertigationBonus", "careCutHoursPerDay");
            var drip = new DripDef
            {
                Building = Building(r, dp), UnlockEra = Era(r, dp), SubsidyShare = Bounded(r, dp, "subsidyShare", "0", "1"),
                SubsidyAcres = BoundedInt(r, dp, "subsidyAcres", 0, 40), PowerPerAcreSeason = Money(Required(r, dp, "powerPerAcreSeason"), Join(dp, "powerPerAcreSeason")),
                UpkeepShare = Bounded(r, dp, "upkeepShare", "0", "1"), FertigationBonus = Bounded(r, dp, "fertigationBonus", "0", "1"),
                CareCutHoursPerDay = Bounded(r, dp, "careCutHoursPerDay", "0", "24"),
            };
            return new IrrigationDef { Pump = Pumped("pump"), Borewell = Pumped("borewell"), Canal = canal, Drip = drip };
        }

        /// <summary>The equipment ladder (spec 013 §3.2), or null when <c>farming.json</c> has none.</summary>
        internal static EquipmentDefs LoadEquipment(string json, LivestockDefs livestock, MapDef map, OnboardingDefs onboarding)
        {
            const string root = "farming";
            JObject o = Object(Parse(json, root), root);
            if (o["equipment"] == null) return null;
            string p = Join(root, "equipment");
            JObject d = Object(o["equipment"], p);
            OnlyFields(d, p, "machines", "bullock", "breakdownMaintained", "breakdownSkipped", "repairShare", "resaleShare", "customFeeShare", "customWear", "workFromHour", "workToHour", "parkTile");
            int Era(JObject x, string xp)
            {
                string id = String(Required(x, xp, "unlockEra"), Join(xp, "unlockEra"));
                if (onboarding == null) return 0;
                for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == id) return i;
                throw new ContentException(Join(xp, "unlockEra"), "unknown era '" + id + "'");
            }
            if (livestock == null) throw new ContentException(p, "machines need livestock content for the bullocks");
            string bullockId = String(Required(d, p, "bullock"), Join(p, "bullock"));
            int bullock = livestock.IndexOfAnimal(bullockId);
            if (bullock < 0 || !livestock.Animals[bullock].Draught) throw new ContentException(Join(p, "bullock"), "must be a draught animal in livestock.json");

            var machines = new List<MachineDef>();
            List<JToken> tokens = NonEmptyArray(d, p, "machines");
            for (int i = 0; i < tokens.Count; i++)
            {
                string mp = Index(Join(p, "machines"), i);
                JObject m = Object(tokens[i], mp);
                OnlyFields(m, mp, "id", "nameKey", "unlockEra", "price", "lifeSeasons", "bullocks", "leasePerSeason", "hirePerDay", "maintenanceShare",
                    "dieselPerAcreSeason", "acres", "labourCut", "tools", "cartKg", "customAcresPerDay", "loan", "trip", "needsOperator", "operatorHoursPerAcre", "operatorWage");
                bool tempo = m["trip"] != null;
                var def = new MachineDef
                {
                    Id = UniqueId(m, mp, machines.ConvertAll(x => x.Id)), NameKey = String(Required(m, mp, "nameKey"), Join(mp, "nameKey")), UnlockEra = Era(m, mp),
                    Price = Money(Required(m, mp, "price"), Join(mp, "price")), LifeSeasons = BoundedInt(m, mp, "lifeSeasons", 1, 400),
                    Bullocks = BoundedInt(m, mp, "bullocks", 0, 4), LeasePerSeason = Money(Required(m, mp, "leasePerSeason"), Join(mp, "leasePerSeason")),
                    HirePerDay = Money(Required(m, mp, "hirePerDay"), Join(mp, "hirePerDay")), MaintenanceShare = Bounded(m, mp, "maintenanceShare", "0", "0.5"),
                    DieselPerAcreSeason = Money(Required(m, mp, "dieselPerAcreSeason"), Join(mp, "dieselPerAcreSeason")), Acres = BoundedInt(m, mp, "acres", tempo ? 0 : 1, 200),
                    LabourCut = Bounded(m, mp, "labourCut", "0", "0.9"), Tools = Bounded(m, mp, "tools", "1", "1.5"), CartKg = BoundedInt(m, mp, "cartKg", 0, 10000), CustomAcresPerDay = BoundedInt(m, mp, "customAcresPerDay", 0, 100),
                    Loan = Bool(Required(m, mp, "loan"), Join(mp, "loan")),
                };
                if (m["needsOperator"] != null && Bool(m["needsOperator"], Join(mp, "needsOperator")))
                {
                    def.NeedsOperator = true;
                    def.OperatorHoursPerAcre = Bounded(m, mp, "operatorHoursPerAcre", "0", "2");
                    def.OperatorWage = Money(Required(m, mp, "operatorWage"), Join(mp, "operatorWage"));
                    if (tempo || def.OperatorWage <= 0) throw new ContentException(mp, "an operator works a field machine, for a wage");
                }
                if (tempo)
                {
                    string tp = Join(mp, "trip");
                    JObject tr = Object(m["trip"], tp);
                    OnlyFields(tr, tp, "loadKg", "hours", "diesel", "wear", "legsPerDay", "neighbourPay");
                    def.Trip = new TripDef
                    {
                        LoadKg = BoundedInt(tr, tp, "loadKg", 1, 100000), Hours = BoundedInt(tr, tp, "hours", 1, 24), Diesel = Money(Required(tr, tp, "diesel"), Join(tp, "diesel")),
                        Wear = Money(Required(tr, tp, "wear"), Join(tp, "wear")), LegsPerDay = BoundedInt(tr, tp, "legsPerDay", 1, 6), NeighbourPay = Money(Required(tr, tp, "neighbourPay"), Join(tp, "neighbourPay")),
                    };
                    if (def.Trip.Hours * def.Trip.LegsPerDay > 24) throw new ContentException(tp, "the day's legs must fit in a day");
                    if (def.Acres != 0 || def.Bullocks != 0 || def.HirePerDay != 0 || def.CustomAcresPerDay != 0 || def.LabourCut != Fixed.Zero) throw new ContentException(mp, "a tempo works no field and is never hired for a day: no acres, bullocks, hire, labour cut or custom acres");
                    if (def.Price <= 0) throw new ContentException(mp, "a machine needs a price");
                }
                else if (def.Price <= 0 || def.HirePerDay <= 0) throw new ContentException(mp, "a machine needs a price and a day's hire");
                machines.Add(def);
            }

            int park = BoundedInt(d, p, "parkTile", 0, map.Width * map.Height - 1);
            if (map.Tiles[park].Terrain != Terrain.Road) throw new ContentException(Join(p, "parkTile"), "the tractor parks on a road acre");
            var e = new EquipmentDefs
            {
                Machines = machines.AsReadOnly(), Bullock = bullock,
                BreakdownMaintained = Bounded(d, p, "breakdownMaintained", "0", "1"), BreakdownSkipped = Bounded(d, p, "breakdownSkipped", "0", "1"),
                RepairShare = Bounded(d, p, "repairShare", "0", "1"), ResaleShare = Bounded(d, p, "resaleShare", "0", "1"),
                CustomFeeShare = Bounded(d, p, "customFeeShare", "0", "1"), CustomWear = BoundedInt(d, p, "customWear", 1, 10),
                WorkFromHour = BoundedInt(d, p, "workFromHour", 0, 23), WorkToHour = BoundedInt(d, p, "workToHour", 1, 24), ParkTile = park,
            };
            if (e.WorkToHour <= e.WorkFromHour) throw new ContentException(Join(p, "workToHour"), "must be after workFromHour");
            if (e.BreakdownSkipped < e.BreakdownMaintained) throw new ContentException(Join(p, "breakdownSkipped"), "skipping maintenance never lowers the chance");
            foreach (MachineDef m in machines) if (m.CustomAcresPerDay > m.Acres) throw new ContentException(p, "neighbours' acres a day can't exceed what the machine covers");
            return e;
        }

        /// <summary>Whole-acre orchards (spec 013 §3.3, ADR 0090), or null without the <c>orchard</c> block.</summary>
        internal static OrchardDefs LoadOrchard(string json, FarmDefs farm, OnboardingDefs onboarding)
        {
            const string root = "farming";
            JObject o = Object(Parse(json, root), root);
            if (o["orchard"] == null) return null;
            string p = Join(root, "orchard");
            JObject d = Object(o["orchard"], p);
            OnlyFields(d, p, "unlockEra", "intercropShare", "contractorShare", "intercrops", "trees");
            string era = String(Required(d, p, "unlockEra"), Join(p, "unlockEra"));
            int unlock = 0;
            if (onboarding != null)
            {
                unlock = onboarding.Eras.Count;
                for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == era) unlock = i;
                if (unlock == onboarding.Eras.Count) throw new ContentException(Join(p, "unlockEra"), "unknown era '" + era + "'");
            }
            var intercrops = new bool[farm.Crops.Count];
            List<JToken> crops = NonEmptyArray(d, p, "intercrops");
            for (int i = 0; i < crops.Count; i++)
            {
                string cp = Index(Join(p, "intercrops"), i);
                int c = farm.IndexOfCrop(String(crops[i], cp));
                if (c < 0) throw new ContentException(cp, "unknown crop");
                if (farm.Crops[c].Fodder) throw new ContentException(cp, "fodder isn't grown between an orchard's rows");
                intercrops[c] = true;
            }
            var trees = new OrchardTreeDef[farm.Trees.Count];
            List<JToken> tokens = NonEmptyArray(d, p, "trees");
            for (int i = 0; i < tokens.Count; i++)
            {
                string tp = Index(Join(p, "trees"), i);
                JObject t = Object(tokens[i], tp);
                OnlyFields(t, tp, "tree", "treesPerAcre", "labourYoung", "labourBearing", "moistureMin", "moistureMax");
                int tree = farm.IndexOfTree(String(Required(t, tp, "tree"), Join(tp, "tree")));
                if (tree < 0) throw new ContentException(Join(tp, "tree"), "unknown tree");
                if (trees[tree] != null) throw new ContentException(Join(tp, "tree"), "listed twice");
                var def = new OrchardTreeDef
                {
                    TreesPerAcre = BoundedInt(t, tp, "treesPerAcre", 1, 2000),
                    LabourYoung = Bounded(t, tp, "labourYoung", "0", "24"), LabourBearing = Bounded(t, tp, "labourBearing", "0", "24"),
                    MoistureMin = Bounded(t, tp, "moistureMin", "1", "99"), MoistureMax = Bounded(t, tp, "moistureMax", "1", "99"),
                };
                if (def.MoistureMax <= def.MoistureMin) throw new ContentException(Join(tp, "moistureMax"), "must be above moistureMin");
                trees[tree] = def;
            }
            return new OrchardDefs { UnlockEra = unlock, IntercropShare = Bounded(d, p, "intercropShare", "0", "1"),
                ContractorShare = Bounded(d, p, "contractorShare", "0", "1"), Intercrops = intercrops, Trees = trees };
        }

        /// <summary>A non-empty list of season ids as a bool per season.</summary>
        private static bool[] Seasons(JObject o, string path, string name)
        {
            string p = Join(path, name);
            List<JToken> list = NonEmptyArray(o, path, name);
            var seasons = new bool[SeasonIds.Length];
            for (int i = 0; i < list.Count; i++)
            {
                string id = String(list[i], Index(p, i));
                int s = System.Array.IndexOf(SeasonIds, id);
                if (s < 0) throw new ContentException(Index(p, i), "unknown season '" + id + "'");
                seasons[s] = true;
            }
            return seasons;
        }
    }
}
