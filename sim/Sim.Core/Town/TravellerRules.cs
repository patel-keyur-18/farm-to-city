using Sim.Core.Definitions;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// Highway travellers (spec 043 §3.4, US-319, ADR 0284): from the Town, while the main road is paved, about 40 a real night stop (22.8 nights a
    /// game day), fewer on a bad road and more with tourism promotion. Each eats one meal and drinks one tea in town, and needs a bed for the night.
    /// </summary>
    public static class TravellerRules
    {
        public static int MainRoad(Simulation sim)
        {
            var roads = RoadWayRules.Def(sim)?.Roads;
            if (roads != null)
                for (int i = 0; i < roads.Count; i++) if (roads[i].Id == "main") return i;
            return -1;
        }

        private static HotelDef Def(Simulation sim)
        {
            foreach (BusinessTypeDef t in sim.Config.Game.Businesses.Types) if (t.IsHotel) return t.Hotel;
            return null;
        }

        /// <summary>Travellers a game day on a good road without tourism: what a hotel's share of them is measured against.</summary>
        public static long Usual(Simulation sim)
        {
            HotelDef d = Def(sim);
            return d == null ? 0 : (Fixed.FromInt(d.TravellersPerNight) * sim.Config.Game.Population.RealDaysPerGameDay).RoundToLong();
        }

        /// <summary>Who stops today: 0 before the Town or without a paved main road; times its bus factor by condition; +60% with tourism promotion.</summary>
        public static long PerGameDay(Simulation sim) { return Stopping(sim, Promoted(sim)); }

        /// <summary>Who would stop today with tourism promotion or without it.</summary>
        public static long Stopping(Simulation sim, bool promoted)
        {
            if (sim.State.Township == null || !TownshipRules.TownReached(sim) || !RoadWayRules.On(sim)) return 0;
            int main = MainRoad(sim);
            if (main < 0 || !RoadWayRules.Paved(sim, main)) return 0;
            Fixed n = Fixed.FromInt((int)Usual(sim)) * RoadWayRules.BusFactor(sim, main);
            if (promoted) n *= Fixed.One + PolicyRules.Def(sim).TourismTravellers;
            return n.RoundToLong();
        }

        private static bool Promoted(Simulation sim) { return TreasuryRules.IsOpen(sim) && PolicyRules.Effective(sim, PolicyId.Tourism); }

        /// <summary>Happiness a home within the square's reach loses to the crowds while tourism promotion runs.</summary>
        public static int Crowding(Simulation sim, int homeTile)
        {
            if (!Promoted(sim) || sim.Config.Game.Shops == null || homeTile < 0) return 0;
            return CoverageRules.Within(sim, homeTile, sim.Config.Game.Shops.SquareTile, sim.Config.Game.Township.LandValue.SquareReach) ? PolicyRules.Def(sim).TourismCrowding : 0;
        }
    }
}
