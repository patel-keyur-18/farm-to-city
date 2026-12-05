using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 035 §3.2, §7 (US-292, Preview 47): Dadi's page about the match, the wedding card and *Your family*.</summary>
    public class FamilyViewTests
    {
        private static Simulation Hamlet()
        {
            Simulation sim = ViewKit.NewGame();
            Assert.That(sim.Execute(new NameTown(sim.State.Clock.SimTime, "Ravi", "Kesarpur")).Accepted, Is.True);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_00), new Posting(Account.Sales, -50_000_00));
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "hamlet") sim.State.Era.Current = i;
            return sim;
        }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.FirstOrDefault(l => !l.IsHeader && l.Label == label); }

        // AC-1 on screen: the page names the founder, the village and the cost; the card suggests a woman's name, holds the wedding with
        // "Pay …" (locked "Need …" when short), sends Marry; Find a match from the Hamlet, the wife's row after.
        [Test]
        public void MatchPage()
        {
            Simulation sim = Hamlet();
            ViewContext ctx = ViewKit2.Context(sim);
            string village = FamilyView.Village(ctx);
            LetterVm page = FamilyView.MatchLetter(ctx);
            Assert.That(page.Title, Is.EqualTo("A match for you"));
            Assert.That(page.Text, Does.StartWith("My dear Ravi,"));
            Assert.That(page.Text, Does.Contain("a good family in " + village + ".").And.Contain("about 30,000 if it is kept simple"));
            Assert.That(page.Buttons.Select(b => b.Id), Is.EqualTo(new[] { LetterIds.Continue }));

            NameCardVm card = NamingCard.Match(ctx);
            Assert.That((card.Title, card.Text), Is.EqualTo(("A match for you", "Dadi has found a family in " + village + ". What is your bride's name?")));
            long planCost = sim.Config.Game.Farm.DietPlans[sim.State.Farm.Founder.DietPlan].CostPerSeason;
            Assert.That(card.Hint, Is.EqualTo("A wedding costs 30,000. Your living costs rise from " + ctx.Fmt.Amount(FamilyRules.LivingCost(sim, sim.State.Farm.Founder.DietPlan))
                + " to " + ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, sim.State.Farm.Founder.DietPlan, 150)) + " a season. She can work 4 hours a day on your fields, or keep to the home."));
            Assert.That(planCost, Is.GreaterThan(0));
            Assert.That((card.SubmitLabel, card.SubmitDetail, card.CancelLabel, card.CanSubmit), Is.EqualTo(("Hold the wedding", "Pay 30,000", "Not yet", true)));
            NameFieldVm her = card.Fields.Single();
            Assert.That((her.Id, her.Label), Is.EqualTo((NamingCard.BrideField, "Her name")));
            var women = sim.Config.Game.People.Names.Where(n => n.Female).Select(n => ctx.Strings.Get(n.NameKey)).ToList();
            Assert.That(women, Does.Contain(her.Value), "a woman's name");
            for (int roll = 0; roll < 10; roll++) Assert.That(women, Does.Contain(NamingCard.Suggest(ctx, NamingCard.BrideField, roll)));
            her.Value = "S";
            NamingCard.Check(ctx, card);
            Assert.That((her.Error, card.CanSubmit), Is.EqualTo(("Use 2–16 letters", false)));
            her.Value = "Sita";

            long keep = sim.State.Ledger.Cash;
            long spend = keep - 100;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.LivingCosts, spend), new Posting(Account.Cash, -spend));
            NamingCard.Check(ctx, card);
            Assert.That((card.SubmitDetail, card.CanSubmit), Is.EqualTo(("Need 30,000", false)), "no loan, no overdraft");
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, spend), new Posting(Account.Sales, -spend));
            NamingCard.Check(ctx, card);
            Assert.That(card.CanSubmit, Is.True);

            SheetVm sheet = FounderSheet.Build(ctx);
            LineVm find = Row(sheet, "A match for you");
            Assert.That(find, Is.Not.Null, "Find a match");
            Assert.That((find.Value, find.Action.Id, find.Action.Label, find.Action.Detail), Is.EqualTo(("Dadi has found a family in " + village, NamingCard.MatchId, "Find a match", "30,000 coins")));
            Assert.That(sheet.Lines.FindIndex(l => l.IsHeader && l.Label == "Your family"), Is.LessThan(sheet.Lines.FindIndex(l => l.IsHeader && l.Label == "Today")), "before Today");

            Command marry = NamingCard.Command(card, sim.State.Clock.SimTime);
            Assert.That(marry, Is.TypeOf<Marry>());
            Assert.That(sim.Execute(marry).Accepted, Is.True);
            sheet = FounderSheet.Build(ctx);
            Assert.That(Row(sheet, "A match for you"), Is.Null);
            Assert.That(Row(sheet, "Sita, your wife").Value, Is.EqualTo("Works 4 h a day on your fields"));
            int plan = sim.State.Farm.Founder.DietPlan;
            WhyVm why = WhyView.Build(ctx, "diet", plan);
            Assert.That(why.Value, Is.EqualTo(ctx.Fmt.Amount(FamilyRules.LivingCost(sim, plan)) + " coins").Or.EqualTo(ctx.Fmt.Coins(FamilyRules.LivingCost(sim, plan))), "the row's figure");
            Assert.That(why.Rows.Select(r => (r.Label, r.Value)), Does.Contain(("Your family of 2: you 1, each other adult 0.5, each child 0.3", "× 1.5")));
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("For you alone"));
            Assert.That(FamilyView.Married(ctx, new Sim.Core.Events.FounderMarried(0, FamilyRules.Wife(sim).Id, 0, FamilyRules.Wife(sim).Village)),
                Is.EqualTo("You married Sita of " + village + "."));
        }

        // The Homestead: no Find a match.
        [Test]
        public void NoMatchBeforeHamlet()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(FounderSheet.Build(ctx).Lines.Any(l => l.Label == "Your family"), Is.False);
        }
    }
}
