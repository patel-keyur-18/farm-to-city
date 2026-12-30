using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>Big repairs on the pages that exist (US-342, spec 046 §7, Preview 70): a building's condition and next repair, the two buttons when one is due, the bell, the treasury's list.</summary>
    public static class RepairViews
    {
        public const string Why = "repair";
        public const int Condition = 0, Repair = 1;

        /// <summary>"the community hall".</summary>
        internal static string Name(ViewContext ctx, int i) { return ctx.Strings.Get("repair.name." + RepairRules.Ids[i]); }

        /// <summary>"The community hall".</summary>
        internal static string Title(ViewContext ctx, int i) { string n = Name(ctx, i); return char.ToUpperInvariant(n[0]) + n.Substring(1); }

        /// <summary>The kind of place each building stands on: its id's plot, but the secondary school's spare plot and the recycling yard on the post's.</summary>
        internal static string Plot(int i) { return i == RepairRules.Secondary ? "spare_plot" : (i == RepairRules.Recycling ? RepairRules.Ids[RepairRules.Collection] : RepairRules.Ids[i]) + "_plot"; }

        internal static int TileOf(Simulation sim, int i)
        {
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Kind == Plot(i)) return p.Tile;
            return -1;
        }

        internal static string ConditionText(ViewContext ctx, int i)
        {
            string pct = ctx.Fmt.Percent(RepairRules.Strength(ctx.Sim, i));
            int step = RepairRules.Of(ctx.Sim, i).Step;
            return step == 0 ? pct : ctx.Strings.Get(step == 1 ? "repair.worn" : "repair.wornOut", "pct", pct);
        }

        /// <summary>When the repair comes: under way, due now, at a close by its season's name, or in so many seasons.</summary>
        internal static string When(ViewContext ctx, int i)
        {
            var s = ctx.Strings;
            RepairState r = RepairRules.Of(ctx.Sim, i);
            if (r.ReadyAt > 0) return s.Get("repair.underWay", "time", ctx.Fmt.Duration(r.ReadyAt - ctx.Now));
            long left = RepairRules.SeasonsLeft(ctx.Sim, i);
            return left < 0 ? s.Get("repair.dueNow") : left <= 1 ? s.Get("repair.atClose", "season", FieldSheets.SeasonName(ctx, r.Due)) : s.Get("repair.inSeasons", "n", ctx.Fmt.Integer(left));
        }

        /// <summary>Adds what a town building's page says of its repair, after the page is made: every building on the plot of this kind.</summary>
        internal static void Add(ViewContext ctx, SheetVm vm, string kind)
        {
            Simulation sim = ctx.Sim;
            if (!RepairRules.On(sim)) return;
            for (int i = 0; i < RepairRules.Count; i++) if (Plot(i) == kind && RepairRules.InUse(sim, i) && RepairRules.Of(sim, i).Due >= 0) Rows(ctx, vm, i, i == RepairRules.Recycling);
        }

        /// <summary>The condition first in the page's first section and the repair last in it; a second building of the plot (the recycling yard) after everything, by its name.</summary>
        private static void Rows(ViewContext ctx, SheetVm vm, int i, bool second)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            RepairState r = RepairRules.Of(sim, i);
            var condition = new LineVm(second ? s.Get("repair.conditionOf", "what", Title(ctx, i)) : s.Get("repair.condition"), ConditionText(ctx, i), Why, i * 10 + Condition);
            var repair = new LineVm(second ? s.Get("repair.bigOf", "what", Title(ctx, i)) : s.Get("repair.big"), ctx.Fmt.Coins(RepairRules.Price(sim, i)), Why, i * 10 + Repair)
                { ValueRight = true, Note = r.ReadyAt > 0 ? When(ctx, i) : s.Get("repair.byTown", "when", When(ctx, i)) };
            if (second || i == RepairRules.SolarPark || i == RepairRules.College || i == RepairRules.Hospital) { vm.Lines.Add(condition); vm.Lines.Add(repair); }
            else
            {
                int first = vm.Lines.Count > 0 && vm.Lines[0].IsHeader ? 0 : -1, next = vm.Lines.FindIndex(first + 1, l => l.IsHeader); // a page may open with rows of its own, under no heading
                vm.Lines.Insert(next < 0 ? vm.Lines.Count : next, repair);
                vm.Lines.Insert(first + 1, condition);
            }
            if (r.Step > 0 && !second) vm.Subtitle = s.Get("repair.sub", "pct", ctx.Fmt.Percent(RepairRules.Strength(sim, i)));
            if (r.Step > 0 && r.ReadyAt == 0)
                vm.Lines.Insert(0, new LineVm(s.Get(r.Step == 1 ? "repair.wornNote" : "repair.wornOutNote", "what", Title(ctx, i), "now", ctx.Fmt.Percent(RepairRules.Strength(sim, i)), "then", ctx.Fmt.Percent(RepairRules.Def(sim).WornOut)), null) { Banner = true, NoteTone = Tone.Warn });
            if (RepairRules.CanRepair(sim, i) != RejectReason.None) return;
            string price = ctx.Fmt.Coins(RepairRules.Price(sim, i));
            ActionVm now = ActionVm.Checked(ctx, "repair:" + i, s.Get("repair.now"), s.Get("repair.fromTown", "amount", price), ActionKind.Primary, at => new RepairBuilding(at, i, false));
            if (!now.Enabled && sim.State.Treasury.Cash < RepairRules.Price(sim, i)) // it is the town that is short, not you
                now = new ActionVm(now.Id, now.Label, now.Detail, ActionKind.Primary, false, s.Get("civic.poorReason", "cash", ctx.Fmt.Coins(sim.State.Treasury.Cash), "cost", price), at => new RepairBuilding(at, i, false));
            ActionVm give = ActionVm.Checked(ctx, "repairGift:" + i, s.Get("repair.give"), s.Get("repair.ofYours", "amount", price), ActionKind.Secondary, at => new RepairBuilding(at, i, true));
            if (vm.Actions.Count == 0) { vm.Actions.Add(now); vm.Actions.Add(give); }
            else { repair.ValueRight = false; repair.Action = now; repair.Also = give; } // the page has its one line of buttons already: they go on the row
        }

        /// <summary>The bell (R2): a worn building until it is mended, and a repair the coming close or the one after should pay, with whether the town has the money.</summary>
        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            foreach (int i in RepairRules.Coming(sim))
            {
                RepairState r = RepairRules.Of(sim, i);
                if (r.ReadyAt > 0 || (r.Step == 0 && RepairRules.SeasonsLeft(sim, i) > 1)) continue;
                ActionVm see = ActionVm.Open("repair:" + i, s.Get("action.see"), new SheetRequest("Tile", TileOf(sim, i)));
                if (r.Step > 0) { list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = s.Get("alert.repairWorn", "what", Title(ctx, i), "pct", ctx.Fmt.Percent(RepairRules.Strength(sim, i))), Action = see }); continue; }
                long missing = RepairRules.ShortFor(sim, i);
                list.Add(new AlertVm
                {
                    Level = AlertLevel.Decision, Action = see,
                    Text = s.Get("alert.repairDue", "what", Title(ctx, i), "season", FieldSheets.SeasonName(ctx, r.Due), "amount", ctx.Fmt.Coins(RepairRules.Price(sim, i)),
                        "money", missing == 0 ? s.Get("alert.repairEnough") : s.Get("alert.repairShort", "amount", ctx.Fmt.Coins(missing))),
                });
            }
        }

        /// <summary>The treasury's <em>Big repairs coming</em>: the next three, apart from the season's figures (each comes once in years).</summary>
        internal static void Coming(ViewContext ctx, SheetVm vm)
        {
            List<int> coming = RepairRules.Coming(ctx.Sim);
            if (coming.Count == 0) return;
            vm.Lines.Add(LineVm.Header(ctx.Strings.Get("repair.coming")));
            for (int k = 0; k < coming.Count && k < 3; k++)
                vm.Lines.Add(new LineVm(Title(ctx, coming[k]), ctx.Fmt.Coins(RepairRules.Price(ctx.Sim, coming[k])), Why, coming[k] * 10 + Repair) { Note = When(ctx, coming[k]), ValueRight = true });
        }

        /// <summary>The message when a building drops a step.</summary>
        public static string Toast(ViewContext ctx, RepairMissed e) { return ctx.Strings.Get("toast.repairMissed", "what", Title(ctx, e.Building), "pct", ctx.Fmt.Percent(RepairRules.Strength(ctx.Sim, e.Building))); }

        /// <summary>The confirm card: the price, the day it takes and what is left of the purse that pays.</summary>
        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, RepairBuilding c)
        {
            var s = ctx.Strings;
            string price = ctx.Fmt.Coins(RepairRules.Price(sim, c.Building));
            vm.Title = s.Get("repair.cardTitle", "what", Name(ctx, c.Building));
            vm.Subtitle = s.Get(c.Gift ? "repair.cardGift" : "repair.cardTown");
            vm.Rows.Add(new ConfirmRowVm(s.Get("repair.big"), price));
            vm.Rows.Add(new ConfirmRowVm(s.Get("roadway.cardRepairTime"), ctx.Fmt.Duration(RepairRules.Def(sim).Hours * 3600L)));
            vm.Rows.Add(new ConfirmRowVm(s.Get(c.Gift ? "repair.cardYours" : "civic.cardAfter"), ctx.Fmt.Coins(c.Gift ? after.State.Ledger.Cash : after.State.Treasury.Cash), total: true));
        }

        /// <summary>The card's promise and its button, set last (the general card sets its own first).</summary>
        internal static void Promise(ViewContext ctx, ConfirmCardVm vm, Simulation sim, RepairBuilding c)
        {
            var s = ctx.Strings;
            vm.GoLabel = s.Get("roadway.cardRepairGo", "amount", ctx.Fmt.Coins(RepairRules.Price(sim, c.Building)));
            vm.Warning = s.Get(c.Gift ? "repair.cardGiftNote" : "repair.cardNote", "seasons", ctx.Fmt.Integer(RepairRules.Def(sim).Seasons));
            vm.Reassure = true;
        }
    }

    public static partial class WhyView
    {
        private static WhyVm RepairWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            int i = (int)(id / 10);
            RepairsDef d = RepairRules.Def(sim);
            if (id % 10 == RepairViews.Condition)
            {
                WhyVm c = New(ctx, "why.repair.condition.title", RepairViews.ConditionText(ctx, i));
                Text(c, ctx, "why.repair.less", "what", RepairViews.Title(ctx, i), "less", ctx.Strings.Get("repair.less." + RepairRules.Ids[i]));
                Text(c, ctx, "why.repair.condition.text", "worn", ctx.Fmt.Percent(d.Worn), "out", ctx.Fmt.Percent(d.WornOut));
                return c;
            }
            WhyVm vm = New(ctx, "why.repair.big.title", Money(ctx, RepairRules.Price(sim, i)));
            if (i == RepairRules.OfCivic(CivicDef.Watchman) && WatchPostRules.Built(sim) > 1) Row(vm, ctx, "watch.repairPosts", ctx.Fmt.Integer(WatchPostRules.Built(sim))); // one repair for them all (ADR 0380)
            Row(vm, ctx, "why.repair.whole", Money(ctx, RepairRules.Whole(sim, i)));
            Row(vm, ctx, "why.repair.share", ctx.Fmt.Percent(d.Share));
            Row(vm, ctx, "why.repair.when", RepairViews.When(ctx, i));
            Text(vm, ctx, "why.repair.big.text", "years", ctx.Fmt.Integer(d.Seasons / ClockDef.SeasonsPerYear));
            return vm;
        }
    }
}
