using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Livestock;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The dairy farm (spec 043 §3.5, US-320, ADR 0280): a herd counted by shed, fed from the market each morning, giving a steady average of milk that
    /// goes where your own herd's goes (your tea stall, dairy, food plant, then the co-op) and dung sold to neighbouring farmers.
    /// </summary>
    public static class DairyFarmRules
    {
        public static int PerShed(BusinessTypeDef t) { return t.DairyFarm.AnimalsPerShed; }

        /// <summary>The kind gives milk (not bullocks): what a shed may hold.</summary>
        public static bool MilkAnimal(Simulation sim, int kind)
        {
            var list = sim.Config.Game.Livestock.Animals;
            return kind >= 0 && kind < list.Count && list[kind].MilkPerDay > Fixed.Zero && !list[kind].Draught;
        }

        /// <summary>One shed's animals at today's price.</summary>
        public static long ShedAnimalsCost(Simulation sim, BusinessTypeDef t, int kind)
        {
            return PerShed(t) * MarketRules.Indexed(sim, sim.Config.Game.Livestock.Animals[kind].Price);
        }

        /// <summary>A game day's milk from one animal, millilitres: the lactation curve's average over her cycle, dry days included.</summary>
        public static long MilkPerAnimal(Simulation sim, int kind, Season season)
        {
            AnimalDef d = sim.Config.Game.Livestock.Animals[kind];
            Fixed curve = Fixed.Zero;
            for (int day = 0; day < d.MilkDays; day++) curve += LivestockRules.Lactation(sim.Config.Game.Livestock.Livestock, day);
            Fixed share = curve / Fixed.FromInt(d.MilkDays + d.DryDays);
            return (LivestockRules.PerGameDay(sim, d.MilkPerDay) * Fixed.FromInt(1000) * share * d.SeasonMilk[(int)season]).RoundToLong();
        }

        /// <summary>The same over a whole year: the plan's figure, since a herd is bought for years and Summer's heat is only one season of four (ADR 0318).</summary>
        public static long YearMilkPerAnimal(Simulation sim, int kind)
        {
            long sum = 0;
            for (int s = 0; s < ClockDef.SeasonsPerYear; s++) sum += MilkPerAnimal(sim, kind, (Season)s);
            return sum / ClockDef.SeasonsPerYear;
        }

        /// <summary>A game day's feed for one animal: green fodder, straw and feed in grams (feed averaged over the dry days).</summary>
        public static (long Green, long Straw, long Feed) FeedPerAnimal(Simulation sim, int kind)
        {
            AnimalDef d = sim.Config.Game.Livestock.Animals[kind];
            Fixed concentrate = (Fixed.FromInt(d.MilkDays) + Fixed.FromInt(d.DryDays) * d.DryFeedFactor) / Fixed.FromInt(d.MilkDays + d.DryDays);
            return (Grams(LivestockRules.PerGameDay(sim, d.Green)), Grams(LivestockRules.PerGameDay(sim, d.Straw)), Grams(LivestockRules.PerGameDay(sim, d.Feed) * concentrate));
        }

        private static long Grams(Fixed kg) { return (kg * Fixed.FromInt(1000)).RoundToLong(); }

        /// <summary>That day's feed at today's market prices.</summary>
        public static long FeedCost(Simulation sim, int kind)
        {
            var n = FeedPerAnimal(sim, kind);
            LivestockDefs d = sim.Config.Game.Livestock;
            return Money.Value(n.Green, d.Livestock.GreenFodderBuyPrice * sim.State.Market.PriceIndex, 1000)
                + Money.Value(n.Straw, MarketRules.BuyRegional(sim, d.Straw), 1000) + Money.Value(n.Feed, MarketRules.BuyRegional(sim, d.Feed), 1000);
        }

        /// <summary>A season's vet and vaccine for one animal: your own herd's vaccine and its average sick visits, vaccinated.</summary>
        public static long VetPerAnimal(Simulation sim)
        {
            LivestockDef d = sim.Config.Game.Livestock.Livestock;
            return MarketRules.Indexed(sim, d.VaccineCost) + Money.MulRate(MarketRules.Indexed(sim, d.VetVisitCost), d.DiseaseChance * Fixed.FromInt(sim.Clock.DaysPerSeason));
        }

        private static long DungGramsPerAnimal(Simulation sim, int kind) { return Grams(LivestockRules.PerGameDay(sim, sim.Config.Game.Livestock.Animals[kind].DungCompostKgPerDay)); }

        /// <summary>
        /// The morning (§3.5): the season's vet on its first day, the day's feed bought from the farm's cash, then (unless a flood or a fire has
        /// shut it) the dung sold and the milk returned by kind, for your buyers and the co-op. Nothing moves with nobody hired or the crew unpaid.
        /// </summary>
        internal static long[] Morning(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            var milk = new long[sim.Config.Game.Livestock.Animals.Count];
            DairyFarmState s = b.Dairy;
            s.MilkMl = 0;
            s.DungGrams = 0;
            s.YoursMl = s.MilkAmount = s.DungAmount = s.FeedAmount = 0;
            if (!BusinessRules.Staffed(sim, b) || !CrewRules.Paid(sim, b)) return milk;
            long now = sim.State.Clock.SimTime, animals = (long)s.Sheds.Count * PerShed(t), want = 0;
            string reference = "business:" + b.Id;
            if (now % sim.Clock.SecondsPerSeason < ClockDef.SecondsPerDay)
                Spend(sim, b, Account.VetAndBreeding, "ledger.vaccine", animals * VetPerAnimal(sim));
            foreach (int kind in s.Sheds) want += PerShed(t) * FeedCost(sim, kind);
            long paid = Spend(sim, b, Account.AnimalFeed, "ledger.farmFeed", want);
            s.FeedAmount = paid;
            s.Fed = want <= 0 ? Fixed.One : Fixed.FromRatio(paid, want);
            if (EventRules.Shut(sim, b)) return milk;

            Season season = Calendar.SeasonAt(now - 1, sim.Clock);
            Fixed floor = sim.Config.Game.Livestock.Livestock.MinMilkFactor, factor = s.Fed > floor ? s.Fed : floor;
            foreach (int kind in s.Sheds)
            {
                long ml = factor.MulRatio(PerShed(t) * MilkPerAnimal(sim, kind, season), 1).RoundToLong();
                milk[kind] += ml;
                s.MilkMl += ml;
                s.DungGrams += PerShed(t) * DungGramsPerAnimal(sim, kind);
            }
            long dung = Money.Value(s.DungGrams, MarketRules.RegionalPrice(sim, sim.Config.Game.Livestock.Compost), 1000);
            s.DungAmount = dung;
            if (dung > 0) b.Ledger.Post(now, sim.AccrualPeriod, "ledger.sales", reference, new Posting(Account.Cash, dung), new Posting(Account.Sales, -dung));
            return milk;
        }

        // Pays what the farm's cash and overdraft allow; returns it.
        private static long Spend(Simulation sim, Business b, Account account, string memo, long amount)
        {
            long paid = System.Math.Min(amount, System.Math.Max(0, BusinessBooks.CanSpend(sim, b)));
            if (paid <= 0) return 0;
            BusinessBooks.Draw(sim, b, paid);
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, memo, "business:" + b.Id, new Posting(account, paid), new Posting(Account.Cash, -paid));
            return paid;
        }

        /// <summary>Milk sold (to your buyer or the co-op) at the co-op's price, into the farm's books.</summary>
        internal static void Sell(Simulation sim, Business b, long value)
        {
            b.Dairy.MilkAmount += value;
            if (value > 0) b.Ledger.Post(sim.State.Clock.SimTime, sim.AccrualPeriod, "ledger.milk", "business:" + b.Id, new Posting(Account.Cash, value), new Posting(Account.MilkSales, -value));
        }

        /// <summary>An average season of the year as planned (ADR 0318), with every shed holding <paramref name="kind"/> (−1: the first milk animal listed).</summary>
        public static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int size, int kind = -1)
        {
            for (int k = 0; kind < 0; k++) if (MilkAnimal(sim, k)) kind = k; // the first milk animal the content lists
            int days = sim.Clock.DaysPerSeason, sheds = (int)t.Crew.Sizes[size].Capacity;
            long animals = (long)sheds * PerShed(t);
            long milk = Money.Value(animals * YearMilkPerAnimal(sim, kind), LivestockRules.MilkPrice(sim, kind), 1000) * days;
            long dung = Money.Value(animals * DungGramsPerAnimal(sim, kind), MarketRules.RegionalPrice(sim, sim.Config.Game.Livestock.Compost), 1000) * days;
            long feed = animals * FeedCost(sim, kind) * days + animals * VetPerAnimal(sim);
            long cost = BusinessRules.Cost(sim, t, -1, size), shedsCost = sheds * ShedAnimalsCost(sim, t, kind);
            long repairs = Money.MulRate(cost, t.RepairsShare);
            CrewSize s = t.Crew.Sizes[size];
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = (runYourself ? 0 : BusinessRules.Wage(sim, t)) + CrewRules.SeasonWage(sim, t, size);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long revenue = milk + dung, costs = feed + repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                Sales = milk, Dung = dung, Vet = animals * VetPerAnimal(sim), Wheat = feed - animals * VetPerAnimal(sim), Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan,
                Revenue = revenue, Costs = costs, Profit = revenue - costs, Cost = cost + shedsCost,
                CashNeeded = cost + shedsCost + wage + animals * FeedCost(sim, kind), // the first morning's feed comes before its milk money
            };
        }
    }
}
