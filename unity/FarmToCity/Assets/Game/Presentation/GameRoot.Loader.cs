using System;
using System.Collections;
using System.Collections.Generic;
using Game.Presentation.Ui;
using Game.Services;
using Sim.Core.Commands;
using Sim.Core.Saves;
using Sim.View.Views;
using UnityEngine;

namespace Game.Presentation
{
    /// <summary>
    /// The loader (spec 034 §3.2, US-289): it covers the boot, a town switch, a second town and loading a backup. The away catch-up runs behind it in
    /// slices of <c>awaySliceHours</c>, one slice a frame, as one away period (<see cref="AwayCatchUp"/>); the game's own Update waits meanwhile.
    /// </summary>
    public sealed partial class GameRoot
    {
        /// <summary>True while the loader runs the town: Update waits, and the map takes no touch.</summary>
        private bool _booting;

        private LoaderScreen _loader;

        /// <summary>The catch-up in progress behind the loader, or null.</summary>
        private AwayCatchUp _catchUp;

        /// <summary>A clock toast from behind the loader, shown once the scene is up.</summary>
        private string _loaderToast;

        private LoaderScreen ShowLoader(string town)
        {
            List<string> tips = _config?.Game?.Codex != null ? LoaderView.Tips(_strings, _config.Game.Codex) : new List<string>();
            return LoaderScreen.Show(_ui.Loader, _strings.Get("loader.title"), Opening(town), tips, ReducedMotion);
        }

        private string Opening(string town) { return LoaderView.Words(_strings, LoaderStep.Content, town, 0); }

        /// <summary>The town's name before it is read: from its slot's <c>summary.json</c>, else "Town {n}".</summary>
        private string SummaryName(int slot)
        {
            TownSummary s = SaveService.SlotHasTown(SavesFolder, slot) ? SavesFor(slot).ReadSummary() : null;
            return LoaderView.TownName(_strings, slot, s?.Name);
        }

        /// <summary>
        /// The loader over a change of town (spec 031's veil, now the loader): shown first, the work on the next frame, then the new town's catch-up in
        /// slices, its events and the fade.
        /// </summary>
        private void WithLoader(string town, Action work)
        {
            if (_booting) return;
            _loader = ShowLoader(town);
            _booting = true;
            _input.enabled = false;
            StartCoroutine(LoaderOver(work));
        }

        private IEnumerator LoaderOver(Action work)
        {
            yield return null; // the loader on screen before the frame stalls
            _loader.Bar.Set(LoaderStep.Content, 1f);
            try { work(); }
            catch (Exception e) { Debug.LogError("Opening the town failed: " + e); }
            _loader.Words(Opening(SettingsSheet.TownName(_ctx, _slot)));
            _loader.Bar.Set(LoaderStep.Save, 1f);
            yield return null;
            yield return CatchUpBehind(_loader);
            yield return EndLoader();
        }

        /// <summary>
        /// The away catch-up behind the loader, as the next Sync would do it (spec 034 §3.2): the clock aligned first (quietly), a clock that waits honoured,
        /// then the advance in slices, one a frame. Nothing to do: the bar gives its share to the scene. A town that asks which business to keep, or is not
        /// named yet, catches up after the answer as before (the answer counts with the away hours; the town is named first).
        /// </summary>
        private IEnumerator CatchUpBehind(LoaderScreen loader)
        {
            if (_choosing || _naming) { loader.Bar.NoCatchUp(); yield break; }
            if (_alignPending) { _alignPending = false; AlignClock(quiet: true); }
            long now = WallNow();
            if (_holdUntil > 0)
            {
                if (now < _holdUntil) { loader.Bar.NoCatchUp(); yield break; } // the game clock is ahead of the phone's: Update waits for it
                Sim.State.Clock.Reanchor(_holdUntil);
                _holdUntil = 0;
            }
            _catchUp = AwayCatchUp.Begin(Sim, now);
            if (_catchUp == null) { loader.Bar.NoCatchUp(); yield break; }
            loader.Words(LoaderView.Words(_strings, LoaderStep.CatchUp, null, _catchUp.SecondsToDo));
            loader.Bar.CatchingUp(0, _catchUp.SecondsToDo);
            long slice = _savesDefs.Save.AwaySliceHours * 3600L;
            while (!_catchUp.Finished && !_catchUp.Done)
            {
                yield return null;
                if (_catchUp.Finished) break; // finished at once when the app went to the background
                _catchUp.Step(slice);
                loader.Bar.CatchingUp(_catchUp.SecondsDone, _catchUp.SecondsToDo);
            }
            _catchUp.Finish();
            _catchUp = null;
            _lastSyncWall = now;
        }

        /// <summary>The scene's share: the events from behind the loader (the away card), a clock toast, then at least the loader's minimum time and the fade.</summary>
        private IEnumerator EndLoader()
        {
            _loader.Words(LoaderView.Words(_strings, LoaderStep.Scene, null, 0));
            _loader.Bar.Set(LoaderStep.Scene, 0.5f);
            AfterCommands();
            if (_loaderToast != null) { Toast(_loaderToast); _loaderToast = null; }
            _loader.Bar.Set(LoaderStep.Scene, 1f);
            float wait = _loader.StillToShow;
            if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
            _loader.FadeOut();
            _loader = null;
            _booting = false;
            _input.enabled = true;
        }
    }
}
