using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>
    /// What a manager sets each morning, on the business's pages (ADR 0378, Preview 95): the day's rows lose their buttons and say who sets them and why, one section
    /// for every kind of business, and the season's report says what changed.
    /// </summary>
    public static class ManagerDaySheet
    {
        /// <summary>The ids of the buttons that make a daily choice. Anything else on the page stays the player's: money, your own harvest's share, size, contracts, people.</summary>
        private static readonly HashSet<string> Choices = new HashSet<string> { "hours", "fee", "milkADay", "market", "split", "buyIf", "switch" };
        private static readonly string[] ChoiceSets = { "hours:", "mix:", "kg:", "price", "quality:", "fee:", "dish:", "desks:" };

        /// <summary>How much of your own grain the business may use: yours to decide, manager or not.</summary>
        private static readonly HashSet<string> Yours = new HashSet<string> { "own", "ownPaddy", "ownMustard" };

        /// <summary>Rows that are plain already on a managed shop's page, by their *Why?*.</summary>
        private static readonly HashSet<string> Rows = new HashSet<string> { "shopPrice", "shopQuality", "shopPutOut" };

        private static bool IsChoice(ActionVm a)
        {
            if (a == null) return false;
            if (Choices.Contains(a.Id)) return true;
            foreach (string set in ChoiceSets) if (a.Id.StartsWith(set, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Who sets this business's day: its manager, or your general manager over its group; null when you do.</summary>
        internal static string Setter(ViewContext ctx, Business b)
        {
            Worker m = ManagerRules.Of(ctx.Sim, b.Id);
            if (m != null) return ManagerWords.Name(ctx, m);
            Holding group = HoldingRules.Share(ctx.Sim, b) > Fixed.Zero ? HoldingRules.Of(ctx.Sim) : null;
            return group == null ? null : PeopleWords.Name(ctx, group.Name);
        }

        internal static ManagerTarget Goal(ViewContext ctx, Business b)
        {
            Worker m = ManagerRules.Of(ctx.Sim, b.Id);
            return m != null ? m.Mgr.Target : HoldingRules.Of(ctx.Sim)?.Target ?? ManagerTarget.Profit;
        }

        /// <summary>Whether this kind has a choice to make each day; a firm's, a dairy farm's and an export house's work comes by itself.</summary>
        internal static bool HasChoices(BusinessTypeDef t) { return !t.IsFirm && !t.IsDairyFarm && !t.IsExport; }

        /// <summary>"Simon picks what leaves the most money."</summary>
        internal static string GoalLine(ViewContext ctx, string first, ManagerTarget goal) { return ctx.Strings.Get(goal == ManagerTarget.Growth ? "manager.goalPicks.growth" : "manager.goalPicks.profit", "name", first); }

        /// <summary>Takes the buttons off what is set each morning and says by whom and why. Returns those rows. <paramref name="settings"/>: the Settings page, where a shop's rows are plain already.</summary>
        internal static List<LineVm> Mark(ViewContext ctx, SheetVm vm, Business b, bool settings = false)
        {
            var marked = new List<LineVm>();
            string who = Setter(ctx, b);
            if (who == null) return marked;
            var s = ctx.Strings;
            foreach (LineVm l in vm.Lines)
            {
                if (l.Action != null && l.Note == null && Yours.Contains(l.Action.Id)) l.Note = s.Get("manager.yours"); // your own harvest's share: the button stays
                bool tabs = l.Tabs != null && l.Tabs.Count > 0 && IsChoice(l.Tabs[0]);
                if (!tabs && !IsChoice(l.Action) && !(settings && l.WhyKey != null && Rows.Contains(l.WhyKey))) continue;
                bool other = l.Action != null && l.Action.Id.StartsWith("fee:", System.StringComparison.Ordinal); // a hotel's rates: the one in use says who chose it
                l.Action = null;
                l.Tabs = null;
                l.TabOn = null;
                if (other) continue;
                string light = l.WhyKey == "businessHours" ? l.Note : null, why = Reason(ctx, b, l);
                l.Note = s.Get("manager.setBy", "name", who) + (why == null ? "" : s.Get("manager.setByWhy", "why", why)) + (light == null ? "" : ". " + light);
                l.NoteTone = Tone.Plain;
                marked.Add(l);
            }
            string chosen = s.Get("hotel.chosen");
            if (BusinessRules.TypeOf(ctx.Sim, b).IsHotel)
                foreach (LineVm l in vm.Lines) if (l.Note == chosen) l.Note = chosen + " · " + s.Get("manager.setBy", "name", who);
            return marked;
        }

        /// <summary>The few words after the name: what decided this row, when it isn't plain from the row itself.</summary>
        private static string Reason(ViewContext ctx, Business b, LineVm l)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            int good = (int)(l.WhyId % 1000);
            switch (l.WhyKey)
            {
                case "shopPutOut": return b.PutOut[good] <= 0 ? s.Get("manager.why.loss") : t.Kind == ShopKind.Chai ? null : ManagerChoices.Keeps(sim, b, good) ? s.Plural("manager.why.keeps", ManagerWords.Defs(ctx).KeepDays) : s.Get("manager.why.fresh");
                case "dairyMilkADay": return s.Get("manager.why.milk");
                case "businessMarket": return t.IsShop || t.ByRecipe ? null : s.Get(b.BuyFromMarket ? "manager.why.pays" : "manager.why.paysNot");
                case MillSheets.Why: return l.WhyId % 100 == MillSheets.Split && b.Crewed.Share > 0 && b.Crewed.Share < 100 ? s.Get("manager.why.kept") : null;
                case "recipeMix":
                    if (t.IsShop) return null;
                    if (!BusinessRules.Pays(sim, t, good)) return s.Get("manager.why.loss");
                    int first = First(sim, t, Goal(ctx, b));
                    return Short(sim, b, t, good) && good != first ? s.Get("manager.why.timeLeft", "good", s.Get(sim.Config.Game.Market.Goods[first].NameKey).ToLowerInvariant()) : null;
                default: return null;
            }
        }

        /// <summary>The product made first for the goal.</summary>
        internal static int First(Simulation sim, BusinessTypeDef t, ManagerTarget goal)
        {
            int best = -1;
            foreach (int p in t.Products)
                if (BusinessRules.Pays(sim, t, p) && (best < 0 || ManagerChoices.Worth(sim, t, p, goal) > ManagerChoices.Worth(sim, t, best, goal))) best = p;
            return best;
        }

        /// <summary>The day has time for less of it than the town buys.</summary>
        private static bool Short(Simulation sim, Business b, BusinessTypeDef t, int good) { return b.Mix[good] < BusinessRules.DefaultMix(sim, t)[good] * 99 / 100; }

        // ---- the *Why?* behind such a row ----

        private static Business Subject(ViewContext ctx, string key, long id)
        {
            List<Business> all = ctx.Sim.State.Businesses?.Businesses;
            if (all == null) return null;
            Business Find(long n) { return all.Find(b => b.Id == n); }
            switch (key)
            {
                case "businessHours": case "shopPrice": case "shopQuality": case "dairyMilkADay": case "shopMilk": case "businessMarket": return Find(id);
                case "recipeMix": case "shopPutOut": return Find(id / 1000);
                case "businessFee": return id >= 1000 ? Find(id - 1000) : null;
                case MillSheets.Why: return id % 100 == MillSheets.Split || id % 100 == MillSheets.BuyIf || id % 100 == MillSheets.Fee ? Mill(Find(id / 100)) : null;
                case TuitionSheet.Why: return id % 100 == TuitionSheet.FeeNow ? Find(id / 100) : null;
                case HotelSheets.Why: return id % 100 == HotelSheets.Rate ? Find(id / 100) : null;
                default: return null;
            }

            Business Mill(Business b) { return b != null && BusinessRules.TypeOf(ctx.Sim, b).IsMillTrade ? b : null; }
        }

        /// <summary>Adds to a daily choice's *Why?* who chose it, for which goal, and what a maker's order of work rests on.</summary>
        internal static void Explain(ViewContext ctx, string key, long id, WhyVm vm)
        {
            Business b = Subject(ctx, key, id);
            string who = b == null || b.Status == BusinessStatus.Closed ? null : Setter(ctx, b);
            if (who == null) return;
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            ManagerTarget goal = Goal(ctx, b);
            if (key == "recipeMix" && !t.IsShop)
                foreach (int p in t.Products)
                    if (BusinessRules.Pays(sim, t, p))
                        vm.Rows.Add(new WhyRowVm(s.Get(t.TakesMilk ? "why.managed.litre" : "why.managed.kilo", "good", s.Get(sim.Config.Game.Market.Goods[p].NameKey).ToLowerInvariant()),
                            goal == ManagerTarget.Growth ? s.Get("why.managed.sells", "sells", ctx.Fmt.Decimal1(ManagerChoices.Sells(sim, t, p)), "leaves", ctx.Fmt.Decimal1(ManagerChoices.Leaves(sim, t, p)))
                                : s.Get("why.managed.leaves", "leaves", ctx.Fmt.Decimal1(ManagerChoices.Leaves(sim, t, p)))));
            vm.Rows.Add(new WhyRowVm(s.Get(goal == ManagerTarget.Growth ? "why.managed.growth" : "why.managed.profit", "name", who), null));
            if (key == "shopPrice" || key == "businessFee" || key == TuitionSheet.Why || key == HotelSheets.Why || key == MillSheets.Why && id % 100 == MillSheets.Fee)
            {
                Worker m = ManagerRules.Of(sim, b.Id);
                vm.Rows.Add(new WhyRowVm(ManagerWords.StyleLine(ctx, m != null ? m.Mgr.Style : HoldingRules.Of(sim).Style), null));
            }
        }

        // ---- the report ----

        /// <summary>What was changed over the season, and why (ADR 0378): the season's end against its start, a row for each thing this kind sets.</summary>
        internal static void AddChanges(ViewContext ctx, SheetVm vm, Business b, ManagerRecord r)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            ManagerDay now = r.ReportDay, was = r.ReportWas;
            if (now == null || !HasChoices(t)) return;
            vm.Lines.Add(LineVm.Header(s.Get("manager.changed")));
            string goal = s.Get(r.ReportTarget == ManagerTarget.Growth ? "manager.why.mostSold" : "manager.why.mostLeft");
            void Row(string text, string value, string before, string why) // "Paneer 360 kg a day, was 150 kg"
            {
                string said = before == null || before == value ? text : s.Get("manager.was", "now", text, "was", before);
                vm.Lines.Add(new LineVm(said, null, "managerStyle", b.Id) { Note = char.ToUpperInvariant(why[0]) + why.Substring(1) });
            }

            if (!t.IsMeals && !t.IsTuition && !t.IsHotel && !t.IsIt && t.Crew == null && !t.IsHardware)
                Row(s.Get("manager.did.open", "hours", BusinessWords.Hours(ctx, now.Open, now.Close)), BusinessWords.Hours(ctx, now.Open, now.Close), was == null ? null : BusinessWords.Hours(ctx, was.Open, was.Close),
                    s.Get(t.IsShop ? "manager.why.customers" : now.Close > t.CloseHour ? "manager.why.evening" : "manager.why.dayEnough"));
            if (PriceText(ctx, t, now.Price) is string price) Row(s.Get(t.IsHotel ? "manager.did.rate" : t.IsShop || t.IsHardware ? "manager.didPrice" : "manager.didFee", "price", price), price, was == null ? null : PriceText(ctx, t, was.Price), t.IsMillTrade ? s.Get("manager.why.villagers") : goal);
            if (t.IsShop && t.Kind != ShopKind.Grocery && !BazaarRules.Is(t.Kind))
                Row(s.Get(now.Quality == 2 ? "manager.didGood" : "manager.didStandard"), null, null, s.Get("manager.why." + ManagerWords.Defs(ctx).Styles[r.Style].Id));
            if (t.ByRecipe)
            {
                int first = t.IsShop ? -1 : First(sim, t, r.ReportTarget);
                foreach (int p in t.Products)
                {
                    if (now.Goods[p] == 0 && (was == null || was.Goods[p] == 0)) continue;
                    string name = s.Get(sim.Config.Game.Market.Goods[p].NameKey);
                    string kg = ctx.Fmt.Kg(now.Goods[p]);
                    Row(s.Get("manager.did.make", "good", name, "kg", kg), kg, was == null ? null : ctx.Fmt.Kg(was.Goods[p]), now.Goods[p] == 0 ? s.Get("manager.why.loss") : t.IsShop ? s.Get("manager.why.wouldSell") : now.Goods[p] >= BusinessRules.DefaultMix(sim, t)[p] * 9 / 10 ? s.Get("manager.why.townBuys")
                        : p == first ? s.Get("manager.why.first") : s.Get("manager.why.rest"));
                }
            }
            if (t.TakesMilk) Row(s.Get("manager.did.milk", "milk", ctx.Fmt.Litres(now.Own)), ctx.Fmt.Litres(now.Own), was == null ? null : ctx.Fmt.Litres(was.Own), s.Get("manager.why.milk"));
            if (ShopRules.Stocked(t) && t.Kind != ShopKind.Chai) Row(s.Plural("manager.did.stock", ManagerWords.Defs(ctx).KeepDays), null, null, s.Get("manager.why.stock"));
            if (!t.IsShop && !t.ByRecipe && t.Input >= 0 && t.Crew == null) Row(s.Get(now.Buys ? "manager.did.buys" : "manager.did.buysNot"), null, null, s.Get(now.Buys ? "manager.why.pays" : "manager.why.paysNot"));
            if (t.IsMillTrade) Row(Split(now), Split(now), was == null ? null : Split(was), now.Split > 0 && now.Split < 100 ? s.Get("manager.why.kept") : goal);
            if (t.IsPlant)
                for (int i = 0; i < t.Plant.Lines.Count; i++)
                {
                    int bit = 1 << i;
                    Row(s.Get((now.Lines & bit) != 0 ? "manager.did.lineOn" : "manager.did.lineOff", "line", PlantSheets.LineName(ctx, t.Plant.Lines[i])), null, null, s.Get((now.Lines & bit) != 0 ? "manager.why.pays" : "manager.why.paysNot"));
                }
            if (t.IsMeals)
                for (int i = 0; i < t.Meals.Dishes.Count; i++)
                    if ((now.Lines & (1 << i)) != 0) Row(s.Get("manager.did.dishOff", "dish", s.Get(t.Meals.Dishes[i].NameKey)), null, null, s.Get("manager.why.loss"));
            if (t.IsIt) Row(s.Get("manager.did.desks", "n", ctx.Fmt.Integer(now.Split)), ctx.Fmt.Integer(now.Split), was == null ? null : ctx.Fmt.Integer(was.Split), s.Get(now.Split > 0 ? "manager.why.projects" : "manager.why.steady"));

            string Split(ManagerDay d) { return s.Get("mill.splitValue", "paddy", ctx.Fmt.Integer(d.Split), "mustard", ctx.Fmt.Integer(100 - d.Split)); }
        }

        /// <summary>A price in the kind's own words, as its page has it, or null for a kind without one.</summary>
        private static string PriceText(ViewContext ctx, BusinessTypeDef t, Fixed price)
        {
            var s = ctx.Strings;
            if (t.IsShop || t.IsHardware) return ShopWords.PriceSetting(ctx, price);
            if (t.IsTuition) return price == Fixed.One ? s.Get("shop.priceReference") : TuitionSheet.Preset(ctx, t.Tuition, ctx.Sim, price);
            if (t.IsHotel) return ctx.Fmt.Coins(HotelRules.Rate(ctx.Sim, t.Hotel, (int)price.RoundToLong()));
            if (t.IsMillTrade || t.Input >= 0 && !t.ByRecipe && t.Crew == null && !t.IsKiln) return ShopWords.PriceSetting(ctx, Fixed.FromRatio((price / t.Fee).MulRatio(100, 1).RoundToLong(), 100));
            return null;
        }
    }
}
