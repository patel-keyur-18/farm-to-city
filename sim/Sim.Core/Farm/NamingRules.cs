using System.Text;
using Sim.Core.Definitions;

namespace Sim.Core.Farm
{
    /// <summary>Why a name can't be used (spec 034 §3.1).</summary>
    public enum NameProblem { None, Length, Letters }

    /// <summary>The founder's and the town's names (spec 034 §3.1): tidying, the rules, and what a rename costs.</summary>
    public static class NamingRules
    {
        /// <summary>Spaces trimmed, runs of spaces made one, the first letter a capital: "  ravi  kumar " is "Ravi kumar".</summary>
        public static string Tidy(string raw)
        {
            if (raw == null) return "";
            var b = new StringBuilder(raw.Length);
            foreach (char c in raw.Trim())
                if (!char.IsWhiteSpace(c)) b.Append(c);
                else if (b.Length > 0 && b[b.Length - 1] != ' ') b.Append(' ');
            if (b.Length > 0) b[0] = char.ToUpperInvariant(b[0]);
            return b.ToString();
        }

        /// <summary>
        /// A tidied name: <paramref name="min"/>–<paramref name="max"/> characters, starting with a letter, and only Latin letters (accented
        /// too, up to Latin Extended-B: the fonts draw nothing else, ADR 0194), space, hyphen, apostrophe and period.
        /// </summary>
        public static NameProblem Check(int min, int max, string name)
        {
            if (name == null || name.Length < min || name.Length > max) return NameProblem.Length;
            if (!Latin(name[0])) return NameProblem.Letters;
            foreach (char c in name)
                if (!Latin(c) && c != ' ' && c != '-' && c != '\'' && c != '.') return NameProblem.Letters;
            return NameProblem.None;
        }

        public static NameProblem Check(NamingDefs d, string name) { return Check(d.MinLength, d.MaxLength, name); }

        private static bool Latin(char c) { return char.IsLetter(c) && c <= 'ɏ'; }

        /// <summary>Whether two town names are the same name (capitals ignored): the two towns' names must differ.</summary>
        public static bool SameName(string a, string b)
        {
            return !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) && string.Equals(Tidy(a), Tidy(b), System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True once the town has its names (the naming card answered).</summary>
        public static bool Named(Simulation sim) { return sim.State.Farm?.Founder.Name != null; }

        /// <summary>A town from before family names, whose founder hasn't been asked for his (spec 048 §3.7).</summary>
        public static bool AskFamily(Simulation sim) { return Named(sim) && sim.Config.Game.Naming != null && !sim.State.Farm.Founder.FamilyNameAsked && sim.State.Farm.Founder.FamilyName == null; }

        /// <summary>
        /// The founder's first family name, or none for an empty one. Typed at the end of his name already ("Ravi Patel"), it leaves the first name; with <paramref name="replacesLast"/> (his own card, which offers that last word) whatever he chose takes its place. No other new family is given
        /// it (<see cref="People.NameRules"/>), and on his first card one that had just been given it gets another.
        /// </summary>
        internal static void SetFamily(Simulation sim, string family, bool replacesLast = false)
        {
            FounderState s = sim.State.Farm.Founder;
            bool first = !s.FamilyNameAsked;
            s.FamilyNameAsked = true;
            if (string.IsNullOrEmpty(family)) return;
            s.FamilyName = family;
            int last = s.Name.LastIndexOf(' ');
            if (last > 0 && (replacesLast || SameName(s.Name.Substring(last + 1), family))) s.Name = s.Name.Substring(0, last);
            People.NameRules.FounderNamed(sim, first);
        }

        /// <summary>A rename's cost today (spec 034 §3.1): the content's amount × the price index.</summary>
        public static long RenameCost(Simulation sim, bool town)
        {
            NamingDefs d = sim.Config.Game.Naming;
            return Market.MarketRules.Indexed(sim, town ? d.TownRenameCost : d.FounderRenameCost);
        }

        /// <summary>
        /// The <paramref name="roll"/>-th suggestion from a list of <paramref name="count"/>, fixed by the town's seed so the same town offers
        /// the same names in the same order (the naming card's die).
        /// </summary>
        public static int Suggestion(ulong seed, int salt, int roll, int count)
        {
            if (count <= 0) return -1;
            ulong z = seed + (ulong)salt * 0x9E3779B97F4A7C15UL + (ulong)roll * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (int)((z ^ (z >> 31)) % (ulong)count);
        }
    }
}
