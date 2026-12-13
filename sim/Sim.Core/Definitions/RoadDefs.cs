using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>A paved road's condition, best first (spec 039 §3.2): neglect drops it one step a close, never below gravel.</summary>
    public enum RoadCondition
    {
        Paved = 0,
        Worn = 1,
        Potholed = 2,
        Gravel = 3,
    }

    /// <summary>What a condition changes (spec 039 §3.3): haulage and truck cost, bus trips, land value along the road and the trader's transport cost on the main road.</summary>
    public sealed class RoadConditionDef
    {
        public string Id { get; }
        public Fixed Haulage { get; }
        public Fixed Bus { get; }
        public Fixed LandValue { get; }
        public Fixed Trader { get; }

        public RoadConditionDef(string id, Fixed haulage, Fixed bus, Fixed landValue, Fixed trader)
        {
            Id = id;
            Haulage = haulage;
            Bus = bus;
            LandValue = landValue;
            Trader = trader;
        }
    }

    /// <summary>One of the town's six named roads (spec 039 §3.1): its acres, its upkeep a season and its renewal an acre.</summary>
    public sealed class RoadWayDef
    {
        public string Id { get; }
        public string NameKey { get; }
        public IReadOnlyList<int> Tiles { get; }

        /// <summary>Year-0 coins a season for a road that is not the main road (its line in the Roads department); 0 for the main road, whose upkeep is the link road's own line.</summary>
        public long Upkeep { get; }

        /// <summary>Year-0 coins an open acre each renewal.</summary>
        public long RenewalPerAcre { get; }

        /// <summary>The gravel lane whose sections are charged when the road is paved ("lane_w" for the west road), or null.</summary>
        public string Lane { get; }

        /// <summary>"link" for the main road (paved by the link road's petition, spec 023), "town" for the estate road (paved by the district with the estate), else null.</summary>
        public string Paved { get; }

        public RoadWayDef(string id, string nameKey, IReadOnlyList<int> tiles, long upkeep, long renewalPerAcre, string lane, string paved)
        {
            Id = id;
            NameKey = nameKey;
            Tiles = new List<int>(tiles).AsReadOnly();
            Upkeep = upkeep;
            RenewalPerAcre = renewalPerAcre;
            Lane = lane;
            Paved = paved;
        }
    }

    /// <summary><c>roads.json</c> (spec 039 §4): the six roads, the district's share and wait, the renewal clock and what each condition changes.</summary>
    public sealed class RoadsDef
    {
        public Fixed CouncilShare { get; }
        public int SanctionDays { get; }
        public int RenewalSeasons { get; }
        public int RepairHours { get; }
        public int LifeSeasons { get; }

        /// <summary>How near (acres) a household must live to a potholed paved road to join the <i>Fix the road</i> petition (spec 039 §3.3).</summary>
        public int PetitionReach { get; }
        public IReadOnlyList<RoadConditionDef> Conditions { get; }
        public IReadOnlyList<RoadWayDef> Roads { get; }

        public RoadsDef(Fixed councilShare, int sanctionDays, int renewalSeasons, int repairHours, int lifeSeasons, int petitionReach, IReadOnlyList<RoadConditionDef> conditions, IReadOnlyList<RoadWayDef> roads)
        {
            CouncilShare = councilShare;
            SanctionDays = sanctionDays;
            RenewalSeasons = renewalSeasons;
            RepairHours = repairHours;
            LifeSeasons = lifeSeasons;
            PetitionReach = petitionReach;
            Conditions = new List<RoadConditionDef>(conditions).AsReadOnly();
            Roads = new List<RoadWayDef>(roads).AsReadOnly();
        }

        public int IndexOf(string id)
        {
            for (int i = 0; i < Roads.Count; i++) if (Roads[i].Id == id) return i;
            return -1;
        }

        public const string MainId = "main";
    }
}
