using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>One step of the founder's home (spec 034 §3.3): what it opens with, what it costs and what it gives. Step 0 is the inherited hut.</summary>
    public sealed class HomeStepDef
    {
        /// <summary>"hut", "khaprail", "pucca", "haveli": the map's picture is <c>home_{id}</c> (the hut's is <c>hut</c>).</summary>
        public string Id { get; }

        /// <summary>Index into the eras: the step opens in this era or later.</summary>
        public int Era { get; }

        /// <summary>Money (1/100 coin) at price index 1.00, paid upfront × the index; 0 for the hut and for a project (its quote is the cost).</summary>
        public long Cost { get; }

        /// <summary>Hours from payment to the new home (a project's are its construction kind's, counted once its materials are in).</summary>
        public int BuildHours { get; }

        public long StoreCapacityKg { get; }
        public Fixed RestRecovery { get; }
        public int GardenBeds { get; }

        /// <summary>Room for the founder's family (spec 035 reads it; nothing does in spec 034).</summary>
        public int FamilyRoom { get; }

        /// <summary>Points added to the town's Livability score from the Township (spec 034 §3.3).</summary>
        public int Livability { get; }

        /// <summary>Seasons the home's book value is spread over from this step's completion.</summary>
        public int UsefulLifeSeasons { get; }

        /// <summary>Money at index 1.00: the home's assessed value for the house tax (the owner's choice at US-290: taxed by the step).</summary>
        public long Value { get; }

        /// <summary>Bricks the step's price includes (the pucca's 8,000): bricks in your kiln's yard are used first, at their cost.</summary>
        public long Bricks { get; }

        /// <summary>A construction kind built with materials and masons (the haveli's <c>founder_haveli</c>), or null for a paid step.</summary>
        public string Project { get; }

        public bool IsProject { get { return Project != null; } }

        public HomeStepDef(string id, int era, long cost, int buildHours, long storeCapacityKg, Fixed restRecovery, int gardenBeds, int familyRoom,
            int livability, int usefulLifeSeasons, long value, long bricks, string project)
        {
            Id = id;
            Era = era;
            Cost = cost;
            BuildHours = buildHours;
            StoreCapacityKg = storeCapacityKg;
            RestRecovery = restRecovery;
            GardenBeds = gardenBeds;
            FamilyRoom = familyRoom;
            Livability = livability;
            UsefulLifeSeasons = usefulLifeSeasons;
            Value = value;
            Bricks = bricks;
            Project = project;
        }
    }

    /// <summary>The founder's home ladder from <c>buildings.json</c>'s <c>founderHome</c> (spec 034 §3.3, US-290).</summary>
    public sealed class HomeDefs
    {
        public IReadOnlyList<HomeStepDef> Steps { get; }

        /// <summary>Index into <see cref="GameDefs.Buildings"/> of the hut the steps are built on.</summary>
        public int Hut { get; }

        public HomeDefs(IReadOnlyList<HomeStepDef> steps, int hut)
        {
            Steps = steps;
            Hut = hut;
        }
    }
}
