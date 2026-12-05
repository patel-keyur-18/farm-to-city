using Sim.View.Content;

namespace Sim.View.Views
{
    /// <summary>
    /// Who is drawn outside (spec 034 §3.4, US-291): a drawing rule from the hour and the weather the map shows, never state. Night,
    /// a storm, the heatwave's midday and a frost morning keep everyone in (open shops and a festival keep theirs out at night, labourers
    /// from outside shelter by your home); light rain keeps the family in while workers work; by day a family is out one hour in three.
    /// </summary>
    public static class MapIndoors
    {
        public static bool Night(IndoorsDef d, int hour) { return hour >= d.NightFrom || hour < d.NightTo; }

        /// <summary>Light rain or worse: the family at home and pupils go in.</summary>
        public static bool Rain(string weather) { return weather == "rain" || Storm(weather); }

        public static bool Storm(string weather) { return weather == "heavy_rain" || weather == "storm"; }

        public static bool Heat(IndoorsDef d, string weather, int hour) { return weather == "heatwave" && hour >= d.HeatFrom && hour < d.HeatTo; }

        public static bool FrostMorning(IndoorsDef d, string weather, int hour) { return weather == "frost" && hour >= d.NightTo && hour < d.FrostOut; }

        /// <summary>Workers too go in (or shelter): a storm, the heat, a frost morning. Light rain doesn't stop work.</summary>
        public static bool WorkersIn(IndoorsDef d, string weather, int hour) { return Storm(weather) || Heat(d, weather, hour) || FrostMorning(d, weather, hour); }

        /// <summary>
        /// The family at home is out by its door: morning and evening, and one hour in <see cref="IndoorsDef.OneIn"/> by day, picked by the
        /// house and the hour (<paramref name="stamp"/>: hours since the game began), so a house isn't out at the same hours every day.
        /// </summary>
        public static bool FamilyOut(IndoorsDef d, string weather, long stamp, long house)
        {
            int hour = (int)(stamp % 24);
            if (Night(d, hour) || Rain(weather) || WorkersIn(d, weather, hour)) return false;
            return MorningOrEvening(d, hour) || Pick(house, stamp, d.OneIn, 0x51ED27u);
        }

        /// <summary>A family out in the morning or evening walks to the well or the shop and back, one hour in <see cref="IndoorsDef.OneIn"/> by house.</summary>
        public static bool Errand(IndoorsDef d, string weather, long stamp, long house)
        {
            return FamilyOut(d, weather, stamp, house) && MorningOrEvening(d, (int)(stamp % 24)) && Pick(house, stamp, d.OneIn, 0x2C1B3Cu);
        }

        public static bool MorningOrEvening(IndoorsDef d, int hour) { return hour < d.MorningTo || hour >= d.EveningFrom; }

        /// <summary>Animals go into their shed at night, in heavy rain or a storm, and in the heatwave's midday; light rain and frost don't.</summary>
        public static bool AnimalsIn(IndoorsDef d, string weather, int hour)
        {
            return hour >= d.AnimalsInFrom || hour < d.AnimalsOut || Storm(weather) || Heat(d, weather, hour);
        }

        /// <summary>A stable one-in-<paramref name="oneIn"/> pick for a house and an hour (a multiplicative hash: no RNG, no state).</summary>
        private static bool Pick(long house, long stamp, int oneIn, uint salt)
        {
            uint h = ((uint)house * 2654435761u) ^ ((uint)stamp * 40503u) ^ salt;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return h % (uint)oneIn == 0;
        }
    }
}
