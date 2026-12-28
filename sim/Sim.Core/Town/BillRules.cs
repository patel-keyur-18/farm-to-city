using System;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Town
{
    /// <summary>
    /// Water and electricity bills (US-341, spec 045, ADR 0337): the families the town's power and water really reach set their bill aside from what is left after food,
    /// rent and the rest, and pay it into the treasury at the close. Never the player: his own home, empty houses and huts pay nothing. A family short of money is let off.
    /// </summary>
    public static class BillRules
    {
        /// <summary>What the bills bring: the money, and how many families pay in full or are let off all or part of it (the old village's with them).</summary>
        public sealed class Bills
        {
            public long Power { get; internal set; }
            public long Water { get; internal set; }
            public int PowerPaid { get; internal set; }
            public int PowerLetOff { get; internal set; }
            public int WaterPaid { get; internal set; }
            public int WaterLetOff { get; internal set; }
            public long Total { get { return Power + Water; } }

            internal void Add(bool water, long due, long paid, int families)
            {
                if (due <= 0) return;
                if (water) { Water += paid; if (paid < due) WaterLetOff += families; else WaterPaid += families; }
                else { Power += paid; if (paid < due) PowerLetOff += families; else PowerPaid += families; }
            }
        }

        public static bool On(Simulation sim) { return UtilityRules.On(sim) && TreasuryRules.IsOpen(sim); }

        /// <summary>A season's bill at full strength, at today's prices.</summary>
        public static long PowerPrice(Simulation sim) { return SolarRules.Priced(sim, MarketRules.Indexed(sim, UtilityRules.Defs(sim).ElectricityBill)); } // 30% less with the solar park

        public static long WaterPrice(Simulation sim) { return MarketRules.Indexed(sim, UtilityRules.Defs(sim).WaterBill); }

        /// <summary>
        /// The town's water at a home, 0 to 1 (G1): a working treatment plant's everywhere; else the tower's, only where no pond or well is near. With <paramref name="plus"/> a
        /// utility counts as if it stood, at full strength.
        /// </summary>
        public static Fixed WaterStrength(Simulation sim, int tile, int plus = -1)
        {
            if (plus == UtilityDef.Treatment) return Fixed.One;
            if (UtilityRules.Working(sim, UtilityDef.Treatment)) return UtilityRules.Protection(sim, UtilityDef.Treatment, tile);
            if (LandValueRules.PondOrWell(sim, tile)) return Fixed.Zero;
            return plus == UtilityDef.Tower && Reaches(sim, UtilityDef.Tower, tile) ? Fixed.One : UtilityRules.Protection(sim, UtilityDef.Tower, tile);
        }

        public static Fixed PowerStrength(Simulation sim, int tile, int plus = -1)
        {
            return plus == UtilityDef.Grid || (plus == UtilityDef.Generator && Reaches(sim, UtilityDef.Generator, tile)) ? Fixed.One : UtilityRules.Power(sim, tile);
        }

        private static bool Reaches(Simulation sim, int utility, int tile) { return CoverageRules.Within(sim, tile, UtilityRules.Def(sim, utility).Tile, UtilityRules.Def(sim, utility).Reach); }

        /// <summary>The house a family is billed at, or null: a hut, and a family moved out while its home is worked on, pay nothing.</summary>
        private static Building Home(Simulation sim, Household x)
        {
            if (x.Away || HouseholdRules.InHut(sim, x)) return null;
            Building b = sim.State.Land.FindBuilding(x.HomeId);
            return b != null && b.TileId >= 0 ? b : null;
        }

        /// <summary>What the family's power and water are worth now, a season.</summary>
        public static void Due(Simulation sim, Household x, out long power, out long water, int plus = -1)
        {
            power = water = 0;
            Building home = On(sim) ? Home(sim, x) : null;
            if (home == null) return;
            power = Money.MulRate(PowerPrice(sim), PowerStrength(sim, home.TileId, plus));
            water = Money.MulRate(WaterPrice(sim), WaterStrength(sim, home.TileId, plus));
        }

        /// <summary>The family's budget (spec 045 §3.3): sets the bills aside from <paramref name="rest"/>, electricity first, and returns what is left of it.</summary>
        internal static long SetAside(Simulation sim, Household x, long rest)
        {
            Due(sim, x, out long power, out long water);
            x.PowerBill = Math.Min(rest, power);
            x.WaterBill = Math.Min(rest - x.PowerBill, water);
            return rest - x.PowerBill - x.WaterBill;
        }

        /// <summary>The close, first of all (before the new budgets): the town is paid what was set aside and is still worth it; the rest is the family's saving.</summary>
        internal static void Collect(Simulation sim)
        {
            var b = new Bills();
            foreach (Household x in sim.State.Citizens.Households)
            {
                if (On(sim))
                {
                    Due(sim, x, out long power, out long water);
                    long p = Math.Min(x.PowerBill, power), w = Math.Min(x.WaterBill, water);
                    b.Add(false, power, p, 1);
                    b.Add(true, water, w, 1);
                    x.Savings += x.PowerBill + x.WaterBill - p - w;
                }
                x.PowerBill = x.WaterBill = 0;
            }
            Post(sim, b);
        }

        /// <summary>The old village's bills, after its house tax (spec 022 §3.1): from what leisure the tax left, then savings; what it can't pay is let off.</summary>
        internal static void CollectVillage(Simulation sim, long left)
        {
            if (!On(sim) || !CohortRules.Joined(sim)) return;
            CohortState s = CohortRules.State(sim);
            var b = new Bills();
            Village(sim, b, left + s.Savings);
            s.Savings -= Math.Max(0, b.Total - left);
            Post(sim, b);
        }

        /// <summary>The old village's 30 families as one: power at the centre's strength, water only from a treatment plant (they live by the pond and wells).</summary>
        private static void Village(Simulation sim, Bills b, long purse, int plus = -1)
        {
            int n = CohortRules.Households(sim);
            if (n == 0) return;
            Fixed power = plus == UtilityDef.Grid || plus == UtilityDef.Generator ? Fixed.One : UtilityRules.PowerTown(sim);
            Fixed water = plus == UtilityDef.Treatment ? Fixed.One : UtilityRules.ProtectionTown(sim, UtilityDef.Treatment);
            long due = Money.MulRate(PowerPrice(sim), power) * n, paid = Math.Min(purse, due);
            b.Add(false, due, paid, n);
            due = Money.MulRate(WaterPrice(sim), water) * n;
            b.Add(true, due, Math.Min(purse - paid, due), n);
        }

        private static void Post(Simulation sim, Bills b)
        {
            if (b.Total <= 0) return;
            Ledger ledger = TreasuryRules.State(sim).Ledger;
            long now = sim.State.Clock.SimTime;
            if (b.Power > 0) ledger.Post(now, sim.AccrualPeriod, "ledger.townPowerBills", "bills", new Posting(Account.Cash, b.Power), new Posting(Account.ElectricityBills, -b.Power));
            if (b.Water > 0) ledger.Post(now, sim.AccrualPeriod, "ledger.townWaterBills", "bills", new Posting(Account.Cash, b.Water), new Posting(Account.WaterBills, -b.Water));
            sim.Emit(new BillsCollected(now, b.Power, b.Water));
        }

        /// <summary>The service came after the family made this season's budget: it has the money but set nothing aside, so it is billed from the next season (not let off).</summary>
        public static bool FromNext(Household x, long aside) { return aside == 0 && x.Leisure + x.Saved > 0; }

        /// <summary>What the coming close will collect: what families have set aside and the old village can pay, at today's strength.</summary>
        public static Bills Expected(Simulation sim)
        {
            var b = new Bills();
            if (!On(sim)) return b;
            // A bill depends on the acre alone: worked out once for each, not for every family on it (the map's figures ask on every refresh, US-343).
            var known = new long[sim.State.Land.Tiles.Count, 2];
            foreach (Household x in sim.State.Citizens.Households)
            {
                Building home = Home(sim, x);
                if (home == null) continue; // it owes nothing, and Add would count nothing
                if (known[home.TileId, 0] == 0)
                {
                    Due(sim, x, out long p1, out long w1);
                    known[home.TileId, 0] = p1 + 1; // kept one higher: 0 is "not asked yet"
                    known[home.TileId, 1] = w1;
                }
                long power = known[home.TileId, 0] - 1, water = known[home.TileId, 1];
                if (!FromNext(x, x.PowerBill)) b.Add(false, power, Math.Min(x.PowerBill, power), 1);
                if (!FromNext(x, x.WaterBill)) b.Add(true, water, Math.Min(x.WaterBill, water), 1);
            }
            if (CohortRules.Joined(sim)) Village(sim, b, Math.Max(0, CohortRules.LeisureTotal(sim) - CohortRules.TaxCollected(sim, TaxRules.Rate(sim, TaxKind.House))) + CohortRules.State(sim).Savings);
            return b;
        }

        /// <summary>What a utility not yet built would add a season, for its card's budget guard: every family it would reach, as far as each can pay.</summary>
        public static long WouldBring(Simulation sim, int utility)
        {
            if (!On(sim)) return 0;
            return Season(sim, utility) - Season(sim, -1);
        }

        private static long Season(Simulation sim, int plus)
        {
            var b = new Bills();
            foreach (Household x in sim.State.Citizens.Households)
            {
                Due(sim, x, out long power, out long water, plus);
                long purse = x.Leisure + x.Saved + x.PowerBill + x.WaterBill, p = Math.Min(purse, power);
                b.Add(false, power, p, 1);
                b.Add(true, water, Math.Min(purse - p, water), 1);
            }
            Village(sim, b, CohortRules.Joined(sim) ? CohortRules.LeisureTotal(sim) + CohortRules.State(sim).Savings : 0, plus);
            return b.Total;
        }
    }
}
