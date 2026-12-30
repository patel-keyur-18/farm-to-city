using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The industrial estate's sheet (US-302, spec 036 §3.5, Preview 3): one row a plot with its own buttons, none at the bottom.</summary>
    public static class EstateViews
    {
        public const string PlotWhy = "estatePlot";

        /// <param name="tapped">The parcel whose acre was tapped: its row says so, since all six open this one sheet.</param>
        public static SheetVm Build(ViewContext ctx, int tapped = -1)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "plot_sign", Title = s.Get("estate.title"), Subtitle = s.Get("estate.subtitle") };
            vm.Lines.Add(new LineVm(s.Get("estate.line"), null));
            BusinessWhere.AddEstateKinds(ctx, vm);
            vm.Lines.Add(LineVm.Header(s.Get("estate.plots")));
            int n = 0;
            foreach (ParcelDef d in sim.Config.Game.Map.Parcels)
                if (d.Estate)
                {
                    Parcel p = sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(d.Id)];
                    LineVm row = Row(ctx, p, d, ++n);
                    if (p.Id == tapped) row.Tag = s.Get("estate.thisOne");
                    vm.Lines.Add(row);
                }
            return vm;
        }

        private static LineVm Row(ViewContext ctx, Parcel p, ParcelDef d, int n)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string label = s.Get("estate.row", "n", ctx.Fmt.Integer(n), "acres", s.Plural("land.acres", d.Tiles.Count));
            string id = d.Id, rent = ctx.Fmt.Coins(LandUseRules.PlotRent(sim, p.Id));
            if (!p.Owned && p.EstateLease == 0)
                return new LineVm(label, s.Get("estate.free", "price", ctx.Fmt.Coins(LandRules.ParcelPrice(sim, p)), "rent", rent), PlotWhy, p.Id)
                {
                    Also = ActionVm.Checked(ctx, "leasePlot:" + id, s.Get("action.leaseShort"), null, ActionKind.Secondary, at => new LeaseEstatePlot(at, id)),
                    Action = ActionVm.Checked(ctx, "buyPlot:" + id, s.Get("action.buyPlot"), null, ActionKind.Primary, at => new BuyEstatePlot(at, id)),
                };

            Sim.Core.Business.Business b = null;
            int at0 = d.Tiles[0];
            foreach (int t in d.Tiles)
                if (b == null && Sim.Core.Business.BusinessRules.On(sim, t) is Sim.Core.Business.Business on) { b = on; at0 = t; }
            string what = b == null ? s.Get("estate.empty") : s.Get("estate.your", "name", s.Get(sim.Config.Game.Businesses.Types[b.Type].NameKey).ToLowerInvariant());
            string next = b == null ? s.Get("estate.next") : null;
            ActionVm see = b == null ? null : Go("seePlot:" + id, s.Get("action.see"), new SheetRequest("Tile", at0));

            if (p.Owned)
            {
                if (p.Listed)
                    return new LineVm(label, LandValueViews.ListedNote(ctx, p), PlotWhy, p.Id)
                    { Action = ActionVm.Checked(ctx, "cancelSale:" + id, s.Get("action.cancelSale"), null, ActionKind.Secondary, at => new CancelSale(at, id)) };
                return new LineVm(label, s.Get("estate.owned", "what", what), PlotWhy, p.Id)
                { Note = next, Action = see ?? Go("sellPlot:" + id, s.Get("action.sellPlot"), new SheetRequest("SellLand", d.Tiles[0])) };
            }

            if (p.EstateLease == (int)LeaseStatus.Ending)
                return new LineVm(label, s.Get("estate.ending"), PlotWhy, p.Id) { Badge = s.Get("estate.endingTag") };
            ActionVm end = ActionVm.Checked(ctx, "endPlot:" + id, s.Get("action.endLease"), null, ActionKind.Secondary, at => new EndEstateLease(at, id));
            if (b != null) end = end.As(end.Label, s.Get("estate.closeFirst"));
            return new LineVm(label, s.Get("estate.leased", "rent", rent, "what", what), PlotWhy, p.Id) { Note = next, Also = see, Action = end };
        }

        private static ActionVm Go(string id, string label, SheetRequest to) { return new ActionVm(id, label, null, ActionKind.Secondary, true, null, null, to); }

        /// <summary>"Industrial estate · 2 acres" for an estate plot, the soil and acres for other land.</summary>
        public static string ParcelName(ViewContext ctx, int parcelId)
        {
            GameDefs defs = ctx.Sim.Config.Game;
            ParcelDef d = defs.Map.Parcels[parcelId];
            string acres = ctx.Strings.Plural("land.acres", d.Tiles.Count);
            if (d.Estate) return ctx.Strings.Get("estate.plotName", "acres", acres);
            return ctx.Strings.Get("lands.parcel", "soil", ctx.Strings.Get(defs.Soils[ctx.Sim.State.Land.Tiles[d.Tiles[0]].Soil].NameKey), "acres", acres);
        }

        /// <summary>The Why? of a plot's price and rent (id: the parcel).</summary>
        internal static WhyVm Why(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long price = LandRules.ParcelPrice(sim, sim.State.Land.Parcels[(int)id]), rent = LandUseRules.PlotRent(sim, (int)id);
            var vm = new WhyVm { Title = s.Get("why.estatePlot.title"), Value = ctx.Fmt.Coins(price) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.estatePlot.price"), ctx.Fmt.Coins(price)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.estatePlot.rent", "pct", ctx.Fmt.Percent(sim.Config.Game.Town.LeaseYield)), ctx.Fmt.Coins(rent)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.estatePlot.seasons"), s.Plural("why.estatePlot.seasonsValue", rent <= 0 ? 0 : price / rent)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.estatePlot.who"), s.Get("why.estatePlot.district")));
            vm.Footnote = s.Get("why.estatePlot.lesson");
            return vm;
        }
    }
}
