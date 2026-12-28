using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-348 (spec 049 §3.2, Preview 80): the college's page in each state, its card, a graduate on the hiring board, a student's own page, the map.</summary>
    public class CollegeViewTests
    {
        private static Simulation Town(DistrictBuildStatus status = DistrictBuildStatus.None)
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            sim.State.Treasury.Condition[2] = Fixed.One;
            CollegeRules.State(sim).Status = status;
            sim.DrainEvents();
            return sim;
        }

        /// <summary>Adults of the town in work outside, as many as asked: the first ones there, then grown children added to the first one's home.</summary>
        private static Citizen[] Adults(Simulation sim, int n)
        {
            Citizen first = sim.State.Citizens.Citizens.First(c => HouseholdRules.WorksOutside(sim, c));
            Household home = sim.State.Citizens.Household(first.HouseholdId);
            while (sim.State.Citizens.Citizens.Count(c => HouseholdRules.WorksOutside(sim, c)) < n)
            {
                var c = new Citizen { Id = sim.State.Citizens.NextCitizenId++, Name = first.Name, BornSeason = first.BornSeason, HouseholdId = home.Id, Education = 1, Health = Fixed.One, Trait1 = first.Trait1, Trait2 = first.Trait2 };
                sim.State.Citizens.Citizens.Add(c);
                home.Members.Add(c.Id);
            }
            return sim.State.Citizens.Citizens.Where(c => HouseholdRules.WorksOutside(sim, c)).Take(n).ToArray();
        }

        private static SheetVm Page(Simulation sim, int acre = 0) { return FieldSheets.ForTile(ViewKit2.Context(sim), CollegeRules.Def(sim).Tiles[acre]); }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.First(l => l.Label == label); }

        private static void AssertWhys(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
        }

        [Test]
        public void ThePlan_ThenTheWork()
        {
            Assert.That(Page(Situations.Township()).Actions, Is.Empty, "a kept plot before the Town");
            Simulation sim = Town();
            for (int acre = 0; acre < 2; acre++) Assert.That(Page(sim, acre).Title, Is.EqualTo("The college"));
            SheetVm vm = Page(sim);
            Assert.That(Row(vm, "Who goes").Value, Is.EqualTo("Up to 60 at a time, free"));
            Assert.That(Row(vm, "The town's share").Value, Does.StartWith("40%: "));
            Assert.That(Row(vm, "Your scholarships").Value, Is.EqualTo("End when it opens"));
            Assert.That(vm.Lines.Any(l => l.IsHeader && l.Label == "How to pay"), Is.True);
            AssertWhys(sim, vm);
            var pay = Row(vm, "A graduate's pay outside").Value;
            Assert.That(pay, Does.Contain(" a season, not "));

            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 500_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -500_000_000_00));
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new CommissionWorks(sim.State.Clock.SimTime, "college"));
            Assert.That(card.Title, Is.EqualTo("Build the college?"));
            Assert.That(card.Warning, Does.Contain(" a season to Education"));
            Assert.That(sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "college")).Accepted, Is.True);
            SheetVm building = Page(sim);
            Assert.That(building.Subtitle, Is.EqualTo("The district is building it"));
            AssertWhys(sim, building);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).CollegeStage, Is.EqualTo(1));
        }

        [Test]
        public void Open_StudentsAndGraduates()
        {
            Simulation sim = Town(DistrictBuildStatus.Open);
            SheetVm empty = Page(sim);
            Assert.That(Row(empty, "Studying now").Value, Is.EqualTo("0 of 60 places"));
            AssertWhys(sim, empty);

            Citizen[] some = Adults(sim, 5);
            Assert.That(some.Length, Is.EqualTo(5));
            for (int i = 0; i < 3; i++) { some[i].Education = SecondarySchoolRules.Level; some[i].CollegeLeft = i + 1; some[i].Subject = i == 2 ? ScholarSubject.Doctor : ScholarSubject.Engineer; }
            for (int i = 3; i < 5; i++) { some[i].Education = CollegeRules.Level; some[i].Subject = ScholarSubject.Teacher; }
            SheetVm vm = Page(sim);
            Assert.That(Row(vm, "Studying now").Value, Is.EqualTo("3 of 60 places"));
            Assert.That(Row(vm, "What they study").Value, Is.EqualTo("2 engineers · 1 doctor"));
            Assert.That(Row(vm, "Finish at the next close").Value, Is.EqualTo("1"));
            Assert.That(Row(vm, "In your town").Value, Is.EqualTo("2"));
            Assert.That(Row(vm, "Working outside the town").Value, Is.EqualTo("2"));
            Assert.That(vm.Lines.Last().Opens.Value.Kind, Is.EqualTo("Citizen"), "the students last, below the condition and the big repair");
            AssertWhys(sim, vm);

            SheetVm student = CitizenSheet.Build(ViewKit2.Context(sim), some[0].Id);
            Assert.That(student.Subtitle, Is.EqualTo("Studying at the college: engineer"));
            Assert.That(Row(student, "Work").Note, Is.EqualTo("Season 4 of 4 · earns nothing until they finish"));
            Assert.That(Row(student, "Work").Action, Is.Null, "no job is offered to a student");
            AssertWhys(sim, student);
            SheetVm graduate = CitizenSheet.Build(ViewKit2.Context(sim), some[3].Id);
            Assert.That(Row(graduate, "Schooling").Value, Is.EqualTo("Graduate: Teacher"));
            AssertWhys(sim, graduate);

            sim.State.Treasury.Condition[2] = Fixed.FromRatio(1, 10);
            SheetVm stopped = Page(sim);
            Assert.That(stopped.Lines[0].Banner && stopped.Subtitle == "Closed until Education is paid", Is.True);
            AssertWhys(sim, stopped);
        }

        [Test]
        public void TheRoll_TwentyAtATime()
        {
            Simulation sim = Town(DistrictBuildStatus.Open);
            Citizen model = Adults(sim, 1)[0];
            for (int i = 0; i < 45; i++)
            {
                long id = sim.State.Citizens.NextCitizenId++;
                var c = new Citizen { Id = id, Name = model.Name, BornSeason = model.BornSeason, HouseholdId = model.HouseholdId, Education = SecondarySchoolRules.Level, CollegeLeft = 1 + i % 4, Subject = ScholarSubject.Teacher, Health = Fixed.One };
                sim.State.Citizens.Citizens.Add(c);
            }
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = FieldSheets.ForTile(ctx, CollegeRules.Def(sim).Tile);
            Assert.That(vm.Lines.Count(l => l.WhyId >= CollegeSheet.Student && l.WhyKey == CollegeSheet.Why), Is.EqualTo(20));
            Assert.That(vm.Lines.Last().Label, Is.EqualTo("20 of 45 students"));
            ActionVm more = vm.Lines.Last().Wide;
            Assert.That(more.Label, Is.EqualTo("Show 20 more"));
            ctx.StudentsShown = CollegeSheet.ShownIn(more.Opens.Value.Arg);
            Assert.That(FieldSheets.ForTile(ctx, CollegeRules.Def(sim).Tile).Lines.Count(l => l.WhyId >= CollegeSheet.Student && l.WhyKey == CollegeSheet.Why), Is.EqualTo(40));
        }

        [Test]
        public void ItsPictures_AndWords()
        {
            var rows = MarkArtTests.Rows();
            foreach (string name in new[] { "village_college", "village_college_site", "place_college_plot" }) Assert.That(rows.ContainsKey(name), Is.True, name);
            Simulation sim = Town(DistrictBuildStatus.Open);
            Citizen g = Adults(sim, 1)[0];
            g.Education = CollegeRules.Level;
            foreach (ScholarSubject t in new[] { ScholarSubject.Teacher, ScholarSubject.Engineer, ScholarSubject.Doctor })
            {
                g.Subject = t;
                Assert.That(CollegeSheet.BoardNote(ViewKit2.Context(sim), g, 20_000_00), Does.StartWith("A").And.Contain("from the college").And.Contain("Asks 20,000 coins a season"));
            }
        }
    }
}
