using System.Numerics;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.Core.Farm
{
    /// <summary>Spec 003's pure formulas: per-season realism (§3.1), the water factor (§3.5), seed (§3.9) and yield (§3.4).</summary>
    public static class FarmRules
    {
        /// <summary>Labour needed today by the growing crops, hours a day (spec 003 §3.6; the care ratio's Why?).</summary>
        public static Fixed LabourDemand(Simulation sim) { return FarmSystem.LabourDemand(sim); }

        private static readonly Fixed Hundred = Fixed.FromInt(100);

        /// <summary>cycleShare = growthSeconds ÷ SecondsPerSeason.</summary>
        public static Fixed CycleShare(ClockDef clock, CropDef crop) { return Fixed.FromRatio(crop.GrowthSeconds, clock.SecondsPerSeason); }

        /// <summary>A per-acre-per-season kg amount for one cycle, in grams: round(kg × cycleShare × 1000).</summary>
        public static long CycleGrams(ClockDef clock, CropDef crop, Fixed kgPerSeason)
        {
            return (kgPerSeason * CycleShare(clock, crop)).MulRatio(1000, 1).RoundToLong();
        }

        /// <summary>
        /// When a fodder crop sown at <paramref name="t"/> stops being cut (spec 012 §3.8b): the end of the last of the cut seasons
        /// that run on from the sowing season.
        /// </summary>
        public static long StandEnd(ClockDef clock, CropDef crop, long t)
        {
            long period = t / clock.SecondsPerSeason, end = period + 1;
            while (end - period < 4 && crop.CutSeasons[(int)(end % 4)]) end++;
            return end * clock.SecondsPerSeason;
        }

        /// <summary>Seed for one sowing, grams: a cycle's share, or a fodder field's whole acre (sown once).</summary>
        public static long SeedGrams(ClockDef clock, CropDef crop)
        {
            return crop.Fodder ? crop.SeedPerAcrePerSeason.MulRatio(1000, 1).RoundToLong() : CycleGrams(clock, crop, crop.SeedPerAcrePerSeason);
        }

        /// <summary>Fertiliser for one sowing, grams: a cycle's share, or for the time a fodder field sown at <paramref name="t"/> stands.</summary>
        public static long FertiliserGrams(ClockDef clock, CropDef crop, FertiliserDef fert, long t)
        {
            if (fert.Good < 0) return 0;
            if (!crop.Fodder) return CycleGrams(clock, crop, fert.KgPerAcrePerSeason);
            return fert.KgPerAcrePerSeason.MulRatio(StandEnd(clock, crop, t) - t, clock.SecondsPerSeason).MulRatio(1000, 1).RoundToLong();
        }

        /// <summary>The piecewise water factor of spec 003 §3.5.</summary>
        public static Fixed WaterFactor(FarmDef farm, CropDef crop, Fixed m) { return WaterFactor(farm, crop.MoistureMin, crop.MoistureMax, m); }

        /// <summary>The same curve on any band (an orchard's trees, spec 013 §3.3).</summary>
        public static Fixed WaterFactor(FarmDef farm, Fixed min, Fixed max, Fixed m)
        {
            if (m < min) return farm.WaterDryFloor + (Fixed.One - farm.WaterDryFloor) * m / min;
            if (m <= max) return Fixed.One;
            return Fixed.One - (Fixed.One - farm.WaterWetFloor) * (m - max) / (Hundred - max);
        }

        /// <summary>Certified 1; saved seed of age a: max(floor, 1 − loss × a).</summary>
        public static Fixed SeedFactor(CropDef crop, SeedSource source, Fixed age)
        {
            if (source == SeedSource.Certified) return Fixed.One;
            Fixed f = Fixed.One - crop.SavedSeedLossPerSeason * age;
            return f < crop.SavedSeedFloor ? crop.SavedSeedFloor : f;
        }

        /// <summary>
        /// Yield = Base × Soil × Water × Care × Seed × Weather × Tools × Fertiliser × CropHealth, left to right with
        /// each step rounded, capped at yieldCap × Base, then converted to grams (spec 003 §3.4).
        /// </summary>
        public static YieldBreakdown Yield(FarmDef farm, Fixed baseKg, Fixed soil, Fixed water, Fixed care, Fixed seed, Fixed weather,
            Fixed fertiliser, Fixed cropHealth)
        {
            return Yield(farm, baseKg, soil, water, care, seed, weather, fertiliser, cropHealth, farm.ToolsFactor);
        }

        /// <summary>The yield with the Tools factor the crop was sown under (a machine's, spec 013 §3.2).</summary>
        public static YieldBreakdown Yield(FarmDef farm, Fixed baseKg, Fixed soil, Fixed water, Fixed care, Fixed seed, Fixed weather,
            Fixed fertiliser, Fixed cropHealth, Fixed tools)
        {
            Fixed product = baseKg * soil * water * care * seed * weather * tools * fertiliser * cropHealth;
            Fixed cap = farm.YieldCap * baseKg;
            bool capped = product > cap;
            Fixed kg = capped ? cap : product;
            return new YieldBreakdown
            {
                Base = baseKg, Soil = soil, Water = water, Care = care, Seed = seed, Weather = weather, Tools = tools,
                Fertiliser = fertiliser, CropHealth = cropHealth, Uncapped = product, Capped = capped,
                Grams = kg.MulRatio(1000, 1).RoundToLong(),
            };
        }

        /// <summary>
        /// One sowing on the tile as the sow sheet shows it (spec 008 §3.7, ADR 0048 §1): the yield formula with what is known now
        /// (soil, water at today's moisture, fertiliser; care, seed, weather and health at 1), the harvest at the trader's floor
        /// today, and its seed and fertiliser at today's input prices.
        /// </summary>
        public static SowingEstimate Estimate(Simulation sim, Tile tile, CropDef crop, FertiliserDef fert)
        {
            FarmDef farm = sim.Config.Game.Farm.Farm;
            long harvest = Yield(farm, crop.SeasonYieldPerAcre * CycleShare(sim.Clock, crop) * OrchardRules.CropShare(sim, tile.Id), LandRules.SoilFactor(sim, tile), WaterFactor(farm, crop, tile.Moisture),
                Fixed.One, Fixed.One, Fixed.One, Land.IrrigationRules.FertiliserFactor(sim, tile.Id, fert), Fixed.One,
                Equipment.EquipmentRules.Tools(sim, Equipment.EquipmentRules.Cover(sim), tile.Id)).Grams; // the machine working this field now
            long seedGrams = SeedGrams(sim.Clock, crop);
            long fertGrams = FertiliserGrams(sim.Clock, crop, fert, sim.State.Clock.SimTime);
            return new SowingEstimate(harvest, crop.Fodder ? 0 : MarketRules.Value(sim, crop.OutputGood, harvest, MarketRules.Floor(sim, crop.OutputGood)),
                MarketRules.Value(sim, crop.SeedGood, seedGrams, MarketRules.InputPrice(sim, crop.SeedGood)),
                fert.Good < 0 ? 0 : MarketRules.Value(sim, fert.Good, fertGrams, MarketRules.InputPrice(sim, fert.Good)), fertGrams);
        }

        /// <summary>The new seed for one acre of a crop at the dealer's price now (a hail-struck field resown, spec 027 §3.2).</summary>
        public static long SeedValue(Simulation sim, CropDef crop) { return MarketRules.Value(sim, crop.SeedGood, SeedGrams(sim.Clock, crop), MarketRules.InputPrice(sim, crop.SeedGood)); }

        /// <summary>
        /// A crop cleared and sown again where it stands (spec 027 §3.2, hail's second choice): its sums start from now, its health is whole, and its jobs are set again.
        /// The seed's cost was charged by the event.
        /// </summary>
        internal static void Resow(Simulation sim, Crop c)
        {
            CropDef crop = sim.Config.Game.Farm.Crops[c.Def];
            FarmSystem.Accrue(sim);
            if (c.JobId != 0) sim.CompleteJob(sim.State.Jobs.Find(c.JobId));
            if (c.PestJobId != 0) sim.CompleteJob(sim.State.Jobs.Find(c.PestJobId));
            long t = sim.State.Clock.SimTime;
            c.SownAt = t;
            c.ReadyAt = t + crop.GrowthSeconds;
            c.WaterSum = c.CareSum = c.WeatherSum = Fixed.Zero;
            c.WetSeconds = 0;
            c.Wet = false;
            c.PestChecked = false;
            c.Outbreak = Outbreak.None;
            c.Spray = SprayState.None;
            c.RolledHealth = Fixed.One;
            c.EventHealth = Fixed.One;
            c.HitBy = 0;
            c.JobId = sim.ScheduleJob(FarmSystem.CropJob, c.Id, c.ReadyAt).Id;
            c.PestJobId = sim.ScheduleJob(FarmSystem.PestJob, c.Id, t + crop.GrowthSeconds / 2).Id;
            FarmSystem.Refresh(sim);
        }

        /// <summary>What sowing one cycle would buy now: certified seed not in the store, and fertiliser not in the store (spec 003 §3.2).</summary>
        public static long SowingCost(Simulation sim, CropDef crop, SeedSource seed, FertiliserDef fert)
        {
            long seedCost = seed == SeedSource.Certified ? Store.ShortfallCost(sim, crop.SeedGood, SeedGrams(sim.Clock, crop)) : 0;
            return seedCost + (fert.Good < 0 ? 0 : Store.ShortfallCost(sim, fert.Good, FertiliserGrams(sim.Clock, crop, fert, sim.State.Clock.SimTime)));
        }

        /// <summary>The crop's era has come (spec 050 §3.1): cotton from the Village, every other crop from the first day.</summary>
        public static bool Opened(Simulation sim, CropDef c)
        {
            if (c.Era == null) return true;
            var eras = sim.Config.Game.Onboarding?.Eras;
            if (sim.State.Era == null || eras == null) return false;
            for (int i = 0; i <= sim.State.Era.Current && i < eras.Count; i++) if (eras[i].Id == c.Era) return true;
            return false;
        }

        /// <summary>
        /// The hand's pick (ADR 0048 §1, ADR 0050): of the crops sowable this season whose seed and fertiliser he can pay for now,
        /// the one with the highest expected profit per season on the tile (an open order counted at its price, spec 011), profit ÷ cycleShare, compared by cross-multiplying
        /// growth times. Ties go to the earlier crop; −1 if none is in season and affordable.
        /// </summary>
        public static int BestCrop(Simulation sim, Tile tile, FertiliserDef fert)
        {
            FarmDefs farm = sim.Config.Game.Farm;
            int season = (int)Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock);
            int best = -1;
            long bestProfit = 0, bestGrowth = 1;
            for (int i = 0; i < farm.Crops.Count; i++)
            {
                CropDef c = farm.Crops[i];
                // Fodder is never his own pick: its worth is the bought fodder it saves, which the sow sheet shows (spec 012 §3.8b).
                if (c.Fodder || !c.SowSeasons[season] || !Opened(sim, c) || !sim.State.Ledger.CanAfford(SowingCost(sim, c, SeedSource.Certified, fert))) continue;
                if (OrchardRules.MaySow(sim, tile.Id, i) != Commands.RejectReason.None) continue; // between an orchard's young rows: a short crop only
                SowingEstimate e = Estimate(sim, tile, c, fert);
                // An open supermarket order he can fill counts at its price (spec 011 §3.3, AC-11).
                long profit = Supermarket.HarvestValue(sim, c.OutputGood, e.HarvestGrams, sim.State.Clock.SimTime + c.GrowthSeconds) - e.Spend;
                if (best >= 0 && (BigInteger)profit * bestGrowth <= (BigInteger)bestProfit * c.GrowthSeconds) continue;
                best = i;
                bestProfit = profit;
                bestGrowth = c.GrowthSeconds;
            }
            return best;
        }
    }

    /// <summary>One sowing's expected harvest (grams), its value at the trader's floor and its inputs at today's prices.</summary>
    public readonly struct SowingEstimate
    {
        public long HarvestGrams { get; }
        public long Get { get; }
        public long SeedValue { get; }
        public long FertiliserValue { get; }
        public long FertiliserGrams { get; }
        public long Spend { get { return SeedValue + FertiliserValue; } }
        public long Profit { get { return Get - Spend; } }

        public SowingEstimate(long harvestGrams, long get, long seedValue, long fertiliserValue, long fertiliserGrams)
        {
            HarvestGrams = harvestGrams;
            Get = get;
            SeedValue = seedValue;
            FertiliserValue = fertiliserValue;
            FertiliserGrams = fertiliserGrams;
        }
    }
}
