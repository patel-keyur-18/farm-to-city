using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Scheduling;
using Sim.Core.Time;

namespace Sim.Core.Livestock
{
    /// <summary>
    /// Cattle (spec 012). The morning pass at <c>feedHour</c> (§3.15), system Agriculture after the crops' accrual and before the
    /// Market's truck and orders: milking and the co-op, then the lactation days.
    /// </summary>
    internal sealed class LivestockSystem : ISimSystem
    {
        public const string ShedJob = "shed.build";

        public SystemOrder Order { get { return SystemOrder.Agriculture; } }

        public void OnPass(Simulation sim, ItemClass pass)
        {
            if (pass == ItemClass.Hourly && Market.MarketRules.HourOfDay(sim) == LivestockRules.Defs(sim).Livestock.FeedHour) Morning(sim);
        }

        private static void Morning(Simulation sim)
        {
            Dung(sim);
            Collect(sim, sim.State.Livestock.Animals, true);
            AdvanceDays(sim);
            Vaccinate(sim);
            Disease(sim);
            Feed(sim, FodderRules.Cut(sim));
            LowCheck(sim);
        }

        /// <summary>
        /// The co-op's vet vaccinates every animal on the first morning of each season, if cash allows (5030); otherwise she goes
        /// unvaccinated this season and nothing is owed (§3.10). A bought animal is already vaccinated for her season.
        /// </summary>
        private static void Vaccinate(Simulation sim)
        {
            long t = sim.State.Clock.SimTime;
            if (t % sim.Clock.SecondsPerSeason >= ClockDef.SecondsPerDay) return; // only the season's first morning
            long cost = Market.MarketRules.Indexed(sim, LivestockRules.Defs(sim).Livestock.VaccineCost);
            foreach (Animal a in sim.State.Livestock.Animals)
            {
                if (a.VaccinatedPeriod == sim.Period) continue;
                if (!sim.State.Ledger.CanAfford(cost)) { sim.Emit(new VaccinationMissed(t, a.Id)); continue; }
                if (cost > 0) sim.State.Ledger.Post(t, sim.Period, "ledger.vaccine", "animal:" + a.Id, new Posting(Account.VetAndBreeding, cost), new Posting(Account.Cash, -cost));
                a.VaccinatedPeriod = sim.Period;
            }
        }

        /// <summary>
        /// A day of illness passes, then a seeded draw per animal (stream Livestock, key = animal, counter = day): below
        /// diseaseChance × (vaccinated ? 1 : unvaccinatedFactor) × (1 + sickHealthFactor × (1 − health)) she falls ill. The vet comes at
        /// once (5030) and her next day's milk is lost; with no cash for him she is ill 2 days and loses twice the health (§3.10).
        /// </summary>
        private static void Disease(Simulation sim)
        {
            LivestockDef ld = LivestockRules.Defs(sim).Livestock;
            long t = sim.State.Clock.SimTime;
            ulong day = (ulong)(t / ClockDef.SecondsPerDay);
            long vet = Market.MarketRules.Indexed(sim, ld.VetVisitCost);
            foreach (Animal a in sim.State.Livestock.Animals)
            {
                if (a.SickDays > 0) a.SickDays--;
                if (a.SickDays > 0) continue;
                Fixed chance = LivestockRules.DiseaseChance(sim, a);
                Fixed u = Fixed.FromRaw((long)(Rng.Next(sim.State.Seed, RngStream.Livestock, (ulong)a.Id, day) >> 32));
                if (u >= chance) continue;
                bool vetCame = sim.State.Ledger.CanAfford(vet);
                if (vetCame && vet > 0)
                    sim.State.Ledger.Post(t, sim.Period, "ledger.vet", "animal:" + a.Id, new Posting(Account.VetAndBreeding, vet), new Posting(Account.Cash, -vet));
                a.SickDays = vetCame ? 1 : 2;
                a.Health = a.Health - (vetCame ? ld.SickHealthLoss : ld.SickHealthLoss + ld.SickHealthLoss);
                if (a.Health < ld.MinHealth) a.Health = ld.MinHealth;
                sim.Emit(new AnimalSick(t, a.Id, vetCame ? vet : 0, vetCame));
            }
        }

        private static long Grams(Fixed kg) { return (kg * Fixed.FromInt(1000)).RoundToLong(); }

        /// <summary>Each animal's dung since her last milking goes to the compost pit at no cost; what doesn't fit is spread and lost (§3.8).</summary>
        private static void Dung(Simulation sim)
        {
            LivestockDefs defs = LivestockRules.Defs(sim);
            long t = sim.State.Clock.SimTime, grams = 0;
            foreach (Animal a in sim.State.Livestock.Animals)
            {
                Fixed dung = LivestockRules.PerGameDay(sim, defs.Animals[a.Kind].DungCompostKgPerDay);
                if (a.Stage == AnimalStage.Heifer) dung = dung * defs.Livestock.HeiferDungShare;
                grams += (dung * Fixed.FromInt(1000)).MulRatio(t - a.Since, ClockDef.SecondsPerDay).RoundToLong();
            }
            long q = System.Math.Min(grams, Market.Store.Fits(sim, defs.Compost));
            if (q > 0) sim.State.Market.Stock[defs.Compost] += q;
        }

        /// <summary>One animal's ration for the coming game day in grams: green, straw, feed (feed × dryFeedFactor while dry; §3.7).</summary>
        public static (long Green, long Straw, long Feed) NeedOf(Simulation sim, Animal a, bool withCutter = true)
        {
            AnimalDef d = LivestockRules.Defs(sim).Animals[a.Kind];
            LivestockDef ld = LivestockRules.Defs(sim).Livestock;
            Fixed feed = a.Stage == AnimalStage.Dry ? d.Feed * d.DryFeedFactor : d.Feed;
            Fixed share = a.Stage == AnimalStage.Heifer ? ld.HeiferRationShare : Fixed.One; // a growing heifer eats a share of a grown animal's ration (ADR 0135)
            Fixed roughage = withCutter && sim.State.Livestock.ChaffCutter ? Fixed.One - ld.ChaffCutterSaving : Fixed.One; // chopped, the stalks are eaten, not trampled (ADR 0136)
            return (Grams(LivestockRules.PerGameDay(sim, d.Green) * share * roughage), Grams(LivestockRules.PerGameDay(sim, d.Straw) * share * roughage), Grams(LivestockRules.PerGameDay(sim, feed) * share));
        }

        /// <summary>
        /// The morning's feeding (§3.7): green from the commons' share, then the fodder fields' cut, then bought from neighbours (if on
        /// and cash allows); what the cut leaves over is sold standing. Straw from the stack and feed from the feed room at average
        /// cost (5020). Every animal gets the same share of each feed; the fed score, hunger and health follow.
        /// </summary>
        internal static void Feed(Simulation sim, long ownCut)
        {
            LivestockState s = sim.State.Livestock;
            LivestockDefs defs = LivestockRules.Defs(sim);
            LivestockDef ld = defs.Livestock;
            long t = sim.State.Clock.SimTime;
            var report = new FeedingReport();
            s.LastFeeding = report;
            if (s.Animals.Count == 0)
            {
                SellStanding(sim, report, ownCut);
                return;
            }
            foreach (Animal a in s.Animals)
            {
                var n = NeedOf(sim, a);
                report.GreenNeed += n.Green;
                report.StrawNeed += n.Straw;
                report.FeedNeed += n.Feed;
            }

            Season season = Calendar.SeasonAt(t, sim.Clock);
            report.GreenCommons = ld.CommonsShare[(int)season].MulRatio(report.GreenNeed, 1).RoundToLong();
            long left = report.GreenNeed - report.GreenCommons;
            report.GreenOwn = System.Math.Min(left, ownCut);
            left -= report.GreenOwn;
            // The silage pit feeds before anything is bought (ADR 0136); the spare cut goes into it before it is sold standing.
            long silage = System.Math.Min(left, s.SilageGrams);
            s.SilageGrams -= silage;
            left -= silage;
            report.SilageFed = silage;
            long spare = ownCut - report.GreenOwn;
            if (spare > 0 && s.SilagePit)
            {
                long room = (long)ld.SilagePitKg * 1000 - s.SilageGrams;
                Fixed keep = Fixed.One - ld.SilageLossShare;
                long used = keep <= Fixed.Zero ? 0 : System.Math.Min(spare, (Fixed.FromInt(1) / keep).MulRatio(System.Math.Max(0, room), 1).RoundToLong());
                long stored = (keep * Fixed.FromInt(1)).MulRatio(used, 1).RoundToLong();
                if (stored > room) stored = room;
                s.SilageGrams += stored;
                report.SilagePut = stored;
                report.SilageLost = used - stored;
                spare -= used;
            }
            SellStanding(sim, report, spare);
            if (left > 0 && s.BuyGreenFodder)
            {
                Fixed price = ld.GreenFodderBuyPrice * sim.State.Market.PriceIndex;
                long q = price <= Fixed.Zero ? left : System.Math.Min(left, Money.QuantityFor(sim.State.Ledger.Cash, price, 1000));
                if (q > 0)
                {
                    long cost = Money.Value(q, price, 1000);
                    if (cost > 0) sim.State.Ledger.Post(t, sim.Period, "ledger.greenFodder", "shed", new Posting(Account.AnimalFeed, cost), new Posting(Account.Cash, -cost));
                    report.GreenBought = q;
                    report.GreenBoughtAmount = cost;
                }
            }
            report.StrawGiven = TakeFeed(sim, defs.Straw, report.StrawNeed);
            report.FeedGiven = TakeFeed(sim, defs.Feed, report.FeedNeed);

            long green = report.GreenCommons + report.GreenOwn + report.SilageFed + report.GreenBought;
            // 1 − Σ weight × shortfall: exactly 1 when every feed is met, whatever the weights' rounding.
            Fixed score = Fixed.One - ld.GreenWeight * (Fixed.One - Share(green, report.GreenNeed))
                - ld.StrawWeight * (Fixed.One - Share(report.StrawGiven, report.StrawNeed)) - ld.FeedWeight * (Fixed.One - Share(report.FeedGiven, report.FeedNeed));
            if (score < Fixed.Zero) score = Fixed.Zero;
            foreach (Animal a in s.Animals)
            {
                a.FedScore = score;
                if (score < ld.HungryBelow)
                {
                    a.HungryDays++;
                    if (a.HungryDays >= ld.HungerGraceDays) a.Health = a.Health - ld.HungerHealthLoss;
                }
                else
                {
                    a.HungryDays = 0;
                    a.Health = a.Health + ld.HealthRecoveryPerDay;
                }
                if (a.Health < ld.MinHealth) a.Health = ld.MinHealth;
                if (a.Health > Fixed.One) a.Health = Fixed.One;
            }
            sim.Emit(new AnimalsFed(t, report.GreenNeed, green, report.GreenBoughtAmount, report.GreenSold, report.GreenSoldAmount, report.StrawGiven,
                report.FeedGiven, score, report.SilageFed, report.SilagePut));
        }

        private static Fixed Share(long given, long need) { return need <= 0 || given >= need ? Fixed.One : Fixed.FromRatio(given, need); }

        /// <summary>Takes up to the need from a place's stock, expensed at average cost (Dr 5020, Cr 1200); returns what was given.</summary>
        private static long TakeFeed(Simulation sim, int good, long need)
        {
            long q = System.Math.Min(need, sim.State.Market.Stock[good]);
            if (q <= 0) return 0;
            long book = Market.Store.RemoveStock(sim, good, q);
            if (book > 0)
                sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.feedEaten", "shed", new Posting(Account.AnimalFeed, book), new Posting(Account.InputsInStore, -book));
            return q;
        }

        /// <summary>Green fodder's name in the sales record (spec 019 §3.9): it's sold standing, never a good in the store.</summary>
        public const string GreenFodder = "green_fodder";

        /// <summary>What the fodder fields cut beyond the animals' need is sold standing to neighbours (§3.7): Dr Cash, Cr 4000.</summary>
        private static void SellStanding(Simulation sim, FeedingReport report, long grams)
        {
            if (grams <= 0) return;
            Fixed price = LivestockRules.Defs(sim).Livestock.GreenFodderSellPrice * sim.State.Market.PriceIndex;
            long amount = Money.Value(grams, price, 1000);
            if (amount > 0)
                sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.fodderSold", "shed", new Posting(Account.Cash, amount), new Posting(Account.CropSales, -amount));
            sim.State.Finance.Sales.Add(GreenFodder, SoldTo.Neighbours, amount);
            report.GreenSold = grams;
            report.GreenSoldAmount = amount;
        }

        /// <summary>Warns once when straw or feed lasts less than lowDays (§3.7); again only after a refill above it.</summary>
        internal static void LowCheck(Simulation sim)
        {
            LivestockState s = sim.State.Livestock;
            LivestockDefs defs = LivestockRules.Defs(sim);
            if (s.Animals.Count == 0) return;
            long straw = LivestockRules.DaysLeft(sim, defs.Straw), feed = LivestockRules.DaysLeft(sim, defs.Feed), low = defs.Livestock.LowDays;
            long t = sim.State.Clock.SimTime;
            if (straw < low && !s.StrawLow) { s.StrawLow = true; sim.Emit(new FeedLow(t, sim.Config.Game.Market.Goods[defs.Straw].Id, straw)); }
            if (feed < low && !s.FeedLow) { s.FeedLow = true; sim.Emit(new FeedLow(t, sim.Config.Game.Market.Goods[defs.Feed].Id, feed)); }
        }

        /// <summary>A place was filled (bought, or straw from a harvest): its low warning resets once it lasts lowDays again.</summary>
        internal static void Refilled(Simulation sim, GoodPlace place)
        {
            LivestockState s = sim.State.Livestock;
            if (s == null) return;
            LivestockDefs defs = LivestockRules.Defs(sim);
            if (place == GoodPlace.StrawStack && LivestockRules.DaysLeft(sim, defs.Straw) >= defs.Livestock.LowDays) s.StrawLow = false;
            if (place == GoodPlace.FeedRoom && LivestockRules.DaysLeft(sim, defs.Feed) >= defs.Livestock.LowDays) s.FeedLow = false;
        }

        /// <summary>A wheat or rice harvest's straw goes to the stack once the shed stands; the rest is ploughed in (§3.8).</summary>
        internal static void AddStraw(Simulation sim, CropDef crop, long grams)
        {
            if (sim.State.Livestock == null || crop.StrawPerKg == Fixed.Zero || LivestockRules.Shed(sim) == null) return;
            int straw = LivestockRules.Defs(sim).Straw;
            long q = System.Math.Min(crop.StrawPerKg.MulRatio(grams, 1).RoundToLong(), Market.Store.Fits(sim, straw));
            if (q <= 0) return;
            sim.State.Market.Stock[straw] += q;
            Refilled(sim, GoodPlace.StrawStack);
        }

        /// <summary>The Care ratio accrues with the crops' factors (§3.9): called from <see cref="FarmSystem.Accrue"/>.</summary>
        internal static void AccrueCare(Simulation sim, long dt)
        {
            LivestockState s = sim.State.Livestock;
            if (s == null) return;
            s.CareSum += sim.State.Farm.CareRatio.MulRatio(dt, 1);
            s.CareSeconds += dt;
        }

        /// <summary>
        /// Milks <paramref name="animals"/> for the time since each was last milked (§3.5). With <paramref name="household"/> the
        /// household keeps its milk first (buffalo first, inside its food allowance); the co-op buys the rest. Dr Cash, Cr 4020.
        /// </summary>
        internal static void Collect(Simulation sim, List<Animal> animals, bool household)
        {
            LivestockState s = sim.State.Livestock;
            LivestockDefs defs = LivestockRules.Defs(sim);
            long t = sim.State.Clock.SimTime;
            if (animals.Count == 0)
            {
                ResetCare(s);
                if (household)
                {
                    Business.BusinessRules.MilkIn(sim, new long[defs.Animals.Count]); // no herd: your dairy still buys neighbours' milk
                    MilkRound(sim, new long[defs.Animals.Count]); // and the round has nothing to carry: no litres, no hours
                }
                return;
            }
            FarmSystem.Accrue(sim);
            Season season = Calendar.SeasonAt(t - 1, sim.Clock);
            Fixed care = LivestockRules.CareFactor(sim);

            var ml = new long[animals.Count];
            long since = t;
            for (int i = 0; i < animals.Count; i++)
            {
                ml[i] = LivestockRules.MilkMl(sim, animals[i], season, care, t - animals[i].Since);
                if (animals[i].Since < since) since = animals[i].Since;
            }

            // The household's milk (§3.5): buffalo first (the dearest milk), then id; never more than its food allowance.
            var home = new long[animals.Count];
            long homeValue = 0, homeMl = 0, roundAtCoop = 0; // the round's litres at the co-op's price: paid for below with the rest, but not the co-op's
            if (household) homeValue = HouseholdMilk(sim, animals, ml, home, System.Math.Min(ClockDef.SecondsPerDay, t - since), out homeMl);
            if (household) // your dairy keeps its milk a day before the co-op (spec 016 §3.9b): still your milk sales
            {
                var left = new long[defs.Animals.Count];
                for (int i = 0; i < animals.Count; i++) left[animals[i].Kind] += ml[i] - home[i];
                long[] taken = Business.BusinessRules.MilkIn(sim, left);
                for (int k = 0; k < left.Length; k++) left[k] -= taken[k];
                roundAtCoop = MilkRound(sim, left); // what is left after your home and businesses, door to door before the co-op (spec 037 §3.6)
            }

            long total = 0, totalMl = 0;
            for (int i = 0; i < animals.Count; i++)
            {
                Animal a = animals[i];
                long v = Money.Value(ml[i], LivestockRules.MilkPrice(sim, a.Kind), 1000);
                a.Earned += v;
                a.LastMilkMl = ml[i];
                a.Since = t;
                total += v;
                totalMl += ml[i];
            }
            if (total > 0)
                sim.State.Ledger.Post(t, sim.AccrualPeriod, "ledger.milk", "shed", new Posting(Account.Cash, total), new Posting(Account.MilkSales, -total));
            if (homeValue > 0)
            {
                sim.State.Farm.Founder.HomeUseSeason += homeValue;
                s.HomeMilkCredit += homeValue;
            }
            if (household)
            {
                s.LastMilkMl = totalMl;
                s.LastMilkAmount = total - homeValue - roundAtCoop;
                s.LastHomeMl = homeMl;
                ResetCare(s);
            }
            if (totalMl > 0) sim.Emit(new MilkCollected(t, totalMl, total - homeValue, homeMl, homeValue));
        }

        /// <summary>
        /// The milk round (spec 037 §3.6, ADR 0287): up to the town's loose milk for a game day, the dearest first, at priceFactor × the
        /// co-op's price; an hour of work for each householdsPerHour households the milk reaches. The co-op's pay already counts these litres,
        /// so only the extra is added.
        /// </summary>
        private static long MilkRound(Simulation sim, long[] spare)
        {
            LivestockState s = sim.State.Livestock;
            long ml = 0, amount = 0, extra = 0;
            int households = 0;
            Fixed hours = Fixed.Zero;
            LivestockDef d = LivestockRules.Defs(sim).Livestock;
            PopulationDefs p = sim.Config.Game.Population;
            if (s.MilkRound && sim.State.Citizens != null && p != null && d.MilkRoundHouseholdsPerHour > 0)
            {
                int fed = 0;
                foreach (People.Household x in sim.State.Citizens.Households) if (x.FoodMet > Fixed.Zero) fed++;
                long demand = (p.MilkLitresPerRealDay * p.RealDaysPerGameDay * People.HouseholdRules.Eaters(sim)).MulRatio(1000, 1).RoundToLong();
                var kinds = new List<int>();
                for (int k = 0; k < spare.Length; k++) if (spare[k] > 0) kinds.Add(k);
                kinds.Sort((a, b) => LivestockRules.MilkPrice(sim, b) != LivestockRules.MilkPrice(sim, a) ? LivestockRules.MilkPrice(sim, b).CompareTo(LivestockRules.MilkPrice(sim, a)) : a.CompareTo(b));
                foreach (int k in kinds)
                {
                    long q = System.Math.Min(spare[k], demand - ml);
                    if (q <= 0) break;
                    long coop = Money.Value(q, LivestockRules.MilkPrice(sim, k), 1000);
                    long over = Money.MulRate(coop, d.MilkRoundPriceFactor - Fixed.One);
                    ml += q;
                    amount += coop + over;
                    extra += over;
                }
                if (ml > 0)
                {
                    households = (int)((ml * fed + demand - 1) / demand);
                    hours = Fixed.FromInt((households + d.MilkRoundHouseholdsPerHour - 1) / d.MilkRoundHouseholdsPerHour);
                }
            }
            long t = sim.State.Clock.SimTime;
            if (extra > 0) sim.State.Ledger.Post(t, sim.AccrualPeriod, "ledger.milkRound", "shed", new Posting(Account.Cash, extra), new Posting(Account.MilkSales, -extra));
            bool changed = s.RoundHours != hours;
            s.RoundMl = ml;
            s.RoundAmount = amount;
            s.RoundExtra = extra;
            s.RoundHouseholds = households;
            s.RoundHours = hours;
            if (changed) Farm.FarmSystem.Refresh(sim);
            if (ml > 0) sim.Emit(new MilkRoundSold(t, ml, amount, extra));
            return amount - extra;
        }

        private static void ResetCare(LivestockState s)
        {
            s.CareSum = Fixed.Zero;
            s.CareSeconds = 0;
        }

        /// <summary>Fills <paramref name="home"/> with the millilitres the household keeps from each animal; returns their value.</summary>
        private static long HouseholdMilk(Simulation sim, List<Animal> animals, long[] ml, long[] home, long seconds, out long homeMl)
        {
            homeMl = 0;
            FounderState f = sim.State.Farm.Founder;
            DietPlanDef plan = sim.Config.Game.Farm.DietPlans[f.DietPlan];
            if (!f.EatFromStore || plan.FoodShare == Fixed.Zero || seconds <= 0) return 0;
            LivestockDefs defs = LivestockRules.Defs(sim);
            long allowance = Farm.FounderRules.AllowanceRate(sim, plan) // the family counted (spec 035 §3.4)
                .MulRatio(seconds, sim.Clock.SecondsPerSeason).RoundToLong();
            long want = (LivestockRules.PerGameDay(sim, defs.Livestock.HouseholdLitresPerDay) * Fixed.FromInt(1000))
                .MulRatio(seconds, ClockDef.SecondsPerDay).RoundToLong();

            var order = new List<int>();
            for (int i = 0; i < animals.Count; i++) order.Add(i);
            order.Sort((x, y) =>
            {
                int c = LivestockRules.MilkPrice(sim, animals[y].Kind).CompareTo(LivestockRules.MilkPrice(sim, animals[x].Kind));
                return c != 0 ? c : animals[x].Id.CompareTo(animals[y].Id);
            });
            long value = 0;
            foreach (int i in order)
            {
                if (want <= 0 || allowance <= value) break;
                Fixed price = LivestockRules.MilkPrice(sim, animals[i].Kind);
                if (price <= Fixed.Zero) continue; // milk with no price isn't counted against the food allowance
                long q = System.Math.Min(System.Math.Min(want, ml[i]), Money.QuantityFor(allowance - value, price, 1000)); // ml the allowance left buys
                if (q <= 0) continue;
                home[i] = q;
                value += Money.Value(q, price, 1000);
                want -= q;
                homeMl += q;
            }
            return value;
        }

        /// <summary>
        /// The lactation days (§3.6): a day older; dry after the milk days; a calf after the dry days, sold at the fair (4030) or, with
        /// heifers kept, a heifer kept (ADR 0135). A growing heifer grows a day when she was fed, and her book value follows.
        /// </summary>
        private static void AdvanceDays(Simulation sim)
        {
            LivestockDefs defs = LivestockRules.Defs(sim);
            LivestockState s = sim.State.Livestock;
            long t = sim.State.Clock.SimTime;
            int n = s.Animals.Count; // a heifer born this morning isn't visited
            for (int i = 0; i < n; i++)
            {
                Animal a = s.Animals[i];
                AnimalDef def = defs.Animals[a.Kind];
                if (def.Draught) continue; // a bullock gives no milk and no calves
                if (a.Stage == AnimalStage.Heifer)
                {
                    Grow(sim, a, def, t);
                    continue;
                }
                a.StageDay++;
                if (a.Stage == AnimalStage.Milking && a.StageDay >= def.MilkDays)
                {
                    a.Stage = AnimalStage.Dry;
                    a.StageDay = 0;
                    sim.Emit(new AnimalDry(t, a.Id));
                }
                if (a.Stage == AnimalStage.Dry && a.StageDay >= def.DryDays)
                {
                    a.Stage = AnimalStage.Milking;
                    a.StageDay = 0;
                    Calve(sim, a, def, t);
                }
            }
        }

        /// <summary>A heifer grows a day only on a day she was fed (the fed score of the morning before is at or above hungryBelow); her book value follows (ADR 0135).</summary>
        private static void Grow(Simulation sim, Animal a, AnimalDef def, long t)
        {
            if (a.FedScore >= LivestockRules.Defs(sim).Livestock.HungryBelow) a.StageDay++;
            bool grown = a.StageDay >= LivestockRules.GrowDays(sim, def);
            Revalue(sim, a, grown ? Market.MarketRules.Indexed(sim, def.Price) : LivestockRules.HeiferValue(sim, a), t);
            if (!grown) return;
            a.Stage = AnimalStage.Milking;
            a.StageDay = 0;
            a.MotherName = null;
            sim.Emit(new HeiferGrown(t, a.Id));
            Calve(sim, a, def, t); // her first calf
        }

        /// <summary>Her book value is set to <paramref name="value"/>: the rise is Herd growth, not cash (4810).</summary>
        private static void Revalue(Simulation sim, Animal a, long value, long t)
        {
            long delta = value - a.Cost;
            if (delta == 0) return;
            sim.State.Ledger.Post(t, sim.Period, "ledger.herdGrowth", "animal:" + a.Id, new Posting(Account.Livestock, delta), new Posting(Account.HerdGrowth, -delta));
            a.Cost = value;
        }

        /// <summary>
        /// She calves (§3.6). Heifers kept (ADR 0135): half the calves are heifers (a seeded draw), kept if a shed place is free; the rest,
        /// and every calf with the switch off, are sold at the fair (4030).
        /// </summary>
        private static void Calve(Simulation sim, Animal mother, AnimalDef def, long t)
        {
            LivestockState s = sim.State.Livestock;
            LivestockDef ld = LivestockRules.Defs(sim).Livestock;
            long calf = Market.MarketRules.Indexed(sim, def.CalfPrice);
            bool heifer = false;
            if (s.KeepHeifers)
            {
                ulong day = (ulong)(t / ClockDef.SecondsPerDay) + (1UL << 40); // its own counter: the disease draw uses the plain day
                Fixed u = Fixed.FromRaw((long)(Rng.Next(sim.State.Seed, RngStream.Livestock, (ulong)mother.Id, day) >> 32));
                heifer = u < ld.HeiferShare;
                int shed = heifer ? LivestockRules.PlaceFor(sim) : -1;
                if (heifer && shed >= 0)
                {
                    long id = s.NextAnimalId++;
                    var h = new Animal
                    {
                        Id = id, Kind = mother.Kind, Name = Commands.BuyAnimal.PickName(sim, id, mother.Kind), BoughtAt = t, Cost = calf, Stage = AnimalStage.Heifer,
                        VaccinatedPeriod = sim.Period, Since = t, Shed = shed, MotherName = mother.Name,
                    };
                    if (calf > 0) sim.State.Ledger.Post(t, sim.Period, "ledger.calfKept", "animal:" + id, new Posting(Account.Livestock, calf), new Posting(Account.HerdGrowth, -calf));
                    s.Animals.Add(h);
                    sim.Emit(new CalfKept(t, mother.Id, id, calf));
                    return;
                }
            }
            if (calf > 0)
            {
                sim.State.Ledger.Post(t, sim.Period, "ledger.calf", "animal:" + mother.Id, new Posting(Account.Cash, calf), new Posting(Account.LivestockSales, -calf));
                mother.Earned += calf;
            }
            if (heifer) sim.Emit(new CalfNoRoom(t, mother.Id, calf));
            else sim.Emit(new CalfBorn(t, mother.Id, calf, s.KeepHeifers));
        }

        /// <summary>The shed is finished (§3.3): a building on the cattle acre, or on the second shed's field (ADR 0088).</summary>
        internal sealed class ShedBuild : IJobHandler
        {
            public string JobType { get { return ShedJob; } }
            public SystemOrder System { get { return SystemOrder.Agriculture; } }

            public void OnDue(Simulation sim, Job job)
            {
                LivestockState s = sim.State.Livestock;
                LandState land = sim.State.Land;
                LivestockDefs defs = LivestockRules.Defs(sim);
                var b = new Building { Id = land.NextBuildingId++, Def = defs.Shed, TileId = s.ShedTile >= 0 ? s.ShedTile : defs.Livestock.ShedTile, Cost = s.ShedCost };
                land.Buildings.Add(b);
                s.ShedReadyAt = 0;
                s.ShedCost = 0;
                s.ShedTile = -1;
                sim.CompleteJob(job);
                sim.Emit(new ShedBuilt(sim.State.Clock.SimTime, b.Id));
            }
        }
    }
}
