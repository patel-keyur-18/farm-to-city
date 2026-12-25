using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.People;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The hiring board as a list of open jobs (ADR 0317, Preview 61; Sprint 51, B5).</summary>
    public class OpenJobsTests
    {
        private static IEnumerable<string> Towns()
        {
            return typeof(Situations).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.ReturnType == typeof(Simulation) && m.GetParameters().All(p => p.IsOptional)).Select(m => m.Name);
        }

        private static Simulation Town(string name)
        {
            MethodInfo m = typeof(Situations).GetMethod(name);
            return (Simulation)m.Invoke(null, m.GetParameters().Select(p => p.DefaultValue).ToArray());
        }

        private static List<long> Jobs(SheetVm vm) { return vm.Lines.Where(l => l.Action != null).Select(l => l.Action.Opens.Value.Id).ToList(); }

        // Every place that can take a hire is one row and no other is; a filled job, or a company whose drivers come by themselves, never; no two rows read alike; each opens its page.
        [TestCaseSource(nameof(Towns))]
        public void EachOpenJobOnce(string town)
        {
            Simulation sim = Town(town);
            if (sim.State.People == null) return;
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = HiringBoard.OpenJobs(ctx);
            List<long> listed = Jobs(vm);
            Assert.That(vm.Tabs, Is.Null);
            Assert.That(listed, Is.Unique);
            Assert.That(vm.Lines.Where(l => l.Action != null).Select(l => l.Label), Is.Unique, "the place is named, so two shopkeepers can be told apart");
            foreach (long place in HiringBoard.Places(sim))
            {
                Business b = place > 0 && !Sim.Core.Equipment.OperatorRules.IsPlace(place) ? sim.State.Businesses.Find(place) : null;
                bool open = place == 0 || place == -1 || (HiringRules.BusinessPlace(sim, place) == RejectReason.None && (b == null || !BusinessRules.TypeOf(sim, b).Headless));
                Assert.That(listed.Contains(place), Is.EqualTo(open), HiringBoard.Role(ctx, place) + " " + place);
                SheetVm page = HiringBoard.Build(ctx, place);
                Assert.That(page.Tabs, Is.Null, "a job's page has no tabs");
                Assert.That(page.Lines, Is.Not.Empty);
            }
            Assert.That(vm.Lines.Any(l => l.Label == "Every job in your businesses is filled."), Is.EqualTo(!vm.Lines.Any(l => l.Label == "People are asking" || l.Label == "Closed until you hire someone")));
        }

        // Asked for: it moves to the top, with how many and Choose. Word out with nobody yet: how long it lasts.
        [Test]
        public void AskedForComesFirst()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Execute(new PostJob(sim.State.Clock.SimTime, 0, false)).Accepted, Is.True);
            sim.State.People.Applicants.RemoveAll(a => a.Place == 0);
            LineVm hand = HiringBoard.OpenJobs(ViewKit2.Context(sim)).Lines.Single(l => l.Label == "Farm hand");
            Assert.That((hand.Action.Label, hand.Note), Is.EqualTo(("See", "Word is out for 4 d more")));

            sim.State.People.Applicants.Add(new Applicant { Id = 990001, Place = 0 });
            sim.State.People.Applicants.Add(new Applicant { Id = 990002, Place = 0 });
            List<LineVm> lines = HiringBoard.OpenJobs(ViewKit2.Context(sim)).Lines;
            Assert.That(lines[0].Label, Is.EqualTo("People are asking"));
            hand = lines.Single(l => l.Label == "Farm hand");
            Assert.That((hand.Action.Label, hand.Note), Is.EqualTo(("Choose", "2 people are asking")));
            Assert.That(lines.IndexOf(hand), Is.LessThan(lines.FindIndex(l => l.IsHeader && l.Label != "People are asking")));
        }

        // Two branches of one shop, both with nobody: told apart by number.
        [Test]
        public void BranchesAreNumbered()
        {
            Simulation sim = Situations.Council();
            Business first = sim.State.Businesses.Businesses.First(b => b.Status == BusinessStatus.Open && !BusinessRules.TypeOf(sim, b).Headless);
            sim.State.Businesses.Businesses.Add(new Business { Id = 990003, Type = first.Type, Status = BusinessStatus.Open, Worker = WorkerKind.None });
            LineVm row = HiringBoard.OpenJobs(ViewKit2.Context(sim)).Lines.Single(l => l.Action != null && l.Action.Opens.Value.Id == 990003);
            Assert.That(row.Label, Does.EndWith(" 2"));
        }

        // The People sheet's two ways in open the list; a business's own Hire still opens its job's page.
        [Test]
        public void WaysIn()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            ActionVm button = PeopleSheet.Build(ctx).Lines.First(l => l.Buttons != null).Buttons.Single(b => b.Id == "word");
            Assert.That(button.Opens.Value.Kind, Is.EqualTo(HiringBoard.ListKind));
            foreach (LineVm l in HiringBoard.OpenJobs(ctx).Lines.Where(l => l.Action != null)) Assert.That(l.Action.Opens.Value.Kind, Is.EqualTo("Word"));
        }
    }
}
