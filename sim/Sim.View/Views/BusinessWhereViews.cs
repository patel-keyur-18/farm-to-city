using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Which land a business goes on, in words (ADR 0379, Preview 96): the row at the top of its page, the groups of the list of businesses, and the kinds the
    /// industrial estate takes.
    /// </summary>
    public static class BusinessWhere
    {
        public const string Why = "businessWhere", EstateKind = "Estate";

        /// <summary>The land a kind needs: shops, industry, farmland or a plot of the town's. The list's order.</summary>
        public enum Ground { Shops, Industry, Farm, Town }

        public static Ground Of(BusinessTypeDef t) { return t.Plot != null ? Ground.Town : t.Use == (int)Zone.Industrial ? Ground.Industry : t.Use == (int)Zone.Commercial ? Ground.Shops : Ground.Farm; }

        /// <summary>The estate's own page.</summary>
        internal static ActionVm SeeEstate(ViewContext ctx) { return new ActionVm("seeEstate", ctx.Strings.Get("action.see"), null, ActionKind.Secondary, true, null, null, new SheetRequest(EstateKind, 0)); }

        /// <summary>"Where it goes": the land, and what to do before it can open there.</summary>
        internal static LineVm Row(ViewContext ctx, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LineVm Line(string value, string note) { return new LineVm(s.Get("where.row"), value, Why, type) { Icon = "field", Note = note }; }
            bool planned = LandUseRules.On(sim), pitch = t.IsShop, ready = Ready(ctx, type);
            string Next(string todo) { return ready ? s.Get("where.ready") : todo; }
            if (!planned) return Line(s.Get(pitch ? "where.pitchOrAcre" : "where.acre"), null);
            switch (Of(t))
            {
                case Ground.Shops:
                    return Line(s.Get(pitch ? "where.pitchOrShops" : "where.shops"), pitch && ShopRules.FreePitch(sim) >= 0 ? s.Get("where.pitchFree") : Next(s.Get("where.shopsNote")));
                case Ground.Farm: return Line(s.Get("where.farm"), Next(s.Get("where.farmNote")));
                case Ground.Industry:
                    if (!LandUseRules.EstateOnly(sim)) return Line(s.Get("where.industry"), Next(s.Get("where.industryNote", "needs", Needs(ctx, t))));
                    (int free, int all) = Plots(sim, t.Acres);
                    LineVm estate = Line(s.Get("where.estate"), ready ? s.Get("where.plotReady") : free == 0 ? s.Get(t.Acres > 1 ? "where.noneFreeTwo" : "where.noneFree")
                        : s.Get(t.Acres > 1 ? "where.freeTwo" : "where.free", "n", ctx.Fmt.Integer(free), "all", ctx.Fmt.Integer(all)));
                    if (!ready && free == 0) estate.NoteTone = Tone.Warn;
                    estate.Action = SeeEstate(ctx);
                    return estate;
                default: return null; // its page has the town's plot, its rent and what it waits for
            }
        }

        /// <summary>What to tap on the map to place this kind: a field of yours, or for industry from the Town a plot of the estate.</summary>
        public static string Hint(ViewContext ctx, int type)
        {
            BusinessTypeDef t = BusinessRules.Defs(ctx.Sim).Types[type];
            return ctx.Strings.Get(t.Acres == 2 ? "place.twoAcresHint" : Of(t) == Ground.Industry && LandUseRules.EstateOnly(ctx.Sim) ? "place.estateHint" : "place.businessHint");
        }

        /// <summary>The estate's plots of at least this many acres: free, and all of them.</summary>
        private static (int Free, int All) Plots(Simulation sim, int acres)
        {
            int free = 0, all = 0;
            foreach (Parcel p in sim.State.Land.Parcels)
            {
                ParcelDef d = sim.Config.Game.Map.Parcels[p.Id];
                if (!d.Estate || d.Tiles.Count < acres) continue;
                all++;
                if (!p.Owned && p.EstateLease == 0) free++;
            }
            return (free, all);
        }

        /// <summary>An acre or plot of yours it could open on now.</summary>
        private static bool Ready(ViewContext ctx, int type)
        {
            foreach (HutPlaceVm place in BusinessPlacement.Places(ctx, type)) if (place.Allowed) return true;
            return false;
        }

        /// <summary>"road · power · water": what its plot needs.</summary>
        private static string Needs(ViewContext ctx, BusinessTypeDef t)
        {
            var words = new List<string>();
            foreach (PlotNeed need in new[] { PlotNeed.Road, PlotNeed.Power, PlotNeed.Grid, PlotNeed.Water })
                if (((PlotNeed)t.Needs & need) != 0) words.Add(ctx.Strings.Get("where.need." + need.ToString().ToLowerInvariant()));
            string last = words[words.Count - 1];
            return words.Count == 1 ? last : ctx.Strings.Get("hold.and", "a", string.Join(", ", words.GetRange(0, words.Count - 1)), "b", last);
        }

        internal static WhyVm WhyOf(ViewContext ctx, long type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[(int)type];
            Ground g = Of(t);
            bool estate = LandUseRules.EstateOnly(sim);
            string key = !LandUseRules.On(sim) ? "early" : g == Ground.Shops ? "shops" : g == Ground.Farm ? "farm" : estate ? "estate" : "industry";
            LineVm row = Row(ctx, t, (int)type);
            var rows = new List<string> { "why.where." + key };
            if (g == Ground.Industry)
            {
                if (((PlotNeed)t.Needs & PlotNeed.Grid) != 0) rows.Add("why.where.grid");
                if (t.Acres > 1) rows.Add("why.where.two");
                if (estate) rows.Add("why.where.stays");
            }
            else if (g == Ground.Shops && t.IsShop) rows.Add("why.where.pitch");
            var vm = new WhyVm { Title = s.Get("where.row"), Value = row?.Value ?? "", Footnote = g == Ground.Industry && LandUseRules.On(sim) ? s.Get("why.where.foot") : null };
            foreach (string r in rows) vm.Rows.Add(new WhyRowVm(s.Get(r), null));
            return vm;
        }

        // ---- the list ----

        /// <summary>A kind's picture button: its name and what it costs, or why it waits. <paramref name="have"/>: on the estate's page, one you have says so.</summary>
        internal static ActionVm Button(ViewContext ctx, int type, bool onEstate = false)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            bool open = BusinessRules.Unlocked(sim, t);
            string locked = s.Get("businesses.locked." + sim.Config.Game.Onboarding.Eras[t.Era].Id), name = BusinessWords.Name(ctx, t);
            if (onEstate && t.Acres > 1) locked = s.Get("estate.acresThen", "acres", s.Plural("land.acres", t.Acres), "text", locked);
            string detail = s.Get(t.IsShop ? "businesses.fromPitch" : "businesses.from", "cost", ctx.Fmt.Coins(BusinessRules.Cost(sim, t, t.IsShop ? 0 : -1)));
            if (onEstate && t.Acres > 1) detail = s.Get("estate.acresThen", "acres", s.Plural("land.acres", t.Acres), "text", detail);
            if (onEstate && sim.State.Businesses.Businesses.Exists(b => b.Type == type && b.Status != BusinessStatus.Closed)) detail = s.Get("estate.haveOne");
            var opens = new SheetRequest("BusinessResearch", type);
            if (open && ExitSheet.Again(ctx, t) is string again) return new ActionVm("start:" + t.Id, name, again, ActionKind.Open, true, null, null, opens) { Icon = t.Id, LooksLocked = true }; // its page still opens and says why
            return new ActionVm("start:" + t.Id, name, detail, ActionKind.Open, open, open ? null : locked, null, opens) { Icon = t.Id };
        }

        /// <summary>Picture buttons three to a row: six in one row left each a letter wide (Sprint 16, the shops).</summary>
        internal static void AddButtons(SheetVm vm, List<ActionVm> buttons)
        {
            for (int i = 0; i < buttons.Count; i += 3) vm.Lines.Add(new LineVm(null, null) { Buttons = buttons.GetRange(i, System.Math.Min(3, buttons.Count - i)) });
        }

        /// <summary>Every kind there is, by era (types are saved by index: new ones go last in content), and from the town plan grouped by the land it needs.</summary>
        internal static void AddList(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessDefs d = BusinessRules.Defs(sim);
            var order = new List<int>();
            for (int era = 0; order.Count < d.Types.Count; era++)
                for (int i = 0; i < d.Types.Count; i++) if (d.Types[i].Era == era) order.Add(i);
            if (!LandUseRules.On(sim)) { AddButtons(vm, order.ConvertAll(i => Button(ctx, i))); return; } // before the Township any free acre of yours takes any of them
            foreach (Ground g in new[] { Ground.Shops, Ground.Industry, Ground.Farm, Ground.Town })
            {
                List<int> kinds = order.FindAll(i => Of(d.Types[i]) == g);
                if (kinds.Count == 0) continue;
                bool own = g == Ground.Industry && !LandUseRules.EstateOnly(sim);
                vm.Lines.Add(LineVm.Header(s.Get("where.group." + (g == Ground.Shops ? "shops" : g == Ground.Farm ? "farm" : g == Ground.Town ? "town" : own ? "industry" : "estate"))));
                if (own) vm.Lines.Add(new LineVm(s.Get("where.untilTown"), null) { Dim = true });
                AddButtons(vm, kinds.ConvertAll(i => Button(ctx, i)));
            }
        }

        /// <summary>The estate's page: what can open there.</summary>
        internal static void AddEstateKinds(ViewContext ctx, SheetVm vm)
        {
            BusinessDefs d = BusinessRules.Defs(ctx.Sim);
            var kinds = new List<ActionVm>();
            for (int era = 0; era < ctx.Sim.Config.Game.Onboarding.Eras.Count; era++)
                for (int i = 0; i < d.Types.Count; i++) if (d.Types[i].Era == era && Of(d.Types[i]) == Ground.Industry) kinds.Add(Button(ctx, i, true));
            vm.Lines.Add(LineVm.Header(ctx.Strings.Get("estate.canOpen")));
            AddButtons(vm, kinds);
        }
    }
}
