using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        private static readonly Fixed Hundred = Fixed.FromInt(100);

        /// <summary>
        /// Loads the game content files (land, map, buildings, start, finance, goods, region, market) and checks the
        /// bounds and cross-file rules of specs 002 to 005. <paramref name="read"/> returns a file's JSON text by
        /// name, for example <c>read("land.json")</c>.
        /// </summary>
        public static GameDefs LoadGame(System.Func<string, string> read, WeatherSet weather)
        {
            var soils = new List<SoilDef>();
            var drainages = new List<DrainageDef>();
            LandDef land = LoadLand(read("land.json"), weather, soils, drainages);
            MapDef map = LoadMap(read("map.json"), soils, drainages);
            List<BuildingDef> buildings = LoadBuildings(read("buildings.json"));
            MarketDefs market = LoadMarketDefs(read("goods.json"), read("region.json"), read("market.json"));
            FarmDefs farm = LoadFarmDefs(read("crops.json"), read("farming.json"), read("trees.json"), read("founder.json"), market, weather);
            StartDef start = LoadStart(read("start.json"), map, buildings, market, farm, land);
            LedgerDef ledger = LoadFinance(read("finance.json"), out CreditScoreDef scoreDef);
            // Credit is optional content (ADR 0038): a finance.json without a "credit" block means no lenders.json is read.
            CreditDefs credit = scoreDef == null ? null : new CreditDefs(scoreDef, LoadLenders(read("lenders.json"), scoreDef));
            // People are optional content too (spec 006): only buildings with a hand's hut bring people.json.
            int handHut = buildings.FindIndex(b => b.Id == PeopleDefs.HandHutId);
            PeopleDefs people = handHut < 0 ? null : LoadPeople(read("people.json"), handHut, buildings[handHut]);
            // The letter and the eras come with people (the Hamlet needs a hand's hut, spec 009 §4).
            OnboardingDefs onboarding = people == null ? null : LoadOnboarding(read("onboarding.json"), read("eras.json"));
            // Cattle come with a cattle shed in the buildings (spec 012), after the people and eras they need (the Hamlet, the hand's order).
            int shed = buildings.FindIndex(b => b.Id == LivestockDefs.ShedId);
            LivestockDefs livestock = shed < 0 || people == null ? null : LoadLivestock(read("livestock.json"), shed, buildings, map, market, onboarding);
            // Citizens come with a family house in the buildings (spec 014), after the people they grow from.
            int house = buildings.FindIndex(b => b.Id == PopulationDefs.HouseId);
            PopulationDefs population = house < 0 || people == null ? null : LoadPopulation(read("population.json"), house, market, onboarding);
            var game = new GameDefs(soils, drainages, land, map, buildings, start, ledger, market, farm, credit, people, onboarding, livestock, population);
            if (people != null) game.Naming = LoadNaming(read("naming.json")); // the founder's and the town's names come with the people (spec 034 §4)
            if (onboarding != null && Object(Parse(read("buildings.json"), "buildings"), "buildings")["founderHome"] != null)
                game.Home = LoadHome(read("buildings.json"), buildings, onboarding); // the founder's home ladder comes with the eras it opens in (spec 034 §3.3)
            if (population != null) game.Family = LoadFamily(read("founder.json"), onboarding); // the founder's family are citizens (spec 035 §3.1)
            // Businesses come with citizens (a worker is one, spec 016 §3.6).
            if (population != null) game.Businesses = LoadBusinesses(read("businesses.json"), market, onboarding);
            // Shops come with a shop type among the businesses (spec 017), after the map's places they stand round.
            if (game.Businesses != null && System.Linq.Enumerable.Any(game.Businesses.Types, t => t.IsShop)) game.Shops = LoadShops(read("shops.json"), market, map);
            // The godown comes with a godown in the buildings (spec 013 §3.4, ADR 0087).
            int godown = buildings.FindIndex(b => b.Id == GodownDef.BuildingId);
            if (godown >= 0) game.Godown = LoadGodown(read("buildings.json"), godown, market, onboarding);
            // Irrigation comes with a pump in the buildings (spec 013 §3.1), after the eras it unlocks with.
            if (buildings.Exists(b => b.Id == "pump")) game.Irrigation = LoadIrrigation(read("farming.json"), buildings, map, onboarding);
            if (livestock != null) game.Equipment = LoadEquipment(read("farming.json"), livestock, map, onboarding);
            if (livestock != null) game.Orchard = LoadOrchard(read("farming.json"), farm, onboarding); // with the Phase 2 content, like the machines
            // The school comes with a school block in the buildings and citizens to teach (spec 018 §4).
            if (population != null && Object(Parse(read("buildings.json"), "buildings"), "buildings")["school"] != null)
            {
                game.School = LoadSchool(read("buildings.json"), read("population.json"), map, onboarding);
                game.Codex = LoadCodex(read("codex.json")); // the Codex comes with the school (spec 018 §4)
                game.Advisors = LoadAdvisors(read("advisors.json")); // and the advisors
                game.Chronicle = LoadChronicle(read("chronicle.json")); // and the town's Chronicle (spec 029)
                game.Stories = LoadStories(read("stories.json")); // and its citizens' arcs
                // The treasury opens in a later era than the school's, so it needs the eras (spec 021 §4).
                if (onboarding != null && System.Linq.Enumerable.Any(onboarding.Eras, e => e.Id == "township")) game.Treasury = LoadTreasury(read("treasury.json"), onboarding);
                if (game.Treasury != null) CheckTaxGuard(game.Treasury.Taxes, buildings, population);
                if (game.Treasury != null) game.Township = LoadTownship(read("township.json"), market.Region, map, buildings, onboarding, game.Treasury, market); // the Township's road comes with the treasury (spec 023 §4)
                if (game.Township != null) game.Roads = LoadRoads(read("roads.json"), map, game.Treasury); // the six named roads (spec 039)
                if (game.Township != null) game.Elections = LoadElections(read("elections.json")); // the Town's polls and the council's mood (spec 041)
                if (game.Township != null && game.Home != null) CheckHomeProjects(game.Home, game.Township);
                if (game.Township != null) game.Town = LoadTown(read("town.json"), map, game.Treasury, game.Township); // land uses and the town plan from the Township (spec 036)
                if (game.Businesses != null && System.Linq.Enumerable.Any(game.Businesses.Types, t => t.IsExport)) game.Trade = LoadTrade(read("trade.json"), market); // the cities an export house sells to (spec 052)
                if (game.Town != null) game.Scholarships = LoadScholarships(read("scholarships.json")); // secondary graduates study away (spec 043 §3.7)
                if (game.Township != null && game.Businesses != null) CheckEmissionSources(game.Township, game.Businesses); // a source that names no business never pollutes (ADR 0262 §4)
                if (game.Township != null) game.Events = LoadEvents(read("events.json")); // events start at the Township (spec 027)
                if (game.Town != null && game.Trade != null) { game.Shares = LoadShares(read("shares.json"), game.Events); game.Titles = LoadTitles(read("titles.json")); } // the share market and the City's titles (spec 053)
                if (game.Events != null) game.Insurance = LoadInsurance(read("insurance.json")); // and so does insurance (spec 027 §3.5)
                if (game.Events != null) game.Contracts = LoadContracts(read("contracts.json"), market); // and the trader's forward contracts (spec 027 §3.7)
                if (game.Events != null && game.Shops != null) game.Invoices = LoadInvoices(read("invoices.json"), market, game.Shops); // and sales between businesses on terms (spec 028 §3.1)
                if (game.Invoices != null && game.People != null) game.Managers = LoadManagers(read("managers.json")); // and managers for them to run (spec 028 §3.2)
                if (game.Managers != null) game.Exit = LoadExit(read("exit.json")); // and a worth to sell them at (spec 028 §3.3)
                if (game.Managers != null) game.Benefits = LoadBenefits(read("benefits.json")); // and benefits to keep their people (spec 028 §3.8)
                if (game.Benefits != null) game.Workplace = LoadWorkplace(read("workplace.json")); // and supervisors, accidents, conflicts and associations (spec 028 §3.9)
            }
            return game;
        }

        /// <summary>
        /// The owner's guard (spec 022 §3.1, owner 2026-11-13): at the highest neutral rate (a friendlier council's ceiling is held by each bill's own cap) a house's tax a season is no more than <c>maxShareOfRent</c> of its
        /// kind's base rent, so a house always leaves its owner a profit. Content past it is refused.
        /// </summary>
        private static void CheckTaxGuard(TaxDef taxes, List<BuildingDef> buildings, PopulationDefs population)
        {
            BuildingDef house = buildings[population.House];
            long tax = Sim.Core.Finance.Money.MulRate(house.Value, taxes.HouseMax) / 4, cap = Sim.Core.Finance.Money.MulRate(population.BaseRent, taxes.MaxShareOfRent); // ADR 0117 §5: money rounds once, never by flooring a Fixed
            if (tax > cap) throw new ContentException("treasury.taxes.ceilings.neutral.house", "a house's tax at the top rate (" + tax + ") is above " + taxes.MaxShareOfRent + " of its rent (" + cap + ")");
        }

        private static LandDef LoadLand(string json, WeatherSet weather, List<SoilDef> soils, List<DrainageDef> drainages)
        {
            const string root = "land";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "soils", "drainages", "land", "well");

            List<JToken> soilTokens = NonEmptyArray(o, root, "soils");
            for (int i = 0; i < soilTokens.Count; i++)
            {
                string p = Index(root + ".soils", i);
                JObject s = Object(soilTokens[i], p);
                OnlyFields(s, p, "id", "nameKey", "yieldFactor", "gainFactor", "lossFactor", "priceFactor", "fallowCap");
                string id = UniqueId(s, p, soils.ConvertAll(x => x.Id));
                soils.Add(new SoilDef(id, String(Required(s, p, "nameKey"), p + ".nameKey"),
                    Bounded(s, p, "yieldFactor", "0.5", "1.2"), Bounded(s, p, "gainFactor", "0.2", "2"),
                    Bounded(s, p, "lossFactor", "0.2", "3"), Bounded(s, p, "priceFactor", "0.3", "2"),
                    Bounded(s, p, "fallowCap", "0", "100")));
            }

            List<JToken> drainTokens = NonEmptyArray(o, root, "drainages");
            for (int i = 0; i < drainTokens.Count; i++)
            {
                string p = Index(root + ".drainages", i);
                JObject d = Object(drainTokens[i], p);
                OnlyFields(d, p, "id", "drainAbove", "drainRatePerHour", "priceFactor");
                string id = UniqueId(d, p, drainages.ConvertAll(x => x.Id));
                drainages.Add(new DrainageDef(id, Bounded(d, p, "drainAbove", "0", "100"),
                    Bounded(d, p, "drainRatePerHour", "0", "1"), Bounded(d, p, "priceFactor", "0.3", "2")));
            }

            string lp = root + ".land";
            JObject l = Object(Required(o, root, "land"), lp);
            OnlyFields(l, lp, "moistureByWeather", "fertilityFactorCurve", "fallowRecoveryPerSeason", "acreBasePrice",
                "fertilityPriceMin", "fertilityPriceMax", "quickSaleFactor", "fieldEdgeSlotsPerAcre",
                "minShadeFactor", "roadTakeFactor", "dryingSlowsBelow");

            // Stored in the declared order of the weather types, never in JSON object order.
            string mp = lp + ".moistureByWeather";
            JObject m = Object(Required(l, lp, "moistureByWeather"), mp);
            var moisture = new Fixed?[weather.Types.Count];
            foreach (JProperty prop in m.Properties())
            {
                int w = weather.IndexOf(prop.Name);
                if (w < 0) throw new ContentException(Join(mp, prop.Name), "unknown weather id");
                moisture[w] = Number(prop.Value, Join(mp, prop.Name));
                Range(moisture[w].Value, Fixed.FromInt(-10), Fixed.FromInt(10), Join(mp, prop.Name));
            }
            var moistureList = new List<Fixed>();
            for (int w = 0; w < moisture.Length; w++)
            {
                if (moisture[w] == null) throw new ContentException(mp, "missing weather id '" + weather.Types[w].Id + "'");
                moistureList.Add(moisture[w].Value);
            }

            string cp = lp + ".fertilityFactorCurve";
            List<JToken> points = NonEmptyArray(l, lp, "fertilityFactorCurve");
            var curve = new List<CurvePoint>();
            for (int i = 0; i < points.Count; i++)
            {
                string p = Index(cp, i);
                List<JToken> xy = Array(points[i], p);
                if (xy.Count != 2) throw new ContentException(p, "expected [fertility, factor]");
                Fixed x = Number(xy[0], p + "[0]"), y = Number(xy[1], p + "[1]");
                Range(x, Fixed.Zero, Hundred, p + "[0]");
                Range(y, Fixed.Zero, Fixed.FromInt(2), p + "[1]");
                if (i > 0 && x <= curve[i - 1].X) throw new ContentException(p + "[0]", "fertility must be ascending");
                curve.Add(new CurvePoint(x, y));
            }
            if (curve.Count < 2 || curve[0].X != Fixed.Zero || curve[curve.Count - 1].X != Hundred)
                throw new ContentException(cp, "must run from fertility 0 to 100 with at least 2 points");

            long acrePrice = Money(Required(l, lp, "acreBasePrice"), lp + ".acreBasePrice");
            if (acrePrice <= 0) throw new ContentException(lp + ".acreBasePrice", "must be more than 0");
            Fixed fpMin = Bounded(l, lp, "fertilityPriceMin", "0.1", "3");
            Fixed fpMax = Bounded(l, lp, "fertilityPriceMax", "0.1", "3");
            if (fpMin > fpMax) throw new ContentException(lp + ".fertilityPriceMin", "must not be above fertilityPriceMax");
            int slots = Int(Required(l, lp, "fieldEdgeSlotsPerAcre"), lp + ".fieldEdgeSlotsPerAcre");
            Range(slots, 0, 4, lp + ".fieldEdgeSlotsPerAcre");

            string wp = root + ".well";
            JObject well = Object(Required(o, root, "well"), wp);
            OnlyFields(well, wp, "moistureFloor", "irrigatedTiles");
            var wellTiles = new List<int>();
            List<JToken> wt = NonEmptyArray(well, wp, "irrigatedTiles");
            for (int i = 0; i < wt.Count; i++)
            {
                int tile = Int(wt[i], Index(wp + ".irrigatedTiles", i));
                if (wellTiles.Contains(tile)) throw new ContentException(Index(wp + ".irrigatedTiles", i), "duplicate tile " + tile);
                wellTiles.Add(tile); // checked against the map and the inheritance in LoadStart
            }

            return new LandDef(moistureList, curve, Bounded(l, lp, "fallowRecoveryPerSeason", "0", "25"), acrePrice,
                fpMin, fpMax, Bounded(l, lp, "quickSaleFactor", "0.3", "1"), slots,
                Bounded(l, lp, "minShadeFactor", "0.5", "1"),
                Bounded(well, wp, "moistureFloor", "0", "100"), wellTiles,
                l["roadTakeFactor"] == null ? Fixed.One : Bounded(l, lp, "roadTakeFactor", "1", "5"),
                l["dryingSlowsBelow"] == null ? Fixed.Zero : Bounded(l, lp, "dryingSlowsBelow", "0", "100"));
        }

        private static readonly string[] TerrainNames = { "farm", "yard", "quarters", "road", "village", "commons", "bank", "cattle", "hill", "river", "scrub", "lane", "highway", "forest", "estate" };

        private static bool IsVillageLand(Terrain t) { return t == Terrain.Road || t == Terrain.Village || t == Terrain.Commons || t == Terrain.Bank || t == Terrain.River || t == Terrain.Scrub || t == Terrain.Lane || t == Terrain.Highway || t == Terrain.Forest; }

        private static MapDef LoadMap(string json, List<SoilDef> soils, List<DrainageDef> drainages)
        {
            const string root = "map";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "width", "height", "legacyWidth", "offsetX", "offsetY", "ringTwoFromId", "tiles", "parcels", "places", "lanes");
            int width = Int(Required(o, root, "width"), root + ".width");
            Range(width, 2, 32, root + ".width");
            int height = Int(Required(o, root, "height"), root + ".height");
            Range(height, 2, 24, root + ".height");
            // The 16 × 12 map's tiles keep ids 0–191 and stand at (id % legacyWidth + offsetX, id / legacyWidth + offsetY); the ring's tiles follow, with "x" and "y" (spec 025 §3.4, ADR 0125).
            int legacyWidth = o["legacyWidth"] == null ? 0 : Int(o["legacyWidth"], root + ".legacyWidth");
            int offsetX = o["offsetX"] == null ? 0 : Int(o["offsetX"], root + ".offsetX"), offsetY = o["offsetY"] == null ? 0 : Int(o["offsetY"], root + ".offsetY");
            if (legacyWidth != 0) Range(legacyWidth, 2, width, root + ".legacyWidth");
            // The Town ring (spec 036 §3.1): the first ringTwoFromId ids are the 24 × 18 map's, the ring's follow; 0 when there is none.
            int ringTwo = o["ringTwoFromId"] == null ? 0 : Int(o["ringTwoFromId"], root + ".ringTwoFromId");

            List<JToken> tileTokens = Array(Required(o, root, "tiles"), root + ".tiles");
            if (tileTokens.Count != width * height)
                throw new ContentException(root + ".tiles", "needs width × height = " + width * height + " tiles, has " + tileTokens.Count);
            var tiles = new List<TileDef>();
            var xs = new int[tileTokens.Count];
            var ys = new int[tileTokens.Count];
            var taken = new bool[width * height];
            int legacyTiles = 0;
            for (int i = 0; i < tileTokens.Count; i++)
            {
                string p = Index(root + ".tiles", i);
                JObject t = Object(tileTokens[i], p);
                OnlyFields(t, p, "terrain", "soil", "drainage", "fertility", "moisture", "x", "y");
                if (t["x"] != null || t["y"] != null)
                {
                    xs[i] = Int(Required(t, p, "x"), p + ".x");
                    ys[i] = Int(Required(t, p, "y"), p + ".y");
                    if (legacyTiles == 0) legacyTiles = i;
                }
                else if (legacyWidth != 0)
                {
                    if (legacyTiles != 0) throw new ContentException(p, "a tile after the ring's tiles needs x and y");
                    xs[i] = i % legacyWidth + offsetX;
                    ys[i] = i / legacyWidth + offsetY;
                }
                else { xs[i] = i % width; ys[i] = i / width; }
                Range(xs[i], 0, width - 1, p + ".x");
                Range(ys[i], 0, height - 1, p + ".y");
                if (taken[ys[i] * width + xs[i]]) throw new ContentException(p, "two tiles stand at (" + xs[i] + ", " + ys[i] + ")");
                taken[ys[i] * width + xs[i]] = true;
                string terrain = String(Required(t, p, "terrain"), p + ".terrain");
                int kind = System.Array.IndexOf(TerrainNames, terrain);
                if (kind < 0) throw new ContentException(p + ".terrain", "expected " + string.Join(", ", TerrainNames));
                tiles.Add(new TileDef((Terrain)kind,
                    Ref(t, p, "soil", soils.ConvertAll(x => x.Id)), Ref(t, p, "drainage", drainages.ConvertAll(x => x.Id)),
                    Bounded(t, p, "fertility", "0", "100"), Bounded(t, p, "moisture", "0", "100")));
            }

            if (ringTwo != 0 && (legacyTiles == 0 || ringTwo <= legacyTiles || ringTwo >= tiles.Count)) throw new ContentException(root + ".ringTwoFromId", "expected an id after the 24 × 18 map's tiles and before the last tile (has " + ringTwo + ")");

            List<JToken> parcelTokens = NonEmptyArray(o, root, "parcels");
            var parcels = new List<ParcelDef>();
            var owner = new int[tiles.Count];
            for (int i = 0; i < owner.Length; i++) owner[i] = -1;
            for (int i = 0; i < parcelTokens.Count; i++)
            {
                string p = Index(root + ".parcels", i);
                JObject pa = Object(parcelTokens[i], p);
                OnlyFields(pa, p, "id", "tiles", "locationFactor", "forSale", "owner", "opens", "estate");
                string id = UniqueId(pa, p, parcels.ConvertAll(x => x.Id));
                bool forSale = pa["forSale"] == null || Bool(pa["forSale"], p + ".forSale");
                List<JToken> ids = Array(Required(pa, p, "tiles"), p + ".tiles");
                int most = forSale ? 4 : tiles.Count;
                if (ids.Count < 1 || ids.Count > most) throw new ContentException(p + ".tiles", "a parcel has 1–" + most + " tiles (has " + ids.Count + ")");
                var list = new List<int>();
                for (int k = 0; k < ids.Count; k++)
                {
                    string tp = Index(p + ".tiles", k);
                    int tile = Int(ids[k], tp);
                    Range(tile, 0, tiles.Count - 1, tp);
                    if (owner[tile] >= 0) throw new ContentException(tp, "tile " + tile + " is in two parcels");
                    owner[tile] = i;
                    list.Add(tile);
                }
                // The village's land (road, centre, commons, bank) is never mixed with farmland (spec 010 §3.1).
                bool village = IsVillageLand(tiles[list[0]].Terrain);
                foreach (int tile in list)
                    if (IsVillageLand(tiles[tile].Terrain) != village) throw new ContentException(p + ".tiles", "mixes the village's land with farmland");
                if (village && forSale) throw new ContentException(p + ".forSale", "the village's land is never for sale");
                string ownerKey = pa["owner"] == null ? null : String(pa["owner"], p + ".owner");
                Fixed location = pa["locationFactor"] == null && village ? Fixed.One : Bounded(pa, p, "locationFactor", "0.5", "2");
                string opens = pa["opens"] == null ? null : String(pa["opens"], p + ".opens");
                if (opens != null && opens != "township" && opens != "hills" && opens != "town") throw new ContentException(p + ".opens", "expected township, hills or town");
                bool estate = pa["estate"] != null && Bool(pa["estate"], p + ".estate");
                if (estate && forSale) throw new ContentException(p + ".forSale", "an estate plot is bought from the district, not off the market");
                parcels.Add(new ParcelDef(id, list, location, forSale, ownerKey, opens, estate));
            }
            for (int t = 0; t < owner.Length; t++)
                if (owner[t] < 0) throw new ContentException(Index(root + ".tiles", t), "the tile is in no parcel");

            var places = new List<PlaceDef>();
            List<JToken> placeTokens = o["places"] == null ? new List<JToken>() : Array(o["places"], root + ".places");
            for (int i = 0; i < placeTokens.Count; i++)
            {
                string p = Index(root + ".places", i);
                JObject pl = Object(placeTokens[i], p);
                OnlyFields(pl, p, "id", "kind", "tile");
                string id = UniqueId(pl, p, places.ConvertAll(x => x.Id));
                int tile = Int(Required(pl, p, "tile"), p + ".tile");
                Range(tile, 0, tiles.Count - 1, p + ".tile");
                string kind = String(Required(pl, p, "kind"), p + ".kind");
                Terrain ground = kind == "embankment_plot" ? Terrain.Bank : Terrain.Village; // the embankment stands on the river bank (spec 043 §3.3)
                if (tiles[tile].Terrain != ground) throw new ContentException(p + ".tile", "places stand on village tiles (the embankment on the river bank)");
                places.Add(new PlaceDef(id, String(Required(pl, p, "kind"), p + ".kind"), tile));
            }

            var lanes = new List<LaneDef>();
            List<JToken> laneTokens = o["lanes"] == null ? new List<JToken>() : Array(o["lanes"], root + ".lanes");
            if (laneTokens.Count > 30) throw new ContentException(root + ".lanes", "at most 30 lane sections (a built lane is a bit of the Township's state)");
            for (int i = 0; i < laneTokens.Count; i++)
            {
                string p = Index(root + ".lanes", i);
                JObject ln = Object(laneTokens[i], p);
                OnlyFields(ln, p, "id", "tiles");
                string id = UniqueId(ln, p, lanes.ConvertAll(x => x.Id));
                var lt = new List<int>();
                List<JToken> ids = Array(Required(ln, p, "tiles"), p + ".tiles");
                for (int k = 0; k < ids.Count; k++)
                {
                    int tile = Int(ids[k], Index(p + ".tiles", k));
                    Range(tile, 0, tiles.Count - 1, Index(p + ".tiles", k));
                    if (tiles[tile].Terrain != Terrain.Lane) throw new ContentException(Index(p + ".tiles", k), "a lane section stands on lane acres");
                    lt.Add(tile);
                }
                if (lt.Count == 0) throw new ContentException(p + ".tiles", "a lane section has at least one acre");
                lanes.Add(new LaneDef(id, lt));
            }
            return new MapDef(width, height, tiles, parcels, places, xs, ys, legacyWidth != 0 ? legacyTiles == 0 ? tiles.Count : legacyTiles : 0, legacyWidth, lanes, ringTwo);
        }

        private static List<BuildingDef> LoadBuildings(string json)
        {
            const string root = "buildings";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "buildings", "godown", "school", "founderHome");
            List<JToken> tokens = NonEmptyArray(o, root, "buildings");
            var list = new List<BuildingDef>();
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".buildings", i);
                JObject b = Object(tokens[i], p);
                OnlyFields(b, p, "id", "nameKey", "yardTreeSlots", "value", "usefulLifeSeasons", "storeCapacityKg", "restRecovery", "gardenBeds",
                    "buildHours", "housesHands", "animals", "feedRoomKg", "strawStackKg", "compostPitKg");
                string id = UniqueId(b, p, list.ConvertAll(x => x.Id));
                int slots = Int(Required(b, p, "yardTreeSlots"), p + ".yardTreeSlots");
                Range(slots, 0, 12, p + ".yardTreeSlots");
                int life = Int(Required(b, p, "usefulLifeSeasons"), p + ".usefulLifeSeasons");
                Range(life, 1, 400, p + ".usefulLifeSeasons");
                int store = Int(Required(b, p, "storeCapacityKg"), p + ".storeCapacityKg");
                Range(store, 0, 1_000_000, p + ".storeCapacityKg");
                list.Add(new BuildingDef(id, String(Required(b, p, "nameKey"), p + ".nameKey"), slots,
                    Money(Required(b, p, "value"), p + ".value"), life, store, Bounded(b, p, "restRecovery", "0", "1"),
                    BoundedInt(b, p, "gardenBeds", 0, 12),
                    b["buildHours"] == null ? 0 : BoundedInt(b, p, "buildHours", 0, 24 * 30),
                    b["housesHands"] == null ? 0 : BoundedInt(b, p, "housesHands", 0, 20),
                    b["animals"] == null ? 0 : BoundedInt(b, p, "animals", 0, 20),
                    b["feedRoomKg"] == null ? 0 : BoundedInt(b, p, "feedRoomKg", 0, 100_000),
                    b["strawStackKg"] == null ? 0 : BoundedInt(b, p, "strawStackKg", 0, 100_000),
                    b["compostPitKg"] == null ? 0 : BoundedInt(b, p, "compostPitKg", 0, 100_000)));
            }
            return list;
        }

        /// <summary>
        /// The <c>founderHome</c> steps of <c>buildings.json</c> (spec 034 §3.3, US-290): in order, each opening in its era or later, never shrinking
        /// the store (an upgrade never leaves goods over capacity). Step 0 is the hut, and its numbers are the hut building's own.
        /// </summary>
        private static HomeDefs LoadHome(string json, List<BuildingDef> buildings, OnboardingDefs onboarding)
        {
            const string root = "buildings";
            JObject o = Object(Parse(json, root), root);
            string path = Join(root, "founderHome");
            List<JToken> tokens = NonEmptyArray(o, root, "founderHome");
            int hut = buildings.FindIndex(b => b.Id == "hut");
            if (hut < 0) throw new ContentException(path, "needs the 'hut' building");
            var steps = new List<HomeStepDef>();
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(path, i);
                JObject d = Object(tokens[i], p);
                OnlyFields(d, p, "id", "era", "cost", "buildHours", "storeCapacityKg", "restRecovery", "gardenBeds", "familyRoom", "livability",
                    "usefulLifeSeasons", "value", "bricks", "project");
                string id = UniqueId(d, p, steps.ConvertAll(x => x.Id));
                string eraId = String(Required(d, p, "era"), Join(p, "era"));
                int era = -1;
                for (int e = 0; e < onboarding.Eras.Count; e++) if (onboarding.Eras[e].Id == eraId) era = e;
                if (era < 0) throw new ContentException(Join(p, "era"), "unknown era '" + eraId + "'");
                string project = d["project"] == null ? null : String(d["project"], Join(p, "project"));
                long cost = d["cost"] == null ? 0 : Money(d["cost"], Join(p, "cost"));
                var step = new HomeStepDef(id, era, cost, d["buildHours"] == null ? 0 : BoundedInt(d, p, "buildHours", 1, 24 * 30),
                    BoundedInt(d, p, "storeCapacityKg", 0, 1_000_000), Bounded(d, p, "restRecovery", "0", "1"), BoundedInt(d, p, "gardenBeds", 0, 12),
                    BoundedInt(d, p, "familyRoom", 0, 40), BoundedInt(d, p, "livability", 0, 20), BoundedInt(d, p, "usefulLifeSeasons", 1, 400),
                    Money(Required(d, p, "value"), Join(p, "value")), d["bricks"] == null ? 0 : BoundedInt(d, p, "bricks", 0, 100_000), project);
                if (i == 0)
                {
                    BuildingDef h = buildings[hut];
                    if (id != "hut" || era != 0 || cost != 0 || project != null) throw new ContentException(p, "step 0 is the inherited hut: id 'hut', the first era, no cost");
                    if (step.StoreCapacityKg != h.StoreCapacityKg || step.RestRecovery != h.RestRecovery || step.GardenBeds != h.GardenBeds
                        || step.UsefulLifeSeasons != h.UsefulLifeSeasons || step.Value != h.Value)
                        throw new ContentException(p, "step 0's numbers must be the hut building's own");
                }
                else
                {
                    HomeStepDef before = steps[i - 1];
                    if (era < before.Era) throw new ContentException(Join(p, "era"), "steps open in era order");
                    if (step.StoreCapacityKg < before.StoreCapacityKg || step.GardenBeds < before.GardenBeds)
                        throw new ContentException(p, "a step never shrinks the store or the garden");
                    if ((project == null) == (cost == 0)) throw new ContentException(p, "a step has either a cost or a project");
                    if (project == null && step.BuildHours == 0) throw new ContentException(Join(p, "buildHours"), "a paid step takes time to build");
                    if (project != null && (step.BuildHours != 0 || step.Bricks != 0)) throw new ContentException(p, "a project's hours and bricks are its construction kind's");
                }
                steps.Add(step);
            }
            return new HomeDefs(steps, hut);
        }

        /// <summary>Every emission source is the diesel generator, a kiln, or the id of a business type (ADR 0262 §4): a typo would silently never pollute.</summary>
        private static void CheckEmissionSources(TownshipDef township, BusinessDefs businesses)
        {
            if (township.Smoke == null) return;
            foreach (SmokeSource src in township.Smoke.Sources)
            {
                if (src.Id == "generator") continue;
                bool kiln = false;
                foreach (BusinessTypeDef t in businesses.Types) if (t.IsKiln) kiln = true;
                if (src.Id == "kiln" ? kiln : businesses.IndexOfType(src.Id) >= 0) continue;
                throw new ContentException("township.emissions.sources." + src.Id, "no business of this kind: use the generator, kiln or a business type id");
            }
        }

        /// <summary>A project step names a construction kind of the Township (the haveli's <c>founder_haveli</c>).</summary>
        private static void CheckHomeProjects(HomeDefs home, TownshipDef township)
        {
            for (int i = 0; i < home.Steps.Count; i++)
            {
                string kind = home.Steps[i].Project;
                if (kind == null) continue;
                bool found = false;
                foreach (BuildKindDef k in township.Construction.Kinds) if (k.Id == kind) found = true;
                if (!found) throw new ContentException(Index("buildings.founderHome", i) + ".project", "unknown construction kind '" + kind + "'");
            }
        }

        /// <summary>The <c>godown</c> block of <c>buildings.json</c> (spec 013 §3.4, ADR 0087): dry goods kept in the hut store only.</summary>
        private static GodownDef LoadGodown(string json, int building, MarketDefs market, OnboardingDefs onboarding)
        {
            const string root = "buildings";
            JObject o = Object(Parse(json, root), root);
            string p = Join(root, "godown");
            JObject d = Object(Required(o, root, "godown"), p);
            OnlyFields(d, p, "building", "unlockEra", "capacityKg", "spoilageFactor", "goods", "warehouseRentPerKgSeason", "maxRentTonnes", "tenantChance", "letRentPerKgSeason");
            if (String(Required(d, p, "building"), Join(p, "building")) != GodownDef.BuildingId) throw new ContentException(Join(p, "building"), "must be '" + GodownDef.BuildingId + "'");
            string eraId = String(Required(d, p, "unlockEra"), Join(p, "unlockEra"));
            int era = 0;
            if (onboarding != null)
            {
                era = -1;
                for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == eraId) era = i;
                if (era < 0) throw new ContentException(Join(p, "unlockEra"), "unknown era '" + eraId + "'");
            }
            var holds = new bool[market.Goods.Count];
            List<JToken> goods = NonEmptyArray(d, p, "goods");
            for (int i = 0; i < goods.Count; i++)
            {
                string gp = Index(Join(p, "goods"), i);
                string id = String(goods[i], gp);
                int g = market.IndexOf(id);
                if (g < 0) throw new ContentException(gp, "unknown good '" + id + "'");
                if (market.Goods[g].Place != GoodPlace.Store) throw new ContentException(gp, "only goods kept in the hut store go to the godown");
                if (holds[g]) throw new ContentException(gp, "'" + id + "' is listed twice");
                holds[g] = true;
            }
            long letRent = Money(Required(d, p, "letRentPerKgSeason"), Join(p, "letRentPerKgSeason"));
            long rent = Money(Required(d, p, "warehouseRentPerKgSeason"), Join(p, "warehouseRentPerKgSeason"));
            // ADR 0087: a trader pays less for your godown than the warehouse charges, so renting space to let your own never pays.
            if (letRent >= rent) throw new ContentException(Join(p, "letRentPerKgSeason"), "must be below warehouseRentPerKgSeason");
            return new GodownDef
            {
                Building = building, UnlockEra = era,
                CapacityKg = BoundedInt(d, p, "capacityKg", 1, 1_000_000),
                SpoilageFactor = Bounded(d, p, "spoilageFactor", "0", "1"),
                Holds = holds,
                WarehouseRentPerKgSeason = rent,
                MaxRentTonnes = BoundedInt(d, p, "maxRentTonnes", 1, 1000),
                TenantChance = Bounded(d, p, "tenantChance", "0", "1"),
                LetRentPerKgSeason = letRent,
            };
        }

        /// <summary>
        /// The <c>school</c> blocks of <c>buildings.json</c> (its build) and <c>population.json</c> (pupils, classes, literacy's premium)
        /// (spec 018 §4, ADR 0095): built on the map's <c>school_plot</c>.
        /// </summary>
        private static SchoolDef LoadSchool(string buildingsJson, string populationJson, MapDef map, OnboardingDefs onboarding)
        {
            string p = "buildings.school";
            JObject d = Object(Required(Object(Parse(buildingsJson, "buildings"), "buildings"), "buildings", "school"), p);
            OnlyFields(d, p, "unlockEra", "place", "buildingCost", "equipmentCost", "buildHours");
            string eraId = String(Required(d, p, "unlockEra"), Join(p, "unlockEra"));
            int era = 0;
            if (onboarding != null)
            {
                era = -1;
                for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == eraId) era = i;
                if (era < 0) throw new ContentException(Join(p, "unlockEra"), "unknown era '" + eraId + "'");
            }
            string placeId = String(Required(d, p, "place"), Join(p, "place"));
            PlaceDef place = null;
            foreach (PlaceDef x in map.Places) if (x.Id == placeId) place = x;
            if (place == null || place.Kind != "school_plot") throw new ContentException(Join(p, "place"), "must name the map's school plot");
            var s = new SchoolDef
            {
                UnlockEra = era, Tile = place.Tile,
                BuildingCost = Money(Required(d, p, "buildingCost"), Join(p, "buildingCost")),
                EquipmentCost = Money(Required(d, p, "equipmentCost"), Join(p, "equipmentCost")),
                BuildHours = BoundedInt(d, p, "buildHours", 1, 24 * 30),
            };
            if (s.BuildingCost <= 0 || s.EquipmentCost < 0) throw new ContentException(Join(p, "buildingCost"), "must be above 0");

            p = "population.school";
            JObject q = Object(Required(Object(Parse(populationJson, "population"), "population"), "population", "school"), p);
            OnlyFields(q, p, "seatsPerTeacher", "reach", "pupilAge", "primaryYears", "upkeepPerSeason", "adultClass", "literatePremium", "literacyFromAge");
            s.SeatsPerTeacher = BoundedInt(q, p, "seatsPerTeacher", 1, 100);
            s.Reach = BoundedInt(q, p, "reach", 100, 100000); // spec 023 §3.6: a home farther than this from the school gets no school year
            string ap = Join(p, "pupilAge");
            JObject age = Object(Required(q, p, "pupilAge"), ap);
            OnlyFields(age, ap, "min", "max");
            s.PupilAgeMin = BoundedInt(age, ap, "min", 3, 20);
            s.PupilAgeMax = BoundedInt(age, ap, "max", s.PupilAgeMin, 20);
            s.PrimaryYears = BoundedInt(q, p, "primaryYears", 1, s.PupilAgeMax - s.PupilAgeMin + 1);
            s.UpkeepPerSeason = Money(Required(q, p, "upkeepPerSeason"), Join(p, "upkeepPerSeason"));
            string cp = Join(p, "adultClass");
            JObject c = Object(Required(q, p, "adultClass"), cp);
            OnlyFields(c, cp, "size", "cost", "hours", "minAge");
            s.ClassSize = BoundedInt(c, cp, "size", 1, 60);
            s.ClassCost = Money(Required(c, cp, "cost"), Join(cp, "cost"));
            s.ClassHours = BoundedInt(c, cp, "hours", 1, 24 * 30);
            s.ClassMinAge = BoundedInt(c, cp, "minAge", s.PupilAgeMax + 1, 30); // nobody falls between the school and the class (spec 018 §3.1)
            if (s.ClassMinAge != s.PupilAgeMax + 1) throw new ContentException(Join(cp, "minAge"), "must follow the pupils' oldest age");
            s.LiteratePremium = Bounded(q, p, "literatePremium", "0", "1");
            s.LiteracyFromAge = BoundedInt(q, p, "literacyFromAge", s.PupilAgeMin, s.ClassMinAge); // the census counts 7 and older
            return s;
        }

        private static StartDef LoadStart(string json, MapDef map, List<BuildingDef> buildings, MarketDefs market, FarmDefs farm, LandDef land)
        {
            const string root = "start";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "inheritedParcels", "buildings", "startingCash", "store", "savedSeedAge");

            string ip = root + ".inheritedParcels";
            List<JToken> parcelTokens = NonEmptyArray(o, root, "inheritedParcels");
            var inherited = new List<int>();
            var homeTiles = new List<int>();
            for (int i = 0; i < parcelTokens.Count; i++)
            {
                string p = Index(ip, i);
                string id = String(parcelTokens[i], p);
                int parcel = map.IndexOfParcel(id);
                if (parcel < 0) throw new ContentException(p, "unknown id '" + id + "'");
                if (inherited.Contains(parcel)) throw new ContentException(p, "duplicate parcel '" + id + "'");
                inherited.Add(parcel);
                homeTiles.AddRange(map.Parcels[parcel].Tiles);
            }
            bool hasYard = false;
            foreach (int t in homeTiles) hasYard |= map.Tiles[t].Terrain == Terrain.Yard;
            if (!hasYard) throw new ContentException(ip, "the inherited land needs a yard tile");
            for (int i = 0; i < land.WellTiles.Count; i++)
            {
                int t = land.WellTiles[i];
                if (t < 0 || t >= map.Tiles.Count || !homeTiles.Contains(t) || map.Tiles[t].Terrain != Terrain.Farm)
                    throw new ContentException(Index("land.well.irrigatedTiles", i), "tile " + t + " is not an inherited farm tile");
            }

            List<JToken> tokens = NonEmptyArray(o, root, "buildings");
            var placed = new List<StartBuilding>();
            bool hasWell = false;
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".buildings", i);
                JObject b = Object(tokens[i], p);
                OnlyFields(b, p, "building", "tile");
                int def = Ref(b, p, "building", buildings.ConvertAll(x => x.Id));
                int tile = Int(Required(b, p, "tile"), p + ".tile");
                Range(tile, 0, map.Tiles.Count - 1, p + ".tile");
                if (map.Tiles[tile].Terrain != Terrain.Yard) throw new ContentException(p + ".tile", "buildings stand on yard tiles only");
                if (!homeTiles.Contains(tile)) throw new ContentException(p + ".tile", "start buildings stand on the inherited land");
                hasWell |= buildings[def].Id == BuildingDef.WellId;
                placed.Add(new StartBuilding(def, tile));
            }
            if (!hasWell) throw new ContentException(root + ".buildings", "the inherited land needs the well");

            // The inherited store (spec 004 §3.5): quantities in each good's unit; it must fit the start buildings' store.
            long capacityGrams = 0;
            foreach (StartBuilding b in placed) capacityGrams += buildings[b.Building].StoreCapacityKg * 1000;
            var store = new List<StartStock>();
            long weight = 0;
            string sp = root + ".store";
            List<JToken> stockTokens = Array(Required(o, root, "store"), sp);
            for (int i = 0; i < stockTokens.Count; i++)
            {
                string p = Index(sp, i);
                JObject s = Object(stockTokens[i], p);
                OnlyFields(s, p, "good", "quantity");
                int good = Ref(s, p, "good", GoodIds(market));
                foreach (StartStock seen in store)
                    if (seen.Good == good) throw new ContentException(p + ".good", "duplicate good '" + market.Goods[good].Id + "'");
                GoodDef g = market.Goods[good];
                Fixed units = Number(Required(s, p, "quantity"), p + ".quantity");
                if (units <= Fixed.Zero) throw new ContentException(p + ".quantity", "must be more than 0");
                long q = units.MulRatio(g.UnitSize, 1).RoundToLong();
                store.Add(new StartStock(good, q));
                weight += Sim.Core.Market.Store.WeightGrams(g, q);
            }
            if (weight > capacityGrams)
                throw new ContentException(sp, "the inherited store weighs " + weight / 1000 + " kg, more than the store's " + capacityGrams / 1000 + " kg");

            // Saved-seed age of the inherited grain (ADR 0032): crop id → seasons of growth.
            var ages = new Fixed?[farm.Crops.Count];
            string ap = root + ".savedSeedAge";
            JObject ageObj = Object(Required(o, root, "savedSeedAge"), ap);
            foreach (JProperty prop in ageObj.Properties())
            {
                int c = farm.IndexOfCrop(prop.Name);
                if (c < 0) throw new ContentException(Join(ap, prop.Name), "unknown crop '" + prop.Name + "'");
                if (!farm.Crops[c].CanSaveSeed) throw new ContentException(Join(ap, prop.Name), "this crop's seed can't be saved");
                Fixed age = Number(prop.Value, Join(ap, prop.Name));
                Range(age, Fixed.Zero, Fixed.FromInt(100), Join(ap, prop.Name));
                ages[c] = age;
            }

            return new StartDef(inherited, placed, Money(Required(o, root, "startingCash"), root + ".startingCash"), store, ages);
        }

        private static LedgerDef LoadFinance(string json, out CreditScoreDef score)
        {
            const string root = "finance";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "ledger", "credit");
            string lp = root + ".ledger";
            JObject l = Object(Required(o, root, "ledger"), lp);
            OnlyFields(l, lp, "retainSeasons", "debtComfortableUnder", "debtRiskyOver", "savingsInterest", "savingsMinimum", "savingsMaxPerMove", "savingsStep", "milestones");
            int retain = Int(Required(l, lp, "retainSeasons"), lp + ".retainSeasons");
            Range(retain, 1, 16, lp + ".retainSeasons");
            // Optional, so the frozen golden content (retainSeasons only) still loads: the rural lending norms, 30% and 60%.
            Fixed comfortable = l["debtComfortableUnder"] == null ? Fixed.FromRatio(3, 10) : Bounded(l, lp, "debtComfortableUnder", "0.05", "0.95");
            Fixed risky = l["debtRiskyOver"] == null ? Fixed.FromRatio(6, 10) : Bounded(l, lp, "debtRiskyOver", "0.05", "0.95");
            if (comfortable >= risky) throw new ContentException(lp + ".debtComfortableUnder", "must be below debtRiskyOver");
            // The co-op bank's savings rate a season (1.5%, about 6% a year) and the least you can put in (1,000 coins); optional like the bands.
            Fixed savings = l["savingsInterest"] == null ? Fixed.FromRatio(15, 1000) : Bounded(l, lp, "savingsInterest", "0", "0.1");
            long savingsMin = l["savingsMinimum"] == null ? 100 * Sim.Core.Finance.Money.Coin : Money(l["savingsMinimum"], lp + ".savingsMinimum");
            if (savingsMin < Sim.Core.Finance.Money.Coin) throw new ContentException(lp + ".savingsMinimum", "must be at least 1 coin");
            // The savings sheet's slider (owner, 2026-11-13): the most moved at once and its step; optional, 1,00,000 and 1,000.
            long savingsMax = l["savingsMaxPerMove"] == null ? 0 : Money(l["savingsMaxPerMove"], lp + ".savingsMaxPerMove");
            long savingsStep = l["savingsStep"] == null ? 0 : Money(l["savingsStep"], lp + ".savingsStep");
            if (l["savingsMaxPerMove"] != null && savingsMax < savingsMin) throw new ContentException(lp + ".savingsMaxPerMove", "must be at least savingsMinimum");
            if (l["savingsStep"] != null && savingsStep < Sim.Core.Finance.Money.Coin) throw new ContentException(lp + ".savingsStep", "must be at least 1 coin");

            // The wealth milestones' numbers (spec 019 §3.6): optional, so content without them checks no milestone.
            MilestonesDef milestones = null;
            if (l["milestones"] != null)
            {
                string mp = lp + ".milestones";
                JObject m = Object(l["milestones"], mp);
                OnlyFields(m, mp, "savings", "netWorthTimes", "passivePercent");
                long lakh = Money(Required(m, mp, "savings"), mp + ".savings");
                if (lakh < Sim.Core.Finance.Money.Coin) throw new ContentException(mp + ".savings", "must be at least 1 coin");
                int times = Int(Required(m, mp, "netWorthTimes"), mp + ".netWorthTimes");
                Range(times, 2, 100, mp + ".netWorthTimes");
                int passive = Int(Required(m, mp, "passivePercent"), mp + ".passivePercent");
                Range(passive, 1, 1000, mp + ".passivePercent");
                milestones = new MilestonesDef(lakh, times, passive);
            }

            score = null;
            if (o["credit"] != null)
            {
                string cp = root + ".credit";
                JObject c = Object(o["credit"], cp);
                OnlyFields(c, cp, "min", "max", "startScore", "fullScore", "onTimeGain", "cleanSeasonGain", "missedPenalty",
                    "defaultPenalty", "restructurePenalty", "foreclosureScore", "finalNoticeLiveHours");
                int I(string f) { return Int(Required(c, cp, f), Join(cp, f)); }
                int min = I("min"), max = I("max");
                if (min >= max) throw new ContentException(Join(cp, "min"), "must be below max");
                int InScore(string f) { int v = I(f); Range(v, min, max, Join(cp, f)); return v; }
                int Gain(string f, int hi) { int v = I(f); Range(v, 0, hi, Join(cp, f)); return v; }
                int start = InScore("startScore"), full = InScore("fullScore"), foreclosure = InScore("foreclosureScore");
                int onTime = Gain("onTimeGain", 100), clean = Gain("cleanSeasonGain", 100);
                int missed = Gain("missedPenalty", 600), dflt = Gain("defaultPenalty", 600), restructure = Gain("restructurePenalty", 600);
                int notice = I("finalNoticeLiveHours");
                Range(notice, 1, 168, Join(cp, "finalNoticeLiveHours"));
                score = new CreditScoreDef(min, max, start, full, onTime, clean, missed, dflt, restructure, foreclosure, notice);
            }
            return new LedgerDef(retain, comfortable, risky, savings, savingsMin, milestones, savingsMax, savingsStep);
        }

        private static List<LenderDef> LoadLenders(string json, CreditScoreDef score)
        {
            const string root = "lenders";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "lenders");
            List<JToken> tokens = NonEmptyArray(o, root, "lenders");
            var lenders = new List<LenderDef>();
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".lenders", i);
                JObject d = Object(tokens[i], p);
                OnlyFields(d, p, "id", "nameKey", "baseRate", "rateSlopePer100", "refScore", "penaltyRate", "schedule", "minTerm", "maxTerm",
                    "minAmount", "secured", "baseLimit", "collateralLtv", "livestockLtv", "houseLtv", "equipmentLtv", "incomeMultiple", "minScore", "scoreScaledLimit", "graceCloses",
                    "restructureExtraSeasons", "eraCaps");
                string id = UniqueId(d, p, lenders.ConvertAll(x => x.Id));
                if (id != LenderDef.MoneylenderId && id != LenderDef.BankId)
                    throw new ContentException(Join(p, "id"), "must be '" + LenderDef.MoneylenderId + "' or '" + LenderDef.BankId + "'");

                string sched = String(Required(d, p, "schedule"), Join(p, "schedule"));
                LoanSchedule schedule = sched == "bullet" ? LoanSchedule.Bullet : sched == "equalPrincipal" ? LoanSchedule.EqualPrincipal
                    : throw new ContentException(Join(p, "schedule"), "expected bullet or equalPrincipal");
                int minTerm = Int(Required(d, p, "minTerm"), Join(p, "minTerm")), maxTerm = Int(Required(d, p, "maxTerm"), Join(p, "maxTerm"));
                Range(minTerm, 1, 40, Join(p, "minTerm"));
                Range(maxTerm, 1, 40, Join(p, "maxTerm"));
                if (minTerm > maxTerm) throw new ContentException(Join(p, "minTerm"), "must not be above maxTerm");
                int refScore = Int(Required(d, p, "refScore"), Join(p, "refScore"));
                Range(refScore, score.Min, score.Max, Join(p, "refScore"));
                int minScore = Int(Required(d, p, "minScore"), Join(p, "minScore"));
                Range(minScore, score.Min, score.Max, Join(p, "minScore"));
                int grace = Int(Required(d, p, "graceCloses"), Join(p, "graceCloses"));
                Range(grace, 1, 8, Join(p, "graceCloses"));
                int extra = Int(Required(d, p, "restructureExtraSeasons"), Join(p, "restructureExtraSeasons"));
                Range(extra, 0, 12, Join(p, "restructureExtraSeasons"));
                long minAmount = Money(Required(d, p, "minAmount"), Join(p, "minAmount"));
                if (minAmount < Sim.Core.Finance.Money.Coin) throw new ContentException(Join(p, "minAmount"), "must be at least 1 coin");

                string ep = Join(p, "eraCaps");
                JObject caps = Object(Required(d, p, "eraCaps"), ep);
                var eraCaps = new Dictionary<string, long>();
                foreach (JProperty prop in caps.Properties()) eraCaps[prop.Name] = Money(prop.Value, Join(ep, prop.Name));
                if (!eraCaps.ContainsKey(LenderDef.HomesteadEra)) throw new ContentException(ep, "missing the '" + LenderDef.HomesteadEra + "' era cap");

                lenders.Add(new LenderDef(id, String(Required(d, p, "nameKey"), Join(p, "nameKey")),
                    Bounded(d, p, "baseRate", "0", "0.25"), Bounded(d, p, "rateSlopePer100", "0", "0.05"), refScore,
                    Bounded(d, p, "penaltyRate", "0", "0.25"), schedule, minTerm, maxTerm, minAmount,
                    Bool(Required(d, p, "secured"), Join(p, "secured")), Money(Required(d, p, "baseLimit"), Join(p, "baseLimit")),
                    Bounded(d, p, "collateralLtv", "0", "1"), Bounded(d, p, "incomeMultiple", "0", "4"), minScore,
                    Bool(Required(d, p, "scoreScaledLimit"), Join(p, "scoreScaledLimit")), grace, extra, eraCaps)
                    {
                        LivestockLtv = d["livestockLtv"] == null ? Fixed.Zero : Bounded(d, p, "livestockLtv", "0", "1"),
                        HouseLtv = d["houseLtv"] == null ? Fixed.Zero : Bounded(d, p, "houseLtv", "0", "1"),
                        EquipmentLtv = d["equipmentLtv"] == null ? Fixed.Zero : Bounded(d, p, "equipmentLtv", "0", "1"),
                    });
            }
            if (lenders.Count != 2 || lenders[0].Id != LenderDef.MoneylenderId || lenders[1].Id != LenderDef.BankId)
                throw new ContentException(root + ".lenders", "expected the moneylender, then the cooperative bank");
            return lenders;
        }

        // ---- helpers ----

        private static List<string> GoodIds(MarketDefs market)
        {
            var ids = new List<string>();
            foreach (GoodDef g in market.Goods) ids.Add(g.Id);
            return ids;
        }

        private static List<string> ParcelIds(MapDef map)
        {
            var ids = new List<string>();
            foreach (ParcelDef p in map.Parcels) ids.Add(p.Id);
            return ids;
        }

        private static List<JToken> NonEmptyArray(JObject o, string path, string name)
        {
            List<JToken> list = Array(Required(o, path, name), Join(path, name));
            if (list.Count == 0) throw new ContentException(Join(path, name), "must not be empty");
            return list;
        }

        private static string UniqueId(JObject o, string path, List<string> seen)
        {
            string id = String(Required(o, path, "id"), path + ".id");
            if (seen.Contains(id)) throw new ContentException(path + ".id", "duplicate id '" + id + "'");
            return id;
        }

        /// <summary>An id reference resolved to its index in <paramref name="ids"/>.</summary>
        private static int Ref(JObject o, string path, string name, List<string> ids)
        {
            string id = String(Required(o, path, name), Join(path, name));
            int i = ids.IndexOf(id);
            if (i < 0) throw new ContentException(Join(path, name), "unknown id '" + id + "'");
            return i;
        }

        private static int BoundedInt(JObject o, string path, string name, int min, int max)
        {
            int v = Int(Required(o, path, name), Join(path, name));
            Range(v, min, max, Join(path, name));
            return v;
        }

        private static Fixed Bounded(JObject o, string path, string name, string min, string max)
        {
            Fixed v = Number(Required(o, path, name), Join(path, name));
            Range(v, Fixed.Parse(min), Fixed.Parse(max), Join(path, name));
            return v;
        }
    }
}
