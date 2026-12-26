using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The private clinic's screens (spec 043 §3.2, US-317, Preview 48).</summary>
    public class PrivateClinicViewTests
    {
        private static int Type(Simulation sim) { return sim.Config.Game.Businesses.IndexOfType("private_clinic"); }

        [Test]
        public void Research_ThreeFees_AndAPlanWithNoRunItYourself()
        {
            Simulation sim = Situations.PrivateClinic();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = BusinessResearchSheet.Build(ctx, Type(sim));
            Assert.That(vm.Lines.Count(l => l.Value != null && l.Value.EndsWith(" visits")), Is.EqualTo(3));
            SheetVm plan = BusinessPlanSheet.Build(ctx, Type(sim), true);
            Assert.That(plan.Lines.Single(l => l.Label == "Who runs it").Action, Is.Null);
            Assert.That(plan.Lines.Single(l => l.Label == "Who runs it").Value, Is.EqualTo("A hired doctor"));
            Assert.That(plan.Lines.Single(l => l.Label == "Patient fees").Note, Does.StartWith("about "));
        }

        [Test]
        public void TodayAndSettings()
        {
            Simulation sim = Situations.PrivateClinic();
            ViewContext ctx = ViewKit2.Context(sim);
            var b = sim.State.Businesses.Businesses.Last();
            SheetVm vm = BusinessSheet.Build(ctx, b.Id);
            Assert.That(vm.Lines.Select(l => l.Label ?? ""), Does.Contain("Patients").And.Contain("Stars").And.Contain("The public clinic"));
            Assert.That(vm.Lines.Select(l => l.Label ?? ""), Has.None.Contain("manager").IgnoreCase);
            Assert.That(vm.Tabs.Select(t => t.Id), Does.Not.Contain("tab:orders"));
            SheetVm settings = BusinessSheet.Build(ctx, b.Id, BusinessSheet.Settings);
            Assert.That(settings.Lines.Select(l => l.Label ?? ""), Has.None.Contain("manager").IgnoreCase, "a clinic needs its doctor");
            LineVm queue = vm.Lines.Single(l => l.Label == "The public clinic");
            Assert.That(queue.Note, Is.Null, "a queue is only shortened when there is one");
            Assert.That(settings.Lines.Count(l => l.Action != null && l.Action.Id.StartsWith("fee:")), Is.EqualTo(2), "the chosen fee has no button");
        }

        [Test]
        public void TheCardNamesTheQueueAndTheIncome()
        {
            Simulation sim = Situations.PrivateClinic();
            ViewContext ctx = ViewKit2.Context(sim);
            var b = sim.State.Businesses.Businesses.Last();
            Assert.That(sim.Execute(new CloseBusiness(ctx.Now, b.Id)).Accepted, Is.True);
            var c = new FoundBusiness(ctx.Now, "private_clinic", b.TileId, 1_000_000_00L, false);
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), c);
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("The public clinic today").And.Contain("Money for the doctor's first season"));
            Assert.That((card.Warning, card.Reassure), Is.EqualTo(("Ready in 2 days.", true)));
        }
    }
}
