using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>Traffic police on the pages (US-366, ADR 0381, Preview 98): the row on a full road's page, the two cards, the police station's list, the bell and the news.</summary>
    public static class TrafficPoliceViews
    {
        public const int Row = 9;
        public const string Icon = "portrait_constable";

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        private static string Fee(ViewContext ctx) { return ctx.Fmt.Coins(TrafficPoliceRules.Fee(ctx.Sim)); }

        /// <summary>"6:00 tomorrow", or "6:00 today" in the small hours.</summary>
        private static string Start(ViewContext ctx, long at)
        {
            return ctx.Strings.Get(at / Sim.Core.Definitions.ClockDef.SecondsPerDay == ctx.Now / Sim.Core.Definitions.ClockDef.SecondsPerDay ? "trafficPolice.today" : "trafficPolice.tomorrow", "hour", Int(ctx, TrafficPoliceRules.Def(ctx.Sim).Hour));
        }

        /// <summary>How many more people the road takes with them.</summary>
        private static int More(Simulation sim, int road, out int without, out int with)
        {
            without = TrafficRules.Def(sim).Jammed * (RoadWayRules.Of(sim, road).Avenue ? TrafficRules.Avenue(sim).Times : 1);
            with = TrafficPoliceRules.With(sim, without);
            return (with - without) * RoadWayRules.OpenAcres(sim, road);
        }

        /// <summary>The row on the road's page: on a road that is busy or jammed, or where they are posted.</summary>
        internal static void Fill(ViewContext ctx, SheetVm vm, int road, TrafficRules.Load now)
        {
            Simulation sim = ctx.Sim;
            if (!TrafficPoliceRules.On(sim)) return;
            var s = ctx.Strings;
            long why = road * 10L + Row;
            int more = More(sim, road, out int without, out int with);
            if (TrafficPoliceRules.Posted(sim, road))
            {
                bool there = TrafficPoliceRules.Working(sim, road);
                vm.Lines.Add(new LineVm(s.Get("trafficPolice.title"), there ? s.Get("trafficPolice.posted", "fee", Fee(ctx)) : s.Get("trafficPolice.coming", "when", Start(ctx, RoadWayRules.Of(sim, road).PoliceAt)), TrafficViews.Why, why)
                {
                    Icon = Icon, Note = s.Get(there ? "trafficPolice.more" : "trafficPolice.willMore", "n", Int(ctx, more), "fee", Fee(ctx)),
                    Action = ActionVm.Checked(ctx, "stopPolice:" + road, s.Get("trafficPolice.stop"), null, ActionKind.Secondary, at => new StopTrafficPolice(at, road)),
                });
                return;
            }
            if (TrafficRules.Step(sim, road) == TrafficRules.Clear && now.AnAcre < TrafficRules.BusyFrom(sim, road)) return; // nothing to help with
            ActionVm post = ActionVm.Checked(ctx, "postPolice:" + road, s.Get("trafficPolice.post"), null, ActionKind.Secondary, at => new PostTrafficPolice(at, road));
            if (post.Why == RejectReason.RoadTooFull && RoadWayRules.Of(sim, road).Avenue) post = post.As(post.Label, s.Get("trafficPolice.tooFullAvenue"));
            vm.Lines.Add(new LineVm(s.Get("trafficPolice.title"), s.Get("trafficPolice.room", "busy", Int(ctx, TrafficPoliceRules.With(sim, TrafficRules.BusyFrom(sim, road))), "jam", Int(ctx, with)), TrafficViews.Why, why)
                { Icon = Icon, Note = s.Get("trafficPolice.offer", "share", TrafficViews.Capital(TrafficViews.Part(ctx, TrafficPoliceRules.Def(sim).Room)), "when", Start(ctx, TrafficPoliceRules.Starts(sim)), "fee", Fee(ctx)), Action = post });
        }

        // ---- the cards ----

        internal static void PostCard(ViewContext ctx, ConfirmCardVm vm, PostTrafficPolice c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            More(sim, c.Road, out int without, out int with);
            vm.Tight = true;
            vm.Title = s.Get("trafficPolice.cardTitle", "road", TrafficViews.The(ctx, c.Road));
            vm.Subtitle = s.Get("trafficPolice.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("trafficPolice.cardNow"), s.Get("traffic.anAcre", "n", Int(ctx, TrafficRules.Today(sim, c.Road).AnAcre))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("trafficPolice.cardJams"), s.Get("trafficPolice.cardJamsValue", "now", Int(ctx, without), "with", Int(ctx, with))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("trafficPolice.cardPays"), s.Get("watch.aSeason", "amount", Fee(ctx)), total: true));
        }

        internal static void PostNote(ViewContext ctx, ConfirmCardVm vm, PostTrafficPolice c)
        {
            var s = ctx.Strings;
            long shortBy = TreasuryRules.ShortBy(ctx.Sim, TrafficPoliceRules.Fee(ctx.Sim));
            vm.Warning = s.Get(TrafficRules.Step(ctx.Sim, c.Road) == TrafficRules.Jammed ? "trafficPolice.cardJamEnds" : "trafficPolice.cardStart", "when", Start(ctx, TrafficPoliceRules.Starts(ctx.Sim)))
                + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", ctx.Fmt.Coins(shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }

        internal static void StopCard(ViewContext ctx, ConfirmCardVm vm, StopTrafficPolice c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int days = TrafficPoliceRules.Worked(sim, c.Road);
            vm.Tight = true;
            vm.Subtitle = RoadWayViews.Name(ctx, c.Road);
            vm.Rows.Add(new ConfirmRowVm(s.Get("watch.downSaves"), s.Get("watch.aSeason", "amount", Fee(ctx))));
            if (days > 0) vm.Rows.Add(new ConfirmRowVm(s.Plural("trafficPolice.cardOwes", days), ctx.Fmt.Coins(TrafficPoliceRules.For(sim, days))));
        }

        internal static void StopNote(ViewContext ctx, ConfirmCardVm vm, StopTrafficPolice c)
        {
            int now = TrafficRules.Today(ctx.Sim, c.Road).AnAcre;
            More(ctx.Sim, c.Road, out int without, out _);
            vm.Warning = ctx.Strings.Get(now >= without ? "trafficPolice.cardAgain" : "trafficPolice.cardRoom", "n", Int(ctx, now));
            vm.Reassure = now < without;
        }

        // ---- the police station's page ----

        internal static void Station(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!TrafficPoliceRules.On(sim)) return;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("trafficPolice.title")));
            vm.Lines.Add(new LineVm(s.Get("trafficPolice.roads"), s.Get("watch.countValue", "n", Int(ctx, TrafficPoliceRules.Roads(sim)), "most", Int(ctx, TrafficPoliceRules.Def(sim).Roads)), TrafficViews.Why, RoadWayRules.Count(sim) * 10L + Row)
                { Icon = Icon, Note = s.Get("trafficPolice.stationNote") });
            for (int road = 0; road < RoadWayRules.Count(sim); road++)
                if (TrafficPoliceRules.Posted(sim, road))
                    vm.Lines.Add(new LineVm(RoadWayViews.Name(ctx, road), s.Get("trafficPolice.stationRoad", "word", TrafficViews.Word(ctx, TrafficRules.Step(sim, road)), "now", s.Get("traffic.anAcre", "n", Int(ctx, TrafficRules.Today(sim, road).AnAcre))), TrafficViews.Why, road * 10L + Row)
                        { Icon = "road", Note = s.Get("watch.aSeason", "amount", Fee(ctx)), Action = ActionVm.Open("road:" + road, s.Get("action.see"), new SheetRequest("Tile", RoadWayRules.Def(sim).Roads[road].Tiles[0])) });
        }

        // ---- the bell and the news ----

        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!TrafficPoliceRules.On(sim)) return;
            for (int road = 0; road < RoadWayRules.Count(sim); road++)
                if (RoadWayRules.Of(sim, road).PoliceLeft is long at && at > 0 && ctx.Now - at < 86_400)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = ctx.Strings.Get("trafficPolice.left", "road", TrafficViews.The(ctx, road)), Action = ActionVm.Open("policeLeft:" + road, ctx.Strings.Get("action.see"), new SheetRequest("Tile", RoadWayRules.Def(sim).Roads[road].Tiles[0])) });
        }

        /// <summary>One line of the away card or a toast, or null for what the player did.</summary>
        public static string News(ViewContext ctx, TrafficPoliceChanged e)
        {
            return e.How == TrafficPoliceChange.Unpaid ? ctx.Strings.Get("trafficPolice.left", "road", TrafficViews.The(ctx, e.Road)) : e.How == TrafficPoliceChange.Started ? ctx.Strings.Get("trafficPolice.started", "road", TrafficViews.The(ctx, e.Road)) : null;
        }

        // ---- the *Why?* ----

        internal static WhyVm WhyOf(ViewContext ctx, int road)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (road >= RoadWayRules.Count(sim)) // the station's count
            {
                string most = Int(ctx, TrafficPoliceRules.Def(sim).Roads);
                var all = new WhyVm { Title = s.Get("trafficPolice.roads"), Value = s.Get("watch.countValue", "n", Int(ctx, TrafficPoliceRules.Roads(sim)), "most", most), Footnote = s.Get("why.trafficPolice.roads") };
                all.Rows.Add(new WhyRowVm(s.Get("why.trafficPolice.enough"), s.Get("why.trafficPolice.enoughValue", "n", most)));
                for (int r = 0; r < RoadWayRules.Count(sim); r++)
                    if (TrafficPoliceRules.Posted(sim, r)) all.Rows.Add(new WhyRowVm(RoadWayViews.Name(ctx, r), s.Get("watch.aSeason", "amount", Fee(ctx))));
                if (all.Rows.Count == 1) all.Rows.Add(new WhyRowVm(s.Get("why.trafficPolice.none"), s.Get("why.trafficPolice.noneValue")));
                return all;
            }
            int more = More(sim, road, out int without, out int with);
            var vm = new WhyVm { Title = s.Get("why.trafficPolice.title"), Value = s.Get("why.trafficPolice.value", "n", Int(ctx, more)) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.trafficPolice.without"), s.Get("traffic.anAcre", "n", Int(ctx, without))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.trafficPolice.with"), s.Get("why.trafficPolice.withValue", "share", TrafficViews.Part(ctx, TrafficPoliceRules.Def(sim).Room), "n", Int(ctx, with))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.trafficPolice.acres", "n", Int(ctx, with - without)), s.Plural("land.acres", RoadWayRules.OpenAcres(sim, road))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.trafficPolice.fee"), Fee(ctx), s.Get("why.trafficPolice.feeNote")));
            vm.Footnote = s.Get("why.trafficPolice.lesson");
            return vm;
        }
    }
}
