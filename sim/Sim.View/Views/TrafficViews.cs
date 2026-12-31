using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>Traffic on the six roads (spec 053 §3.5, §3.6, US-328), as Preview 90: the road's page, making it an avenue, the bell, the Traffic layer and the *Why?*s (id = road × 10 + row).</summary>
    public static class TrafficViews
    {
        public const string Why = "traffic", Kind = "Avenue", Icon = "avenue";
        public const int Full = 0, Who = 1, Buses = 2, Room = 3, Price = 4, Ask = 5, Time = 6, Upkeep = 7, Renewal = 8;

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        /// <summary>A share in a sentence: "30%", "7.5%".</summary>
        internal static string Pct(ViewContext ctx, Fixed f) { return ctx.Fmt.Percent(f).Replace(".0%", "%"); }

        /// <summary>"a quarter", "half", or the percentage.</summary>
        internal static string Part(ViewContext ctx, Fixed f) { return f == Fixed.FromRatio(1, 4) ? ctx.Strings.Get("traffic.quarter") : f == Fixed.FromRatio(1, 2) ? ctx.Strings.Get("traffic.half") : Pct(ctx, f); }

        private static string AnAcre(ViewContext ctx, int n) { return ctx.Strings.Get("traffic.anAcre", "n", Int(ctx, n)); }

        /// <summary>"Clear", "Busy", "Jammed".</summary>
        public static string Word(ViewContext ctx, int step) { return ctx.Strings.Get("traffic.step." + step); }

        /// <summary>The road's name in a sentence: "the village lane".</summary>
        internal static string The(ViewContext ctx, int road) { return ctx.Strings.Get("traffic.the", "road", RoadWayViews.Name(ctx, road).ToLowerInvariant()); }

        // "Busy · 58 people an acre, and it jams at 60".
        private static string FullValue(ViewContext ctx, int road, TrafficRules.Load now)
        {
            int step = TrafficRules.Step(ctx.Sim, road);
            return ctx.Strings.Get(step == TrafficRules.Clear ? "traffic.fullClear" : "traffic.full", "word", Word(ctx, step), "now", AnAcre(ctx, now.AnAcre), "busy", Int(ctx, TrafficRules.BusyFrom(ctx.Sim, road)), "jam", Int(ctx, TrafficRules.JammedFrom(ctx.Sim, road)));
        }

        // What the number means today, and what the season's end will make of it.
        private static string FullNote(ViewContext ctx, int road, TrafficRules.Load now, out bool warn)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int step = TrafficRules.Step(sim, road), at = TrafficRules.StepOf(sim, road, now.AnAcre);
            warn = at > step ? at == TrafficRules.Jammed || step == TrafficRules.Busy : step == TrafficRules.Jammed && at == TrafficRules.Jammed;
            if (at > step) return s.Get(step == TrafficRules.Busy ? "traffic.willJam" : "traffic.willBusy");
            if (at < step) return s.Get(step == TrafficRules.Jammed ? "traffic.willEase" : "traffic.willClear");
            return s.Get(step == TrafficRules.Jammed ? "traffic.noteJam" : step == TrafficRules.Busy ? "traffic.noteBusy" : RoadWayRules.Of(sim, road).Avenue ? "traffic.noteAvenue" : "traffic.noteClear", "jam", Int(ctx, TrafficRules.JammedFrom(sim, road)), "busy", Int(ctx, TrafficRules.BusyFrom(sim, road)));
        }

        private static string Lorries(ViewContext ctx, TrafficRules.Load l)
        {
            if (l.LorryPeople == 0) return ctx.Strings.Get("traffic.noLorries");
            long n = System.Math.Max(1, l.Lorries.RoundToLong());
            return ctx.Strings.Plural("traffic.lorries", n);
        }

        /// <summary>The road's traffic, at the top of its page (Preview 90): how full, who fills it, and the two ways to make room.</summary>
        internal static void Fill(ViewContext ctx, SheetVm vm, int road)
        {
            Simulation sim = ctx.Sim;
            if (!TrafficRules.On(sim) || !BusRules.Laid(sim, road)) return;
            var s = ctx.Strings;
            TrafficDef d = TrafficRules.Def(sim);
            RoadWayState w = RoadWayRules.Of(sim, road);
            TrafficRules.Load now = TrafficRules.Today(sim, road);
            long id = road * 10L;
            if (TrafficRules.Step(sim, road) == TrafficRules.Jammed) vm.Lines.Add(new LineVm(s.Get("traffic.jamBanner", "more", Part(ctx, d.JamHaulage), "fewer", Part(ctx, d.JamBus)), null) { Banner = true, NoteTone = Tone.Warn });
            vm.Lines.Add(LineVm.Header(s.Get("traffic.header")));
            vm.Lines.Add(new LineVm(s.Get("traffic.howFull"), FullValue(ctx, road, now), Why, id + Full) { Icon = "road", Note = FullNote(ctx, road, now, out bool warn), NoteTone = warn ? Tone.Warn : Tone.Plain });
            vm.Lines.Add(new LineVm(s.Get("traffic.who"), s.Get("traffic.whoValue", "n", s.Plural("traffic.people", now.People), "lorries", Lorries(ctx, now)), Why, id + Who) { Icon = "population", Note = s.Get(now.LorryPeople > 0 ? "traffic.whoLorry" : "traffic.whoNote", "n", Int(ctx, d.LoadPeople)) });
            TrafficPoliceViews.Fill(ctx, vm, road, now); // ADR 0381: quick help on a full road
            BusRow(ctx, vm, road, now, id);
            if (w.Avenue) return;
            if (w.Widening != 0)
            {
                vm.Lines.Add(new LineVm(s.Get("traffic.avenueComing"), s.Get(w.Widening == TrafficRules.Waiting ? "traffic.waiting" : "traffic.working", "when", ctx.Fmt.Duration(System.Math.Max(0, w.WidenAt - ctx.Now))), Why, id + Time) { Icon = Icon, Note = s.Get("traffic.staysOpen") });
                return;
            }
            RejectReason can = TrafficRules.CanWiden(sim, road);
            var row = new LineVm(s.Get("traffic.make"), s.Get("traffic.makeValue", "now", AnAcre(ctx, now.AnAcre), "jam", Int(ctx, d.Jammed * TrafficRules.Avenue(sim).Times)), Why, id + Room) { Icon = Icon, Note = can == RejectReason.None ? s.Get("traffic.makeNote", "share", ctx.Fmt.Coins(TrafficRules.Charge(sim, road, false))) : null };
            row.Action = new ActionVm("avenue:" + road, s.Get("action.see"), null, ActionKind.Open, can == RejectReason.None, can == RejectReason.None ? null : ctx.Reject(can), null, new SheetRequest(Kind, road));
            vm.Lines.Add(row);
        }

        // Your buses: serving it already, able to, or a company to start.
        private static void BusRow(ViewContext ctx, SheetVm vm, int road, TrafficRules.Load now, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = BusRules.Of(sim);
            TrafficRules.Load with = TrafficRules.Of(sim, road, now.People, RoadWayRules.Of(sim, road).HauledLast, true);
            var row = new LineVm(s.Get(now.Bus ? "traffic.busServes" : "traffic.bus"), AnAcre(ctx, with.AnAcre), Why, id + Buses) { Icon = "bus", Note = s.Get("traffic.busNote", "share", Part(ctx, TrafficRules.Def(sim).BusShare)) };
            if (b != null) row.Action = new ActionVm("buses", s.Get("traffic.yourBuses"), null, ActionKind.Secondary, true, null, null, new SheetRequest("Business", b.Id, "settings"));
            else
            {
                int type = -1;
                for (int i = 0; i < BusinessRules.Defs(sim).Types.Count; i++) if (BusinessRules.Defs(sim).Types[i].IsBus) type = i;
                if (type < 0) return;
                row.Action = new ActionVm("startBuses", s.Get("traffic.startBuses"), null, ActionKind.Secondary, true, null, null, new SheetRequest("BusinessResearch", type)).As(s.Get("traffic.startBuses"), ExitSheet.Again(ctx, BusinessRules.Defs(sim).Types[type]));
            }
            vm.Lines.Add(row);
        }

        // ---- an avenue ----

        /// <summary>Making a road an avenue: its room, its price, the two ways to pay, and what it costs after; null once it can't be (being built, or it is one).</summary>
        public static SheetVm Avenue(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            int road = (int)id;
            if (TrafficRules.CanWiden(sim, road) != RejectReason.None) return null;
            var s = ctx.Strings;
            RoadsDef d = RoadWayRules.Def(sim);
            AvenueDef a = TrafficRules.Avenue(sim);
            TrafficDef t = TrafficRules.Def(sim);
            long why = road * 10L, price = TrafficRules.Price(sim, road), cash = sim.State.Treasury.Cash;
            var vm = new SheetVm { Icon = Icon, Title = s.Get("traffic.avenueTitle"), Subtitle = s.Get("traffic.avenueSub", "road", RoadWayViews.Name(ctx, road)) };
            vm.Lines.Add(new LineVm(s.Get("traffic.room"), s.Get("traffic.today", "now", AnAcre(ctx, TrafficRules.Today(sim, road).AnAcre)), Why, why + Room) { Icon = "road", Note = s.Get("traffic.roomNote", "busy", Int(ctx, t.Busy * a.Times), "jam", Int(ctx, t.Jammed * a.Times)) });
            vm.Lines.Add(new LineVm(s.Get("traffic.price"), ctx.Fmt.Coins(price), Why, why + Price) { Icon = "coin", Note = s.Get("traffic.priceNote", "acre", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, a.PricePerAcre)), "acres", s.Plural("land.acres", RoadWayRules.OpenAcres(sim, road))) });
            vm.Lines.Add(new LineVm(s.Get("traffic.treasury"), ctx.Fmt.Coins(cash), "treasuryBalance", 0) { Icon = "place_council_hall" });
            bool poor = false;
            foreach (bool full in new[] { false, true })
            {
                bool f = full;
                long charge = TrafficRules.Charge(sim, road, f);
                ActionVm go = ActionVm.Checked(ctx, "widenRoad:" + (f ? 1 : 0), s.Get(f ? "roadway.payFull" : "traffic.ask"), ctx.Fmt.Coins(charge), f ? ActionKind.Secondary : ActionKind.Primary, at => new WidenRoad(at, road, f));
                poor |= !f && go.Why == RejectReason.InsufficientFunds;
                go = go.OfTown(ctx, cash, charge);
                vm.Lines.Add(new LineVm(s.Get(f ? "roadway.fullTitle" : "roadway.askTitle"), null, Why, why + Ask) { Note = s.Get(f ? "traffic.fullNote" : "traffic.askNote", "pct", Pct(ctx, d.CouncilShare), "days", s.Plural("roadway.days", d.SanctionDays)), Action = go });
            }
            vm.Lines.Add(LineVm.Header(s.Get("traffic.after")));
            vm.Lines.Add(new LineVm(s.Get("traffic.builtIn"), s.Get("traffic.builtInValue", "time", ctx.Fmt.Duration(TrafficRules.Hours(sim, road) * 3600L)), Why, why + Time));
            vm.Lines.Add(new LineVm(s.Get("roadway.upkeep"), s.Get("traffic.twice", "cost", ctx.Fmt.Coins(RoadWayRules.Upkeep(sim, road) * a.UpkeepTimes)), Why, why + Upkeep));
            vm.Lines.Add(new LineVm(s.Get("roadway.renewalEvery", "seasons", Int(ctx, d.RenewalSeasons)), s.Get("traffic.twice", "cost", ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, road) * a.UpkeepTimes)), Why, why + Renewal));
            if (poor) vm.Actions.Add(ActionVm.Open("give", s.Get("clinic.give"), new SheetRequest(TreasurySheet.GiveKind, 0), s.Get("treasury.giveDetail")));
            return vm;
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation after, WidenRoad c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            RoadsDef d = RoadWayRules.Def(sim);
            int times = TrafficRules.Avenue(sim).UpkeepTimes;
            vm.Tight = true;
            vm.Title = s.Get("traffic.cardTitle", "road", The(ctx, c.Road));
            vm.Rows.Add(new ConfirmRowVm(s.Get(c.Full ? "traffic.cardPaysFull" : "traffic.cardPays", "pct", Pct(ctx, d.CouncilShare), "cost", ctx.Fmt.Coins(TrafficRules.Price(sim, c.Road))), ctx.Fmt.Coins(TrafficRules.Charge(sim, c.Road, c.Full))));
            if (!c.Full) vm.Rows.Add(new ConfirmRowVm(s.Get("traffic.cardWait"), s.Plural("roadway.days", d.SanctionDays)));
            vm.Rows.Add(new ConfirmRowVm(s.Get(c.Full ? "traffic.cardBuildNow" : "traffic.cardBuild"), ctx.Fmt.Duration(TrafficRules.Hours(sim, c.Road) * 3600L)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("roadway.cardThen"), s.Get("roadway.cardThenValue", "upkeep", ctx.Fmt.Coins(RoadWayRules.Upkeep(sim, c.Road) * times), "renewal", ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, c.Road) * times), "seasons", Int(ctx, d.RenewalSeasons))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("traffic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
        }

        // ---- the bell and the news ----

        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!TrafficRules.On(sim)) return;
            var s = ctx.Strings;
            for (int road = 0; road < RoadWayRules.Count(sim); road++)
            {
                RoadWayState w = RoadWayRules.Of(sim, road);
                var see = ActionVm.Open("road:" + road, s.Get("action.see"), new SheetRequest("Tile", RoadWayRules.Def(sim).Roads[road].Tiles[0]));
                if (w.Traffic == TrafficRules.Jammed && w.Widening == 0) list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("traffic.alertJam", "road", Capital(The(ctx, road)), "more", Part(ctx, TrafficRules.Def(sim).JamHaulage)), Action = see });
                else if (w.Avenue && ctx.Now - w.WidenAt < 86_400 && w.WidenAt > 0) list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get("traffic.alertAvenue", "road", Capital(The(ctx, road))), Action = see });
            }
        }

        internal static string Capital(string t) { return t.Length == 0 ? t : char.ToUpperInvariant(t[0]) + t.Substring(1); }

        /// <summary>One line of the away card or a toast, or null.</summary>
        public static string News(ViewContext ctx, SimEvent e)
        {
            if (e is AvenueOpened a) return ctx.Strings.Get("traffic.newsAvenue", "road", Capital(The(ctx, a.Road)));
            if (!(e is TrafficChanged t)) return null;
            return ctx.Strings.Get(t.Worse ? t.Step == TrafficRules.Jammed ? "traffic.newsJam" : "traffic.newsBusy" : t.Step == TrafficRules.Clear ? "traffic.newsClear" : "traffic.newsEased", "road", Capital(The(ctx, t.Road)), "more", Part(ctx, TrafficRules.Def(ctx.Sim).JamHaulage));
        }

        // ---- the Traffic layer ----

        internal static void Layer(ViewContext ctx, OverlayVm vm)
        {
            Simulation sim = ctx.Sim;
            RoadsDef d = RoadWayRules.Def(sim);
            for (int road = 0; road < d.Roads.Count; road++)
            {
                if (!BusRules.Laid(sim, road)) continue;
                foreach (int t in d.Roads[road].Tiles) if (!Sim.Core.Land.LandRules.Locked(sim, sim.State.Land.Tiles[t].ParcelId)) vm.Steps[t] = TrafficRules.Step(sim, road);
            }
            for (int i = 0; i <= TrafficRules.Jammed; i++) vm.Labels.Add(Word(ctx, i));
        }

        internal static bool LayerCard(ViewContext ctx, OverlayCardVm card, int tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int road = RoadWayRules.OfTile(sim, tile);
            if (road < 0 || !TrafficRules.On(sim) || !BusRules.Laid(sim, road)) return false;
            TrafficRules.Load now = TrafficRules.Today(sim, road);
            int step = TrafficRules.Step(sim, road);
            card.Title = RoadWayViews.Name(ctx, road);
            card.Value = s.Get("traffic.cardValue", "word", Word(ctx, step), "n", Int(ctx, now.AnAcre));
            card.Line = s.Get(step == TrafficRules.Clear ? "traffic.cardLineClear" : "traffic.cardLine", "people", s.Plural("traffic.people", now.People), "lorries", Lorries(ctx, now), "busy", Int(ctx, TrafficRules.BusyFrom(sim, road)), "jam", Int(ctx, TrafficRules.JammedFrom(sim, road)));
            if (TrafficRules.StepOf(sim, road, now.AnAcre) != step) // the word is the last season's: say what this one's end will do
            {
                string soon = FullNote(ctx, road, now, out _);
                card.Line += " " + soon + (soon.EndsWith(".") ? "" : ".");
            }
            card.OpenLabel = s.Get("traffic.openRoad");
            card.WhyKey = Why; card.WhyId = road * 10L + Full;
            return true;
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int road = (int)(id / 10), row = (int)(id % 10);
            if (row == TrafficPoliceViews.Row) return TrafficPoliceViews.WhyOf(ctx, road);
            TrafficDef d = TrafficRules.Def(sim);
            AvenueDef a = TrafficRules.Avenue(sim);
            TrafficRules.Load now = TrafficRules.Today(sim, road);
            if (row == Full || row == Who || row == Buses)
            {
                bool bus = row == Buses || now.Bus;
                TrafficRules.Load l = row == Buses ? TrafficRules.Of(sim, road, now.People, RoadWayRules.Of(sim, road).HauledLast, true) : now;
                var vm = new WhyVm { Title = s.Get(row == Buses ? "why.traffic.busTitle" : "why.traffic.title", "road", The(ctx, road)), Value = AnAcre(ctx, l.AnAcre) };
                vm.Rows.Add(new WhyRowVm(s.Get("why.traffic.people"), Int(ctx, l.People), s.Get(bus ? "why.traffic.peopleBus" : "why.traffic.peopleNote", "share", Part(ctx, d.BusShare))));
                vm.Rows.Add(new WhyRowVm(s.Get("why.traffic.lorries"), l.LorryPeople == 0 ? s.Get("why.traffic.none") : s.Get("why.traffic.lorryValue", "n", Int(ctx, l.LorryPeople)), l.LorryPeople == 0 ? s.Get("why.traffic.lorryNone", "people", Int(ctx, d.LoadPeople)) : s.Get("why.traffic.lorryNote", "lorries", Lorries(ctx, l), "people", Int(ctx, d.LoadPeople))));
                vm.Rows.Add(new WhyRowVm(s.Get("why.traffic.acres"), s.Plural("land.acres", l.Acres), s.Get("why.traffic.acresNote")));
                vm.Rows.Add(new WhyRowVm(s.Get("why.traffic.busy", "n", Int(ctx, TrafficRules.BusyFrom(sim, road))), s.Get("why.traffic.busyValue")));
                vm.Rows.Add(new WhyRowVm(s.Get("why.traffic.jam", "n", Int(ctx, TrafficRules.JammedFrom(sim, road))), s.Get("why.traffic.jamValue", "more", Pct(ctx, d.JamHaulage)), s.Get("why.traffic.jamNote", "fewer", Part(ctx, d.JamBus))));
                vm.Rows.Add(new WhyRowVm(s.Get("why.traffic.when"), null));
                vm.Footnote = s.Get("why.traffic.lesson");
                return vm;
            }
            string value = row == Price ? ctx.Fmt.Coins(TrafficRules.Price(sim, road)) : row == Ask ? ctx.Fmt.Coins(TrafficRules.Charge(sim, road, false)) : row == Time ? ctx.Fmt.Duration(TrafficRules.Hours(sim, road) * 3600L)
                : row == Upkeep ? ctx.Fmt.Coins(RoadWayRules.Upkeep(sim, road) * (RoadWayRules.Of(sim, road).Avenue ? 1 : a.UpkeepTimes)) : row == Renewal ? ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, road) * (RoadWayRules.Of(sim, road).Avenue ? 1 : a.UpkeepTimes)) : AnAcre(ctx, now.AnAcre);
            WhyVm words = WhyView.Words(ctx, "why.traffic.title." + row, value, "why.traffic." + row, "acre", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, a.PricePerAcre)), "acres", s.Plural("land.acres", RoadWayRules.OpenAcres(sim, road)), "pct", Pct(ctx, RoadWayRules.Def(sim).CouncilShare),
                "days", s.Plural("roadway.days", RoadWayRules.Def(sim).SanctionDays), "hours", Int(ctx, a.HoursPerAcre), "seasons", Int(ctx, RoadWayRules.Def(sim).RenewalSeasons), "busy", Int(ctx, d.Busy * a.Times), "jam", Int(ctx, d.Jammed * a.Times));
            words.Footnote = s.Get("why.traffic.lesson");
            return words;
        }
    }
}
