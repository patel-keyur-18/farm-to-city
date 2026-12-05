using System.Collections.Generic;

namespace Sim.Core.Definitions
{
    /// <summary>
    /// Everything in <c>content/naming.json</c> (spec 034 §3.1, §4): the founder's and the town's names. Optional content, with the people
    /// (the frozen golden content has none).
    /// </summary>
    public sealed class NamingDefs
    {
        /// <summary>A tidied name's length bounds, in characters.</summary>
        public int MinLength { get; }
        public int MaxLength { get; }

        /// <summary>The one paid rename of each (year-0 money, indexed when charged; ADR 0034).</summary>
        public long FounderRenameCost { get; }
        public long TownRenameCost { get; }

        /// <summary>Invented valley names offered on the naming card (ADR 0001: no real places).</summary>
        public IReadOnlyList<string> TownSuggestions { get; }

        public NamingDefs(int minLength, int maxLength, long founderRenameCost, long townRenameCost, IReadOnlyList<string> townSuggestions)
        {
            MinLength = minLength;
            MaxLength = maxLength;
            FounderRenameCost = founderRenameCost;
            TownRenameCost = townRenameCost;
            TownSuggestions = townSuggestions;
        }
    }
}
