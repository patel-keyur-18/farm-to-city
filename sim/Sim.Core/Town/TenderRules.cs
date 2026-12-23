using System;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>What a tender can be for one work now (spec 041 §3.8): the council's estimate, your bids and their chance, or why none can be made.</summary>
    public sealed class TenderOffer
    {
        /// <summary>A tender can be called: the work is built with masons, you are the chair, and your firm has the mason-days.</summary>
        public bool Open { get; internal set; }

        /// <summary>Why not (the firm's answer; <see cref="FirmWhy.NotForCouncil"/> when the work isn't tendered at all).</summary>
        public FirmWhy Why { get; internal set; }

        public long Days { get; internal set; }
        public long PoolLeft { get; internal set; }

        /// <summary>The council's price for the masons' part today, and whether that is the gang's (no mason is free).</summary>
        public long Estimate { get; internal set; }
        public bool Gang { get; internal set; }

        /// <summary>For each bid on the menu: its per cent of the estimate, the price, and the chance (per cent) both outsiders bid higher.</summary>
        public int[] Percents { get; internal set; } = new int[0];
        public long[] Prices { get; internal set; } = new long[0];
        public int[] Chances { get; internal set; } = new int[0];
    }

    /// <summary>The decision of one tender, drawn when the command applies.</summary>
    public sealed class TenderResult
    {
        public int Percent { get; internal set; }
        public int Outside1 { get; internal set; }
        public int Outside2 { get; internal set; }
        public bool Won { get; internal set; }
        public long Price { get; internal set; }
        public BuildQuote Quote { get; internal set; }
    }

    /// <summary>
    /// Tenders on council building work (spec 041 §3.8, US-167, ADR 0253): the council's price today is the estimate; your construction firm may bid 85, 90 or 95% of it against two secret outside
    /// bids of 85 to 115%. You win only by being strictly below both and below the estimate; otherwise the work is built as today. The council never pays above the estimate.
    /// </summary>
    public static class TenderRules
    {
        private static ElectionDef Def(Simulation sim) { return sim.Config.Game?.Elections; }

        /// <summary>The kind of building this work is, or null when it isn't built with masons (a generator, the grid, the junction, a lane).</summary>
        public static BuildKindDef KindOf(Simulation sim, string workId)
        {
            if (!ConstructionRules.On(sim) || LaneRules.OfWork(sim, workId) >= 0) return null;
            return ConstructionRules.Def(sim).KindOfWork(workId);
        }

        /// <summary>Whether the per cent is on the menu.</summary>
        public static bool OnMenu(Simulation sim, int percent)
        {
            foreach (int b in Def(sim).TenderBids) if (b == percent) return true;
            return false;
        }

        /// <summary>Per cent of 100 that both outsiders bid above <paramref name="percent"/>: (values above ÷ values)².</summary>
        public static int Chance(Simulation sim, int percent)
        {
            ElectionDef d = Def(sim);
            int n = (d.OutsideHigh - d.OutsideLow) / d.OutsideStep + 1, above = 0;
            for (int v = d.OutsideLow; v <= d.OutsideHigh; v += d.OutsideStep) if (v > percent) above++;
            return above * above * 100 / (n * n);
        }

        /// <summary>The offer for a work now: the estimate (what the council would pay masons or the gang) and each bid's price and chance.</summary>
        public static TenderOffer Offer(Simulation sim, string workId)
        {
            var o = new TenderOffer { Why = FirmWhy.NotForCouncil };
            BuildKindDef k = KindOf(sim, workId);
            if (k == null || !ElectionRules.On(sim) || ElectionRules.InOpposition(sim) || sim.State.Businesses == null) return o;
            BuildQuote q = ConstructionRules.Quote(sim, k.Id, BuildProject.Town, 1, false);
            FirmOffer f = FirmRules.Offer(sim, BuildProject.Town, q.MasonDays, true);
            return Fill(sim, o, q, f);
        }

        /// <summary>The offer for a quote the caller made (a road's paving), against the firm's answer for its days.</summary>
        public static TenderOffer Offer(Simulation sim, BuildQuote estimate)
        {
            var o = new TenderOffer { Why = FirmWhy.NotForCouncil };
            if (!ElectionRules.On(sim) || ElectionRules.InOpposition(sim) || sim.State.Businesses == null) return o;
            return Fill(sim, o, estimate, FirmRules.Offer(sim, BuildProject.Town, estimate.MasonDays, true));
        }

        private static TenderOffer Fill(Simulation sim, TenderOffer o, BuildQuote q, FirmOffer f)
        {
            ElectionDef d = Def(sim);
            o.Why = f.Why; o.Days = q.MasonDays; o.PoolLeft = f.PoolLeft; o.Estimate = q.MasonPay; o.Gang = q.Gang;
            o.Open = f.Why == FirmWhy.Takes;
            int n = d.TenderBids.Count;
            o.Percents = new int[n]; o.Prices = new long[n]; o.Chances = new int[n];
            for (int i = 0; i < n; i++)
            {
                o.Percents[i] = d.TenderBids[i];
                o.Prices[i] = q.MasonPay * d.TenderBids[i] / 100;
                o.Chances[i] = Chance(sim, d.TenderBids[i]);
            }
            return o;
        }

        /// <summary>The refusal for a bid that can't be made, or None.</summary>
        internal static RejectReason Check(Simulation sim, TenderOffer o, int percent)
        {
            if (percent == 0) return RejectReason.None;
            return o.Open && OnMenu(sim, percent) ? RejectReason.None : RejectReason.NoTender;
        }

        /// <summary>
        /// Draws the two outside bids and decides. The draw is keyed by the second the command applies at, so a card's preview (which draws nothing: it stands for the estimate) never shows the result.
        /// A win returns the quote with your firm as the builder at your price; a loss returns the estimate unchanged.
        /// </summary>
        internal static TenderResult Decide(Simulation sim, string workId, BuildQuote estimate, int percent)
        {
            ElectionDef d = Def(sim);
            var r = new TenderResult { Percent = percent, Quote = estimate, Price = estimate.MasonPay };
            if (sim.Previewing) return r;
            int n = (d.OutsideHigh - d.OutsideLow) / d.OutsideStep + 1, at = IndexOf(sim, workId);
            long second = sim.State.Clock.SimTime;
            r.Outside1 = d.OutsideLow + d.OutsideStep * (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Tenders, (ulong)second, (ulong)(at * 4 + 1)), (ulong)n);
            r.Outside2 = d.OutsideLow + d.OutsideStep * (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Tenders, (ulong)second, (ulong)(at * 4 + 2)), (ulong)n);
            r.Won = percent < r.Outside1 && percent < r.Outside2 && percent < 100;
            if (!r.Won) return r;
            r.Price = estimate.MasonPay * percent / 100;
            FirmOffer f = FirmRules.Offer(sim, BuildProject.Town, estimate.MasonDays, true);
            var q = new BuildQuote
            {
                Kind = estimate.Kind, Units = estimate.Units, Bricks = estimate.Bricks, Cement = estimate.Cement, Timber = estimate.Timber, Steel = estimate.Steel, Materials = estimate.Materials, Fittings = estimate.Fittings,
                MasonDays = estimate.MasonDays, MasonPay = r.Price, Firm = true, FirmWhy = FirmWhy.Takes, FirmLeft = f.PoolLeft, Hours = estimate.Kind.HoursPerUnit > 0
                    ? Math.Max((estimate.Kind.Hours + f.Speed - 1) / f.Speed, (estimate.Kind.HoursPerUnit * estimate.Units + f.Speed - 1) / f.Speed) : (estimate.Kind.Hours + f.Speed - 1) / f.Speed,
            };
            r.Quote = q;
            return r;
        }

        private static int IndexOf(Simulation sim, string workId)
        {
            var works = sim.Config.Game.Treasury.Works;
            for (int i = 0; i < works.Count; i++) if (works[i].Id == workId) return i;
            var roads = sim.Config.Game.Roads?.Roads;
            if (roads != null && workId.StartsWith("road_", System.StringComparison.Ordinal))
                for (int i = 0; i < roads.Count; i++) if ("road_" + roads[i].Id == workId) return 1000 + i; // each road its own draws
            return 0;
        }

        /// <summary>Tells the world what was decided and adds the win's points: called once the command is certain to succeed.</summary>
        internal static void Announce(Simulation sim, string workId, TenderResult r)
        {
            if (r.Percent == 0 || sim.Previewing) return;
            sim.Emit(new TenderDecided(sim.State.Clock.SimTime, workId, r.Percent, r.Outside1, r.Outside2, r.Won, r.Price));
            if (r.Won) ConflictRules.Add(sim, Def(sim).TenderWinPoints, "tender");
        }
    }
}
