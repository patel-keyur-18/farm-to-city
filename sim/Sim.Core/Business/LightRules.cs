using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// Electricity after 20:00 (US-362, spec 049 §3.10, ADR 0347): a business pays for its light by the hour it is open from 20:00 to 6:00, where the town's power reaches it, to the town at the season's
    /// close. One that pays for its power by the kilo (the mills, the food plant) has no <c>eveningLight</c> and pays nothing more.
    /// </summary>
    public static class LightRules
    {
        public const int From = 20, To = 6;

        public static bool Dark(int hour) { return hour >= From || hour < To; }

        /// <summary>An hour's light now, on this acre (−1: the middle of the town, for a plan).</summary>
        public static long PerHour(Simulation sim, BusinessTypeDef t, int tile)
        {
            if (t.EveningLight <= 0 || sim.State.Township == null) return 0;
            Fixed power = tile < 0 ? UtilityRules.PowerTown(sim) : UtilityRules.Power(sim, tile);
            return SolarRules.Priced(sim, Money.MulRate(MarketRules.Indexed(sim, t.EveningLight), power));
        }

        /// <summary>The dark hours of a day at these opening hours: a hotel's lamps burn all night for its guests, a kitchen's only at its sittings.</summary>
        public static int DarkHours(BusinessTypeDef t, int open, int close)
        {
            int n = 0;
            for (int h = 0; h < 24; h++) if (Dark(h) && (t.IsHotel || (h >= open && h < close && (!t.IsMeals || MealsRules.Sitting(t, h))))) n++;
            return n;
        }

        /// <summary>A season's light at these hours, with a night shift's beside them.</summary>
        public static long Season(Simulation sim, Business b, int open, int close)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            return PerHour(sim, t, b.TileId) * DarkHours(t, open, close) * sim.Clock.DaysPerSeason + (NightRules.Active(sim, b) ? NightSeason(sim, b, open, close) : 0);
        }

        /// <summary>A season's light for a night shift alone: its dark hours outside the business's own.</summary>
        public static long NightSeason(Simulation sim, Business b) { return NightSeason(sim, b, b.OpenHour, b.CloseHour); }

        private static long NightSeason(Simulation sim, Business b, int open, int close)
        {
            int hours = 0;
            for (int h = 0; h < 24; h++) if (Dark(h) && NightRules.NightHour(sim, h) && !(h >= open && h < close)) hours++;
            return PerHour(sim, BusinessRules.TypeOf(sim, b), b.TileId) * hours * sim.Clock.DaysPerSeason;
        }

        public static long Season(Simulation sim, Business b) { return Season(sim, b, b.OpenHour, b.CloseHour); }

        /// <summary>What the light of every open business of yours brings the town in a season at today's hours.</summary>
        public static long Expected(Simulation sim)
        {
            long sum = 0;
            if (sim.State.Businesses != null) foreach (Business b in sim.State.Businesses.Businesses) if (b.Status == BusinessStatus.Open && BusinessRules.Staffed(sim, b)) sum += Season(sim, b);
            return sum;
        }

        /// <summary>The hour just gone: its light is owed if the business was open in the dark. A hotel is open at night while it takes guests.</summary>
        internal static void Hour(Simulation sim, Business b, int hour)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (t.EveningLight <= 0 || !Dark(hour)) return;
            if (t.IsHotel ? HotelRules.Working(sim, b) : BusinessRules.OpenAt(sim, b, hour)) b.LightDue += PerHour(sim, t, b.TileId);
        }

        /// <summary>The close: the season's light from the business's cash, its overdraft if need be, to the town on the line of the homes' bills.</summary>
        internal static void Pay(Simulation sim, Business b, long closing)
        {
            long due = b.LightDue, now = sim.State.Clock.SimTime;
            b.LightDue = 0;
            if (due <= 0) return;
            BusinessBooks.Draw(sim, b, due, closing);
            due = System.Math.Min(due, b.Ledger.Cash);
            if (due <= 0) return;
            string reference = "business:" + b.Id;
            b.Ledger.Post(now, closing, "ledger.light", reference, new Posting(Account.EveningLight, due), new Posting(Account.Cash, -due));
            SolarRules.Used(sim, due);
            if (TreasuryRules.IsOpen(sim)) TreasuryRules.State(sim).Ledger.Post(now, closing, "ledger.townLight", reference, new Posting(Account.Cash, due), new Posting(Account.ElectricityBills, -due));
        }
    }
}
