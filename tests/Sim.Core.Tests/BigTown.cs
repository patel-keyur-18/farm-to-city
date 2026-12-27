using System.Linq;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.People;

namespace Sim.Core.Tests
{
    /// <summary>
    /// A City-sized town made by hand (US-343, spec 047 §3.6): the Town era's town with builders' houses of four flats on its farm acres, each
    /// let to a family that comes as families come. 600 days of play in a second.
    /// </summary>
    internal static class BigTown
    {
        public static Simulation Of(int people, ulong seed = 42)
        {
            Simulation sim = Uses.Town(seed);
            Fill(sim, people);
            sim.DrainEvents();
            return sim;
        }

        public static void Fill(Simulation sim, int people)
        {
            LandState land = sim.State.Land;
            foreach (Tile tile in land.Tiles)
            {
                if (sim.State.Citizens.Population >= people) return;
                Parcel p = land.Parcels[tile.ParcelId];
                if (tile.Terrain != Terrain.Farm || p.Protected || p.Owned || sim.Config.Game.Map.Parcels[p.Id].Estate) continue;
                p.BuilderOwned = true;
                p.InPlan = true;
                for (int n = land.Buildings.Count(b => b.TileId == tile.Id); n < 2; n++)
                {
                    var b = new Building { Id = land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = tile.Id, Owner = 1, Pucca = true, Layout = HouseLayout.Flats };
                    land.Buildings.Add(b);
                    for (int flat = 0; flat < 4 && sim.State.Citizens.Population < people; flat++) MigrationRules.Arrive(sim, b);
                }
            }
        }
    }
}
