using System;
using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>The loader's steps (spec 034 §3.2), in the order they run.</summary>
    public enum LoaderStep { Content, Save, CatchUp, Scene, Fade }

    /// <summary>
    /// The loader's bar (spec 034 §3.2, US-289): where the cart is on the road. Each step has its share: content 10%, the save 10%, the away catch-up
    /// 60% by game hours done, the scene 20% (80% when there is nothing to catch up). The cart only moves forward, and it is at the end at the fade.
    /// </summary>
    public sealed class LoaderBar
    {
        public const float ContentShare = 0.10f, SaveShare = 0.10f, CatchUpShare = 0.60f, SceneShare = 0.20f;

        private bool _catchUp = true;

        /// <summary>Where the cart is, 0 (the farm) to 1 (the city).</summary>
        public float Progress { get; private set; }

        public LoaderStep Step { get; private set; }

        /// <summary>There is nothing to catch up: its share goes to the scene.</summary>
        public void NoCatchUp() { _catchUp = false; }

        /// <summary>The bar <paramref name="done"/> (0–1) of the way through <paramref name="step"/>; it never goes back.</summary>
        public void Set(LoaderStep step, float done)
        {
            if (step < Step) return;
            Step = step;
            float k = Math.Max(0f, Math.Min(1f, done));
            float p;
            switch (step)
            {
                case LoaderStep.Content: p = ContentShare * k; break;
                case LoaderStep.Save: p = ContentShare + SaveShare * k; break;
                case LoaderStep.CatchUp: p = ContentShare + SaveShare + (_catchUp ? CatchUpShare * k : 0f); break;
                case LoaderStep.Scene:
                    float before = ContentShare + SaveShare + (_catchUp ? CatchUpShare : 0f);
                    p = before + (1f - before) * k;
                    break;
                default: p = 1f; break;
            }
            Progress = Math.Max(Progress, p);
        }

        /// <summary>The catch-up's share follows the game hours done.</summary>
        public void CatchingUp(long secondsDone, long secondsToDo) { Set(LoaderStep.CatchUp, secondsToDo <= 0 ? 1f : (float)secondsDone / secondsToDo); }
    }

    /// <summary>The loader's words (spec 034 §3.2): the step under the road, and a tip from the Codex under the title.</summary>
    public static class LoaderView
    {
        /// <summary>"Opening {town}…", "Catching up {hours} hours…" (minutes under 2 hours), "Building the valley…"; nothing at the fade.</summary>
        public static string Words(StringTable s, LoaderStep step, string town, long catchUpSeconds)
        {
            switch (step)
            {
                case LoaderStep.Content:
                case LoaderStep.Save: return s.Get("towns.opening", "town", town);
                case LoaderStep.CatchUp:
                    // Hours from 2 h; below that minutes, rounded up (a catch-up is always over a minute, so never "1 minutes").
                    return catchUpSeconds >= 2 * 3600
                        ? s.Get("loader.catchingUp", "hours", ((catchUpSeconds + 1800) / 3600).ToString())
                        : s.Get("loader.catchingUpMinutes", "minutes", ((catchUpSeconds + 59) / 60).ToString());
                case LoaderStep.Scene: return s.Get("loader.building");
                default: return "";
            }
        }

        /// <summary>The town the loader opens: its name from the slot's summary, else "Town {n}".</summary>
        public static string TownName(StringTable s, int slot, string name)
        {
            return string.IsNullOrEmpty(name) ? s.Get("towns.name", "n", slot.ToString(System.Globalization.CultureInfo.InvariantCulture)) : name;
        }

        /// <summary>The tips: each Codex card's first sentence, in the Codex's order. Without the Codex (an early content set), none.</summary>
        public static List<string> Tips(StringTable s, CodexDefs codex)
        {
            var tips = new List<string>();
            if (codex == null) return tips;
            foreach (CodexCardDef card in codex.Cards)
            {
                string text = s.Get("codex." + card.Id + ".text");
                if (string.IsNullOrEmpty(text) || text.StartsWith("⟦", StringComparison.Ordinal)) continue;
                tips.Add(FirstSentence(text));
            }
            return tips;
        }

        /// <summary>The text up to its first full stop, question or exclamation mark that ends a sentence.</summary>
        public static string FirstSentence(string text)
        {
            for (int i = 0; i < text.Length - 1; i++)
                if ((text[i] == '.' || text[i] == '?' || text[i] == '!') && text[i + 1] == ' ') return text.Substring(0, i + 1);
            return text;
        }
    }
}
