using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Motion;
using Game.Presentation.Ui;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.People;
using Sim.View.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation
{
    /// <summary>
    /// Dadi's letter, the first session and the Hamlet (spec 009, ADR 0045): the host side of <see cref="Guide"/>. After every
    /// batch of events the guide sends the steps that are done; a due page opens when nothing else is on screen; the nudge pill
    /// and the arrow show the current step; the Hamlet's unlock warms the map and drops a banner before its page.
    /// </summary>
    public sealed partial class GameRoot
    {
        private Guide _guide = new Guide();
        private bool _letterOpen, _celebrating;
        private VisualElement _nudge;
        private Label _nudgeText;
        private NudgeVm _nudgeVm;
        private int _nudgeLine;
        private float _nudgeShownAt, _storeBouncedAt;

        /// <summary>After <see cref="HandleEvents"/>: observe, send the finished steps, then the letter and the pill.</summary>
        private void GuideAfter(List<SimEvent> events)
        {
            if (Sim.State.Guidance == null) return;
            _guide.Observe(Sim, events);
            foreach (Command c in _guide.StepCommands(Sim, Sim.State.Clock.SimTime)) Sim.Execute(c);
            CodexAfter(events); // spec 018 §3.3: after the result, never in the first session
            AdvisorAfter(events); // §3.4: the season report's line and the alerts' (never in the first session)
            int lines = _playLog.Lines.Count;
            _playLog.Guidance(WallNow(), Sim.State.Clock.SimTime, Sim.State.Guidance, Sim.Config.Game.Onboarding);
            if (_playLog.Lines.Count != lines) WritePlayLog();
            foreach (SimEvent e in events)
                if (e is EraUnlocked u) Celebrate(_strings.Get(u.EraId + ".banner"), _strings.Get(u.EraId + ".bannerSub"));
                else if (e is TitleGiven title) Celebrate(TitleSheet.BannerTitle(_ctx, title), TitleSheet.BannerText(_ctx, title)); // spec 053 §3.4
            // Next tick: cards and the away card queued this tick go first, and the page waits for them (spec 009 §3.1).
            _safeRoot.schedule.Execute(MaybeOpenLetter);
            UpdateNudge();
        }

        private void MaybeOpenLetter()
        {
            if (PopUpBusy || _popUps.Count > 0) return; // letters come last, once every card has had its turn (ADR 0315); the naming card comes before Dadi's letter (spec 034 §3.1)
            if (MaybeOpenPolitics()) return; // a scandal's newspaper or a poll's count, at your first live moment after the close (spec 041 §3.3, §3.9)
            if (MaybeOpenScholarship()) return; // a graduate back, or the season's scholarship card (spec 043 §3.7)
            if (FamilyRules.Unnamed(Sim) != null) { AskChildName(); return; } // a newborn's card first (spec 035 §3.5), also after the away card
            if (FamilyRules.PendingMatch(Sim) != null) { AskChildMatch(); return; } // then a grown child's match (§3.6)
            string id = _guide.Next(Sim);
            if (id != null) ShowLetter(id, reading: false);
            else MaybeMatchLetter(); // spec 035 §3.2: Dadi's match once the guide has nothing due
        }

        /// <summary>The last politics card opened by itself (a scandal's or a count's key), so closing it doesn't open it again; a new one does.</summary>
        private string _politicsKey = "";

        /// <summary>Opens the unseen scandal's newspaper, else the waiting count, once each: after the away card and at a load until seen (spec 041 §3.3, §3.9; the owner's pick, 2026-12-19).</summary>
        private bool MaybeOpenPolitics()
        {
            if (!global::Sim.Core.Town.ElectionRules.On(Sim)) return false;
            global::Sim.Core.Town.PoliticsState p = global::Sim.Core.Town.ElectionRules.State(Sim);
            string key = p.ScandalUnseen ? "s" + p.TermScandals + ":" + p.ScandalScore : p.Pending != null ? "c" + p.Pending.Close : null;
            if (key == null || key == _politicsKey) return false;
            _politicsKey = key;
            OpenSheet(new SheetRequest(p.ScandalUnseen ? ConflictSheet.Kind : ElectionSheet.Kind, 0));
            return true;
        }

        /// <summary>Scholarship cards already opened by themselves (a return by citizen, an offer by season), so closing one doesn't open it again.</summary>
        private readonly System.Collections.Generic.HashSet<string> _scholarShown = new System.Collections.Generic.HashSet<string>();

        /// <summary>Opens a graduate's return card, else the season's scholarship card, once each (also at a load until answered).</summary>
        private bool MaybeOpenScholarship()
        {
            if (!global::Sim.Core.Town.ScholarshipRules.On(Sim)) return false;
            foreach (global::Sim.Core.Town.Scholarship x in Sim.State.Citizens.Scholars)
                if (!x.Answered && x.BondLeft > 0 && ScholarSheet.Back(_ctx, x.CitizenId) != null && global::Sim.Core.Town.ScholarshipRules.PostBusiness(Sim, x.Subject) != null
                    && _scholarShown.Add("back:" + x.CitizenId))
                {
                    OpenSheet(new SheetRequest(ScholarSheet.BackKind, x.CitizenId));
                    return true;
                }
            var offers = global::Sim.Core.Town.ScholarshipRules.Offers(Sim);
            if (offers.Count == 0 || !_scholarShown.Add("offer:" + Sim.Period)) return false;
            OpenSheet(new SheetRequest(ScholarSheet.Kind, 0));
            return true;
        }

        private void ShowLetter(string chapterId, bool reading)
        {
            LetterVm vm = Letter.Page(_ctx, chapterId, reading, Info(), NotifyAsked);
            _letterOpen = true;
            UpdateNudge();
            _sheet.Letter(vm, button =>
            {
                _letterOpen = false;
                if (!reading) OnLetterButton(vm, button);
                else if (button == LetterIds.ShowMe) ShowMe(vm);
                UpdateNudge();
            });
        }

        private void OnLetterButton(LetterVm vm, string button)
        {
            long t = Sim.State.Clock.SimTime;
            if (button == LetterIds.Skip) foreach (Command c in _guide.Skip(vm.ChapterId, t)) Sim.Execute(c);
            else Sim.Execute(_guide.Close(vm.ChapterId, t));
            if (button == LetterIds.Yes || button == LetterIds.NotNow) NotifyAsked = NotifyAsked + 1;
            if (button == LetterIds.Yes) EnableNotifications();
            AfterCommands();
            if (button == LetterIds.ShowMe) ShowMe(vm);
        }

        private void ShowMe(LetterVm vm)
        {
            if (!vm.ShowMe.HasValue) return;
            SheetRequest r = vm.ShowMe.Value;
            if (r.Kind == "Tile") _selected = new Hit(HitKind.Tile, r.Id);
            if (r.Kind == "Bed") _selected = new Hit(HitKind.Bed, r.Id);
            if (_selected.Kind != HitKind.None) _map.Select(_selected, _mapVm);
            OpenSheet(r);
        }

        // ---- the nudge pill and the arrow (ADR 0045 §1) ----

        private void UpdateNudge()
        {
            NudgeVm vm = Sim.State.Guidance == null || _letterOpen ? null : _guide.Nudge(_ctx);
            bool show = vm != null && !_sheet.IsOpen && !_sheet.OverlayOpen && _placeBar == null;
            _map.Guide(vm == null || _letterOpen ? Hit.None : HitOf(vm.Highlight));
            if (_nudge == null) BuildNudge();
            if (!show)
            {
                _nudge.style.display = DisplayStyle.None;
                _nudgeVm = null;
                return;
            }
            bool fresh = _nudgeVm == null || _nudgeVm.Lines.Count != vm.Lines.Count || _nudgeVm.Lines[0] != vm.Lines[0];
            _nudgeVm = vm;
            if (fresh) { _nudgeLine = 0; _nudgeShownAt = Time.unscaledTime; }
            else if (vm.Lines.Count > 1 && Time.unscaledTime - _nudgeShownAt >= 6f) { _nudgeLine = (_nudgeLine + 1) % vm.Lines.Count; _nudgeShownAt = Time.unscaledTime; }
            _nudgeText.text = SheetPresenter.NoOrphan(vm.Lines[_nudgeLine]);
            float room = _hud.CentreRoom(_safeRoot); // large text: it wraps between Collect all and the round buttons (US-327)
            if (room > 0) _nudge.style.maxWidth = room;
            if (_nudge.style.display != DisplayStyle.Flex)
            {
                _nudge.style.display = DisplayStyle.Flex;
                _nudge.style.translate = new Translate(0, 60);
                _tweens.Run(_nudge, 0.3f, Ease.OutBack, k => _nudge.style.translate = new Translate(0, 60 * (1f - k)));
            }
            if (vm.Highlight == "store" && Time.unscaledTime - _storeBouncedAt > 2f) { _storeBouncedAt = Time.unscaledTime; _hud.BounceStore(); }
        }

        private void BuildNudge()
        {
            _nudge = UiKit.Pill();
            _nudge.name = "Nudge";
            _nudge.style.alignSelf = Align.Center;
            _nudge.style.backgroundColor = UiKit.C("nudge");
            UiKit.Border(_nudge, 3, UiKit.Gold);
            UiKit.Padding(_nudge, 12, 30);
            _nudgeText = UiKit.Text("", 32, UiKit.Ink, UiKit.BodyBold);
            _nudgeText.style.whiteSpace = WhiteSpace.Normal;
            _nudgeText.style.unityTextAlign = TextAnchor.MiddleCenter;
            _nudgeText.style.flexShrink = 1;
            _nudge.Add(_nudgeText);
            _nudge.RegisterCallback<ClickEvent>(_ => OnNudgeTap());
            _nudge.style.display = DisplayStyle.None;
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.position = Position.Absolute;
            // Bottom centre, between Collect all and People / Menu: never over the HUD's cards or the arrow above a target.
            row.style.left = 0; row.style.right = 0; row.style.bottom = 40;
            row.style.alignItems = Align.Center;
            row.Add(_nudge);
            _safeRoot.Add(row);
        }

        private void OnNudgeTap()
        {
            if (_nudgeVm == null) return;
            SheetRequest? open = _nudgeVm.Opens[_nudgeLine];
            if (open.HasValue)
            {
                if (open.Value.Kind == "Tile") { _selected = new Hit(HitKind.Tile, open.Value.Id); _map.Select(_selected, _mapVm); }
                OpenSheet(open.Value);
                return;
            }
            Hit h = HitOf(_nudgeVm.Highlight);
            if (h.Kind != HitKind.None) { _map.Bounce(h); _input.Reveal(_map.WorldOf(h)); }
            else if (_nudgeVm.Highlight == "store") _hud.BounceStore();
        }

        private static Hit HitOf(string highlight)
        {
            if (highlight == null) return Hit.None;
            if (highlight == "hut") return new Hit(HitKind.Hut, 0);
            if (highlight.StartsWith("bed:")) return new Hit(HitKind.Bed, long.Parse(highlight.Substring(4)));
            if (highlight.StartsWith("tile:")) return new Hit(HitKind.Tile, long.Parse(highlight.Substring(5)));
            return Hit.None;
        }

        // ---- the Hamlet (spec 009 §3.6) ----

        /// <summary>The map's light warms and a banner drops in; the hamlet page opens after it.</summary>
        private void Celebrate(string title, string text)
        {
            _celebrating = true;
            _sounds.Harvest();
            Haptic();
            var warm = new VisualElement { pickingMode = PickingMode.Ignore, name = "HamletWarm" };
            warm.style.position = Position.Absolute;
            warm.style.left = 0; warm.style.right = 0; warm.style.top = 0; warm.style.bottom = 0;
            warm.style.backgroundColor = UiKit.WithAlpha(UiKit.C("warmGlow"), 0f);
            _safeRoot.parent.Insert(0, warm);
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.position = Position.Absolute;
            row.style.left = 0; row.style.right = 0; row.style.top = 120;
            row.style.alignItems = Align.Center;
            VisualElement banner = UiKit.Panel(26);
            banner.name = "HamletBanner";
            banner.style.backgroundColor = UiKit.WoodBar;
            UiKit.Border(banner, 5, UiKit.Gold);
            UiKit.Padding(banner, 18, 48);
            Label head = UiKit.Heading1(title, 64, UiKit.Gold);
            head.style.unityTextAlign = TextAnchor.MiddleCenter;
            banner.Add(head);
            Label sub = UiKit.Text(text, 32, UiKit.Cream, UiKit.Body);
            sub.style.unityTextAlign = TextAnchor.MiddleCenter;
            banner.Add(sub);
            row.Add(banner);
            _safeRoot.Add(row);
            banner.style.translate = new Translate(0, -400);
            _tweens.Run(warm, 1.2f, Ease.OutCubic, k => warm.style.backgroundColor = UiKit.WithAlpha(UiKit.C("warmGlow"), 0.28f * k));
            _tweens.Run(banner, 0.6f, Ease.OutBack, k => banner.style.translate = new Translate(0, -400 * (1f - k)), () =>
                _tweens.Run(banner, 3.2f, Ease.Linear, _ => { }, () =>
                    _tweens.Run(row, 0.5f, Ease.InCubic, k =>
                    {
                        row.style.opacity = 1f - k;
                        warm.style.backgroundColor = UiKit.WithAlpha(UiKit.C("warmGlow"), 0.28f * (1f - k));
                    }, () =>
                    {
                        row.RemoveFromHierarchy();
                        warm.RemoveFromHierarchy();
                        _celebrating = false;
                        if (_heldToast != null) { Toast(_heldToast); _heldToast = null; }
                        MaybeOpenLetter();
                    })));
        }
    }
}
