using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Town;

namespace Tools.Balancer
{
    /// <summary>What a founder does with his money once the town is a City (US-358, ADR 0364, 0370): one of the City's businesses, shares, all of it, or nothing new.</summary>
    [Flags]
    public enum CityWay
    {
        None = 0, Mill = 1, Mall = 2, It = 4, Export = 8, Shares = 16,

        /// <summary>The export house sells what a mill makes, so it comes with one.</summary>
        Trade = Mill | Export,
        All = Mill | Mall | It | Export | Shares,

        /// <summary>A mayor who has the town's waste collected and its sewage cleaned.</summary>
        Green = 32,

        /// <summary>A farmer who goes on farming: fields bought for orchards.</summary>
        Farm = 64,

        /// <summary>A shopkeeper: every small shop, two to an acre of his own by a road near the homes, and the restaurant, each with as many workers as its page advises (ADR 0387).</summary>
        Shops = 128,
    }

    /// <summary>Tricks played over time (US-358 T4), each on top of owning everything: none may leave him richer than playing straight.</summary>
    public enum CityTrick
    {
        None,

        /// <summary>The risky companies' shares are sold the evening before each season ends, when trouble strikes, and bought back the next morning; what fell most is bought first. (News: <c>GateTests.ShareTargets</c>.)</summary>
        Shares,

        /// <summary>Every contract is ended once it has run a season, and the next offer signed.</summary>
        Contracts,

        /// <summary>Each of his nine main kinds of business (the City's mill, mall and IT firm, and the Town's six) is put up for sale once it has a year's books, and founded again as soon as he may.</summary>
        Resell,

    }

    /// <summary>
    /// The City bot that goes on as an owner. It pays with its own cash and keeps a season's reserve; the mill stands on a leased estate plot and grows its own cotton in the Monsoon; the mall
    /// lets each unit to whoever would pay most; the IT firm hires others while graduates are few; the export house signs every offer; shares are bought in all six companies as far as the
    /// limits go. Each business is run as the Town bot runs its crews (a head hired, wages left in, profit taken, enlarged when it pays).
    /// </summary>
    public class CityOwnerBot : CityBot
    {
        private const long Keep = 1_50_000 * Money.Coin;

        public CityWay Way { get; set; }

        public CityTrick Trick { get; set; }

        public override string Name { get { return "city-" + Way.ToString().ToLowerInvariant(); } }

        private bool Has(CityWay w) { return (Way & w) != 0; }

        /// <summary>How often he played his trick: a check that never plays it checks nothing.</summary>
        public int Tricks { get; private set; }

        /// <summary>The title he goes for when several are his to choose from; the first of the list when it is not among them.</summary>
        private string Wants { get { return Has(CityWay.Export) ? "trade" : Has(CityWay.Mill) ? "weavers" : Has(CityWay.Green) ? "green" : Has(CityWay.Farm) ? "farms" : "learning"; } }

        /// <summary>The same founder at this moment, to go another way from here: the bot's own notes are copied, as its town is.</summary>
        public CityOwnerBot Fork(CityWay way, CityTrick trick = CityTrick.None)
        {
            var b = (CityOwnerBot)MemberwiseClone();
            for (Type at = GetType(); at != typeof(object); at = at.BaseType)
                foreach (FieldInfo f in at.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (f.GetValue(this) is ICollection c && !(c is Array)) f.SetValue(b, Activator.CreateInstance(f.FieldType, c));
            b.Way = way;
            b.Trick = trick;
            return b;
        }

        protected override string CropFor(Simulation sim, int season) { return season == 2 && Has(CityWay.Mill) && Standing(sim, "textile_mill") != null ? "cotton" : base.CropFor(sim, season); }

        protected override string AcreCrop(Simulation sim, int tile, string planned) { return planned == "rice" && Has(CityWay.Mill) && Standing(sim, "textile_mill") != null ? "cotton" : base.AcreCrop(sim, tile, planned); }

        /// <summary>Its own cotton is the mill's.</summary>
        protected override long Kept(Simulation sim, int good) { return Has(CityWay.Mill) && sim.Config.Game.Market.Goods[good].Id == "cotton" && Standing(sim, "textile_mill") != null ? long.MaxValue / 4 : base.Kept(sim, good); }

        public override void Play(Simulation sim, long t)
        {
            base.Play(sim, t);
            // The Town bot leaves its shops and crews alone from the Town on: a rice mill with no head pays its crew for nothing (about 4 lakh a season).
            if (sim.State.Township != null && TownshipRules.TownReached(sim))
                foreach (string id in TownKinds)
                    if (Standing(sim, id) is Business own) { if (own.Crewed != null) Run(sim, t, own); else Manage(sim, t, own); }
            if (Way == CityWay.None || !TownshipRules.CityReached(sim)) return;
            List<TitleEarned> earned = TitleRules.State(sim).Choice;
            if (earned.Count > 0) Ok(sim, new ChooseTitle(t, (earned.Find(x => x.Id == Wants) ?? earned[0]).Id));
            if (Has(CityWay.Mill)) Own(sim, t, "textile_mill", 2);
            if (Has(CityWay.Export)) { Own(sim, t, "export_house", 0); foreach (TradeOffer o in (ExportRules.State(sim)?.Offers ?? new List<TradeOffer>()).ToList()) Ok(sim, new SignContract(t, o.Good)); }
            if (Has(CityWay.It)) Own(sim, t, "it_firm", 1);
            if (Has(CityWay.Mall)) { Own(sim, t, "mall", 1); Let(sim, t); }
            bool justClosed = t % sim.Clock.SecondsPerSeason < 7200;
            if (Has(CityWay.Green) && t % 86_400 / 3600 == 9) foreach (string work in new[] { "collection_post", "sewage_plant", "recycling_centre" }) Ok(sim, new CommissionWorks(t, work));
            if (Has(CityWay.Farm)) Orchards(sim, t);
            if (Has(CityWay.Shops)) Shopkeeper(sim, t);
            if (Trick == CityTrick.Shares && (t + 3600) % sim.Clock.SecondsPerSeason < 3600)
                foreach (CompanyState c in ShareRules.State(sim).Companies.ToList())
                    if (c.Shares > 0 && c.Status == CompanyStatus.Trading && sim.Config.Game.Shares.Companies[sim.Config.Game.Shares.IndexOf(c.Id)].CanFail && Ok(sim, new SellShares(t, c.Id, c.Shares))) Tricks++;
            if (Trick == CityTrick.Contracts && justClosed)
                foreach (SeasonContract c in (ExportRules.State(sim)?.Contracts ?? new List<SeasonContract>()).ToList()) if (c.From < sim.Period && Ok(sim, new EndContract(t, c.Good))) Tricks++;
            if (Trick == CityTrick.Resell) Resell(sim, t);
            if (Has(CityWay.Shares) && t % 86_400 / 3600 == 10) Buy(sim, t);
        }

        private static readonly string[] ShopKinds = { "restaurant", "tea_stall", "sweet_shop", "veg_stall", "kirana", "tailor", "carpenter" };

        /// <summary>One of each shop, on the free pitch or the acre of his where a season would leave most, one more a day; an empty field nearest the homes is set for shops when none is left.</summary>
        private void Shopkeeper(Simulation sim, long t)
        {
            foreach (string id in ShopKinds) if (!TownKinds.Contains(id) && Standing(sim, id) is Business own) Manage(sim, t, own); // the Town's are managed already
            if (t % 86_400 / 3600 != 9) return;
            MapDef map = sim.Config.Game.Map;
            foreach (string id in ShopKinds)
            {
                if (Standing(sim, id) != null) continue;
                int type = BusinessRules.Defs(sim).IndexOfType(id), best = -1, pitch = ShopRules.FreePitch(sim);
                BusinessTypeDef d = BusinessRules.Defs(sim).Types[type];
                long most = pitch < 0 ? long.MinValue : BusinessRules.Project(sim, d, false, 0, d.Fee, 0, pitch).Profit;
                foreach (Tile x in sim.State.Land.Tiles)
                {
                    if (x.Terrain != Terrain.Farm || !sim.State.Land.Parcels[x.ParcelId].Owned || BusinessRules.Place(sim, x.Id, d) != RejectReason.None || LandUseRules.CanFound(sim, d, x.Id) != RejectReason.None) continue;
                    long profit = BusinessRules.Project(sim, d, false, 0, d.Fee, 0, -1, x.Id).Profit;
                    if (profit > most) { most = profit; best = x.Id; }
                }
                if (best < 0 && pitch < 0) { SetForShops(sim, t, map); return; }
                long need = BusinessRules.Project(sim, d, false, 0, d.Fee, 0, best >= 0 ? -1 : pitch, best).CashNeeded;
                if (sim.State.Ledger.Cash >= need + Keep) Ok(sim, new FoundBusiness(t, id, Math.Max(0, best), need, false, null, best >= 0 ? -1 : pitch));
                return;
            }
        }

        private static void SetForShops(Simulation sim, long t, MapDef map)
        {
            int centre = ShopRules.TownCentre(sim);
            foreach (Tile x in sim.State.Land.Tiles.OrderBy(x => ShopRules.Between(sim, centre, x.Id)).ThenBy(x => x.Id))
            {
                Parcel p = sim.State.Land.Parcels[x.ParcelId];
                if (x.Terrain == Terrain.Farm && p.Owned && !p.Protected && BusinessRules.Place(sim, x.Id) == RejectReason.None && Ok(sim, new ZoneParcel(t, map.Parcels[p.Id].Id, Zone.Commercial))) return;
            }
        }

        private readonly List<int> _orchards = new List<int>();

        /// <summary>Up to twelve acres of orchards on land bought for them, bananas, papayas, guavas and mangoes in turn: what store and trader take each hour, the rest sold on the trees at night.</summary>
        private void Orchards(Simulation sim, long t)
        {
            long hour = t % 86_400 / 3600;
            MapDef map = sim.Config.Game.Map;
            foreach (int tile in _orchards)
            {
                Ok(sim, new PickOrchard(t, tile, Overflow.SellRestToTrader));
                if (hour == 21) Ok(sim, new SellOrchardOnTrees(t, tile));
            }
            if (hour != 9 || _orchards.Count >= 12) return;
            string[] trees = { "banana", "mango", "guava", "papaya" };
            foreach (Parcel p in sim.State.Land.Parcels)
                if (p.Owned && !p.Protected && !map.Parcels[p.Id].Estate)
                    foreach (int tile in map.Parcels[p.Id].Tiles)
                        if (_orchards.Count < 12 && !_orchards.Contains(tile) && sim.State.Farm.CropOn(tile) == null && Ok(sim, new PlantOrchard(t, tile, trees[_orchards.Count % trees.Length]))) _orchards.Add(tile);
            if (_orchards.Count < 12 && sim.State.Ledger.Cash > 5_00_000 * Money.Coin)
                foreach (Parcel p in sim.State.Land.Parcels)
                    if (!p.Owned && !map.Parcels[p.Id].Estate && map.Parcels[p.Id].Tiles.All(x => map.Tiles[x].Terrain == Terrain.Farm) && Ok(sim, new BuyParcel(t, map.Parcels[p.Id].Id))) break;
        }

        private static readonly string[] TownKinds = { "rice_oil_mill", "construction_firm", "bakery", "dairy", "kirana", "sweet_shop" };

        /// <summary>His nine main kinds (<see cref="CityTrick.Resell"/>): put up once it has a year's books, and founded again as soon as he may.</summary>
        private void Resell(Simulation sim, long t)
        {
            long hour = t % 86_400 / 3600;
            foreach (string id in TownKinds.Concat(new[] { "textile_mill", "mall", "it_firm" }))
            {
                Business b = Standing(sim, id);
                if (hour == 13 && b != null && b.Status == BusinessStatus.Open && !b.Listed && b.Reports.Count >= ClockDef.SeasonsPerYear) Ok(sim, new ListBusiness(t, b.Id, false));
                if (hour == 9 && b == null && TownKinds.Contains(id)) Open(sim, t, BusinessRules.Defs(sim).Types.First(x => x.Id == id));
            }
        }

        /// <summary>Founded at the biggest size his cash can carry (never more than <paramref name="most"/>), then run.</summary>
        private void Own(Simulation sim, long t, string id, int most)
        {
            Business b = Standing(sim, id);
            if (b != null) { if (b.Crewed != null) Run(sim, t, b); else Manage(sim, t, b); return; }
            if (t % 86_400 / 3600 != 9) return;
            Found(sim, t, id, most);
        }

        private static void Found(Simulation sim, long t, string id, int most)
        {
            BusinessTypeDef type = BusinessRules.Defs(sim).Types.First(x => x.Id == id);
            int tile = id == "textile_mill" ? Plot(sim, t, type) : -1;
            if (id == "textile_mill" && tile < 0) return;
            for (int size = type.Crew == null ? 0 : Math.Min(most, type.Crew.Sizes.Count - 1); size >= 0; size--)
            {
                long need = BusinessRules.Projected(sim, type, false, BusinessRules.DefaultOwnPerDay(sim, type), type.Fee, 0, null, -1, tile, size).CashNeeded;
                if (sim.State.Ledger.Cash >= need + Keep && Ok(sim, new FoundBusiness(t, id, tile, need, false, null, -1, size))) return;
            }
        }

        /// <summary>An estate plot of his that can take it, leased first if he has none.</summary>
        internal static int Plot(Simulation sim, long t, BusinessTypeDef type)
        {
            MapDef map = sim.Config.Game.Map;
            foreach (bool lease in new[] { false, true })
                foreach (Parcel p in sim.State.Land.Parcels)
                {
                    ParcelDef d = map.Parcels[p.Id];
                    if (!d.Estate || (lease && !Ok(sim, new LeaseEstatePlot(t, d.Id)))) continue;
                    foreach (int tile in d.Tiles)
                        if (BusinessRules.Place(sim, tile) == RejectReason.None && LandUseRules.CanFound(sim, type, tile) == RejectReason.None) return tile;
                }
            return -1;
        }

        private static void Let(Simulation sim, long t)
        {
            Business b = MallRules.Of(sim);
            if (b == null) return;
            foreach (MallName n in b.Mall.Asking.OrderByDescending(n => MallRules.RentNew(sim, b, MallRules.Trade(sim, b, n.Trade))).ThenBy(n => n.Id).ToList()) Ok(sim, new LetUnit(t, b.Id, n.Id));
        }

        private static void Buy(Simulation sim, long t)
        {
            foreach (CompanyState c in ShareRules.State(sim).Companies.OrderBy(x => (double)x.NewsMove).ToList())
            {
                if (c.Status != CompanyStatus.Trading) continue;
                long n = ShareRules.For(sim, c, Math.Min(ShareRules.Room(sim, c), sim.State.Ledger.Cash - Keep));
                if (n > 0) Ok(sim, new BuyShares(t, c.Id, n));
            }
        }
    }

    public static partial class Gate
    {
        /// <summary>One town gone each way from the day it became a City: by way, what is measured at each close after it.</summary>
        public sealed class WayRow
        {
            public ulong Seed;
            public double CityDay = double.NaN;

            /// <summary>By way: net worth in first-year coins at every close after the City's day, and the town's happiness; the City's title after each.</summary>
            public Dictionary<CityWay, List<double>> Worth = new Dictionary<CityWay, List<double>>();
            public Dictionary<CityWay, List<string>> Title = new Dictionary<CityWay, List<string>>();
            /// <summary>By way: the share of good-hours a price stood at its rail (ADR 0016's bounded prices), and the closes his cash or the town's was below zero.</summary>
            public Dictionary<CityWay, double> Rail = new Dictionary<CityWay, double>();
            public Dictionary<CityWay, int> Broke = new Dictionary<CityWay, int>();
            /// <summary>By way: the roads jammed at the end, with his lorries on them (US-328).</summary>
            public Dictionary<CityWay, int> Jammed = new Dictionary<CityWay, int>();

            /// <summary>By way: the businesses he sold, and how often he played his trick.</summary>
            public Dictionary<CityWay, int> Tricks = new Dictionary<CityWay, int>();
            public Dictionary<CityWay, int> Sales = new Dictionary<CityWay, int>();
        }

        /// <summary>
        /// ADR 0016's rule past the City (US-358): the same town, the same day, taken on by the same founder each way for <paramref name="seasons"/> seasons. The town up to its City's day is
        /// played once, so the ways differ in nothing but what he does with his money.
        /// </summary>
        public static List<WayRow> Ways(SimConfig config, int first, int seeds, int seasons, params CityWay[] ways) { return Ways(config, first, seeds, seasons, ways.Select(w => (w, CityTrick.None)).ToArray()); }

        /// <summary>The same with tricks: a row's keys are then the way, and each trick as the value past the ways (<see cref="KeyOf"/>).</summary>
        public static CityWay KeyOf(CityTrick trick) { return (CityWay)(1000 + (int)trick); }

        public static List<WayRow> Ways(SimConfig config, int first, int seeds, int seasons, params (CityWay way, CityTrick trick)[] plays)
        {
            var rows = new WayRow[seeds];
            Runs.Each(seeds, i =>
            {
                var row = rows[i] = new WayRow { Seed = (ulong)(first + i) };
                var bot = new CityOwnerBot();
                Simulation town = Economy.Begin(config, bot, row.Seed);
                Economy.Play(town, bot, 140 * town.Clock.SecondsPerSeason, null, TownshipRules.CityReached);
                if (!TownshipRules.CityReached(town)) return;
                row.CityDay = town.State.Clock.SimTime / 86400.0;
                foreach ((CityWay go, CityTrick trick) in plays)
                {
                    CityWay way = trick == CityTrick.None ? go : KeyOf(trick);
                    Simulation sim = Simulation.FromState(config, town.State.Clone());
                    var worth = row.Worth[way] = new List<double>();
                    var title = row.Title[way] = new List<string>();
                    long period = sim.Period, hits = Rails(sim, out long hours);
                    CityOwnerBot he = bot.Fork(go, trick);
                    int broke = 0;
                    Economy.Play(sim, he, (sim.Period + seasons + 1) * sim.Clock.SecondsPerSeason, s =>
                    {
                        if (s.Period == period) return;
                        period = s.Period;
                        worth.Add(Reporting.NetWorth(s).Total / (double)Money.Coin / ((double)s.State.Market.PriceIndex.Raw / (1L << Sim.Core.Maths.Fixed.FractionBits)));
                        if (s.State.Ledger.Cash < 0 || s.State.Treasury.Cash < 0) broke++;
                        title.Add(TitleRules.State(s).Choice.Count > 0 ? TitleRules.State(s).Choice[0].Id : TitleRules.State(s).Held);
                    });
                    hits = Rails(sim, out long after) - hits;
                    row.Rail[way] = (double)hits / Math.Max(1, after - hours);
                    row.Broke[way] = broke;
                    row.Tricks[way] = he.Tricks;
                    row.Jammed[way] = Roads(sim).Count(road => TrafficRules.Step(sim, road) == TrafficRules.Jammed);
                    row.Sales[way] = (int)(sim.State.Township.Exit.NextSaleId - town.State.Township.Exit.NextSaleId);
                }
            });
            return rows.ToList();
        }

        private static long Rails(Simulation sim, out long hours)
        {
            long hits = 0;
            hours = 0;
            var goods = sim.Config.Game.Market.Goods;
            for (int g = 0; g < goods.Count; g++)
                if (goods[g].Kind == GoodKind.Produce) { hits += sim.State.Market.RailHitsOf(g); hours += sim.State.Market.MarketHours; }
            return hits;
        }
    }
}
