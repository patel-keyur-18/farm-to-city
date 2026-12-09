using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-299 (F21.4): a story, a milestone and a Codex toast queued at one season change are never on screen together.</summary>
    public class PopupQueueTests
    {
        // AC-a: the presenter's tick, three toasts waiting at once, in every order the owner's town could raise them.
        [TestCase(0, 1, 2)]
        [TestCase(2, 1, 0)]
        [TestCase(1, 2, 0)]
        public void OneAtATime(int a, int b, int c)
        {
            var showing = new bool[3];
            var pending = new[] { 1, 1, 1 };
            var order = new System.Collections.Generic.List<ToastKind>();
            int[] rank = { a, b, c };
            for (int tick = 0; tick < 40; tick++)
            {
                if (tick % 5 == 4) for (int k = 0; k < 3; k++) showing[k] = false; // a toast's own time is up
                foreach (int k in rank) // the presenter's three timers fire in some order each half second
                {
                    if (pending[k] == 0 || !ToastQueue.MayShow((ToastKind)k, showing[0], showing[1], showing[2], pending[0], pending[1])) continue;
                    pending[k]--;
                    showing[k] = true;
                    order.Add((ToastKind)k);
                }
                int on = (showing[0] ? 1 : 0) + (showing[1] ? 1 : 0) + (showing[2] ? 1 : 0);
                Assert.That(on, Is.LessThanOrEqualTo(1), "two toasts on screen at tick " + tick);
            }
            Assert.That(order, Is.EqualTo(new[] { ToastKind.Milestone, ToastKind.Codex, ToastKind.Story }), "all three shown, in turn");
        }
    }
}
