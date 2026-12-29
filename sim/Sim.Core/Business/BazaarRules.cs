using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Business
{
    /// <summary>
    /// The tailor and the carpenter (spec 043 §3.8, ADR 0302): shops like the sweet shop that make each piece to order. The town's
    /// demand is its households' money (the stitched part of their clothing; 3% of income on household goods), the village's a number
    /// of pieces a person. The tailor keeps cloth in stock; the carpenter pays for a piece's timber as they make it. A family that
    /// moves in orders once, as soon as it has saved for it.
    /// </summary>
    public static class BazaarRules
    {
        public static bool Is(ShopKind k) { return k == ShopKind.Tailor || k == ShopKind.Carpenter; }

        public static ShopKindDef Def(Simulation sim, ShopKind k) { return sim.Config.Game.Shops?.Kind(k); }

        /// <summary>The kind is in the game and its era has come: the village's own tailor and carpenter trade from then.</summary>
        public static bool On(Simulation sim, ShopKind k)
        {
            if (sim.Config.Game.Shops == null || sim.State.Shops == null || Def(sim, k) == null) return false;
            var businesses = BusinessRules.Defs(sim);
            if (businesses == null) return false;
            foreach (BusinessTypeDef t in businesses.Types)
                if (t.Kind == k) return sim.State.Era == null || sim.State.Era.Current >= t.Era;
            return false;
        }

        /// <summary>What a household with <paramref name="income"/> a season spends on household goods (0 before there is a carpenter).</summary>
        public static long GoodsBudget(Simulation sim, long income)
        {
            return On(sim, ShopKind.Carpenter) ? Money.MulRate(income, Def(sim, ShopKind.Carpenter).Share) : 0;
        }

        /// <summary>A piece's price at the reference, today: stitching and its cloth, or a piece of furniture.</summary>
        public static Fixed Reference(Simulation sim, ShopKind k)
        {
            ShopKindDef d = Def(sim, k);
            Fixed price = d.Reference * sim.State.Market.PriceIndex;
            return k == ShopKind.Tailor ? price + Fixed.FromInt((int)(ClothCost(sim, d) / Money.Coin)) : price;
        }

        private static long ClothCost(Simulation sim, ShopKindDef d) { return Money.Value(d.ClothMetres, BusinessRules.InputPrice(sim, d.ClothGood), 1); }

        /// <summary>What a piece costs the shop in materials: its cloth at the trader's price, or its timber.</summary>
        public static long PieceCost(Simulation sim, ShopKind k)
        {
            ShopKindDef d = Def(sim, k);
            if (k == ShopKind.Tailor) return ClothCost(sim, d);
            Definitions.ConstructionDef c = Town.ConstructionRules.Def(sim);
            return c == null ? 0 : MarketRules.Indexed(sim, d.TimberUnits * c.TimberPrice);
        }

        /// <summary>The town's pieces a real day: its households' money for them at the reference price, over the season's days.</summary>
        public static long TownPiecesPerDay(Simulation sim, ShopKind k)
        {
            if (sim.State.Citizens == null || !On(sim, k)) return 0;
            ShopKindDef d = Def(sim, k);
            long money = 0;
            foreach (Household x in sim.State.Citizens.Households)
                money += k == ShopKind.Tailor ? Money.MulRate(x.Clothing, d.Share) : Money.MulRate(x.Income, d.Share);
            long price = Money.Value(1, Reference(sim, k), 1);
            return price <= 0 ? 0 : (money + price * sim.Clock.DaysPerSeason / 2) / (price * sim.Clock.DaysPerSeason);
        }

        /// <summary>A day's cloth for the pieces a tailor can expect, metres.</summary>
        internal static long Expected(Simulation sim, Business b, BusinessTypeDef t)
        {
            return System.Math.Max(1, ShopRules.ExpectedPerDay(sim, t.Kind, -1, ShopRules.SiteTile(sim, b.Pitch, b.TileId))) * Def(sim, t.Kind).ClothMetres;
        }

        // Your textile mill's cloth first, at the market price (spec 050 §3.4), on the terms between the two.
        private static void FromYourMill(Simulation sim, Business b, int cloth, long metres)
        {
            foreach (Business from in sim.State.Businesses.Businesses)
            {
                if (metres <= 0) return;
                if (from.Plant == null || from.Status != BusinessStatus.Open || from.Stock[cloth] <= 0 || InvoiceRules.Blocked(sim, from, b)) continue;
                long q = System.Math.Min(metres, from.Stock[cloth]), value = MarketRules.Value(sim, cloth, q, MarketRules.Floor(sim, cloth));
                if (BusinessBooks.CanSpend(sim, b) < value) continue;
                InvoiceRules.Sale(sim, from, b, cloth, q, value);
                SupplyRules.FromYou(sim, b, cloth, q);
                metres -= q;
            }
        }

        /// <summary>The tailor's cloth on the shelf, topped up to a day's expected pieces from the shop's cash when it runs short.</summary>
        internal static void Stock(Simulation sim, Business b, BusinessTypeDef t)
        {
            ShopKindDef d = Def(sim, t.Kind);
            if (t.Kind != ShopKind.Tailor || b.Stock[d.ClothGood] >= d.ClothMetres) return;
            FromYourMill(sim, b, d.ClothGood, Expected(sim, b, t) - b.Stock[d.ClothGood]);
            long metres = Expected(sim, b, t) - b.Stock[d.ClothGood];
            if (metres <= 0) return;
            Fixed price = BusinessRules.InputPrice(sim, d.ClothGood);
            long cost = Money.Value(metres, price, 1);
            if (cost <= 0 || !BusinessBooks.Draw(sim, b, cost)) return; // no cash and no overdraft left: it turns customers away
            b.Stock[d.ClothGood] += metres;
            b.StockCost[d.ClothGood] += cost;
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.cloth", "business:" + b.Id, new Posting(Account.BusinessStock, cost), new Posting(Account.Cash, -cost));
        }

        /// <summary>The pieces it can make now from what it has (a carpenter from its cash and overdraft).</summary>
        internal static long CanMake(Simulation sim, Business b, BusinessTypeDef t)
        {
            ShopKindDef d = Def(sim, t.Kind);
            if (t.Kind == ShopKind.Tailor) return b.Stock[d.ClothGood] / d.ClothMetres;
            long cost = PieceCost(sim, t.Kind);
            return cost <= 0 ? long.MaxValue : BusinessBooks.CanSpend(sim, b) / cost;
        }

        /// <summary>Sells <paramref name="q"/> pieces: the price into its sales, their cloth or timber into its cost of goods.</summary>
        internal static long Sell(Simulation sim, Business b, BusinessTypeDef t, long q)
        {
            long now = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            long amount = BusinessRules.SalePrice(sim, b, Money.Value(q, ShopRules.Price(sim, b, -1), 1));
            if (amount > 0) b.Ledger.Post(now, sim.Period, "ledger.sales", reference, new Posting(Account.Cash, amount), new Posting(Account.Sales, -amount));
            ShopKindDef d = Def(sim, t.Kind);
            if (t.Kind == ShopKind.Tailor) ShopRules.Use(sim, b, d.ClothGood, q * d.ClothMetres);
            else
            {
                long timber = q * PieceCost(sim, t.Kind);
                BusinessBooks.Draw(sim, b, timber);
                if (timber > 0) b.Ledger.Post(now, sim.Period, "ledger.timber", reference, new Posting(Account.CostOfGoodsSold, timber), new Posting(Account.Cash, -timber));
            }
            return amount;
        }

        // ---- a family that moves in (ADR 0302) ----

        /// <summary>A family has moved in: it wants furniture once it can pay.</summary>
        internal static void MovedIn(Simulation sim, Household x)
        {
            if (On(sim, ShopKind.Carpenter) && Def(sim, ShopKind.Carpenter).MoveInSeasons > 0) x.WantsFurniture = true;
        }

        /// <summary>At a close, after savings: each family still wanting orders if its savings cover it; the pieces join the town's demand.</summary>
        internal static void Orders(Simulation sim)
        {
            if (!On(sim, ShopKind.Carpenter) || sim.State.Citizens == null) return;
            ShopKindDef d = Def(sim, ShopKind.Carpenter);
            long price = Money.Value(1, Reference(sim, ShopKind.Carpenter), 1);
            if (price <= 0) return;
            foreach (Household x in sim.State.Citizens.Households)
            {
                if (!x.WantsFurniture) continue;
                long pieces = System.Math.Max(1, GoodsBudget(sim, x.Income) * d.MoveInSeasons / price);
                if (x.Savings < pieces * price) continue;
                x.Savings -= pieces * price;
                x.WantsFurniture = false;
                sim.State.Shops.MoveInPieces += pieces;
            }
        }
    }
}
