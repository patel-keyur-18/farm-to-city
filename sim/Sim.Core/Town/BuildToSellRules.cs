using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// Build to sell (spec 038 §3.5, US-305): with your construction firm open you build a house on a residential acre of yours (never the inherited land); at each close, before the
    /// builders act, a family waiting for a home buys the oldest such house with its half acre. The price is (materials + mason-days at 1,000 + half the acre's land price) × (1 + the margin),
    /// read at the sale; the house and its half acre leave your books and the difference is your gain or loss; the family are residents, not tenants. A house nobody has bought waits, your
    /// money tied in it, or you let it instead. The rest of the parcel stays yours and is priced, sold, leased and seized without the half acre (AC-16).
    /// </summary>
    public static class BuildToSellRules
    {
        /// <summary>The families waiting for a home now (spec 024's turned-away count).</summary>
        public static int Waiting(Simulation sim) { return TownshipRules.State(sim)?.TurnedAway ?? 0; }

        /// <summary>Why you may not build to sell on <paramref name="tileId"/>: the firm must be open, and the land yours and not the inherited acres (the house's own rules follow).</summary>
        public static RejectReason Check(Simulation sim, int tileId)
        {
            if (!ConstructionRules.On(sim)) return RejectReason.NoTownship;
            if (!FirmRules.Working(sim, FirmRules.Of(sim))) return RejectReason.NoFirm;
            if (tileId < 0 || tileId >= sim.State.Land.Tiles.Count) return RejectReason.UnknownParcel;
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tileId].ParcelId];
            if (!p.Owned) return RejectReason.NotOwned;
            if (p.Protected) return RejectReason.Protected; // the inherited land can never be sold (ADR 0009, 0030)
            return RejectReason.None;
        }

        /// <summary>The price of the half acre at the parcel's land value now.</summary>
        public static long HalfAcre(Simulation sim, Parcel p)
        {
            return LandRules.ParcelPrice(sim, p) / System.Math.Max(1, (2 * sim.Config.Game.Map.Parcels[p.Id].Tiles.Count - p.SoldHalves));
        }

        /// <summary>What a house of this kind fetches now (spec 038 §3.5): materials at today's prices, its mason-days at the market's 1,000, and half the acre, plus the margin.</summary>
        public static long Price(Simulation sim, Building b) { return PriceOf(sim, b.TileId, b.Pucca); }

        /// <summary>What a house of this kind built on <paramref name="tileId"/> would fetch now (the card's figure).</summary>
        public static long PriceOf(Simulation sim, int tileId, bool pucca)
        {
            ConstructionDef d = ConstructionRules.Def(sim);
            BuildKindDef k = d.Kind(pucca ? UpgradeDef.New : "family_house");
            long materials = MarketRules.Indexed(sim, ConstructionRules.Value(d, 0, k.Bricks) + ConstructionRules.Value(d, 1, k.Cement) + ConstructionRules.Value(d, 2, k.Timber) + ConstructionRules.Value(d, 3, k.Steel));
            long masons = MarketRules.Indexed(sim, d.MasonDay * k.MasonDays);
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tileId].ParcelId];
            long cost = materials + masons + HalfAcre(sim, p);
            return cost + Money.MulRate(cost, d.SaleMargin);
        }

        /// <summary>The houses built to sell and waiting, oldest first.</summary>
        public static List<Building> ForSale(Simulation sim)
        {
            var list = new List<Building>();
            foreach (Building b in sim.State.Land.Buildings) if (b.ForSale && b.Owner == 0) list.Add(b);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>The close, before the builders: each finished house for sale goes to a waiting family, oldest first.</summary>
        internal static void Close(Simulation sim)
        {
            TownshipState s = TownshipRules.State(sim);
            if (s == null || sim.State.Land == null) return;
            foreach (Building b in ForSale(sim))
            {
                if (FlatRules.Taken(sim, b, 0)) { b.ForSale = false; continue; } // a family already rents it (towns saved before Sprint 51): it is let, never sold under them
                if (s.TurnedAway <= 0) break;
                Sell(sim, b);
                s.TurnedAway--;
            }
        }

        private static void Sell(Simulation sim, Building b)
        {
            long t = sim.State.Clock.SimTime;
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[b.TileId].ParcelId];
            long price = Price(sim, b);
            long halfBook = p.CostBasis / System.Math.Max(1, (2 * sim.Config.Game.Map.Parcels[p.Id].Tiles.Count - p.SoldHalves));
            long gain = price - b.BookValue - halfBook;
            sim.State.Ledger.Post(t, sim.Period, "ledger.sellHouse", "house:" + b.Id,
                new Posting(Account.Cash, price),
                new Posting(Account.Buildings, -b.Cost),
                new Posting(Account.AccumulatedDepreciation, b.Depreciated),
                new Posting(Account.Land, -halfBook),
                gain >= 0 ? new Posting(Account.GainOnAssetSales, -gain) : new Posting(Account.LossOnAssetSales, -gain));
            p.CostBasis -= halfBook;
            p.SoldHalves++;
            b.Owner = 1; // a resident's house: off your books, no rent, never yours again
            b.Cost = 0;
            b.Depreciated = 0;
            b.ForSale = false;
            sim.Emit(new HouseSold(t, b.Id, b.TileId, price));
        }
    }
}
