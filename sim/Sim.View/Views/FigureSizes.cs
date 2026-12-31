using System;

namespace Sim.View.Views
{
    /// <summary>
    /// How large people, animals and machines are drawn beside the houses, shops and vehicles (ADR 0385): a share of the size their pictures
    /// were made at. The one place that says it, so everybody on the map stays in step. Presentation only: no sim or save state.
    /// </summary>
    public static class FigureSizes
    {
        /// <summary>People and animals: a grown person is about a quarter taller than a family house's front door (Preview 100, A).</summary>
        public const float Living = 0.55f;

        /// <summary>Your tractor and tempo: the road's vehicles are 0.45, and the tractor's driver then matches the people walking past.</summary>
        public const float Machine = 0.5f;

        /// <summary>The road's vehicles, so two pass each other (US-367): their pictures were modelled for a parked truck about twice as large.</summary>
        public const float Road = 0.45f;

        /// <summary>The mangers and the water trough beside the cattle.</summary>
        public const float Trough = 0.72f;

        /// <summary>The share the picture <paramref name="sprite"/> is drawn at; 1 for everything else on the map: houses, shops, fields and trees.</summary>
        public static float For(string sprite)
        {
            if (sprite == null) return 1f;
            if (Starts(sprite, "person_") || Starts(sprite, "animal_") || Starts(sprite, "traffic_constable")) return Living;
            switch (sprite)
            {
                case "village_cow": case "village_buffalo": case "plough_team": case "village_charpai": return Living; // the rope cot is a person long
                case "tractor": case "tractor_cultivator": case "tractor_trolley": case "tempo": return Machine;
                case "truck_front": return Road; // the one waiting at the truck stop
                case "cattle_manger": case "water_trough": return Trough;
                default: return 1f;
            }
        }

        private static bool Starts(string s, string with) { return s.StartsWith(with, StringComparison.Ordinal); }
    }
}
