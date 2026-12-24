using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary>Loads <c>content/livestock.json</c> (spec 012 §4) and checks its bounds and its links to the map, the shed and the eras.</summary>
        private static LivestockDefs LoadLivestock(string json, int shed, List<BuildingDef> buildings, MapDef map, MarketDefs market, OnboardingDefs onboarding)
        {
            const string root = "livestock";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "livestock", "animals");
            BuildingDef shedDef = buildings[shed];
            if (shedDef.Animals < 1) throw new ContentException("buildings.cattle_shed.animals", "a cattle shed must hold at least one animal");

            string lp = root + ".livestock";
            JObject l = Object(Required(o, root, "livestock"), lp);
            OnlyFields(l, lp, "realDaysPerGameDay", "feedHour", "shedTile", "unlockEra", "householdLitresPerDay", "greenFodderBuyPrice", "greenFodderSellPrice", "milkBasePerLitre", "milkPerFatPoint",
                "commonsShare", "minMilkFactor", "hungryBelow", "hungerGraceDays", "hungerHealthLoss", "healthRecoveryPerDay", "minHealth", "feedWeights",
                "lowDays", "diseaseChance", "unvaccinatedFactor", "sickHealthFactor", "sickHealthLoss", "vaccineCost", "vetVisitCost", "lactationCurve", "heifer", "silage", "chaffCutter", "names", "milkRound");

            int shedTile = BoundedInt(l, lp, "shedTile", 0, map.Tiles.Count - 1);
            if (map.Tiles[shedTile].Terrain != Terrain.Cattle) throw new ContentException(Join(lp, "shedTile"), "the shed goes on the cattle acre (ADR 0064)");
            string eraId = String(Required(l, lp, "unlockEra"), Join(lp, "unlockEra"));
            int era = 0;
            if (onboarding != null)
            {
                era = -1;
                for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == eraId) era = i;
                if (era < 0) throw new ContentException(Join(lp, "unlockEra"), "unknown era '" + eraId + "'");
            }

            string wp = Join(lp, "feedWeights");
            JObject w = Object(Required(l, lp, "feedWeights"), wp);
            OnlyFields(w, wp, "green", "straw", "feed");
            Fixed green = Bounded(w, wp, "green", "0", "1"), straw = Bounded(w, wp, "straw", "0", "1"), feed = Bounded(w, wp, "feed", "0", "1");
            Fixed sum = green + straw + feed, eps = Fixed.Parse("0.000001");
            if (sum < Fixed.One - eps || sum > Fixed.One + eps) throw new ContentException(wp, "the weights must add up to 1");

            string hp = Join(lp, "heifer");
            JObject hf = Object(Required(l, lp, "heifer"), hp);
            OnlyFields(hf, hp, "share", "rationShare", "labourHoursPerDay", "dungShare");

            string sp = Join(lp, "silage"), cp = Join(lp, "chaffCutter");
            JObject sj = Object(Required(l, lp, "silage"), sp), cj = Object(Required(l, lp, "chaffCutter"), cp);
            OnlyFields(sj, sp, "pitCost", "pitKg", "lossShare");
            OnlyFields(cj, cp, "cost", "saving");

            var def = new LivestockDef
            {
                SilagePitCost = Money(Required(sj, sp, "pitCost"), Join(sp, "pitCost")),
                SilagePitKg = BoundedInt(sj, sp, "pitKg", 1000, 1000000),
                SilageLossShare = Bounded(sj, sp, "lossShare", "0", "0.9"),
                ChaffCutterCost = Money(Required(cj, cp, "cost"), Join(cp, "cost")),
                ChaffCutterSaving = Bounded(cj, cp, "saving", "0", "0.9"),
                HeiferShare = Bounded(hf, hp, "share", "0", "1"),
                HeiferRationShare = Bounded(hf, hp, "rationShare", "0", "1"),
                HeiferLabourHours = Bounded(hf, hp, "labourHoursPerDay", "0", "8"),
                HeiferDungShare = Bounded(hf, hp, "dungShare", "0", "1"),
                RealDaysPerGameDay = Bounded(l, lp, "realDaysPerGameDay", "1", "60"),
                FeedHour = BoundedInt(l, lp, "feedHour", 0, 23),
                ShedTile = shedTile,
                UnlockEra = eraId,
                HouseholdLitresPerDay = Bounded(l, lp, "householdLitresPerDay", "0", "10"),
                GreenFodderBuyPrice = Bounded(l, lp, "greenFodderBuyPrice", "0", "50"),
                GreenFodderSellPrice = Bounded(l, lp, "greenFodderSellPrice", "0", "50"),
                MilkBasePerLitre = Bounded(l, lp, "milkBasePerLitre", "0", "200"),
                MilkPerFatPoint = Bounded(l, lp, "milkPerFatPoint", "0", "50"),
                CommonsShare = SeasonFactors(l, lp, "commonsShare", "0", "1"),
                MinMilkFactor = Bounded(l, lp, "minMilkFactor", "0", "1"),
                HungryBelow = Bounded(l, lp, "hungryBelow", "0", "1"),
                HungerGraceDays = BoundedInt(l, lp, "hungerGraceDays", 1, 30),
                HungerHealthLoss = Bounded(l, lp, "hungerHealthLoss", "0", "1"),
                HealthRecoveryPerDay = Bounded(l, lp, "healthRecoveryPerDay", "0", "1"),
                MinHealth = Bounded(l, lp, "minHealth", "0.1", "1"),
                GreenWeight = green,
                StrawWeight = straw,
                FeedWeight = feed,
                LowDays = BoundedInt(l, lp, "lowDays", 1, 10),
                DiseaseChance = Bounded(l, lp, "diseaseChance", "0", "0.2"),
                UnvaccinatedFactor = Bounded(l, lp, "unvaccinatedFactor", "1", "10"),
                SickHealthFactor = Bounded(l, lp, "sickHealthFactor", "0", "10"),
                SickHealthLoss = Bounded(l, lp, "sickHealthLoss", "0", "0.5"),
                VaccineCost = Money(Required(l, lp, "vaccineCost"), Join(lp, "vaccineCost")),
                VetVisitCost = Money(Required(l, lp, "vetVisitCost"), Join(lp, "vetVisitCost")),
                LactationCurve = Curve(l, lp, "lactationCurve"),
                Names = Names(l, lp),
            };
            if (l["milkRound"] != null)
            {
                string mp = Join(lp, "milkRound");
                JObject m = Object(l["milkRound"], mp);
                OnlyFields(m, mp, "priceFactor", "householdsPerHour");
                def.MilkRoundPriceFactor = Bounded(m, mp, "priceFactor", "1", "3");
                def.MilkRoundHouseholdsPerHour = BoundedInt(m, mp, "householdsPerHour", 1, 1000);
            }

            var animals = new List<AnimalDef>();
            List<JToken> tokens = NonEmptyArray(o, root, "animals");
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".animals", i);
                JObject a = Object(tokens[i], p);
                OnlyFields(a, p, "id", "nameKey", "price", "milkPerDay", "fatPercent", "seasonMilk", "milkDays", "dryDays", "ration", "dryFeedFactor",
                    "labourHoursPerDay", "dungCompostKgPerDay", "calfPrice", "growSeasons", "sellShare", "draught", "names");
                string id = UniqueId(a, p, animals.ConvertAll(x => x.Id));
                long price = Money(Required(a, p, "price"), Join(p, "price"));
                if (price <= 0) throw new ContentException(Join(p, "price"), "must be more than 0");
                string rp = Join(p, "ration");
                JObject r = Object(Required(a, p, "ration"), rp);
                OnlyFields(r, rp, "green", "straw", "feed");
                int milkDays = BoundedInt(a, p, "milkDays", 1, 40);
                Fixed last = def.LactationCurve[def.LactationCurve.Count - 1].X;
                if (Fixed.FromInt(milkDays) > last) throw new ContentException(Join(p, "milkDays"), "the lactation curve must reach day " + milkDays);
                animals.Add(new AnimalDef(id, String(Required(a, p, "nameKey"), Join(p, "nameKey")), price,
                    Bounded(a, p, "milkPerDay", "0", "40"), Bounded(a, p, "fatPercent", "0", "15"), SeasonFactors(a, p, "seasonMilk", "0", "2"),
                    milkDays, BoundedInt(a, p, "dryDays", 0, 20),
                    Bounded(r, rp, "green", "0", "100"), Bounded(r, rp, "straw", "0", "40"), Bounded(r, rp, "feed", "0", "20"),
                    Bounded(a, p, "dryFeedFactor", "0", "1"), Bounded(a, p, "labourHoursPerDay", "0", "8"),
                    Bounded(a, p, "dungCompostKgPerDay", "0", "50"), Money(Required(a, p, "calfPrice"), Join(p, "calfPrice")),
                    Bounded(a, p, "sellShare", "0", "1"), a["draught"] != null && Bool(a["draught"], Join(p, "draught")),
                    a["growSeasons"] == null ? 0 : BoundedInt(a, p, "growSeasons", 1, 40)));
                if (!animals[animals.Count - 1].Draught && animals[animals.Count - 1].GrowSeasons == 0)
                    throw new ContentException(Join(p, "growSeasons"), "a cow or buffalo needs the seasons a heifer takes to grow");
                if (animals[animals.Count - 1].Draught && (animals[animals.Count - 1].MilkPerDay != Fixed.Zero || animals[animals.Count - 1].CalfPrice != 0))
                    throw new ContentException(p, "a draught animal gives no milk and no calves");
                if (a["names"] != null)
                {
                    var names = new List<string>();
                    List<JToken> nt = NonEmptyArray(a, p, "names");
                    for (int k = 0; k < nt.Count; k++) names.Add(String(nt[k], Index(Join(p, "names"), k)));
                    if (names.Count < 2) throw new ContentException(Join(p, "names"), "needs at least 2 names");
                    animals[animals.Count - 1].Names = names.AsReadOnly();
                }
            }
            if (def.GreenFodderSellPrice > def.GreenFodderBuyPrice) throw new ContentException(Join(lp, "greenFodderSellPrice"), "must not be above the buying price");
            if (!buildings.Exists(b => b.CompostPitKg > 0) || shedDef.FeedRoomKg <= 0 || shedDef.StrawStackKg <= 0)
                throw new ContentException("buildings", "the home needs a compost pit and the cattle shed a feed room and a straw stack");
            return new LivestockDefs(def, animals, shed, era, PlaceGood(market, GoodPlace.StrawStack), PlaceGood(market, GoodPlace.FeedRoom),
                PlaceGood(market, GoodPlace.CompostPit));
        }

        /// <summary>The one good kept in a place (spec 012 §3.3).</summary>
        private static int PlaceGood(MarketDefs market, GoodPlace place)
        {
            int found = -1;
            for (int g = 0; g < market.Goods.Count; g++)
            {
                if (market.Goods[g].Place != place) continue;
                if (found >= 0) throw new ContentException("goods", "more than one good kept in the " + place);
                found = g;
            }
            if (found < 0) throw new ContentException("goods", "no good is kept in the " + place);
            return found;
        }

        private static List<Fixed> SeasonFactors(JObject o, string path, string name, string min, string max)
        {
            string p = Join(path, name);
            JObject s = Object(Required(o, path, name), p);
            OnlyFields(s, p, SeasonIds);
            var list = new List<Fixed>();
            foreach (string season in SeasonIds) list.Add(Bounded(s, p, season, min, max));
            return list;
        }

        /// <summary>[[day, factor], …] from day 0, ascending (spec 012 §3.2).</summary>
        private static List<CurvePoint> Curve(JObject o, string path, string name)
        {
            string cp = Join(path, name);
            List<JToken> points = NonEmptyArray(o, path, name);
            var curve = new List<CurvePoint>();
            for (int i = 0; i < points.Count; i++)
            {
                string p = Index(cp, i);
                List<JToken> xy = Array(points[i], p);
                if (xy.Count != 2) throw new ContentException(p, "expected [day, factor]");
                Fixed x = Number(xy[0], p + "[0]"), y = Number(xy[1], p + "[1]");
                Range(x, Fixed.Zero, Fixed.FromInt(60), p + "[0]");
                Range(y, Fixed.Zero, Fixed.FromInt(2), p + "[1]");
                if (i > 0 && x <= curve[i - 1].X) throw new ContentException(p + "[0]", "days must be ascending");
                curve.Add(new CurvePoint(x, y));
            }
            if (curve.Count < 2 || curve[0].X != Fixed.Zero) throw new ContentException(cp, "must start at day 0 with at least 2 points");
            return curve;
        }

        private static List<string> Names(JObject o, string path)
        {
            List<JToken> tokens = NonEmptyArray(o, path, "names");
            var names = new List<string>();
            for (int i = 0; i < tokens.Count; i++)
            {
                string n = String(tokens[i], Index(Join(path, "names"), i));
                if (names.Contains(n)) throw new ContentException(Index(Join(path, "names"), i), "duplicate name '" + n + "'");
                names.Add(n);
            }
            if (names.Count < 8) throw new ContentException(Join(path, "names"), "needs at least 8 names");
            return names;
        }
    }
}
