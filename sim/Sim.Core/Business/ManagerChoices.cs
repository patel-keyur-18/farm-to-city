using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// What a manager sets each morning (spec 028 §3.2, ADR 0378): the hours, how much to make and to buy, and the price or fee, by the goal you
    /// gave: Profit picks what leaves the most money, Growth what sells the most without buying those sales at a loss. His style limits the
    /// price. The same for every kind of business; what stays yours is money in and out, your own harvest's share, size, contracts and people.
    /// Each choice is worked out on paper from the rules the business runs by; nothing here draws a random number.
    /// </summary>
    public static class ManagerChoices
    {
        /// <summary>What a choice would bring in a day (1/100 coin): its sales, and what they leave after the costs the choice changes.</summary>
        public struct Outcome
        {
            public long Sales, Left;

            public Outcome(long sales, long left) { Sales = sales; Left = left; }

            /// <summary>
            /// Whether this one is better than <paramref name="x"/> for the goal. Growth takes the larger sales while they leave something, and gives up no more
            /// profit for them than they add: extra sales that cost more than they bring would be sold at a loss.
            /// </summary>
            public bool Beats(Outcome x, ManagerTarget goal)
            {
                if (goal == ManagerTarget.Profit || Left < 0 && x.Left < 0) return Left > x.Left;
                if (Left < 0 || x.Left < 0) return x.Left < 0;
                return Sales + Left > x.Sales + x.Left;
            }
        }

        /// <summary>The prices his style allows (a share of the reference): his usual first, then a step under and over it.</summary>
        public static Fixed[] Prices(Simulation sim, ManagerStyleDef style)
        {
            Fixed span = ManagerRules.Defs(sim).PriceSpan;
            return new[] { style.PriceFactor, Hundredths(style.PriceFactor - span), Hundredths(style.PriceFactor + span) };
        }

        private static Fixed Hundredths(Fixed f) { return Fixed.FromRatio(f.MulRatio(100, 1).RoundToLong(), 100); }

        /// <summary>
        /// Where a price comes in fixed steps (a hotel's rate, a tuition fee, a hardware store's level): a style that stays at or under the usual price
        /// takes no step above it, one that stays at or over it none below, and the cost-cutter may take any.
        /// </summary>
        public static bool Allows(Simulation sim, ManagerStyleDef style, Fixed step)
        {
            Fixed[] p = Prices(sim, style);
            return step == Fixed.One || (step < Fixed.One ? p[1] < Fixed.One : p[2] > Fixed.One);
        }

        /// <summary>Sets a business's day. Called each morning before the stalls fill and the makers start.</summary>
        internal static void Set(Simulation sim, Business b, ManagerStyleDef style, ManagerTarget goal)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (t.IsShop) Shop(sim, b, t, style, goal);
            else if (t.IsTuition) Tuition(sim, b, t, style, goal);
            else if (t.IsHardware) Hardware(sim, b, t, style, goal);
            else if (t.IsHotel) Hotel(sim, b, t, style, goal);
            else if (t.IsIt) Desks(sim, b, t);
            else if (t.IsMillTrade) MillTrade(sim, b, t, style, goal);
            else if (t.IsPlant) Lines(sim, b, t, goal);
            else if (t.IsKiln) Kiln(sim, b, t);
            else if (t.ByRecipe) Recipes(sim, b, t, goal);
            else if (t.Input >= 0 && t.Outputs.Count > 0 && t.Crew == null) Mill(sim, b, t, style, goal);
            // The construction firm, the dairy farm and the export house have no daily choice: their work comes by itself.
        }

        /// <summary>A business's settings now, for the report's "was" (spec 028 §3.2).</summary>
        internal static ManagerDay DayOf(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            var day = new ManagerDay
            {
                Open = b.OpenHour, Close = b.CloseHour, Price = t.IsShop || t.IsTuition || t.IsHardware ? b.PriceFactor : b.Fee, Quality = b.Quality, Own = b.OwnPerDay, Buys = b.BuyFromMarket,
                Split = t.IsMillTrade ? b.Crewed.Share : t.IsIt ? b.It.NextProjects : 0, Lines = t.IsMeals ? b.DishesOff : 0, Goods = (long[])(t.ByRecipe ? b.Mix : b.PutOut).Clone(),
            };
            if (t.IsPlant) for (int i = 0; i < b.Plant.NextOn.Length; i++) if (b.Plant.NextOn[i]) day.Lines |= 1 << i;
            return day;
        }

        // ---- the hours ----

        /// <summary>The latest it may close: the usual day and a long day's hours (spec 015 §3.4).</summary>
        private static int Late(Simulation sim, BusinessTypeDef t) { return System.Math.Min(24, t.CloseHour + sim.Config.Game.People.Work.LongDayHours); }

        /// <summary>What a day's evening from the usual close to <see cref="Late"/> costs besides the goods: the overtime past the lit hours, and the light.</summary>
        private static long EveningCost(Simulation sim, Business b, BusinessTypeDef t)
        {
            Worker w = BusinessRules.HiredWorker(sim, b);
            int late = Late(sim, t), overtime = System.Math.Max(0, late - t.CloseHour - UtilityRules.EveningHours(sim, b));
            long light = LightRules.Season(sim, b, t.OpenHour, late) - LightRules.Season(sim, b, t.OpenHour, t.CloseHour);
            return (w == null ? 0 : overtime * WorkRules.OvertimeHour(sim, w)) + light / sim.Clock.DaysPerSeason;
        }

        private static void Hours(Simulation sim, Business b, BusinessTypeDef t, bool evening)
        {
            b.OpenHour = t.OpenHour;
            b.CloseHour = evening ? Late(sim, t) : t.CloseHour;
        }

        // ---- shops ----

        /// <summary>A shop's day at a price: what it would sell of each good, as far as its worker serves, and what that leaves.</summary>
        internal static Outcome ShopDay(Simulation sim, Business b, BusinessTypeDef t, Fixed factor, int quality, long[] sells, out long cups, int helpers = -1)
        {
            List<int> goods = ShopRules.KindGoods(sim, t.Kind);
            var q = new long[goods.Count];
            long can = ShopRules.DayCapacity(sim, b, t, helpers), all = Expect(sim, b, t, factor, quality, goods, q);
            long sales = 0, left = 0;
            cups = 0;
            for (int i = 0; i < q.Length; i++)
            {
                if (q[i] <= 0) continue;
                if (all > can) q[i] = (long)((System.Numerics.BigInteger)q[i] * can / all);
                int g = goods[i];
                Fixed price = ShopRules.Reference(sim, t.Kind, g) * factor, cost = UnitCost(sim, b, t, g, quality);
                bool pieces = t.Kind == ShopKind.Chai || t.Kind == ShopKind.Meals || BazaarRules.Is(t.Kind); // a cup, a portion, a piece; the rest by the kilo
                sales += Money.Value(q[i], price, pieces ? 1 : 1000);
                left += Money.Value(q[i], price - cost, pieces ? 1 : 1000);
                if (g < 0) cups = q[i];
                else sells[g] = q[i];
            }
            return new Outcome(sales, left);
        }

        /// <summary>What customers ask of a shop in a usual day at its own price, all together.</summary>
        internal static long Asked(Simulation sim, Business b, BusinessTypeDef t)
        {
            List<int> goods = ShopRules.KindGoods(sim, t.Kind);
            return Expect(sim, b, t, b.PriceFactor, b.Quality, goods, new long[goods.Count]);
        }

        /// <summary>What customers would buy of each good in a day; nothing of one that would sell at a loss. Returns them all together.</summary>
        private static long Expect(Simulation sim, Business b, BusinessTypeDef t, Fixed factor, int quality, List<int> goods, long[] q)
        {
            long all = 0;
            for (int i = 0; i < q.Length; i++)
            {
                int g = goods[i];
                if ((t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery) && !t.Sells(g) || t.Kind == ShopKind.Sweets && !t.Makes(g)) continue;
                if (ShopRules.Reference(sim, t.Kind, g) * factor <= UnitCost(sim, b, t, g, quality)) continue;
                q[i] = ShopRules.ExpectedAt(sim, b, g, factor, quality);
                all += q[i];
            }
            return all;
        }

        /// <summary>What a kilo (a cup, a portion, a piece) costs the shop when it has to buy it all.</summary>
        private static Fixed UnitCost(Simulation sim, Business b, BusinessTypeDef t, int good, int quality)
        {
            Fixed index = sim.State.Market.PriceIndex;
            switch (t.Kind)
            {
                case ShopKind.Chai: return ShopRules.MilkCost(sim, t).MulRatio(t.CupMl(quality), 1000) + t.CupSupplies * index;
                case ShopKind.Meals:
                    long cost = 0;
                    int parts = 0;
                    for (int i = 0; i < t.Meals.Dishes.Count; i++)
                        if (MealsRules.On(b, i)) { cost += MealsRules.PortionCost(sim, b, t.Meals.Dishes[i]) * t.Meals.Dishes[i].Share; parts += t.Meals.Dishes[i].Share; }
                    return parts == 0 ? Fixed.Zero : Fixed.FromRatio(cost / parts, Money.Coin);
                case ShopKind.Tailor:
                case ShopKind.Carpenter: return Fixed.FromRatio(BazaarRules.PieceCost(sim, t.Kind), Money.Coin);
                case ShopKind.Sweets:
                    Fixed unit = BusinessRules.UnitCost(sim, t, good);
                    return quality == 2 ? unit * (Fixed.One + t.GoodRecipeExtra) : unit;
                case ShopKind.Grocery: return MarketRules.Floor(sim, good); // the wholesaler's price is the trader's
                default: return ShopRules.VegShare(sim, good) > Fixed.Zero ? MarketRules.Uncut(sim, sim.State.Market.Price[good], good) : YoursMake(sim, good) ? MarketRules.Floor(sim, good) : MarketRules.Ceiling(sim, good);
            }
        }

        /// <summary>An open business of yours makes this good, so a stall has it at the trader's price and not the import price.</summary>
        private static bool YoursMake(Simulation sim, int good)
        {
            foreach (Business x in sim.State.Businesses.Businesses) if (x.Status == BusinessStatus.Open && ExportRules.MakesGood(BusinessRules.TypeOf(sim, x), good)) return true;
            return false;
        }

        private static void Shop(Simulation sim, Business b, BusinessTypeDef t, ManagerStyleDef style, ManagerTarget goal)
        {
            ShopDefs d = ShopRules.Defs(sim);
            if (!t.IsMeals) { b.OpenHour = d.OpenHour; b.CloseHour = d.CloseHour; } // when the customers come (spec 017 §3.2); a kitchen's two sittings are fixed
            int quality = BazaarRules.Is(t.Kind) || t.Kind == ShopKind.Grocery ? 1 : style.Quality;
            if (t.IsMeals) Dishes(sim, b, t, style);
            Fixed price = style.PriceFactor;
            long[] sells = null;
            long cups = 0;
            Outcome best = default(Outcome);
            foreach (Fixed f in Prices(sim, style))
            {
                var q = new long[sim.Config.Game.Market.Goods.Count];
                Outcome o = ShopDay(sim, b, t, f, quality, q, out long c);
                if (sells != null && !o.Beats(best, goal)) continue;
                price = f; sells = q; cups = c; best = o;
            }
            ShopRules.SetLook(sim, b, price, quality);
            if (t.Kind == ShopKind.Sweets)
                foreach (int p in t.Products) b.Mix[p] = sells[p];
            else if (t.Kind == ShopKind.Chai)
            {
                b.OwnPerDay = cups * t.CupMl(quality);
                if (t.Goods.Count > 0) b.PutOut[t.Goods[0]] = d.Kind(t.Kind).SnackShare.MulRatio(cups, 1).FloorToLong() * t.SnackGrams;
            }
            else if (ShopRules.Stocked(t))
                foreach (int g in t.Goods) b.PutOut[g] = sells[g] * (Keeps(sim, b, g) ? ManagerRules.Defs(sim).KeepDays : 1);
            b.BuyFromMarket = true; // what your own farm and businesses don't bring (a Manual cap of yours still holds)
        }

        /// <summary>Whether a good on this shelf is put out for more than a day: it hardly spoils, and the shop doesn't clear its shelf each night (good vegetables).</summary>
        public static bool Keeps(Simulation sim, Business b, int good)
        {
            return sim.Config.Game.Market.Goods[good].SpoilagePerDay <= ManagerRules.Defs(sim).KeepsBelow && !ShopRules.Fresh(BusinessRules.TypeOf(sim, b), b);
        }

        /// <summary>A dish that costs more than it brings at his style's price comes off the menu; the last one stays.</summary>
        private static void Dishes(Simulation sim, Business b, BusinessTypeDef t, ManagerStyleDef style)
        {
            int off = 0;
            for (int i = 0; i < t.Meals.Dishes.Count; i++)
                if (Money.Value(1, MealsRules.Reference(sim, t.Meals.Dishes[i]) * style.PriceFactor, 1) <= MealsRules.PortionCost(sim, b, t.Meals.Dishes[i])) off |= 1 << i;
            if (MealsRules.DishesOn(t.Meals, off) > 0) b.DishesOff = off;
        }

        // ---- a price in steps ----

        private static void Tuition(Simulation sim, Business b, BusinessTypeDef t, ManagerStyleDef style, ManagerTarget goal)
        {
            TuitionDef d = t.Tuition;
            bool any = false;
            Outcome best = default(Outcome);
            foreach (Fixed f in d.Presets)
            {
                if (!Allows(sim, style, f)) continue;
                long pupils = TuitionRules.Expected(sim, d, f, b), sales = pupils * TuitionRules.FeeAt(sim, d, f);
                var o = new Outcome(sales, sales - pupils * MarketRules.Indexed(sim, d.SuppliesPerPupil));
                if (any && !o.Beats(best, goal)) continue;
                any = true; best = o; b.PriceFactor = f;
            }
        }

        private static void Hardware(Simulation sim, Business b, BusinessTypeDef t, ManagerStyleDef style, ManagerTarget goal)
        {
            HardwareDef d = t.Hardware;
            Outcome best = default(Outcome);
            bool any = false;
            foreach (Fixed f in d.Presets)
            {
                if (!Allows(sim, style, f)) continue;
                long value = Money.MulRate(2 * MarketRules.Indexed(sim, d.VillageDaily), HardwareRules.Share(sim, f, b.Stars)), sales = Money.MulRate(value, f); // half of the villages' custom at the usual price is the plan's day
                var o = new Outcome(sales, sales - Money.MulRate(value, d.CostShare));
                if (any && !o.Beats(best, goal)) continue;
                any = true; best = o; b.PriceFactor = f;
            }
        }

        private static void Hotel(Simulation sim, Business b, BusinessTypeDef t, ManagerStyleDef style, ManagerTarget goal)
        {
            HotelDef d = t.Hotel;
            Outcome best = default(Outcome);
            int pick = -1;
            for (int i = 0; i < d.Rates.Count; i++)
            {
                if (!Allows(sim, style, Fixed.FromRatio(d.Rates[i], d.Rates[d.Usual]))) continue;
                long nights = HotelRules.Nights(sim, d, HotelRules.Rooms(sim, b), i, HotelRules.Target(sim, b, i)), sales = nights * HotelRules.Rate(sim, d, i); // at the stars this rate leads to
                var o = new Outcome(sales, sales - nights * HotelRules.Supplies(sim, d));
                if (pick >= 0 && !o.Beats(best, goal)) continue;
                pick = i; best = o;
            }
            if (pick >= 0) b.Fee = Fixed.FromInt(pick);
        }

        /// <summary>The IT firm's desks from the next close: projects while what they bring, the client who may leave counted, is more than steady work.</summary>
        private static void Desks(Simulation sim, Business b, BusinessTypeDef t)
        {
            Fixed stays = Fixed.One - ItFirmRules.Chance(sim, t.It);
            b.It.NextProjects = Money.MulRate(t.It.ProjectPay, stays) > t.It.SteadyPay ? ItFirmRules.Desks(sim, b) : 0;
        }

        // ---- makers ----

        /// <summary>
        /// A bakery's or dairy's day: what the village shops and the trader buy of each good that earns, the best first for the goal, as far as the day's work goes;
        /// open into the evening when there is more to make and it pays. A good made into another (pav into rusk) counts the work of both.
        /// </summary>
        private static void Recipes(Simulation sim, Business b, BusinessTypeDef t, ManagerTarget goal)
        {
            long usual = Fill(sim, t, goal, BusinessRules.DayWork(sim, b, t.CloseHour - t.OpenHour), out long[] mix);
            long late = Fill(sim, t, goal, BusinessRules.DayWork(sim, b, Late(sim, t) - t.OpenHour), out long[] more);
            bool evening = late - usual > EveningCost(sim, b, t);
            Hours(sim, b, t, evening);
            if (evening) mix = more;
            foreach (int p in t.Products) b.Mix[p] = mix[p];
            if (t.TakesMilk) b.OwnPerDay = BusinessRules.MilkFor(t, b.Mix); // just what will be made, so none goes sour
            b.BuyFromMarket = true;
        }

        /// <summary>What a kilo of input worked into a product sells for, and what it leaves (coins): a maker's order of work, and its *Why?*.</summary>
        public static Fixed Sells(Simulation sim, BusinessTypeDef t, int product) { return MarketRules.Floor(sim, product).MulRatio(1000, WorkPerKg(t, product)); }
        public static Fixed Leaves(Simulation sim, BusinessTypeDef t, int product) { return (MarketRules.Floor(sim, product) - BusinessRules.UnitCost(sim, t, product)).MulRatio(1000, WorkPerKg(t, product)); }

        /// <summary>What puts one product before another for the goal, by <see cref="Outcome.Beats"/>'s measure.</summary>
        public static Fixed Worth(Simulation sim, BusinessTypeDef t, int product, ManagerTarget goal)
        {
            return goal == ManagerTarget.Growth ? Sells(sim, t, product) + Leaves(sim, t, product) : Leaves(sim, t, product);
        }

        /// <summary>The grams of inputs worked for a kilo of a product, those of a made input with them.</summary>
        private static long WorkPerKg(BusinessTypeDef t, int product)
        {
            RecipeDef r = BusinessRules.First(t, product);
            long n = r.InputGrams * 1000 / r.OutputGrams;
            foreach (KeyValuePair<int, long> kv in r.Inputs) if (t.Makes(kv.Key)) n += kv.Value * WorkPerKg(t, kv.Key) / r.OutputGrams;
            return System.Math.Max(1, n);
        }

        private static long Fill(Simulation sim, BusinessTypeDef t, ManagerTarget goal, long work, out long[] mix)
        {
            mix = new long[sim.Config.Game.Market.Goods.Count];
            var order = new List<int>(t.Products);
            order.Sort((x, y) => { int c = Worth(sim, t, y, goal).CompareTo(Worth(sim, t, x, goal)); return c != 0 ? c : x.CompareTo(y); });
            long left = 0;
            foreach (int p in order)
            {
                if (!BusinessRules.Pays(sim, t, p)) continue; // never at a loss
                long want = BusinessRules.ShopGramsPerDay(sim, t, p) + sim.Config.Game.Market.Region.TraderBuyPerDay(p), each = WorkPerKg(t, p);
                long q = System.Math.Min(want, (long)((System.Numerics.BigInteger)System.Math.Max(0, work) * 1000 / each));
                if (q <= 0) continue;
                work -= (long)((System.Numerics.BigInteger)q * each / 1000);
                left += MarketRules.Value(sim, p, q, MarketRules.Floor(sim, p) - BusinessRules.UnitCost(sim, t, p));
                mix[p] = q; // what goes out of the door: the pav baked into rusk is baked again by itself
            }
            return left;
        }

        /// <summary>The flour mill: its fee, whether to buy wheat for the spare hours, and whether the evening pays.</summary>
        private static void Mill(Simulation sim, Business b, BusinessTypeDef t, ManagerStyleDef style, ManagerTarget goal)
        {
            Fixed index = sim.State.Market.PriceIndex, power = t.PowerPerKg * index * BusinessRules.CostFactor(sim, b) * SolarRules.Rate(sim), flour = Fixed.Zero;
            long room = long.MaxValue; // the wheat whose atta and bran the trader takes in a day
            foreach (BusinessOutput o in t.Outputs)
            {
                flour += o.Yield * MarketRules.Floor(sim, o.Good);
                long yield = (o.Yield * Fixed.FromInt(1000)).RoundToLong();
                if (yield > 0) room = System.Math.Min(room, sim.Config.Game.Market.Region.TraderBuyPerDay(o.Good) * 1000 / yield);
            }
            Fixed margin = flour - BusinessRules.ImportPrice(sim, b, t.Input) - power;
            int hours = t.CloseHour - t.OpenHour;
            long rate = BusinessRules.Rate(sim, b, null), own = System.Math.Min(b.OwnPerDay, System.Math.Max(0, sim.State.Market.Stock[t.Input] - sim.State.Market.Offered[t.Input] - ContractRules.Held(sim, t.Input)));
            long wheat = own + (margin > Fixed.Zero ? System.Math.Max(0, room - own) : 0); // yours first, then the market's while it pays
            Outcome best = default(Outcome);
            bool any = false, evening = false;
            foreach (Fixed f in Prices(sim, style))
            {
                Fixed fee = t.Fee * f;
                long area = System.Math.Min(rate * hours, ShopRules.MillShare(sim, fee, b.Quality, b.Stars, b.TileId).MulRatio(BusinessRules.AreaGramsPerDay(sim), 1).FloorToLong());
                long day = System.Math.Min(wheat, rate * hours - area), more = System.Math.Min(wheat - day, rate * (Late(sim, t) - t.CloseHour));
                bool late = MarketRules.Value(sim, t.Input, more, margin) > EveningCost(sim, b, t);
                long ground = day + (late ? more : 0), fees = Money.Value(area, fee * index, 1000);
                var o = new Outcome(fees + MarketRules.Value(sim, t.Input, ground, flour), fees - Money.Value(area, power, 1000) + MarketRules.Value(sim, t.Input, ground, margin) - (late ? EveningCost(sim, b, t) : 0));
                if (any && !o.Beats(best, goal)) continue;
                any = true; best = o; b.Fee = fee; evening = late;
            }
            b.BuyFromMarket = margin > Fixed.Zero;
            Hours(sim, b, t, evening);
        }

        /// <summary>The kiln: into the evening when the trader takes more than a day fires and it pays.</summary>
        private static void Kiln(Simulation sim, Business b, BusinessTypeDef t)
        {
            if (!KilnRules.Fires(sim)) { Hours(sim, b, t, false); return; }
            long rate = KilnRules.PerHour(sim, b), more = System.Math.Min(rate * (Late(sim, t) - t.CloseHour), t.Kiln.TraderPerDay - rate * (t.CloseHour - t.OpenHour));
            Hours(sim, b, t, more > 0 && KilnRules.PaysFor(sim, t.Kiln, more) - KilnRules.FuelCost(sim, b, t.Kiln, more) > EveningCost(sim, b, t));
        }

        // ---- the larger mills ----

        /// <summary>The rice and oil mill: the split by what a kilo of each grain leaves (or sells for), its fee, and buying only while it pays.</summary>
        private static void MillTrade(Simulation sim, Business b, BusinessTypeDef t, ManagerStyleDef style, ManagerTarget goal)
        {
            Fixed fee = Fixed.Zero;
            foreach (Fixed f in Prices(sim, style)) if (f > fee && MillTradeRules.VillagersCome(sim, f)) fee = f; // they come or they don't: the most they still come for
            if (fee > Fixed.Zero) b.Fee = fee;
            b.Crewed.BuyOnlyIfPays = true;
            Outcome paddy = MillLineWorth(sim, b, t, 0), mustard = MillLineWorth(sim, b, t, 1);
            if (paddy.Left <= 0 && mustard.Left <= 0) return; // nothing pays today: the split waits
            int share = mustard.Beats(paddy, goal) ? 0 : 100;
            // The other line keeps what your own grain and a city's contract need of it.
            int keep = System.Math.Min(100, Kept(sim, b, t, share == 100 ? 1 : 0));
            b.Crewed.Share = share == 100 ? 100 - keep : keep;
        }

        /// <summary>What a kilo of a line's grain sells for and leaves, today.</summary>
        private static Outcome MillLineWorth(Simulation sim, Business b, BusinessTypeDef t, int line)
        {
            Fixed sells = Fixed.Zero;
            foreach (BusinessOutput o in t.MillTrade.Lines[line].Outputs) sells += o.Yield * MarketRules.RegionalPrice(sim, o.Good) * t.MillTrade.WholesaleShare;
            return new Outcome(Money.Value(1, sells, 1), Money.Value(1, MillTradeRules.MarginPerKg(sim, b, line), 1));
        }

        /// <summary>The share of the day (a hundredth, in the setting's steps of 25) a line needs for your own grain and for a contract on its good.</summary>
        private static int Kept(Simulation sim, Business b, BusinessTypeDef t, int line)
        {
            long need = MillTradeRules.YoursNow(sim, b, line), day = CrewRules.SizeOf(sim, b).Capacity;
            foreach (BusinessOutput o in t.MillTrade.Lines[line].Outputs)
            {
                long evening = ContractADay(sim, o.Good);
                if (evening > 0) need = System.Math.Max(need, (Fixed.FromInt((int)(evening / 1000)) / o.Yield).MulRatio(1000, 1).RoundToLong());
            }
            return need <= 0 || day <= 0 ? 0 : (int)System.Math.Min(100, (need * 4 + day - 1) / day * 25);
        }

        /// <summary>What a running contract still needs of a good each evening, grams.</summary>
        private static long ContractADay(Simulation sim, int good)
        {
            SeasonContract c = ExportRules.Def(sim) == null ? null : ExportRules.Running(sim, good);
            long left = c == null ? 0 : c.Amount - c.Delivered;
            return left <= 0 ? 0 : left / System.Math.Max(1, ExportRules.EveningsLeft(sim, ExportRules.SettleHour));
        }

        /// <summary>
        /// A food plant's or textile mill's lines: the best first for the goal until its day is full, each only while it pays. A line you send your own
        /// crop to, or whose good a city has a contract on, stays on. It counts from the next settlement, as your own switch does.
        /// </summary>
        private static void Lines(Simulation sim, Business b, BusinessTypeDef t, ManagerTarget goal)
        {
            PlantDef m = t.Plant;
            int size = b.Crewed == null ? 0 : b.Crewed.Size;
            long room = CrewRules.SizeOf(sim, b).Capacity;
            var worth = new Outcome[m.Lines.Count];
            var order = new List<int>();
            for (int i = 0; i < worth.Length; i++)
            {
                order.Add(i);
                worth[i] = new Outcome(Money.Value(1, PlantRules.Brings(sim, m, m.Lines[i]), 1), Money.Value(1, PlantRules.BestMargin(sim, t, i, b.Id), 1));
            }
            order.Sort((x, y) => worth[x].Beats(worth[y], goal) ? -1 : worth[y].Beats(worth[x], goal) ? 1 : x.CompareTo(y));
            foreach (int i in order)
            {
                bool yours = b.Plant.NextOwn[i] > 0 || ContractADay(sim, m.Lines[i].Output) > 0, pays = worth[i].Left > 0;
                b.Plant.NextOn[i] = yours || pays && room > 0;
                if (pays) room -= PlantRules.Valley(m.Lines[i], size);
            }
        }
    }
}
