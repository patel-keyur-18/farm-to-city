using System;
using System.Collections.Generic;
using System.Linq;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Town;

namespace Tools.Balancer
{
    /// <summary>
    /// US-104 (spec 036 §3.8, ADR 0264 to 0267, AC-17): the competent founder going for the Town after the Township. The gate asks for 350 residents,
    /// the secondary school, 35 jobs in town and two closes in surplus. So the bot, on top of the Township bot (the builders grow the town): founds more
    /// shops, a construction firm and a rice mill, enlarges the two as its cash allows, and commissions the school as soon as the treasury can pay its
    /// share. It otherwise leaves the town's money alone. The saver variant borrows nothing.
    /// </summary>
    public class TownBot : TownshipBot
    {
        private static readonly string[] Shops = { "kirana", "sweet_shop", "bakery", "dairy" };
        private static readonly string[] Crews = { "construction_firm", "rice_oil_mill" };

        private readonly bool _stations;

        public TownBot(bool saver = false, bool stations = false) : base(saver) { _stations = stations; }

        public override string Name { get { return Saver ? "town-saver" : "town"; } }

        public override void Play(Simulation sim, long t)
        {
            base.Play(sim, t);
            if (sim.State.Township == null || !TownshipRules.Reached(sim)) return;
            Petitions(sim, t);
            if (FavourSelf) Favour(sim, t);
            // The player opens the count and the scandal when they come (they open by themselves in the game, ADR 0253): at noon.
            if (t % 86_400 / 3600 == 12) { sim.Execute(new SeeCount(t)); sim.Execute(new SeeScandal(t)); }
            if (TownshipRules.TownReached(sim)) { Enlarge(sim, t); if (_stations) Stations(sim, t); return; }
            School(sim, t);
            foreach (string id in Shops) { Business b = Standing(sim, id); if (b != null) Manage(sim, t, b); }
            foreach (string id in Crews) { Business b = Standing(sim, id); if (b != null) Run(sim, t, b); }
            if (t % 86_400 / 3600 == 9) Found(sim, t); // one new business a day at most
        }

        /// <summary>Once a day, the fullest public building that is too small gets its next size, when the town can pay for it and still pay its next close (US-346, spec 047 §3.5).</summary>
        private static void Enlarge(Simulation sim, long t)
        {
            if (t % 86_400 / 3600 != 11) return;
            foreach (int b in EnlargeRules.Crowded(sim))
            {
                if (!EnlargeRules.TooSmall(sim, b) || EnlargeRules.Underway(sim, b)) continue;
                string work = EnlargeRules.Next(sim, b);
                if (sim.State.Treasury.Cash >= TreasuryRules.WorkCost(sim, work) + TreasuryRules.Forecast(sim).Due) Ok(sim, new CommissionWorks(t, work));
                return;
            }
        }

        /// <summary>
        /// What an average player does with the town's petitions (US-331): the community hall is built, staffed and promised, because building it meets it;
        /// everything else is declined, which costs far less than a broken promise (spec 026 §3.2). Ignoring every petition lost 7 polls of 8; the hall built and the rest unanswered lost none (ADR 0311).
        /// </summary>
        private static void Petitions(Simulation sim, long t)
        {
            if (t % 86_400 / 3600 != 10) return;
            var life = TownLifeRules.State(sim);
            if (life == null) return;
            foreach (TownPetition p in life.Petitions.ToList())
            {
                if (p.Status != PetitionStatus.Open) continue;
                if (p.Topic == PetitionDef.Hall && (CivicRules.Built(sim, CivicDef.Hall) || Ok(sim, new CommissionWorks(t, CivicRules.Def(sim, CivicDef.Hall).Work)))) Ok(sim, new AnswerPetition(t, p.Id, 4));
                else if (p.Topic != PetitionDef.Hall) Ok(sim, new AnswerPetition(t, p.Id, 0));
            }
            if (CivicRules.CanPost(sim, CivicDef.Hall) == RejectReason.None) Ok(sim, new PostCivicJob(t, CivicDef.Hall));
        }

        /// <summary>Spec 041 §9: favour yourself. Once a day your own fields beside the plan go into it, and every work or road that lifts your own land is let to your own firm.</summary>
        public bool FavourSelf { get; set; }

        /// <summary>How often favouring took: your own land widened into the plan, and works or roads tendered to your firm.</summary>
        public int Widened { get; private set; }

        public int Tendered { get; private set; }

        private void Favour(Simulation sim, long t)
        {
            if (t % 86_400 / 3600 != 11) return;
            MapDef map = sim.Config.Game.Map;
            foreach (Parcel p in sim.State.Land.Parcels)
                if (p.Owned && LandUseRules.CanWiden(sim, p.Id) == RejectReason.None && Ok(sim, new WidenTownPlan(t, map.Parcels[p.Id].Id))) Widened++;
            foreach (TownWorkDef w in sim.Config.Game.Treasury.Works)
                if (ConflictRules.WorkPoints(sim, w.Id) > 0 && Ok(sim, new CommissionWorks(t, w.Id, tender: 85))) Tendered++;
            for (int road = 0; road < 6; road++) if (Ok(sim, new PaveRoad(t, road, false, 0, 85))) Tendered++;
        }

        protected static Business Standing(Simulation sim, string id)
        {
            return sim.State.Businesses?.Businesses.Find(b => b.Status != BusinessStatus.Closed && BusinessRules.TypeOf(sim, b).Id == id);
        }

        /// <summary>The first employer missing that can be opened now, cheapest jobs first: the firm, then the shops, then the mill.</summary>
        private void Found(Simulation sim, long t)
        {
            foreach (string id in new[] { "construction_firm" }.Concat(Shops).Concat(new[] { "rice_oil_mill" }))
                if (Standing(sim, id) == null && Open(sim, t, BusinessRules.Defs(sim).Types.First(x => x.Id == id))) return;
        }

        protected bool Open(Simulation sim, long t, BusinessTypeDef type)
        {
            if (type.IsShop && ShopRules.FreePitch(sim) >= 0)
            {
                int pitch = ShopRules.FreePitch(sim);
                long cash = BusinessRules.Projected(sim, type, false, BusinessRules.DefaultOwnPerDay(sim, type), type.Fee, 0, null, pitch).CashNeeded;
                return sim.State.Ledger.Cash >= cash + 30_000 * Money.Coin && Ok(sim, new FoundBusiness(t, type.Id, 0, cash, false, null, pitch));
            }
            if (((PlotNeed)type.Needs & PlotNeed.Power) != 0 && UtilityRules.CanCommission(sim, UtilityRules.Def(sim, UtilityDef.Grid).Work) == RejectReason.None)
                Ok(sim, new CommissionWorks(t, UtilityRules.Def(sim, UtilityDef.Grid).Work));
            // Only industry takes the acres bought for it: a shop on one leaves the firm and the mill nowhere to go.
            bool estate = (Zone)type.Use == Zone.Industrial && LandUseRules.EstateOnly(sim); // from the Town industry goes nowhere else (ADR 0379)
            int acre = estate ? CityOwnerBot.Plot(sim, t, type) : Plots.Find(sim, t, (Zone)type.Use, a => BusinessRules.Place(sim, a) == RejectReason.None && LandUseRules.CanFound(sim, type, a) == RejectReason.None,
                (Zone)type.Use == Zone.Industrial ? (Func<int, bool>)null : _industry.Contains);
            if (acre < 0) { if (!estate) Prepare(sim, t, type); return false; }
            // With the bank's loan when it will lend, else from your own cash.
            long max = Saver ? 0 : BusinessBooks.MaxLoan(sim, type);
            foreach (long loan in max > 0 ? new[] { max, 0 } : new long[] { 0 })
            {
                long need = BusinessRules.Project(sim, type, false, BusinessRules.DefaultOwnPerDay(sim, type, acre), type.Fee, loan, -1, acre).CashNeeded - loan;
                if (sim.State.Ledger.Cash < need + 30_000 * Money.Coin) continue;
                if (Ok(sim, new FoundBusiness(t, type.Id, acre, need, false, loan > 0 ? new Financing(BusinessRules.Defs(sim).LenderId, loan, BusinessRules.Defs(sim).TermSeasons) : null))) return true;
            }
            return false;
        }

        /// <summary>A crew: its foreman or head miller hired, its wages left in as an owner would, and enlarged once it has run a season.</summary>
        protected void Run(Simulation sim, long t, Business b)
        {
            Hire(sim, t, b);
            BusinessTypeDef type = BusinessRules.TypeOf(sim, b);
            long wages = CrewRules.SeasonWage(sim, type, b.Crewed.Size) + BusinessRules.Wage(sim, type);
            if (b.Ledger.Cash < wages && sim.State.Ledger.Cash > wages - b.Ledger.Cash + 50_000 * Money.Coin) Ok(sim, new PutCash(t, b.Id, wages - b.Ledger.Cash));
            else if (b.Ledger.Cash > wages * 3) Ok(sim, new TakeCash(t, b.Id, b.Ledger.Cash - wages * 2)); // the owner takes the profit
            if (t % 86_400 / 3600 != 9 || b.Status != BusinessStatus.Open || b.Crewed.Size >= type.Crew.Sizes.Count - 1 || !BusinessRules.Staffed(sim, b) || b.Reports.Count == 0) return;
            // Enlarged only with the bigger building, its wages and a little more in hand.
            long more = BusinessRules.Cost(sim, type, -1, b.Crewed.Size + 1) - BusinessRules.Cost(sim, type, -1, b.Crewed.Size) + CrewRules.SeasonWage(sim, type, b.Crewed.Size + 1);
            if (sim.State.Ledger.Cash > more + 50_000 * Money.Coin && Ok(sim, new EnlargeBusiness(t, b.Id, b.Crewed.Size + 1))) Ok(sim, new PutCash(t, b.Id, CrewRules.SeasonWage(sim, type, b.Crewed.Size)));
        }

        /// <summary>A plot for industry: a parcel already bought for it gets its water; otherwise land is bought next to yours towards a clear one by a road.</summary>
        private void Prepare(Simulation sim, long t, BusinessTypeDef type)
        {
            foreach (int parcel in _industry)
                if (LandUseRules.Missing(sim, parcel, PlotNeed.Water) != PlotNeed.None) Ok(sim, new DrillBorewell(t, sim.Config.Game.Map.Parcels[parcel].Tiles[0]));
            // There is one borewell: once it is drilled, a dry plot no longer counts and another must have water already.
            bool drilled = IrrigationRules.Borewell(sim) != null;
            if (_industry.Count(p => !drilled || LandUseRules.Missing(sim, p, PlotNeed.Water) == PlotNeed.None) >= 2) return;
            MapDef map = sim.Config.Game.Map;
            var clear = new List<Parcel>(); // ready for industry but for water: by a road and away from every home
            foreach (Parcel p in sim.State.Land.Parcels)
            {
                ParcelDef def = map.Parcels[p.Id];
                if (p.Owned || !def.ForSale || LandRules.Locked(sim, p.Id)) continue;
                if (def.Tiles.Any(x => map.Tiles[x].Terrain != Terrain.Farm)) continue;
                if (LandUseRules.BufferBlocker(sim, p.Id, Zone.Industrial) >= 0 || LandUseRules.Missing(sim, p.Id, PlotNeed.Road) != PlotNeed.None) continue;
                if (drilled && LandUseRules.Missing(sim, p.Id, PlotNeed.Water) != PlotNeed.None) continue;
                clear.Add(p);
            }
            // Land is bought next to yours, so buy along the shortest run of parcels to a clear one (breadth first; roads are not for sale and break it).
            var first = new Dictionary<int, int>(); // parcel reached → the first parcel of its run
            var queue = new Queue<int>();
            foreach (Parcel p in sim.State.Land.Parcels)
                if (ForSale(sim, p) && Beside(sim, p.Id).Any(n => sim.State.Land.Parcels[n].Owned && !map.Parcels[n].Estate)) { first[p.Id] = p.Id; queue.Enqueue(p.Id); }
            while (queue.Count > 0)
            {
                int at = queue.Dequeue();
                if (clear.Any(c => c.Id == at))
                {
                    int step = first[at];
                    if (LandRules.ParcelPrice(sim, sim.State.Land.Parcels[step]) + 50_000 * Money.Coin < sim.State.Ledger.Cash && Ok(sim, new BuyParcel(t, map.Parcels[step].Id, null)) && step == at) _industry.Add(at);
                    return;
                }
                foreach (int n in Beside(sim, at))
                    if (!first.ContainsKey(n) && ForSale(sim, sim.State.Land.Parcels[n])) { first[n] = first[at]; queue.Enqueue(n); }
            }
        }

        private static bool ForSale(Simulation sim, Parcel p) { return !p.Owned && sim.Config.Game.Map.Parcels[p.Id].ForSale && !p.BuilderOwned && !LandRules.Locked(sim, p.Id); }

        /// <summary>The parcels sharing an edge with this one, in id order.</summary>
        private static IEnumerable<int> Beside(Simulation sim, int parcel)
        {
            MapDef map = sim.Config.Game.Map;
            var ids = new SortedSet<int>();
            foreach (int t in map.Parcels[parcel].Tiles)
            {
                int x = map.X(t), y = map.Y(t);
                foreach (int n in new[] { map.TileAt(x, y - 1), map.TileAt(x - 1, y), map.TileAt(x + 1, y), map.TileAt(x, y + 1) })
                    if (n >= 0) { int id = sim.State.Land.Tiles[n].ParcelId; if (id != parcel) ids.Add(id); }
            }
            return ids;
        }

        /// <summary>Acres bought for industry: never sown or built on with homes.</summary>
        private readonly List<int> _industry = new List<int>();

        protected override bool KeepsClear(Simulation sim, int tile) { return _industry.Contains(sim.State.Land.Tiles[tile].ParcelId) || base.KeepsClear(sim, tile); }

        /// <summary>The school's share from the treasury, once it holds it (the treasury pays: a gift of the bot's own money is not needed).</summary>
        /// <summary>From the Town: the police and fire stations (spec 043 §3.1), the grid and the treatment and sewage plants (spec 042 §3.5), as soon as the treasury can pay each and still hold
        /// a season's bills (Sprint 51: one town in 200 spent its last coin on a station the day before a close, and another's happiness fell 7 points).</summary>
        private static void Stations(Simulation sim, long t)
        {
            long bills = 0;
            for (int d = 0; d < TreasuryState.Departments; d++) bills += TreasuryRules.Needs(sim, d);
            foreach (int u in new[] { UtilityDef.Grid, UtilityDef.Treatment, UtilityDef.Sewage })
            {
                string work = UtilityRules.Def(sim, u).Work;
                if (!UtilityRules.Built(sim, u) && UtilityRules.CanCommission(sim, work) == RejectReason.None && sim.State.Treasury.Cash >= UtilityRules.Cost(sim, u) + bills) Ok(sim, new CommissionWorks(t, work));
            }
            for (int i = 0; i < StationRules.Count; i++)
                if (StationRules.CanCommission(sim, i) == RejectReason.None && sim.State.Treasury.Cash >= StationRules.Share(sim, i) + bills) Ok(sim, new CommissionWorks(t, StationRules.Def(sim, i).Work));
        }

        private void School(Simulation sim, long t)
        {
            if (SecondarySchoolRules.CanCommission(sim) != RejectReason.None) return;
            Ok(sim, new CommissionWorks(t, SecondarySchoolRules.Def(sim).Work));
        }
    }
}
