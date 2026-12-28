using Sim.Core.Farm;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>Land value as the player reads it (US-143, spec 024 §3.1, §3.4): the multiplier of an acre and of a parcel, its Why?, and the sale choice.</summary>
    public static class LandValueViews
    {
        /// <summary>"×1.14", or null before the Township (land value exists from it on).</summary>
        public static string Mult(ViewContext ctx, Fixed lv) { return ctx.Strings.Get("landValue.mult", "n", ctx.Fmt.Decimal2(lv)); }

        /// <summary>What an acre is worth and against a plain one: "1,49,000 coins · 24% over a plain acre".</summary>
        public static string Worth(ViewContext ctx, int tileId, Fixed lv)
        {
            return ctx.Fmt.Coins(LandRules.PriceAt(ctx.Sim, ctx.Sim.State.Land.Tiles[tileId], lv)) + " · " + Against(ctx, lv);
        }

        /// <summary>"24% over a plain acre", "a plain acre's worth", "5% under a plain acre".</summary>
        public static string Against(ViewContext ctx, Fixed lv)
        {
            Fixed d = lv - Fixed.One;
            long pct = (d * Fixed.FromInt(100)).RoundToLong();
            return pct == 0 ? ctx.Strings.Get("landValue.plain") : ctx.Strings.Get(pct > 0 ? "landValue.over" : "landValue.under", "pct", ctx.Fmt.Integer(System.Math.Abs(pct)) + "%");
        }

        internal static string Cap(string text) { return char.ToUpperInvariant(text[0]) + text.Substring(1); }

        /// <summary>The average land value of a parcel's acres.</summary>
        public static Fixed Average(Simulation sim, int parcelId)
        {
            var tiles = sim.Config.Game.Map.Parcels[parcelId].Tiles;
            Fixed sum = Fixed.Zero;
            foreach (int t in tiles) sum += LandValueRules.Of(sim, t);
            return sum / Fixed.FromInt(tiles.Count);
        }

        /// <summary>The land value of the acre the player tapped, as a sheet row with its Why?; none before the Township.</summary>
        public static LineVm AcreRow(ViewContext ctx, int tileId)
        {
            if (!LandValueRules.On(ctx.Sim)) return null;
            Fixed lv = LandValueRules.Of(ctx.Sim, tileId);
            return new LineVm(ctx.Strings.Get("land.value"), Worth(ctx, tileId, lv), "landValue", tileId);
        }

        /// <summary>The Why? of an acre's land value: each part that counts in words with what it adds, what is not near enough yet, the bounds.</summary>
        internal static WhyVm Why(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LandValueDef d = LandValueRules.Def(sim);
            var vm = new WhyVm { Title = s.Get("why.landValue.title"), Value = WhyView.Effect(ctx, LandValueRules.Of(sim, tileId)) }; // words, not a factor (ADR 0043)
            vm.Rows.Add(new WhyRowVm(s.Get("why.landValue.start"), s.Get("why.landValue.plain")));
            var missing = new List<string>();
            string[] keys = { "district", "lane", "school", "secondary", "college", "clinic", "square", "water", "jobs", "size" };
            var parts = LandValueRules.Parts(sim, tileId);
            foreach (LandPart p in parts)
                vm.Rows.Add(new WhyRowVm(s.Get("why.landValue." + p.Key, "m", ctx.Fmt.Integer(Metres(d, p.Key, sim)), "n", ctx.Fmt.Integer(p.Count)), Signed(ctx, p.Value)));
            foreach (string k in new[] { "school", "secondary", "clinic", "square", "water", "jobs" })
                if (!parts.Exists(p => p.Key == k)) missing.Add(s.Get("why.landValue.not." + k));
            vm.Rows.Add(new WhyRowVm(s.Get("why.landValue.bounds"), s.Get("why.landValue.boundsValue", "low", WhyView.Effect(ctx, d.Floor), "high", WhyView.Effect(ctx, d.Ceiling))));
            if (missing.Count > 0) vm.Rows.Add(new WhyRowVm(s.Get("why.landValue.missing", "list", string.Join(", ", missing)), null));
            vm.Rows.Add(new WhyRowVm(s.Get("why.landValue.read"), null));
            FieldRows(ctx, vm, tileId);
            vm.Footnote = s.Get("why.landValue.lesson");
            return vm;
        }

        // A field of yours (spec 037 §3.6, AC-15): last season's takings less seed and fertiliser beside what it would fetch once as a plot.
        private static void FieldRows(ViewContext ctx, WhyVm vm, int tileId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Tile tile = sim.State.Land.Tiles[tileId];
            Parcel parcel = sim.State.Land.Parcels[tile.ParcelId];
            if (!parcel.Owned || parcel.Leased || !LandRules.Tillable(tile.Terrain) || sim.State.Orchards?.Orchards.Exists(o => o.TileId == tileId) == true) return;
            long? earned = FieldIncome.LastSeason(sim, tileId);
            vm.Rows.Add(new WhyRowVm(s.Get(earned < 0 ? "why.landValue.lost" : "why.landValue.earned"),
                earned == null ? s.Get("why.landValue.noHarvest") : ctx.Fmt.Coins(System.Math.Abs(earned.Value))));
            if (!parcel.Protected)
            {
                long price = LandRules.ParcelPrice(sim, parcel) / sim.Config.Game.Map.Parcels[parcel.Id].Tiles.Count;
                if (ZoningRules.ZoneOf(parcel) == Zone.Agricultural && sim.Config.Game.Town != null) price -= Money.MulRate(price, sim.Config.Game.Town.FeeRate);
                vm.Rows.Add(new WhyRowVm(s.Get("why.landValue.plot"), s.Get("why.landValue.about", "coins", ctx.Fmt.Coins(price))));
            }
            vm.Rows.Add(new WhyRowVm(s.Get(parcel.Protected ? "why.landValue.takingsInherited" : "why.landValue.takings"), null));
        }

        /// <summary>"+5%" or "−4%": a part that adds or takes.</summary>
        private static string Signed(ViewContext ctx, Fixed part)
        {
            long n = (part * Fixed.FromInt(100)).RoundToLong();
            return (n < 0 ? "−" : "+") + ctx.Fmt.Integer(System.Math.Abs(n)) + "%";
        }

        private static int Metres(LandValueDef d, string key, Simulation sim)
        {
            switch (key)
            {
                case "school": return sim.Config.Game.School.Reach;
                case "secondary": return sim.Config.Game.Town.Secondary.Reach;
                case "college": return sim.Config.Game.Town.College.LandReach;
                case "clinic": return sim.Config.Game.Township.Clinic.Reach;
                case "square": return d.SquareReach;
                case "water": return d.WaterReach;
                case "jobs": return d.JobReach;
                default: return 0;
            }
        }

        /// <summary>"2 days": a wait in whole days.</summary>
        public static string Days(ViewContext ctx, long seconds) { return ctx.Strings.Plural("road.daysValue", (int)(seconds / 86400)); }

        /// <summary>The note under an owned parcel on Your land: its land value, or what a listing is waiting for.</summary>
        public static string ListedNote(ViewContext ctx, Parcel p)
        {
            return ctx.Strings.Get("lands.listed", "price", ctx.Fmt.Coins(p.SlowSalePrice), "left", ctx.Fmt.Duration(System.Math.Max(0, p.SlowSaleEnds - ctx.Now)));
        }
    }

    /// <summary>"Sell this land" in the Township (spec 024 §3.4): the two ways side by side, with the difference in coins.</summary>
    public static class SellLandSheet
    {
        public static SheetVm Build(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            var s = ctx.Strings;
            Parcel parcel = sim.State.Land.Parcels[sim.State.Land.Tiles[tileId].ParcelId];
            ParcelDef d = defs.Map.Parcels[parcel.Id];
            long value = LandRules.ParcelPrice(sim, parcel);
            long quick = Money.RoundToCoin(Money.MulRate(value, defs.Land.QuickSaleFactor));
            var vm = new SheetVm { Icon = "land", Title = s.Get("sellLand.title"), Subtitle = EstateViews.ParcelName(ctx, parcel.Id) };
            vm.Lines.Add(new LineVm(s.Get("sellLand.value"), ctx.Fmt.Coins(value), "landPrice", tileId));
            vm.Lines.Add(LineVm.Header(s.Get("sellLand.now")));
            vm.Lines.Add(new LineVm(s.Get("sellLand.nowReceive", "percent", ctx.Fmt.Percent(defs.Land.QuickSaleFactor)), ctx.Fmt.Coins(quick), "resale", tileId));
            vm.Lines.Add(LineVm.Header(s.Get("sellLand.slow")));
            vm.Lines.Add(new LineVm(s.Get("sellLand.slowReceive", "wait", LandValueViews.Days(ctx, LandValueRules.Def(sim).SlowSaleSeconds)), ctx.Fmt.Coins(value), "landPrice", tileId));
            vm.Lines.Add(new LineVm(s.Get("sellLand.more"), "+" + ctx.Fmt.Coins(value - quick), "landPrice", tileId));
            vm.Lines.Add(new LineVm(s.Get("sellLand.note"), null));
            string id = d.Id;
            vm.Actions.Add(ActionVm.Checked(ctx, "sellSlow:" + id, s.Get("action.sellSlow"), s.Get("sellLand.slowDetail", "price", ctx.Fmt.Coins(value), "wait", LandValueViews.Days(ctx, LandValueRules.Def(sim).SlowSaleSeconds)),
                ActionKind.Primary, at => new ListParcel(at, id)));
            vm.Actions.Add(ActionVm.Checked(ctx, "sellNow:" + id, s.Get("action.sellNow"), s.Get("sellLand.nowDetail", "price", ctx.Fmt.Coins(quick)), ActionKind.Danger, at => new SellParcel(at, id)));
            return vm;
        }
    }
}
