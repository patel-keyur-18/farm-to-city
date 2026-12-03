namespace Sim.View.Views
{
    /// <summary>
    /// The contact oval under an animal (spec 032 §3.13, US-281): the oval sprite is one unit wide, drawn at this scale under the animal's
    /// picture, sized to its footprint (a lying animal spreads wider). Presentation only: no sim or save state.
    /// </summary>
    public static class ContactOvals
    {
        public const float Standing = 0.24f, Lying = 0.28f;

        /// <summary>The oval's scale under the picture <paramref name="sprite"/>, or 0 when it is not an animal's.</summary>
        public static float For(string sprite)
        {
            if (sprite == null) return 0f;
            if (sprite == "village_cow" || sprite == "village_buffalo") return Standing;
            if (!sprite.StartsWith("animal_", System.StringComparison.Ordinal)) return 0f;
            return sprite.EndsWith("_lie", System.StringComparison.Ordinal) ? Lying : Standing;
        }
    }
}
