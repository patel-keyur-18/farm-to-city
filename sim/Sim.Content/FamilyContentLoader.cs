using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary>Loads <c>founder.json</c>'s <c>family</c> block and checks the bounds in spec 035 §4; null when the block is absent.</summary>
        public static FamilyDefs LoadFamily(string json, OnboardingDefs onboarding)
        {
            JObject root = Object(Parse(json, "founder"), "founder");
            if (root["family"] == null) return null;
            const string p = "family";
            JObject o = Object(root["family"], p);
            OnlyFields(o, p, "unlockEra", "weddingCost", "matchAgainSeasons", "adultWeight", "childWeight", "wifeHours", "nursingHours", "grownHours",
                "nursingYears", "wifeAge", "birthChance", "birthSpacingSeasons", "maxChildren");
            Fixed One(string f) { Fixed v = Number(Required(o, p, f), Join(p, f)); Range(v, Fixed.Zero, Fixed.One, Join(p, f)); return v; }
            Fixed Hours(string f) { Fixed v = Number(Required(o, p, f), Join(p, f)); Range(v, Fixed.Zero, Fixed.FromInt(12), Join(p, f)); return v; }
            int Whole(string f, int min, int max) { int v = Int(Required(o, p, f), Join(p, f)); Range(v, min, max, Join(p, f)); return v; }
            int Pct(string f) { return (int)(One(f) * Fixed.FromInt(100)).RoundToLong(); }
            string eraId = String(Required(o, p, "unlockEra"), Join(p, "unlockEra"));
            int era = onboarding == null ? -1 : FindEra(onboarding, eraId);
            if (era < 0) throw new ContentException(Join(p, "unlockEra"), "unknown era '" + eraId + "'");
            return new FamilyDefs(era, Money(Required(o, p, "weddingCost"), Join(p, "weddingCost")), Whole("matchAgainSeasons", 1, 16), Pct("adultWeight"),
                Pct("childWeight"), Hours("wifeHours"), Hours("nursingHours"), Hours("grownHours"), Whole("nursingYears", 0, 5), Whole("wifeAge", 18, 59),
                One("birthChance"), Whole("birthSpacingSeasons", 0, 8), Whole("maxChildren", 0, 8));
        }

        private static int FindEra(OnboardingDefs onboarding, string id)
        {
            for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == id) return i;
            return -1;
        }
    }
}
