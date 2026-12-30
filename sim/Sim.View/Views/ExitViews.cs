using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>
    /// What a business is worth, and selling or branching it (spec 028 §3.3, Preview 17): a Settings section, the Sell or expand sheet, and the card that says where
    /// every coin of a sale went.
    /// </summary>
    public static class ExitSheet
    {
        public const string Kind = "SellExpand", ReceiptKind = "SaleReceipt";

        public static bool Applies(ViewContext ctx, Business b) { return ExitRules.On(ctx.Sim) && b.Status != BusinessStatus.Closed; }

        /// <summary>The worth in a sentence: "4.5 times a year's profit of 40,000 coins", or "what it holds" when that is more.</summary>
        private static string Basis(ViewContext ctx, Worth w)
        {
            var s = ctx.Strings;
            if (w.Value == w.Book) return s.Get("exit.basisHolds");
            return s.Get("exit.basisEarns", "times", ctx.Fmt.Decimal1(w.Multiple), "profit", ctx.Fmt.Coins(w.Profit));
        }

        /// <summary>Settings: the worth with its ?, and the way to sell or expand.</summary>
        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b)
        {
            if (!Applies(ctx, b)) return;
            var s = ctx.Strings;
            Worth w = ExitRules.Valuation(ctx.Sim, b);
            vm.Lines.Add(LineVm.Header(s.Get("exit.section")));
            vm.Lines.Add(new LineVm(s.Get("exit.worth"), ctx.Fmt.Coins(w.Value), "businessWorth", b.Id) { Icon = "coin", Note = b.Listed ? s.Get("exit.listedNote") : Basis(ctx, w) });
            OwnerSheet.AddSettings(ctx, vm, b);
            bool only = Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, b).OneOnly; // no second one to open: it can only be sold
            vm.Lines.Add(new LineVm(s.Get(only ? "exit.sellOnly" : "exit.sellRow"), s.Get(only ? "exit.sellOnlyWhy" : "exit.sellRowWhy")) { Icon = "coin", Action = ActionVm.Open("sellExpand", s.Get(only ? "exit.sellOnly" : "exit.sell"), new SheetRequest(Kind, b.Id)) });
        }

        public static SheetVm Build(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(id);
            if (b == null || !Applies(ctx, b)) return new SheetVm { Icon = "coin", Title = s.Get("reject.UnknownBusiness") };
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            ExitDef d = ExitRules.Defs(sim);
            Worth w = ExitRules.Valuation(sim, b);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get(t.OneOnly ? "exit.sellOnly" : "exit.title"), Subtitle = BusinessWords.Name(ctx, t) };
            vm.Lines.Add(LineVm.Header(s.Get("exit.worthHeader")));
            vm.Lines.Add(new LineVm(s.Get("exit.worth"), ctx.Fmt.Coins(w.Value), "businessWorth", id) { Icon = "coin", Note = Basis(ctx, w) });
            vm.Lines.Add(new LineVm(s.Get("exit.holds"), ctx.Fmt.Coins(w.Book), "businessHolds", id) { Icon = "coin", Note = s.Get("exit.holdsNote") });
            OwnerSheet.AddSettings(ctx, vm, b);
            vm.Lines.Add(LineVm.Header(s.Get("exit.sellHeader")));
            vm.Lines.Add(AfterSale(ctx, b.Type)); // before any button: what a sale asks of you (Preview 93)
            long low = ExitRules.PriceAt(w, d.BuyerLow), high = ExitRules.PriceAt(w, d.BuyerHigh), rushed = ExitRules.PriceAt(w, d.RushedShare);
            if (b.Listed)
            {
                long left = b.CompletesAt - ctx.Now;
                var listed = new LineVm(s.Get("exit.listed", "ago", ctx.Fmt.Duration(ctx.Now - b.ListedAt)), b.Rushed ? s.Get("exit.listedRushed", "left", ctx.Fmt.Duration(System.Math.Max(0, left))) : s.Get("exit.listedWait", "left", ctx.Fmt.Duration(System.Math.Max(0, left))), "businessSale", id)
                    { Icon = "coin", Note = s.Get("exit.runsUntil", "name", BusinessWords.InSentence(ctx, t)) };
                long idc = id;
                listed.Action = ActionVm.Checked(ctx, "cancelSale", s.Get("exit.cancel"), null, ActionKind.Secondary, at => new CancelBusinessSale(at, idc));
                vm.Lines.Add(listed);
            }
            else
            {
                long idc = id;
                var list = new LineVm(s.Get("exit.list"), s.Get(low <= w.Book ? "exit.listWhyFloor" : "exit.listWhy", "low", ctx.Fmt.Coins(low), "high", ctx.Fmt.Coins(high), "days", s.Get("exit.days", "min", ctx.Fmt.Integer(d.SaleDaysMin), "max", ctx.Fmt.Integer(d.SaleDaysMax)),
                    "lo", ctx.Fmt.Percent(d.BuyerLow), "hi", ctx.Fmt.Percent(d.BuyerHigh)), "businessSale", id) { Icon = "coin" };
                list.Action = ActionVm.Checked(ctx, "list", s.Get("exit.listButton"), null, ActionKind.Secondary, at => new ListBusiness(at, idc, false));
                vm.Lines.Add(list);
                var rush = new LineVm(s.Get("exit.rush"), s.Get(rushed <= w.Book ? "exit.rushWhyFloor" : "exit.rushWhy", "pct", ctx.Fmt.Percent(d.RushedShare), "price", ctx.Fmt.Coins(rushed)), "businessSale", id) { Icon = "coin" };
                rush.Action = ActionVm.Checked(ctx, "rush", s.Get("exit.rushButton"), null, ActionKind.Secondary, at => new ListBusiness(at, idc, true));
                vm.Lines.Add(rush);
            }
            if (t.OneOnly) return vm; // no second one to open (you enlarge it)
            vm.Lines.Add(LineVm.Header(s.Get("exit.branchHeader")));
            int branches = ExitRules.Branches(sim, b.Type);
            RejectReason full = branches >= d.MaxBranches ? RejectReason.TooManyBranches : RejectReason.None;
            string cost = ctx.Fmt.Coins(BusinessRules.Cost(sim, t, t.IsShop ? 0 : -1));
            var branch = new LineVm(s.Get("exit.branchRow", "name", BusinessWords.InSentence(ctx, t)), s.Get("exit.branchWhy", "cost", cost, "n", ctx.Fmt.Integer(branches), "max", ctx.Fmt.Integer(d.MaxBranches)), "businessBranch", b.Type) { Icon = t.Id };
            string waits = SoldOne(ctx, t);
            branch.Action = waits != null ? new ActionVm("branch", s.Get("exit.branchButton"), null, ActionKind.Secondary, false, waits, null)
                : full == RejectReason.None
                ? ActionVm.Open("branch", s.Get("exit.branchButton"), new SheetRequest("BusinessResearch", b.Type))
                : new ActionVm("branch", s.Get("exit.branchButton"), null, ActionKind.Secondary, false, ctx.Reject(full), null);
            vm.Lines.Add(branch);
            return vm;
        }

        // ---- the year after a sale (ADR 0373, Preview 93) ----

        public const string WaitWhyKey = "businessWait";

        private static string Days(ViewContext ctx) { return ctx.Fmt.Integer(ExitRules.Wait(ctx.Sim) / ClockDef.SecondsPerDay); }

        /// <summary>"After the sale: you can't open another bakery for a year (16 days)": on the page and on a buyer's offer.</summary>
        internal static LineVm AfterSale(ViewContext ctx, int type)
        {
            BusinessTypeDef t = BusinessRules.Defs(ctx.Sim).Types[type];
            return new LineVm(ctx.Strings.Get("exit.after"), ctx.Strings.Get("exit.afterValue", "name", BusinessWords.InSentence(ctx, t), "days", Days(ctx)), WaitWhyKey, type) { Icon = "deed", Note = ctx.Strings.Get("exit.afterNote") };
        }

        /// <summary>The same on the card you hold, where it is always in view.</summary>
        internal static string AfterSaleNote(ViewContext ctx, long businessId, bool listing)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, ctx.Sim.State.Businesses.Find(businessId));
            return ctx.Strings.Get(listing ? "exit.afterCard" : "exit.afterCardNow", "name", BusinessWords.InSentence(ctx, t), "days", Days(ctx));
        }

        /// <summary>"You sold a bakery 3 d ago. You can open another in 13 d.", or null when you may open one.</summary>
        internal static string SoldOne(ViewContext ctx, BusinessTypeDef t)
        {
            long left = ExitRules.WaitLeft(ctx.Sim, t.Id);
            return left <= 0 ? null : ctx.Strings.Get(t.OneOnly ? "exit.soldOne" : "exit.soldOneOf", "name", BusinessWords.InSentence(ctx, t), "ago", ctx.Fmt.Duration(ctx.Now - ExitRules.State(ctx.Sim).SoldAt(t.Id)), "time", ctx.Fmt.Duration(left));
        }

        /// <summary>The short form for a small button: "You sold one. Again in 12 d 4 h", or null.</summary>
        internal static string Again(ViewContext ctx, BusinessTypeDef t)
        {
            long left = ExitRules.WaitLeft(ctx.Sim, t.Id);
            return left <= 0 ? null : ctx.Strings.Get("exit.again", "time", ctx.Fmt.Duration(left));
        }

        /// <summary>A kind's market page while you wait: what it is stands, a line says since when and until when, and its plans are not to be had yet.</summary>
        internal static SheetVm Waiting(ViewContext ctx, SheetVm vm, BusinessTypeDef t)
        {
            string sold = SoldOne(ctx, t);
            if (sold == null) return vm;
            vm.Lines.Insert(0, new LineVm(sold, null) { Banner = true, NoteTone = Tone.Warn });
            string when = ctx.Strings.Get("exit.anotherInCapital", "time", ctx.Fmt.Duration(ExitRules.WaitLeft(ctx.Sim, t.Id)));
            foreach (LineVm l in vm.Lines) if (Plans(l.Action)) l.Action = l.Action.As(l.Action.Label, when);
            for (int i = 0; i < vm.Actions.Count; i++) if (Plans(vm.Actions[i])) vm.Actions[i] = vm.Actions[i].As(vm.Actions[i].Label, when);
            return vm;
        }

        private static bool Plans(ActionVm a) { return a != null && a.Opens?.Kind == "BusinessPlan" && a.Id.StartsWith("plan", System.StringComparison.Ordinal); }

        internal static WhyVm WaitWhy(ViewContext ctx, long type)
        {
            var s = ctx.Strings;
            ExitDef d = ExitRules.Defs(ctx.Sim);
            var vm = new WhyVm { Title = s.Get("why.businessWait.title"), Value = s.Get("why.businessWait.value", "days", Days(ctx)), Footnote = s.Get("why.businessWait.foot") };
            vm.Rows.Add(new WhyRowVm(s.Get("why.businessWait.pays"), s.Get("why.businessWait.paysValue", "min", ctx.Fmt.Integer(d.MinMultiple.RoundToLong()), "max", ctx.Fmt.Integer(d.MaxMultiple.RoundToLong()))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.businessWait.same"), s.Get("why.businessWait.sameValue")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.businessWait.asks"), s.Get("why.businessWait.asksValue")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.businessWait.others"), s.Get("why.businessWait.othersValue")));
            return vm;
        }

        /// <summary>The card of a sale: the price as a share of the worth, then where every coin went.</summary>
        public static SheetVm Receipt(ViewContext ctx, long saleId)
        {
            var s = ctx.Strings;
            SaleRecord r = ExitRules.State(ctx.Sim)?.Sales.Find(x => x.Id == saleId);
            if (r == null) return new SheetVm { Icon = "coin", Title = s.Get("exit.receiptNone") };
            ExitDef d = ExitRules.Defs(ctx.Sim);
            string type = ctx.Sim.Config.Game.Businesses.Types[ctx.Sim.Config.Game.Businesses.IndexOfType(r.TypeId)].NameKey;
            string name = s.Get(type).ToLowerInvariant();
            var vm = new SheetVm
            {
                Icon = r.TypeId, Title = s.Get("exit.soldTitle", "name", name),
                Subtitle = s.Get("exit.soldSubtitle", "buyer", s.Get("exit.buyer." + d.Buyers[r.Buyer]), "price", ctx.Fmt.Coins(r.Price), "pct", ctx.Fmt.Percent(r.Worth <= 0 ? r.Share : Fixed.FromRatio(r.Price, r.Worth))), // the share it came to, which the floor at what it held can raise
            };
            vm.Lines.Add(new LineVm(s.Get("exit.receiptPrice"), ctx.Fmt.Coins(r.Price), "businessSale", 0) { Note = s.Get("exit.receiptPriceNote", "worth", ctx.Fmt.Coins(r.Worth)) });
            if (r.Outside > 0) vm.Lines.Add(new LineVm(s.Get("exit.receiptOutside"), ctx.Fmt.Coins(-r.Outside), "ownerPaid", 0)); // first, as the card said
            vm.Lines.Add(new LineVm(s.Get("exit.receiptTax", "gain", ctx.Fmt.Coins(r.Gain)), ctx.Fmt.Coins(-r.Tax), "businessSale", 0));
            vm.Lines.Add(new LineVm(s.Get("exit.receiptToYou"), ctx.Fmt.Coins(r.ToYou), "businessSale", 0) { Note = s.Get("exit.receiptNote") });
            if (r.Severance > 0) vm.Lines.Add(new LineVm(s.Get("exit.receiptSeverance"), ctx.Fmt.Coins(r.Severance), "businessSale", 0)); // paid from its own cash before the price: not taken off yours
            int kind = ctx.Sim.Config.Game.Businesses.IndexOfType(r.TypeId);
            long wait = ExitRules.WaitLeft(ctx.Sim, r.TypeId);
            if (wait > 0) vm.Lines.Add(new LineVm(s.Get("exit.another", "name", name), s.Get("exit.anotherIn", "time", ctx.Fmt.Duration(wait)), WaitWhyKey, kind) { Icon = r.TypeId, Note = s.Get("exit.anotherNote") });
            return vm;
        }
    }
}
