using System;
using Game.Presentation.Art;
using Game.Presentation.Motion;
using Sim.View.Text;
using Sim.View.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Ui
{
    /// <summary>
    /// The HUD (spec 008 §3.3, ADR 0043 §4): the time strip with the weather run (tap: the forecast; hold 3 s: the developer panel),
    /// cash (tap: Money and loans; hold: its Why?), the store fill (tap: the Store; hold: its Why?), Collect all and the alerts
    /// button in the bottom-left thumb corner, Menu and People bottom-right. It draws a <see cref="HudVm"/>; it knows no game rules.
    /// </summary>
    public sealed class HudPresenter
    {
        private readonly Tweens _tweens;
        private readonly StringTable _strings;
        private readonly Formatter _fmt;
        private readonly VisualElement _layer;
        private readonly Label _date, _clock, _weather, _cash, _store, _forecast, _alertCount, _festivalText, _disasterText;
        private readonly VisualElement _festival; // spec 026 §3.1: a banner on a festival's day
        private readonly VisualElement _disaster; // spec 027 §3.4: an amber banner counting down to a disaster
        private readonly VisualElement _alerts;
        private int _alertsShown = -1;
        private bool _urgentShown, _held;
        private readonly VisualElement _weatherIcon, _storeFill, _timeCard, _cashPill, _storePill, _collectHolder;
        private Button _collect;
        private readonly VisualElement _people, _badge, _orders, _ordersBadge, _businesses, _businessesBadge, _council, _councilBadge, _townPill, _overlays;
        private readonly Label _overlaysWord;
        private readonly Label _population, _happiness;
        private readonly VisualElement _happyIcon;
        private readonly Label _badgeText, _ordersBadgeText, _businessesBadgeText, _councilBadgeText;
        private int _badgeShown = -1, _ordersShown = -1, _businessesShown = -1, _councilShown = -1;
        private string _weatherId;
        private long _shownCash = long.MinValue, _targetCash;
        private int _readyShown = -1;
        private bool _collectEnabled;
        private bool _overlayOpen, _hasPeople, _hasOrders, _hasBusinesses, _hasCouncil;

        public Action OnStore { get; set; }
        public Action OnPeople { get; set; }

        /// <summary>The Your people pill: the Town tab (spec 014 §7).</summary>
        public Action OnTown { get; set; }
        public Action OnCollect { get; set; }
        public Action OnForecast { get; set; }
        public Action OnMoney { get; set; }
        public Action OnMenu { get; set; }
        public Action OnAlerts { get; set; }

        /// <summary>The strip on a festival's day was tapped: its page.</summary>
        public Action OnFestival { get; set; }
        public Action OnOrders { get; set; }
        public Action OnBusinesses { get; set; }

        /// <summary>The council button (ADR 0264 G16): the treasury, on the tab of what waits for you.</summary>
        public Action OnCouncil { get; set; }

        /// <summary>The Overlays button (US-153): opens the chooser, or ends the overlay that is up.</summary>
        public Action OnOverlays { get; set; }

        /// <summary>An urgent alert has just appeared (the bell, F08.5).</summary>
        public Action OnUrgent { get; set; }

        /// <summary>The developer panel's gesture: the time strip held for three seconds (development builds only).</summary>
        public Action OnTimeHeld { get; set; }

        public VisualElement CashTarget { get { return _cashPill; } }
        public VisualElement StoreTarget { get { return _storePill; } }
        public VisualElement PeopleTarget { get { return _people; } }

        public HudPresenter(VisualElement root, Tweens tweens, StringTable strings, Formatter fmt)
        {
            _tweens = tweens;
            _strings = strings;
            _fmt = fmt;
            _layer = new VisualElement { pickingMode = PickingMode.Ignore };
            _layer.style.position = Position.Absolute;
            _layer.style.left = 0; _layer.style.right = 0; _layer.style.top = 0; _layer.style.bottom = 0;
            root.Add(_layer);

            // Top-left: the time strip.
            _timeCard = UiKit.Pill();
            _timeCard.style.position = Position.Absolute;
            _timeCard.style.left = 28; _timeCard.style.top = 24;
            _timeCard.style.flexDirection = FlexDirection.Column;
            _timeCard.style.alignItems = Align.FlexStart;
            _date = UiKit.Text("", 30, UiKit.Cream, UiKit.Body);
            _timeCard.Add(_date);
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            _weatherIcon = UiKit.Icon(IconBank.Weather("sun"), 72);
            _clock = UiKit.Text("", 72, UiKit.Gold, UiKit.Heading);
            _weather = UiKit.Text("", 34, UiKit.Cream, UiKit.Heading);
            _weather.style.marginLeft = 16;
            row.Add(_weatherIcon);
            row.Add(_clock);
            row.Add(_weather);
            _timeCard.Add(row);
            _forecast = UiKit.Text("", 28, UiKit.Cream, UiKit.Body);
            _timeCard.Add(_forecast);
            _layer.Add(_timeCard);
            // A tap opens the forecast; holding for 3 seconds opens the developer panel (development builds), and then the tap is not a tap.
            TapAndHold(_timeCard, () => { if (OnForecast != null) OnForecast(); }, () => { if (OnTimeHeld != null) OnTimeHeld(); }, 3000);

            // Top-right: cash, and the store under it.
            var right = new VisualElement { pickingMode = PickingMode.Ignore };
            right.style.position = Position.Absolute;
            right.style.right = 28; right.style.top = 24;
            right.style.alignItems = Align.FlexEnd;
            _cashPill = UiKit.Pill();
            _cashPill.Add(UiKit.Icon(IconBank.Coin, 64));
            _cash = UiKit.Text("", 68, UiKit.Gold, UiKit.Heading);
            _cash.style.marginLeft = 12;
            _cashPill.Add(_cash);
            right.Add(_cashPill);

            _storePill = UiKit.Pill();
            _storePill.style.marginTop = 12;
            _storePill.style.flexDirection = FlexDirection.Row;
            _storePill.Add(UiKit.Icon(IconBank.Sack, 56));
            var col = new VisualElement { pickingMode = PickingMode.Ignore };
            col.style.marginLeft = 12;
            _store = UiKit.Text("", 40, UiKit.Cream, UiKit.Heading);
            col.Add(_store);
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.height = 14; bar.style.width = 190; bar.style.backgroundColor = UiKit.Shade;
            UiKit.Radius(bar, 7);
            _storeFill = new VisualElement { pickingMode = PickingMode.Ignore };
            _storeFill.style.height = Length.Percent(100);
            UiKit.Radius(_storeFill, 7);
            bar.Add(_storeFill);
            col.Add(bar);
            _storePill.Add(col);
            // Plain taps: a Why? opens only from its ? (ADR 0044 §3); the store's and the cash's are on their sheets.
            _storePill.RegisterCallback<ClickEvent>(_ => { if (OnStore != null) OnStore(); });
            _cashPill.RegisterCallback<ClickEvent>(_ => { if (OnMoney != null) OnMoney(); });
            right.Add(_storePill);

            // Your people (spec 014 §7): how many live on your land and how happy the town is.
            _townPill = UiKit.Pill();
            _townPill.name = "Town";
            _townPill.style.marginTop = 12;
            _townPill.style.flexDirection = FlexDirection.Row;
            _townPill.style.alignItems = Align.Center;
            _townPill.Add(UiKit.Icon(SpriteBank.Rendered("icon_population"), 56));
            _population = UiKit.Text("", 40, UiKit.Cream, UiKit.Heading);
            _population.style.marginLeft = 8; _population.style.marginRight = 18;
            _population.style.whiteSpace = WhiteSpace.NoWrap; // "71" once wrapped to "7" over "1"
            _townPill.Add(_population);
            _happyIcon = UiKit.Icon(SpriteBank.Rendered("icon_happiness"), 56);
            _townPill.Add(_happyIcon);
            _happiness = UiKit.Text("", 40, UiKit.Cream, UiKit.Heading);
            _happiness.style.marginLeft = 8;
            _happiness.style.whiteSpace = WhiteSpace.NoWrap;
            _townPill.Add(_happiness);
            _townPill.RegisterCallback<ClickEvent>(_ => { if (OnTown != null) OnTown(); });
            right.Add(_townPill);
            _layer.Add(right);

            // Above Collect all: the alerts button, shown only when something needs the player (ADR 0043 §4).
            _alerts = RoundButton(116, IconBank.Bell, 76);
            _alerts.name = "Alerts";
            _alerts.style.position = Position.Absolute;
            _alerts.style.left = 28; _alerts.style.bottom = 150;
            var alertBadge = new VisualElement { pickingMode = PickingMode.Ignore };
            alertBadge.style.position = Position.Absolute;
            alertBadge.style.right = -8; alertBadge.style.top = -8;
            alertBadge.style.width = 50; alertBadge.style.height = 50;
            alertBadge.style.backgroundColor = UiKit.WoodBar;
            UiKit.Radius(alertBadge, 25);
            UiKit.Border(alertBadge, 3, UiKit.WoodDark);
            alertBadge.style.alignItems = Align.Center;
            alertBadge.style.justifyContent = Justify.Center;
            _alertCount = UiKit.Text("", 30, UiKit.White, UiKit.Heading);
            alertBadge.Add(_alertCount);
            UiKit.FitBadge(alertBadge, _alertCount, 50);
            _alerts.Add(alertBadge);
            _alerts.RegisterCallback<ClickEvent>(_ => { if (OnAlerts != null) OnAlerts(); });
            _alerts.style.display = DisplayStyle.None;
            _layer.Add(_alerts);

            // Bottom-right: the Menu (ADR 0043 §4).
            VisualElement menu = RoundButton(150, IconBank.Ledger, 84);
            menu.name = "Menu";
            menu.style.position = Position.Absolute;
            menu.style.right = 28; menu.style.bottom = 28;
            menu[0].style.marginTop = -8; // room for the word's tag under the book
            menu.Add(UiKit.WordTag(strings.Get("hud.menu"), 24));
            menu.RegisterCallback<ClickEvent>(_ => { if (OnMenu != null) OnMenu(); });
            _layer.Add(menu);

            // Above the Menu (US-153): the Overlays button, from the Township. Green and "Close" while an overlay is up.
            _overlays = RoundButton(150, IconBank.Overlays, 96);
            _overlays.name = "Overlays";
            _overlays.style.position = Position.Absolute;
            _overlays.style.right = 28; _overlays.style.bottom = 196;
            _overlays[0].style.marginTop = -8;
            _overlaysWord = UiKit.WordTag(strings.Get("overlay.button"), 24);
            _overlays.Add(_overlaysWord);
            _overlays.RegisterCallback<ClickEvent>(_ => { if (OnOverlays != null) OnOverlays(); });
            _overlays.style.display = DisplayStyle.None;
            _layer.Add(_overlays);

            // Bottom-left: Collect all.
            _collectHolder = new VisualElement { pickingMode = PickingMode.Ignore };
            _collectHolder.style.position = Position.Absolute;
            _collectHolder.style.left = 28; _collectHolder.style.bottom = 28;
            _layer.Add(_collectHolder);

            // Beside the Menu: People (ADR 0039 §8), a shortcut with a villager and a badge for waiting applicants.
            _people = new VisualElement();
            _people.name = "People";
            _people.style.position = Position.Absolute;
            _people.style.right = 198; _people.style.bottom = 28;
            _people.style.width = 150; _people.style.height = 150;
            _people.style.backgroundColor = UiKit.Sand;
            UiKit.Radius(_people, 75);
            UiKit.Border(_people, 5, UiKit.SandDark);
            _people.style.borderBottomWidth = 10;
            _people.style.alignItems = Align.Center;
            _people.style.justifyContent = Justify.Center;
            Sprite face = SpriteBank.Rendered(Sim.View.Views.PersonPictures.InUi("person_hand_m"));
            if (face != null)
            {
                VisualElement pic = UiKit.Icon(face, 96);
                pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                pic.style.marginTop = -8; // room for the word's tag under the portrait, as the Orders bag has
                _people.Add(pic);
            }
            _people.Add(UiKit.WordTag(strings.Get("hud.people"), 24)); // on the same line as Orders and Menu (the owner, 2026-11-28; a tag since Preview 38)
            _badge = new VisualElement { pickingMode = PickingMode.Ignore };
            _badge.style.position = Position.Absolute;
            _badge.style.right = -6; _badge.style.top = -6;
            _badge.style.width = 54; _badge.style.height = 54;
            _badge.style.backgroundColor = UiKit.Red;
            UiKit.Radius(_badge, 27);
            UiKit.Border(_badge, 4, UiKit.RedDark);
            _badge.style.alignItems = Align.Center;
            _badge.style.justifyContent = Justify.Center;
            _badgeText = UiKit.Text("", 32, UiKit.White, UiKit.Heading);
            _badge.Add(_badgeText);
            UiKit.FitBadge(_badge, _badgeText, 54);
            _badge.style.display = DisplayStyle.None;
            _people.Add(_badge);
            _people.RegisterCallback<PointerDownEvent>(_ => _people.style.scale = new Scale(new Vector3(0.92f, 0.92f, 1f)));
            _people.RegisterCallback<PointerUpEvent>(_ => _people.style.scale = new Scale(Vector3.one));
            _people.RegisterCallback<PointerLeaveEvent>(_ => _people.style.scale = new Scale(Vector3.one));
            _people.RegisterCallback<ClickEvent>(_ => { if (OnPeople != null) OnPeople(); });
            _layer.Add(_people);

            // Beside People: the supermarket's orders (spec 011 §7), a paper shop bag with a badge for orders still open today.
            _orders = RoundButton(150, IconBank.Orders, 96);
            _orders.name = "Orders";
            _orders.style.position = Position.Absolute;
            _orders.style.right = 368; _orders.style.bottom = 28;
            _orders[0].style.marginTop = -8;
            _orders.Add(UiKit.WordTag(strings.Get("hud.orders"), 24));
            _ordersBadge = new VisualElement { pickingMode = PickingMode.Ignore };
            _ordersBadge.style.position = Position.Absolute;
            _ordersBadge.style.right = -6; _ordersBadge.style.top = -6;
            _ordersBadge.style.width = 54; _ordersBadge.style.height = 54;
            _ordersBadge.style.backgroundColor = UiKit.Red;
            UiKit.Radius(_ordersBadge, 27);
            UiKit.Border(_ordersBadge, 4, UiKit.RedDark);
            _ordersBadge.style.alignItems = Align.Center;
            _ordersBadge.style.justifyContent = Justify.Center;
            _ordersBadgeText = UiKit.Text("", 32, UiKit.White, UiKit.Heading);
            _ordersBadge.Add(_ordersBadgeText);
            UiKit.FitBadge(_ordersBadge, _ordersBadgeText, 54);
            _ordersBadge.style.display = DisplayStyle.None;
            _orders.Add(_ordersBadge);
            _orders.RegisterCallback<ClickEvent>(_ => { if (OnOrders != null) OnOrders(); });
            _orders.style.display = DisplayStyle.None;
            _layer.Add(_orders);

            // Beside Orders: the Businesses hub (spec 030 §3.3), the shopfront (spec 033 §3.4), a badge for businesses that need you.
            _businesses = RoundButton(150, IconBank.Business, 96);
            _businesses.name = "Businesses";
            _businesses.style.position = Position.Absolute;
            _businesses.style.right = 538; _businesses.style.bottom = 28;
            _businesses[0].style.marginTop = -8;
            _businesses.Add(UiKit.WordTag(strings.Get("hud.businesses"), 20));
            _businessesBadge = new VisualElement { pickingMode = PickingMode.Ignore };
            _businessesBadge.style.position = Position.Absolute;
            _businessesBadge.style.right = -6; _businessesBadge.style.top = -6;
            _businessesBadge.style.width = 54; _businessesBadge.style.height = 54;
            _businessesBadge.style.backgroundColor = UiKit.Red;
            UiKit.Radius(_businessesBadge, 27);
            UiKit.Border(_businessesBadge, 4, UiKit.RedDark);
            _businessesBadge.style.alignItems = Align.Center;
            _businessesBadge.style.justifyContent = Justify.Center;
            _businessesBadgeText = UiKit.Text("", 32, UiKit.White, UiKit.Heading);
            _businessesBadge.Add(_businessesBadgeText);
            UiKit.FitBadge(_businessesBadge, _businessesBadgeText, 54);
            _businessesBadge.style.display = DisplayStyle.None;
            _businesses.Add(_businessesBadge);
            _businesses.RegisterCallback<ClickEvent>(_ => { if (OnBusinesses != null) OnBusinesses(); });
            _businesses.style.display = DisplayStyle.None;
            _layer.Add(_businesses);

            // Beside Businesses, from the Township: the treasury (ADR 0339; from the Town and named Council before), the hall's picture on a gold-ringed disc; the badge counts petitions and a vote waiting.
            _council = RoundButton(150, IconBank.Council, 96);
            _council.name = "Council";
            _council.style.position = Position.Absolute;
            _council.style.right = 708; _council.style.bottom = 28;
            _council.style.borderTopColor = _council.style.borderRightColor = _council.style.borderBottomColor = _council.style.borderLeftColor = UiKit.Gold;
            _council[0].style.marginTop = -8;
            _council.Add(UiKit.WordTag(strings.Get("hud.council"), 20));
            _councilBadge = new VisualElement { pickingMode = PickingMode.Ignore };
            _councilBadge.style.position = Position.Absolute;
            _councilBadge.style.right = -6; _councilBadge.style.top = -6;
            _councilBadge.style.width = 54; _councilBadge.style.height = 54;
            _councilBadge.style.backgroundColor = UiKit.Red;
            UiKit.Radius(_councilBadge, 27);
            UiKit.Border(_councilBadge, 4, UiKit.RedDark);
            _councilBadge.style.alignItems = Align.Center;
            _councilBadge.style.justifyContent = Justify.Center;
            _councilBadgeText = UiKit.Text("", 32, UiKit.White, UiKit.Heading);
            _councilBadge.Add(_councilBadgeText);
            UiKit.FitBadge(_councilBadge, _councilBadgeText, 54);
            _councilBadge.style.display = DisplayStyle.None;
            _council.Add(_councilBadge);
            _council.RegisterCallback<ClickEvent>(_ => { if (OnCouncil != null) OnCouncil(); });
            _council.style.display = DisplayStyle.None;
            _layer.Add(_council);

            // A festival's day (spec 026 §3.1): a green strip at the top centre, "Mango Mela today · the banyan square".
            _festival = new VisualElement { name = "festival" }; // the strip in a clear box as tall as a finger: a tap opens the festival's page (Preview 63)
            _festival.style.position = Position.Absolute;
            _festival.style.top = 0;
            UiKit.Padding(_festival, 14, 0);
            _festival.style.paddingBottom = 40;
            _festival.RegisterCallback<ClickEvent>(_ => { if (OnFestival != null) OnFestival(); });
            var strip = new VisualElement { pickingMode = PickingMode.Ignore };
            _festival.Add(strip);
            _festival.style.left = Length.Percent(50);
            _festival.style.translate = new Translate(Length.Percent(-50), 0);
            strip.style.backgroundColor = UiKit.C("festivalBg");
            UiKit.Border(strip, 4, UiKit.Green);
            UiKit.Radius(strip, 22);
            UiKit.Padding(strip, 8, 28);
            _festivalText = UiKit.Text("", 30, UiKit.GreenDark, UiKit.BodyBold);
            _festivalText.style.whiteSpace = WhiteSpace.NoWrap;
            strip.Add(_festivalText);
            _festival.style.display = DisplayStyle.None;
            _layer.Add(_festival);
            _disaster = new VisualElement { pickingMode = PickingMode.Ignore };
            _disaster.style.position = Position.Absolute;
            _disaster.style.top = 14;
            _disaster.style.left = Length.Percent(50);
            _disaster.style.translate = new Translate(Length.Percent(-50), 0);
            _disaster.style.backgroundColor = UiKit.C("eventBg");
            UiKit.Border(_disaster, 4, UiKit.C("eventEdge"));
            UiKit.Radius(_disaster, 22);
            UiKit.Padding(_disaster, 8, 28);
            _disasterText = UiKit.Text("", 30, UiKit.C("eventInk"), UiKit.BodyBold);
            _disasterText.style.whiteSpace = WhiteSpace.NoWrap;
            _disaster.Add(_disasterText);
            _disaster.style.display = DisplayStyle.None;
            _layer.Add(_disaster);

            // HUD figures never wrap: on a phone's fractional UI scale the measured width can round a hair short, and the last
            // digit then dropped onto a hidden second line ("12:4", "4,38").
            foreach (Label l in new[] { _date, _clock, _weather, _cash, _store, _forecast })
            {
                l.style.whiteSpace = WhiteSpace.NoWrap;
                l.style.flexShrink = 0;
            }
        }

        /// <summary>The Overlays button while an overlay is up: green, reading "Close" (US-153).</summary>
        public void SetOverlayOpen(bool open)
        {
            _overlays.style.backgroundColor = open ? UiKit.Green : UiKit.Sand;
            UiKit.Border(_overlays, 5, open ? UiKit.GreenDark : UiKit.SandDark);
            _overlays.style.borderBottomWidth = 9;
            _overlaysWord.text = _strings.Get(open ? "overlay.close" : "overlay.button"); // ink on its cream tag on either disc
            _overlayOpen = open;
            ShowRoundButtons();
        }

        /// <summary>
        /// People, Orders and Businesses, each when it has something to open; while an overlay is up they step aside, so its key covers no
        /// button at any text size (spec 033 §3.7 gap 6, Sprint 35's review, Preview 43). Menu and the Overlays button (Close) stay.
        /// </summary>
        private void ShowRoundButtons()
        {
            _people.style.display = _hasPeople && !_overlayOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _orders.style.display = _hasOrders && !_overlayOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _businesses.style.display = _hasBusinesses && !_overlayOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _council.style.display = _hasCouncil && !_overlayOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _council.style.right = _hasBusinesses ? 708 : 538; // the next free slot after Businesses
        }

        /// <summary>How wide something centred at the bottom can be without covering Collect all or a round button (US-327).</summary>
        public float CentreRoom(VisualElement around)
        {
            float mid = around.worldBound.center.x, room = around.worldBound.width;
            if (_collect != null && _collectHolder.resolvedStyle.display != DisplayStyle.None) room = Mathf.Min(room, 2f * (mid - _collect.worldBound.xMax));
            foreach (VisualElement b in new[] { _layer.Q("Menu"), _people, _orders, _businesses })
                if (b != null && b.resolvedStyle.display != DisplayStyle.None && b.worldBound.width > 0) room = Mathf.Min(room, 2f * (b.worldBound.xMin - mid));
            return room - 24f;
        }

        private static VisualElement RoundButton(float size, Sprite icon, float iconSize)
        {
            var b = new VisualElement();
            b.style.width = size; b.style.height = size;
            b.style.backgroundColor = UiKit.Sand;
            UiKit.Radius(b, size / 2);
            UiKit.Border(b, 5, UiKit.SandDark);
            b.style.borderBottomWidth = 9;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            if (icon != null)
            {
                VisualElement pic = UiKit.Icon(icon, iconSize);
                pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                b.Add(pic);
            }
            b.RegisterCallback<PointerDownEvent>(_ => b.style.scale = new Scale(new Vector3(0.92f, 0.92f, 1f)));
            b.RegisterCallback<PointerUpEvent>(_ => b.style.scale = new Scale(Vector3.one));
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.scale = new Scale(Vector3.one));
            return b;
        }

        /// <summary>A tap runs <paramref name="tap"/>; holding for <paramref name="ms"/> runs <paramref name="hold"/> instead.</summary>
        private void TapAndHold(VisualElement e, Action tap, Action hold, long ms)
        {
            // The hold fires only while the finger is still down on this element: any up, cancel, leave or click ends the press.
            bool down = false;
            IVisualElementScheduledItem timer = null;
            Action release = () => { down = false; if (timer != null) timer.Pause(); };
            e.RegisterCallback<PointerDownEvent>(_ =>
            {
                down = true;
                _held = false;
                if (timer != null) timer.Pause();
                timer = e.schedule.Execute(() => { if (!down) return; down = false; _held = true; hold(); }).StartingIn(ms);
            });
            e.RegisterCallback<PointerUpEvent>(_ => release());
            e.RegisterCallback<PointerCancelEvent>(_ => release());
            e.RegisterCallback<PointerLeaveEvent>(_ => release());
            e.RegisterCallback<ClickEvent>(_ =>
            {
                release();
                if (_held) { _held = false; return; }
                tap();
            });
        }

        /// <summary>The element's centre in screen pixels (y up), for flying icons to land on it.</summary>
        public Vector2 ScreenCentre(VisualElement e)
        {
            Rect r = e.worldBound;
            Vector2 centrePanel = r.center;
            float k = e.panel.scaledPixelsPerPoint;
            return new Vector2(centrePanel.x * k, Screen.height - centrePanel.y * k);
        }

        public void Refresh(HudVm hud, bool animate)
        {
            _date.text = hud.DateText;
            _clock.text = hud.ClockText;
            _weather.text = hud.WeatherText;
            if (_weatherId != hud.WeatherId)
            {
                _weatherId = hud.WeatherId;
                _weatherIcon.style.backgroundImage = new StyleBackground(IconBank.Weather(hud.WeatherId));
            }
            _forecast.text = hud.ForecastText;
            _festival.style.display = hud.FestivalText == null || hud.DisasterText != null ? DisplayStyle.None : DisplayStyle.Flex;
            if (hud.FestivalText != null) _festivalText.text = hud.FestivalText;
            _disaster.style.display = hud.DisasterText == null ? DisplayStyle.None : DisplayStyle.Flex; // spec 027: on the clock's top, instead of a festival's if both
            if (hud.DisasterText != null) _disasterText.text = hud.DisasterText;
            _overlays.style.display = hud.OverlaysAvailable ? DisplayStyle.Flex : DisplayStyle.None;
            _store.text = _strings.Get("hud.store") + " " + hud.StoreText;
            if (_alertsShown != hud.AlertCount || _urgentShown != hud.AlertUrgent)
            {
                bool newUrgent = hud.AlertUrgent && !_urgentShown && _alertsShown >= 0;
                _alertsShown = hud.AlertCount;
                _urgentShown = hud.AlertUrgent;
                _alertCount.text = HudVm.BadgeText(hud.AlertCount);
                _alerts.style.display = hud.AlertCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                _alerts.style.backgroundColor = hud.AlertUrgent ? UiKit.Red : UiKit.Sand;
                UiKit.Border(_alerts, 5, hud.AlertUrgent ? UiKit.RedDark : UiKit.SandDark);
                _alerts.style.borderBottomWidth = 9;
                if (newUrgent) { Bounce(_alerts); if (OnUrgent != null) OnUrgent(); }
            }
            _storeFill.style.width = Length.Percent(hud.StorePercent);
            _storeFill.style.backgroundColor = hud.StorePercent >= 90 ? UiKit.Red : hud.StorePercent >= 70 ? UiKit.Sand : UiKit.Green;

            _targetCash = hud.Cash;
            if (_shownCash == long.MinValue || !animate) { _shownCash = hud.Cash; _cash.text = hud.CashText; }
            else if (_shownCash != hud.Cash)
            {
                long from = _shownCash, to = hud.Cash;
                _tweens.Run(_cash, 0.8f, Ease.OutCubic, k =>
                {
                    _shownCash = from + (long)((to - from) * (double)k);
                    _cash.text = _fmt.ShortCoins(_shownCash);
                }, () => { _shownCash = to; _cash.text = _fmt.ShortCoins(to); });
            }

            _hasPeople = hud.HasPeople; _hasOrders = hud.HasOrders; _hasBusinesses = hud.HasBusinesses; _hasCouncil = hud.HasCouncil;
            ShowRoundButtons();
            _townPill.style.display = hud.HasTown ? DisplayStyle.Flex : DisplayStyle.None;
            _population.text = Sim.View.Text.StringTable.Grouped(hud.Population);
            _happiness.text = hud.Happiness.ToString();
            _happiness.style.display = _happyIcon.style.display = hud.HasHappiness ? DisplayStyle.Flex : DisplayStyle.None; // your family alone: no town to be happy (spec 035 §3.1)
            if (_badgeShown != hud.PeopleBadge)
            {
                bool popped = hud.PeopleBadge > _badgeShown && _badgeShown >= 0 && animate;
                _badgeShown = hud.PeopleBadge;
                _badgeText.text = HudVm.BadgeText(hud.PeopleBadge);
                _badge.style.display = hud.PeopleBadge > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (popped) Bounce(_people);
            }

            if (_ordersShown != hud.OrdersBadge)
            {
                bool popped = hud.OrdersBadge > _ordersShown && _ordersShown >= 0 && animate;
                _ordersShown = hud.OrdersBadge;
                _ordersBadgeText.text = HudVm.BadgeText(hud.OrdersBadge);
                _ordersBadge.style.display = hud.OrdersBadge > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (popped) Bounce(_orders);
            }

            if (_businessesShown != hud.BusinessesBadge)
            {
                bool popped = hud.BusinessesBadge > _businessesShown && _businessesShown >= 0 && animate;
                _businessesShown = hud.BusinessesBadge;
                _businessesBadgeText.text = HudVm.BadgeText(hud.BusinessesBadge);
                _businessesBadge.style.display = hud.BusinessesBadge > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (popped) Bounce(_businesses);
            }

            if (_councilShown != hud.CouncilBadge)
            {
                bool popped = hud.CouncilBadge > _councilShown && _councilShown >= 0 && animate;
                _councilShown = hud.CouncilBadge;
                _councilBadgeText.text = HudVm.BadgeText(hud.CouncilBadge);
                _councilBadge.style.display = hud.CouncilBadge > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (popped) Bounce(_council);
            }

            bool enabled = hud.ShowCollect;
            _collectHolder.style.display = enabled ? DisplayStyle.Flex : DisplayStyle.None; // only with something to collect (spec 030 §3.2)
            _alerts.style.bottom = enabled ? 150 : 28; // the bell sits above Collect all, or in its corner when that is hidden
            if (_readyShown != hud.ReadyCount || _collectEnabled != enabled || _collect == null)
            {
                _readyShown = hud.ReadyCount;
                _collectEnabled = enabled;
                _collectHolder.Clear();
                _collect = UiKit.MakeButton(hud.CollectText, enabled ? ActionLook.Primary : ActionLook.Secondary, () => { if (OnCollect != null) OnCollect(); }, enabled: enabled);
                _collect.style.minWidth = 380;
                _collect.style.marginTop = 0;
                _collectHolder.Add(_collect);
                _collectHolder.pickingMode = enabled ? PickingMode.Position : PickingMode.Ignore;
            }
        }

        /// <summary>The cash pill bounces when money arrives (spec 008 §3.12).</summary>
        public void BounceCash() { Bounce(_cashPill); }

        public void BounceStore() { Bounce(_storePill); }

        private void Bounce(VisualElement e)
        {
            _tweens.Run(e, 0.3f, Ease.OutBack, k => { float s = 1f + 0.12f * Mathf.Sin(k * Mathf.PI); e.style.scale = new Scale(new Vector3(s, s, 1f)); }, () => e.style.scale = new Scale(Vector3.one));
        }

        /// <summary>The HUD hides while a full-screen tool (the developer panel) is up.</summary>
        public void SetVisible(bool visible) { _layer.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None; }
    }
}
