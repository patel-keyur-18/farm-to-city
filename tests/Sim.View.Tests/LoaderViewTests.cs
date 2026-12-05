using System.Collections.Generic;
using NUnit.Framework;
using Sim.Core;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 034 §3.2 (US-289): the loader's road-bar and its words.</summary>
    public class LoaderViewTests
    {
        // AC-9: the progress only rises, reaches 1 at the fade, and the words follow the steps.
        [Test]
        public void Progress()
        {
            var s = ViewKit.Strings();
            var bar = new LoaderBar();
            var seen = new List<float> { bar.Progress };
            void At(LoaderStep step, float done) { bar.Set(step, done); seen.Add(bar.Progress); }

            At(LoaderStep.Content, 0.5f);
            Assert.That(bar.Progress, Is.EqualTo(0.05f).Within(1e-6));
            At(LoaderStep.Content, 1f);
            At(LoaderStep.Save, 1f);
            Assert.That(bar.Progress, Is.EqualTo(0.20f).Within(1e-6));
            for (long h = 6; h <= 72; h += 6) { bar.CatchingUp(h * 3600, 72 * 3600); seen.Add(bar.Progress); }
            Assert.That(bar.Progress, Is.EqualTo(0.80f).Within(1e-6), "the catch-up's 60% by hours done");
            bar.CatchingUp(10 * 3600, 72 * 3600); seen.Add(bar.Progress); // a smaller reading within the same step never moves the cart back
            Assert.That(bar.Progress, Is.EqualTo(0.80f).Within(1e-6));
            At(LoaderStep.Save, 0f); // a late report of an earlier step never moves the cart back
            Assert.That(bar.Step, Is.EqualTo(LoaderStep.CatchUp));
            At(LoaderStep.Scene, 0.5f);
            Assert.That(bar.Progress, Is.EqualTo(0.90f).Within(1e-6));
            At(LoaderStep.Fade, 0f);
            Assert.That(bar.Progress, Is.EqualTo(1f), "at the end at the fade");
            for (int i = 1; i < seen.Count; i++) Assert.That(seen[i], Is.GreaterThanOrEqualTo(seen[i - 1]), "only rises (reading " + i + ")");

            var quick = new LoaderBar();
            quick.NoCatchUp();
            quick.Set(LoaderStep.Save, 1f);
            quick.Set(LoaderStep.CatchUp, 0f);
            Assert.That(quick.Progress, Is.EqualTo(0.20f).Within(1e-6));
            quick.Set(LoaderStep.Scene, 0.5f);
            Assert.That(quick.Progress, Is.EqualTo(0.60f).Within(1e-6), "nothing to catch up: the scene takes 80%");

            Assert.That(LoaderView.Words(s, LoaderStep.Content, "Neelgaon", 0), Is.EqualTo("Opening Neelgaon…"));
            Assert.That(LoaderView.Words(s, LoaderStep.Save, "Neelgaon", 0), Is.EqualTo("Opening Neelgaon…"));
            Assert.That(LoaderView.Words(s, LoaderStep.CatchUp, "Neelgaon", 31 * 3600 + 200), Is.EqualTo("Catching up 31 hours…"));
            Assert.That(LoaderView.Words(s, LoaderStep.CatchUp, "Neelgaon", 2 * 3600), Is.EqualTo("Catching up 2 hours…"));
            Assert.That(LoaderView.Words(s, LoaderStep.CatchUp, "Neelgaon", 2 * 3600 - 1), Is.EqualTo("Catching up 120 minutes…"));
            Assert.That(LoaderView.Words(s, LoaderStep.CatchUp, "Neelgaon", 61), Is.EqualTo("Catching up 2 minutes…"), "a catch-up is over a minute: never \"1 minutes\"");
            Assert.That(LoaderView.Words(s, LoaderStep.Scene, "Neelgaon", 0), Is.EqualTo("Building the valley…"));
            Assert.That(LoaderView.Words(s, LoaderStep.Fade, "Neelgaon", 0), Is.Empty);
            Assert.That(LoaderView.TownName(s, 2, null), Is.EqualTo("Town 2"));
        }

        // The tip line: one per Codex card, each its first sentence.
        [Test]
        public void Tips()
        {
            Simulation sim = ViewKit.NewGame();
            List<string> tips = LoaderView.Tips(ViewKit.Strings(), sim.Config.Game.Codex);
            Assert.That(tips.Count, Is.EqualTo(sim.Config.Game.Codex.Cards.Count));
            Assert.That(tips[0], Is.EqualTo("Each extra unit of an input adds less than the one before, and past a point it adds nothing."));
            foreach (string t in tips) Assert.That(t, Does.EndWith(".").Or.EndWith("?").Or.EndWith("!"), t);
            Assert.That(LoaderView.Tips(ViewKit.Strings(), null), Is.Empty);
        }
    }
}
