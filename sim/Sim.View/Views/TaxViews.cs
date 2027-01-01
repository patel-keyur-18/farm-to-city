using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// <em>Taxes and policies</em> (spec 022 §7, US-140): a slider for each tax with its preview, who pays and whether the close is covered;
    /// the policies are the next tab (<see cref="PolicySheet"/>). The rates apply from the next season, so a change shows as pending, with <em>Undo</em>.
    /// </summary>
    public static class TaxSheet
    {
        public const string Kind = "Taxes";

        /// <summary>A house rate is set in tenths of a percent a year (16 = 1.6%), a business rate in whole percents (10 = 10%).</summary>
        public static Fixed HouseRate(long tenths) { return Fixed.FromRatio(tenths, 1000); }
        public static Fixed BusinessRate(long percent) { return Fixed.FromRatio(percent, 100); }
        public static long Units(TaxKind kind, Fixed rate) { return kind == TaxKind.Business ? (rate * Fixed.FromInt(100)).RoundToLong() : (rate * Fixed.FromInt(1000)).RoundToLong(); } // the market fee in tenths, as the house tax
        public static Fixed RateOf(TaxKind kind, long units) { return kind == TaxKind.Business ? BusinessRate(units) : HouseRate(units); }

        public static string Percent(ViewContext ctx, TaxKind kind, long units)
        {
            if (kind == TaxKind.Business) return ctx.Strings.Get("tax.businessRate", "rate", ctx.Fmt.Integer(units));
            return ctx.Strings.Get(kind == TaxKind.House ? "tax.houseRate" : "tax.marketRate", "rate", ctx.Fmt.Decimal1(Fixed.FromRatio(units, 10)));
        }

        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("tax.title"), Subtitle = ReportSheet.PeriodName(ctx, sim.Period) };
            if (!TreasuryRules.IsOpen(sim)) return vm;
            TreasuryState st = TreasuryRules.State(sim);
            PolicySheet.Tabs(ctx, vm, "tab:taxes");
            vm.Lines.Add(new LineVm(s.Get("tax.notYours"), null) { Banner = true });
            ElectionSheet.Conduct(ctx, vm);
            if (!st.TaxTourSeen) // the first-visit note (spec 022 §3.7): once
                vm.Lines.Add(new LineVm(s.Get("tax.tourTitle"), null) { Banner = true, Note = s.Get("tax.tour"), Action = ActionVm.Checked(ctx, "tour", s.Get("tax.tourGotIt"), null, ActionKind.Primary, at => new SeeTaxTour(at)) });

            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            long income = TreasurySheet.Comes(TreasuryRules.Income(sim)); // the next close bills at the rate in force; a rate set now applies the season after
            vm.Lines.Add(new LineVm(s.Get("tax.cash"), ctx.Fmt.Coins(st.Cash), "treasuryBalance", 0));
            vm.Lines.Add(new LineVm(s.Get("treasury.atClose"), TreasurySheet.CloseStatus(ctx, income, f.Due, st.Cash, out Tone tone), "treasuryDue", 0) { NoteTone = tone });

            Row(ctx, vm, TaxKind.House, f);
            Row(ctx, vm, TaxKind.Business, f);
            if (TaxRules.Bound(sim, TaxKind.Market) > Fixed.Zero) Row(ctx, vm, TaxKind.Market, f); // from the Town (spec 040 §3.6, Preview 29)

            TreasuryReport last = st.Reports.Count == 0 ? null : st.Reports[st.Reports.Count - 1];
            if (last != null)
            {
                long billedHouse = -last.Balance(Sim.Core.Finance.Account.HouseTaxIncome), billedBiz = -last.Balance(Sim.Core.Finance.Account.BusinessTaxIncome);
                long fees = -last.Balance(Sim.Core.Finance.Account.MarketFeeIncome);
                vm.Lines.Add(new LineVm(s.Get("tax.collectedLast", "amount", ctx.Fmt.Coins(billedHouse + billedBiz + fees)), null, "taxCollected", 0));
            }
            return vm;
        }

        /// <summary>One tax: its slider (set when let go, from the next season), the pending line with <em>Undo</em>, and what a rate would do.</summary>
        private static void Row(ViewContext ctx, SheetVm vm, TaxKind kind, TreasuryRules.CloseForecast f)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            bool house = kind == TaxKind.House;
            Fixed now = TaxRules.Rate(sim, kind), next = TaxRules.Next(sim, kind), bound = TaxRules.Bound(sim, kind);
            long max = Units(kind, bound), start = Units(kind, next);
            string name = kind == TaxKind.House ? "house" : kind == TaxKind.Business ? "business" : "market";
            var amount = new AmountVm("tax:" + name, 0, max, 1, start, units => Pick(ctx, kind, units, f), units => Percent(ctx, kind, units))
            {
                Scale = 1, // typed in tenths of a percent (house, market fee) or whole percents (business), not coins
                MinCaption = ctx.Fmt.Percent(Fixed.Zero),
                MaxCaption = s.Get("tax." + name + "Max", "max", Percent(ctx, kind, max)),
                Set = units => ActionVm.Checked(ctx, "tax:" + kind, s.Get("tax.set"), null, ActionKind.Primary, at => new SetTaxRate(at, kind, RateOf(kind, units))),
            };
            // Refused now (a rival's chair, the code of conduct): the rate, what it raises and a greyed button with the reason, as a policy shows it, never a slider that moves and sets nothing.
            ActionVm probe = amount.Set(start < max ? start + 1 : start - 1);
            TaxRules.BuildersBill(sim, now, out int builders);
            string caption = house ? s.Get(builders > 0 ? "tax.houseCaptionBoth" : "tax.houseCaption", "n", s.Plural("tax.homes", HousesYou(sim)), "builders", ctx.Fmt.Integer(builders), "each", ctx.Fmt.Coins(TaxRules.StandardHouseTax(sim, now)))
                : s.Get("tax." + name + "Caption");
            if (max > 0 && !probe.Enabled)
            {
                vm.Lines.Add(new LineVm(s.Get("tax." + name), Percent(ctx, kind, start), kind == TaxKind.House ? "taxHouse" : kind == TaxKind.Business ? "taxBusiness" : "taxMarket", 0)
                    { Action = probe, Icon = kind == TaxKind.House ? "place_house_1" : kind == TaxKind.Business ? "place_grocery" : "veg_stall", Note = Pick(ctx, kind, start, f).Note });
                return;
            }
            vm.Lines.Add(new LineVm(s.Get("tax." + name), null, kind == TaxKind.House ? "taxHouse" : kind == TaxKind.Business ? "taxBusiness" : "taxMarket", 0)
                { Amount = amount, Icon = kind == TaxKind.House ? "place_house_1" : kind == TaxKind.Business ? "place_grocery" : "veg_stall", Note = caption });
            if (TaxRules.Pending(sim, kind) >= Fixed.Zero)
                vm.Lines.Add(new LineVm(s.Get("tax.pending", "from", NextSeason(ctx), "to", Percent(ctx, kind, Units(kind, TaxRules.Pending(sim, kind))), "now", Percent(ctx, kind, Units(kind, now))), null)
                {
                    NoteTone = Tone.Warn,
                    Action = ActionVm.Checked(ctx, "undo:" + kind, s.Get("tax.undo"), null, ActionKind.Secondary, at => new UndoTaxRate(at, kind)),
                });
        }

        /// <summary>"2,01,052 a season · you 8,250 · builders 1,79,422 · old village 13,380": whoever pays nothing is left out (ADR 0388, Preview 102).</summary>
        private static string HouseSplit(ViewContext ctx, string key, string all, long you, long builders, long village)
        {
            var s = ctx.Strings;
            return s.Get(key, "all", all, "you", ctx.Fmt.Coins(you)) + (builders > 0 ? " · " + s.Get("tax.builders", "amount", ctx.Fmt.Coins(builders)) : "") + (village > 0 ? " · " + s.Get("tax.oldVillage", "amount", ctx.Fmt.Coins(village)) : "");
        }

        private static string NextSeason(ViewContext ctx) { return FieldSheets.SeasonName(ctx, ctx.Sim.Period + 1); }

        private static int HousesYou(Simulation sim) { TaxRules.YourHouseBill(sim, TaxRules.Rate(sim, TaxKind.House), out int n); return n; }

        /// <summary>What a rate would do (spec 022 §7): the change in a season's revenue, who pays it, and whether the close is covered; each from the sim's own sums.</summary>
        private static AmountPick Pick(ViewContext ctx, TaxKind kind, long units, TreasuryRules.CloseForecast f)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TreasuryState st = TreasuryRules.State(sim);
            if (kind == TaxKind.Market) return PickFee(ctx, units, f);
            bool house = kind == TaxKind.House;
            Fixed rate = RateOf(kind, units);
            Fixed hr = house ? rate : TaxRules.Next(sim, TaxKind.House), br = house ? TaxRules.Next(sim, TaxKind.Business) : rate;
            Fixed hrNow = TaxRules.Rate(sim, TaxKind.House), brNow = TaxRules.Rate(sim, TaxKind.Business);
            // Each tax says its own change: the other at the rate in force, not at its own pending one.
            long total = TaxRules.Expected(sim, house ? hr : hrNow, house ? brNow : br, out _, out long shops, out long houseYou, out long bizYou);
            long totalNow = TaxRules.Expected(sim, hrNow, brNow, out _, out long shopsNow, out long houseNow, out long bizNow);
            long delta = total - totalNow, you = house ? houseYou - houseNow : bizYou - bizNow, other = house ? 0 : shops - shopsNow;
            string line1, line2;
            if (units == Units(kind, TaxRules.Rate(sim, kind)))
            {
                line1 = house ? HouseSplit(ctx, "tax.nowHouse", ctx.Fmt.Coins(TaxRules.Expected(sim, hrNow, Fixed.Zero, out _, out _, out _, out _)), houseNow, TaxRules.BuildersPay(sim, hrNow), CohortRules.TaxCollected(sim, hrNow))
                    : s.Get("tax.nowBusiness", "all", ctx.Fmt.Coins(bizNow + shopsNow), "you", ctx.Fmt.Coins(bizNow), "shops", ctx.Fmt.Coins(shopsNow));
            }
            else
            {
                string sign = delta >= 0 ? "+" : "−";
                line1 = house ? HouseSplit(ctx, "tax.changeHouse", sign + ctx.Fmt.Coins(System.Math.Abs(delta)), System.Math.Abs(you), System.Math.Abs(TaxRules.BuildersPay(sim, hr) - TaxRules.BuildersPay(sim, hrNow)), System.Math.Abs(CohortRules.TaxCollected(sim, hr) - CohortRules.TaxCollected(sim, hrNow)))
                    : s.Get("tax.changeBusiness", "amount", sign + ctx.Fmt.Coins(System.Math.Abs(delta)), "you", ctx.Fmt.Coins(System.Math.Abs(you)), "shops", ctx.Fmt.Coins(System.Math.Abs(other)));
            }
            if (house) line2 = s.Get("tax.leftHouse", "amount", ctx.Fmt.Coins(LeftAtCap(sim)));
            else
            {
                long profit = 0;
                if (sim.State.Businesses != null)
                    foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                        if (b.Status != Sim.Core.Business.BusinessStatus.Closed && b.Reports.Count > 0)
                        {
                            Sim.Core.Business.BusinessReport last = b.Reports[b.Reports.Count - 1];
                            profit += System.Math.Max(0, Sim.Core.Business.BusinessBooks.NetProfit(last) + last.Balance(Sim.Core.Finance.Account.BusinessTax));
                        }
                line2 = profit > 0 ? s.Get("tax.keepBusiness", "kept", ctx.Fmt.Coins(profit - Sim.Core.Finance.Money.MulRate(profit, rate)), "profit", ctx.Fmt.Coins(profit)) : null;
            }
            long income = TreasurySheet.Comes(TreasuryRules.Income(sim, hr, br));
            string status = TreasurySheet.CloseStatus(ctx, income, f.Due, st.Cash, out Tone tone);
            bool shortOfCash = income + st.Cash < f.Due;
            return new AmountPick { Note = line1 + "\n" + (line2 == null ? "" : line2 + "\n") + s.Get("tax.atClose", "in", ctx.Fmt.Coins(income), "out", ctx.Fmt.Coins(TreasurySheet.Goes(ctx.Sim, f)), "status", status), Tone = shortOfCash ? Tone.Warn : Tone.Plain };
        }

        /// <summary>What a market fee would do (Preview 29): the season's money and whose customers pay it, a cup of chai, how much less sells, and the close.</summary>
        private static AmountPick PickFee(ViewContext ctx, long units, TreasuryRules.CloseForecast f)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TreasuryState st = TreasuryRules.State(sim);
            Fixed rate = RateOf(TaxKind.Market, units), now = TaxRules.Rate(sim, TaxKind.Market);
            TaxRules.ExpectedFees(sim, rate, out long yours, out long shops);
            string note = rate == Fixed.Zero ? s.Get("tax.noMarket")
                : s.Get(rate == now ? "tax.nowMarket" : "tax.changeMarket", "amount", ctx.Fmt.Coins(yours + shops), "you", ctx.Fmt.Coins(yours), "shops", ctx.Fmt.Coins(shops));
            if (rate > Fixed.Zero)
                note += "\n" + s.Get("tax.cup", "price", ctx.Fmt.Paise(CupPrice(sim, Fixed.Zero)), "with", ctx.Fmt.Paise(CupPrice(sim, rate)))
                    + " " + s.Get("tax.fewer", "veg", Fewer(ctx, ShopKind.Veg, rate), "chai", Fewer(ctx, ShopKind.Chai, rate), "sweets", Fewer(ctx, ShopKind.Sweets, rate));
            long income = TreasurySheet.Comes(TreasuryRules.Income(sim, null, null, rate));
            string status = TreasurySheet.CloseStatus(ctx, income, f.Due, st.Cash, out Tone tone);
            note += "\n" + s.Get("tax.atClose", "in", ctx.Fmt.Coins(income), "out", ctx.Fmt.Coins(TreasurySheet.Goes(ctx.Sim, f)), "status", status);
            return new AmountPick { Note = note, Tone = income + st.Cash < f.Due ? Tone.Warn : Tone.Plain };
        }

        /// <summary>A cup of chai at the usual price with a fee on top, in 1/100 coin.</summary>
        internal static long CupPrice(Simulation sim, Fixed fee) { return Sim.Core.Finance.Money.Value(1, ShopRules.Reference(sim, ShopKind.Chai, -1) * (Fixed.One + fee), 1); }

        /// <summary>How much less a kind of shop sells with a fee on top, by its own price response (spec 017 §3.2).</summary>
        internal static string Fewer(ViewContext ctx, ShopKind kind, Fixed fee)
        {
            return ctx.Fmt.Percent(Fixed.One - Fixed.Pow(Fixed.One / (Fixed.One + fee), ShopRules.Defs(ctx.Sim).Kind(kind).Elasticity));
        }

        /// <summary>What a house leaves you at the top rate, a season: the rent less its tax and its wear (spec 022 §3.1's example: 2,500 − 360 − 500).</summary>
        private static long LeftAtCap(Simulation sim)
        {
            Sim.Core.Definitions.BuildingDef house = sim.Config.Game.Buildings[sim.Config.Game.Population.House];
            long rent = Sim.Core.Market.MarketRules.Indexed(sim, sim.Config.Game.Population.BaseRent);
            long value = Sim.Core.Market.MarketRules.Indexed(sim, house.Value);
            long tax = System.Math.Min(Sim.Core.Finance.Money.MulRate(value, sim.Config.Game.Treasury.Taxes.HouseMax) / 4, Sim.Core.Finance.Money.MulRate(rent, sim.Config.Game.Treasury.Taxes.MaxShareOfRent));
            return rent - tax - value / house.UsefulLifeSeasons;
        }
    }
}
