using NUnit.Framework;
using Sim.Core;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-299 (F21.4): the Crime overlay's key says what is true before the town's first reading.</summary>
    public class OverlayKeyTests
    {
        // AC-d: before the first close's reading, the key, the chooser line and the card say it is read at the first close (the Town life update shipped in Phase 3); after it, the live key.
        [Test]
        public void CrimeBeforeFirstReading()
        {
            Simulation sim = Situations.Township();
            sim.State.Township.TownLife = new TownLifeState(); // not read yet
            ViewContext ctx = ViewKit2.Context(sim);
            OverlayVm vm = OverlayView.Build(ctx, OverlayKind.Crime);
            Assert.That(vm.Note, Does.Contain("Read at the first close"));
            Assert.That(vm.Note, Does.Not.Contain("Town life update"));
            Assert.That(OverlayView.Card(ctx, OverlayKind.Crime, 0).Value, Is.EqualTo("Read at the first close"));
            string sub = OverlayView.Choices(ctx).Find(c => c.Kind == OverlayKind.Crime).Sub;
            Assert.That(sub, Is.EqualTo("read at the first close"));

            TownLifeRules.AtClose(sim);
            vm = OverlayView.Build(ctx, OverlayKind.Crime);
            Assert.That(vm.Note, Does.Not.Contain("first close"), "once read, the live key");
        }
    }
}
