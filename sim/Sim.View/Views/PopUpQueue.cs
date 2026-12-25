using System;
using System.Collections.Generic;

namespace Sim.View.Views
{
    /// <summary>What opens by itself, in the order it is shown.</summary>
    public enum PopUp
    {
        /// <summary>What your own answer came to: right after it.</summary>
        Outcome = 0,
        Away = 1,
        Report = 2,

        /// <summary>A card that needs an answer: a lease, a worker, an event, an offer.</summary>
        Card = 3,
    }

    /// <summary>
    /// Pop-ups that open by themselves wait here and are shown one at a time (ADR 0315): the season report, the away card, leases and workers' cards all came at once at a
    /// close and piled three deep. The host asks for the next only when nothing else is open; Dadi's letters come once this is empty. Each is built when its turn comes, so
    /// one answered or lapsed while it waited is skipped.
    /// </summary>
    public sealed class PopUpQueue
    {
        private readonly List<KeyValuePair<PopUp, Func<bool>>> _waiting = new List<KeyValuePair<PopUp, Func<bool>>>();

        public int Count { get { return _waiting.Count; } }

        /// <summary><paramref name="show"/> opens it and returns true, or false when it has nothing left to say.</summary>
        public void Add(PopUp kind, Func<bool> show)
        {
            if (kind == PopUp.Report || kind == PopUp.Away) _waiting.RemoveAll(w => w.Key == kind); // only the latest: an older one is in the books
            int at = _waiting.FindIndex(w => w.Key > kind);
            _waiting.Insert(at < 0 ? _waiting.Count : at, new KeyValuePair<PopUp, Func<bool>>(kind, show));
        }

        /// <summary>Shows the first that still has something to say; false when none has.</summary>
        public bool ShowNext()
        {
            while (_waiting.Count > 0)
            {
                Func<bool> show = _waiting[0].Value;
                _waiting.RemoveAt(0);
                if (show()) return true;
            }
            return false;
        }

        /// <summary>Another town was opened: its own cards will come.</summary>
        public void Clear() { _waiting.Clear(); }
    }
}
