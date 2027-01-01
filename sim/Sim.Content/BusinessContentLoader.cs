using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary>Loads <c>content/businesses.json</c> (spec 016 §4) and checks its bounds and its links to the goods and eras.</summary>
        private static BusinessDefs LoadBusinesses(string json, MarketDefs market, OnboardingDefs onboarding)
        {
            const string root = "businesses";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "area", "funding", "types", "supplySteps", "supplyLookbackDays", "haulage", "helpers");
            var d = new BusinessDefs();

            string ap = root + ".area";
            JObject a = Object(Required(o, root, "area"), ap);
            OnlyFields(a, ap, "catchmentPeople", "grainPerPersonPerRealDay", "nextVillageFee", "feeTolerance", "marketStockDays", "villageGoods");
            d.CatchmentPeople = BoundedInt(a, ap, "catchmentPeople", 0, 100000);
            d.GrainPerPersonPerRealDay = Bounded(a, ap, "grainPerPersonPerRealDay", "0", "5");
            d.NextVillageFee = Bounded(a, ap, "nextVillageFee", "0", "100");
            d.FeeTolerance = Bounded(a, ap, "feeTolerance", "0", "100");
            d.MarketStockDays = BoundedInt(a, ap, "marketStockDays", 1, 30);
            var village = new List<string>(); // the goods a mill also offers the village market (US-264, spec 016 §3.5c)
            if (a["villageGoods"] != null) foreach (JToken v in Array(a["villageGoods"], ap + ".villageGoods")) village.Add(String(v, ap + ".villageGoods"));
            d.VillageGoods = village;

            string fp = root + ".funding";
            JObject f = Object(Required(o, root, "funding"), fp);
            OnlyFields(f, fp, "businessLtv", "termSeasons", "overdraftLimit", "overdraftRate", "closingSaleShare", "lender", "guaranteeTermSeasons");
            d.BusinessLtv = Bounded(f, fp, "businessLtv", "0", "1");
            d.TermSeasons = BoundedInt(f, fp, "termSeasons", 1, 40);
            d.OverdraftLimit = Bounded(f, fp, "overdraftLimit", "0", "4");
            d.OverdraftRate = Bounded(f, fp, "overdraftRate", "0", "0.5");
            d.ClosingSaleShare = Bounded(f, fp, "closingSaleShare", "0", "1");
            d.LenderId = String(Required(f, fp, "lender"), fp + ".lender");
            d.GuaranteeTermSeasons = BoundedInt(f, fp, "guaranteeTermSeasons", 1, 40);

            if (o["supplySteps"] != null) // optional (spec 030 §4): kg a day, ascending, each above the one before
            {
                d.SupplySteps = new List<long>();
                foreach (JToken v in NonEmptyArray(o, root, "supplySteps"))
                {
                    long grams = Int(v, root + ".supplySteps") * 1000L; // a whole number of kg, kept in grams
                    if (grams <= 0 || (d.SupplySteps.Count > 0 && grams <= d.SupplySteps[d.SupplySteps.Count - 1])) throw new ContentException(root + ".supplySteps", "must be above 0 and ascending");
                    d.SupplySteps.Add(grams);
                }
            }
            if (o["helpers"] != null) // ADR 0387
            {
                string ep = root + ".helpers";
                JObject e = Object(o["helpers"], ep);
                OnlyFields(e, ep, "max", "equipmentShare");
                d.Helpers = new HelpersDef { Max = BoundedInt(e, ep, "max", 1, 20), EquipmentShare = Bounded(e, ep, "equipmentShare", "0", "1") };
            }
            if (o["haulage"] != null)
            {
                string hp = root + ".haulage";
                JObject h = Object(o["haulage"], hp);
                OnlyFields(h, hp, "ratePerKg", "ownShare", "brickKg", "perMasonDay");
                d.Haulage = new HaulageDef
                {
                    RatePerKg = Bounded(h, hp, "ratePerKg", "0", "10"), OwnShare = Bounded(h, hp, "ownShare", "0", "1"),
                    BrickGrams = BoundedInt(h, hp, "brickKg", 1, 20) * 1000L, PerMasonDay = Money(Required(h, hp, "perMasonDay"), hp + ".perMasonDay"),
                };
            }
            if (o["supplyLookbackDays"] != null) d.SupplyLookbackDays = BoundedInt(o, root, "supplyLookbackDays", 1, 8);

            List<JToken> tokens = NonEmptyArray(o, root, "types");
            var types = new List<BusinessTypeDef>();
            for (int i = 0; i < tokens.Count; i++)
            {
                string p = Index(root + ".types", i);
                JObject t = Object(tokens[i], p);
                OnlyFields(t, p, "id", "nameKey", "era", "building", "equipment", "buildHours", "worker", "workerSkill", "wage", "kgPerHour", "powerPerKg", "repairsShare",
                    "openHour", "closeHour", "fee", "ownPerDay", "input", "outputs", "recipes", "shops", "takesMilk", "neighbourMilkPremium",
                    "use", "needs", "kind", "pitchBuilding", "capacityPerHour", "goods", "cup", "good", "kiln", "tuition", "meals", "crew", "millTrade", "plant", "firm", "truck", "bus", "headless", "hardware", "dairyFarm", "clinic", "hotel", "eveningLight", "acres", "mall", "itFirm", "export");
                var x = new BusinessTypeDef { Id = UniqueId(t, p, types.ConvertAll(y => y.Id)), NameKey = String(Required(t, p, "nameKey"), p + ".nameKey") };
                string era = String(Required(t, p, "era"), p + ".era");
                x.Era = -1;
                for (int e = 0; e < onboarding.Eras.Count; e++) if (onboarding.Eras[e].Id == era) x.Era = e;
                if (x.Era < 0) throw new ContentException(p + ".era", "unknown era '" + era + "'");
                if (t["use"] != null)
                {
                    int use = System.Array.IndexOf(new[] { "agricultural", "residential", "commercial", "industrial" }, String(t["use"], p + ".use"));
                    if (use < 0 || use == 1) throw new ContentException(p + ".use", "expected agricultural, commercial or industrial");
                    x.Use = use;
                }
                if (t["needs"] != null)
                    foreach (JToken n in Array(t["needs"], p + ".needs"))
                    {
                        int need = System.Array.IndexOf(new[] { "road", "power", "water", "grid" }, String(n, p + ".needs"));
                        if (need < 0) throw new ContentException(p + ".needs", "expected road, power, water or grid");
                        x.Needs |= 1 << need;
                    }
                JObject b = Object(Required(t, p, "building"), p + ".building"), q = Object(Required(t, p, "equipment"), p + ".equipment");
                x.BuildingValue = Money(Required(b, p + ".building", "value"), p + ".building.value");
                x.BuildingLifeSeasons = BoundedInt(b, p + ".building", "lifeSeasons", 1, 400);
                x.EquipmentValue = Money(Required(q, p + ".equipment", "value"), p + ".equipment.value");
                x.EquipmentLifeSeasons = BoundedInt(q, p + ".equipment", "lifeSeasons", 1, 400);
                x.BuildHours = BoundedInt(t, p, "buildHours", 1, 240);
                if (t["acres"] != null) x.Acres = BoundedInt(t, p, "acres", 1, 2);
                x.Worker = String(Required(t, p, "worker"), p + ".worker");
                x.Headless = t["headless"] != null && Bool(t["headless"], p + ".headless");
                string skill = t["workerSkill"] == null ? "crafting" : String(t["workerSkill"], p + ".workerSkill");
                if (skill != "crafting" && skill != "farming") throw new ContentException(p + ".workerSkill", "expected crafting or farming");
                x.WorkerFarms = skill == "farming";
                x.Wage = Money(Required(t, p, "wage"), p + ".wage");
                x.EveningLight = t["eveningLight"] == null ? 0 : BoundedInt(t, p, "eveningLight", 0, 1000) * Sim.Core.Finance.Money.Coin;
                Shop(x, t, p, market);
                // A stall or tea stall sells what it's given, at its own rate (capacityPerHour); the others work kg an hour.
                if (t["tuition"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null || t["kiln"] != null) throw new ContentException(p + ".tuition", "a tuition centre teaches pupils: no recipes, input, outputs, shop kind or kiln");
                    x.Tuition = Tuition(t, p);
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    if ((x.CloseHour - x.OpenHour) % x.Tuition.Batches != 0) throw new ContentException(p + ".tuition.batches", "the open hours must split into whole batches");
                    types.Add(x);
                    continue;
                }
                if (t["dairyFarm"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null || t["plant"] != null) throw new ContentException(p + ".dairyFarm", "a dairy farm keeps animals: no recipes, input, outputs, plant lines or shop kind");
                    x.Crew = Crew(t, p, x);
                    JObject farm = Object(t["dairyFarm"], p + ".dairyFarm");
                    OnlyFields(farm, p + ".dairyFarm", "animalsPerShed");
                    x.DairyFarm = new DairyFarmDef { AnimalsPerShed = BoundedInt(farm, p + ".dairyFarm", "animalsPerShed", 1, 40) };
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    x.OwnPerDay = 0;
                    types.Add(x);
                    continue;
                }
                if (t["mall"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null) throw new ContentException(p + ".mall", "a mall lets units: no recipes, input, outputs or shop kind");
                    x.Crew = Crew(t, p, x);
                    x.Mall = Mall(t, p);
                    x.Plot = "mall_plot";
                    if (x.Crew.Sizes[0].Capacity != x.Mall.GroundUnits) throw new ContentException(p + ".mall.groundUnits", "the first size is the ground floor");
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    types.Add(x);
                    continue;
                }
                if (t["export"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null || t["crew"] != null) throw new ContentException(p + ".export", "an export house sends what your mills make: no recipes, input, outputs, shop kind or crew");
                    JObject ex = Object(t["export"], p + ".export");
                    OnlyFields(ex, p + ".export", "plotRent");
                    x.Export = new ExportDef { PlotRent = Money(Required(ex, p + ".export", "plotRent"), p + ".export.plotRent") };
                    x.Plot = "export_plot";
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    types.Add(x);
                    continue;
                }
                if (t["itFirm"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null) throw new ContentException(p + ".itFirm", "an IT firm works for clients: no recipes, input, outputs or shop kind");
                    string ip = p + ".itFirm";
                    JObject firm = Object(t["itFirm"], ip);
                    OnlyFields(firm, ip, "plotRent", "outsiderWage", "steadyPay", "projectPay", "leaveChance", "recessionChance", "powerPerDesk");
                    x.Crew = Crew(t, p, x);
                    foreach (CrewSize z in x.Crew.Sizes) if (z.Capacity != z.Posts - 1) throw new ContentException(p + ".crew.sizes", "a desk for every post but the head's");
                    x.It = new ItFirmDef
                    {
                        PlotRent = Money(Required(firm, ip, "plotRent"), ip + ".plotRent"), OutsiderWage = Money(Required(firm, ip, "outsiderWage"), ip + ".outsiderWage"), SteadyPay = Money(Required(firm, ip, "steadyPay"), ip + ".steadyPay"),
                        ProjectPay = Money(Required(firm, ip, "projectPay"), ip + ".projectPay"), LeaveChance = Bounded(firm, ip, "leaveChance", "0", "1"), RecessionChance = Bounded(firm, ip, "recessionChance", "0", "1"),
                        PowerPerDesk = Money(Required(firm, ip, "powerPerDesk"), ip + ".powerPerDesk"),
                    };
                    x.Plot = "it_plot";
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    types.Add(x);
                    continue;
                }
                if (t["hotel"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null) throw new ContentException(p + ".hotel", "a hotel lets rooms: no recipes, input, outputs or shop kind");
                    x.Crew = Crew(t, p, x);
                    string hp = p + ".hotel";
                    JObject h = Object(t["hotel"], hp);
                    OnlyFields(h, hp, "travellersPerNight", "rates", "usual", "nightsPerRoom", "occupancy", "fullOccupancy", "rateShift", "starShift", "rateStars", "suppliesPerNight");
                    var rates = new List<long>();
                    foreach (JToken v in NonEmptyArray(h, hp, "rates")) rates.Add(Money(v, hp + ".rates"));
                    var shift = new List<Fixed>();
                    foreach (JToken v in NonEmptyArray(h, hp, "rateShift")) shift.Add(Bounded(new JObject { ["v"] = v }, hp + ".rateShift", "v", "-1", "1"));
                    var stars = new List<Fixed>();
                    foreach (JToken v in NonEmptyArray(h, hp, "rateStars")) stars.Add(Bounded(new JObject { ["v"] = v }, hp + ".rateStars", "v", "-5", "5"));
                    if (shift.Count != rates.Count || stars.Count != rates.Count) throw new ContentException(hp, "a shift and a star change for each rate");
                    x.Hotel = new HotelDef
                    {
                        TravellersPerNight = BoundedInt(h, hp, "travellersPerNight", 0, 10_000), Rates = rates.AsReadOnly(), Usual = BoundedInt(h, hp, "usual", 0, rates.Count - 1),
                        NightsPerRoom = BoundedInt(h, hp, "nightsPerRoom", 1, 400), Occupancy = Bounded(h, hp, "occupancy", "0", "1"), FullOccupancy = Bounded(h, hp, "fullOccupancy", "0.01", "1"),
                        RateShift = shift.AsReadOnly(), StarShift = Bounded(h, hp, "starShift", "0", "1"), RateStars = stars.AsReadOnly(), SuppliesPerNight = Money(Required(h, hp, "suppliesPerNight"), hp + ".suppliesPerNight"),
                    };
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.FromInt(x.Hotel.Usual); // the business's fee is the rate chosen
                    x.OwnPerDay = 0;
                    types.Add(x);
                    continue;
                }
                if (t["clinic"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null) throw new ContentException(p + ".clinic", "a clinic sees patients: no recipes, input, outputs or shop kind");
                    string cp = p + ".clinic";
                    JObject c = Object(t["clinic"], cp);
                    OnlyFields(c, cp, "capacity", "reach", "fees", "usual", "share", "feeShift", "starShift", "feeStars");
                    var fees = new List<long>();
                    foreach (JToken v in NonEmptyArray(c, cp, "fees")) fees.Add(Money(v, cp + ".fees"));
                    var shift = new List<Fixed>();
                    foreach (JToken v in NonEmptyArray(c, cp, "feeShift")) shift.Add(Bounded(new JObject { ["v"] = v }, cp + ".feeShift", "v", "-1", "1"));
                    var stars = new List<Fixed>();
                    foreach (JToken v in NonEmptyArray(c, cp, "feeStars")) stars.Add(Bounded(new JObject { ["v"] = v }, cp + ".feeStars", "v", "-5", "5"));
                    if (shift.Count != fees.Count || stars.Count != fees.Count) throw new ContentException(cp, "a shift and a star change for each fee");
                    x.Clinic = new ClinicBusinessDef
                    {
                        Capacity = BoundedInt(c, cp, "capacity", 1, 10_000), Reach = BoundedInt(c, cp, "reach", 100, 10_000), Fees = fees.AsReadOnly(), Usual = BoundedInt(c, cp, "usual", 0, fees.Count - 1),
                        Share = Bounded(c, cp, "share", "0", "1"), FeeShift = shift.AsReadOnly(), StarShift = Bounded(c, cp, "starShift", "0", "1"), FeeStars = stars.AsReadOnly(),
                    };
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.FromInt(x.Clinic.Usual); // the business's fee is the preset chosen
                    x.OwnPerDay = 0;
                    types.Add(x);
                    continue;
                }
                if (t["plant"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null || t["millTrade"] != null) throw new ContentException(p + ".plant", "the food plant has its lines: no recipes, input, outputs, mill lines or shop kind");
                    x.Crew = Crew(t, p, x);
                    x.Plant = Plant(t, p, market);
                    x.Input = -1;
                    var made = new List<BusinessOutput>();
                    foreach (PlantLine l in x.Plant.Lines)
                    {
                        made.Add(new BusinessOutput(l.Output, Fixed.One));
                        if (l.By >= 0) made.Add(new BusinessOutput(l.By, Fixed.One));
                    }
                    x.Outputs = made.AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    x.OwnPerDay = 0;
                    x.NeighbourMilkPremium = t["neighbourMilkPremium"] == null ? Fixed.Zero : Bounded(t, p, "neighbourMilkPremium", "0", "100");
                    types.Add(x);
                    continue;
                }
                if (t["millTrade"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null) throw new ContentException(p + ".millTrade", "the rice and oil mill has its lines: no recipes, input, outputs or shop kind");
                    x.Crew = Crew(t, p, x);
                    x.MillTrade = MillTrade(t, p, market);
                    x.Input = -1;
                    var made = new List<BusinessOutput>(); // everything it makes, so the village can buy it like a mill's atta (US-264)
                    foreach (MillLine l in x.MillTrade.Lines) made.AddRange(l.Outputs);
                    x.Outputs = made.AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One; // the villagers' fee as a share of the usual one
                    x.OwnPerDay = (Bounded(t, p, "ownPerDay", "0", "100000") * Fixed.FromInt(1000)).RoundToLong();
                    types.Add(x);
                    continue;
                }
                if (t["truck"] != null || t["bus"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null || t["millTrade"] != null || t["firm"] != null) throw new ContentException(p + ".truck", "a transport company carries: no recipes, input, outputs or shop kind");
                    x.Crew = Crew(t, p, x);
                    if (t["truck"] != null) x.Truck = Truck(t, p);
                    else x.Bus = Bus(t, p);
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    types.Add(x);
                    continue;
                }
                if (t["firm"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null || t["millTrade"] != null) throw new ContentException(p + ".firm", "the construction firm sells mason-days: no recipes, input, outputs, shop kind or mill");
                    x.Crew = Crew(t, p, x);
                    x.Firm = Firm(t, p);
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    types.Add(x);
                    continue;
                }
                if (t["hardware"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null) throw new ContentException(p + ".hardware", "a hardware store sells materials: no recipes, input, outputs or shop kind");
                    x.Hardware = Hardware(t, p);
                    x.Input = -1;
                    x.Outputs = new List<BusinessOutput>().AsReadOnly();
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    x.Fee = Fixed.One;
                    types.Add(x);
                    continue;
                }
                if (t["kiln"] != null)
                {
                    if (t["recipes"] != null || t["input"] != null || t["outputs"] != null || t["kind"] != null) throw new ContentException(p + ".kiln", "a kiln fires bricks: no recipes, input, outputs or shop kind");
                    x.Kiln = Kiln(t, p);
                    x.GramsPerHour = 0;
                    x.PowerPerKg = Fixed.Zero;
                    x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                    x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                    x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                    types.Add(x);
                    continue;
                }
                x.GramsPerHour = x.IsShop && t["recipes"] == null && t["kgPerHour"] == null ? x.Kind == ShopKind.Veg || x.Kind == ShopKind.Grocery ? x.CapacityPerHour : 0
                    : (Bounded(t, p, "kgPerHour", "1", "10000") * Fixed.FromInt(1000)).RoundToLong();
                x.PowerPerKg = t["powerPerKg"] == null ? Fixed.Zero : Bounded(t, p, "powerPerKg", "0", "100");
                x.RepairsShare = Bounded(t, p, "repairsShare", "0", "1");
                x.OpenHour = BoundedInt(t, p, "openHour", 0, 23);
                x.CloseHour = BoundedInt(t, p, "closeHour", x.OpenHour + 1, 24);
                x.Fee = t["fee"] == null ? Fixed.Zero : Bounded(t, p, "fee", "0", "100");
                x.OwnPerDay = t["ownPerDay"] == null ? 0 : (Bounded(t, p, "ownPerDay", "0", "100000") * Fixed.FromInt(1000)).RoundToLong();
                x.TakesMilk = t["takesMilk"] != null && Bool(t["takesMilk"], p + ".takesMilk");
                x.NeighbourMilkPremium = t["neighbourMilkPremium"] == null ? Fixed.Zero : Bounded(t, p, "neighbourMilkPremium", "0", "100");
                if (t["recipes"] != null)
                {
                    if (t["input"] != null || t["outputs"] != null) throw new ContentException(p + ".recipes", "a type works by recipes or by an input and outputs, not both");
                    Recipes(x, t, p, market);
                    types.Add(x);
                    continue;
                }
                if (t["shops"] != null) throw new ContentException(p + ".shops", "only a type with recipes sells to the shops");
                if (x.IsShop) // a stall or tea stall: no input or outputs of its own
                {
                    if (t["input"] != null || t["outputs"] != null) throw new ContentException(p + ".input", "a shop sells goods, it doesn't grind them");
                    if (x.IsMeals && (x.Meals.BreakFrom <= x.OpenHour || x.Meals.BreakTo >= x.CloseHour)) throw new ContentException(p + ".meals.break", "the break is between the two sittings, inside the open hours");
                    types.Add(x);
                    continue;
                }
                x.Input = Good(market, t, p, "input");
                JObject outs = Object(Required(t, p, "outputs"), p + ".outputs");
                var outputs = new List<BusinessOutput>();
                Fixed total = Fixed.Zero;
                foreach (JProperty prop in outs.Properties())
                {
                    int g = market.IndexOf(prop.Name);
                    if (g < 0) throw new ContentException(Join(p + ".outputs", prop.Name), "unknown good");
                    Fixed y = Number(prop.Value, Join(p + ".outputs", prop.Name));
                    Range(y, Fixed.Zero, Fixed.One, Join(p + ".outputs", prop.Name));
                    total += y;
                    outputs.Add(new BusinessOutput(g, y));
                }
                if (total > Fixed.One) throw new ContentException(p + ".outputs", "yields add up to more than 1");
                x.Outputs = outputs.AsReadOnly();
                types.Add(x);
            }
            d.Types = types.AsReadOnly();
            return d;
        }

        /// <summary>The hardware store's numbers (spec 038 §3.6, ADR 0276).</summary>
        private static HardwareDef Hardware(JObject t, string p)
        {
            string hp = p + ".hardware";
            JObject o = Object(t["hardware"], hp);
            OnlyFields(o, hp, "costShare", "daily", "villageDaily", "presets", "priceWeight", "traderStars");
            string dp = hp + ".daily";
            JObject d = Object(Required(o, hp, "daily"), dp);
            OnlyFields(d, dp, "bricks", "cement", "timber", "steel");
            var presets = new List<Fixed>();
            foreach (JToken f in Array(Required(o, hp, "presets"), hp + ".presets")) presets.Add(Number(f, hp + ".presets"));
            var x = new HardwareDef
            {
                CostShare = Bounded(o, hp, "costShare", "0", "0.95"), // never above the dearest discount: the store can't lose on a sale
                Daily = new long[] { BoundedInt(d, dp, "bricks", 0, 1000000), BoundedInt(d, dp, "cement", 0, 100000), BoundedInt(d, dp, "timber", 0, 100000), BoundedInt(d, dp, "steel", 0, 100000) * 1000L },
                VillageDaily = Money(Required(o, hp, "villageDaily"), hp + ".villageDaily"), Presets = presets.AsReadOnly(),
                PriceWeight = Bounded(o, hp, "priceWeight", "0", "20"), TraderStars = Bounded(o, hp, "traderStars", "0", "5"),
            };
            foreach (Fixed f in presets) if (f <= x.CostShare) throw new ContentException(hp + ".presets", "a price level must be above the district's share");
            if (presets.Count == 0 || presets[0] != Fixed.One) throw new ContentException(hp + ".presets", "the usual price (1) comes first");
            return x;
        }

        /// <summary>A crew's post wage and sizes (spec 038 §3.1, §3.3), smallest first.</summary>
        private static CrewDef Crew(JObject t, string p, BusinessTypeDef x)
        {
            string cp = p + ".crew";
            JObject c = Object(Required(t, p, "crew"), cp);
            OnlyFields(c, cp, "postWage", "sizes");
            var sizes = new List<CrewSize>();
            List<JToken> list = NonEmptyArray(c, cp, "sizes");
            for (int i = 0; i < list.Count; i++)
            {
                string sp = Index(cp + ".sizes", i);
                JObject s = Object(list[i], sp);
                OnlyFields(s, sp, "posts", "tonnesPerDay", "masonDays", "trucks", "buses", "sheds", "rooms", "units", "desks", "hours", "building", "equipment");
                sizes.Add(new CrewSize
                {
                    Posts = BoundedInt(s, sp, "posts", s["units"] != null ? 0 : 1, 100), // nobody of yours works in a mall
                    Hours = s["hours"] == null ? 0 : BoundedInt(s, sp, "hours", 1, 1000),
                    Capacity = s["units"] != null ? BoundedInt(s, sp, "units", 1, 100) : s["desks"] != null ? BoundedInt(s, sp, "desks", 1, 100) : s["rooms"] != null ? BoundedInt(s, sp, "rooms", 1, 100) : s["sheds"] != null ? BoundedInt(s, sp, "sheds", 1, 10) : s["tonnesPerDay"] != null ? (Bounded(s, sp, "tonnesPerDay", "1", "1000") * Fixed.FromInt(1_000_000)).RoundToLong() : s["buses"] != null ? BoundedInt(s, sp, "buses", 1, 20) : s["trucks"] != null ? BoundedInt(s, sp, "trucks", 1, 20) : BoundedInt(s, sp, "masonDays", 1, 100_000),
                    BuildingValue = Money(Required(s, sp, "building"), sp + ".building"),
                    EquipmentValue = Money(Required(s, sp, "equipment"), sp + ".equipment"),
                });
                if (i > 0 && (s["units"] != null ? sizes[i].Capacity <= sizes[i - 1].Capacity : sizes[i].Posts <= sizes[i - 1].Posts)) throw new ContentException(sp + ".posts", "each size is larger than the one before");
            }
            x.BuildingValue = sizes[0].BuildingValue;
            x.EquipmentValue = sizes[0].EquipmentValue;
            return new CrewDef { PostWage = Money(Required(c, cp, "postWage"), cp + ".postWage"), Sizes = sizes.AsReadOnly() };
        }

        /// <summary>The mall's numbers and its tenants' trades (spec 051 §3.1 to §3.4).</summary>
        private static MallDef Mall(JObject t, string p)
        {
            string mp = p + ".mall";
            JObject o = Object(t["mall"], mp);
            OnlyFields(o, mp, "groundUnits", "plotRent", "guardsPerUnit", "jobsPerUnit", "leaseSeasons", "moveInHours", "names", "openingNames", "clothingShare", "leisureShare", "perHotelNight", "festivalCrowd",
                "repeats", "fullWeight", "rentShare", "minimumShare", "troubleShare", "troubleSeasons", "rivalShare", "trades");
            var repeats = new List<Fixed>();
            foreach (JToken v in NonEmptyArray(o, mp, "repeats")) repeats.Add(Bounded(new JObject { ["v"] = v }, mp + ".repeats", "v", "0.01", "1"));
            for (int i = 1; i < repeats.Count; i++) if (repeats[i] > repeats[i - 1]) throw new ContentException(mp + ".repeats", "each later shop of a trade counts for no more than the one before");
            int ground = BoundedInt(o, mp, "groundUnits", 1, 100);
            var trades = new List<MallTradeDef>();
            List<JToken> list = NonEmptyArray(o, mp, "trades");
            for (int i = 0; i < list.Count; i++)
            {
                string tp = Index(mp + ".trades", i);
                JObject d = Object(list[i], tp);
                OnlyFields(d, tp, "id", "units", "weight", "smallestRent", "fixedRent", "crowd", "rivals", "names", "groundOnly");
                var kinds = new List<ShopKind>();
                if (d["rivals"] != null) foreach (JToken k in Array(d["rivals"], tp + ".rivals")) kinds.Add(ShopKindOf(String(k, tp + ".rivals"), tp + ".rivals"));
                var names = new List<string>();
                foreach (JToken n in NonEmptyArray(d, tp, "names"))
                {
                    string name = String(n, tp + ".names");
                    if (names.Contains(name) || trades.Exists(z => new List<string>(z.Names).Contains(name))) throw new ContentException(tp + ".names", "'" + name + "' is there twice");
                    names.Add(name);
                }
                bool anchor = d["fixedRent"] != null;
                if (anchor == (d["weight"] != null) || anchor == (d["smallestRent"] != null)) throw new ContentException(tp, "a trade has a weight and a smallest rent, or a fixed rent");
                trades.Add(new MallTradeDef
                {
                    Id = UniqueId(d, tp, trades.ConvertAll(z => z.Id)), Units = BoundedInt(d, tp, "units", 1, ground), Weight = anchor ? Fixed.Zero : Bounded(d, tp, "weight", "0.1", "10"),
                    SmallestRent = anchor ? 0 : Money(d["smallestRent"], tp + ".smallestRent"), FixedRent = anchor ? Money(d["fixedRent"], tp + ".fixedRent") : 0,
                    Crowd = d["crowd"] == null ? Fixed.Zero : Bounded(d, tp, "crowd", "0", "2"), GroundOnly = d["groundOnly"] != null && Bool(d["groundOnly"], tp + ".groundOnly"), Rivals = kinds.AsReadOnly(), Names = names.AsReadOnly(),
                });
            }
            return new MallDef
            {
                GroundUnits = ground, PlotRent = Money(Required(o, mp, "plotRent"), mp + ".plotRent"), GuardsPerUnit = Money(Required(o, mp, "guardsPerUnit"), mp + ".guardsPerUnit"), JobsPerUnit = BoundedInt(o, mp, "jobsPerUnit", 0, 50),
                LeaseSeasons = BoundedInt(o, mp, "leaseSeasons", 2, 40), MoveInHours = BoundedInt(o, mp, "moveInHours", 1, 96), Names = BoundedInt(o, mp, "names", 1, 20), OpeningNames = BoundedInt(o, mp, "openingNames", 1, 40),
                ClothingShare = Bounded(o, mp, "clothingShare", "0", "1"), LeisureShare = Bounded(o, mp, "leisureShare", "0", "1"), PerHotelNight = Money(Required(o, mp, "perHotelNight"), mp + ".perHotelNight"),
                FestivalCrowd = Bounded(o, mp, "festivalCrowd", "1", "3"), Repeats = repeats.AsReadOnly(), FullWeight = Bounded(o, mp, "fullWeight", "1", "100"), RentShare = Bounded(o, mp, "rentShare", "0", "1"),
                MinimumShare = Bounded(o, mp, "minimumShare", "0", "1"), TroubleShare = Bounded(o, mp, "troubleShare", "0", "1"), TroubleSeasons = BoundedInt(o, mp, "troubleSeasons", 1, 10),
                RivalShare = Bounded(o, mp, "rivalShare", "0", "0.5"), Trades = trades.AsReadOnly(),
            };
        }

        private static TruckCompanyDef Truck(JObject t, string p)
        {
            string tp = p + ".truck";
            JObject o = Object(t["truck"], tp);
            OnlyFields(o, tp, "loadKg", "legCost", "outsideRate", "rates", "townLegs", "defaultRate", "mandiLoadKg");
            var rates = new List<long>();
            foreach (JToken r in NonEmptyArray(o, tp, "rates")) rates.Add(Money(r, tp + ".rates"));
            var legs = new List<int>();
            foreach (JToken l in NonEmptyArray(o, tp, "townLegs")) legs.Add((int)Int(l, tp + ".townLegs"));
            if (rates.Count != legs.Count) throw new ContentException(tp + ".townLegs", "one count of legs for each rate");
            for (int i = 1; i < rates.Count; i++)
            {
                if (rates[i] <= rates[i - 1]) throw new ContentException(tp + ".rates", "ascending");
                if (legs[i] > legs[i - 1]) throw new ContentException(tp + ".townLegs", "the dearer the rate, the fewer the legs");
            }
            int def = BoundedInt(o, tp, "defaultRate", 0, rates.Count - 1);
            return new TruckCompanyDef
            {
                LoadGrams = BoundedInt(o, tp, "loadKg", 1, 100_000) * 1000L, LegCost = Money(Required(o, tp, "legCost"), tp + ".legCost"), OutsideRate = Money(Required(o, tp, "outsideRate"), tp + ".outsideRate"),
                Rates = rates.AsReadOnly(), TownLegs = legs.AsReadOnly(), DefaultRate = def, LegsPerTruckDay = x_hoursOf(t, p), MandiLoadGrams = BoundedInt(o, tp, "mandiLoadKg", 1, 100_000) * 1000L,
            };
        }

        private static int x_hoursOf(JObject t, string p) { return BoundedInt(t, p, "closeHour", 1, 24) - BoundedInt(t, p, "openHour", 0, 23); }

        private static BusCompanyDef Bus(JObject t, string p)
        {
            string bp = p + ".bus";
            JObject o = Object(t["bus"], bp);
            OnlyFields(o, bp, "seats", "tripsPerBus", "minTripsPerRoad", "dieselPerTrip", "highwayRiders", "fares", "riderShare", "defaultFare", "reachMetres", "farMetres", "commuterHappiness", "landValue", "oldVillageRoad", "estateRoad");
            var fares = new List<long>();
            foreach (JToken f in NonEmptyArray(o, bp, "fares")) fares.Add(Money(f, bp + ".fares"));
            var share = new List<Fixed>();
            foreach (JToken v in NonEmptyArray(o, bp, "riderShare")) share.Add(Number(v, bp + ".riderShare"));
            if (fares.Count != share.Count) throw new ContentException(bp + ".riderShare", "one share for each fare");
            for (int i = 1; i < fares.Count; i++)
            {
                if (fares[i] <= fares[i - 1]) throw new ContentException(bp + ".fares", "ascending");
                if (share[i] > share[i - 1]) throw new ContentException(bp + ".riderShare", "the dearer the fare, the fewer the riders");
            }
            return new BusCompanyDef
            {
                Seats = BoundedInt(o, bp, "seats", 1, 200), TripsPerBus = BoundedInt(o, bp, "tripsPerBus", 1, 100), MinTripsPerRoad = BoundedInt(o, bp, "minTripsPerRoad", 1, 100),
                DieselPerTrip = Money(Required(o, bp, "dieselPerTrip"), bp + ".dieselPerTrip"), HighwayRiders = BoundedInt(o, bp, "highwayRiders", 0, 100_000),
                Fares = fares.AsReadOnly(), RiderShare = share.AsReadOnly(), DefaultFare = BoundedInt(o, bp, "defaultFare", 0, fares.Count - 1),
                ReachMetres = BoundedInt(o, bp, "reachMetres", 0, 10_000), FarMetres = BoundedInt(o, bp, "farMetres", 0, 100_000), CommuterHappiness = BoundedInt(o, bp, "commuterHappiness", 0, 100),
                LandValue = Bounded(o, bp, "landValue", "0", "1"), OldVillageRoad = String(Required(o, bp, "oldVillageRoad"), bp + ".oldVillageRoad"), EstateRoad = String(Required(o, bp, "estateRoad"), bp + ".estateRoad"),
            };
        }

        private static FirmDef Firm(JObject t, string p)
        {
            string fp = p + ".firm";
            JObject f = Object(t["firm"], fp);
            OnlyFields(f, fp, "rates", "speed", "usualBuildersPercent");
            JObject r = Object(Required(f, fp, "rates"), fp + ".rates");
            OnlyFields(r, fp + ".rates", "own", "builders", "outside");
            return new FirmDef
            {
                RateOwn = Money(Required(r, fp + ".rates", "own"), fp + ".rates.own"),
                RateBuilders = Money(Required(r, fp + ".rates", "builders"), fp + ".rates.builders"),
                RateOutside = Money(Required(r, fp + ".rates", "outside"), fp + ".rates.outside"),
                Speed = BoundedInt(f, fp, "speed", 1, 10),
                UsualBuildersPercent = BoundedInt(f, fp, "usualBuildersPercent", 0, 100),
            };
        }

        private static PlantDef Plant(JObject t, string p, MarketDefs market)
        {
            string pp = p + ".plant";
            JObject m = Object(t["plant"], pp);
            OnlyFields(m, pp, "wholesaleShare", "commission", "lines", "haulsOutput", "needsSolar", "headAnswers", "cleaning");
            var lines = new List<PlantLine>();
            List<JToken> list = NonEmptyArray(m, pp, "lines");
            for (int i = 0; i < list.Count; i++)
            {
                string lp = Index(pp + ".lines", i);
                JObject l = Object(list[i], lp);
                OnlyFields(l, lp, "inputs", "output", "yield", "by", "byYield", "powerPerKg", "valleyKg", "neighbours", "ownKg");
                var inputs = new List<int>();
                foreach (JToken g in NonEmptyArray(l, lp, "inputs"))
                {
                    int good = market.IndexOf(String(g, lp + ".inputs"));
                    if (good < 0) throw new ContentException(lp + ".inputs", "unknown good '" + String(g, lp + ".inputs") + "'");
                    inputs.Add(good);
                }
                lines.Add(new PlantLine
                {
                    Inputs = inputs.AsReadOnly(), Output = Good(market, l, lp, "output"), Yield = Bounded(l, lp, "yield", "0.01", "10"), PowerPerKg = Bounded(l, lp, "powerPerKg", "0", "100"),
                    ValleyGrams = (Bounded(l, lp, "valleyKg", "0", "1000000") * Fixed.FromInt(1000)).RoundToLong(), Neighbours = l["neighbours"] != null && (bool)l["neighbours"],
                    By = l["by"] == null ? -1 : Good(market, l, lp, "by"), ByYield = l["by"] == null ? Fixed.Zero : Bounded(l, lp, "byYield", "0.01", "10"),
                    DefaultOwnGrams = l["ownKg"] == null ? 0 : (Bounded(l, lp, "ownKg", "0", "100000") * Fixed.FromInt(1000)).RoundToLong(),
                });
            }
            var d = new PlantDef
            {
                Lines = lines.AsReadOnly(), WholesaleShare = Bounded(m, pp, "wholesaleShare", "0.5", "1"), Commission = Bounded(m, pp, "commission", "0", "0.2"),
                HaulsOutput = m["haulsOutput"] != null && (bool)m["haulsOutput"], NeedsSolar = m["needsSolar"] != null && (bool)m["needsSolar"],
                HeadAnswers = m["headAnswers"] != null && (bool)m["headAnswers"],
            };
            if (m["cleaning"] != null)
            {
                string cp = pp + ".cleaning";
                JObject c = Object(m["cleaning"], cp);
                OnlyFields(c, cp, "share", "upkeep", "leaves");
                d.CleaningShare = Bounded(c, cp, "share", "0", "1");
                d.CleaningUpkeep = Bounded(c, cp, "upkeep", "0", "1");
                d.CleaningLeaves = Bounded(c, cp, "leaves", "0", "1");
            }
            return d;
        }

        private static MillTradeDef MillTrade(JObject t, string p, MarketDefs market)
        {
            string mp = p + ".millTrade";
            JObject m = Object(t["millTrade"], mp);
            OnlyFields(m, mp, "wholesaleShare", "commission", "defaultShare", "lines");
            var lines = new List<MillLine>();
            List<JToken> list = NonEmptyArray(m, mp, "lines");
            if (list.Count != 2) throw new ContentException(mp + ".lines", "two grains: the day is split between them");
            for (int i = 0; i < list.Count; i++)
            {
                string lp = Index(mp + ".lines", i);
                JObject l = Object(list[i], lp);
                OnlyFields(l, lp, "input", "outputs", "powerPerKg", "fee", "areaKgPerPersonPerDay");
                var outputs = new List<BusinessOutput>();
                foreach (JProperty prop in Object(Required(l, lp, "outputs"), lp + ".outputs").Properties())
                {
                    int g = market.IndexOf(prop.Name);
                    if (g < 0) throw new ContentException(Join(lp + ".outputs", prop.Name), "unknown good");
                    Fixed y = Number(prop.Value, Join(lp + ".outputs", prop.Name));
                    Range(y, Fixed.Zero, Fixed.One, Join(lp + ".outputs", prop.Name));
                    outputs.Add(new BusinessOutput(g, y));
                }
                lines.Add(new MillLine
                {
                    Input = Good(market, l, lp, "input"), Outputs = outputs.AsReadOnly(), PowerPerKg = Bounded(l, lp, "powerPerKg", "0", "100"),
                    Fee = Bounded(l, lp, "fee", "0", "100"), AreaKgPerPersonPerDay = Bounded(l, lp, "areaKgPerPersonPerDay", "0", "10"),
                });
            }
            return new MillTradeDef
            {
                Lines = lines.AsReadOnly(), WholesaleShare = Bounded(m, mp, "wholesaleShare", "0.5", "1"), Commission = Bounded(m, mp, "commission", "0", "0.2"),
                DefaultShare = BoundedInt(m, mp, "defaultShare", 0, 100),
            };
        }

        /// <summary>The tuition centre's fields (US-244): batches, the fee and its presets, the stars and take-up, the supplies and the skill gain.</summary>
        private static TuitionDef Tuition(JObject t, string p)
        {
            string tp = p + ".tuition";
            JObject k = Object(t["tuition"], tp);
            OnlyFields(k, tp, "batches", "batchSize", "ageMin", "ageMax", "fee", "presets", "startStars", "takeUpLow", "takeUpHigh", "nearShare", "nearMetres", "suppliesPerPupil", "gainPerSeason", "gainMax");
            var presets = new List<Fixed>();
            List<JToken> list = NonEmptyArray(k, tp, "presets");
            for (int i = 0; i < list.Count; i++)
            {
                Fixed f = Number(list[i], Index(tp + ".presets", i));
                Range(f, Fixed.FromRatio(1, 2), Fixed.FromInt(2), Index(tp + ".presets", i));
                presets.Add(f);
            }
            if (presets[0] != Fixed.One) throw new ContentException(tp + ".presets", "the first preset is the reference fee (1)");
            var d = new TuitionDef
            {
                Batches = BoundedInt(k, tp, "batches", 1, 6), BatchSize = BoundedInt(k, tp, "batchSize", 1, 200), AgeMin = BoundedInt(k, tp, "ageMin", 3, 18), AgeMax = BoundedInt(k, tp, "ageMax", 3, 25),
                Fee = Money(Required(k, tp, "fee"), tp + ".fee"), Presets = presets.AsReadOnly(), StartStars = Bounded(k, tp, "startStars", "0", "5"),
                TakeUpLow = Bounded(k, tp, "takeUpLow", "0", "1"), TakeUpHigh = Bounded(k, tp, "takeUpHigh", "0", "1"), NearShare = Bounded(k, tp, "nearShare", "0", "0.5"), NearMetres = BoundedInt(k, tp, "nearMetres", 0, 3000),
                SuppliesPerPupil = Money(Required(k, tp, "suppliesPerPupil"), tp + ".suppliesPerPupil"), GainPerSeason = BoundedInt(k, tp, "gainPerSeason", 1, 10), GainMax = BoundedInt(k, tp, "gainMax", 1, 50),
            };
            if (d.AgeMax < d.AgeMin) throw new ContentException(tp + ".ageMax", "no younger than ageMin");
            if (d.TakeUpHigh < d.TakeUpLow) throw new ContentException(tp + ".takeUpHigh", "no lower than takeUpLow");
            if (d.GainMax < d.GainPerSeason) throw new ContentException(tp + ".gainMax", "at least one season's gain");
            return d;
        }

        /// <summary>The brick kiln's fields (US-243): its rate, fuel, yard, what the trader takes and its smoke.</summary>
        private static KilnDef Kiln(JObject t, string p)
        {
            string kp = p + ".kiln";
            JObject k = Object(t["kiln"], kp);
            OnlyFields(k, kp, "bricksPerHour", "fuelKg", "fuelPrice", "yardMax", "traderPerDay", "traderShare");
            return new KilnDef
            {
                BricksPerHour = BoundedInt(k, kp, "bricksPerHour", 1, 100000), FuelKg = Bounded(k, kp, "fuelKg", "0", "20"), FuelPrice = Bounded(k, kp, "fuelPrice", "0", "1000"),
                YardMax = BoundedInt(k, kp, "yardMax", 1, 10000000), TraderPerDay = BoundedInt(k, kp, "traderPerDay", 0, 10000000), TraderShare = Bounded(k, kp, "traderShare", "0", "1"),
            };
        }

        /// <summary>A shop's fields (spec 017 §3.1): its kind, a pitch's building, its rate a real hour, the goods it may put out, a cup of chai.</summary>
        private static void Shop(BusinessTypeDef x, JObject t, string p, MarketDefs market)
        {
            if (t["kind"] == null)
            {
                foreach (string f in new[] { "pitchBuilding", "capacityPerHour", "goods", "cup", "good" })
                    if (t[f] != null) throw new ContentException(Join(p, f), "only a shop (with a kind) has this");
                return;
            }
            string kind = String(t["kind"], p + ".kind");
            x.Kind = kind == "veg" ? ShopKind.Veg : kind == "chai" ? ShopKind.Chai : kind == "sweets" ? ShopKind.Sweets : kind == "meals" ? ShopKind.Meals
                : kind == "grocery" ? ShopKind.Grocery : kind == "tailor" ? ShopKind.Tailor : kind == "carpenter" ? ShopKind.Carpenter
                : throw new ContentException(p + ".kind", "expected veg, chai, sweets, meals, grocery, tailor or carpenter");
            if ((x.Kind == ShopKind.Meals) != (t["meals"] != null)) throw new ContentException(p + ".meals", "the restaurant, and only it, has a menu");
            if (x.Kind == ShopKind.Meals) x.Meals = Meals(t, p, market);
            if ((x.Kind == ShopKind.Sweets) != (t["recipes"] != null)) throw new ContentException(p + ".recipes", "the sweet shop, and only it, makes by recipes");
            x.CapacityPerHour = BoundedInt(t, p, "capacityPerHour", 1, 100000) * (x.Kind == ShopKind.Chai || x.Kind == ShopKind.Meals || x.Kind == ShopKind.Tailor || x.Kind == ShopKind.Carpenter ? 1L : 1000L); // cups, portions, pieces
            if (t["pitchBuilding"] != null)
            {
                JObject b = Object(t["pitchBuilding"], p + ".pitchBuilding");
                x.PitchBuildingValue = Money(Required(b, p + ".pitchBuilding", "value"), p + ".pitchBuilding.value");
                x.PitchBuildingLifeSeasons = BoundedInt(b, p + ".pitchBuilding", "lifeSeasons", 1, 400);
            }
            var goods = new List<int>();
            if (t["goods"] != null)
            {
                if (x.Kind == ShopKind.Sweets) throw new ContentException(p + ".goods", "the sweet shop sells what it makes");
                List<JToken> list = NonEmptyArray(t, p, "goods");
                for (int i = 0; i < list.Count; i++)
                {
                    string id = String(list[i], Index(p + ".goods", i));
                    int g = market.IndexOf(id);
                    if (g < 0 || market.Goods[g].Kind != GoodKind.Produce) throw new ContentException(Index(p + ".goods", i), "not a produce good '" + id + "'");
                    if (goods.Contains(g)) throw new ContentException(Index(p + ".goods", i), "listed twice");
                    goods.Add(g);
                }
            }
            x.Goods = goods.AsReadOnly();
            if ((x.Kind == ShopKind.Chai) != (t["cup"] != null)) throw new ContentException(p + ".cup", "the tea stall, and only it, sells cups");
            if (x.Kind == ShopKind.Chai)
            {
                if (t["takesMilk"] == null || !Bool(t["takesMilk"], p + ".takesMilk")) throw new ContentException(p + ".takesMilk", "the tea stall takes milk");
                string cp = p + ".cup";
                JObject c = Object(t["cup"], cp);
                OnlyFields(c, cp, "milkLitres", "supplies", "snackKg");
                x.CupMilkMl = (Bounded(c, cp, "milkLitres", "0.001", "1") * Fixed.FromInt(1000)).RoundToLong();
                x.CupSupplies = Bounded(c, cp, "supplies", "0", "100");
                x.SnackGrams = (Bounded(c, cp, "snackKg", "0", "1") * Fixed.FromInt(1000)).RoundToLong();
            }
            else if (t["takesMilk"] != null && Bool(t["takesMilk"], p + ".takesMilk")) throw new ContentException(p + ".takesMilk", "of the shops, only the tea stall takes milk");

            // Good quality's costs (§3.5, ADR 0092).
            string gp = p + ".good";
            JObject good = Object(Required(t, p, "good"), gp);
            OnlyFields(good, gp, "milkLitres", "recipeCost", "fresh");
            if ((x.Kind == ShopKind.Chai) != (good["milkLitres"] != null)) throw new ContentException(gp + ".milkLitres", "the tea stall, and only it, sets a good cup's milk");
            if (x.Kind == ShopKind.Chai)
            {
                x.GoodCupMilkMl = (Bounded(good, gp, "milkLitres", "0.001", "1") * Fixed.FromInt(1000)).RoundToLong();
                if (x.GoodCupMilkMl < x.CupMilkMl) throw new ContentException(gp + ".milkLitres", "a good cup has at least the standard cup's milk");
            }
            if ((x.Kind == ShopKind.Sweets || x.Kind == ShopKind.Meals) != (good["recipeCost"] != null)) throw new ContentException(gp + ".recipeCost", "the sweet shop and the restaurant, and only they, have a recipe cost");
            if (good["recipeCost"] != null) x.GoodRecipeExtra = Bounded(good, gp, "recipeCost", "0", "2");
            x.GoodFresh = good["fresh"] != null && Bool(good["fresh"], gp + ".fresh");
        }

        /// <summary>The restaurant's menu (US-246): its two sittings, the dishes with their inputs, and what a household's leisure sends it.</summary>
        private static MealsDef Meals(JObject t, string p, MarketDefs market)
        {
            string mp = p + ".meals";
            JObject m = Object(t["meals"], mp);
            OnlyFields(m, mp, "break", "dishes", "leisureShare", "minIncome");
            List<JToken> br = NonEmptyArray(m, mp, "break");
            if (br.Count != 2) throw new ContentException(mp + ".break", "expected the hour it shuts and the hour it opens again");
            var dishes = new List<DishDef>();
            List<JToken> list = NonEmptyArray(m, mp, "dishes");
            for (int i = 0; i < list.Count; i++)
            {
                string dp = Index(mp + ".dishes", i);
                JObject o = Object(list[i], dp);
                OnlyFields(o, dp, "id", "nameKey", "price", "share", "inputs", "fuel", "supplies");
                var inputs = new List<KeyValuePair<int, long>>();
                foreach (JProperty prop in Object(Required(o, dp, "inputs"), dp + ".inputs").Properties())
                {
                    int g = market.IndexOf(prop.Name);
                    if (g < 0) throw new ContentException(Join(dp + ".inputs", prop.Name), "unknown good");
                    Fixed kg = Number(prop.Value, Join(dp + ".inputs", prop.Name));
                    Range(kg, Fixed.FromRatio(1, 1000), Fixed.FromInt(10), Join(dp + ".inputs", prop.Name));
                    inputs.Add(new KeyValuePair<int, long>(g, (kg * Fixed.FromInt(1000)).RoundToLong()));
                }
                dishes.Add(new DishDef
                {
                    Id = UniqueId(o, dp, dishes.ConvertAll(y => y.Id)), NameKey = String(Required(o, dp, "nameKey"), dp + ".nameKey"), Price = Bounded(o, dp, "price", "1", "100000"),
                    Share = BoundedInt(o, dp, "share", 1, 100), Inputs = inputs.AsReadOnly(), Fuel = Bounded(o, dp, "fuel", "0", "1000"), Supplies = Bounded(o, dp, "supplies", "0", "1000"),
                });
            }
            int from = Int(br[0], mp + ".break[0]"), to = Int(br[1], mp + ".break[1]");
            if (from >= to) throw new ContentException(mp + ".break", "it shuts before it opens again");
            return new MealsDef
            {
                BreakFrom = from, BreakTo = to, Dishes = dishes.AsReadOnly(), LeisureShare = Bounded(m, mp, "leisureShare", "0.01", "1"), MinIncome = Money(Required(m, mp, "minIncome"), mp + ".minIncome"),
            };
        }

        /// <summary>Recipes (spec 016 §3.9c): each a batch of goods into one product; the shops' amounts a person for its products.</summary>
        private static void Recipes(BusinessTypeDef x, JObject t, string p, MarketDefs market)
        {
            var recipes = new List<RecipeDef>();
            var products = new List<int>();
            List<JToken> tokens = NonEmptyArray(t, p, "recipes");
            for (int i = 0; i < tokens.Count; i++)
            {
                string rp = Index(p + ".recipes", i);
                JObject r = Object(tokens[i], rp);
                OnlyFields(r, rp, "id", "inputs", "output", "outputKg", "fuel", "supplies");
                var inputs = new List<KeyValuePair<int, long>>();
                JObject ins = Object(Required(r, rp, "inputs"), rp + ".inputs");
                foreach (JProperty prop in ins.Properties())
                {
                    string ip = Join(rp + ".inputs", prop.Name);
                    int g = market.IndexOf(prop.Name);
                    if (g < 0) throw new ContentException(ip, "unknown good");
                    Fixed kg = Number(prop.Value, ip);
                    Range(kg, Fixed.FromRatio(1, 1000), Fixed.FromInt(10000), ip);
                    inputs.Add(new KeyValuePair<int, long>(g, kg.MulRatio(1000, 1).RoundToLong()));
                }
                if (inputs.Count == 0) throw new ContentException(rp + ".inputs", "needs at least one input");
                int output = Good(market, r, rp, "output");
                if (inputs.Exists(kv => kv.Key == output)) throw new ContentException(rp + ".output", "a recipe can't make its own input");
                recipes.Add(new RecipeDef
                {
                    Id = UniqueId(r, rp, recipes.ConvertAll(y => y.Id)), Inputs = inputs.AsReadOnly(), Output = output,
                    OutputGrams = (Bounded(r, rp, "outputKg", "0.001", "10000") * Fixed.FromInt(1000)).RoundToLong(),
                    Fuel = r["fuel"] == null ? Fixed.Zero : Bounded(r, rp, "fuel", "0", "100000"),
                    Supplies = r["supplies"] == null ? Fixed.Zero : Bounded(r, rp, "supplies", "0", "100000"),
                });
                if (!products.Contains(output)) products.Add(output);
            }
            x.Recipes = recipes.AsReadOnly();
            x.Products = products.AsReadOnly();
            var shops = new List<KeyValuePair<int, Fixed>>();
            if (t["shops"] != null)
            {
                string sp = p + ".shops";
                foreach (JProperty prop in Object(t["shops"], sp).Properties())
                {
                    int g = market.IndexOf(prop.Name);
                    if (g < 0 || !products.Contains(g)) throw new ContentException(Join(sp, prop.Name), "not one of its products");
                    Fixed kg = Number(prop.Value, Join(sp, prop.Name));
                    Range(kg, Fixed.Zero, Fixed.FromInt(10), Join(sp, prop.Name));
                    shops.Add(new KeyValuePair<int, Fixed>(g, kg));
                }
            }
            x.Shops = shops.AsReadOnly();
        }

        private static int Good(MarketDefs market, JObject o, string p, string field)
        {
            string id = String(Required(o, p, field), Join(p, field));
            int g = market.IndexOf(id);
            if (g < 0) throw new ContentException(Join(p, field), "unknown good '" + id + "'");
            return g;
        }
    }
}
