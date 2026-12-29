using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// Haulage (spec 039 §3.4, US-161): a business that moves bulk (the rice and oil mill's grain, the kiln's bricks, the firm's tools and gang) pays to have it carried, by how far and
    /// how good the road is. The hired rate is coins a kg × the route's factor; your own truck (§3.5) charges 0.8 of that. The route is the road acres from the business to the highway.
    /// </summary>
    public static class HaulageRules
    {
        public static HaulageDef Def(Simulation sim) { return BusinessRules.Defs(sim)?.Haulage; }

        public static bool On(Simulation sim) { return Def(sim) != null && sim.State.Businesses != null; }

        /// <summary>Where a lorry can go: a road, a lane, the highway and the estate's own street (its plots stand on estate acres).</summary>
        private static bool RoadClass(Terrain t) { return t == Terrain.Road || t == Terrain.Lane || t == Terrain.Highway || t == Terrain.Estate; }

        /// <summary>The acres from a business to the highway, nearest first: the road acre it stands on or beside, then by the shortest way along road acres. Empty when no road reaches it.</summary>
        public static List<int> Route(Simulation sim, int tile)
        {
            MapDef map = sim.Config.Game.Map;
            IReadOnlyList<Tile> tiles = sim.State.Land.Tiles;
            var path = new List<int>();
            if (tile < 0 || tile >= tiles.Count) return path;
            var prev = new int[tiles.Count];
            for (int i = 0; i < prev.Length; i++) prev[i] = -2; // -2 unseen, -1 a start
            var queue = new Queue<int>();
            if (RoadClass(tiles[tile].Terrain)) { prev[tile] = -1; queue.Enqueue(tile); }
            else
                foreach (int n in Around(map, tile))
                    if (n >= 0 && RoadClass(tiles[n].Terrain) && prev[n] == -2) { prev[n] = -1; queue.Enqueue(n); }
            while (queue.Count > 0)
            {
                int t = queue.Dequeue();
                if (tiles[t].Terrain == Terrain.Highway)
                {
                    for (int at = t; at >= 0; at = prev[at]) path.Add(at);
                    path.Reverse();
                    return path;
                }
                foreach (int n in Around(map, t))
                    if (n >= 0 && prev[n] == -2 && RoadClass(tiles[n].Terrain)) { prev[n] = t; queue.Enqueue(n); }
            }
            return path;
        }

        private static IEnumerable<int> Around(MapDef map, int tile)
        {
            int x = map.X(tile), y = map.Y(tile);
            yield return map.TileAt(x, y - 1);
            yield return map.TileAt(x - 1, y);
            yield return map.TileAt(x + 1, y);
            yield return map.TileAt(x, y + 1);
        }

        /// <summary>
        /// A route's factor: the average over its acres of the named road's haulage factor (1.00 paved to 2.00 gravel); an acre on no named road, and the highway, count 1.00. A business no road
        /// reaches pays as on gravel (2.00).
        /// </summary>
        public static Fixed RouteFactor(Simulation sim, int tile)
        {
            List<int> route = Route(sim, tile);
            if (route.Count == 0) return Fixed.FromInt(2);
            Fixed sum = Fixed.Zero;
            foreach (int t in route)
            {
                int road = RoadWayRules.OfTile(sim, t);
                sum += road < 0 ? Fixed.One : RoadWayRules.HaulageFactor(sim, road);
            }
            return sum / Fixed.FromInt(route.Count);
        }

        /// <summary>What hiring a lorry for <paramref name="grams"/> from this acre costs today (1/100 coin): the rate × the route's factor × the price index.</summary>
        public static long HiredCost(Simulation sim, int tile, long grams)
        {
            if (!On(sim) || grams <= 0) return 0;
            return Money.Value(grams, Def(sim).RatePerKg * sim.State.Market.PriceIndex * RouteFactor(sim, tile), 1000);
        }

        /// <summary>The construction firm's tools and gang to a site: its mason-days, each as the weight that costs <c>perMasonDay</c> at the hired rate.</summary>
        internal static long ChargeDays(Simulation sim, Business b, long days)
        {
            if (!On(sim) || days <= 0) return 0;
            HaulageDef d = Def(sim);
            return Charge(sim, b, days * Money.QuantityFor(d.PerMasonDay, d.RatePerKg, 1000));
        }

        /// <summary>
        /// The business pays to have <paramref name="grams"/> carried: its Haulage line in transport and selling, drawn on its cash and overdraft, and kept on its season for the sheet.
        /// Returns what was paid.
        /// </summary>
        internal static long Charge(Simulation sim, Business b, long grams)
        {
            if (!On(sim) || grams <= 0) return 0;
            long carried = TruckRules.Fits(sim, b, grams, out int legs); // your truck takes what fits in its day, a hired lorry the rest (ADR 0316)
            long hired = HiredCost(sim, b.TileId, grams), hiredOwn = carried == grams ? hired : HiredCost(sim, b.TileId, carried);
            long own = Money.MulRate(hiredOwn, Def(sim).OwnShare);
            BusinessBooks.Draw(sim, b, own + hired - hiredOwn);
            long paidOwn = System.Math.Min(own, b.Ledger.Cash), paidLorry = System.Math.Min(hired - hiredOwn, b.Ledger.Cash - paidOwn);
            Post(sim, b, "ledger.haulageOwn", paidOwn);
            Post(sim, b, "ledger.haulage", paidLorry);
            if (carried > 0) TruckRules.Take(sim, legs, carried, paidOwn); // your truck is paid what the business paid
            long paid = paidOwn + paidLorry, saved = hiredOwn - paidOwn;
            TrafficRules.Hauled(sim, Route(sim, b.TileId), grams); // spec 053 §3.5: it takes room on the roads it used
            HaulState h = b.Haul ?? (b.Haul = new HaulState());
            h.Grams += grams;
            h.Paid += paid;
            h.Saved += saved;
            return paid;
        }

        private static void Post(Simulation sim, Business b, string memo, long paid)
        {
            if (paid > 0) b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, memo, "business:" + b.Id, new Posting(Account.TransportAndSelling, paid), new Posting(Account.Cash, -paid));
        }
    }
}
