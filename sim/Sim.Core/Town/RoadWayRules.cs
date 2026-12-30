using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// The six named roads (spec 039 §3.1–§3.3, US-306): a petition to pave one (the district's share and a wait, or the treasury's whole price at once), its building by masons or the
    /// gang, its upkeep and its renewal every <c>renewalSeasons</c> paid by the Roads department, wear a step a close when either goes unpaid (a step missed while you are away waits
    /// for your return), <i>Repair now</i>, and what a condition changes. The main road is the link road's (spec 023): it is paved by that petition and wears and renews like the others.
    /// </summary>
    public static class RoadWayRules
    {
        public const string SanctionJob = "roadway.sanction";
        public const string RepairJob = "roadway.repair";
        public const string Kind = "pave_road";
        private const int RoadsDept = 3;

        public static RoadsDef Def(Simulation sim) { return sim.Config.Game?.Roads; }

        public static bool On(Simulation sim) { return Def(sim) != null && sim.State.Township != null && TownshipRules.Reached(sim); }

        public static int Count(Simulation sim) { return Def(sim)?.Roads.Count ?? 0; }

        /// <summary>A road's state, or a fresh unpaved one before the first <see cref="Mend"/>.</summary>
        public static RoadWayState Of(Simulation sim, int road)
        {
            List<RoadWayState> ways = sim.State.Township?.Roads.Ways;
            return ways != null && road >= 0 && road < ways.Count ? ways[road] : new RoadWayState();
        }

        public static bool Paved(Simulation sim, int road)
        {
            WayStatus s = Of(sim, road).Status;
            return s == WayStatus.Paved || s == WayStatus.Repairing;
        }

        public static RoadCondition Condition(Simulation sim, int road) { return (RoadCondition)Of(sim, road).Condition; }

        public static RoadConditionDef ConditionDef(Simulation sim, RoadCondition c) { return Def(sim).Conditions[(int)c]; }

        /// <summary>Makes the state a Township town needs and paves what comes paved: the main road once the link road stands, the estate road once the town has reached the Town (spec 039 §3.1). Idempotent; at load and at each hour.</summary>
        internal static void Mend(Simulation sim)
        {
            if (!On(sim)) return;
            RoadsDef d = Def(sim);
            List<RoadWayState> ways = sim.State.Township.Roads.Ways;
            while (ways.Count < d.Roads.Count) ways.Add(new RoadWayState());
            for (int i = 0; i < d.Roads.Count; i++)
            {
                RoadWayState w = ways[i];
                if (w.Status != WayStatus.Unpaved) continue;
                string how = d.Roads[i].Paved;
                if ((how == "link" && RoadRules.IsBuilt(sim)) || (how == "town" && TownshipRules.TownReached(sim))) SetPaved(sim, i, false);
            }
        }

        internal static void SetPaved(Simulation sim, int road, bool announce)
        {
            RoadWayState w = Of(sim, road);
            w.Status = WayStatus.Paved;
            w.Condition = (int)RoadCondition.Paved;
            w.RenewalDue = sim.Period + Def(sim).RenewalSeasons;
            w.JobId = 0;
            w.ProjectId = 0;
            w.Held = false;
            w.HeldWhy = 0;
            if (announce) sim.Emit(new RoadPaved(sim.State.Clock.SimTime, road));
        }

        // ---- the roads' acres and costs ----

        /// <summary>The acres of a road that are open now: the main road's ends are locked until the Town (spec 039 G9).</summary>
        public static int OpenAcres(Simulation sim, int road)
        {
            int n = 0;
            foreach (int t in Def(sim).Roads[road].Tiles) if (!LandRules.Locked(sim, sim.State.Land.Tiles[t].ParcelId)) n++;
            return n;
        }

        /// <summary>A road's routine upkeep a season at today's prices: the line of the Roads department (the main road's is the link road's own line).</summary>
        public static long Upkeep(Simulation sim, int road)
        {
            if (road == 0)
            {
                foreach (LineDef l in TreasuryRules.Def(sim).Lines) if (l.Requires == LineRequires.Road) return TreasuryRules.LineAmount(sim, l);
                return 0;
            }
            return MarketRules.Indexed(sim, Def(sim).Roads[road].Upkeep) * UpkeepTimes(sim, road);
        }

        /// <summary>An avenue costs so many times a road's upkeep and renewal (spec 053 §3.6), else 1.</summary>
        internal static int UpkeepTimes(Simulation sim, int road) { return Of(sim, road).Avenue ? Def(sim).Avenue.UpkeepTimes : 1; }

        /// <summary>The renewal's price today: open acres × the renewal an acre, twice for an avenue.</summary>
        public static long RenewalCost(Simulation sim, int road) { return MarketRules.Indexed(sim, Def(sim).Roads[road].RenewalPerAcre * OpenAcres(sim, road)) * UpkeepTimes(sim, road); }

        /// <summary>The seasons until the renewal's close counting from the next close (0 = the next close pays it); negative once overdue.</summary>
        public static long SeasonsToRenewal(Simulation sim, int road) { return Of(sim, road).RenewalDue - (sim.Period + 1); }

        /// <summary>
        /// Whether the renewal is on the Roads budget for the close that comes next (spec 039 §3.2: a season ahead, until paid). While the treasury closes the period has
        /// already moved on, so the close that is running is the one that counts.
        /// </summary>
        public static bool RenewalOn(Simulation sim, int road)
        {
            RoadWayState w = Of(sim, road);
            if (w.Status != WayStatus.Paved) return false;
            long next = TreasuryRules.State(sim)?.Closing == true ? sim.Period : sim.Period + 1;
            return next >= w.RenewalDue;
        }

        public static bool UpkeepOn(Simulation sim, int road) { return Of(sim, road).Status == WayStatus.Paved || Of(sim, road).Status == WayStatus.Repairing; }

        /// <summary>The road a line pays for, or -1.</summary>
        public static int WayOf(Simulation sim, LineDef line)
        {
            if (line.Requires == LineRequires.Road) return 0;
            return line.RoadId == null ? -1 : Def(sim).IndexOf(line.RoadId);
        }

        // ---- the petition ----

        /// <summary>The lane sections of the road not yet built (the west and east roads), each at its work's price.</summary>
        public static List<int> UnbuiltSections(Simulation sim, int road)
        {
            var list = new List<int>();
            string lane = Def(sim).Roads[road].Lane;
            if (lane == null) return list;
            var lanes = sim.Config.Game.Map.Lanes;
            for (int i = 0; i < lanes.Count; i++) if (lanes[i].Id.StartsWith(lane, StringComparison.Ordinal) && !LaneRules.BuiltSection(sim, i)) list.Add(i);
            return list;
        }

        public static long LaneCost(Simulation sim, int road)
        {
            long sum = 0;
            foreach (int s in UnbuiltSections(sim, road)) sum += LaneRules.Cost(sim, s);
            return sum;
        }

        public static BuildQuote Quote(Simulation sim, int road) { return ConstructionRules.Quote(sim, Kind, BuildProject.Town, OpenAcres(sim, road), false); }

        /// <summary>What the treasury pays now: the unbuilt lane sections, and the paving in full or its share.</summary>
        public static long Charge(Simulation sim, int road, bool full, long? paving = null)
        {
            if (paving == null) paving = Quote(sim, road).Total;
            return LaneCost(sim, road) + (full ? paving.Value : Money.MulRate(paving.Value, Def(sim).CouncilShare));
        }

        /// <summary>Why a road cannot be paved or repaired now (before the money), or None.</summary>
        public static RejectReason CanPave(Simulation sim, int road)
        {
            if (!On(sim) || road <= 0 || road >= Count(sim)) return RejectReason.InvalidArgument; // the main road is paved by the link road's petition
            if (!TreasuryRules.IsOpen(sim)) return RejectReason.NoTreasury;
            WayStatus s = Of(sim, road).Status;
            if (s == WayStatus.Paved || s == WayStatus.Repairing) return RejectReason.AlreadyBuilt;
            return s == WayStatus.Unpaved ? RejectReason.None : RejectReason.RoadBusy;
        }

        internal static RejectReason Pave(Simulation sim, int road, bool full, long gift, int tender = 0)
        {
            Mend(sim); // the state is read, never changed, by CanPave
            RejectReason why = CanPave(sim, road);
            if (why != RejectReason.None) return why;
            TreasuryState t = TreasuryRules.State(sim);
            BuildQuote estimate = Quote(sim, road);
            TenderResult tendered = null;
            if (tender != 0) // spec 041 §3.8, G29: the firm bids on the paving; the district's part goes to it too
            {
                RejectReason bid = TenderRules.Check(sim, TenderRules.Offer(sim, estimate), tender);
                if (bid != RejectReason.None) return bid;
                tendered = TenderRules.Decide(sim, "road_" + Def(sim).Roads[road].Id, estimate, tender);
            }
            int conflict = ConflictRules.RoadPoints(sim, road);
            long now = sim.State.Clock.SimTime, charge = Charge(sim, road, full, tendered != null ? tendered.Quote.Total : estimate.Total);
            RejectReason paid = Fund(sim, charge, gift);
            if (paid != RejectReason.None) return paid;
            RoadWayDef def = Def(sim).Roads[road];
            long lanes = 0;
            foreach (int sec in UnbuiltSections(sim, road)) // the lane sections come first, as the treasury's own works (spec 025 §3.4)
            {
                long cost = LaneRules.Cost(sim, sec);
                string work = sim.Config.Game.Map.Lanes[sec].Id;
                t.Ledger.Post(now, sim.Period, "ledger.townWorks", "works:" + work, new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));
                t.Works.Add(new WorkRecord { WorkId = work, Cost = cost, LifeSeasons = Def(sim).LifeSeasons, At = now });
                sim.Emit(new WorksCommissioned(now, work, cost));
                LaneRules.OnCommissioned(sim, sec);
                lanes += cost;
            }
            long paving = charge - lanes;
            if (paving > 0)
            {
                bool won = tendered != null && tendered.Won; // a won tender is disclosed in the town's books as related party, like a building's (spec 041 G29)
                t.Ledger.Post(now, sim.Period, won ? "ledger.townWorksTender" : "ledger.townWorks", (won ? "tender:road_" : "works:road_") + def.Id, new Posting(Account.Buildings, paving), new Posting(Account.Cash, -paving));
                t.Works.Add(new WorkRecord { WorkId = "road_" + def.Id, Cost = paving, LifeSeasons = Def(sim).LifeSeasons, At = now });
                sim.Emit(new WorksCommissioned(now, "road_" + def.Id, paving));
            }
            RoadWayState w = Of(sim, road);
            w.Paid = paving;
            w.Shared = !full;
            ConflictRules.Add(sim, conflict, "road_" + def.Id);
            if (tendered != null)
            {
                if (tendered.Won) { w.TenderPay = tendered.Price; Business.FirmRules.PayCouncil(sim, estimate.MasonDays, tendered.Price, "road:" + def.Id); }
                TenderRules.Announce(sim, "road_" + def.Id, tendered);
            }
            if (full || Def(sim).SanctionDays == 0) StartBuild(sim, road);
            else
            {
                w.Status = WayStatus.Sanctioning;
                w.JobId = sim.ScheduleJob(SanctionJob, road, now + Def(sim).SanctionDays * 86400L).Id;
            }
            return RejectReason.None;
        }

        /// <summary>The treasury's cash, topped up by a gift of yours in the same tap (spec 025 §3.1's card): no gift unless the work goes ahead.</summary>
        internal static RejectReason Fund(Simulation sim, long cost, long gift)
        {
            TreasuryState t = TreasuryRules.State(sim);
            if (gift > 0)
            {
                if (gift < TreasuryRules.Def(sim).GiftMinimum) return RejectReason.BelowGiftMinimum;
                if (!sim.State.Ledger.CanAfford(gift) || !t.Ledger.CanAfford(cost - gift)) return RejectReason.InsufficientFunds;
                TreasuryRules.Give(sim, gift);
            }
            return t.Ledger.CanAfford(cost) ? RejectReason.None : RejectReason.InsufficientFunds;
        }

        private static void StartBuild(Simulation sim, int road)
        {
            RoadWayState w = Of(sim, road);
            BuildQuote q = Quote(sim, road);
            if (w.TenderPay > 0) // a won tender: your firm builds it at its price, paid and its days taken already (G29)
            {
                Business.FirmOffer f = Business.FirmRules.Offer(sim, BuildProject.Town, q.MasonDays, true);
                q.Firm = true; q.Served = true; q.FirmWhy = Business.FirmWhy.Takes; q.MasonPay = w.TenderPay; q.Masons.Clear();
                q.Hours = Math.Max((q.Kind.Hours + f.Speed - 1) / f.Speed, (q.Kind.HoursPerUnit * q.Units + f.Speed - 1) / f.Speed);
                w.TenderPay = 0;
            }
            int units = OpenAcres(sim, road);
            w.Status = WayStatus.Building;
            w.JobId = 0;
            BuildProject p = ConstructionRules.Start(sim, Kind, BuildProject.Town, Def(sim).Roads[road].Tiles[0], units, -1, q, w.Paid, 0);
            p.Road = road + 1;
            w.ProjectId = p.Id;
        }

        /// <summary>The district's sanction after its wait: the build starts.</summary>
        internal sealed class Sanction : IJobHandler
        {
            public string JobType { get { return SanctionJob; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Job job)
            {
                int road = (int)job.TargetId;
                sim.CompleteJob(job);
                if (Of(sim, road).Status != WayStatus.Sanctioning) return;
                sim.Emit(new RoadSanctioned(sim.State.Clock.SimTime, road));
                StartBuild(sim, road);
            }
        }

        /// <summary>The paving project finished (ConstructionRules.Finish): the road is paved and its clock starts.</summary>
        internal static void OnBuilt(Simulation sim, BuildProject p)
        {
            int road = p.Road - 1;
            if (road < 0 || road >= Count(sim)) return;
            SetPaved(sim, road, true);
        }

        // ---- repair now ----

        public static RejectReason CanRepair(Simulation sim, int road)
        {
            if (!On(sim) || road < 0 || road >= Count(sim)) return RejectReason.InvalidArgument;
            if (!TreasuryRules.IsOpen(sim)) return RejectReason.NoTreasury;
            RoadWayState w = Of(sim, road);
            if (w.Status == WayStatus.Repairing || w.Status == WayStatus.Building || w.Status == WayStatus.Sanctioning) return RejectReason.RoadBusy;
            if (w.Status != WayStatus.Paved) return RejectReason.NotWorn;
            return w.Condition == (int)RoadCondition.Paved && !RenewalOn(sim, road) ? RejectReason.NotWorn : RejectReason.None;
        }

        internal static RejectReason Repair(Simulation sim, int road, long gift)
        {
            Mend(sim);
            RejectReason why = CanRepair(sim, road);
            if (why != RejectReason.None) return why;
            long now = sim.State.Clock.SimTime, cost = RenewalCost(sim, road);
            RejectReason paid = Fund(sim, cost, gift);
            if (paid != RejectReason.None) return paid;
            TreasuryState t = TreasuryRules.State(sim);
            t.Ledger.Post(now, sim.Period, "ledger.roadRepair", "road:" + Def(sim).Roads[road].Id, new Posting(TreasuryRules.Def(sim).Departments[RoadsDept].Account, cost), new Posting(Account.Cash, -cost));
            RoadWayState w = Of(sim, road);
            w.Status = WayStatus.Repairing;
            w.Paid = cost;
            w.JobId = sim.ScheduleJob(RepairJob, road, now + Def(sim).RepairHours * 3600L).Id;
            return RejectReason.None;
        }

        internal sealed class Repaired : IJobHandler
        {
            public string JobType { get { return RepairJob; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Job job)
            {
                int road = (int)job.TargetId;
                sim.CompleteJob(job);
                if (Of(sim, road).Status != WayStatus.Repairing) return;
                SetPaved(sim, road, false);
                sim.Emit(new RoadRenewed(sim.State.Clock.SimTime, road));
            }
        }

        // ---- the close: pay order, wear, renewal ----

        /// <summary>Within Roads, a renewal overdue longest is paid first (spec 039 §3.2), then the table's order.</summary>
        internal static IEnumerable<int> InPayOrder(Simulation sim, TreasuryDef d, IEnumerable<int> lines)
        {
            var list = new List<int>(lines);
            if (!On(sim)) return list;
            var keyed = new List<KeyValuePair<long, int>>();
            for (int k = 0; k < list.Count; k++)
            {
                LineDef l = d.Lines[list[k]];
                int way = l.Requires == LineRequires.RoadRenewal ? WayOf(sim, l) : -1;
                keyed.Add(new KeyValuePair<long, int>(way >= 0 ? Of(sim, way).RenewalDue : long.MaxValue, list[k]));
            }
            var ordered = new List<int>();
            while (keyed.Count > 0) // a stable selection: the least RenewalDue first, the table's order among equals
            {
                int best = 0;
                for (int k = 1; k < keyed.Count; k++) if (keyed[k].Key < keyed[best].Key) best = k;
                ordered.Add(keyed[best].Value);
                keyed.RemoveAt(best);
            }
            return ordered;
        }

        /// <summary>
        /// After the Roads department paid (spec 039 §3.2): a road whose upkeep or due renewal was not paid in full drops one step, or has the step held if you are away (it lands at your return); a paid
        /// renewal resurfaces the road; a close that paid everything cancels a held step.
        /// </summary>
        internal static void AtClose(Simulation sim, long[] amounts, long[] paid)
        {
            if (!On(sim)) return;
            Mend(sim);
            TreasuryDef d = TreasuryRules.Def(sim);
            long now = sim.State.Clock.SimTime;
            for (int road = 0; road < Count(sim); road++)
            {
                RoadWayState w = Of(sim, road);
                if (w.Status != WayStatus.Paved) continue;
                int why = 0;
                bool renewed = false;
                for (int i = 0; i < d.Lines.Count; i++)
                {
                    if (amounts[i] <= 0 || WayOf(sim, d.Lines[i]) != road) continue;
                    bool unpaid = paid[i] < amounts[i];
                    if (d.Lines[i].Requires == LineRequires.RoadRenewal) { if (unpaid) why = 2; else renewed = true; }
                    else if (unpaid && why == 0) why = 1;
                }
                if (renewed)
                {
                    w.Condition = (int)RoadCondition.Paved;
                    w.RenewalDue = sim.Period + Def(sim).RenewalSeasons;
                    w.Held = false;
                    w.HeldWhy = 0;
                    sim.Emit(new RoadRenewed(now, road));
                    continue; // resurfaced: nothing wears this close
                }
                if (why == 0) { w.Held = false; w.HeldWhy = 0; continue; }
                if (sim.State.Clock.IsAway) { w.Held = true; w.HeldWhy = why; continue; } // held: the step lands at your next live moment, one at most
                Step(sim, road, why, false);
            }
        }

        private static void Step(Simulation sim, int road, int why, bool held)
        {
            RoadWayState w = Of(sim, road);
            w.Held = false;
            w.HeldWhy = 0;
            if (w.Condition >= (int)RoadCondition.Gravel) return; // never below gravel
            w.Condition++;
            w.WornAt = sim.Period;
            sim.Emit(new RoadWorn(sim.State.Clock.SimTime, road, w.Condition, why, held));
        }

        /// <summary>Back from an away advance: each held step lands now, one at most a road (spec 039 §3.2, G7).</summary>
        internal static void OnReturn(Simulation sim)
        {
            if (!On(sim)) return;
            for (int road = 0; road < Count(sim); road++)
            {
                RoadWayState w = Of(sim, road);
                if (w.Held && w.Status == WayStatus.Paved) Step(sim, road, w.HeldWhy, true);
            }
        }

        // ---- what a condition changes (spec 039 §3.3) ----

        /// <summary>Haulage and truck running cost factor on a road: 1.00 paved to 2.00 gravel, and 2.00 for a road never paved; a quarter more in a jam (spec 053 §3.5).</summary>
        public static Fixed HaulageFactor(Simulation sim, int road)
        {
            return (Paved(sim, road) ? ConditionDef(sim, Condition(sim, road)).Haulage : ConditionDef(sim, RoadCondition.Gravel).Haulage) * TrafficRules.Haulage(sim, road);
        }

        /// <summary>Bus trips a day factor; a road never paved carries none beyond the gravel factor.</summary>
        public static Fixed BusFactor(Simulation sim, int road)
        {
            return Paved(sim, road) ? ConditionDef(sim, Condition(sim, road)).Bus : ConditionDef(sim, RoadCondition.Gravel).Bus;
        }

        /// <summary>The land value an acre along a road gains (added to spec 024's road part): 0 for a road not paved.</summary>
        public static Fixed LandValueGain(Simulation sim, int road)
        {
            return Paved(sim, road) ? ConditionDef(sim, Condition(sim, road)).LandValue : Fixed.Zero;
        }

        /// <summary>The trader's transport cost factor on the main road: its paved condition's factor, or 1 before it is built (the track's own cost then applies).</summary>
        public static Fixed TraderFactor(Simulation sim)
        {
            return Paved(sim, 0) ? ConditionDef(sim, Condition(sim, 0)).Trader : Fixed.One;
        }

        /// <summary>What a paved road beside an acre adds to its land value (spec 039 §3.3): the best of the roads on its four sides; 0.05 paved, 0.03 worn, nothing potholed or worse.</summary>
        public static Fixed AlongGain(Simulation sim, int tile)
        {
            if (!On(sim)) return Fixed.Zero;
            MapDef map = sim.Config.Game.Map;
            int x = map.X(tile), y = map.Y(tile);
            Fixed best = Fixed.Zero;
            for (int i = 0; i < 4; i++)
            {
                int n = map.TileAt(x + (i == 1 ? -1 : i == 2 ? 1 : 0), y + (i == 0 ? -1 : i == 3 ? 1 : 0));
                int road = n < 0 ? -1 : OfTile(sim, n);
                if (road < 0) continue;
                Fixed g = LandValueGain(sim, road);
                if (g > best) best = g;
            }
            return best;
        }

        /// <summary>Whether a household of yours lives within reach of a road in a bad state, so it joins the <i>Fix the road</i> petition (spec 026, spec 039 §3.3).</summary>
        public static bool NeedsFixing(Simulation sim, Household x)
        {
            if (!On(sim)) return false;
            Building b = sim.State.Land.FindBuilding(x.HomeId);
            if (b == null || b.TileId < 0) return false;
            MapDef map = sim.Config.Game.Map;
            RoadsDef d = Def(sim);
            for (int road = 0; road < d.Roads.Count; road++)
            {
                RoadWayState w = Of(sim, road);
                if (w.Status != WayStatus.Paved || w.Condition < (int)RoadCondition.Potholed) continue;
                foreach (int t in d.Roads[road].Tiles)
                    if (Math.Abs(map.X(t) - map.X(b.TileId)) <= d.PetitionReach && Math.Abs(map.Y(t) - map.Y(b.TileId)) <= d.PetitionReach) return true;
            }
            return false;
        }

        /// <summary>The road an acre is on, or -1.</summary>
        public static int OfTile(Simulation sim, int tile)
        {
            RoadsDef d = Def(sim);
            if (d == null) return -1;
            for (int i = 0; i < d.Roads.Count; i++) foreach (int t in d.Roads[i].Tiles) if (t == tile) return i;
            return -1;
        }
    }
}
