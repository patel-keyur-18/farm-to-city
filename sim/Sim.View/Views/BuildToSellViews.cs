using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Build to sell (spec 038 §3.5, Preview 12, US-305): the section on the Build a home sheet, its confirm card, and the row on a house waiting for a family.
    /// A number's *Why?* is the <see cref="Why"/> source, its id the acre × 10 plus the row.
    /// </summary>
    public static class BuildToSellSheets
    {
        public const string Why = "buildToSell";

        public const int Waiting = 1, Cost = 2, Fetch = 3, Land = 4;

        /// <summary>The section's rows (nothing when you have no open firm or the acre cannot take one).</summary>
        internal static void Section(ViewContext ctx, SheetVm vm, int tileId, bool puccaOffered, string puccaBlocked)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (BuildToSellRules.Check(sim, tileId) != RejectReason.None) return;
            if (sim.State.Land.Parcels[sim.State.Land.Tiles[tileId].ParcelId].Protected) return;
            vm.Lines.Add(LineVm.Header(s.Get("buildToSell.header")));
            vm.Lines.Add(new LineVm(s.Get("buildToSell.waiting"), ctx.Fmt.Integer(BuildToSellRules.Waiting(sim)), Why, tileId * 10L + Waiting) { Icon = "population" });
            foreach (bool pucca in new[] { false, true })
            {
                bool p = pucca;
                BuildQuote q = ConstructionRules.Quote(sim, p ? UpgradeDef.New : "family_house", BuildProject.Yours, 1);
                long price = BuildToSellRules.PriceOf(sim, tileId, p);
                ActionVm build = ActionVm.Checked(ctx, "buildToSell:" + (p ? 1 : 0), s.Get("buildToSell.action"), null, ActionKind.Primary, at => new BuildToSell(at, tileId, p));
                var line = new LineVm(s.Get(p ? "buildToSell.pucca" : "buildToSell.kutcha"),
                    s.Get("buildToSell.value", "cost", ctx.Fmt.Coins(q.Total), "hours", ctx.Fmt.Integer(q.Hours), "price", ctx.Fmt.Coins(price)), Why, tileId * 10L + Fetch + (p ? 10 : 0));
                line.Action = p && !puccaOffered ? build.As(build.Label, puccaBlocked) : build;
                vm.Lines.Add(line);
            }
        }

        /// <summary>The confirm card (Preview 12, screen 2).</summary>
        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, BuildToSell c)
        {
            var s = ctx.Strings;
            BuildQuote q = ConstructionRules.Quote(sim, c.Pucca ? UpgradeDef.New : "family_house", BuildProject.Yours, 1);
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[c.TileId].ParcelId];
            vm.Subtitle = s.Get("buildToSell.cardSubtitle");
            vm.Rows.Add(new ConfirmRowVm(s.Get("buildToSell.waiting"), ctx.Fmt.Integer(BuildToSellRules.Waiting(sim))));
            (string Label, string Value)? firm = FirmSheets.CardLine(ctx, q);
            if (firm != null) vm.Rows.Add(new ConfirmRowVm(firm.Value.Label, firm.Value.Value));
            vm.Rows.Add(new ConfirmRowVm(s.Get("buildToSell.cardCost"), ctx.Fmt.Coins(sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("buildToSell.cardLand"), s.Get("buildToSell.cardLandValue", "price", ctx.Fmt.Coins(BuildToSellRules.HalfAcre(sim, p)))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("buildToSell.cardFetch"), ctx.Fmt.Coins(BuildToSellRules.PriceOf(sim, c.TileId, c.Pucca))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), true));
        }

        /// <summary>A house still waiting for a family: the row says so and lets you let it instead.</summary>
        internal static void HouseRow(ViewContext ctx, LineVm line, Building b)
        {
            var s = ctx.Strings;
            long id = b.Id;
            line.Note = s.Get("buildToSell.forSale", "price", ctx.Fmt.Coins(BuildToSellRules.Price(ctx.Sim, b)));
            line.Action = ActionVm.Checked(ctx, "letToSell:" + id, s.Get("buildToSell.let"), null, ActionKind.Secondary, at => new LetToSell(at, id));
        }

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 10);
            bool pucca = (id / 10) % 2 == 1 && row == Fetch;
            switch (row)
            {
                case Waiting:
                    return Make(ctx, "why.buildToSell.waiting.title", ctx.Fmt.Integer(BuildToSellRules.Waiting(sim)), "why.buildToSell.waiting.text");
                case Cost:
                    return Make(ctx, "why.buildToSell.cost.title", "", "why.buildToSell.cost.text");
                default:
                    ConstructionDef d = ConstructionRules.Def(sim);
                    var vm = new WhyVm { Title = s.Get("why.buildToSell.fetch.title"), Value = "" };
                    vm.Rows.Add(new WhyRowVm(s.Get("why.buildToSell.fetch.text", "margin", ctx.Fmt.Percent(d.SaleMargin), "mason", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.MasonDay))), null));
                    return vm;
            }
        }

        private static WhyVm Make(ViewContext ctx, string titleKey, string value, string textKey)
        {
            var vm = new WhyVm { Title = ctx.Strings.Get(titleKey), Value = value };
            vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(textKey), null));
            return vm;
        }
    }
}
