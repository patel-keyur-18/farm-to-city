using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-321 (spec 043 §3.6, ADR 0294, Preview 53): the board's tab, the offer, the Businesses sheet, the report and letting them go.</summary>
    public class HoldingViewTests
    {
        // A Town with a mill run by its miller and a bakery run by its manager.
        private static Simulation Town()
        {
            Simulation sim = Situations.Managed();
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "town") sim.State.Era.Current = i;
            return sim;
        }

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        private static long T(Simulation sim) { return sim.State.Clock.SimTime; }

        private static Business Of(Simulation sim, string type) { return sim.State.Businesses.Businesses.First(b => sim.Config.Game.Businesses.Types[b.Type].Id == type); }

        private static void Whys(Simulation sim, SheetVm vm)
        {
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null && l.WhyKey.StartsWith("holding", System.StringComparison.Ordinal)))
            {
                WhyVm why = WhyView.Build(ctx, l.WhyKey, l.WhyId);
                Assert.That(why.Rows.Count, Is.GreaterThan(0), l.Label);
                Assert.That(why.Title, Is.Not.Empty, l.Label);
            }
        }

        private static Applicant Applied(Simulation sim)
        {
            Ok(sim, new PostJob(T(sim), HiringRules.HoldingPlace, false));
            for (int i = 0; i < 240 && sim.State.People.ApplicantsFor(HiringRules.HoldingPlace).Count == 0; i++) sim.AdvanceTo(T(sim) + 3600);
            return sim.State.People.ApplicantsFor(HiringRules.HoldingPlace).First();
        }

        [Test]
        public void Board_Offer_Hub_Report_LetGo()
        {
            Simulation sim = Town();
            SheetVm hub = BusinessHub.Build(ViewKit2.Context(sim), BusinessHub.GroupTab);
            LineVm none = hub.Lines.Single(l => l.Label == "No general manager");
            Assert.That(none.Note, Does.Contain("2 to 4").And.Contain("1.0% to 3.0%"));
            Assert.That(none.Action.Opens.Value.Id, Is.EqualTo(HiringRules.HoldingPlace));
            Whys(sim, hub);

            Applicant a = Applied(sim);
            SheetVm board = HiringBoard.Build(ViewKit2.Context(sim), HiringRules.HoldingPlace);
            Assert.That(HiringBoard.OpenJobs(ViewKit2.Context(sim)).Lines.Any(l => l.Label == "General manager"), Is.True);
            Assert.That(board.Lines[0].Value, Does.Contain("Usually about").And.Contain("3.0% of the group's profit"));
            LineVm row = board.Lines.First(l => l.WhyKey == "holdingApplicant");
            Assert.That(row.Note, Does.StartWith("Would save your businesses"));
            Assert.That(row.Action.Opens.Value.Kind, Is.EqualTo(HoldingSheet.OfferKind));
            Whys(sim, board);
            Assert.That(WhyView.Build(ViewKit2.Context(sim), row.WhyKey, row.WhyId).Rows[0].Label, Is.EqualTo("1 star"));

            SheetVm offer = HoldingSheet.Offer(ViewKit2.Context(sim), a.Id);
            Assert.That(offer.Subtitle, Is.EqualTo("General manager, paid from your own cash"));
            var offers = offer.Lines.Where(l => l.Action != null).ToList();
            Assert.That(offers.Count, Is.EqualTo(3));
            Assert.That(offer.Lines.Where(l => l.Note != null).Select(l => l.Note), Has.None.Contains("gladly").And.None.Contains("glad of it"), "a general manager has no mood to remember it by");
            ConfirmCardVm hire = ConfirmCards.For(ViewKit2.Context(sim), offers[2].Action.Create(T(sim)));
            Assert.That(hire.Title, Is.EqualTo("Offer this person the job of general manager?"));
            Ok(sim, offers[2].Action.Create(T(sim)));
            Holding h = sim.State.Businesses.Holding;
            Assert.That(h, Is.Not.Null);

            hub = BusinessHub.Build(ViewKit2.Context(sim), BusinessHub.GroupTab);
            LineVm bakeryRow = hub.Lines.First(l => l.WhyKey == "holdingSave" && l.WhyId == Of(sim, "bakery").Id);
            Assert.That(bakeryRow.Action.Enabled, Is.False, "its own manager");
            LineVm millRow = hub.Lines.First(l => l.WhyKey == "holdingSave" && l.WhyId == Of(sim, "flour_mill").Id);
            Assert.That(millRow.Note, Does.StartWith("Not in "));
            Ok(sim, millRow.Action.Create(T(sim)));
            millRow = BusinessHub.Build(ViewKit2.Context(sim), BusinessHub.GroupTab).Lines.First(l => l.WhyKey == "holdingSave" && l.WhyId == Of(sim, "flour_mill").Id);
            Assert.That(millRow.Note, Does.Contain("nothing back until a second"));
            Assert.That(millRow.Action.Label, Is.EqualTo("Remove"), "not the cash button's words");
            Ok(sim, new DismissManager(T(sim), Of(sim, "bakery").Id));
            Situations.Hire(sim, Of(sim, "bakery").Id);
            Ok(sim, new JoinHolding(T(sim), Of(sim, "bakery").Id));
            hub = BusinessHub.Build(ViewKit2.Context(sim), BusinessHub.GroupTab);
            Assert.That(hub.Lines.First(l => l.WhyKey == "holdingSave" && l.WhyId == Of(sim, "flour_mill").Id).Note, Does.Contain("gets back"));
            Assert.That(hub.Lines.Single(l => l.Label == "Goal").Note, Does.Contain("profit, plus"));
            Whys(sim, hub);
            SheetVm card = BusinessSheet.Build(ViewKit2.Context(sim), Of(sim, "bakery").Id, BusinessSheet.Today);
            Assert.That(card.Lines.Any(l => l.Label == "General manager"), Is.True);
            // They set the group's days as a manager does (ADR 0378): no daily choice is left on its pages, under their name.
            SheetVm settings = BusinessSheet.Build(ViewKit2.Context(sim), Of(sim, "bakery").Id, BusinessSheet.Settings);
            Assert.That(ManagerDayViewTests.Buttons(settings).Select(a => a.Create(T(sim))?.GetType()).Intersect(ManagerDayViewTests.Daily), Is.Empty);
            Assert.That(settings.Lines.Count(l => l.Note != null && l.Note.StartsWith("Set each morning by")), Is.GreaterThanOrEqualTo(3));
            Whys(sim, card);

            sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 2 * 3600);
            hub = BusinessHub.Build(ViewKit2.Context(sim), BusinessHub.GroupTab);
            LineVm who = hub.Lines.First(l => l.WhyKey == "holdingWage");
            Assert.That(who.Note, Does.Contain("on the first business").And.Contain("from your cash"));
            Assert.That(who.Action.Opens.Value.Kind, Is.EqualTo(HoldingSheet.ReportKind));
            Ok(sim, new LetWorkerGo(T(sim), Of(sim, "flour_mill").Id)); // one who leaves after the close stays in that close's report
            SheetVm report = HoldingSheet.Report(ViewKit2.Context(sim));
            Assert.That(report.Title, Does.EndWith("'s report"));
            Assert.That(report.Lines.Count(l => l.WhyKey == "holdingTarget"), Is.EqualTo(2), "a line for each business");
            Assert.That(report.Lines.First(l => l.WhyKey == "holdingTarget").Note, Does.StartWith("Bought "));
            Whys(sim, report);

            ActionVm go = hub.Lines.Single(l => l.Label == "Let your general manager go").Action;
            ConfirmCardVm leave = ConfirmCards.For(ViewKit2.Context(sim), go.Create(T(sim)));
            Assert.That(leave.Title, Is.EqualTo("Let your general manager go?"));
            Assert.That(leave.Rows.Select(r => r.Label), Does.Contain("Severance, 10% of the wage").And.Contain("Cash after"));
            Assert.That(leave.Warning, Is.EqualTo("Every business leaves the group."));
            Ok(sim, go.Create(T(sim)));
            Assert.That(sim.State.Businesses.Holding, Is.Null);
        }
    }
}
