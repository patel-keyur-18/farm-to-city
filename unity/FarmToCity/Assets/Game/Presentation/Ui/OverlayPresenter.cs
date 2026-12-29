using System;
using System.Collections.Generic;
using Game.Presentation.Map;
using Sim.View.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Ui
{
    /// <summary>
    /// The overlays' interface (US-153, spec 024 §3.8, as the owner approved it in Preview 6): the chooser beside the Overlays button, the key at
    /// the bottom, and the small card a tap opens. It draws view-models and knows no rules; the map's tint is <see cref="MapPresenter.ShowOverlay"/>.
    /// </summary>
    public sealed class OverlayPresenter
    {
        private readonly VisualElement _root;
        private VisualElement _chooser, _key, _card;

        /// <summary>The key's left edge: past Collect all (about 32 in, at least 380 wide, so it ends near 413), before the round buttons.</summary>
        public const float KeyLeft = 425f;

        public Action<OverlayKind> OnPick { get; set; }
        public Action OnOpenAcre { get; set; }
        public Action<string, long> OnWhy { get; set; }

        public OverlayPresenter(VisualElement root) { _root = root; }

        public bool ChooserOpen { get { return _chooser != null; } }
        public bool CardOpen { get { return _card != null; } }

        // ---- the chooser: five choices, one at a time ----

        public void ShowChooser(List<OverlayChoiceVm> choices)
        {
            HideChooser();
            _chooser = UiKit.Panel(30);
            _chooser.name = "OverlayChooser";
            UiKit.Padding(_chooser, 4, 16);
            _chooser.style.position = Position.Absolute;
            _chooser.style.right = 196; _chooser.style.bottom = 196;
            // Two columns once there are six: one column runs off the top at 125% text (ADR 0233).
            bool two = choices.Count > 5;
            _chooser.style.width = two ? 1280 : 640;
            if (two) { _chooser.style.flexDirection = FlexDirection.Row; _chooser.style.flexWrap = Wrap.Wrap; _chooser.style.justifyContent = Justify.SpaceBetween; }
            foreach (OverlayChoiceVm c in choices)
            {
                OverlayChoiceVm choice = c;
                VisualElement row = new VisualElement { name = "overlay:" + c.Kind };
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.style.marginTop = 6;
                if (two) row.style.width = 600;
                row.style.backgroundColor = UiKit.Sand;
                UiKit.Radius(row, 26);
                UiKit.Border(row, 4, UiKit.SandDark);
                row.style.borderBottomWidth = 8;
                UiKit.Padding(row, 2, 14);
                VisualElement swatch = new VisualElement { pickingMode = PickingMode.Ignore };
                swatch.style.width = 46; swatch.style.height = 46; swatch.style.flexShrink = 0;
                swatch.style.backgroundColor = OverlayColours.Step(c.Kind, c.Kind == OverlayKind.LandUse ? 4 : c.Kind == OverlayKind.Traffic ? 1 : 2, !c.Muted); // land use: violet, not the land value's amber
                UiKit.Radius(swatch, 14);
                UiKit.Border(swatch, 3, UiKit.C("swatchEdge"));
                row.Add(swatch);
                var words = new VisualElement { pickingMode = PickingMode.Ignore };
                words.style.marginLeft = 18; words.style.flexShrink = 1;
                Label name = UiKit.Text(c.Name, 34, UiKit.Ink, UiKit.Heading);
                Label sub = UiKit.Text(c.Sub, 22, UiKit.Ink, UiKit.Body); // ink on sand 6.98:1 (wood was 4.05:1, spec 033 §3.7 gap 5)
                sub.style.whiteSpace = WhiteSpace.NoWrap;
                words.Add(name); words.Add(sub);
                row.Add(words);
                if (c.Muted) UiKit.Locked(row, name, sub, null); // a layer not open yet: the locked tiles' look, its reason readable (gap 5)
                row.RegisterCallback<ClickEvent>(_ => { if (OnPick != null) OnPick(choice.Kind); });
                _chooser.Add(row);
            }
            _root.Add(_chooser);
        }

        public void HideChooser()
        {
            if (_chooser == null) return;
            _chooser.RemoveFromHierarchy();
            _chooser = null;
        }

        // ---- the key: one hue in five steps, with the numbers ----

        public void ShowKey(OverlayVm vm)
        {
            HideKey();
            _key = new VisualElement { name = "OverlayKey", pickingMode = PickingMode.Ignore };
            _key.style.position = Position.Absolute;
            // Anchored left, just past Collect all, so it ends before the round buttons (spec 033 §3.7 gap 6: centred, it covered Businesses).
            _key.style.left = KeyLeft; _key.style.bottom = 28;
            _key.style.alignItems = Align.FlexStart;
            VisualElement panel = UiKit.Panel(28);
            panel.pickingMode = PickingMode.Ignore;
            UiKit.Padding(panel, 14, 24);
            panel.Add(UiKit.Heading1(vm.Title, 38));
            if (vm.Labels.Count > 0)
            {
                var steps = new VisualElement { pickingMode = PickingMode.Ignore };
                steps.style.flexDirection = FlexDirection.Row;
                steps.style.marginTop = 6;
                for (int i = 0; i < vm.Labels.Count; i++)
                {
                    var col = new VisualElement { pickingMode = PickingMode.Ignore };
                    col.style.width = 150;
                    var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                    bar.style.height = 34;
                    bar.style.backgroundColor = OverlayColours.Step(vm.Kind, i, vm.Labels.Count > 0);
                    UiKit.Border(bar, 2, UiKit.Shade);
                    bar.style.borderLeftWidth = i == 0 ? 2 : 0;
                    col.Add(bar);
                    Label l = UiKit.Text(vm.Labels[i], 26, UiKit.Ink, UiKit.Body);
                    l.style.unityTextAlign = TextAnchor.UpperCenter;
                    l.style.whiteSpace = WhiteSpace.NoWrap;
                    col.Add(l);
                    steps.Add(col);
                }
                panel.Add(steps);
            }
            Label note = UiKit.Text(vm.Note, 26, UiKit.Wood, UiKit.Body);
            note.style.whiteSpace = WhiteSpace.Normal;
            note.style.maxWidth = 750;
            note.style.marginTop = 4;
            panel.Add(note);
            _key.Add(panel);
            _root.Add(_key);
        }

        public void HideKey()
        {
            if (_key == null) return;
            _key.RemoveFromHierarchy();
            _key = null;
        }

        // ---- the tap card: the acre's number, a ? for its Why?, Open the acre ----

        /// <summary>Shows the card for an acre, near <paramref name="panelPoint"/> (the acre's place in panel coordinates); <paramref name="canOpen"/> adds Open the acre.</summary>
        public void ShowCard(OverlayCardVm vm, Vector2 panelPoint, bool canOpen)
        {
            HideCard();
            _card = UiKit.Panel(28);
            _card.name = "OverlayCard";
            UiKit.Padding(_card, 18, 26);
            _card.style.position = Position.Absolute;
            const float Width = 700f;
            _card.style.width = Width;
            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.style.flexDirection = FlexDirection.Row;
            top.style.alignItems = Align.Center;
            Label title = UiKit.Heading1(vm.Title, 40);
            title.style.flexGrow = 1; title.style.flexShrink = 1;
            title.style.whiteSpace = WhiteSpace.Normal;
            top.Add(title);
            if (vm.WhyKey != null)
            {
                string key = vm.WhyKey; long id = vm.WhyId;
                var chip = new Button(() => { if (OnWhy != null) OnWhy(key, id); }) { text = "" };
                chip.name = "why:" + key;
                chip.style.width = 64; chip.style.height = 64;
                chip.style.marginLeft = 14; chip.style.flexShrink = 0;
                chip.style.backgroundColor = UiKit.CreamDark;
                UiKit.Radius(chip, 32);
                UiKit.Border(chip, 3, UiKit.Wood);
                chip.style.alignItems = Align.Center; chip.style.justifyContent = Justify.Center;
                UiKit.Padding(chip, 0, 0);
                Label q = UiKit.Text("?", 42, UiKit.Wood, UiKit.Heading);
                q.style.marginTop = -4;
                chip.Add(q);
                top.Add(chip);
            }
            _card.Add(top);
            if (vm.Value != null) _card.Add(UiKit.Text(vm.Value, 68, UiKit.WoodBar, UiKit.Heading));
            foreach (var row in vm.Rows) // the pollution card: each source's smoke and noise there (Preview 38 screen 3)
            {
                var line1 = new VisualElement { pickingMode = PickingMode.Ignore };
                line1.style.flexDirection = FlexDirection.Row;
                line1.style.justifyContent = Justify.SpaceBetween;
                line1.style.marginTop = 4;
                Label name = UiKit.Text(row.Key, 26, UiKit.Ink, UiKit.Body);
                name.style.whiteSpace = WhiteSpace.Normal; name.style.flexShrink = 1; name.style.marginRight = 12;
                Label what = UiKit.Text(row.Value, 26, UiKit.Ink, UiKit.Heading);
                what.style.whiteSpace = WhiteSpace.Normal; what.style.flexShrink = 0; what.style.maxWidth = 360;
                line1.Add(name); line1.Add(what);
                _card.Add(line1);
            }
            Label line = UiKit.Text(vm.Line, 30, UiKit.Ink, UiKit.Body);
            line.style.whiteSpace = WhiteSpace.Normal;
            line.style.marginTop = 2; line.style.marginBottom = 8;
            _card.Add(line);
            if (canOpen)
            {
                Button open = UiKit.MakeButton(vm.OpenLabel, ActionLook.Primary, () => { if (OnOpenAcre != null) OnOpenAcre(); });
                open.name = "OpenAcre";
                open.style.marginRight = 0;
                _card.Add(open);
            }
            _root.Add(_card);

            // Beside the acre, never over it: to the right of an acre in the left half of the screen, to the left of one in the right half, level with it
            // and kept above the key and inside the screen.
            Rect r = _root.layout;
            float w = r.width > 0 ? r.width : 1920f, h = r.height > 0 ? r.height : 1080f;
            const float KeyTop = 330f; // the key's height and its gap from the screen's bottom: the card stays above it
            _card.style.left = panelPoint.x < w * 0.5f ? Mathf.Min(panelPoint.x + 90f, w - Width - 24f) : Mathf.Max(24f, panelPoint.x - 90f - Width);
            _card.style.top = Mathf.Clamp(panelPoint.y - 260f, 24f, Mathf.Max(24f, h - KeyTop - 520f)); // until its real height is known
            VisualElement card = _card;
            card.RegisterCallback<GeometryChangedEvent>(e =>
            {
                float tall = card.layout.height;
                if (tall <= 0f) return;
                card.style.top = Mathf.Clamp(panelPoint.y - tall / 2f, 24f, Mathf.Max(24f, h - KeyTop - tall));
            });
        }

        public void HideCard()
        {
            if (_card == null) return;
            _card.RemoveFromHierarchy();
            _card = null;
        }

        public void HideAll() { HideChooser(); HideKey(); HideCard(); }
    }
}
