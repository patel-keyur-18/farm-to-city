using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>One public building's enlarging (spec 047 §3.5): the steps done, and when the district's work on the next one is done (0: none, or it is a build of the town's own).</summary>
    public sealed class EnlargeState
    {
        public int Step { get; internal set; }
        public long ReadyAt { get; internal set; }

        internal bool IsDefault { get { return Step == 0 && ReadyAt == 0; } }

        internal EnlargeState Clone() { return (EnlargeState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h) { h.WriteInt(Step); h.WriteLong(ReadyAt); }

        internal static EnlargeState ReadFrom(SaveReader r) { return new EnlargeState { Step = r.ReadInt(), ReadyAt = r.ReadLong() }; }
    }

    /// <summary>
    /// Public buildings enlarged where they stand (US-346, spec 047 §3.5): each step is a work of the treasury, made at load from <c>town.json</c>'s <c>enlarge</c>, so it is paid for,
    /// tendered, borrowed for and granted like any work. A building goes on serving as before while its next step is built; its upkeep and big repairs grow with its price.
    /// Buildings are counted as <see cref="RepairRules"/> counts them.
    /// </summary>
    public static class EnlargeRules
    {
        public static EnlargeDef Def(Simulation sim) { return sim.Config.Game?.Town?.Enlarge; }

        /// <summary>The building's steps, or null when it isn't enlarged.</summary>
        public static EnlargeBuildingDef Of(Simulation sim, int building)
        {
            EnlargeDef d = Def(sim);
            if (d != null && sim.State.Township != null) foreach (EnlargeBuildingDef b in d.Buildings) if (b.Building == building) return b;
            return null;
        }

        /// <summary>The building a step's work belongs to, and which step it is (0 the first); −1 for any other work.</summary>
        public static int OfWork(Simulation sim, string workId, out int step)
        {
            step = -1;
            EnlargeDef d = Def(sim);
            if (d == null || sim.State.Township == null) return -1;
            foreach (EnlargeBuildingDef b in d.Buildings)
                for (int i = 0; i < b.Works.Count; i++) if (b.Works[i] == workId) { step = i; return b.Building; }
            return -1;
        }

        public static EnlargeState State(Simulation sim, int building) { return sim.State.Township.Enlarged[building]; }

        /// <summary>The next step's work, or null at the last size (or for a building that isn't enlarged).</summary>
        public static string Next(Simulation sim, int building)
        {
            EnlargeBuildingDef b = Of(sim, building);
            return b == null || State(sim, building).Step >= b.Works.Count ? null : b.Works[State(sim, building).Step];
        }

        /// <summary>Its next step is being built: by the town's masons, or by the district.</summary>
        public static bool Underway(Simulation sim, int building)
        {
            string next = Next(sim, building);
            return next != null && (State(sim, building).ReadyAt > 0 || ConstructionRules.Pending(sim, next));
        }

        // ---- what it holds, and how full it is ----

        /// <summary>What the building serves with its steps; <paramref name="built"/> is what it was built for.</summary>
        public static int Places(Simulation sim, int building, int built)
        {
            EnlargeBuildingDef b = Of(sim, building);
            return b == null ? built : PlacesAt(b, State(sim, building).Step);
        }

        public static int PlacesAt(EnlargeBuildingDef b, int step) { return step == 0 ? b.Built : b.Steps[step - 1]; }

        /// <summary>The room it gives today: the clinic's with its trained nurses and your private clinic beside it.</summary>
        public static int Room(Simulation sim, int building)
        {
            return building == RepairRules.Clinic ? ClinicRules.Capacity(sim) : Places(sim, building, Of(sim, building).Built);
        }

        /// <summary>Who uses it: children, teenagers who can go, or everybody.</summary>
        public static int Users(Simulation sim, int building)
        {
            return building == RepairRules.Playground ? CivicRules.Children(sim)
                : building == RepairRules.Secondary ? SecondarySchoolRules.Wanting(sim, People.CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime)).Count + SecondarySchoolRules.CohortTeens(sim)
                : TreasuryRules.Residents(sim);
        }

        /// <summary>At least the content's share of it is used: its page's button turns green and the treasury's page counts it.</summary>
        public static bool NearlyFull(Simulation sim, int building)
        {
            return Fixed.FromInt(Users(sim, building)) >= Fixed.FromInt(Room(sim, building)) * Def(sim).SuggestAt;
        }

        public static bool TooSmall(Simulation sim, int building) { return Users(sim, building) > Room(sim, building); }

        /// <summary>The standing buildings that are nearly full or too small and can be enlarged now or are being, the fullest first.</summary>
        public static List<int> Crowded(Simulation sim)
        {
            var list = new List<int>();
            if (Def(sim) == null || !TreasuryRules.IsOpen(sim)) return list;
            foreach (EnlargeBuildingDef b in Def(sim).Buildings)
            {
                string next = Next(sim, b.Building);
                if (next == null || !RepairRules.InUse(sim, b.Building) || !NearlyFull(sim, b.Building)) continue;
                if (!Underway(sim, b.Building) && CanCommission(sim, next) != RejectReason.None) continue;
                long users = Users(sim, b.Building), room = Room(sim, b.Building);
                int at = list.Count;
                while (at > 0 && users * Room(sim, list[at - 1]) > (long)Users(sim, list[at - 1]) * room) at--;
                list.Insert(at, b.Building);
            }
            return list;
        }

        // ---- what a step costs to keep ----

        /// <summary>A yearly or season cost grown with the building's price: the amount, and <c>share</c> of it for the places added over those it was built with.</summary>
        public static long Grown(Simulation sim, int building, long amount)
        {
            EnlargeBuildingDef b = Of(sim, building);
            return b == null ? amount : GrownAt(sim, b, State(sim, building).Step, amount);
        }

        public static long GrownAt(Simulation sim, EnlargeBuildingDef b, int step, long amount)
        {
            return amount + Money.MulRate(amount * (PlacesAt(b, step) - b.Built) / b.Built, Def(sim).Share);
        }

        /// <summary>The building whose upkeep a treasury line pays, or −1 (a wage, a policy, a road or a building that isn't enlarged).</summary>
        private static int OfLine(LineDef line)
        {
            if (line.Wage) return -1;
            switch (line.Requires)
            {
                case LineRequires.ClinicOpen: return RepairRules.Clinic;
                case LineRequires.Secondary: return RepairRules.Secondary;
                case LineRequires.Police: return RepairRules.Police;
                case LineRequires.CivicBuilt: return RepairRules.OfCivic(line.Civic);
                case LineRequires.UtilityBuilt: return RepairRules.OfUtility(line.Utility);
                default: return -1;
            }
        }

        /// <summary>A line's amount with its building's steps.</summary>
        internal static long OnLine(Simulation sim, LineDef line, long amount)
        {
            int building = OfLine(line);
            return building < 0 ? amount : Grown(sim, building, amount);
        }

        /// <summary>What the next step adds to its department a season: the upkeep's growth.</summary>
        public static long Adds(Simulation sim, int building)
        {
            int step = State(sim, building).Step;
            return UpkeepAt(sim, building, step + 1) - UpkeepAt(sim, building, step);
        }

        /// <summary>The building's upkeep a season with so many of its steps, at today's prices.</summary>
        public static long UpkeepAt(Simulation sim, int building, int step)
        {
            foreach (LineDef l in TreasuryRules.Def(sim).Lines) if (OfLine(l) == building) return GrownAt(sim, Of(sim, building), step, Market.MarketRules.Indexed(sim, l.Amount));
            return 0;
        }

        /// <summary>The department that pays its upkeep.</summary>
        public static int Department(Simulation sim, int building)
        {
            foreach (LineDef l in TreasuryRules.Def(sim).Lines) if (OfLine(l) == building) return l.Department;
            return -1;
        }

        // ---- the work ----

        /// <summary>Why a step can't be started now, or None: it stands, its steps in order, one at a time, from its era (the clinic from the Township, the rest from the Town).</summary>
        public static RejectReason CanCommission(Simulation sim, string workId)
        {
            int building = OfWork(sim, workId, out int step);
            if (!RepairRules.Stands(sim, building)) return RejectReason.BuildFirst;
            if (building == RepairRules.Clinic ? !TownshipRules.Reached(sim) : !TownshipRules.TownReached(sim)) return RejectReason.EraLocked;
            if (step < State(sim, building).Step) return RejectReason.AlreadyBuilt;
            if (step > State(sim, building).Step) return RejectReason.StepBefore;
            return Underway(sim, building) ? RejectReason.BeingEnlarged : RejectReason.None;
        }

        /// <summary>The district's own builds have no materials from the town's day: it is done after the content's hours.</summary>
        internal static void OnCommissioned(Simulation sim, int building) { State(sim, building).ReadyAt = sim.State.Clock.SimTime + Def(sim).Hours * 3600L; }

        internal static void Hourly(Simulation sim)
        {
            if (Def(sim) == null || sim.State.Township == null) return;
            foreach (EnlargeBuildingDef b in Def(sim).Buildings)
            {
                EnlargeState s = State(sim, b.Building);
                if (s.ReadyAt > 0 && sim.State.Clock.SimTime >= s.ReadyAt) OnBuilt(sim, b.Building);
            }
        }

        /// <summary>The step is done: more room from now, and its department's budget takes the upkeep's growth at once, as a new line's does (spec 021 §3.6).</summary>
        internal static void OnBuilt(Simulation sim, int building)
        {
            foreach (LineDef l in TreasuryRules.Def(sim).Lines) if (OfLine(l) == building) TreasuryRules.Grow(sim, l, Adds(sim, building));
            EnlargeState s = State(sim, building);
            s.Step++;
            s.ReadyAt = 0;
            sim.Emit(new BuildingEnlarged(sim.State.Clock.SimTime, building, PlacesAt(Of(sim, building), s.Step)));
        }

        /// <summary>The plot a step is built on: the building's own.</summary>
        public static int Tile(Simulation sim, int building)
        {
            int utility = RepairRules.UtilityAt(building);
            return utility >= 0 ? UtilityRules.Def(sim, utility).Tile : building == RepairRules.Clinic ? ClinicRules.Def(sim).Tile : building == RepairRules.Secondary ? SecondarySchoolRules.Def(sim).Tile
                : building == RepairRules.Police ? StationRules.Def(sim, StationRules.Police).Tile : CivicRules.Def(sim, building == RepairRules.Hall ? CivicDef.Hall : CivicDef.Playground).Tile;
        }
    }
}
