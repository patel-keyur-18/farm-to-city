using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// River floods and the embankment (spec 043 §3.3, US-318, ADR 0278). The flood plain is the low land within a few acres of the river (not hill or forest). A flood there takes a
    /// share of ground-floor families' savings, spoils a business's stock and shuts it, takes a share of the sown crop and stops the treatment and sewage plants; Prepare halves
    /// each, and the district's embankment (your town pays its share) leaves a quarter and keeps the plants working.
    /// </summary>
    public static class FloodRules
    {
        public const string Job = "embankment.build";

        public static FloodDef Def(Simulation sim) { return sim.Config.Game.Events.FloodDef; }

        public static EmbankmentDef Embankment(Simulation sim) { return sim.Config.Game.Town?.Embankment; }

        public static bool OnPlain(Simulation sim, int tile)
        {
            Terrain terrain = sim.State.Land.Tiles[tile].Terrain;
            if (terrain == Terrain.River || terrain == Terrain.Hill || terrain == Terrain.Forest) return false;
            MapDef map = sim.Config.Game.Map;
            int reach = Def(sim).Reach, x = map.X(tile), y = map.Y(tile);
            for (int dx = -reach; dx <= reach; dx++)
                for (int dy = -reach; dy <= reach; dy++)
                {
                    int at = map.TileAt(x + dx, y + dy);
                    if (at >= 0 && sim.State.Land.Tiles[at].Terrain == Terrain.River) return true;
                }
            return false;
        }

        // ---- the embankment ----

        public static DistrictBuildState State(Simulation sim) { return sim.State.Township.Embankment; }

        public static bool On(Simulation sim) { return Embankment(sim) != null && sim.State.Township != null; }

        public static bool IsOpen(Simulation sim) { return On(sim) && State(sim).Status == DistrictBuildStatus.Open; }

        /// <summary>Open and its upkeep paid (the utilities' floor): it counts.</summary>
        public static bool Protects(Simulation sim) { return IsOpen(sim) && UtilityRules.Condition(sim) >= UtilityRules.Defs(sim).MinCondition; }

        public static long Cost(Simulation sim) { return MarketRules.Indexed(sim, Embankment(sim).Cost); }

        public static long Upkeep(Simulation sim) { return MarketRules.Indexed(sim, Embankment(sim).Upkeep); }

        public static RejectReason CanCommission(Simulation sim)
        {
            if (!TownshipRules.TownReached(sim)) return RejectReason.EraLocked;
            return State(sim).Status != DistrictBuildStatus.None ? RejectReason.AlreadyBuilt : RejectReason.None;
        }

        internal static void OnCommissioned(Simulation sim, long share)
        {
            DistrictBuildState s = State(sim);
            long now = sim.State.Clock.SimTime;
            s.Status = DistrictBuildStatus.Building;
            s.StartedAt = now;
            s.ReadyAt = now + Embankment(sim).BuildHours * 3600L;
            s.Share = share;
            s.JobId = sim.ScheduleJob(Job, 0, s.ReadyAt).Id;
        }

        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                DistrictBuildState s = State(sim);
                sim.CompleteJob(job);
                if (s.Status != DistrictBuildStatus.Building) return;
                s.Status = DistrictBuildStatus.Open;
                s.JobId = 0;
                sim.Emit(new EmbankmentOpened(sim.State.Clock.SimTime));
            }
        }

        // ---- the flood ----

        /// <summary>The share of every loss a flood takes now: all of it, half if you Prepared, and a quarter of that behind the embankment.</summary>
        public static Fixed Factor(Simulation sim, bool prepared)
        {
            FloodDef d = Def(sim);
            return (prepared ? d.PrepareFactor : Fixed.One) * (Protects(sim) ? Fixed.One - (Fixed.One - d.EmbankmentFactor) * RepairRules.Strength(sim, RepairRules.Embankment) : Fixed.One); // a worn bank holds less back (spec 046)
        }

        /// <summary>What a flood could reach today: families on the ground floor of the plain, your open businesses there and your sown acres.</summary>
        public static void AtRisk(Simulation sim, out int families, out int businesses, out int acres)
        {
            families = businesses = acres = 0;
            if (sim.State.Citizens != null)
                foreach (Household x in sim.State.Citizens.Households)
                {
                    Building home = sim.State.Land.Buildings.Find(b => b.Id == x.HomeId);
                    if (home != null && home.TileId >= 0 && OnPlain(sim, home.TileId) && !Upstairs(home, x)) families++;
                }
            if (sim.State.Businesses != null)
                foreach (Business.Business b in sim.State.Businesses.Businesses)
                    if (b.Status == BusinessStatus.Open && b.TileId >= 0 && OnPlain(sim, b.TileId)) businesses++;
            foreach (Crop c in EventRules.Standing(sim)) if (OnPlain(sim, c.TileId)) acres++;
        }

        private static bool Upstairs(Building b, Household x) { return b.Layout != HouseLayout.OneFamily && x.Flat >= 3; }

        internal static void Strikes(Simulation sim, EventsState s, long now, bool prepared)
        {
            FloodDef d = Def(sim);
            Fixed factor = Factor(sim, prepared);
            int def = EventRules.Def(sim).IndexOf(EventsDef.Flood);
            int families = 0, businesses = 0, fields = 0;
            if (sim.State.Citizens != null)
                foreach (Household x in sim.State.Citizens.Households)
                {
                    Building home = sim.State.Land.Buildings.Find(b => b.Id == x.HomeId);
                    if (home == null || home.TileId < 0 || !OnPlain(sim, home.TileId) || Upstairs(home, x)) continue;
                    long loss = Money.MulRate(x.Savings, d.SavingsShare * factor);
                    x.Savings -= loss;
                    if (loss > 0) families++;
                }
            if (sim.State.Businesses != null)
                foreach (Business.Business b in sim.State.Businesses.Businesses)
                {
                    if (b.Status != BusinessStatus.Open || b.TileId < 0 || !OnPlain(sim, b.TileId)) continue;
                    for (int g = 0; g < b.Stock.Length; g++)
                        if (b.Stock[g] > 0) BusinessRules.Spoil(sim, b, g, (factor * d.StockShare).MulRatio(b.Stock[g], 1).RoundToLong());
                    if (b.Yard > 0) KilnRules.Lose(sim, b, (factor * d.StockShare).MulRatio(b.Yard, 1).RoundToLong());
                    long hours = factor.MulRatio(d.ShutDays * 24, 1).RoundToLong();
                    s.Effects.Add(new EventEffect { Kind = EventEffect.Shut, Code = EventEffect.ShutBusiness, Target = b.Id, Until = now + hours * 3600, Def = def });
                    businesses++;
                }
            ShopHouseRules.Flooded(sim, factor, d.StockShare);
            Fixed keep = Fixed.One - d.CropShare * factor;
            foreach (Crop c in EventRules.Standing(sim))
            {
                if (!OnPlain(sim, c.TileId)) continue;
                c.EventHealth = c.EventHealth * keep;
                c.HitBy = def + 1;
                fields++;
            }
            if (!Protects(sim)) // the embankment keeps the plants dry
            {
                long hours = (prepared ? d.PrepareFactor : Fixed.One).MulRatio(d.PlantDays * 24, 1).RoundToLong();
                s.Effects.Add(new EventEffect { Kind = EventEffect.Flag, Code = EventRules.PlantsFlooded, Until = now + hours * 3600, Def = def });
            }
            sim.Emit(new FloodStruck(now, families, businesses, fields, prepared, Protects(sim)));
        }
    }
}
