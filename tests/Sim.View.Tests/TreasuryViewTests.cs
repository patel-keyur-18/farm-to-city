using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-138 (spec 021 §7): the Town treasury sheet, giving, the town's books and a Why? on every number.</summary>
    public class TreasuryViewTests
    {
        private const long Coin = 100;

        // The Menu gains the treasury's row from the Township, and not before.
        [Test]
        public void MenuRow_FromTheTownship()
        {
            Simulation before = Situations.Town();
            Assert.That(MenuSheet.Build(ViewKit2.Context(before)).Lines.Any(l => l.Label == "Town treasury"), Is.False);
            Simulation sim = Situations.Township();
            LineVm row = MenuSheet.Build(ViewKit2.Context(sim)).Lines.Single(l => l.Label == "Town treasury");
            Assert.That(row.Action.Opens.Value.Kind, Is.EqualTo(TreasurySheet.Kind));
        }

        // AC-18 (the model, ADR 0320): the line under the title says whose money it is; the tabs; what a season brings, costs and leaves; one line of buttons.
        [Test]
        public void Sheet()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            ulong hash = sim.State.ComputeHash();
            SheetVm vm = TreasurySheet.Build(ctx);
            Assert.That(vm.Title, Is.EqualTo("Town treasury"));
            Assert.That(vm.Subtitle, Does.EndWith("Town money, never yours"));
            Assert.That(vm.Tab, Is.EqualTo("tab:season"));
            Assert.That(vm.Tabs.Select(b => b.Label).Take(2), Is.EqualTo(new[] { "This season", "Budget •" }).Or.EqualTo(new[] { "This season", "Budget" }));
            Assert.That(vm.Lines[0].Figures.Select(f => f.Label).Take(2), Is.EqualTo(new[] { "Comes in a season", "Goes out a season" }));
            foreach (FigureVm f in vm.Lines[0].Figures) WhyTests.AssertWords(f.Label, WhyView.Build(ctx, f.WhyKey, f.WhyId));
            Assert.That(vm.Actions.Select(b => b.Label), Is.EqualTo(new[] { "Taxes and policies", "The town's books", "Give to the town" }));
            Assert.That(vm.Lines.Any(l => l.Buttons != null || l.Tabs != null), Is.False, "nothing repeated above the rows");
            Assert.That(vm.Lines.Single(l => l.Label == "Council's office").Note, Is.EqualTo("Clerk's wage · service 100%"));
            Assert.That(vm.Lines.Single(l => l.Label == "Nothing to pay yet").Note, Does.StartWith("Health, "));
            Assert.That(vm.Lines.Single(l => l.Label == "District grant for the clinic").Note, Is.EqualTo("Paid once the clinic has a doctor"));
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash), "a view reads and never changes");
        }

        // A1: in every town, the rows of money in add up to "Comes in", the rows of money out to "Goes out", and in less out is what is left.
        [Test]
        public void FiguresAddUp()
        {
            int towns = 0;
            foreach (Simulation sim in Situations.All())
            {
                if (!TreasuryRules.IsOpen(sim)) continue;
                ViewContext ctx = ViewKit2.Context(sim);
                SheetVm vm = TreasurySheet.Build(ctx);
                Assert.That(TreasuryRules.Income(sim).Total, Is.EqualTo(TreasuryRules.ExpectedIncome(sim)));
                long[] tiles = vm.Lines.Single(l => l.Figures != null).Figures.Select(f => Coins(f.Value.Replace("+", ""))).ToArray();
                Assert.That(tiles[2], Is.EqualTo(System.Math.Abs(tiles[0] - tiles[1])));
                Assert.That(tiles[0], Is.EqualTo(Coins(ctx.Fmt.Amount(TreasuryRules.Income(sim).Total))).Within(10));
                int inAt = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "Money in, a season"), outAt = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "Money out, a season"), end = vm.Lines.FindIndex(outAt + 1, l => l.IsHeader);
                Near(vm.Lines.GetRange(inAt + 1, outAt - inAt - 1).Where(l => !l.Dim && l.WhyKey != DebtSheet.Why || l.WhyId == DebtSheet.Advance), vm.Lines[inAt].Value);
                Near(vm.Lines.GetRange(outAt + 1, (end < 0 ? vm.Lines.Count : end) - outAt - 1), vm.Lines[outAt].Value);
                towns++;
            }
            Assert.That(towns, Is.GreaterThan(5));
        }

        private static long Coins(string v) { return long.Parse(Regex.Replace(v, @"[^\d−-]", "").Replace('−', '-'), System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>The rows' coins add up to the total, to the coin.</summary>
        private static void Near(System.Collections.Generic.IEnumerable<LineVm> rows, string total)
        {
            var list = rows.Where(l => l.Value != null && Regex.IsMatch(l.Value, @"\d")).ToList();
            Assert.That(list.Sum(l => Coins(l.Value)), Is.EqualTo(Coins(total)), string.Join(" | ", list.Select(l => l.Label + " = " + l.Value)) + " against " + total);
        }

        // A close that can't be covered says how much, when and who goes without, and the planner says what closes the gap (B2, B3, B5).
        [Test]
        public void Sheet_Short()
        {
            Simulation sim = Situations.Township();
            Assert.That(sim.Execute(new DrainTreasury()).Accepted, Is.True);
            EmptyOldVillage(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Build(ctx);
            string gap = ctx.Fmt.Coins(TreasuryRules.Forecast(sim).Short);
            LineVm say = vm.Lines.Single(l => l.Banner && l.NoteTone == Tone.Warn);
            Assert.That(say.Label, Does.StartWith("Short by " + gap + " at the "));
            Assert.That(say.Label, Does.Contain("Council's office").And.Contain("unpaid or part paid"));
            Assert.That(vm.Lines[0].Figures[2].Label, Is.EqualTo("Loses a season"));
            Assert.That(vm.Lines.Single(l => l.Advisor != null).Advisor.Text, Does.Contain("A gift of " + gap + " closes the gap this time"));
            WhyVm why = WhyView.Build(ctx, "treasuryDue", 0);
            Assert.That(why.Rows.Take(4).Select(r => r.Label), Is.EqualTo(new[] { "The town's cash now", "Grants and taxes certain by the close", "All the bills", "Short by" }), "the sum first, the bills after");
            Assert.That(why.Rows[3].Value, Is.EqualTo(gap));
        }

        // A town that spends more than it takes in says how long its savings last, and what would stop it.
        [Test]
        public void Sheet_Savings()
        {
            Simulation sim = Situations.Township();
            EmptyOldVillage(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(TreasuryRules.Forecast(sim).Short, Is.EqualTo(0));
            SheetVm vm = TreasurySheet.Build(ctx);
            Assert.That(vm.Lines.Single(l => l.Banner).Label, Does.Contain("but from savings. The " + ctx.Fmt.Coins(sim.State.Treasury.Cash) + " the town has last about "));
            Assert.That(vm.Lines.Single(l => l.Advisor != null).Advisor.Text, Does.Contain("It needs more people"), "the highest taxes would not stop it");
            WhyVm why = WhyView.Build(ctx, "treasuryDue", 0);
            Assert.That(why.Rows[3].Label, Is.EqualTo("Left in the treasury after the close"));
            Assert.That(why.Rows[3].Value, Is.Not.EqualTo("0 coins"), "A2");
            // With the old village there, taxes put back to the usual rates do stop it: that is what she says.
            sim = Situations.Township();
            ctx = ViewKit2.Context(sim);
            sim.State.Treasury.HouseRate = sim.State.Treasury.BusinessRate = Sim.Core.Maths.Fixed.Zero;
            Assert.That(TreasurySheet.Build(ctx).Lines.Single(l => l.Advisor != null).Advisor.Text, Does.Contain("Your taxes are below the usual rates. At 1.6% on houses and 10% on business"));
        }

        // A small town with big services (the owner's town, 2026-12-29): taxes can't close the gap, so she never says they do. She names what does: people, a gift, one worker fewer.
        [Test]
        public void Planner_TaxesAreNotEnough()
        {
            Simulation sim = Situations.Township();
            foreach (int civic in new[] { CivicDef.Watchman, CivicDef.Hall })
            {
                CivicPost p = CivicRules.Post(sim, civic);
                p.Built = true;
                p.Status = PostStatus.InPost;
            }
            ViewContext ctx = ViewKit2.Context(sim);
            string Says() { return TreasurySheet.Build(ctx).Lines.Single(l => l.Advisor != null).Advisor.Text; }
            long lost = Coins(TreasurySheet.Build(ctx).Lines[0].Figures[2].Value), most = TreasuryRules.ExpectedIncome(sim, TaxRules.Bound(sim, TaxKind.House), TaxRules.Bound(sim, TaxKind.Business)) - TreasuryRules.Income(sim).Total;
            Assert.That(lost * 100, Is.GreaterThan(most), "the case this is about");
            Assert.That(Says(), Does.Contain("The town loses " + ctx.Fmt.Coins(lost * 100) + " a season, and the highest taxes would bring only " + ctx.Fmt.Coins(most) + " more. It needs more people"));
            Assert.That(Says(), Does.Contain("Letting the hall's caretaker go saves ").And.Not.Contain("smaller budget"));
            sim.State.Treasury.HouseRate = TaxRules.Bound(sim, TaxKind.House);
            sim.State.Treasury.BusinessRate = TaxRules.Bound(sim, TaxKind.Business);
            Assert.That(Says(), Does.Contain("the taxes are at their highest"));
            CivicRules.Post(sim, CivicDef.Hall).Status = PostStatus.Vacant;
            Assert.That(Says(), Does.Contain("Letting the watchman go saves "));
            Assert.That(sim.Execute(new DrainTreasury()).Accepted, Is.True);
            Assert.That(Says(), Does.Contain(" closes the gap this time. Taxes alone won't stop it coming back"));
        }

        // AC-12: the works card says the town pays from its own money and shows the town's balance after; your cash isn't on it.
        [Test]
        public void WorksCard()
        {
            Simulation sim = ViewKit.NewGame(edit: (f, j) => f == "treasury.json" ? j.Replace("\"works\": [", "\"works\": [ { \"id\": \"fixture\", \"cost\": 24000, \"lifeSeasons\": 4 },") : f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j,
                options: new SimOptions { DevCommandsEnabled = true });
            var eras = sim.Config.Game.Onboarding.Eras;
            sim.State.Era.Current = eras.ToList().FindIndex(e => e.Id == "village");
            Assert.That(sim.Execute(new DebugNextEra()).Accepted, Is.True);
            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm card = ConfirmCards.For(ctx, new CommissionWorks(ctx.Now, "fixture"));
            Assert.That(card.Title, Is.EqualTo("Commission this work?"));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Cost, from the town's money", "The town's balance after" }));
            Assert.That(card.CashChange, Is.EqualTo(0), "your cash isn't touched");
            Assert.That(card.Warning, Does.Contain("Your own cash isn't touched"));
        }

        // The gift sheet: an amount from the minimum to all your cash; below it the button is greyed with a reason; a valid amount's card shows the sim's own numbers.
        [Test]
        public void Give()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Give(ctx);
            AmountVm amount = vm.Lines.First(l => l.Amount != null).Amount;
            Assert.That((amount.Min, amount.Max), Is.EqualTo((1_000 * Coin, sim.State.Ledger.Cash)));
            AmountPick low = amount.Pick(999 * Coin);
            Assert.That(low.Action.Enabled, Is.False);
            Assert.That(low.Note, Does.Contain("At least"));
            AmountPick ok = amount.Pick(5_000 * Coin);
            Assert.That(ok.Action.Enabled, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ctx, ok.Action.Create(ctx.Now));
            Assert.That(card.Title, Is.EqualTo("Give to the town?"));
            Assert.That(card.CashChange, Is.EqualTo(-5_000 * Coin));
            Assert.That(card.Warning, Does.Contain("can't take it back"));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Your gift", "The town's balance after", "Cash after" }));
        }

        // AC-13/AC-17 (the model): the books list the closed seasons; each statement's rows add up and sit beside last year's; every number has a Why?.
        [Test]
        public void Books_And_Statements()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm books = TreasurySheet.Books(ctx);
            TreasuryReport r = sim.State.Treasury.Reports.Last();
            LineVm season = books.Lines.First(l => l.Action != null);
            Assert.That(season.Action.Opens.Value.Id, Is.EqualTo(r.Period));
            foreach (string tab in new[] { TreasurySheet.InOut, TreasurySheet.CashFlow, TreasurySheet.Has })
            {
                SheetVm st = TreasurySheet.Statement(ctx, r.Period, tab);
                Assert.That(st.Lines, Is.Not.Empty, tab);
                foreach (LineVm l in st.Lines.Where(l => !l.IsHeader && l.Value != null))
                {
                    Assert.That(l.Note, Is.EqualTo("First year"), "no season a year ago yet: " + l.Label);
                    Assert.That(WhyView.Has(l.WhyKey), Is.True, tab + " / " + l.Label);
                    WhyVm why = WhyView.Build(ctx, l.WhyKey, l.WhyId);
                    Assert.That(why.Rows, Is.Not.Empty, l.Label);
                    Assert.That(why.Rows.Any(w => w.Label.ToLowerInvariant().Contains("other")), Is.False, "never an Other row: " + l.Label);
                }
            }
            SheetVm inOut = TreasurySheet.Statement(ctx, r.Period, TreasurySheet.InOut);
            long moneyIn = -r.Balances.Where(kv => Accounts.GroupOf(kv.Key) == AccountGroup.Income).Sum(kv => kv.Value);
            Assert.That(inOut.Lines.First(l => l.IsHeader).Label, Is.EqualTo("Money in · " + ctx.Fmt.Coins(moneyIn)));
            // Cash flow: the town's work holds the gifts (its own row inside it); opening + the work = closing.
            SheetVm cash = TreasurySheet.Statement(ctx, r.Period, TreasurySheet.CashFlow);
            LineVm total = cash.Lines.Single(l => l.Label == "Cash in less cash out, works aside");
            Assert.That(cash.Lines.First(l => l.IsHeader).Label, Is.EqualTo("The town's work · " + total.Value));
            Assert.That(total.Value, Is.EqualTo(ctx.Fmt.Coins(r.Closing - r.Opening)), "no works built: the work is all the cash that moved");
            Assert.That(cash.Lines.Any(l => l.Label == "Of which gifts and charges from you"), Is.True);
            // Itemised: the start-up grant's Why? lists the one movement behind it, once (the close's sweep to the fund balance isn't one).
            LineVm grant = inOut.Lines.First(l => l.Label == "District start-up grant");
            WhyVm gw = WhyView.Build(ctx, grant.WhyKey, grant.WhyId);
            Assert.That(gw.Rows.Count(x => x.Value == grant.Value), Is.EqualTo(1), "one grant, one row");
            // Each department's row is itemised: the account's movements in the Why?, adding up to its value.
            LineVm office = inOut.Lines.Single(l => l.Label == "Council's office");
            WhyVm w2 = WhyView.Build(ctx, office.WhyKey, office.WhyId);
            Assert.That(w2.Rows.Count(x => x.Value != null && Regex.IsMatch(x.Value, @"\d")), Is.GreaterThan(0));
        }

        // A land-use fee shows on a row, so the rows add up to "Money in".
        [Test]
        public void LandUseFees_HaveARow()
        {
            Simulation sim = Situations.Estate();
            Assert.That(sim.Execute(new BuyParcel(sim.State.Clock.SimTime, "e1")).Reason, Is.EqualTo(RejectReason.None), "buy");
            Assert.That(sim.Execute(new ZoneParcel(sim.State.Clock.SimTime, "e1", Zone.Commercial)).Reason, Is.EqualTo(RejectReason.None), "zone");
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((sim.State.Clock.SimTime / season + 1) * season + 3600);
            SheetVm inOut = TreasurySheet.Statement(ViewKit2.Context(sim), sim.State.Treasury.Reports.Last().Period, TreasurySheet.InOut);
            // Your own fee is filed with your gifts (ADR 0313); the Land-use fees row is for what builders pay.
            Assert.That(inOut.Lines.Any(l => l.Label == "Gifts and charges from you"), Is.True, string.Join(" | ", inOut.Lines.Select(l => l.Label)));
        }

        // AC-17: every figure on the treasury's sheets has a Why? that is words, not a factor.
        [Test]
        public void EveryTreasuryNumberHasWhy()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            int checkedRows = 0;
            foreach (var named in WhyTests.AllSheets(ctx).Where(n => n.Key.StartsWith("treasury")))
                foreach (LineVm l in named.Value.Lines)
                {
                    if (l.IsHeader || l.Value == null || !Regex.IsMatch(l.Value, @"\d")) continue;
                    Assert.That(WhyView.Has(l.WhyKey), Is.True, named.Key + " / " + l.Label + " = " + l.Value);
                    WhyTests.AssertWords(named.Key + " / " + l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
                    checkedRows++;
                }
            Assert.That(checkedRows, Is.GreaterThan(12));
        }

        /// <summary>The old village's grants and tax would carry the clerk's pay; with it gone the close can fall short (the Editor town of one resident).</summary>
        internal static void EmptyOldVillage(Simulation sim)
        {
            var c = sim.State.Township.Cohort;
            c.GetType().GetProperty("Households").GetSetMethod(true).Invoke(c, new object[] { 0 });
        }

        /// <summary>A test-only command that takes the town's cash away, so the next close can't be covered.</summary>
        internal sealed class DrainTreasury : Command
        {
            internal override CommandResult Apply(Simulation sim)
            {
                long cash = sim.State.Treasury.Ledger.Cash;
                sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.townWorks", "works:test",
                    new Posting(Account.Buildings, cash), new Posting(Account.Cash, -cash));
                return CommandResult.Ok;
            }
        }
    }
}
