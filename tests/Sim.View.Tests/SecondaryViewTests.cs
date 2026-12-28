using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-313 (spec 036 §3.6, Preview 39, ADR 0262): the spare plot's sheet in each of its three states, its cards, its *Why?* rows and the lines elsewhere.</summary>
    public class SecondaryViewTests
    {
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name); }

        private const long Hour = 3600;

        private static SheetVm Plot(Simulation sim) { return FieldSheets.ForTile(ViewKit2.Context(sim), SecondarySchoolRules.Def(sim).Tile); }

        private static void AssertWhys(Simulation sim, SheetVm vm)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null))
            {
                Assert.That(WhyView.Has(l.WhyKey), Is.True, l.Label);
                WhyVm why = WhyView.Build(ctx, l.WhyKey, l.WhyId);
                Assert.That(why, Is.Not.Null, l.Label);
                WhyTests.AssertWords(l.Label, why);
            }
        }

        // Before the Township the plot is the spare plot it always was; from the Township it says what the school will be and offers the two ways to pay.
        [Test]
        public void Plot_States()
        {
            Simulation town = Situations.Town();
            SheetVm early = Plot(town);
            Assert.That(early.Title, Does.Contain("spare"), "before the Township: unchanged");
            Assert.That(early.Actions, Is.Empty);

            Simulation sim = Situations.Township();
            SheetVm vm = Plot(sim);
            Assert.That(vm.Title, Is.EqualTo("The secondary school plot"));
            Assert.That(vm.Actions.Select(a => a.Id), Is.EqualTo(new[] { "commission", "give" }), "one line of buttons: the town pays, or you give");
            Assert.That(vm.Actions[1].Kind, Is.EqualTo(ActionKind.Secondary));
            AssertWhys(sim, vm);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(vm.Lines.Single(l => l.Label == "The council's share").Value, Does.Contain(ctx.Fmt.Coins(SecondarySchoolRules.Share(sim))));
            Assert.That(vm.Lines.Single(l => l.Label == "Land value").Value, Does.Contain("6%"));
        }

        // The town's purse can't pay the share: the commission button is grey with the reason; your gift stays.
        [Test]
        public void Plot_Poor()
        {
            Simulation sim = Situations.Township();
            long keep = SecondarySchoolRules.Share(sim) / 2;
            long drop = sim.State.Treasury.Cash - keep;
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Buildings, drop), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -drop));
            SheetVm vm = Plot(sim);
            ActionVm commission = vm.Actions.Single(a => a.Id == "commission");
            Assert.That(commission.Enabled, Is.False);
            Assert.That(commission.DisabledReason, Does.Contain("needs"));
            Assert.That(vm.Lines.Any(l => l.Label == "The town's cash"), Is.True);
        }

        // The confirm card for each way of paying, and the budget guard on the treasury's.
        [Test]
        public void Cards()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm town = ConfirmCards.For(ctx, new CommissionWorks(sim.State.Clock.SimTime, "secondary_school"));
            Assert.That(town.Title, Is.EqualTo("Build the secondary school?"));
            Assert.That(town.Rows.Select(r => r.Label), Is.EqualTo(new[] { "The town's cash now", "The council's share", "The town's cash after" }));
            Assert.That(town.Warning, Does.Contain("Education"));
            ConfirmCardVm gift = ConfirmCards.For(ctx, new GiftSecondarySchool(sim.State.Clock.SimTime));
            Assert.That(gift.Title, Is.EqualTo("Give the share?"));
            Assert.That(gift.Rows.Select(r => r.Label), Does.Contain("Your gift"));
        }

        // While the district builds it: the time left, who pays, who will teach and go.
        [Test]
        public void Building()
        {
            Simulation sim = Situations.Township();
            sim.Execute(new GiveToTreasury(sim.State.Clock.SimTime, 1_000_000 * 100));
            Assert.That(sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "secondary_school")).Accepted, Is.True);
            SheetVm vm = Plot(sim);
            Assert.That(vm.Title, Is.EqualTo("The secondary school"));
            Assert.That(vm.Subtitle, Is.EqualTo("The district is building it."));
            Assert.That(vm.Lines.Single(l => l.Label == "Ready in").Value, Is.Not.Empty);
            Assert.That(vm.Actions, Is.Empty);
            AssertWhys(sim, vm);
        }

        // Open: teachers, pupils, graduates and a row for each pupil that opens its card; a pupil too old is told so.
        [Test]
        public void Open()
        {
            Simulation sim = Situations.Secondary();
            SheetVm vm = Plot(sim);
            Assert.That(vm.Subtitle, Is.EqualTo("The district's teachers keep it."));
            Assert.That(vm.Lines.Single(l => l.Label == "Teachers").Value, Does.StartWith("2"));
            Assert.That(vm.Lines.Single(l => l.Label == "Pupils").Value, Does.Contain("of 120 places"));
            Assert.That(vm.Lines.Single(l => l.Label == "From the old village").Value, Does.Contain("teenager"));
            LineVm[] pupils = vm.Lines.Where(l => l.Opens.HasValue && l.Opens.Value.Kind == "Citizen").ToArray();
            Assert.That(pupils.Length, Is.GreaterThan(0));
            Assert.That(pupils.Any(p => p.Note.Contains("too old to finish")), Is.True);
            Assert.That(vm.Actions, Is.Empty);
            AssertWhys(sim, vm);
        }

        // The teenager's own card says where they are in the course, and what they hold afterwards.
        [Test]
        public void Citizen_Schooling()
        {
            Simulation sim = Situations.Secondary();
            ViewContext ctx = ViewKit2.Context(sim);
            var pupil = SecondarySchoolRules.Enrolled(sim)[0];
            Assert.That(CitizenSheet.Schooling(ctx, pupil), Does.StartWith("At secondary school, season "));
            pupil.Education = SecondarySchoolRules.Level;
            Assert.That(CitizenSheet.Schooling(ctx, pupil), Is.EqualTo("Finished secondary school"));
        }

        // Away: the school opening and who finished.
        [Test]
        public void Away_Lines()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            var rows = TownAway.Rows(ctx, new Sim.Core.Events.SimEvent[] { new Sim.Core.Events.SecondarySchoolOpened(1), new Sim.Core.Events.PupilFinishedSecondary(2, 5, new Sim.Core.People.PersonName(0)) });
            Assert.That(rows.Select(r => r.Value ?? r.Label), Has.Some.Contain("secondary school opened"));
            Assert.That(rows.Select(r => r.Value ?? r.Label), Has.Some.Contain("finished secondary school"));
        }
            // The Codex card Secondary school (spec 036 §3.6): found when the first pupil finishes, with the years and the pay's gain; never for anything else.
        [Test]
        public void CodexCard()
        {
            Simulation sim = Situations.Secondary();
            Ok(sim, new SkipFirstSession(sim.State.Clock.SimTime));
            Assert.That(Sim.View.Views.CodexWatch.Observe(sim, new Sim.Core.Events.SimEvent[] { new Sim.Core.Events.SecondarySchoolOpened(sim.State.Clock.SimTime) }).Any(x => x.Id == "secondarySchool"), Is.False);
            var found = Sim.View.Views.CodexWatch.Observe(sim, new Sim.Core.Events.SimEvent[] { new Sim.Core.Events.PupilFinishedSecondary(sim.State.Clock.SimTime, 1, new Sim.Core.People.PersonName(0)) });
            var card = found.Single(x => x.Id == "secondarySchool");
            long day = Sim.Core.People.HouseholdRules.OutsideDayPay(sim), lit = day + Sim.Core.Finance.Money.MulRate(day, sim.Config.Game.School.LiteratePremium);
            Assert.That(card.Numbers, Is.EqualTo(new[] { 4L, Sim.Core.Finance.Money.MulRate(lit, sim.Config.Game.Town.Secondary.OutsideBoost) }));
            Ok(sim, Sim.View.Views.CodexWatch.Command(sim.State.Clock.SimTime, found));
            WhyVm view = CodexSheet.Card(ViewKit2.Context(sim), sim.Config.Game.Codex.IndexOf("secondarySchool"));
            Assert.That(view.Rows.Count, Is.EqualTo(5));
            Assert.That(view.Rows.Select(r => r.Label), Has.None.Contains("{"));
        }
    }
}
