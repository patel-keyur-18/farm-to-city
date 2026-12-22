using System;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// The conflict score and scandal (spec 041 §3.9, US-167, ADR 0253). As the chair, a work that raises the value of your own acres, widening the town plan onto your land and a tender your firm
    /// wins each add points; at each close the score fades. At your first live moment after a close, above 40 a scandal breaks with a chance of (score − 40) per cent: a newspaper card,
    /// approval −8, −8 on this term's report card, the score halves; above 70 an inquiry also holds the next close's grant. Nothing you do in opposition adds.
    /// </summary>
    public static class ConflictRules
    {
        private static ElectionDef Def(Simulation sim) { return sim.Config.Game?.Elections; }
        private static PoliticsState State(Simulation sim) { return ElectionRules.State(sim); }

        /// <summary>The score counts: the Town stands and you hold the chair.</summary>
        public static bool Counts(Simulation sim) { return ElectionRules.On(sim) && !ElectionRules.InOpposition(sim); }

        public static int Score(Simulation sim) { return ElectionRules.On(sim) ? State(sim).Conflict : 0; }

        /// <summary>The chance (per cent) a close brings a scandal now: the score over the bar.</summary>
        public static int Chance(Simulation sim) { return ElectionRules.On(sim) ? Math.Max(0, State(sim).Conflict - Def(sim).Threshold) : 0; }

        /// <summary>Adds points as the chair, capped; says so.</summary>
        internal static void Add(Simulation sim, int points, string why)
        {
            if (points <= 0 || !Counts(sim)) return;
            PoliticsState s = State(sim);
            s.Conflict = Math.Min(Def(sim).Cap, s.Conflict + points);
            sim.Emit(new ConflictChanged(sim.State.Clock.SimTime, points, s.Conflict, why));
        }

        // ---- your share of a work ----

        /// <summary>The points a share earns: 50% or more, 25% or more, else none.</summary>
        public static int PointsOf(Simulation sim, int share)
        {
            ElectionDef d = Def(sim);
            return share >= d.ShareHigh ? d.PointsHigh : share >= d.ShareMid ? d.PointsMid : 0;
        }

        /// <summary>
        /// Your share (per cent) of what a work gives land: your acres' land-value gain ÷ all acres' gain, read on a copy with the work standing; the junction's is your gain ÷ (your gain + terminal fees).
        /// −1 when the work doesn't raise land value (a hall, a playground, a watchman's post, a collection post): it serves people, not land.
        /// </summary>
        public static int Share(Simulation sim, string workId)
        {
            if (!ElectionRules.On(sim)) return -1;
            if (HighwayRules.IsWork(sim, workId))
            {
                long gain = HighwayRules.Gain(sim), fee = HighwayRules.Fee(sim);
                return gain <= 0 ? 0 : (int)(gain * 100 / (gain + fee));
            }
            if (!LandValueRules.On(sim)) return -1;
            int lane = LaneRules.OfWork(sim, workId), utility = UtilityRules.OfWork(sim, workId);
            if (lane < 0 && utility != UtilityDef.Tower && utility != UtilityDef.Drains && utility != UtilityDef.Treatment && utility != UtilityDef.Sewage) return -1; // it serves people, not land
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
            if (lane >= 0) LaneRules.OnCommissioned(copy, lane);
            else UtilityRules.OnBuilt(copy, workId);
            return LandShare(sim, copy);
        }

        /// <summary>The points paving this road now would add: your share of the land its paved surface lifts.</summary>
        public static int RoadPoints(Simulation sim, int road)
        {
            if (!Counts(sim) || !LandValueRules.On(sim)) return 0;
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
            RoadWayRules.SetPaved(copy, road, false);
            int share = LandShare(sim, copy);
            return share < 0 ? 0 : PointsOf(sim, share);
        }

        /// <summary>Your share (per cent) of the land-value gain between two states of one town; −1 when nothing gains.</summary>
        internal static int LandShare(Simulation before, Simulation after)
        {
            long yours = 0, all = 0;
            Land.LandState land = before.State.Land;
            for (int i = 0; i < land.Tiles.Count; i++)
            {
                long gain = (LandValueRules.Compute(after, i) - LandValueRules.Compute(before, i)).Raw;
                if (gain <= 0) continue;
                all += gain;
                if (land.Parcels[land.Tiles[i].ParcelId].Owned) yours += gain;
            }
            return all == 0 ? -1 : (int)(yours * 100 / all);
        }

        /// <summary>The points commissioning this work now would add (0 for a work with no share, or when you are not the chair).</summary>
        public static int WorkPoints(Simulation sim, string workId)
        {
            if (!Counts(sim)) return 0;
            int share = Share(sim, workId);
            return share < 0 ? 0 : PointsOf(sim, share);
        }

        // ---- the close, the roll and the scandal ----

        /// <summary>At each close: in the chair a roll is owed at your first live moment (the score fades then); in opposition it only fades.</summary>
        internal static void AtClose(Simulation sim)
        {
            if (!ElectionRules.On(sim)) return;
            PoliticsState s = State(sim);
            if (ElectionRules.InOpposition(sim)) { s.Conflict = Math.Max(0, s.Conflict - Def(sim).Fade); s.ClosesToRoll = 0; return; }
            if (s.TownFormedAt >= 0) s.ClosesToRoll++;
        }

        /// <summary>Hourly, and on return from away: the one roll owed, at the first moment you are here.</summary>
        internal static void Hourly(Simulation sim)
        {
            if (!ElectionRules.On(sim) || sim.State.Clock.IsAway) return;
            PoliticsState s = State(sim);
            if (s.ClosesToRoll <= 0) return;
            int closes = s.ClosesToRoll;
            s.ClosesToRoll = 0;
            if (ElectionRules.InOpposition(sim)) return;
            ElectionDef d = Def(sim);
            long now = sim.State.Clock.SimTime;
            int score = s.Conflict, chance = Math.Max(0, score - d.Threshold);
            bool scandal = chance > 0 && (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Scandals, (ulong)(now / ClockDef.SecondsPerDay), 1), 100) < chance;
            if (scandal)
            {
                bool inquiry = score > d.InquiryAbove;
                s.TermScandals++;
                s.ScandalUnseen = true; s.ScandalScore = score; s.ScandalInquiry = inquiry;
                if (inquiry) s.HoldNextGrant = true;
                s.Conflict = score / 2;
                TownLifeState life = TownLifeRules.State(sim);
                if (life != null && life.Read) life.Approval = life.Approval - Fixed.FromInt(d.ScandalApproval) < Fixed.Zero ? Fixed.Zero : life.Approval - Fixed.FromInt(d.ScandalApproval);
                sim.Emit(new Scandal(now, score, inquiry));
            }
            s.Conflict = Math.Max(0, s.Conflict - d.Fade * closes);
            if (s.Conflict != score) sim.Emit(new ConflictChanged(now, s.Conflict - score, s.Conflict, scandal ? "scandal" : "fade"));
        }

        /// <summary>Sees the newspaper card: it doesn't show again.</summary>
        internal static RejectReason See(Simulation sim)
        {
            if (!ElectionRules.On(sim) || !State(sim).ScandalUnseen) return RejectReason.NoScandal;
            State(sim).ScandalUnseen = false;
            return RejectReason.None;
        }
    }
}
