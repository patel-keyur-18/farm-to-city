using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The mall (spec 051 §3.1 to §3.4, US-354, ADR 0363): you own the building, shopkeepers rent its units. The families' money for clothes and leisure and the hotel's
    /// guests' is shared among the shops by their weights; a supermarket and a food court bring a bigger crowd for a low fixed rent. Rents are for the season just gone, at the close.
    /// </summary>
    public static class MallRules
    {
        private const long Hour = 3600;

        public static MallDef Def(Simulation sim, Business b) { return BusinessRules.TypeOf(sim, b).Mall; }

        /// <summary>Your mall, open, or null.</summary>
        public static Business Of(Simulation sim) { return sim.State.Businesses?.Businesses.Find(b => b.Mall != null && b.Status == BusinessStatus.Open); }

        public static MallTradeDef Trade(Simulation sim, Business b, string id) { MallDef d = Def(sim, b); int i = d.IndexOf(id); return i < 0 ? null : d.Trades[i]; }

        // ---- the plot (§3.1) ----

        /// <summary>The town's two acres by the highway, kept for a mall.</summary>
        public static IReadOnlyList<int> Plot(Simulation sim)
        {
            var tiles = new List<int>();
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Kind == "mall_plot") tiles.Add(p.Tile);
            tiles.Sort();
            return tiles;
        }

        /// <summary>What the plot still needs before a mall can be built: the town's water and its grid.</summary>
        public static RejectReason Lacks(Simulation sim, BusinessTypeDef t)
        {
            IReadOnlyList<int> plot = Plot(sim);
            if (plot.Count == 0) return RejectReason.PlotNotReady;
            return LandUseRules.Missing(sim, sim.State.Land.Tiles[plot[0]].ParcelId, (PlotNeed)t.Needs) == PlotNeed.None ? RejectReason.None : RejectReason.PlotNotReady;
        }

        // ---- the units ----

        public static int Units(Simulation sim, Business b) { return (int)CrewRules.SizeOf(sim, b).Capacity; }

        /// <summary>Units let on a floor, the tenants still moving in with them.</summary>
        private static int Let(Simulation sim, Business b, bool upstairs)
        {
            int n = 0;
            foreach (MallTenant t in b.Mall.Tenants) if (t.Upstairs == upstairs) n += Trade(sim, b, t.Trade)?.Units ?? 1;
            return n;
        }

        public static int LetUnits(Simulation sim, Business b) { return Let(sim, b, false) + Let(sim, b, true); }

        public static int FreeOn(Simulation sim, Business b, bool upstairs)
        {
            int ground = Def(sim, b).GroundUnits;
            return (upstairs ? Units(sim, b) - ground : ground) - Let(sim, b, upstairs);
        }

        /// <summary>Whether the trade fits, and on which floor: the second floor first, so the ground floor stays free for a supermarket.</summary>
        public static bool Fits(Simulation sim, Business b, MallTradeDef t, out bool upstairs)
        {
            upstairs = !t.GroundOnly && FreeOn(sim, b, true) >= t.Units;
            return upstairs || FreeOn(sim, b, false) >= t.Units;
        }

        /// <summary>Town jobs its open shops give (spec 036 §3.7).</summary>
        public static int Jobs(Simulation sim)
        {
            Business b = Of(sim);
            if (b == null) return 0;
            int n = 0;
            foreach (MallTenant t in b.Mall.Tenants) if (t.Open) n += Trade(sim, b, t.Trade).Units;
            return n * Def(sim, b).JobsPerUnit;
        }

        // ---- the money and its sharing (§3.3) ----

        /// <summary>A season's money for the mall's shops: the part of families' clothing money no tailor stitches, of their leisure money, and what the hotel's guests spend.</summary>
        public static long MoneyFor(Simulation sim, MallDef d, long hotelNights)
        {
            CitizensState s = sim.State.Citizens;
            if (s == null) return 0;
            Fixed stitched = BazaarRules.On(sim, ShopKind.Tailor) ? BazaarRules.Def(sim, ShopKind.Tailor).Share : Fixed.Zero;
            Fixed clothing = (Fixed.One - stitched) * d.ClothingShare;
            long money = 0;
            foreach (Household x in s.Households) money += Money.MulRate(x.Clothing, clothing) + Money.MulRate(x.Leisure, d.LeisureShare);
            if (CohortRules.Joined(sim))
            {
                CohortRules.Budget o = CohortRules.BudgetOf(sim);
                money += (Money.MulRate(o.Clothing, clothing) + Money.MulRate(o.Leisure, d.LeisureShare)) * CohortRules.Households(sim);
            }
            return money + hotelNights * MarketRules.Indexed(sim, d.PerHotelNight);
        }

        private static long HotelNights(Simulation sim, bool season)
        {
            long n = 0;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Hotel != null && b.Status == BusinessStatus.Open) n += season ? b.Hotel.NightsSeason : b.Hotel.NightsYesterday * sim.Clock.DaysPerSeason;
            return n;
        }

        /// <summary>A usual season's money ahead (no festival), with the hotel's guests as yesterday.</summary>
        public static long MoneyAhead(Simulation sim, MallDef d) { return MoneyFor(sim, d, HotelNights(sim, false)); }

        /// <summary>How many visitors come against a mall of small shops alone; a big tenant here for part of the season brings its crowd for that part.</summary>
        public static Fixed Crowd(MallDef d, List<MallTradeDef> shops, bool festive, List<Fixed> parts = null)
        {
            Fixed f = Fixed.One;
            for (int i = 0; i < shops.Count; i++) f += parts == null ? shops[i].Crowd : shops[i].Crowd * parts[i];
            return festive ? f * d.FestivalCrowd : f;
        }

        /// <summary>Each shop's weight in the order given: its trade's, less for the second, third and later of one trade.</summary>
        public static List<Fixed> Weights(MallDef d, List<MallTradeDef> shops)
        {
            var list = new List<Fixed>();
            for (int i = 0; i < shops.Count; i++)
            {
                int before = 0;
                for (int j = 0; j < i; j++) if (shops[j] == shops[i]) before++;
                list.Add(shops[i].Weight * d.Repeats[System.Math.Min(before, d.Repeats.Count - 1)]);
            }
            return list;
        }

        /// <summary>
        /// Each shop's sales a season: money × crowd × its weight ÷ the more of all the weights and a full mall's. With <paramref name="parts"/> (the part of the
        /// season each trades) a shop sells, draws and competes for its part only.
        /// </summary>
        public static List<long> Sales(MallDef d, List<MallTradeDef> shops, long money, bool festive, List<Fixed> parts = null)
        {
            List<Fixed> weights = Weights(d, shops);
            if (parts != null) for (int i = 0; i < weights.Count; i++) weights[i] *= parts[i];
            Fixed sum = Fixed.Zero, crowd = Crowd(d, shops, festive, parts);
            foreach (Fixed w in weights) sum += w;
            if (sum < d.FullWeight) sum = d.FullWeight;
            return weights.ConvertAll(w => Money.MulRate(money, crowd * w / sum));
        }

        private static List<MallTradeDef> Shops(Simulation sim, Business b, bool openOnly)
        {
            var list = new List<MallTradeDef>();
            foreach (MallTenant t in b.Mall.Tenants) if (t.Open || !openOnly) list.Add(Trade(sim, b, t.Trade));
            return list;
        }

        /// <summary>What a tenant is expected to sell in a usual season, with everyone you have let to.</summary>
        public static long Expected(Simulation sim, Business b, MallTenant t)
        {
            MallDef d = Def(sim, b);
            return Sales(d, Shops(sim, b, false), MoneyAhead(sim, d), false)[b.Mall.Tenants.IndexOf(t)];
        }

        /// <summary>What one more shop of a trade would sell in a usual season.</summary>
        public static long ExpectedNew(Simulation sim, Business b, MallTradeDef t)
        {
            MallDef d = Def(sim, b);
            List<MallTradeDef> shops = Shops(sim, b, false);
            shops.Add(t);
            return Sales(d, shops, MoneyAhead(sim, d), false)[shops.Count - 1];
        }

        /// <summary>The rent a season for these sales: a big tenant's fixed rent, or the more of the smallest and the share.</summary>
        public static long Rent(Simulation sim, MallDef d, MallTradeDef t, long sales, long minimum)
        {
            return t.Anchor ? MarketRules.Indexed(sim, t.FixedRent) : System.Math.Max(minimum, Money.MulRate(sales, d.RentShare));
        }

        /// <summary>The rent one more shop of a trade would pay in a usual season.</summary>
        public static long RentNew(Simulation sim, Business b, MallTradeDef t) { return Rent(sim, Def(sim, b), t, t.Anchor ? 0 : ExpectedNew(sim, b, t), 0); }

        /// <summary>The rent a tenant will pay for a usual whole season.</summary>
        public static long RentAhead(Simulation sim, Business b, MallTenant t)
        {
            MallTradeDef d = Trade(sim, b, t.Trade);
            return Rent(sim, Def(sim, b), d, d.Anchor ? 0 : Expected(sim, b, t), t.Minimum);
        }

        private static long MinimumFor(Simulation sim, Business b, MallTenant t)
        {
            MallDef d = Def(sim, b);
            return Trade(sim, b, t.Trade).Anchor ? 0 : Money.MulRate(Expected(sim, b, t), d.RentShare * d.MinimumShare);
        }

        // ---- who asks (§3.2) ----

        /// <summary>A trade would take a unit here now: it fits, a big one is not here yet, and its rent reaches its smallest.</summary>
        public static bool WouldCome(Simulation sim, Business b, MallTradeDef t)
        {
            if (!Fits(sim, b, t, out _)) return false;
            if (t.Anchor) return !b.Mall.Tenants.Exists(x => x.Trade == t.Id);
            return RentNew(sim, b, t) >= MarketRules.Indexed(sim, t.SmallestRent);
        }

        /// <summary>Whether any trade would take a unit now.</summary>
        public static bool AnyWouldCome(Simulation sim, Business b)
        {
            foreach (MallTradeDef t in Def(sim, b).Trades) if (WouldCome(sim, b, t)) return true;
            return false;
        }

        /// <summary>A new list, seeded by the season it opens: big tenants first on the opening day, no trade twice before each has had its turn, no name twice.</summary>
        private static void Draw(Simulation sim, Business b, bool opening)
        {
            MallDef d = Def(sim, b);
            MallState s = b.Mall;
            long season = sim.Period;
            s.ListedAt = sim.State.Clock.SimTime;
            s.Asking.Clear();
            var able = new List<MallTradeDef>();
            foreach (MallTradeDef t in d.Trades) if (WouldCome(sim, b, t)) able.Add(t);
            if (able.Count == 0) return;
            ulong counter = 0;
            for (int i = able.Count - 1; i > 0; i--)
            {
                int j = (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Mall, (ulong)season, counter++), (ulong)(i + 1));
                MallTradeDef swap = able[i];
                able[i] = able[j];
                able[j] = swap;
            }
            if (opening) { List<MallTradeDef> small = able.FindAll(t => !t.Anchor); able = able.FindAll(t => t.Anchor); able.AddRange(small); }
            int want = opening ? d.OpeningNames : d.Names;
            for (int round = 0; s.Asking.Count < want && able.Count > 0; round++)
                foreach (MallTradeDef t in able.ToArray())
                {
                    if (s.Asking.Count == want) break;
                    if (round > 0 && t.Anchor) { able.Remove(t); continue; } // one of each big tenant
                    var free = new List<string>();
                    foreach (string n in t.Names) if (!s.Tenants.Exists(x => x.Name == n) && !s.Asking.Exists(x => x.Name == n)) free.Add(n);
                    if (free.Count == 0) { able.Remove(t); continue; }
                    s.Asking.Add(new MallName { Id = s.NextId++, Trade = t.Id, Name = free[(int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Mall, (ulong)season, counter++), (ulong)free.Count)] });
                }
        }

        internal static RejectReason LetTo(Simulation sim, long businessId, long nameId)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Mall == null || b.Status != BusinessStatus.Open) return RejectReason.UnknownBusiness;
            MallName n = b.Mall.Asking.Find(x => x.Id == nameId);
            if (n == null) return RejectReason.UnknownApplicant;
            MallTradeDef t = Trade(sim, b, n.Trade);
            if (t.Anchor && b.Mall.Tenants.Exists(x => x.Trade == t.Id)) return RejectReason.AlreadyHaveOne;
            if (!Fits(sim, b, t, out bool upstairs)) return RejectReason.NoRoom;
            b.Mall.Asking.Remove(n);
            b.Mall.Tenants.Add(new MallTenant { Id = n.Id, Trade = n.Trade, Name = n.Name, Upstairs = upstairs, OpensAt = sim.State.Clock.SimTime + Def(sim, b).MoveInHours * Hour });
            return RejectReason.None;
        }

        // ---- leases ----

        /// <summary>The lease ends with this season: the season you may answer in.</summary>
        public static bool LastSeason(Simulation sim, MallTenant t) { return t.Open && t.LeaseTo == sim.Period; }

        /// <summary>A shop in trouble for its seasons running leaves when its lease ends, whatever you answer.</summary>
        public static bool Leaving(Simulation sim, Business b, MallTenant t) { return t.Trouble >= Def(sim, b).TroubleSeasons; }

        internal static RejectReason Answer(Simulation sim, long businessId, long tenantId, bool renew)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Mall == null || b.Status != BusinessStatus.Open) return RejectReason.UnknownBusiness;
            MallTenant t = b.Mall.Tenants.Find(x => x.Id == tenantId);
            if (t == null) return RejectReason.UnknownTarget;
            if (!LastSeason(sim, t) || renew && Leaving(sim, b, t)) return RejectReason.InvalidArgument;
            t.Ending = !renew;
            t.Answered = true;
            return RejectReason.None;
        }

        // ---- the hour ----

        /// <summary>The power it needs works: the grid and the solar park (spec 049 §3.4).</summary>
        public static bool Lit(Simulation sim) { return PlantRules.Powered(sim) && SolarRules.Working(sim); }

        /// <summary>The hour just gone: the first list, new tenants opening, and the hours each shop traded with the lights on.</summary>
        internal static void Work(Simulation sim, Business b, BusinessTypeDef t, int hour)
        {
            MallState s = b.Mall;
            long now = sim.State.Clock.SimTime;
            if (s.ListedAt == 0) Draw(sim, b, true);
            else Turn(sim, b, sim.AccrualPeriod); // at a close the books go first: the season is still the one ending
            foreach (MallTenant x in s.Tenants)
            {
                if (x.Open || now < x.OpensAt) continue;
                x.Open = true;
                x.LeaseTo = sim.Period + Def(sim, b).LeaseSeasons; // what is left of this season comes with it
                x.Minimum = MinimumFor(sim, b, x);
                Stand(sim, b, x, true);
                sim.Emit(new TenantMovedIn(now, b.Id, x.Id, x.Name));
            }
            if (hour < t.OpenHour || hour >= t.CloseHour) return;
            s.Hours++;
            bool dark = !Lit(sim) || !BusinessRules.OpenAt(sim, b, hour);
            if (dark && !s.Dark) sim.Emit(new PlantIdle(now, b.Id));
            s.Dark = dark;
            if (!dark) foreach (MallTenant x in s.Tenants) if (x.Open) x.Hours++;
        }

        // ---- your own shops' customers (§3.4) ----

        // Its supermarket and food court stand among the town's shops for as long as they are open here.
        private static void Stand(Simulation sim, Business b, MallTenant t, bool here)
        {
            if (sim.State.Shops == null) return;
            foreach (ShopKind k in Trade(sim, b, t.Trade).Rivals)
                if (here) sim.State.Shops.InMall.Add(new Rival { Def = Rival.OfMall, Id = "mall_" + t.Trade, Kind = k, PriceFactor = Fixed.One, OpenedAt = sim.State.Clock.SimTime });
                else sim.State.Shops.InMall.RemoveAll(r => r.Id == "mall_" + t.Trade && r.Kind == k);
        }

        /// <summary>
        /// The part of a kind of shop's customers the mall takes from every shop of the kind alike, over the village's shop hours: what its tenants take now, or
        /// (<paramref name="if"/>) what a trade that sells the same would take once it is in.
        /// </summary>
        public static Fixed Takes(Simulation sim, ShopKind kind, bool @if)
        {
            Business b = Of(sim);
            if (b == null || sim.State.Shops == null || !@if && !sim.State.Shops.InMall.Exists(r => r.Kind == kind)) return Fixed.Zero;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b), meals = kind == ShopKind.Meals ? MealsRules.Type(sim) : null;
            int all = 0, both = 0;
            for (int h = 0; h < 24; h++)
            {
                if (meals != null ? !MealsRules.Sitting(meals, h) : h < ShopRules.Defs(sim).OpenHour || h >= ShopRules.Defs(sim).CloseHour) continue;
                all++;
                if (h >= t.OpenHour && h < t.CloseHour) both++;
            }
            return all == 0 ? Fixed.Zero : Def(sim, b).RivalShare.MulRatio(both, all);
        }

        /// <summary>What a shop of yours would earn less a season while the mall has a tenant that sells the same: its last season's sales less their goods, by the share taken. 0 with no season to go by.</summary>
        public static long Loss(Simulation sim, Business shop)
        {
            if (shop.Reports.Count == 0) return 0;
            BusinessReport r = shop.Reports[shop.Reports.Count - 1];
            long margin = -r.Balance(Account.Sales) - r.Balance(Account.CostOfGoodsSold);
            return margin <= 0 ? 0 : Money.MulRate(margin, Takes(sim, BusinessRules.TypeOf(sim, shop).Kind, true));
        }

        // ---- the season ahead ----

        /// <summary>The mall's trading hours still to come this season, the one that is running with them, for a shop that is open from <paramref name="opens"/>.</summary>
        private static long HoursLeft(Simulation sim, BusinessTypeDef t, long opens)
        {
            long n = 0, end = (sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason;
            long from = System.Math.Max(sim.State.Clock.SimTime / Hour, (opens + Hour - 1) / Hour - 1) * Hour; // an hour is counted when it ends
            for (long h = from; h < end; h += Hour)
            {
                int hour = (int)(h / Hour % 24);
                if (hour >= t.OpenHour && hour < t.CloseHour) n++;
            }
            return n;
        }

        /// <summary>The part of this season a tenant pays for if the lights stay on: the hours it has traded and those to come.</summary>
        public static Fixed Part(Simulation sim, Business b, MallTenant t)
        {
            BusinessTypeDef type = BusinessRules.TypeOf(sim, b);
            long season = (long)(type.CloseHour - type.OpenHour) * sim.Clock.DaysPerSeason, now = sim.State.Clock.SimTime;
            return Fixed.FromRatio(System.Math.Min(season, t.Hours + HoursLeft(sim, type, t.Open ? now : System.Math.Max(now, t.OpensAt))), season);
        }

        /// <summary>The rent a tenant will pay at this season's end: every shop here counts for the part of the season it trades.</summary>
        public static long RentThisSeason(Simulation sim, Business b, MallTenant t)
        {
            MallDef d = Def(sim, b);
            MallTradeDef trade = Trade(sim, b, t.Trade);
            Fixed part = Part(sim, b, t);
            if (trade.Anchor) return Money.MulRate(MarketRules.Indexed(sim, trade.FixedRent), part);
            return Rent(sim, d, trade, Sales(d, Shops(sim, b, false), MoneyAhead(sim, d), false, b.Mall.Tenants.ConvertAll(x => Part(sim, b, x)))[b.Mall.Tenants.IndexOf(t)], Money.MulRate(t.Minimum, part));
        }

        /// <summary>This season's costs as its books will show them, before tax: the guards and the land for its hours, repairs, wear and light.</summary>
        public static long CostsThisSeason(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            CrewSize s = CrewRules.SizeOf(sim, b);
            long season = (long)(t.CloseHour - t.OpenHour) * sim.Clock.DaysPerSeason;
            Fixed part = Fixed.FromRatio(System.Math.Min(season, b.Mall.Hours + HoursLeft(sim, t, sim.State.Clock.SimTime)), season);
            long run = Money.MulRate(s.Capacity * MarketRules.Indexed(sim, t.Mall.GuardsPerUnit) + MarketRules.Indexed(sim, t.Mall.PlotRent), part);
            return run + Money.MulRate(BusinessRules.Cost(sim, t, -1, b.Crewed.Size), t.RepairsShare) + b.Ledger.Balance(Account.Buildings) / t.BuildingLifeSeasons + b.Ledger.Balance(Account.Equipment) / t.EquipmentLifeSeasons
                + LightRules.Season(sim, b);
        }

        // ---- the close ----

        /// <summary>The season just gone: its shops' sales and rents, the guards, then leases that end and who asks for the empty units.</summary>
        internal static void AtClose(Simulation sim, Business b, long closing)
        {
            Settle(sim, b, closing);
            foreach (MallTenant t in b.Mall.Tenants)
            {
                if (!t.Open) continue;
                if (t.LeaseTo == closing && !Going(sim, b, t))
                {
                    t.LeaseTo += Def(sim, b).LeaseSeasons;
                    t.Minimum = MinimumFor(sim, b, t);
                    t.Answered = false;
                    t.Trouble = 0; // the new rent is set on what it sells now
                }
                else if (t.LeaseTo == closing + 1) sim.Emit(new LeaseEnding(sim.State.Clock.SimTime, b.Id, t.Id, t.Name));
            }
            Turn(sim, b, sim.Period);
        }

        /// <summary>
        /// The money for the hours traded so far: every shop's rent, the guards and the town's land. At each close, and when the mall is closed or sold partway,
        /// so a season's rents are never lost with it.
        /// </summary>
        internal static void Settle(Simulation sim, Business b, long period)
        {
            MallDef d = Def(sim, b);
            MallState s = b.Mall;
            Rents(sim, b, period, null);
            Fixed part = PartOf(sim, b, s.Hours);
            s.Hours = 0;
            Pay(sim, b, period, Account.HiredLabour, "ledger.mallGuards", Money.MulRate(Units(sim, b) * MarketRules.Indexed(sim, d.GuardsPerUnit), part));
            TreasuryRules.CreditPitchRent(sim, b.Id, Pay(sim, b, period, Account.Rent, "ledger.mallPlot", Money.MulRate(MarketRules.Indexed(sim, d.PlotRent), part)), period); // the town's land, the town's money
        }

        /// <summary>These hours of trading as a part of a whole season's.</summary>
        private static Fixed PartOf(Simulation sim, Business b, long hours)
        {
            BusinessTypeDef type = BusinessRules.TypeOf(sim, b);
            long season = (long)(type.CloseHour - type.OpenHour) * sim.Clock.DaysPerSeason;
            return Fixed.FromRatio(System.Math.Min(hours, season), season);
        }

        // What each shop sold in its hours, and its rent for them, into the mall's cash; for one shop alone when it leaves between closes.
        private static void Rents(Simulation sim, Business b, long period, MallTenant only)
        {
            MallDef d = Def(sim, b);
            MallState s = b.Mall;
            long now = sim.State.Clock.SimTime, rents = 0;
            bool festive = FestivalRules.On(sim) && FestivalRules.State(sim).FestivalSeason == (now - 1) / sim.Clock.SecondsPerSeason;
            long money = MoneyFor(sim, d, HotelNights(sim, period < sim.Period)); // partway through a season, the hotel's guests as yesterday
            if (only == null) { s.Festive = festive; s.Money = money; }
            List<MallTenant> open = s.Tenants.FindAll(x => x.Open);
            List<Fixed> parts = open.ConvertAll(x => PartOf(sim, b, x.Hours));
            List<long> sales = Sales(d, Shops(sim, b, true), money, festive, parts);
            for (int i = 0; i < open.Count; i++)
            {
                MallTenant t = open[i];
                if (only != null && t != only) continue;
                MallTradeDef trade = Trade(sim, b, t.Trade);
                t.SalesBefore = t.Sales;
                t.Sales = sales[i];
                t.Rent = trade.Anchor ? Money.MulRate(MarketRules.Indexed(sim, trade.FixedRent), parts[i]) : Rent(sim, d, trade, t.Sales, Money.MulRate(t.Minimum, parts[i]));
                // A lease's last season no longer decides whether it stays: that was told when the season began.
                if (!trade.Anchor && t.Hours > 0 && t.LeaseTo > period) t.Trouble = t.Rent > Money.MulRate(t.Sales, d.TroubleShare) ? t.Trouble + 1 : 0;
                t.Hours = 0;
                rents += t.Rent;
            }
            if (rents > 0) b.Ledger.Post(now, period, "ledger.mallRents", "business:" + b.Id, new Posting(Account.Cash, rents), new Posting(Account.Sales, -rents));
        }

        // From its cash, then its overdraft; what neither reaches goes unpaid.
        private static long Pay(Simulation sim, Business b, long closing, Account account, string key, long amount)
        {
            BusinessBooks.Draw(sim, b, amount, closing);
            amount = System.Math.Min(amount, b.Ledger.Cash);
            if (amount <= 0) return 0;
            b.Ledger.Post(sim.State.Clock.SimTime, closing, key, "business:" + b.Id, new Posting(account, amount), new Posting(Account.Cash, -amount));
            return amount;
        }

        /// <summary>It goes when its lease ends: you let it go, or it can't carry its rent.</summary>
        private static bool Going(Simulation sim, Business b, MallTenant t) { return t.Ending || Leaving(sim, b, t); }

        /// <summary>
        /// What a season's end changes: the shops whose lease ran out leave, and other shopkeepers ask. It waits while you are away and lands when you are back
        /// (<see cref="OnReturn"/>), so sleeping through a close loses nothing and your answers count (spec 051 §3.2). A list younger than a day waits until it is one.
        /// </summary>
        private static void Turn(Simulation sim, Business b, long season)
        {
            if (sim.State.Clock.IsAway) return;
            MallState s = b.Mall;
            long now = sim.State.Clock.SimTime;
            foreach (MallTenant t in s.Tenants.ToArray())
            {
                if (!t.Open || t.LeaseTo >= season) continue;
                if (t.Hours > 0) Rents(sim, b, sim.Period, t); // it traded on until you were back, and pays for it
                s.Tenants.Remove(t);
                Stand(sim, b, t, false);
                sim.Emit(new TenantLeft(now, b.Id, t.Id, t.Name, !t.Ending));
            }
            if (s.ListedAt / sim.Clock.SecondsPerSeason < season && now - s.ListedAt >= 24 * Hour) Draw(sim, b, false);
        }

        /// <summary>Back from an away advance: what the season's end was waiting to change.</summary>
        internal static void OnReturn(Simulation sim)
        {
            Business b = Of(sim);
            if (b != null && b.Mall.ListedAt > 0) Turn(sim, b, sim.Period);
        }

        /// <summary>The second floor opens: with nobody left on the list, others ask at once.</summary>
        internal static void FloorOpened(Simulation sim, Business b) { if (b.Mall.Asking.Count == 0) Draw(sim, b, false); }

        /// <summary>The building goes: nobody is left to rent from you.</summary>
        internal static void Gone(Simulation sim) { sim.State.Shops?.InMall.Clear(); }

        // ---- the plan ----

        /// <summary>The tenants a size could hold today that pay best: the two big ones, then small shops while their rent reaches their smallest.</summary>
        public static List<MallTradeDef> Best(Simulation sim, MallDef d, int units)
        {
            var shops = new List<MallTradeDef>();
            foreach (MallTradeDef t in d.Trades) if (t.Anchor && units >= t.Units) { shops.Add(t); units -= t.Units; }
            long money = MoneyAhead(sim, d);
            while (units > 0)
            {
                MallTradeDef best = null;
                long most = 0;
                foreach (MallTradeDef t in d.Trades)
                {
                    if (t.Anchor) continue;
                    var with = new List<MallTradeDef>(shops) { t };
                    if (shops.FindAll(x => x == t).Count >= t.Names.Count) continue;
                    long rent = Money.MulRate(Sales(d, with, money, false)[with.Count - 1], d.RentShare);
                    if (rent >= MarketRules.Indexed(sim, t.SmallestRent) && rent > most) { best = t; most = rent; }
                }
                if (best == null) break;
                shops.Add(best);
                units -= best.Units;
            }
            return shops;
        }

        /// <summary>A season with those tenants in (§3.1): their rents against the guards, repairs, wear and interest.</summary>
        public static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, long loan, int size)
        {
            MallDef d = t.Mall;
            CrewSize s = t.Crew.Sizes[size];
            List<MallTradeDef> shops = Best(sim, d, (int)s.Capacity);
            List<long> sales = Sales(d, shops, MoneyAhead(sim, d), false);
            long rents = 0, units = 0;
            for (int i = 0; i < shops.Count; i++) { rents += Rent(sim, d, shops[i], sales[i], 0); units += shops[i].Units; }
            long guards = s.Capacity * MarketRules.Indexed(sim, d.GuardsPerUnit), cost = BusinessRules.Cost(sim, t, -1, size), repairs = Money.MulRate(cost, t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long plot = MarketRules.Indexed(sim, d.PlotRent), costs = plot + guards + repairs + depreciation + interest;
            return new BusinessRules.Projection
            {
                OwnGrams = units, Sales = rents, Wage = guards, Rent = plot, Repairs = repairs, Depreciation = depreciation, Interest = interest, Loan = loan,
                Revenue = rents, Costs = costs, Profit = rents - costs, Cost = cost, CashNeeded = cost,
            };
        }
    }
}
