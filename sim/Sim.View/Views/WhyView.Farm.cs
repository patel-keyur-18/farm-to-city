using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.View.Views
{
    /// <summary>The land, crop, garden and tree sources (specs 002, 003).</summary>
    public static partial class WhyView
    {
        private static WhyVm Fertility(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Tile t = TileOf(ctx, id);
            LandDef land = sim.Config.Game.Land;
            WhyVm vm = New(ctx, "why.fertility.title", ctx.Fmt.Decimal1(t.Fertility) + " / 100");
            Row(vm, ctx, "why.fertility.effect", Effect(ctx, LandRules.FertilityFactor(land, t.Fertility)));
            foreach (FertilityReason r in new[] { FertilityReason.CropUse, FertilityReason.Fertiliser, FertilityReason.Compost, FertilityReason.Lentils, FertilityReason.Fallow })
            {
                Fixed change = t.FertilityChange(r);
                if (change == Fixed.Zero) continue;
                Row(vm, ctx, "why.fertility." + r.ToString().ToLowerInvariant(), Signed(ctx, change));
            }
            if (vm.Rows.Count == 1) Text(vm, ctx, "why.fertility.noChange");
            vm.Footnote = ctx.Strings.Get("why.fertility.lesson");
            return vm;
        }

        /// <summary>A fertility change to one decimal (ADR 0051): "+0.4", "−1.8".</summary>
        private static string Signed(ViewContext ctx, Fixed v)
        {
            string n = ctx.Fmt.Decimal1(v < Fixed.Zero ? -v : v);
            return n == ctx.Fmt.Decimal1(Fixed.Zero) ? ctx.Strings.Get("why.same") : ctx.Strings.Get("why.fertility.points", "n", (v > Fixed.Zero ? "+" : "−") + n);
        }

        private static WhyVm Moisture(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Tile t = TileOf(ctx, id);
            WhyVm vm = New(ctx, "why.moisture.title", Num(ctx, t.Moisture) + " / 100");
            string weather = ctx.Strings.Get(sim.CurrentWeather.NameKey).ToLowerInvariant();
            Fixed perHour = sim.Config.Game.Land.MoistureByWeather[sim.Weather.IndexOf(sim.CurrentWeather.Id)];
            Row(vm, ctx, perHour >= Fixed.Zero ? "why.moisture.wetter" : "why.moisture.drier", ctx.Fmt.Integer(System.Math.Abs(perHour.RoundToLong() == 0 ? 1 : perHour.RoundToLong())), "weather", weather);
            // Dry soil gives up its last water slowly (spec 002 §3.2, ADR 0085): shown while the weather dries and the soil is below the level.
            Fixed drySoil = LandSystem.DrySoilFactor(sim.Config.Game.Land, t.Moisture);
            if (perHour < Fixed.Zero && drySoil < Fixed.One)
                Row(vm, ctx, "why.moisture.drySoil", ctx.Fmt.Percent(Fixed.One - drySoil), "level", Num(ctx, sim.Config.Game.Land.DryingSlowsBelow));
            Text(vm, ctx, "why.moisture.drainage", "soil", ctx.Strings.Get(sim.Config.Game.Soils[t.Soil].NameKey).ToLowerInvariant());
            Fixed irrigated = IrrigationRules.Floors(sim)[t.Id];
            if (irrigated > Fixed.Zero) Row(vm, ctx, "why.moisture.irrigated", Num(ctx, irrigated) + " / 100");
            else if (LandSystem.IsWellTile(sim.Config.Game, t.Id)) Row(vm, ctx, "why.moisture.well", Num(ctx, sim.Config.Game.Land.WellMoistureFloor) + " / 100");
            Crop c = CropOn(ctx, id);
            if (c != null)
            {
                CropDef def = sim.Config.Game.Farm.Crops[c.Def];
                Row(vm, ctx, "why.moisture.band", Num(ctx, def.MoistureMin) + "–" + Num(ctx, def.MoistureMax), "crop", CropName(ctx, def));
                Fixed drying = LandSystem.DryingFactor(sim, t.Id);
                if (drying < Fixed.One)
                    Row(vm, ctx, "why.moisture.holds", ctx.Fmt.Percent(Fixed.One - drying), "fertiliser", ctx.Strings.Get("fertiliser." + sim.Config.Game.Farm.Fertilisers[c.Fertiliser].Id));
            }
            vm.Footnote = ctx.Strings.Get("why.moisture.lesson");
            return vm;
        }

        /// <summary>The acre's water (spec 013 §3.1, §7): each source, the moisture it holds, what it costs a season, and the ladder.</summary>
        private static WhyVm Irrigation(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            int tile = (int)id;
            IrrigationDef d = IrrigationRules.Def(sim);
            WhyVm vm = New(ctx, "why.irrigation.title", IrrigationViews.Water(ctx, tile));
            int source = IrrigationRules.SourceOf(sim, tile);
            bool any = false;
            if (source != 0)
            {
                PumpedDef p = source == 1 ? d.Pump : d.Borewell;
                string name = ctx.Strings.Get(source == 1 ? "water.pump" : "water.borewell");
                Row(vm, ctx, "why.irrigation.pumped", Num(ctx, p.MoistureFloor) + " / 100", "source", name);
                long acre = Sim.Core.Market.MarketRules.Indexed(sim, p.PowerPerAcreSeason);
                bool solar = IrrigationRules.Solar(sim, source);
                Row(vm, ctx, "why.irrigation.power", ctx.Fmt.Coins(solar ? acre - Sim.Core.Finance.Money.RoundToCoin(Sim.Core.Finance.Money.MulRate(acre, p.SolarCut)) : acre));
                if (solar) Row(vm, ctx, "why.irrigation.without", ctx.Fmt.Coins(acre));
                long saving = IrrigationRules.PanelSaving(sim, source);
                string src = ctx.Strings.Get(source == 1 ? "irrigation.nounPump" : "irrigation.nounBorewell");
                Row(vm, ctx, "why.irrigation.panelCost", ctx.Fmt.Coins(IrrigationRules.PanelCost(sim, source)), "source", src);
                if (saving > 0)
                {
                    int pays = IrrigationRules.PaybackSeasons(sim, source), life = IrrigationRules.LifeSeasons(sim, source);
                    Row(vm, ctx, "why.irrigation.panelSaves", ctx.Fmt.Coins(saving), "source", src, "acres", ctx.Fmt.Integer(IrrigationRules.Acres(sim, source).Count));
                    Row(vm, ctx, "why.irrigation.panelPays", ctx.Strings.Plural("why.seasons", pays));
                    Row(vm, ctx, "why.irrigation.panelLife", ctx.Strings.Plural("why.seasons", life), "source", src);
                    Row(vm, ctx, "why.irrigation.panelPlain", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, sim.Config.Game.Buildings[p.Building].Value)), "source", src);
                    Text(vm, ctx, pays > life ? "why.irrigation.panelNever" : "why.irrigation.panelEarns", "source", src);
                }
                else Text(vm, ctx, "why.irrigation.panelNone");
                if (!IrrigationRules.Running(sim, source)) Text(vm, ctx, "why.irrigation.unpaid");
                any = true;
            }
            if (IrrigationRules.HasDrip(sim, tile))
            {
                Text(vm, ctx, "why.irrigation.drip");
                Row(vm, ctx, "why.irrigation.dripCare", ctx.Strings.Get("unit.h", "n", ctx.Fmt.Decimal1(d.Drip.CareCutHoursPerDay)));
                Row(vm, ctx, "why.irrigation.fertigation", "+" + ctx.Fmt.Percent(d.Drip.FertigationBonus));
                Building lines = IrrigationRules.On(sim, d.Drip.Building, tile); // its running cost: any power, and upkeep on what it cost
                Row(vm, ctx, "why.irrigation.dripCost", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.Drip.PowerPerAcreSeason)
                    + Sim.Core.Finance.Money.RoundToCoin(Sim.Core.Finance.Money.MulRate(lines.Cost, d.Drip.UpkeepShare))), "upkeep", ctx.Fmt.Percent(d.Drip.UpkeepShare));
                Text(vm, ctx, "why.irrigation.dripPays");
                if (source == 0) Text(vm, ctx, "why.irrigation.dripDry");
            }
            if (IrrigationRules.Channelled(sim, tile))
            {
                Row(vm, ctx, "why.irrigation.canal", Num(ctx, d.Canal.MoistureFloor) + " / 100");
                Text(vm, ctx, "why.irrigation.canalDry", "seasons", IrrigationViews.DrySeasons(ctx));
                Row(vm, ctx, "why.irrigation.fee", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.Canal.FeePerAcreSeason)));
                if (!IrrigationRules.Reached(sim)[tile]) Text(vm, ctx, "why.irrigation.cutOff");
                any = true;
            }
            if (!any && LandSystem.IsWellTile(sim.Config.Game, tile))
            {
                Row(vm, ctx, "why.irrigation.buckets", Num(ctx, sim.Config.Game.Land.WellMoistureFloor) + " / 100");
                Text(vm, ctx, "why.irrigation.bucketHours");
            }
            else if (!any) Text(vm, ctx, "why.irrigation.rainFed");
            Text(vm, ctx, "why.irrigation.ladder", "pumpAcres", ctx.Fmt.Integer(d.Pump.Acres), "pump", Num(ctx, d.Pump.MoistureFloor),
                "canal", Num(ctx, d.Canal.MoistureFloor), "seasons", IrrigationViews.DrySeasons(ctx), "bore", ctx.Fmt.Integer(d.Borewell.Acres));
            vm.Footnote = ctx.Strings.Get("why.irrigation.lesson");
            return vm;
        }

        private static WhyVm Soil(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Tile t = TileOf(ctx, id);
            GameDefs defs = sim.Config.Game;
            WhyVm vm = New(ctx, "why.soil.title", ctx.Rating(LandRules.SoilFactor(sim, t)));
            Row(vm, ctx, "why.soil.type", Effect(ctx, defs.Soils[t.Soil].YieldFactor), "soil", ctx.Strings.Get(defs.Soils[t.Soil].NameKey));
            Row(vm, ctx, "why.soil.fertility", Effect(ctx, LandRules.FertilityFactor(defs.Land, t.Fertility)), "n", ctx.Fmt.Decimal1(t.Fertility));
            Row(vm, ctx, "why.soil.shade", Effect(ctx, LandRules.ShadeFactor(sim, t)));
            if (Sim.Core.Town.RiverRules.CanalFactor(sim, t.Id) < Sim.Core.Maths.Fixed.One) Row(vm, ctx, "why.soil.river", Effect(ctx, Sim.Core.Town.RiverRules.CanalFactor(sim, t.Id)));
            Row(vm, ctx, "why.soil.all", Effect(ctx, LandRules.SoilFactor(sim, t)));
            vm.Footnote = ctx.Strings.Get("why.soil.lesson");
            return vm;
        }

        private static WhyVm TimeLeft(ViewContext ctx, long id)
        {
            Crop c = CropOn(ctx, id);
            CropDef def = ctx.Sim.Config.Game.Farm.Crops[c.Def];
            WhyVm vm = New(ctx, "why.timeLeft.title", ctx.Fmt.Duration(System.Math.Max(0, c.ReadyAt - ctx.Now)), "crop", CropName(ctx, def));
            Row(vm, ctx, "why.timeLeft.grows", ctx.Fmt.Duration(def.GrowthMinutes * 60L), "crop", CropName(ctx, def));
            Row(vm, ctx, "why.timeLeft.sown", ForecastView.AtTime(ctx, c.SownAt));
            Row(vm, ctx, "why.timeLeft.ready", ForecastView.AtTime(ctx, c.ReadyAt));
            vm.Footnote = ctx.Strings.Get("why.timeLeft.lesson");
            return vm;
        }

        /// <summary>A sow row's "about N an hour" (spec 020 §3.6): this sowing's profit over the hours it grows.</summary>
        private static WhyVm SowPerHour(ViewContext ctx, long id)
        {
            SowSheet.PerHourParts(id, out int tileId, out int crop, out int fert);
            GameDefs defs = ctx.Sim.Config.Game;
            CropDef def = defs.Farm.Crops[crop];
            CropRowVm row = null;
            foreach (CropRowVm r in SowSheet.Build(ctx, tileId, defs.Farm.Fertilisers[fert].Id).Rows) if (r.CropId == def.Id) row = r; // the very row's numbers
            string profit = ctx.Strings.Get(row.Profit >= 0 ? "why.sow.perHour.profitAbout" : "why.sow.perHour.lossAbout", "amount", Money(ctx, System.Math.Abs(row.Profit)));
            string hours = ctx.Fmt.Duration(def.GrowthSeconds);
            WhyVm vm = New(ctx, "why.sow.perHour.title", ctx.Strings.Get(row.PerHour >= 0 ? "why.sow.perHour.value" : "why.sow.perHour.valueLoss", "amount", ctx.Fmt.Amount(System.Math.Abs(row.PerHour))),
                "crop", CropName(ctx, def));
            Text(vm, ctx, "why.sow.perHour.text", "profit", profit, "hours", hours);
            Row(vm, ctx, row.Profit >= 0 ? "why.sow.perHour.profit" : "why.sow.perHour.loss", Money(ctx, System.Math.Abs(row.Profit)));
            Row(vm, ctx, "why.sow.perHour.hours", hours);
            Text(vm, ctx, "why.sow.perHour.rounded");
            vm.Footnote = ctx.Strings.Get("why.sow.perHour.lesson");
            return vm;
        }

        // ---- A crop's page on the crop calendar (spec 020 §3.6b): what the content says about the crop, in words --------------

        private static CropDef CropDefOf(ViewContext ctx, long id) { return ctx.Sim.Config.Game.Farm.Crops[(int)id]; }

        private static WhyVm CropGrows(ViewContext ctx, long id)
        {
            CropDef def = CropDefOf(ctx, id);
            WhyVm vm = New(ctx, "why.crop.grows.title", ctx.Fmt.Duration(def.GrowthSeconds), "crop", CropName(ctx, def));
            Row(vm, ctx, "why.timeLeft.grows", ctx.Fmt.Duration(def.GrowthSeconds), "crop", CropName(ctx, def));
            Text(vm, ctx, "why.crop.grows.same");
            vm.Footnote = ctx.Strings.Get("why.timeLeft.lesson");
            return vm;
        }

        private static WhyVm CropWater(ViewContext ctx, long id)
        {
            CropDef def = CropDefOf(ctx, id);
            string band = CropCalendar.Num(ctx, def.MoistureMin) + "–" + CropCalendar.Num(ctx, def.MoistureMax);
            WhyVm vm = New(ctx, "why.crop.water.title", band, "crop", CropName(ctx, def));
            Row(vm, ctx, "why.moisture.band", band, "crop", CropName(ctx, def));
            Text(vm, ctx, "why.crop.water.outside");
            vm.Footnote = ctx.Strings.Get("why.water.lesson");
            return vm;
        }

        private static WhyVm CropLabour(ViewContext ctx, long id)
        {
            CropDef def = CropDefOf(ctx, id);
            string hours = CropCalendar.Hours(def.LabourPerAcrePerDay) + " h";
            WhyVm vm = New(ctx, "why.crop.labour.title", hours, "crop", CropName(ctx, def));
            Row(vm, ctx, "why.crop.labour.acre", hours);
            Text(vm, ctx, "why.crop.labour.shared");
            vm.Footnote = ctx.Strings.Get("why.care.lesson");
            return vm;
        }

        private static WhyVm CropSoil(ViewContext ctx, long id)
        {
            CropDef def = CropDefOf(ctx, id);
            WhyVm vm = New(ctx, "why.crop.soil.title", CropCalendar.SoilText(ctx, def), "crop", CropName(ctx, def));
            Text(vm, ctx, def.FertilityPerSeason < Fixed.Zero ? "why.crop.soil.legume" : "why.crop.soil.share");
            vm.Footnote = ctx.Strings.Get("why.fertility.lesson");
            return vm;
        }

        private static WhyVm CropSpoils(ViewContext ctx, long id)
        {
            CropDef def = CropDefOf(ctx, id);
            Fixed rate = ctx.Sim.Config.Game.Market.Goods[def.OutputGood].SpoilagePerDay;
            WhyVm vm = New(ctx, "why.crop.spoils.title", Pct(ctx, rate), "crop", CropName(ctx, def));
            Row(vm, ctx, "why.spoils.rate", Pct(ctx, rate));
            Text(vm, ctx, "why.crop.spoils.field", "time", ctx.Fmt.Duration(ctx.Sim.Config.Game.Farm.Farm.ReadyGraceSeconds));
            vm.Footnote = ctx.Strings.Get("why.spoilage.lesson");
            return vm;
        }

        private static WhyVm CropSeed(ViewContext ctx, long id)
        {
            CropDef def = CropDefOf(ctx, id);
            WhyVm vm = New(ctx, "why.crop.seed.title", Pct(ctx, def.SavedSeedLossPerSeason), "crop", CropName(ctx, def));
            Row(vm, ctx, "why.crop.seed.loss", Pct(ctx, def.SavedSeedLossPerSeason));
            Row(vm, ctx, "why.crop.seed.floor", Pct(ctx, def.SavedSeedFloor));
            vm.Footnote = ctx.Strings.Get("why.crop.seed.lesson");
            return vm;
        }

        private static WhyVm Care(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Fixed supply = Sim.Core.People.PeopleRules.CareSupply(sim), demand = FarmRules.LabourDemand(sim);
            WhyVm vm = New(ctx, "why.care.title", ctx.Rating(sim.State.Farm.CareRatio));
            Row(vm, ctx, "why.care.need", Hours(ctx, demand));
            // The animals' share of it (spec 012 §7): why Care fell after buying one.
            Sim.Core.Livestock.LivestockState herd = sim.State.Livestock;
            if (herd != null && herd.Animals.Count > 0)
                Row(vm, ctx, "why.care.animals", Hours(ctx, Sim.Core.Livestock.LivestockRules.LabourDemand(sim)), "n", ctx.Fmt.Integer(herd.Animals.Count));
            Row(vm, ctx, "why.care.founder", Hours(ctx, FounderRules.FieldHours(sim)));
            // Your family on the fields, one row each (spec 035 §3.3, §3.6, §7).
            if (Sim.Core.People.FamilyRules.On(sim))
                foreach (Sim.Core.People.Citizen c in Sim.Core.People.FamilyRules.Members(sim))
                {
                    Fixed h = Sim.Core.People.FamilyRules.MemberHours(sim, c);
                    if (h > Fixed.Zero) Row(vm, ctx, "why.care.hand", Hours(ctx, h * FounderRules.Nutrition(sim)), "name", TownWords.First(ctx, c));
                }
            if (sim.State.People != null)
            {
                // One row for each hand, so a new hire's effect is plain; then the day labourers together (owner finding, 2026-11-14).
                foreach (Sim.Core.People.Hand h in sim.State.People.Hands)
                {
                    if (h.Contract != Sim.Core.People.ContractState.Active) continue;
                    string away = h.CourseUntil != 0 ? ctx.Strings.Get("staff.awayOnCourse") : h.Hr.SickUntil != 0 ? ctx.Strings.Get("staff.offSick") : null;
                    Row(vm, ctx, "why.care.hand", Hours(ctx, Sim.Core.People.PeopleRules.FieldHoursOf(sim, h)) + (away == null ? "" : " · " + away), "name", PeopleWords.Name(ctx, h.Name));
                }
                Fixed labourers = Sim.Core.People.PeopleRules.DayLabourHours(sim);
                if (labourers > Fixed.Zero) Row(vm, ctx, "why.care.hired", Hours(ctx, labourers));
            }
            MachineTime(vm, ctx); // where a driver's missing hours went (spec 044 §3.4)
            Row(vm, ctx, "why.care.effect", Effect(ctx, sim.State.Farm.CareRatio));
            if (supply > demand) Text(vm, ctx, "why.care.cap");
            Text(vm, ctx, "why.care.pool");
            vm.Footnote = ctx.Strings.Get("why.care.lesson");
            return vm;
        }

        /// <summary>A line for each machine you or a hand work: the hours it takes from that day.</summary>
        private static void MachineTime(WhyVm vm, ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (!Sim.Core.Equipment.EquipmentRules.On(sim)) return;
            int[] cover = Sim.Core.Equipment.EquipmentRules.Cover(sim);
            foreach (Sim.Core.Equipment.Machine m in sim.State.Equipment.Machines)
            {
                bool you = m.Operator == Sim.Core.Equipment.OperatorKind.Founder;
                if (!you && m.Operator != Sim.Core.Equipment.OperatorKind.Hand) continue;
                Fixed h = Sim.Core.Equipment.OperatorRules.Hours(sim, m, cover);
                if (h <= Fixed.Zero) continue;
                string machine = OperatorSheet.MachineName(ctx, Sim.Core.Equipment.EquipmentRules.Defs(sim).Machines[m.Kind]);
                if (you) Text(vm, ctx, "why.care.youMachine", "machine", machine, "hours", Hours(ctx, h));
                else Text(vm, ctx, "why.care.handMachine", "name", PeopleWords.Name(ctx, sim.State.People.Hand(m.OperatorId).Name), "machine", machine, "hours", Hours(ctx, h));
            }
        }

        /// <summary>What the well waters, and the bucket hours it takes from you today (spec 003 §3.8).</summary>
        private static WhyVm YardWell(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Fixed hours = Fixed.Zero;
            foreach (Crop c in sim.State.Farm.Crops)
                if (c.State == CropState.Growing)
                    hours += sim.State.Land.Tiles[c.TileId].WellLift.MulRatio(24, 1) * sim.Config.Game.Farm.Farm.BucketHoursPerMoisturePoint;
            WhyVm vm = New(ctx, "why.yardWell.title", FieldSheets.Watered(ctx));
            Row(vm, ctx, "why.yardWell.hours", Hours(ctx, hours));
            vm.Footnote = ctx.Strings.Get("why.yardWell.lesson");
            return vm;
        }

        internal static string Hours(ViewContext ctx, Fixed h) { return ctx.Strings.Get("why.hoursADay", "n", ctx.Fmt.Decimal1(h)); }

        private static WhyVm Water(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Crop c = CropOn(ctx, id);
            CropDef def = sim.Config.Game.Farm.Crops[c.Def];
            Tile t = TileOf(ctx, id);
            WhyVm vm = New(ctx, "why.water.title", ctx.Rating(c.WaterRate));
            Row(vm, ctx, "why.moisture.band", Num(ctx, def.MoistureMin) + "–" + Num(ctx, def.MoistureMax), "crop", CropName(ctx, def));
            Row(vm, ctx, "why.water.now", Num(ctx, t.Moisture) + " / 100");
            Row(vm, ctx, "why.water.effect", Effect(ctx, c.WaterRate));
            vm.Footnote = ctx.Strings.Get("why.water.lesson");
            return vm;
        }

        private static WhyVm Weather(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Crop c = CropOn(ctx, id);
            WhyVm vm = New(ctx, "why.weather.title", ctx.Rating(c.WeatherRate));
            FarmDef farm = sim.Config.Game.Farm.Farm;
            for (int w = 0; w < sim.Weather.Types.Count; w++)
            {
                Fixed f = farm.WeatherYieldFactor[w];
                if (f >= Fixed.One) continue;
                Row(vm, ctx, "why.weather.hurts", Effect(ctx, f), "weather", ctx.Strings.Get(sim.Weather.Types[w].NameKey));
            }
            Row(vm, ctx, "why.weather.sofar", Effect(ctx, c.WeatherRate));
            vm.Footnote = ctx.Strings.Get("why.weather.lesson");
            return vm;
        }

        private static WhyVm Yield(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Crop c = CropOn(ctx, id);
            CropDef def = sim.Config.Game.Farm.Crops[c.Def];
            YieldBreakdown b = c.Breakdown;
            WhyVm vm = New(ctx, "why.yield.title", ctx.Fmt.Kg(c.HarvestGrams), "crop", CropName(ctx, def));
            Row(vm, ctx, "why.yield.base", Kg(ctx, b.Base), "crop", CropName(ctx, def), "season", ctx.Fmt.Integer(def.SeasonYieldPerAcre.RoundToLong()));
            Row(vm, ctx, "why.yield.soil", Effect(ctx, b.Soil));
            Row(vm, ctx, "why.yield.water", Effect(ctx, b.Water));
            Row(vm, ctx, "why.yield.care", Effect(ctx, b.Care));
            Row(vm, ctx, c.Seed == SeedSource.Certified ? "why.yield.seedCertified" : "why.yield.seedSaved", Effect(ctx, b.Seed));
            Row(vm, ctx, "why.yield.weather", Effect(ctx, b.Weather));
            Row(vm, ctx, "why.yield.tools", Effect(ctx, b.Tools));
            Row(vm, ctx, "why.yield.fertiliser", Effect(ctx, b.Fertiliser), "fert", ctx.Strings.Get("fertiliser." + sim.Config.Game.Farm.Fertilisers[c.Fertiliser].Id));
            Row(vm, ctx, "why.yield.health", Effect(ctx, b.CropHealth));
            if (b.Capped) Row(vm, ctx, "why.yield.cap", Kg(ctx, b.Base * sim.Config.Game.Farm.Farm.YieldCap));
            if (c.TakenGrams > 0) Row(vm, ctx, "why.yield.taken", "−" + ctx.Fmt.Kg(c.TakenGrams));
            if (c.SpoiledGrams > 0) Row(vm, ctx, "why.yield.spoiled", "−" + ctx.Fmt.Kg(c.SpoiledGrams));
            vm.Footnote = ctx.Strings.Get("why.yield.lesson");
            return vm;
        }

        private static WhyVm Spoils(ViewContext ctx, long id)
        {
            Crop c = CropOn(ctx, id);
            long grace = ctx.Sim.Config.Game.Farm.Farm.ReadyGraceSeconds;
            long left = c.ReadyAt + grace - ctx.Now;
            WhyVm vm = New(ctx, "why.spoils.title", left > 0 ? ctx.Fmt.Duration(left) : ctx.Strings.Get("field.spoiling"));
            Row(vm, ctx, "why.spoils.grace", ctx.Fmt.Duration(grace));
            Row(vm, ctx, "why.spoils.rate", Pct(ctx, ctx.Sim.Config.Game.Market.Goods[ctx.Sim.Config.Game.Farm.Crops[c.Def].OutputGood].SpoilagePerDay));
            vm.Footnote = ctx.Strings.Get("why.spoils.lesson");
            return vm;
        }

        private static WhyVm Pests(ViewContext ctx, long id)
        {
            Crop c = CropOn(ctx, id);
            WhyVm vm = New(ctx, "why.pests.title", ctx.Strings.Get(c.Spray == SprayState.None ? "field.pestsFound" : "field.pestsSprayed"));
            Row(vm, ctx, "why.pests.repeats", ctx.Fmt.Integer(c.Repeats));
            Text(vm, ctx, "why.pests.wet");
            Text(vm, ctx, c.Spray == SprayState.None ? "why.pests.spray" : "why.pests.sprayed");
            vm.Footnote = ctx.Strings.Get("why.pests.lesson");
            return vm;
        }

        private static WhyVm LandPrice(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            Tile t = TileOf(ctx, id);
            Parcel parcel = sim.State.Land.Parcels[t.ParcelId];
            ParcelDef pd = defs.Map.Parcels[parcel.Id];
            WhyVm vm = New(ctx, "why.landPrice.title", Money(ctx, LandRules.ParcelPrice(sim, parcel)));
            Row(vm, ctx, "why.landPrice.acre", Money(ctx, MarketRules.Indexed(sim, defs.Land.AcreBasePrice)));
            Row(vm, ctx, "why.landPrice.acres", ctx.Fmt.Integer(pd.Tiles.Count));
            Row(vm, ctx, "why.landPrice.soil", Effect(ctx, defs.Soils[t.Soil].PriceFactor), "soil", ctx.Strings.Get(defs.Soils[t.Soil].NameKey));
            Row(vm, ctx, "why.landPrice.drainage", Effect(ctx, defs.Drainages[t.Drainage].PriceFactor));
            Row(vm, ctx, "why.landPrice.fertility", Effect(ctx, LandRules.FertilityPriceFactor(defs.Land, t.Fertility)), "n", ctx.Fmt.Decimal1(t.Fertility));
            Row(vm, ctx, pd.Opens == "hills" ? "why.landPrice.hills" : "why.landPrice.location", Effect(ctx, pd.LocationFactor));
            if (Sim.Core.Town.LandValueRules.On(sim)) Row(vm, ctx, "why.landPrice.value", Effect(ctx, LandValueViews.Average(sim, parcel.Id))); // spec 024 §3.5
            vm.Footnote = ctx.Strings.Get("why.landPrice.lesson");
            return vm;
        }

        /// <summary>Your land (ADR 0101 §13): each parcel you own at its market price; what they come to.</summary>
        private static WhyVm LandTotal(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            long total = 0;
            var rows = new List<KeyValuePair<string, long>>();
            foreach (Parcel p in sim.State.Land.Parcels)
            {
                if (!p.Owned) continue;
                ParcelDef pd = defs.Map.Parcels[p.Id];
                long price = LandRules.ParcelPrice(sim, p);
                total += price;
                rows.Add(new KeyValuePair<string, long>(ctx.Strings.Get("lands.parcel", "soil", ctx.Strings.Get(defs.Soils[sim.State.Land.Tiles[pd.Tiles[0]].Soil].NameKey), "acres", ctx.Strings.Plural("land.acres", pd.Tiles.Count)), price));
            }
            WhyVm vm = New(ctx, "why.landTotal.title", Money(ctx, total));
            foreach (KeyValuePair<string, long> r in rows) vm.Rows.Add(new WhyRowVm(r.Key, Money(ctx, r.Value)));
            Text(vm, ctx, "why.landTotal.text");
            vm.Footnote = ctx.Strings.Get("why.landPrice.lesson");
            return vm;
        }

        /// <summary>The secured loans the land answers for, each with what's owed now.</summary>
        private static WhyVm LandLoans(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.landLoans.title", Money(ctx, LandsSheet.LoansOnLand(sim)));
            if (sim.State.Credit != null)
                foreach (Loan l in sim.State.Credit.Loans)
                    if (l.IsOpen && l.BusinessId == 0 && sim.Config.Game.Credit.Lenders[l.Lender].Secured)
                        vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(sim.Config.Game.Credit.Lenders[l.Lender].NameKey), Money(ctx, CreditRules.OwedNow(sim, l))));
            Text(vm, ctx, "why.landLoans.text");
            return vm;
        }

        private static WhyVm Resale(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Parcel parcel = sim.State.Land.Parcels[TileOf(ctx, id).ParcelId];
            long price = LandRules.ParcelPrice(sim, parcel);
            WhyVm vm = New(ctx, "why.resale.title", Money(ctx, Sim.Core.Finance.Money.RoundToCoin(Sim.Core.Finance.Money.MulRate(price, sim.Config.Game.Land.QuickSaleFactor))));
            Row(vm, ctx, "why.resale.price", Money(ctx, price));
            Row(vm, ctx, "why.resale.quick", Effect(ctx, sim.Config.Game.Land.QuickSaleFactor));
            vm.Footnote = ctx.Strings.Get("why.resale.lesson");
            return vm;
        }

        // ---- The garden and trees ---------------------------------------------------------------------------------------------

        private static WhyVm BedTime(ViewContext ctx, long id)
        {
            GardenBed bed = ctx.Sim.State.Farm.Beds.Find(b => b.Id == id);
            GardenCropDef def = ctx.Sim.Config.Game.Farm.GardenCrops[bed.Crop];
            WhyVm vm = New(ctx, "why.timeLeft.title", ctx.Fmt.Duration(System.Math.Max(0, bed.ReadyAt - ctx.Now)), "crop", ctx.Strings.Get(def.NameKey));
            Row(vm, ctx, "why.timeLeft.grows", ctx.Fmt.Duration(def.GrowthMinutes * 60L), "crop", ctx.Strings.Get(def.NameKey));
            Row(vm, ctx, "why.timeLeft.ready", ForecastView.AtTime(ctx, bed.ReadyAt));
            vm.Footnote = ctx.Strings.Get("why.garden.lesson");
            return vm;
        }

        private static WhyVm GardenSeason(ViewContext ctx, long id)
        {
            GardenBed bed = ctx.Sim.State.Farm.Beds.Find(b => b.Id == id);
            long season = ctx.Sim.Config.Game.Farm.Farm.GardenSeasonOutputGrams;
            WhyVm vm = New(ctx, "why.gardenSeason.title", ctx.Fmt.Kg(season - bed.RemainingGrams));
            Row(vm, ctx, "why.gardenSeason.total", ctx.Fmt.Kg(season));
            Text(vm, ctx, "why.gardenSeason.rest");
            vm.Footnote = ctx.Strings.Get("why.garden.lesson");
            return vm;
        }

        /// <summary>A garden crop's row on the bed sheet; id = the garden crop's index.</summary>
        private static WhyVm GardenCrop(ViewContext ctx, long id)
        {
            GardenCropDef def = ctx.Sim.Config.Game.Farm.GardenCrops[(int)id];
            WhyVm vm = New(ctx, "why.gardenCrop.title", ctx.Fmt.Duration(def.GrowthMinutes * 60L), "crop", ctx.Strings.Get(def.NameKey));
            Row(vm, ctx, "why.gardenCrop.gives", ctx.Fmt.Kg(def.HarvestGrams));
            Row(vm, ctx, "why.gardenCrop.seed", ctx.Fmt.Kg(def.SeedGramsPerSowing));
            vm.Footnote = ctx.Strings.Get("why.garden.lesson");
            return vm;
        }

        private static WhyVm TreeMatures(ViewContext ctx, long id)
        {
            Tree tree = ctx.Sim.State.Farm.Trees.Find(t => t.SlotId == id);
            TreeDef def = ctx.Sim.Config.Game.Farm.Trees[tree.Def];
            WhyVm vm = New(ctx, "why.treeMatures.title", ctx.Fmt.Duration(System.Math.Max(0, tree.PlantedAt + def.GrowthSeconds - ctx.Now)), "tree", ctx.Strings.Get(def.NameKey));
            Row(vm, ctx, "why.treeMatures.grows", ctx.Fmt.Duration(def.GrowthSeconds), "tree", ctx.Strings.Get(def.NameKey));
            Text(vm, ctx, "why.treeMatures.fruits");
            return vm;
        }

        private static WhyVm Payback(ViewContext ctx, long id)
        {
            Tree tree = ctx.Sim.State.Farm.Trees.Find(t => t.SlotId == id);
            TreePayback p = TreeRules.Payback(ctx.Sim, tree);
            WhyVm vm = New(ctx, "why.payback.title", ctx.Strings.Get(p.PaidBack ? "why.payback.done" : "why.payback.notYet"));
            Row(vm, ctx, "why.payback.cost", Money(ctx, p.Cost));
            Row(vm, ctx, "why.payback.returns", Money(ctx, p.Returns));
            Row(vm, ctx, "why.payback.left", Money(ctx, System.Math.Max(0, p.Cost - p.Returns)));
            if (p.Season.HasValue) Row(vm, ctx, "why.payback.season", ctx.Fmt.Integer(p.Season.Value));
            vm.Footnote = ctx.Strings.Get("why.payback.lesson");
            return vm;
        }

        /// <summary>A sapling's planting row; id = the tree def's index.</summary>
        private static WhyVm Sapling(ViewContext ctx, long id)
        {
            TreeDef def = ctx.Sim.Config.Game.Farm.Trees[(int)id];
            int g = def.SaplingGood;
            WhyVm vm = New(ctx, "why.sapling.title", Money(ctx, MarketRules.Value(ctx.Sim, g, 1, MarketRules.InputPrice(ctx.Sim, g))), "tree", ctx.Strings.Get(def.NameKey));
            Row(vm, ctx, "why.treeMatures.grows", ctx.Fmt.Duration(def.GrowthSeconds), "tree", ctx.Strings.Get(def.NameKey));
            Text(vm, ctx, "why.sapling.planting");
            vm.Footnote = ctx.Strings.Get("why.payback.lesson");
            return vm;
        }
    }
}
