using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The events' <em>Why?</em>s (spec 027 §7): why a card came, what each choice costs, the odds in words, the fire's damage, what an answer cost or paid. Words, never a factor (ADR 0043).</summary>
    public static partial class WhyView
    {
        /// <summary>Why an event came and what its choices cost; on a repair card, how the fire's damage was worked out.</summary>
        private static WhyVm EventWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            EventsState st = EventRules.State(sim);
            PendingEvent p = st == null ? null : st.Waiting.Find(x => x.Id == id);
            if (p == null) return New(ctx, "why.event.title", "");
            EventsDef d = sim.Config.Game.Events;
            EventDef ev = d.Events[p.Def];
            if (ev.Id == EventsDef.FireRepair) return FireDamage(ctx, p);
            var s = ctx.Strings;
            WhyVm vm = New(ctx, "why.event.title", EventSheet.Title(ctx, p.Def));
            Row(vm, ctx, "why.event.came", s.Get(s.Has("event." + ev.Id + ".why." + p.Why) ? "event." + ev.Id + ".why." + p.Why : "event." + ev.Id + ".why.0", EventSheet.About(ctx, p, -1))); // a code with no sentence of its own reads as the event's general one
            for (int c = 0; c < ev.Choices.Count; c++)
            {
                long cost = EventRules.ChoiceCost(sim, p.Def, c, p);
                Row(vm, ctx, "why.event.choice", cost > 0 ? ctx.Fmt.Coins(cost) : s.Get("why.event.free"), "name", EventSheet.ChoiceLabel(ctx, p, c));
            }
            Row(vm, ctx, "why.event.odds", s.Get(ev.Disaster ? "why.event.oddsDisaster" : ev.Major ? "why.event.oddsMajor" : "why.event.oddsMinor"));
            int unanswered = EventRules.DefaultOf(sim, p); // what happens if you do not answer, whatever it costs
            long wait = EventRules.ChoiceCost(sim, p.Def, unanswered, p);
            if (unanswered != ev.Default) Text(vm, ctx, "why.event.millStrike");
            Text(vm, ctx, ev.Disaster ? "why.event.textDisaster" : wait > 0 ? "why.event.textPaid" : "why.event.text", "name", EventSheet.ChoiceLabel(ctx, p, unanswered), "cost", ctx.Fmt.Coins(wait));
            return vm;
        }

        /// <summary>The fire's damage: the building's worth, 35% of it, the tower's half and the preparation's half.</summary>
        private static WhyVm FireDamage(ViewContext ctx, PendingEvent p)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            FireDef f = sim.Config.Game.Events.FireDef;
            bool business = p.Target2 == 1; // a business burns by its own id, which can equal a building's
            Sim.Core.Land.Building b = business ? null : sim.State.Land.Buildings.Find(x => x.Id == p.Target);
            Sim.Core.Business.Business shop = business ? sim.State.Businesses.Businesses.Find(x => x.Id == p.Target) : null;
            long book = business ? (shop == null ? 0 : InsuranceRules.BusinessBook(shop)) : b == null ? 0 : b.BookValue;
            int tile = business ? (shop == null ? -1 : shop.TileId) : b == null ? -1 : b.TileId;
            EventsState st = EventRules.State(sim);
            WhyVm vm = New(ctx, "why.fire.title", Money(ctx, p.Param));
            if (tile >= 0)
            {
                bool tower = UtilityRules.FireWater(sim, tile);
                Row(vm, ctx, "why.fire.worth", Money(ctx, book));
                Sim.Core.Maths.Fixed damage = EventSheet.StationCame(ctx, p) ? StationRules.FireDamage(sim, tile, f.DamageShare) : f.DamageShare;
                Row(vm, ctx, "why.fire.share", Money(ctx, Sim.Core.Finance.Money.MulRate(book, damage)), "pct", Pct(ctx, damage));
                if (damage < f.DamageShare) Row(vm, ctx, "why.fire.station", s.Get("why.fire.stationYes", "pct", Pct(ctx, f.DamageShare)));
                Row(vm, ctx, "why.fire.tower", s.Get(tower ? "why.fire.towerYes" : "why.fire.towerNo"));
                Row(vm, ctx, "why.fire.prepared", s.Get(st.DisasterChoice == 1 ? "why.fire.preparedYes" : "why.fire.preparedNo"));
            }
            Row(vm, ctx, "why.fire.atOnce", s.Get("why.fire.atOnceValue", "bill", Money(ctx, p.Param), "days", ctx.Fmt.Integer(f.DowntimeDays)));
            Row(vm, ctx, "why.fire.slowly", s.Get("why.fire.slowlyValue", "bill", Money(ctx, Sim.Core.Finance.Money.MulRate(p.Param, f.SlowRepairShare)), "days", ctx.Fmt.Integer(f.SlowRepairDays)));
            Text(vm, ctx, "why.fire.text");
            return vm;
        }

        /// <summary>A past answer: the choice, what it cost or paid, and whether it was taken for you.</summary>
        /// <summary>Hard times still on: how long they last, what they cut and what they don't.</summary>
        private static WhyVm HardTimesWhy(ViewContext ctx, long id)
        {
            RecessionDef d = EventRules.Def(ctx.Sim).RecessionDef;
            EventEffect on = EventRules.State(ctx.Sim).Effects.Find(e => e.Kind == EventEffect.Recession && e.Until > ctx.Now);
            WhyVm vm = New(ctx, "event.recession.title", on == null ? "" : ctx.Fmt.Duration(on.Until - ctx.Now));
            Text(vm, ctx, "event.recession.about", "pct", ctx.Fmt.Percent(d.Cut), "seasons", ctx.Fmt.Integer(d.Seasons), "days", ctx.Fmt.Integer(d.Seasons * ctx.Sim.Clock.SecondsPerSeason / 86_400));
            vm.Footnote = ctx.Strings.Get("event.recession.why.0");
            return vm;
        }

        private static WhyVm EventHistWhy(ViewContext ctx, long index)
        {
            Simulation sim = ctx.Sim;
            EventsState st = EventRules.State(sim);
            var s = ctx.Strings;
            if (st == null || index < 0 || index >= st.History.Count) return New(ctx, "why.eventHist.title", "");
            EventRecord r = st.History[(int)index];
            EventDef ev = sim.Config.Game.Events.Events[r.Def];
            WhyVm vm = New(ctx, "why.eventHist.title", -r.Cash > EventSheet.PaidBack(sim, r) ? Money(ctx, -r.Cash - EventSheet.PaidBack(sim, r)) : s.Get("why.event.free"));
            Row(vm, ctx, "why.eventHist.chose", s.Get("event." + ev.Id + ".choice." + ev.Choices[r.Choice].Id));
            Row(vm, ctx, "why.eventHist.paid", r.Cash < 0 ? Money(ctx, -r.Cash) : s.Get("why.event.free"));
            if (EventSheet.PaidBack(sim, r) > 0) Row(vm, ctx, "why.eventHist.back", "−" + Money(ctx, EventSheet.PaidBack(sim, r)));
            Row(vm, ctx, "why.eventHist.how", s.Get(r.Defaulted ? "why.eventHist.howDefault" : "why.eventHist.howYou"));
            Text(vm, ctx, "why.eventHist.text");
            return vm;
        }
    }
}
