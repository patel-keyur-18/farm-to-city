using System;
using System.Collections.Generic;
using System.Linq;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.Core.Town;

namespace Tools.Balancer
{
    /// <summary>
    /// US-344 (spec 047 §9): the Town bot that goes on developing after the Town: the water tower, the drains (without them no builder puts up a big building, spec 047 §3.3), the treatment plant and the lanes as the treasury can pay for them, and the
    /// town plan widened over the plots round it, once a day. Builders do the rest. In the City it answers a busy road with an avenue, the district paying most of it (US-328).
    /// </summary>
    public class CityBot : TownBot
    {
        private static readonly string[] Works = { "water_tower", "drains", "water_treatment", "lane_w1", "lane_w2", "lane_w3", "lane_w4", "lane_e1", "lane_e2", "lane_e3", "solar_park", "college", "hospital" };

        /// <summary>A mayor who keeps the house tax at the council's limit, most of it paid by the builders (US-373).</summary>
        public bool TopHouseTax { get; set; }

        public override string Name { get { return "city"; } }

        public override void Play(Simulation sim, long t)
        {
            base.Play(sim, t);
            if (t % 86_400 / 3600 != 9 || sim.State.Township == null || !TownshipRules.Reached(sim)) return;
            if (TopHouseTax && TaxRules.Next(sim, TaxKind.House) != TaxRules.Bound(sim, TaxKind.House)) Ok(sim, new SetTaxRate(t, TaxKind.House, TaxRules.Bound(sim, TaxKind.House)));
            foreach (string work in Works) Ok(sim, new CommissionWorks(t, work));
            for (int road = 0; road < RoadWayRules.Count(sim); road++)
            {
                if (TrafficRules.Step(sim, road) == TrafficRules.Clear) continue;
                RejectReason why = TrafficRules.CanWiden(sim, road); // the first step the road's page names
                if (why == RejectReason.PaveFirst) Ok(sim, new PaveRoad(t, road, false));
                else if (why == RejectReason.RepairFirst) Ok(sim, new RepairRoad(t, road));
                else if (why == RejectReason.None) Ok(sim, new WidenRoad(t, road, false));
            }
            foreach (Parcel p in sim.State.Land.Parcels.ToList())
                if (!p.Protected && !p.InPlan && LandUseRules.CanWiden(sim, p.Id) == RejectReason.None) Ok(sim, new WidenTownPlan(t, sim.Config.Game.Map.Parcels[p.Id].Id));
        }
    }

    public static partial class Gate
    {
        public sealed class CityResult
        {
            /// <summary>Per seed: the day the Town came, the day 1,500 people lived there and the day the City unlocked (NaN: never), the most residents seen, and the share of the farm acres with a house at the end.</summary>
            public readonly List<double> Town = new List<double>(), City = new List<double>(), Unlocked = new List<double>(), Farmland = new List<double>();
            public readonly List<int> Most = new List<int>();

            /// <summary>At the end: the plots a builder could still take, and the families that found no home.</summary>
            public readonly List<int> Plots = new List<int>(), Waiting = new List<int>();
            public int Broken;

            /// <summary>When 1,000 people live there and at the end: the town's cash in seasons of what its departments need (US-373); at the end the founder's net worth in first-year coins, and happiness.</summary>
            public readonly List<double> HeldMid = new List<double>(), Held = new List<double>(), Worth = new List<double>(), Happy = new List<double>();

            /// <summary>At the end: the roads jammed and the avenues; and the seasons any road stood jammed, over the whole run (US-328).</summary>
            public readonly List<int> Jammed = new List<int>(), Avenues = new List<int>(), JamSeasons = new List<int>();
        }

        public static CityResult City(SimConfig config, Func<TownBot> bot, int seeds, int people, int seasons)
        {
            var rows = new CityResult[seeds];
            Runs.Each(seeds, i =>
            {
                var r = new CityResult();
                double town = double.NaN, city = double.NaN, unlocked = double.NaN;
                int most = 0, jams = 0;
                long period = -1;
                Simulation last = null;
                Economy.RunBot(config, bot(), seasons, (ulong)(i + 1), sim =>
                {
                    last = sim;
                    foreach (Sim.Core.Events.SimEvent e in sim.PendingEvents) if (e is Sim.Core.Events.EraUnlocked u) { if (u.EraId == "town") town = e.SimTime / 86400.0; else if (u.EraId == "city") unlocked = e.SimTime / 86400.0; }
                    if (sim.State.Treasury == null || !sim.State.Treasury.Opened) return;
                    if (sim.State.Treasury.Cash < 0) r.Broken++;
                    int n = TreasuryRules.Residents(sim);
                    most = Math.Max(most, n);
                    if (sim.Period != period) { period = sim.Period; jams += Roads(sim).Count(road => TrafficRules.Step(sim, road) == TrafficRules.Jammed); }
                    if (n >= 1000 && r.HeldMid.Count == 0) r.HeldMid.Add(SeasonsHeld(sim));
                    if (n >= people && double.IsNaN(city)) city = sim.State.Clock.SimTime / 86400.0;
                });
                int house = config.Game.Population.House, farm = last.State.Land.Tiles.Count(t => t.Terrain == Sim.Core.Definitions.Terrain.Farm);
                if (r.HeldMid.Count == 0) r.HeldMid.Add(double.NaN);
                r.Held.Add(SeasonsHeld(last));
                r.Worth.Add(Sim.Core.Finance.Reporting.NetWorth(last).Total / (double)Sim.Core.Finance.Money.Coin / ((double)last.State.Market.PriceIndex.Raw / (1L << Sim.Core.Maths.Fixed.FractionBits)));
                r.Happy.Add((double)Sim.Core.People.HappinessRules.Town(last).Raw / (1L << Sim.Core.Maths.Fixed.FractionBits));
                r.Town.Add(town);
                r.City.Add(city);
                r.Unlocked.Add(unlocked);
                r.Most.Add(most);
                r.Farmland.Add((double)last.State.Land.Buildings.Where(b => b.Def == house && b.TileId >= 0).Select(b => b.TileId).Distinct().Count() / farm);
                r.Plots.Add(ZoningRules.Candidates(last).Count);
                r.Waiting.Add(TownshipRules.State(last).TurnedAway);
                r.Jammed.Add(Roads(last).Count(road => TrafficRules.Step(last, road) == TrafficRules.Jammed));
                r.Avenues.Add(Roads(last).Count(road => RoadWayRules.Of(last, road).Avenue));
                r.JamSeasons.Add(jams);
                rows[i] = r;
            });
            var all = new CityResult();
            foreach (CityResult r in rows) { all.Town.AddRange(r.Town); all.City.AddRange(r.City); all.Unlocked.AddRange(r.Unlocked); all.Most.AddRange(r.Most); all.Farmland.AddRange(r.Farmland); all.Plots.AddRange(r.Plots); all.Waiting.AddRange(r.Waiting); all.Jammed.AddRange(r.Jammed); all.Avenues.AddRange(r.Avenues); all.JamSeasons.AddRange(r.JamSeasons); all.HeldMid.AddRange(r.HeldMid); all.Held.AddRange(r.Held); all.Worth.AddRange(r.Worth); all.Happy.AddRange(r.Happy); all.Broken += r.Broken; }
            return all;
        }

        private static double SeasonsHeld(Simulation sim)
        {
            long needs = 0;
            for (int d = 0; d < TreasuryState.Departments; d++) needs += TreasuryRules.Needs(sim, d);
            return sim.State.Treasury.Cash / (double)Math.Max(1, needs);
        }

        private static IEnumerable<int> Roads(Simulation sim) { return Enumerable.Range(0, RoadWayRules.Count(sim)); }
    }
}
