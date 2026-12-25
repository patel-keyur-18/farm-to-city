using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-322 (Preview 54): the scholarship card, the subjects, *Your students*, the card when they are back, and every *Why?* on them.</summary>
    public class ScholarshipViewTests
    {
        private static long T(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        private static ViewContext Ctx(Simulation sim) { return ViewKit2.Context(sim); }

        private static void Close(Simulation sim) { sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 2 * 3600); }

        private static void Whys(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null && l.WhyKey.StartsWith("scholar", System.StringComparison.Ordinal)))
            {
                WhyVm why = WhyView.Build(Ctx(sim), l.WhyKey, l.WhyId);
                Assert.That(why.Title, Is.Not.Empty.And.Not.Contain("⟦"), l.Label);
                Assert.That(why.Rows.Select(r => r.Label), Is.Not.Empty.And.None.Contains("⟦"), l.Label);
            }
            foreach (LineVm l in vm.Lines) Assert.That(l.Label + l.Value + l.Note + l.Action?.Label + l.Action?.DisabledReason, Does.Not.Contain("⟦"));
        }

        // A Town with an open public clinic, a tuition centre with its tutor, and two school-leavers on the card.
        private static Simulation Offered()
        {
            Simulation sim = Situations.Managed();
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "town") sim.State.Era.Current = i;
            typeof(ClinicState).GetProperty("Status").GetSetMethod(true).Invoke(ClinicRules.State(sim), new object[] { ClinicStatus.Open });
            int tile = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "tuition", tile, 300_000_00, false));
            Situations.Hire(sim);
            sim.AdvanceTo(sim.State.Businesses.Businesses.Last().ReadyAt + 60);
            long next = CitizenRules.SeasonOf(sim, T(sim)) + 1;
            Citizen[] two = sim.State.Citizens.Citizens.Where(c => c.Living && c.Job == CitizenJob.None && !sim.State.Citizens.InFamily(c)).Take(2).ToArray();
            Assert.That(two.Length, Is.EqualTo(2), "the fixture's town has two without a job");
            foreach (Citizen c in two) { c.BornSeason = next - 18; c.Education = SecondarySchoolRules.Level; }
            Close(sim);
            return sim;
        }

        [Test]
        public void OfferStudyStudentsBack()
        {
            Simulation sim = Offered();
            SheetVm card = ScholarSheet.Offer(Ctx(sim));
            Assert.That(card.Title, Is.EqualTo("2 scholarships to give"));
            LineVm first = card.Lines.First();
            Assert.That(first.Note, Does.StartWith("Marks "));
            Assert.That(card.Actions.Single().Label, Is.EqualTo("Not now"));
            Whys(sim, card);

            long id = first.Action.Opens.Value.Id;
            SheetVm study = ScholarSheet.Subjects(Ctx(sim), id);
            Assert.That(study.Lines.Count, Is.EqualTo(4));
            Assert.That(study.Lines[2].Action.Enabled, Is.False);
            Assert.That(study.Lines[2].Action.DisabledReason, Is.EqualTo("You need your own construction firm."));
            Whys(sim, study);
            Assert.That(study.Lines[0].Note, Does.Contain("tops their family up to").And.EndsWith(" a season."));
            Assert.That(study.Lines[1].Note, Does.Contain("The district pays them " + Ctx(sim).Fmt.Coins(ScholarshipRules.NurseWage(sim)) + " a season."));

            ConfirmCardVm confirm = ConfirmCards.For(Ctx(sim), study.Lines[0].Action.Create(T(sim)));
            Assert.That(confirm.Title, Is.EqualTo("Sponsor this student?"));
            Assert.That(confirm.Subtitle, Does.EndWith("· Teacher"));
            Assert.That(confirm.Rows.Select(r => r.Label), Does.Contain("Now, and at each of the next 2 closes").And.Contain("Then works in town for").And.Contain("Cash after"));
            Ok(sim, study.Lines[0].Action.Create(T(sim)));
            Assert.That(ScholarSheet.Subjects(Ctx(sim), id), Is.Null, "off the card");

            var vm = new SheetVm();
            ScholarSheet.AddStudents(Ctx(sim), vm);
            LineVm row = vm.Lines.Single(l => l.WhyKey == ScholarSheet.Why && l.WhyId == id);
            Assert.That(row.Label, Does.Contain("studying: Teacher"));
            Assert.That(row.Note, Does.StartWith("3 seasons left"));
            Whys(sim, vm);
            ConfirmCardVm stop = ConfirmCards.For(Ctx(sim), row.Action.Create(T(sim)));
            Assert.That(stop.Hold, Is.True);
            Assert.That(stop.Rows.Select(r => r.Label), Does.Contain("Paid so far, not returned").And.Contain("Saved from now"));
            Assert.That(TownWords.Job(Ctx(sim), sim.State.Citizens.Citizen(id)), Is.EqualTo("Studying: Teacher"));

            var away = new System.Collections.Generic.List<Sim.Core.Events.SimEvent>();
            for (int i = 0; i < 3; i++) { sim.DrainEvents(); Close(sim); away.AddRange(sim.DrainEvents()); }
            Assert.That(ShopAway.Rows(Ctx(sim), away).Where(l => l.Label == "Your students").Select(l => l.Value), Is.EqualTo(new[] { TownWords.Name(Ctx(sim), sim.State.Citizens.Citizen(id)) + " is back from study." }));
            SheetVm back = ScholarSheet.Back(Ctx(sim), id);
            Assert.That(back.Title, Does.EndWith("is back, a teacher"));
            Assert.That(back.Lines.Select(l => l.Value), Does.Contain("+1 → +2 points").And.Contain("is let go"));
            Assert.That(back.Actions.Select(a => a.Label), Is.EqualTo(new[] { "Not now", "Give the job" }));
            Whys(sim, back);
            Assert.That(WhyView.Build(Ctx(sim), ScholarSheet.PostWhy, id).Rows.Select(r => r.Label), Has.Some.Contains("district tops their family up to"));
            Ok(sim, back.Actions[0].Create(T(sim)));
            Assert.That(TownWords.Job(Ctx(sim), sim.State.Citizens.Citizen(id)), Is.EqualTo("Teacher, waiting for a job"));
            vm = new SheetVm();
            ScholarSheet.AddStudents(Ctx(sim), vm);
            row = vm.Lines.Single(l => l.WhyKey == ScholarSheet.Why && l.WhyId == id);
            Assert.That(row.Note, Does.StartWith("Waiting for the tutor's job"));
            Assert.That(row.Action.Label, Is.EqualTo("Give job"));
            Assert.That(row.Opens.Value.Kind, Is.EqualTo("Citizen"), "the row opens their card");

            // On the hiring board once the post is free: marked as your scholar.
            Sim.Core.Business.Business centre = sim.State.Businesses.Businesses.First(b => sim.Config.Game.Businesses.Types[b.Type].Id == "tuition");
            Ok(sim, new LetWorkerGo(T(sim), centre.Id));
            var free = HiringBoard.Build(Ctx(sim), centre.Id).Lines;
            Assert.That(free.FindIndex(l => l.WhyKey == ScholarSheet.Why), Is.InRange(0, free.FindIndex(l => l.Action?.Label == "Send word") - 1), "no word is needed: above it (Sprint 51, B8)");
            Ok(sim, new PostJob(T(sim), centre.Id, false));
            SheetVm board = HiringBoard.Build(Ctx(sim), centre.Id);
            Assert.That(board.Lines.Any(l => l.Note != null && l.Note.StartsWith("Your scholar")), Is.True);
        }
    }
}
