using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-351 (spec 049 §3.5, Preview 83): your child's card, the subjects, the cards, the post, the hiring board, a daughter's match and the news.</summary>
    public class FamilyCollegeViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static Simulation Town(out Citizen child, out Business clinic, bool female = false, int age = 21)
        {
            Simulation sim = Situations.PrivateClinic();
            clinic = sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).IsClinic);
            CollegeRules.State(sim).Status = DistrictBuildStatus.Open;
            sim.State.Treasury.Condition[2] = Fixed.One;
            if (!FamilyRules.Married(sim)) Assert.That(sim.Execute(new Marry(Now(sim), "Sita")).Reason, Is.EqualTo(RejectReason.None));
            CitizensState s = sim.State.Citizens;
            child = new Citizen
            {
                Id = s.NextCitizenId++, Female = female, BornSeason = CitizenRules.BornFor(sim, age), Health = Fixed.One, Father = Citizen.FounderId, Mother = FamilyRules.Wife(sim).Id, HouseholdId = s.Family.Id, Village = -1,
                GivenName = female ? "Asha" : "Arjun", Education = SecondarySchoolRules.Level, FamilyWork = FamilyWork.Outside,
            };
            s.Citizens.Add(child);
            s.Family.Members.Add(child.Id);
            sim.DrainEvents();
            return sim;
        }

        private static SheetVm Card(Simulation sim, Citizen c) { return CitizenSheet.Build(ViewKit2.Context(sim), c.Id); }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.First(l => l.Label == label); }

        private static void Whys(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null && l.WhyKey.StartsWith("family"))) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
        }

        [Test]
        public void SendHim()
        {
            Simulation sim = Town(out Citizen c, out _);
            ViewContext ctx = ViewKit2.Context(sim);
            string fee = ctx.Fmt.Coins(FamilyCollegeRules.Fee(sim));
            LineVm college = Row(Card(sim, c), "The college");
            Assert.That((college.Value, college.Action.Label, college.Action.Enabled), Is.EqualTo(("4 seasons, " + fee + " a season. He earns nothing meanwhile", "Choose", true)));
            Assert.That(college.Action.Opens.Value.Kind, Is.EqualTo(FamilyCollegeSheet.Kind));
            c.Education = 1;
            Assert.That(Row(Card(sim, c), "The college").Action.DisabledReason, Is.EqualTo("He needs secondary school first"));
            c.Education = SecondarySchoolRules.Level;

            SheetVm study = FamilyCollegeSheet.Build(ctx, c.Id);
            Assert.That((study.Title, study.Subtitle), Is.EqualTo(("What should Arjun study?", "You pay " + fee + " a season for 4 seasons. He lives at home")));
            Assert.That(study.Lines.Take(3).Select(l => l.Label), Is.EqualTo(new[] { "Teacher", "Engineer", "Doctor" }));
            Assert.That(study.Lines[0].Note, Does.Contain("each child gains 2 points a season, not 1").And.EndWith("You have no tuition centre yet."));
            Assert.That(study.Lines[2].Note, Does.Not.Contain("You have no"));
            Whys(sim, Card(sim, c));
            Whys(sim, study);

            ConfirmCardVm card = ConfirmCards.For(ctx, new SendToCollege(Now(sim), c.Id, ScholarSubject.Doctor));
            Assert.That((card.Title, card.Subtitle, card.Rows.Count), Is.EqualTo(("Send Arjun to the college?", "To become a doctor", 3)));
            Assert.That(card.Warning, Is.EqualTo("3 more fees of " + fee + " follow, one a season. If one can't be paid, he comes home with nothing finished."));

            Assert.That(sim.Execute(new SendToCollege(Now(sim), c.Id, ScholarSubject.Doctor)).Accepted, Is.True);
            SheetVm studying = Card(sim, c);
            Assert.That(studying.Subtitle, Is.EqualTo("Your son · studying at the college"));
            Assert.That(Row(studying, "Studying to be a doctor").Value, Is.EqualTo("Season 1 of 4 · " + fee + " at the next close"));
            Assert.That(Row(studying, "Studying to be a doctor").Action.Label, Is.EqualTo("Bring him home"));
            Assert.That(studying.Lines.Any(l => l.Label == "Our fields"), Is.False);
            Assert.That(FamilyCollegeSheet.Build(ctx, c.Id), Is.Null, "no second course");
            Assert.That(ConfirmCards.For(ctx, new LeaveCollege(Now(sim), c.Id)).Title, Is.EqualTo("Bring Arjun home?"));
            Assert.That(FieldSheets.ForTile(ctx, CollegeRules.Def(sim).Tile).Lines.Single(l => l.Label == "Your own children").Value, Is.EqualTo("1, beyond the places"));
            Whys(sim, studying);
        }

        [Test]
        public void HisPost()
        {
            Simulation sim = Town(out Citizen c, out Business clinic);
            c.Education = CollegeRules.Level;
            c.Subject = ScholarSubject.Engineer;
            Assert.That(Row(Card(sim, c), "Foreman of your construction firm").Value, Is.EqualTo("You need your own construction firm."));
            c.Subject = ScholarSubject.Doctor;
            ViewContext ctx = ViewKit2.Context(sim);
            string wage = ctx.Fmt.Coins(FamilyCollegeRules.Wage(sim, clinic, c));
            LineVm post = Row(Card(sim, c), "Doctor at your private clinic");
            Assert.That((post.Value, post.Action.Label), Is.EqualTo((wage + " a season, from the private clinic into your wallet", "Choose")));

            var board = new SheetVm();
            ScholarSheet.Waiting(ctx, board, clinic.Id, new Applicant[0]);
            Assert.That((board.Lines[0].Label, board.Lines[0].Action.Label), Is.EqualTo(("Arjun, your son, can take this post", "Give the post")));

            ConfirmCardVm card = ConfirmCards.For(ctx, new GiveFamilyPost(Now(sim), c.Id, clinic.Id));
            Assert.That((card.Title, card.Reassure, card.Warning), Is.EqualTo(("Make Arjun the clinic's doctor?", true, "He never asks for a raise and never leaves for another job.")));
            Assert.That(card.Rows.Any(r => r.Label.EndsWith("is let go. Severance")), Is.True);
            Assert.That(sim.Execute(new GiveFamilyPost(Now(sim), c.Id, clinic.Id)).Reason, Is.EqualTo(RejectReason.None));
            SheetVm now = Card(sim, c);
            Assert.That(now.Subtitle, Is.EqualTo("Your son · doctor at your private clinic"));
            Assert.That((Row(now, "Doctor at your private clinic").Action.Enabled, Row(now, "Work outside").Action.Label), Is.EqualTo((false, "Choose")));
            Assert.That(FamilyView.Work(ctx, c), Is.EqualTo("Doctor at your private clinic"));
            Assert.That(BusinessWords.Worker(ctx, clinic), Does.StartWith("Arjun "), "by the name you gave him, on the business's page too");
            Whys(sim, now);
            string back = ctx.Fmt.Coins(FamilyCollegeRules.DaysNotWorked(sim, c));
            Assert.That(Row(now, "Work outside").Note, Is.EqualTo(back + " of this season's wage go back to the business, for the days not worked."));
            LineVm works = BusinessSheet.Build(ctx, clinic.Id).Lines.First(l => l.Action?.Id == "letGo");
            Assert.That(works.Action.Detail, Is.EqualTo(back + " of the wage go back"), "no severance, no \"they keep this season's pay\"");
            Assert.That(works.Action.Confirm.Question, Does.Contain("Arjun"));
            Assert.That(ConfirmCards.For(ctx, new LetWorkerGo(Now(sim), clinic.Id)).Warning, Does.StartWith(back));
            WhyVm output = WhyView.Build(ctx, "staffOutputAt", clinic.Id);
            Assert.That(output.Title, Does.StartWith("Arjun"));
            Assert.That(output.Rows.Any(r => r.Label.StartsWith("Their home")), Is.False);
        }

        [Test]
        public void HerMatch_AndTheNews()
        {
            Simulation sim = Town(out Citizen c, out Business clinic, female: true);
            c.Education = CollegeRules.Level;
            c.Subject = ScholarSubject.Doctor;
            c.Match = 1;
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(NamingCard.ChildMatch(ctx, c).Hint, Does.StartWith("A wedding costs"));
            Assert.That(sim.Execute(new GiveFamilyPost(Now(sim), c.Id, clinic.Id)).Reason, Is.EqualTo(RejectReason.None));
            c.Match = 1;
            Assert.That(NamingCard.ChildMatch(ctx, c).Hint, Does.StartWith("She would leave your private clinic, where she is the doctor. " + ctx.Fmt.Coins(FamilyCollegeRules.DaysNotWorked(sim, c)) + " of this season's wage go back"));
            Assert.That(FamilyCollegeSheet.News(ctx, c.Id, ScholarSubject.Doctor), Is.EqualTo("Asha finished the college and is a doctor now."));
            Assert.That(FamilyCollegeSheet.News(ctx, c.Id, ScholarSubject.Engineer), Is.EqualTo("Asha finished the college and is an engineer now."));
            Assert.That(FamilyCollegeSheet.News(ctx, c.Id, null), Does.StartWith("Asha is home from the college"));
            Assert.That(ChronicleWords.Line(ctx, new Sim.Core.History.ChronicleEntry { Kind = ChronicleKind.FamilyGraduate, A = 3, B = c.Id }), Is.EqualTo("Your daughter Asha finished the college: doctor."));
        }
    }
}
