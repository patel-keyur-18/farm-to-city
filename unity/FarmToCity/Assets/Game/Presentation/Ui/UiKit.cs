using System;
using Game.Presentation.Art;
using Sim.View.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Ui
{
    /// <summary>
    /// The look of the UI (spec 008 §3.2, spec 033, ADR 0200): cream panels with a thin wood edge, glossy buttons with a pale band, the madder
    /// ribbon behind a sheet's title, a round heading font (Baloo 2) and a plain body font (Noto Sans). Every colour is read by name from the
    /// skin (<c>Resources/Art/Ui/ui-skin.json</c>, recolour A of Preview 38); no other UI code writes one. All built in code (UI Toolkit styles).
    /// </summary>
    public static class UiKit
    {
        private static UiSkin _skin;

        /// <summary>The skin, read once from Resources.</summary>
        public static UiSkin Skin { get { return _skin ?? (_skin = UiSkin.Parse(Resources.Load<TextAsset>("Art/Ui/ui-skin").text)); } }

        /// <summary>A skin colour by name (a typo throws: it is a bug, not a grey).</summary>
        public static Color C(string name)
        {
            UiSkin.Rgba c = Skin.Colour(name);
            return new Color32(c.R, c.G, c.B, c.A);
        }

        /// <summary>A skin colour at another opacity (a veil's warm glow fading in).</summary>
        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        public static readonly Color Cream = C("cream"), CreamDark = C("creamDark"), Wood = C("wood"), WoodDark = C("woodDark");
        public static readonly Color WoodBar = C("woodBar"), Gold = C("gold"), Ink = C("ink"), White = C("white"), Clear = C("clear");
        public static readonly Color Green = C("green"), GreenDark = C("greenDark"), Red = C("red"), RedDark = C("redDark");
        public static readonly Color Sand = C("sand"), SandDark = C("sandDark"), Grey = C("grey"), GreyDark = C("greyDark");
        public static readonly Color Warn = C("warn"), Saffron = C("saffron"), SaffronInk = C("saffronInk"), CodexGreen = C("codexGreen");
        public static readonly Color Muted = C("muted"), Detail = C("detail"), Hairline = C("hairline"), Shade = C("shade");
        public static readonly Color VeilTint = C("veil"), VeilTintDark = C("veilDark"), VeilTintLight = C("veilLight");

        private static Font _heading, _body, _bodyBold;

        public static Font Heading { get { return _heading ?? (_heading = Resources.Load<Font>("Fonts/Baloo2-Bold")); } }
        public static Font Body { get { return _body ?? (_body = Resources.Load<Font>("Fonts/NotoSans-Regular")); } }
        public static Font BodyBold { get { return _bodyBold ?? (_bodyBold = Resources.Load<Font>("Fonts/NotoSans-Bold")); } }

        public static void SetFont(VisualElement e, Font font) { e.style.unityFontDefinition = FontDefinition.FromFont(font); }

        public static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        }

        public static void Border(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = e.style.borderRightWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = w;
            e.style.borderTopColor = e.style.borderRightColor = e.style.borderBottomColor = e.style.borderLeftColor = c;
        }

        public static void Padding(VisualElement e, float v, float h)
        {
            e.style.paddingTop = e.style.paddingBottom = v;
            e.style.paddingLeft = e.style.paddingRight = h;
        }

        /// <summary>
        /// A veil that dims the whole screen though it sits in the safe area (owner, Sprint 8 device run): it reaches past every edge
        /// by more than any inset, and pads back by the same, so what it centres stays centred in the safe area.
        /// </summary>
        public static void Veil(VisualElement e)
        {
            const float bleed = 400f;
            e.style.position = Position.Absolute;
            e.style.left = e.style.right = e.style.top = e.style.bottom = -bleed;
            e.style.paddingLeft = e.style.paddingRight = e.style.paddingTop = e.style.paddingBottom = bleed;
        }

        /// <summary>
        /// A round badge's number (spec 030 §3.2): one line, never wrapped, and the badge grows from a circle (one digit) to a pill as the number
        /// gets longer. The label is made empty and filled later, so <see cref="Text"/> would leave it wrapping inside a fixed-width circle
        /// ("11" drew as "1" with a stray "1" beside the button).
        /// </summary>
        public static void FitBadge(VisualElement badge, Label number, float size)
        {
            number.style.whiteSpace = WhiteSpace.NoWrap;
            number.style.flexShrink = 0;
            badge.style.width = StyleKeyword.Auto;
            badge.style.minWidth = size;
            badge.style.height = size;
            badge.style.paddingLeft = 12; badge.style.paddingRight = 12;
            badge.style.flexShrink = 0;
        }

        private static Texture2D _fade;

        /// <summary>
        /// A 60-unit fade at a scrolling row's edge (spec 030 §3.2): the sheet's cream, solid at the edge and clear inward, so a cut-off tab
        /// reads as "more this way". <paramref name="atLeft"/> picks the edge.
        /// </summary>
        public static VisualElement EdgeFade(bool atLeft)
        {
            if (_fade == null)
            {
                _fade = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int x = 0; x < 64; x++) _fade.SetPixel(x, 0, WithAlpha(White, 1f - x / 63f));
                _fade.Apply();
            }
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.top = 0; e.style.bottom = 0; e.style.width = 60;
            if (atLeft) e.style.left = 0; else { e.style.right = 0; e.style.scale = new Scale(new Vector3(-1f, 1f, 1f)); }
            e.style.backgroundImage = new StyleBackground(_fade);
            e.style.unityBackgroundImageTintColor = Cream;
            return e;
        }

        public static Label Text(string text, float size, Color colour, Font font = null)
        {
            var l = new Label(text);
            l.pickingMode = PickingMode.Ignore;
            SetFont(l, font ?? Body);
            l.style.fontSize = size;
            l.style.color = colour;
            l.style.whiteSpace = WhiteSpace.Normal;
            // A short one-line text never splits ("Export play / log", "about / 16,850"): on a phone's fractional UI scale the
            // measured width can round a hair short, and the wrapped line then draws over the text below it. Labels made empty and
            // filled later (toasts, the dev panel) keep wrapping.
            if (!string.IsNullOrEmpty(text) && text.Length <= 28 && text.IndexOf('\n') < 0) { l.style.whiteSpace = WhiteSpace.NoWrap; l.style.flexShrink = 0; }
            return l;
        }

        public static Label Heading1(string text, float size = 54f, Color? colour = null)
        {
            return Text(text, size, colour ?? Ink, Heading);
        }

        /// <summary>A white title's soft engraving (spec 033 §3.1): 2 units down, no blur, in place of the old outline.</summary>
        public static void Engrave(Label l)
        {
            l.style.textShadow = new TextShadow { offset = new Vector2(0f, 2f), blurRadius = 0f, color = C("engraving") };
        }

        /// <summary>A cream panel with a thin wood edge, a heavier bottom edge (spec 033: today's glossy look, recoloured).</summary>
        public static VisualElement Panel(float radius = 30f)
        {
            var p = new VisualElement();
            p.style.backgroundColor = Cream;
            Radius(p, radius);
            Border(p, 5, Wood);
            p.style.borderBottomWidth = 9;
            return p;
        }

        /// <summary>A dark wood pill for the HUD (cash, time), holding children in a row.</summary>
        public static VisualElement Pill()
        {
            var p = new VisualElement();
            p.style.flexDirection = FlexDirection.Row;
            p.style.alignItems = Align.Center;
            p.style.backgroundColor = WoodBar;
            Radius(p, 36);
            Border(p, 4, WoodDark);
            p.style.borderBottomWidth = 7;
            Padding(p, 8, 22);
            return p;
        }

        private static Texture2D _ribbon;

        /// <summary>
        /// A sheet's title on the madder ribbon (spec 033 §3.1, gap 5): the rendered cloth as a 9-slice, its tails fixed and its middle
        /// stretched to the title, 76 units tall (it grows if a long title wraps), the title in cream (7.0:1).
        /// </summary>
        public static VisualElement Ribbon(string title, float size)
        {
            UiSkin.Frame f = Skin.FrameNamed("ribbon");
            if (_ribbon == null) _ribbon = Resources.Load<Texture2D>("Art/Ui/ribbon");
            var r = new VisualElement { pickingMode = PickingMode.Ignore, name = "ribbon" };
            r.style.alignSelf = Align.FlexStart;
            r.style.flexDirection = FlexDirection.Row;
            r.style.alignItems = Align.Center;
            r.style.minHeight = f.H / (float)Skin.UnitPx;
            r.style.marginLeft = -12;
            r.style.paddingLeft = r.style.paddingRight = f.Slice[0] / (float)Skin.UnitPx + 12;
            r.style.backgroundImage = new StyleBackground(_ribbon);
            r.style.unitySliceLeft = f.Slice[0]; r.style.unitySliceTop = f.Slice[1];
            r.style.unitySliceRight = f.Slice[2]; r.style.unitySliceBottom = f.Slice[3];
            r.style.unitySliceScale = 1f / Skin.UnitPx;
            r.Add(Text(title, size, Cream, Heading));
            return r;
        }

        /// <summary>
        /// A round HUD button's word on a cream tag across the disc's bottom edge (Preview 38, W3): ink on cream (9:1), so it reads over
        /// any map behind it.
        /// </summary>
        public static Label WordTag(string word, float size)
        {
            Label l = Text(word, size, Ink, Heading);
            l.style.position = Position.Absolute;
            l.style.bottom = -16;
            l.style.backgroundColor = C("cream");
            Border(l, 3, SandDark);
            Radius(l, 16);
            Padding(l, 0, 14);
            l.style.height = 40;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            return l;
        }

        public static VisualElement Icon(Sprite sprite, float size)
        {
            var e = new VisualElement();
            e.pickingMode = PickingMode.Ignore;
            e.style.width = size;
            e.style.height = size;
            e.style.backgroundImage = new StyleBackground(sprite);
            e.style.flexShrink = 0;
            return e;
        }

        /// <summary>
        /// A picture in a list (spec 033 §3.7, gap 1): a map picture sits on a paper plate, a round <c>creamDark</c> disc with a thin sand
        /// edge 12 units wider than the picture, behind it; icons, portraits and stars stay bare (<see cref="ListPictures.Plated"/>). The
        /// returned box is the picture's own size, so nothing moves.
        /// </summary>
        public static VisualElement ListPicture(Sprite sprite, float size)
        {
            VisualElement pic = Icon(sprite, size);
            pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            if (sprite == null || !ListPictures.Plated(sprite.name)) return pic;
            var box = new VisualElement { pickingMode = PickingMode.Ignore, name = "plated" };
            box.style.width = size; box.style.height = size; box.style.flexShrink = 0;
            float d = size + 12f;
            var plate = new VisualElement { pickingMode = PickingMode.Ignore, name = "plate" };
            plate.style.position = Position.Absolute;
            plate.style.left = plate.style.top = (size - d) / 2f;
            plate.style.width = plate.style.height = d;
            plate.style.backgroundColor = CreamDark;
            Radius(plate, d / 2f);
            Border(plate, 3, Sand);
            box.Add(plate);
            pic.style.position = Position.Absolute;
            pic.style.left = pic.style.top = 0;
            box.Add(pic);
            return box;
        }

        /// <summary>How strong a locked tile's picture is drawn (spec 033 §3.7, gap 2).</summary>
        public const float LockedPictureOpacity = 0.45f;

        /// <summary>
        /// A locked picture tile (spec 033 §3.7, gap 2): the theme draws a disabled element at half opacity, which left the reason at
        /// 1.6:1. Here the tile and everything in it are drawn at full strength (opacity = 1) on a grey face (<c>lockedFace</c>, Grey edge),
        /// the title in Muted and the reason in Detail (6.0:1); only the picture is faded (<see cref="LockedPictureOpacity"/>). Taps stay off (the caller's <c>SetEnabled(false)</c>).
        /// </summary>
        public static void Locked(VisualElement tile, Label title, Label reason, VisualElement picture)
        {
            tile.style.backgroundColor = C("lockedFace");
            Border(tile, 4, Grey);
            foreach (VisualElement e in tile.Query<VisualElement>().ToList()) e.style.opacity = 1; // the theme's half opacity, undone
            if (picture != null) (picture.name == "plated" ? picture[1] : picture).style.opacity = LockedPictureOpacity; // the picture only: its plate stays solid
            title.style.color = Muted;
            if (reason != null) reason.style.color = Detail;
        }

        /// <summary>The title of a button made by <see cref="MakeButton"/> (found by name: the gloss and a hold's fill sit before it).</summary>
        public const string TitleName = "title";

        public static Button MakeButton(string label, ActionLook look, Action onClick, string detail = null, bool enabled = true)
        {
            Color fill, edge, text = White;
            switch (look)
            {
                case ActionLook.Danger: fill = Red; edge = RedDark; break;
                case ActionLook.Secondary: fill = Sand; edge = SandDark; text = Ink; break;
                default: fill = Green; edge = GreenDark; break;
            }
            if (!enabled) { fill = Grey; edge = GreyDark; text = C("disabledText"); }
            var b = new Button(enabled ? onClick : null);
            b.text = "";
            b.style.backgroundColor = fill;
            b.style.minHeight = 84;
            b.style.minWidth = 260;
            b.style.marginRight = 14;
            b.style.marginTop = 10;
            b.style.flexDirection = FlexDirection.Column;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            Radius(b, 26);
            Border(b, 4, edge);
            b.style.borderBottomWidth = 9;
            Padding(b, 8, 26);
            b.style.overflow = Overflow.Hidden;

            // The gloss: a pale band across the top half.
            var gloss = new VisualElement { pickingMode = PickingMode.Ignore };
            gloss.style.position = Position.Absolute;
            gloss.style.left = 6; gloss.style.right = 6; gloss.style.top = 4; gloss.style.height = Length.Percent(42);
            gloss.style.backgroundColor = C(enabled ? "gloss" : "glossDisabled");
            Radius(gloss, 20);
            b.Add(gloss);

            Label title = Text(label, 38, text, Heading);
            title.name = TitleName;
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.whiteSpace = WhiteSpace.NoWrap; // a title never splits on a phone's fractional UI scale
            if (enabled && look != ActionLook.Secondary) Engrave(title);
            b.Add(title);
            if (!string.IsNullOrEmpty(detail))
            {
                Label d = Text(detail, 26, enabled && look != ActionLook.Secondary ? WithAlpha(White, 0.92f) : text, Body);
                d.style.unityTextAlign = TextAnchor.MiddleCenter;
                b.Add(d);
            }

            if (enabled)
            {
                b.RegisterCallback<PointerDownEvent>(_ => b.style.scale = new Scale(new Vector3(0.95f, 0.95f, 1f)));
                b.RegisterCallback<PointerUpEvent>(_ => b.style.scale = new Scale(Vector3.one));
                b.RegisterCallback<PointerLeaveEvent>(_ => b.style.scale = new Scale(Vector3.one));
            }
            return b;
        }
    }

    public enum ActionLook
    {
        Primary = 0,
        Secondary = 1,
        Danger = 2,
    }
}
