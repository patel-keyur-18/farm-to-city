using System.Collections.Generic;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>One pop-up at a time (ADR 0315; Sprint 51, A1).</summary>
    public class OnePopUpTests
    {
        private readonly List<string> _shown = new List<string>();

        [SetUp]
        public void Clean() { _shown.Clear(); }

        private System.Func<bool> Show(string name, bool stands = true) { return () => { if (stands) _shown.Add(name); return stands; }; }

        // At a close everything is raised at once, in any order: one is shown each time, the away card, the report, then the cards in the order they came.
        [Test]
        public void OneAtATimeInOrder()
        {
            var q = new PopUpQueue();
            q.Add(PopUp.Card, Show("lease"));
            q.Add(PopUp.Report, Show("report"));
            q.Add(PopUp.Card, Show("raise"));
            q.Add(PopUp.Away, Show("away"));
            Assert.That(q.ShowNext(), Is.True);
            Assert.That(_shown, Is.EqualTo(new[] { "away" }), "one, not all");
            q.Add(PopUp.Outcome, Show("outcome")); // what an answer came to goes before the rest
            while (q.ShowNext()) { }
            Assert.That(_shown, Is.EqualTo(new[] { "away", "outcome", "report", "lease", "raise" }));
            Assert.That(q.Count, Is.EqualTo(0));
        }

        // A card answered or lapsed while it waited is passed over, never an empty card and never a gap.
        [Test]
        public void LapsedIsSkipped()
        {
            var q = new PopUpQueue();
            q.Add(PopUp.Card, Show("lapsed", stands: false));
            q.Add(PopUp.Card, Show("raise"));
            Assert.That(q.ShowNext(), Is.True);
            Assert.That(_shown, Is.EqualTo(new[] { "raise" }));
            Assert.That(q.ShowNext(), Is.False);
        }

        // Two closes with the first report still waiting: only the latest opens. A card raised by a card being shown waits its turn.
        [Test]
        public void LatestReportAndNested()
        {
            var q = new PopUpQueue();
            q.Add(PopUp.Report, Show("summer"));
            q.Add(PopUp.Report, () => { _shown.Add("monsoon"); q.Add(PopUp.Card, Show("lease")); return true; });
            q.ShowNext();
            Assert.That(_shown, Is.EqualTo(new[] { "monsoon" }));
            q.ShowNext();
            Assert.That(_shown, Is.EqualTo(new[] { "monsoon", "lease" }));
        }
    }
}
