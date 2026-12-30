using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>What a title goes by over the year (spec 053 §3.4).</summary>
    public enum TitleRead
    {
        /// <summary>Metres of cloth your mill made.</summary>
        Cloth = 0,

        /// <summary>What your crops and fruit sold for, at first-year prices (G11).</summary>
        Crops = 1,

        /// <summary>Graduates living in the town, and people of 7 and over who can read: the lower of the two.</summary>
        Learning = 2,

        /// <summary>The environment score (spec 026), the mean of the year's closes.</summary>
        Environment = 3,

        /// <summary>What other cities paid on your contracts, at first-year prices.</summary>
        Trade = 4,
    }

    /// <summary>One title a City can earn for a year (spec 053 §3.4): its goal, and what it gives; a gift it doesn't have is 0.</summary>
    public sealed class TitleDef
    {
        public string Id { get; internal set; }
        public TitleRead Read { get; internal set; }

        /// <summary>Metres, year-0 money, graduates or points, by <see cref="Read"/>.</summary>
        public long Goal { get; internal set; }

        /// <summary>The share of people of 7 and over who must read, for <see cref="TitleRead.Learning"/>.</summary>
        public Fixed Readers { get; internal set; }

        /// <summary>How much more your cloth sells for, the trader pays for your crops, and a contract signed that year pays.</summary>
        public Fixed ClothPrice { get; internal set; }
        public Fixed CropPrice { get; internal set; }
        public Fixed ContractPrice { get; internal set; }

        /// <summary>Points of happiness for every family, and how much sooner families come.</summary>
        public int Happiness { get; internal set; }
        public Fixed Pull { get; internal set; }

        /// <summary>How much less often people fall ill, and how many more guests the hotel has.</summary>
        public Fixed Sickness { get; internal set; }
        public Fixed Guests { get; internal set; }
    }

    /// <summary>The City's titles (spec 053 §3.4, <c>titles.json</c>), in the order that breaks a tie.</summary>
    public sealed class TitleDefs
    {
        public IReadOnlyList<TitleDef> Titles { get; internal set; }

        public TitleDef Of(string id) { foreach (TitleDef t in Titles) if (t.Id == id) return t; return null; }
    }
}
