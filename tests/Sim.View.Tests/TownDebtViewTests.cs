using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The town's borrowing on screen (spec 040 §7, Preview 28, AC-16): the ways to pay, the borrow card, the Debt tab, the books and every number's *Why?*.</summary>
    public class TownDebtViewTests
    {
        private const int Tower = UtilityDef.Tower;

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static Simulation Town(long coins)
        {
            Simulation sim = Situations.Estate();
            sim.AdvanceTo(Now(sim) + 4 * 4 * 86400); // four closed seasons
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, coins * 100), new Posting(Account.GiftsFromFounder, -coins * 100));
            return sim;
        }

        private static SheetVm Plot(Simulation sim) { return FieldSheets.ForTile(ViewKit2.Context(sim), UtilityRules.Def(sim, Tower).Tile); }

        private static void WhysResolve(Simulation sim, SheetVm vm)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null))
                WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
        }

        [Test]
        public void HowToPayTheCardAndTheDebtTab()
        {
            Simulation sim = Town(0);
            // A grown town's income (the debug town's is too small for any loan): 1,00,000 a season of grants.
            sim.State.Treasury.Reports.Clear();
            for (int i = 0; i < 4; i++)
                sim.State.Treasury.Reports.Add(new TreasuryReport { Period = i, Balances = new List<KeyValuePair<Account, long>> { new KeyValuePair<Account, long>(Account.GrantUntied, -100_000_00) }, Rows = new List<DepartmentRow>() });
            SheetVm plot = Plot(sim);
            var labels = plot.Lines.Select(l => l.Label).ToList();
            Assert.That(labels, Does.Contain("How to pay").And.Contain("Town money").And.Contain("Development loan · 16 seasons").And.Contain("Town bond"));
            Assert.That(plot.Actions.Select(a => a.Id), Has.None.EqualTo("commission"), "the pay rows take the bottom button's place");
            WhysResolve(sim, plot);

            ActionVm borrow = plot.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("loan:") && l.Action.Enabled).Select(l => l.Action).First();
            Command c = borrow.Create(Now(sim));
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), c);
            Assert.That(card.Title, Is.EqualTo("Borrow for the water tower?"));
            Assert.That(card.Rows.Count, Is.EqualTo(Sim.Core.Town.TownDebtRules.PartLeft(sim) < Sim.Core.Maths.Fixed.One ? 5 : 4), "part of a season, then a full one");
            Assert.That(card.Warning, Does.StartWith("Debts are paid before"));
            Assert.That(sim.Execute(c).Accepted, Is.True);

            SheetVm debt = TreasurySheet.Build(ViewKit2.Context(sim), TreasurySheet.DebtTab);
            labels = debt.Lines.Select(l => l.Label).ToList();
            Assert.That(labels, Does.Contain("Credit rating").And.Contain("Room to borrow").And.Contain("Water tower loan"));
            Assert.That(labels, Does.Not.Contain("Nothing."));
            WhysResolve(sim, debt);
            foreach (LineVm l in plot.Lines.Concat(debt.Lines)) Assert.That(l.Label + l.Value + l.Note, Does.Not.Contain("{").And.Not.Contain("debt."));

            sim.AdvanceTo(Now(sim) + 4 * 86400);
            long period = sim.State.Treasury.Reports.Last().Period;
            SheetVm has = TreasurySheet.Statement(ViewKit2.Context(sim), period, TreasurySheet.Has);
            Assert.That(has.Lines.Select(l => l.Label), Has.None.EqualTo("The town owes nothing."));
            SheetVm cash = TreasurySheet.Statement(ViewKit2.Context(sim), period, TreasurySheet.CashFlow);
            Assert.That(cash.Lines.Select(l => l.Label), Does.Contain("Borrowing and repaying"));
            TreasuryReport r = sim.State.Treasury.Reports.Last();
            long debts = sim.State.Treasury.Ledger.Entries.Where(e => e.Period == period && e.Postings.Any(p => p.Account == Account.TownLoans || p.Account == Account.TownInterest)).Sum(e => e.Postings.Where(p => p.Account == Account.Cash).Sum(p => p.Amount));
            long built = sim.State.Treasury.Ledger.Entries.Where(e => e.Period == period).SelectMany(e => e.Postings).Where(p => p.Account == Account.Buildings && p.Amount > 0).Sum(p => p.Amount);
            Assert.That(cash.Lines.Single(l => l.Label == "Money in less money out").Value, Is.EqualTo(ViewKit2.Context(sim).Fmt.Coins(r.Closing - r.Opening + built - debts)), "the loan is not the town's earnings");
        }

        // Preview 30: a young town whose whole loan is over the limit is offered what the limit allows, and the card says what the town adds.
        [Test]
        public void BorrowWhatTheLimitAllows()
        {
            Simulation sim = Town(0);
            sim.State.Treasury.Reports.Clear();
            for (int i = 0; i < 4; i++)
                sim.State.Treasury.Reports.Add(new TreasuryReport { Period = i, Balances = new List<KeyValuePair<Account, long>> { new KeyValuePair<Account, long>(Account.GrantUntied, -40_000_00) }, Rows = new List<DepartmentRow>() });
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 100_000_00), new Posting(Account.GiftsFromFounder, -100_000_00));
            SheetVm plot = Plot(sim);
            LineVm part = plot.Lines.Single(l => l.Label == "Borrow what the limit allows");
            Assert.That(part.Note, Does.StartWith("borrow ").And.Contain("the town adds"));
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), part.Action.Create(Now(sim)));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("The town adds, from its own money"));
            Assert.That(sim.Execute(part.Action.Create(Now(sim))).Accepted, Is.True);

            Simulation rich = Town(0);
            rich.State.Treasury.Reports.Clear();
            for (int i = 0; i < 4; i++)
                rich.State.Treasury.Reports.Add(new TreasuryReport { Period = i, Balances = new List<KeyValuePair<Account, long>> { new KeyValuePair<Account, long>(Account.GrantUntied, -400_000_00) }, Rows = new List<DepartmentRow>() });
            Assert.That(Plot(rich).Lines.Select(l => l.Label), Has.None.EqualTo("Borrow what the limit allows"), "the whole fits: no part row");
        }

        [Test]
        public void TheGrantThatWaits()
        {
            Simulation sim = Town(50_000_000);
            SheetVm vm = TreasurySheet.Build(ViewKit2.Context(sim), null);
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("No grant this season"));
            WhysResolve(sim, vm);
        }
    }
}
