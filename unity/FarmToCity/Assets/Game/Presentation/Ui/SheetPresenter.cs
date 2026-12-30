using System;
using Game.Presentation.Art;
using Game.Presentation.Motion;
using Sim.Core.Commands;
using Sim.View.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Ui
{
    /// <summary>
    /// The bottom sheet (spec 008 §3.2): at most one open, full height with the same margin top and bottom (owner feedback, device
    /// run 2: half height was cramped), sliding up and down. It draws <see cref="SheetVm"/> and <see cref="SowSheetVm"/> and hands a pressed button's command to the host; a greyed
    /// button shows the sim's reason under it.
    /// </summary>
    public sealed class SheetPresenter
    {
        private readonly Tweens _tweens;
        private readonly VisualElement _holder;
        private const float Margin = 14f;

        private VisualElement _sheet;
        private bool _closing;
        private string _key;

        /// <summary>The amount each picker on the open sheet is set to, kept across refreshes (cleared when a sheet opens afresh).</summary>
        private readonly System.Collections.Generic.Dictionary<string, long> _amounts = new System.Collections.Generic.Dictionary<string, long>();

        /// <summary>An amount box has the keyboard: refreshes wait until it's done, so typing is never lost.</summary>
        private bool _typing;

        /// <summary>A button was pressed: the action (the host makes the command with the current sim time, or opens another sheet).</summary>
        public Action<ActionVm> OnAction { get; set; }

        /// <summary>The sow sheet's fertiliser choice changed.</summary>
        public Action<string> OnFertiliser { get; set; }

        public Action OnClosed { get; set; }

        /// <summary>A row's ? chip was tapped (the only way a Why? opens, ADR 0044 §3): key and id.</summary>
        public Action<string, long> OnWhy { get; set; }

        /// <summary>A row that opens a sheet was tapped (a good in the Store).</summary>
        public Action<SheetRequest> OnOpenRow { get; set; }

        /// <summary>A row with no button of its own (the mandi's crops) was let go or typed: show this sheet again in place (US-252).</summary>
        public Action<SheetRequest> OnAmountSet { get; set; }

        /// <summary>The sheet before this one, if any: the header shows a back button (ADR 0044 §1).</summary>
        public Func<bool> CanGoBack { get; set; }

        public Action OnBack { get; set; }

        /// <summary>The text of a sheet's search box changed: remembered, so that coming back to the sheet finds it again (Find a family).</summary>
        public Action<string> OnSearch { get; set; }

        public bool IsOpen { get { return _sheet != null && !_closing; } }

        /// <summary>A sheet is on screen, still sliding away or not: a pop-up waits for it to be gone.</summary>
        public bool OnScreen { get { return _sheet != null; } }

        public SheetPresenter(VisualElement root, Tweens tweens)
        {
            _tweens = tweens;
            _holder = new VisualElement { pickingMode = PickingMode.Ignore };
            _holder.style.position = Position.Absolute;
            _holder.style.left = 0; _holder.style.right = 0; _holder.style.bottom = 0; _holder.style.top = 0;
            _holder.style.justifyContent = Justify.FlexEnd;
            _holder.style.alignItems = Align.Center;
            _holder.style.paddingTop = _holder.style.paddingBottom = Margin;
            root.Add(_holder);
        }

        private VisualElement NewSheet(string title, string subtitle, string icon, Action close)
        {
            VisualElement panel = UiKit.Panel(36);
            panel.style.width = Length.Percent(78);
            panel.style.maxWidth = 1500;
            panel.style.flexGrow = 1; // the whole height between the margins
            UiKit.Padding(panel, 16, 30);
            panel.pickingMode = PickingMode.Position;

            var header = new VisualElement { pickingMode = PickingMode.Ignore };
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            if (CanGoBack != null && CanGoBack())
            {
                var back = new Button(() => { if (OnBack != null) OnBack(); }) { text = "", name = "Back" };
                back.style.width = 76; back.style.height = 76; back.style.backgroundColor = UiKit.Sand;
                back.style.marginRight = 20;
                UiKit.Radius(back, 38);
                UiKit.Border(back, 4, UiKit.SandDark);
                back.style.alignItems = Align.Center;
                back.style.justifyContent = Justify.Center;
                UiKit.Padding(back, 0, 0);
                Label arrow = UiKit.Text("←", 46, UiKit.Ink, UiKit.Body);
                arrow.style.marginTop = -6;
                back.Add(arrow);
                header.Add(back);
            }
            Sprite thumb = Thumbnail(icon);
            if (thumb != null)
            {
                VisualElement pic = UiKit.Icon(thumb, 84);
                pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                pic.style.marginRight = 20;
                header.Add(pic);
            }
            var titles = new VisualElement { pickingMode = PickingMode.Ignore };
            titles.style.flexGrow = 1;
            titles.Add(UiKit.Ribbon(title, 52)); // the title on the madder ribbon (spec 033 §3.1)
            if (!string.IsNullOrEmpty(subtitle)) titles.Add(UiKit.Text(subtitle, 30, UiKit.Wood, UiKit.Body));
            header.Add(titles);
            var x = new Button(close) { text = "", name = "close" }; // named for the Editor's scripted touch (TouchDriver.TapNamed)
            x.style.width = 76; x.style.height = 76; x.style.backgroundColor = UiKit.Red;
            UiKit.Radius(x, 38);
            UiKit.Border(x, 4, UiKit.RedDark);
            x.style.backgroundImage = new StyleBackground(IconBank.Close);
            x.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            header.Add(x);
            panel.Add(header);
            return panel;
        }

        private static Sprite Thumbnail(string icon)
        {
            icon = Sim.View.Views.PersonPictures.InUi(icon); // a person is shown by their portrait (spec 032 §3.1)
            switch (icon)
            {
                case null: return null;
                case "hut": return SpriteBank.Rendered("hut") ?? SpriteBank.Hut;
                case "home_khaprail": case "home_khaprail_building": case "home_pucca": case "home_pucca_building": case "home_haveli": case "home_haveli_building": return SpriteBank.Rendered(icon) ?? SpriteBank.Hut; // your home's steps (US-290)
                case "cattle_shed": return SpriteBank.Rendered("cattle_shed") ?? SpriteBank.Hut;
                case "hand_hut": case "hand_hut_building": case "granary": case "cold_store": case "silage_pit": case "chaff_cutter": case "plot_sign": case "highway_gantry": return SpriteBank.Rendered(icon) ?? SpriteBank.Hut;
                case "solar_panel": return SpriteBank.Rendered("icon_solar_panel") ?? SpriteBank.Rendered(icon); // granary: your godown in town (ADR 0087)
                case "big_building": case "family_house": case "family_house_building": case "flour_mill": case "flour_mill_building": case "bakery": case "bakery_building": case "dairy": case "dairy_building": case "brick_kiln": case "brick_kiln_building": case "tuition": case "tuition_building": case "restaurant": case "restaurant_building": case "kirana": case "kirana_building": case "hardware_store": case "hardware_store_building": return SpriteBank.Rendered(icon + "_s") ?? SpriteBank.Hut;
                case "rice_oil_mill": case "rice_oil_mill_building": case "rice_oil_mill_1": case "rice_oil_mill_1_building": case "rice_oil_mill_2": case "rice_oil_mill_2_building":
                case "mall": case "mall_1": case "mall_building":
                case "export_house": case "export_house_building":
                case "it_firm": case "it_firm_building": case "it_firm_1": case "it_firm_1_building": case "it_firm_2": case "it_firm_2_building":
                case "textile_mill": case "textile_mill_building": case "textile_mill_1": case "textile_mill_1_building": case "textile_mill_2": case "textile_mill_2_building":
                case "food_plant": case "food_plant_building": case "food_plant_1": case "food_plant_1_building": case "food_plant_2": case "food_plant_2_building":
                case "private_clinic": case "private_clinic_building":
                case "hotel": case "hotel_building": case "hotel_1": case "hotel_1_building": case "hotel_2": case "hotel_2_building":
                case "dairy_farm": case "dairy_farm_building": case "dairy_farm_1": case "dairy_farm_1_building": case "dairy_farm_2": case "dairy_farm_2_building":
                case "truck_company": case "truck_company_building": case "bus_company": case "bus_company_building": case "construction_firm": case "construction_firm_building": case "construction_firm_1": case "construction_firm_1_building": case "construction_firm_2": case "construction_firm_2_building": return SpriteBank.Rendered(icon + "_s") ?? SpriteBank.Hut; // the rice and oil mill by size (US-304)
                case "veg_stall": case "veg_stall_building": case "tea_stall": case "tea_stall_building": case "sweet_shop": case "sweet_shop_building": case "tailor": case "tailor_building": case "carpenter": case "carpenter_building": return SpriteBank.Rendered(icon + "_s") ?? SpriteBank.Hut; // shops (spec 017), half built while being built (spec 032 §3.11)
                case "school": case "school_building": return IconBank.Good(icon); // spec 018
                case "watchman_post": case "community_hall": case "playground": return IconBank.Good(icon); // spec 023 §3.7
                case "village_police_e": case "village_police_building_e": case "village_fire_e": case "village_fire_building_e": case "village_treatment_building_e": case "village_sewage_building_e": case "village_embankment_e": case "village_embankment_building_e": return IconBank.Good(icon); // the stations (spec 043 §3.1) and the plants' sites
                case "clinic": case "clinic_building": case "doctor_quarters": case "doctor_quarters_building": return IconBank.Good(icon); // spec 023 §3.1
                case "newcomer_veg": case "newcomer_chai": case "newcomer_sweets": case "newcomer_meals": return IconBank.Good(icon); // spec 017 §3.7
                case "pitch": return SpriteBank.Rendered("pitch_empty_1");
                case "trade_supermarket": case "trade_food_court": case "trade_clothes": case "trade_phones": case "trade_household": case "trade_shoes": case "trade_toys": case "trade_salon": return IconBank.Good(icon); // the mall's trades (US-354)
                case "star": return IconBank.Star(2); // a shop's stars (spec 017 §3.5)
                case "population": case "happiness": return SpriteBank.Rendered("icon_" + icon);
                case "pump": case "borewell": case "channel": case "drip": return SpriteBank.Rendered("icon_" + icon); // irrigation (spec 013 §7)
                case "tractor": case "plough_team": case "tempo": return SpriteBank.Rendered(icon); // equipment (spec 013 §7)
                case "store": case "sack": return IconBank.Sack;
                case "gear": return IconBank.Gear;
                case "coin": return IconBank.Coin;
                case "business": return IconBank.Business; // businesses in general: the hub, the Menu row, a goal (spec 033 §3.4, the owner's B1)
                case "savings": return SpriteBank.Rendered("icon_savings") ?? IconBank.Coin; // the savings deposit (spec 019 §3.5)
                case "menu": case "chart": return IconBank.Ledger; // chart: a manager's report, the red ledger (the owner, ADR 0202)
                case "brick": return SpriteBank.Rendered("brick_kiln_s") ?? SpriteBank.Hut; // building materials: the kiln's picture (the owner, ADR 0202)
                case "megaphone": return SpriteBank.Rendered("icon_megaphone") ?? IconBank.Coin; // a shop's marketing (spec 028 §3.10)
                case "scroll": return SpriteBank.Rendered("icon_scroll"); // the Chronicle (spec 029) and a contract
                case "alert": case "bell": return IconBank.Bell; // the Events page too
                case "cart": return IconBank.Cart;
                case "truck": return SpriteBank.Rendered("truck_front") ?? IconBank.Cart; // the truck company's rows (spec 039)
                case "bus": return SpriteBank.Rendered("bus_front") ?? IconBank.Cart; // the bus company's rows (spec 039 §3.6)
                case "orders": return IconBank.Orders;
                case "letter": return IconBank.Letter;
                case "codex": case "deed": return IconBank.Good(icon); // the Codex and its Assets group (spec 018 §7)
                case "compost": case "fertiliser_chemical": case "milk": case "spray": case "spinach": case "coriander": case "atta": case "bran": case "pav": case "rusk": case "paneer": case "curd": case "ghee":
                case "rasgulla": case "atta_laddoo":
                    return IconBank.Good(icon);
                case "garden": return SpriteBank.Bed(null, Sim.View.Views.CropStage.None);
                case "land": return SpriteBank.Sign;
                case "road": return SpriteBank.Rendered("ground_road_3");
                case "avenue": return SpriteBank.Rendered("ground_avenue_3");
                case "commons": return SpriteBank.Rendered("ground_commons");
                case "bank": return SpriteBank.Rendered("ground_bank_1");
                case "field": return SpriteBank.SoilTile;
                case "tree": return SpriteBank.Tree("mango", TreeStage.Mature);
                case "banana": case "papaya": case "guava": case "mango": case "apple": return SpriteBank.Tree(icon, TreeStage.Mature);
                default:
                    if (icon.StartsWith("good_", StringComparison.Ordinal)) return IconBank.Good(icon.Substring(5)); // the good itself, where the same name is a crop's field
                    if (icon == "shares" || icon.StartsWith("company_", StringComparison.Ordinal) || icon.StartsWith("title_", StringComparison.Ordinal)) return IconBank.Good(icon); // the share market (spec 053)
                    if (icon.StartsWith("weather_", StringComparison.Ordinal)) return IconBank.Weather(icon.Substring(8));
                    if (icon.StartsWith("utility_", StringComparison.Ordinal)) return SpriteBank.Rendered("village_" + icon.Substring(8) + "_e"); // the utilities (spec 025 §3.1)
                    if (icon.StartsWith("village_", StringComparison.Ordinal)) return SpriteBank.Rendered(icon); // a public building at its size (spec 047 §3.5)
                    if (icon.StartsWith("place_", StringComparison.Ordinal)) return SpriteBank.Rendered(Sim.View.Views.VillagePictures.Screen(icon)); // the map's picture of it (spec 032 §3.12)
                    if (icon.StartsWith("animal_", StringComparison.Ordinal) || icon.StartsWith("seed_", StringComparison.Ordinal)) return IconBank.Good(icon);
                    if (icon.StartsWith("portrait_", StringComparison.Ordinal)) return SpriteBank.Rendered(icon);
                    return SpriteBank.Crop(icon, CropStage.Growing3) ?? SpriteBank.Bed(icon, CropStage.Growing3);
            }
        }

        /// <summary>
        /// The host redraws the open sheet after every Sync (once a second). Rebuilding unchanged content would throw away the scroll
        /// position and any press in progress, so a refresh with the same text is skipped and a changed one keeps the scroll.
        /// </summary>
        private bool Unchanged(string key, bool refresh)
        {
            if (refresh && IsOpen && key == _key) return true;
            _key = key;
            return false;
        }

        private void Show(VisualElement sheet, bool refresh)
        {
            bool had = _sheet != null;
            if (had)
            {
                ScrollView oldScroll = _sheet.Q<ScrollView>(SheetScroll), newScroll = sheet.Q<ScrollView>(SheetScroll);
                if (refresh && oldScroll != null && newScroll != null)
                {
                    Vector2 offset = oldScroll.scrollOffset;
                    // Once the new rows are laid out: before that their height isn't known, and a page that got shorter (a festival just booked) showed blank.
                    newScroll.contentContainer.RegisterCallbackOnce<GeometryChangedEvent>(_ => ScrollWithin(newScroll, offset.y));
                }
                // A tab row the player scrolled stays where it was through a refresh; a freshly opened sheet shows its tab (TabStrip).
                // A sheet can have more than one tab row (the tabs and a switch strip): each keeps its own offset, in order.
                if (refresh)
                {
                    var oldTabs = _sheet.Query<ScrollView>(TabScroll).ToList();
                    var newTabs = sheet.Query<ScrollView>(TabScroll).ToList();
                    for (int i = 0; i < oldTabs.Count && i < newTabs.Count; i++)
                    {
                        Vector2 tabOffset = oldTabs[i].scrollOffset;
                        ScrollView kept = newTabs[i];
                        kept.userData = "kept";
                        kept.schedule.Execute(() => kept.scrollOffset = tabOffset);
                    }
                }
                _holder.Remove(_sheet);
            }
            _sheet = sheet;
            _closing = false;
            _holder.Add(sheet);
            if (!had)
            {
                sheet.style.translate = new Translate(0, Length.Percent(110));
                _tweens.Run(sheet, 0.25f, Ease.OutCubic, k => sheet.style.translate = new Translate(0, Length.Percent((1f - k) * 110f)));
            }
        }

        /// <summary>
        /// A small question card over the sheet (ADR 0039 §6): "Change Ramesh's order to potato too?" with two buttons.
        /// </summary>
        public void Confirm(ConfirmVm vm, Action yes, Action no)
        {
            var veil = new VisualElement { name = "Veil" };
            UiKit.Veil(veil);
            veil.style.backgroundColor = UiKit.VeilTint;
            veil.style.justifyContent = Justify.Center;
            veil.style.alignItems = Align.Center;
            VisualElement card = UiKit.Panel(32);
            UiKit.Padding(card, 26, 36);
            card.style.maxWidth = 1100;
            Label q = UiKit.Heading1(vm.Question, 46);
            q.style.unityTextAlign = TextAnchor.MiddleCenter;
            card.Add(q);
            var buttons = new VisualElement { name = "SheetActions", pickingMode = PickingMode.Ignore };
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.justifyContent = Justify.Center;
            buttons.style.marginTop = 14;
            buttons.Add(UiKit.MakeButton(vm.YesLabel, vm.YesIsDanger ? ActionLook.Danger : ActionLook.Primary, () => { _holder.parent.Remove(veil); yes(); }));
            buttons.Add(UiKit.MakeButton(vm.NoLabel, ActionLook.Secondary, () => { _holder.parent.Remove(veil); no(); }));
            card.Add(buttons);
            veil.Add(card);
            _holder.parent.Add(veil);
            card.style.scale = new Scale(new Vector3(0.8f, 0.8f, 1f));
            _tweens.Run(card, 0.2f, Ease.OutBack, k => card.style.scale = new Scale(new Vector3(0.8f + 0.2f * k, 0.8f + 0.2f * k, 1f)));
        }

        /// <summary>
        /// A confirm card (spec 008 §3.15, ADR 0101 §12): the question, its numbers, a large safe button and the action. A tap card's
        /// action is a normal tap; a hold card's red button fills while it is held and acts when full, and a shorter press does nothing.
        /// </summary>
        public void ConfirmCard(ConfirmCardVm vm, Action yes, Action no, Func<string, string> text)
        {
            var veil = new VisualElement { name = "Veil" };
            UiKit.Veil(veil);
            veil.style.backgroundColor = UiKit.VeilTintDark;
            veil.style.justifyContent = Justify.Center;
            veil.style.alignItems = Align.Center;
            VisualElement card = UiKit.Panel(32);
            card.name = "ConfirmCard";
            UiKit.Padding(card, 26, 40);
            card.style.width = Length.Percent(70);
            card.style.maxWidth = 1250;
            card.style.maxHeight = Length.Percent(96);
            Label title = UiKit.Heading1(vm.Title, 50);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.flexShrink = 0;
            card.Add(title);
            var body = NewScroll(); // long rows or a long warning scroll; the title and the buttons stay on the screen
            body.style.flexShrink = 1;
            var foot = new VisualElement { pickingMode = PickingMode.Ignore }; // what it comes to and its warning stay in sight, whatever the text size (the Phase 3 Editor check, C8)
            foot.style.flexShrink = 0;
            if (!string.IsNullOrEmpty(vm.Subtitle))
            {
                Label sub = UiKit.Text(vm.Subtitle, 30, UiKit.Wood, UiKit.Body);
                sub.style.unityTextAlign = TextAnchor.MiddleCenter;
                sub.style.whiteSpace = WhiteSpace.Normal;
                body.Add(sub);
            }
            bool tight = vm.Tight || vm.Rows.Count > 5 && (vm.Note ?? "").Length + (vm.Warning ?? "").Length > 120; // a build's card: its rows sit closer so its note shows whole (Sprint 51, C3)
            foreach (ConfirmRowVm row in vm.Rows)
            {
                var r = new VisualElement { pickingMode = PickingMode.Ignore };
                r.style.flexDirection = FlexDirection.Row;
                r.style.justifyContent = Justify.SpaceBetween;
                r.style.flexShrink = 0; // two lines keep their height: the card scrolls instead of squeezing them
                r.style.paddingTop = tight ? 1 : 8; r.style.paddingBottom = tight ? 1 : 8;
                r.style.borderBottomWidth = 2; r.style.borderBottomColor = UiKit.CreamDark;
                if (row.Total) { r.style.backgroundColor = UiKit.CreamDark; UiKit.Radius(r, 14); UiKit.Padding(r, 8, 14); r.style.marginTop = 8; r.style.borderBottomWidth = 0; }
                Label l = UiKit.Text(row.Label, row.Total ? 36 : tight ? 28 : 32, UiKit.Ink, row.Total ? UiKit.Heading : UiKit.Body);
                l.style.whiteSpace = WhiteSpace.Normal; l.style.flexShrink = 1;
                Label v = UiKit.Text(row.Value, row.Total ? 38 : tight ? 30 : 34, UiKit.Ink, UiKit.Heading);
                v.style.marginLeft = 20;
                Share(l, v);
                r.Add(l); r.Add(v);
                (row.Total ? foot : body).Add(r);
            }
            if (!string.IsNullOrEmpty(vm.Note))
            {
                var good = new VisualElement { pickingMode = PickingMode.Ignore };
                good.style.backgroundColor = UiKit.C("reassureBg");
                UiKit.Radius(good, 18); UiKit.Padding(good, 8, 18); good.style.marginTop = 14;
                Label g = UiKit.Text(vm.Note, tight ? 26 : 30, UiKit.C("goodInk"), UiKit.Heading);
                g.style.whiteSpace = WhiteSpace.Normal; g.style.unityTextAlign = TextAnchor.MiddleCenter;
                good.Add(g);
                foot.Add(good);
            }
            if (!string.IsNullOrEmpty(vm.Warning))
            {
                var warn = new VisualElement { pickingMode = PickingMode.Ignore };
                warn.style.backgroundColor = UiKit.C(vm.Reassure ? "reassureBg" : "warnBg");
                UiKit.Radius(warn, 18); UiKit.Padding(warn, 8, 18); warn.style.marginTop = 14;
                Label w = UiKit.Text(vm.Warning, tight ? 26 : 30, vm.Reassure ? UiKit.C("goodInk") : UiKit.Warn, UiKit.Heading);
                w.style.whiteSpace = WhiteSpace.Normal; w.style.unityTextAlign = TextAnchor.MiddleCenter;
                warn.Add(w);
                foot.Add(warn);
            }
            card.Add(body);
            card.Add(foot);
            var buttons = new VisualElement { name = "SheetActions", pickingMode = PickingMode.Ignore };
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.marginTop = 14;
            buttons.style.flexShrink = 0;
            void Close() { veil.RemoveFromHierarchy(); }
            Button safe = UiKit.MakeButton(vm.SafeLabel, vm.Reassure ? ActionLook.Secondary : ActionLook.Primary, () => { Close(); no(); });
            safe.name = "confirm:safe";
            safe.style.flexGrow = 1;
            Button go = UiKit.MakeButton(vm.GoLabel, vm.Hold ? ActionLook.Danger : ActionLook.Primary, vm.Hold ? (Action)(() => { }) : () => { Close(); yes(); });
            go.name = "confirm:go";
            go.style.flexGrow = 1;
            if (vm.Hold) HoldToAct(go, vm.HoldMillis / 1000f, () => { Close(); yes(); });
            buttons.Add(safe);
            buttons.Add(go);
            card.Add(buttons);
            if (vm.Hold)
            {
                Label hint = UiKit.Text(text("confirm.holdHint"), 26, UiKit.Wood, UiKit.Body);
                hint.style.unityTextAlign = TextAnchor.MiddleCenter; hint.style.marginTop = 6; hint.style.flexShrink = 0;
                card.Add(hint);
            }
            veil.Add(card);
            _holder.parent.Add(veil);
            card.style.scale = new Scale(new Vector3(0.8f, 0.8f, 1f));
            _tweens.Run(card, 0.2f, Ease.OutBack, k => card.style.scale = new Scale(new Vector3(0.8f + 0.2f * k, 0.8f + 0.2f * k, 1f)));
        }

        /// <summary>The red button fills left to right while it's held; lifted or cancelled early, it empties and nothing is sent.</summary>
        private void HoldToAct(Button b, float seconds, Action done)
        {
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.position = Position.Absolute;
            fill.style.left = 0; fill.style.top = 0; fill.style.bottom = 0;
            fill.style.width = Length.Percent(0);
            fill.style.backgroundColor = UiKit.C("holdFill");
            b.Insert(0, fill);
            void Reset() { _tweens.Cancel(fill); fill.style.width = Length.Percent(0); }
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                Reset();
                _tweens.Run(fill, seconds, Ease.Linear, k => fill.style.width = Length.Percent(k * 100f), done);
            });
            b.RegisterCallback<PointerUpEvent>(e => Reset());
            b.RegisterCallback<PointerCancelEvent>(e => Reset());
            b.RegisterCallback<PointerLeaveEvent>(e => Reset());
        }

        /// <summary>A card over everything (spec 007 §7, ADR 0041): a title, a sentence and its buttons; any button closes it.</summary>
        public void Card(CardVm vm, Action<string> onButton)
        {
            var veil = new VisualElement { name = "Veil" };
            UiKit.Veil(veil);
            veil.style.backgroundColor = UiKit.VeilTint;
            veil.style.justifyContent = Justify.Center;
            veil.style.alignItems = Align.Center;
            VisualElement card = UiKit.Panel(32);
            UiKit.Padding(card, 26, 40);
            card.style.maxWidth = vm.Wide ? 1600 : 1150;
            if (vm.Wide) card.style.width = Length.Percent(86);
            card.style.maxHeight = Length.Percent(96);
            Label title = UiKit.Heading1(vm.Title, 50);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.whiteSpace = WhiteSpace.Normal;
            title.style.flexShrink = 0;
            card.Add(title);
            Label text = UiKit.Text(vm.Text, 34, UiKit.Ink, UiKit.Body);
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.unityTextAlign = TextAnchor.MiddleCenter;
            text.style.marginTop = 10;
            var words0 = NewScroll(); // a long sentence scrolls; the choices and buttons stay on the screen
            words0.style.flexShrink = 1;
            words0.Add(text);
            card.Add(words0);
            // Rows to choose from (the one-business card, spec 030 §7.3): a picture, a name and its detail, and the button that answers.
            foreach (CardChoice choice in vm.Choices)
            {
                string id = choice.Id;
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.style.backgroundColor = UiKit.C("choiceBg");
                UiKit.Border(row, 3, UiKit.C("choiceEdge"));
                UiKit.Radius(row, 22);
                UiKit.Padding(row, vm.Wide ? 6 : 14, 18);
                row.style.marginTop = vm.Wide ? 8 : 14;
                row.style.flexShrink = 0;
                Sprite sprite = choice.Icon == null ? null : IconBank.Good(choice.Icon);
                if (sprite != null)
                {
                    VisualElement pic = UiKit.ListPicture(sprite, 96); // a map picture on its plate (spec 033 §3.7)
                    pic.style.marginRight = 18;
                    row.Add(pic);
                }
                var words = new VisualElement { pickingMode = PickingMode.Ignore };
                words.style.flexGrow = 1; words.style.flexShrink = 1;
                if (vm.Wide) { words.style.flexDirection = FlexDirection.Row; words.style.alignItems = Align.Center; words.style.flexWrap = Wrap.Wrap; } // one line a choice, so the sentence above has room
                words.Add(UiKit.Heading1(choice.Title, vm.Wide ? 36 : 40));
                Label detail = UiKit.Text(choice.Detail, vm.Wide ? 28 : 30, UiKit.Wood, UiKit.Body);
                detail.style.whiteSpace = WhiteSpace.Normal;
                if (vm.Wide) { detail.style.marginLeft = 20; detail.style.flexShrink = 1; }
                words.Add(detail);
                row.Add(words);
                Button pick = UiKit.MakeButton(choice.ButtonLabel, choice.Kind == ActionKind.Secondary ? ActionLook.Secondary : ActionLook.Primary, () => { veil.RemoveFromHierarchy(); onButton(id); });
                pick.name = "card:" + id;
                pick.style.marginTop = 0; pick.style.marginLeft = 18;
                pick.style.flexShrink = 0;
                if (vm.Wide) { pick.style.paddingTop = 4; pick.style.paddingBottom = 4; }
                row.Add(pick);
                card.Add(row);
            }
            if (vm.Hint != null)
            {
                Label hint = UiKit.Text(vm.Hint, 28, UiKit.Wood, UiKit.Body);
                hint.style.whiteSpace = WhiteSpace.Normal;
                hint.style.unityTextAlign = TextAnchor.MiddleCenter;
                hint.style.marginTop = 14;
                card.Add(hint);
            }
            var buttons = new VisualElement { name = "SheetActions", pickingMode = PickingMode.Ignore };
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.justifyContent = Justify.Center;
            buttons.style.marginTop = vm.Wide ? 8 : 18;
            buttons.style.flexShrink = 0;
            foreach (CardButton b in vm.Buttons)
            {
                ActionLook look = b.Kind == ActionKind.Danger ? ActionLook.Danger : b.Kind == ActionKind.Primary ? ActionLook.Primary : ActionLook.Secondary;
                string id = b.Id;
                Button button = UiKit.MakeButton(b.Label, look, () => { veil.RemoveFromHierarchy(); onButton(id); }, b.Detail);
                button.name = "card:" + id;
                buttons.Add(button);
            }
            if (vm.Buttons.Count > 0) card.Add(buttons);
            veil.Add(card);
            _holder.parent.Add(veil);
            card.style.scale = new Scale(new Vector3(0.8f, 0.8f, 1f));
            _tweens.Run(card, 0.2f, Ease.OutBack, k => card.style.scale = new Scale(new Vector3(0.8f + 0.2f * k, 0.8f + 0.2f * k, 1f)));
        }

        /// <summary>
        /// The naming card (spec 034 §3.1, Preview 44): a text box for each name with its die, the reason under a box that can't be used, and
        /// the button only once every name can be. <paramref name="check"/> re-reads the boxes at every keystroke and die roll.
        /// </summary>
        public void NameCard(NameCardVm vm, Action<NameCardVm> check, Func<string, int, string> suggest, Action<NameCardVm> submit, Action cancel)
        {
            var veil = new VisualElement { name = "Veil" };
            UiKit.Veil(veil);
            veil.style.backgroundColor = UiKit.VeilTint;
            veil.style.justifyContent = Justify.Center;
            veil.style.alignItems = Align.Center;
            VisualElement card = UiKit.Panel(32);
            UiKit.Padding(card, 26, 40);
            card.style.maxWidth = 1150;
            card.style.width = 1060;
            Label title = UiKit.Heading1(vm.Title, 50);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.whiteSpace = WhiteSpace.Normal;
            card.Add(title);
            Label text = UiKit.Text(vm.Text, 34, UiKit.Ink, UiKit.Body);
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.unityTextAlign = TextAnchor.MiddleCenter;
            text.style.marginTop = 10;
            card.Add(text);

            float labels = vm.Fields.Exists(f => f.Id == NamingCard.FamilyField) ? 250 : 190; // "Family name" is the widest (Preview 74)
            var errors = new Label[vm.Fields.Count];
            var inputs = new VisualElement[vm.Fields.Count];
            var boxes = new TextField[vm.Fields.Count];
            var buttons = new VisualElement { name = "SheetActions", pickingMode = PickingMode.Ignore };
            void Refresh()
            {
                check(vm);
                for (int i = 0; i < vm.Fields.Count; i++)
                {
                    string error = vm.Fields[i].Error;
                    errors[i].text = error ?? "";
                    errors[i].style.display = error == null ? DisplayStyle.None : DisplayStyle.Flex;
                    if (inputs[i] != null) UiKit.Border(inputs[i], 4, error == null ? UiKit.Wood : UiKit.Warn);
                }
                buttons.Clear();
                if (vm.CancelLabel != null)
                {
                    Button no = UiKit.MakeButton(vm.CancelLabel, ActionLook.Secondary, () => { veil.RemoveFromHierarchy(); cancel?.Invoke(); });
                    no.name = "card:cancel";
                    buttons.Add(no);
                }
                Button yes = UiKit.MakeButton(vm.SubmitLabel, ActionLook.Primary, () => { veil.RemoveFromHierarchy(); submit(vm); }, vm.SubmitDetail, vm.CanSubmit);
                yes.name = "card:submit";
                buttons.Add(yes);
            }

            for (int i = 0; i < vm.Fields.Count; i++)
            {
                NameFieldVm f = vm.Fields[i];
                var box = new VisualElement { pickingMode = PickingMode.Ignore };
                box.style.marginTop = 18;
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                Label label = UiKit.Heading1(f.Label, 40);
                label.style.width = labels;
                row.Add(label);
                var field = new TextField { name = "nameField:" + f.Id, value = f.Value, maxLength = 24, keyboardType = TouchScreenKeyboardType.Default };
                field.style.flexGrow = 1;
                field.style.fontSize = 44;
                field.style.marginLeft = 0;
                field.style.marginRight = 18;
                UiKit.SetFont(field, UiKit.Heading);
                VisualElement input = field.Q(className: TextField.inputUssClassName);
                if (input != null)
                {
                    input.style.backgroundColor = UiKit.C("inputBg");
                    UiKit.Radius(input, 20);
                    UiKit.Padding(input, 6, 20);
                    input.style.color = UiKit.Ink;
                }
                inputs[i] = input;
                boxes[i] = field;
                field.RegisterValueChangedCallback(e => { f.Value = e.newValue; Refresh(); });
                row.Add(field);
                int roll = 0;
                Button dice = Die(() =>
                {
                    string next = suggest(f.Id, ++roll);
                    f.Value = next;
                    for (int k = 0; k < boxes.Length; k++) boxes[k].SetValueWithoutNotify(vm.Fields[k].Value); // a family name may change with the first name (spec 048 §3.7)
                    Refresh();
                });
                dice.name = "nameDie:" + f.Id;
                row.Add(dice);
                box.Add(row);
                Label err = UiKit.Text("", 28, UiKit.Warn, UiKit.BodyBold);
                err.style.marginLeft = labels;
                err.style.marginTop = 4;
                err.style.whiteSpace = WhiteSpace.Normal;
                errors[i] = err;
                box.Add(err);
                card.Add(box);
            }

            Label hint = UiKit.Text(vm.Hint, 28, UiKit.Wood, UiKit.Body);
            hint.style.whiteSpace = WhiteSpace.Normal;
            hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            hint.style.marginTop = 18;
            card.Add(hint);
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.justifyContent = Justify.Center;
            buttons.style.marginTop = 18;
            card.Add(buttons);
            Refresh();
            veil.Add(card);
            _holder.parent.Add(veil);
            card.style.scale = new Scale(new Vector3(0.8f, 0.8f, 1f));
            _tweens.Run(card, 0.2f, Ease.OutBack, k => card.style.scale = new Scale(new Vector3(0.8f + 0.2f * k, 0.8f + 0.2f * k, 1f)));
        }

        /// <summary>The naming card's die (Preview 44): a cream face with five pips on a sand button, drawn in code.</summary>
        private static Button Die(Action roll)
        {
            var b = new Button(roll) { text = "" };
            b.style.width = 84;
            b.style.height = 84;
            b.style.marginLeft = 0;
            b.style.marginRight = 0;
            b.style.backgroundColor = UiKit.Sand;
            UiKit.Border(b, 4, UiKit.SandDark);
            b.style.borderBottomWidth = 9;
            UiKit.Radius(b, 22);
            UiKit.Padding(b, 0, 0);
            var face = new VisualElement { pickingMode = PickingMode.Ignore };
            face.style.position = Position.Absolute;
            face.style.left = 16;
            face.style.top = 13;
            face.style.width = 44;
            face.style.height = 44;
            face.style.backgroundColor = UiKit.C("inputBg");
            UiKit.Border(face, 3, UiKit.Ink);
            UiKit.Radius(face, 9);
            foreach (Vector2 p in new[] { new Vector2(8, 8), new Vector2(28, 8), new Vector2(18, 18), new Vector2(8, 28), new Vector2(28, 28) })
            {
                var pip = new VisualElement { pickingMode = PickingMode.Ignore };
                pip.style.position = Position.Absolute;
                pip.style.left = p.x - 3;
                pip.style.top = p.y - 3;
                pip.style.width = 8;
                pip.style.height = 8;
                pip.style.backgroundColor = UiKit.Ink;
                UiKit.Radius(pip, 4);
                face.Add(pip);
            }
            b.Add(face);
            return b;
        }

        /// <summary>
        /// Removes every card, letter, away card and <i>Why?</i> popup at once, without answering them (spec 031 §3: a switch to the other town, such as one a
        /// notification tap asks for, must not leave the old town's cards over the new one).
        /// </summary>
        public void DropVeils()
        {
            VisualElement r = _holder.parent;
            if (r == null) return;
            foreach (string name in new[] { "Veil", "AwayVeil", "WhyVeil" })
            {
                VisualElement v;
                while ((v = r.Q(name)) != null) v.RemoveFromHierarchy();
            }
        }

        /// <summary>True while a Why? popup (or a Codex card) is open: the Codex's toast waits for it.</summary>
        public bool WhyOpen { get { VisualElement r = _holder.parent; return r != null && r.Q("WhyVeil") != null; } }

        /// <summary>True while a card, the away card or a letter page is over the map (the letter waits for it to close).</summary>
        public bool OverlayOpen
        {
            get { VisualElement r = _holder.parent; return r != null && (r.Q("AwayVeil") != null || r.Q("Veil") != null); }
        }

        /// <summary>
        /// A page of Dadi's letter (spec 009 §7): over the map like a sheet of paper, the title, the text (scrolls if long), the
        /// signature, the footer and its buttons; any button closes it.
        /// </summary>
        public void Letter(LetterVm vm, Action<string> onButton)
        {
            var veil = new VisualElement { name = "Veil" };
            UiKit.Veil(veil);
            veil.style.backgroundColor = UiKit.VeilTint;
            veil.style.justifyContent = Justify.Center;
            veil.style.alignItems = Align.Center;
            VisualElement page = UiKit.Panel(18);
            page.name = "LetterPage";
            page.style.backgroundColor = UiKit.C("letterPaper");
            UiKit.Border(page, 4, UiKit.Sand);
            UiKit.Padding(page, 26, 44);
            page.style.width = Length.Percent(72);
            page.style.maxHeight = Length.Percent(92);
            page.Add(UiKit.Heading1(vm.Title, 50));
            var scroll = NewScroll();
            scroll.style.flexShrink = 1;
            Label text = UiKit.Text(vm.Text, 34, UiKit.Ink, UiKit.Body);
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.marginTop = 8;
            scroll.Add(text);
            Label sign = UiKit.Text(vm.Signature, 36, UiKit.Wood, UiKit.Heading);
            sign.style.unityTextAlign = TextAnchor.MiddleRight;
            sign.style.marginTop = 12;
            scroll.Add(sign);
            page.Add(scroll);
            Label footer = UiKit.Text(vm.Footer, 24, UiKit.Muted, UiKit.Body); // 5.2:1 on the letter (GreyDark was 3.5:1)
            footer.style.whiteSpace = WhiteSpace.NoWrap;
            footer.style.marginTop = 6;
            page.Add(footer);
            var buttons = new VisualElement { name = "SheetActions", pickingMode = PickingMode.Ignore };
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.alignItems = Align.Center;
            buttons.style.marginTop = 10;
            var spacer = new VisualElement { pickingMode = PickingMode.Ignore };
            spacer.style.flexGrow = 1;
            foreach (CardButton b in vm.Buttons)
            {
                ActionLook look = b.Kind == ActionKind.Primary ? ActionLook.Primary : ActionLook.Secondary;
                string id = b.Id;
                Button button = UiKit.MakeButton(b.Label, look, () => { veil.RemoveFromHierarchy(); onButton(id); });
                button.name = "letter:" + id;
                button.style.flexShrink = 0;
                // "I'll find my own way" on the left, the page's own buttons on the right.
                if (id == LetterIds.Skip) buttons.Insert(0, button);
                else buttons.Add(button);
            }
            buttons.Insert(vm.Buttons.Exists(x => x.Id == LetterIds.Skip) ? 1 : 0, spacer);
            page.Add(buttons);
            veil.Add(page);
            _holder.parent.Add(veil);
            page.style.translate = new Translate(0, 60);
            page.style.opacity = 0f;
            _tweens.Run(page, 0.3f, Ease.OutCubic, k => { page.style.translate = new Translate(0, 60 * (1f - k)); page.style.opacity = k; });
        }

        public void Close()
        {
            if (_sheet == null || _closing) return;
            _closing = true;
            VisualElement s = _sheet;
            _tweens.Run(s, 0.18f, Ease.InCubic, k => s.style.translate = new Translate(0, Length.Percent(k * 110f)), () =>
            {
                if (_sheet != s) return; // another sheet opened while this one slid away (hired: the job's page): it is open, so nothing has closed (Sprint 51)
                _holder.Remove(s); _sheet = null; _closing = false;
                if (OnClosed != null) OnClosed();
            });
        }

        /// <summary>The name of a sheet's vertical scroll (its tab rows have their own, <c>tabScroll</c>).</summary>
        public const string SheetScroll = "sheetScroll";

        private static ScrollView NewScroll()
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.name = SheetScroll; // a tab row scrolls sideways too (spec 030 §3.2): the sheet's own scroll is found by name
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            return scroll;
        }

        /// <summary>Five stars in a row: solid, then faded, then empty.</summary>
        private static VisualElement Stars(StarsVm s)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginRight = 12;
            for (int i = 0; i < 5; i++)
            {
                VisualElement star = UiKit.Icon(IconBank.Star(i < s.Solid ? 2 : i < s.Solid + s.Faded ? 1 : 0), 34);
                star.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                row.Add(star);
            }
            return row;
        }

        private VisualElement Row(LineVm line)
        {
            if (line.Banner) return BannerRow(line);
            if (line.Figures != null) return FigureTiles(line.Figures);
            if (line.Tabs != null) return line.Label == null ? TabStrip(line.Tabs, line.TabOn) : PickRow(line);
            if (line.Amount != null) return AmountRow(line);
            if (line.Meter >= 0)
            {
                var metered = new VisualElement { pickingMode = PickingMode.Ignore };
                metered.Add(PlainRow(line));
                metered.Add(Meter(line.Meter));
                return metered;
            }
            if (line.Tree != null) return FamilyTree(line.Tree);
            if (line.Advisor != null) return AdvisorLine(line.Advisor);
            if (line.Pie == null && line.Trend == null) return PlainRow(line);
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            if (line.Label != null) box.Add(PlainRow(line)); // a chart alone (Town life's approval trend) has no row above it
            if (line.Trend != null) box.Add(TrendChart(line.Trend));
            if (line.Pie != null) box.Add(PieChart(line.Pie));
            return box;
        }

        /// <summary>
        /// A boxed line across the sheet (spec 021 §7): green for "Town money: not yours", amber with a warning tone. With a note, an action and a
        /// ? it is the budget window's strip: its state, what it means, and Accept.
        /// </summary>
        /// <summary>
        /// A label and its value on one row: the shorter of the two keeps its width and the longer one wraps. Before, a long value squeezed "What adds to it" to a letter
        /// a line and broke "Afterwards" in two (Sprint 51, C2).
        /// </summary>
        private static void Share(Label label, Label value)
        {
            // The two together fit one line at any text size: a value of its own width can measure a hair short and drop its last word onto the row below.
            bool fits = label.text.Length + value.text.Length <= 56;
            bool longValue = !fits && value.text.Length > 28 && value.text.Length > label.text.Length;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.flexShrink = longValue && label.text.Length <= 28 ? 0 : 1;
            value.style.whiteSpace = longValue ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            value.style.flexShrink = longValue ? 1 : 0;
            value.style.unityTextAlign = TextAnchor.MiddleRight;
        }

        private VisualElement BannerRow(LineVm line)
        {
            bool warn = line.NoteTone == Tone.Warn;
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.backgroundColor = UiKit.C(warn ? "bannerWarnBg" : line.Dim ? "bannerDimBg" : "reassureBg");
            UiKit.Border(box, 4, warn ? UiKit.Saffron : UiKit.C(line.Dim ? "bannerDimEdge" : "goodEdge"));
            UiKit.Radius(box, 22);
            UiKit.Padding(box, 12, 22);
            box.style.marginTop = 8; box.style.marginBottom = 10;
            if (line.Note == null && line.Action == null)
            {
                box.Add(UiKit.Text(line.Label, 30, warn ? UiKit.Warn : line.Dim ? UiKit.Ink : UiKit.C("goodInk"), UiKit.BodyBold));
                return box;
            }
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.style.flexGrow = 1; text.style.flexShrink = 1;
            text.Add(UiKit.Text(line.Label, 32, warn ? UiKit.Warn : UiKit.Ink, UiKit.BodyBold));
            Label note = UiKit.Text(line.Note ?? "", 28, UiKit.Wood, UiKit.Body);
            note.style.whiteSpace = WhiteSpace.Normal;
            text.Add(note);
            box.Add(text);
            if (line.Action != null)
            {
                ActionVm a = line.Action;
                Button b = UiKit.MakeButton(a.Label, ActionLook.Primary, () => { if (OnAction != null) OnAction(a); }, null, a.Enabled);
                b.name = "banner:" + a.Id;
                b.style.marginLeft = 14; b.style.flexShrink = 0;
                box.Add(b);
            }
            AddWhyChip(box, line);
            return box;
        }

        /// <summary>Large figures side by side on tiles, each with its ?: the treasury's comes in, goes out and left over (Preview 62, ADR 0320).</summary>
        private VisualElement FigureTiles(System.Collections.Generic.List<FigureVm> figures)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexShrink = 0;
            row.style.marginTop = 6; row.style.marginBottom = 4;
            for (int i = 0; i < figures.Count; i++)
            {
                FigureVm f = figures[i];
                bool warn = f.Tone == Tone.Warn, good = f.Tone == Tone.Good;
                Color ink = warn ? UiKit.Warn : good ? UiKit.C("goodInk") : UiKit.Ink;
                var tile = new VisualElement { pickingMode = PickingMode.Ignore };
                tile.style.flexGrow = 1; tile.style.flexBasis = 0;
                tile.style.marginRight = i == figures.Count - 1 ? 0 : 16;
                tile.style.flexDirection = FlexDirection.Row;
                tile.style.alignItems = Align.Center;
                tile.style.backgroundColor = warn ? UiKit.C("warnBg") : good ? UiKit.C("reassureBg") : UiKit.CreamDark;
                UiKit.Radius(tile, 22);
                UiKit.Border(tile, 4, warn ? UiKit.Saffron : good ? UiKit.C("goodEdge") : UiKit.Sand);
                UiKit.Padding(tile, 8, 20);
                var words = new VisualElement { pickingMode = PickingMode.Ignore };
                words.style.flexGrow = 1; words.style.flexShrink = 1;
                Label name = UiKit.Text(f.Label, 28, warn || good ? ink : UiKit.Detail, UiKit.Body);
                name.style.whiteSpace = WhiteSpace.Normal;
                words.Add(name);
                Label value = UiKit.Heading1(f.Value, f.Value.Length > 11 ? 42 : 50, ink); // ten crore and more: 32,46,90,665 fits at 125% text too
                value.style.marginTop = value.style.marginBottom = -12; // Baloo's own line is tall: the tile stays low
                words.Add(value);
                tile.Add(words);
                AddWhyChip(tile, new LineVm(f.Label, f.Value, f.WhyKey, f.WhyId));
                row.Add(tile);
            }
            return row;
        }

        /// <summary>A bar under a row, filled this many percent (the mandi trolley).</summary>
        private static VisualElement Meter(int percent)
        {
            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.style.height = 22; track.style.marginTop = 4; track.style.marginBottom = 10;
            track.style.backgroundColor = UiKit.C("track");
            UiKit.Radius(track, 11);
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.height = Length.Percent(100);
            fill.style.width = Length.Percent(Mathf.Clamp(percent, 0, 100));
            fill.style.backgroundColor = UiKit.Green;
            UiKit.Radius(fill, 11);
            track.Add(fill);
            return track;
        }

        /// <summary>
        /// An amount to drag or type (the savings sheet, owner 2026-11-13): the amount box and its button, a slider with a coin to drag (the
        /// main way), its ends, and the line saying what the amount would do. Nothing is focused when it opens: the number pad comes up only
        /// when the box is tapped.
        /// </summary>
        private VisualElement AmountRow(LineVm line)
        {
            AmountVm a = line.Amount;
            bool live = a.Then != null || a.Set != null; // a row with no button of its own: the sheet is drawn again when it is let go (US-252)
            long value = !live && _amounts.TryGetValue(a.Id, out long kept) ? System.Math.Min(a.Max, System.Math.Max(a.Min, kept)) : a.Start;
            var box = new VisualElement { pickingMode = PickingMode.Ignore, name = "amount:" + a.Id };
            box.style.paddingTop = 6; box.style.paddingBottom = 10;
            box.style.borderBottomWidth = 2;
            box.style.borderBottomColor = UiKit.Hairline;

            if (!live)
            {
                Label range = UiKit.Text(line.Label, 26, UiKit.Wood, UiKit.Body);
                range.style.unityTextAlign = TextAnchor.MiddleRight;
                box.Add(range);
            }

            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.style.flexDirection = FlexDirection.Row;
            top.style.alignItems = Align.Center;
            if (live)
            {
                // A crop: its picture, its name and what it pays over the trader on the left, the kg box on the right.
                var names = new VisualElement { pickingMode = PickingMode.Ignore };
                names.style.flexGrow = 1; names.style.flexShrink = 1;
                names.Add(UiKit.Heading1(line.Label, 40));
                Label cap = UiKit.Text(line.Note ?? "", 24, UiKit.Wood, UiKit.Body);
                cap.style.whiteSpace = WhiteSpace.Normal;
                names.Add(cap);
                top.Add(WithIcon(line.Icon, 64, names));
            }
            var field = new TextField { name = "amountField:" + a.Id, keyboardType = TouchScreenKeyboardType.NumberPad };
            field.style.flexGrow = live ? 0 : 1;
            if (live) field.style.width = 250;
            field.style.marginRight = live ? 0 : 18;
            field.style.marginLeft = live ? 14 : 0;
            field.style.fontSize = live ? 36 : 44;
            UiKit.SetFont(field, UiKit.Heading);
            VisualElement input = field.Q(className: TextField.inputUssClassName);
            if (input != null)
            {
                input.style.backgroundColor = UiKit.C("inputBg");
                UiKit.Border(input, 4, UiKit.Wood);
                UiKit.Radius(input, 20);
                UiKit.Padding(input, 6, 20);
                input.style.color = UiKit.Ink;
            }
            top.Add(field);
            if (live && a.Set != null) AddWhyChip(top, line.WhyKey, line.WhyId); // a tax's ? beside its box (spec 022 §7)
            var buttonSlot = new VisualElement { pickingMode = PickingMode.Ignore };
            if (!live) top.Add(buttonSlot);
            box.Add(top);

            var slider = new VisualElement { name = "slider:" + a.Id };
            slider.style.height = 96;
            slider.style.marginLeft = slider.style.marginRight = 46; // the coin (radius 40) never clipped at either end
            slider.style.marginTop = 26;
            box.Add(slider);

            var ends = new VisualElement { pickingMode = PickingMode.Ignore };
            ends.style.flexDirection = FlexDirection.Row;
            ends.style.justifyContent = Justify.SpaceBetween;
            ends.Add(UiKit.Text(a.MinCaption, 25, UiKit.Wood, UiKit.Body));
            ends.Add(UiKit.Text(a.MaxCaption, 25, UiKit.Wood, UiKit.Body));
            box.Add(ends);
            Label note = UiKit.Text("", 28, UiKit.Ink, UiKit.BodyBold);
            note.style.whiteSpace = WhiteSpace.Normal;
            note.style.marginTop = 4;
            box.Add(note);

            string shown = null;
            string Digits(long v) { return (v / a.Scale).ToString(System.Globalization.CultureInfo.InvariantCulture); }
            float Fraction(long v) { return a.Span <= a.Min ? 1f : Mathf.Clamp01((float)(v - a.Min) / (a.Span - a.Min)); }
            void Commit()
            {
                if (!live || value == a.Start) return;
                if (a.Set != null) { if (OnAction != null) OnAction(a.Set(value)); } // a tax rate: sent when let go, from the next season (spec 022 §3.4)
                else if (OnAmountSet != null) OnAmountSet(a.Then(value));
            } // the sheet again, with the new load
            void Choose(long v, bool fromField)
            {
                if (live) v = System.Math.Max(a.Min, System.Math.Min(a.Max, v)); // a typed amount never passes the room
                value = v;
                if (!live) _amounts[a.Id] = v;
                if (!fromField) field.SetValueWithoutNotify(field.focusController?.focusedElement == field ? Digits(v) : a.Words(v));
                AmountPick pick = a.Pick(v);
                string look = pick.Action == null ? "" : pick.Action.Label + pick.Action.Enabled;
                if (pick.Action != null && look != shown) // rebuilt only when it changes: leaving the box mustn't swap the button under the finger tapping it
                {
                    shown = look;
                    buttonSlot.Clear();
                    buttonSlot.Add(UiKit.MakeButton(pick.Action.Label, a.Id == "out" ? ActionLook.Secondary : ActionLook.Primary,
                    () => { ActionVm go = a.Pick(value).Action; _amounts.Remove(a.Id); if (OnAction != null) OnAction(go); }, null, pick.Action.Enabled)); // each move starts afresh
                }
                note.text = pick.Note ?? "";
                note.style.color = pick.Tone == Tone.Warn ? UiKit.Warn : pick.Tone == Tone.Good ? UiKit.GreenDark : UiKit.Ink;
                slider.MarkDirtyRepaint();
            }

            Color track = UiKit.C("track"), fill = a.Id == "out" ? UiKit.Sand : UiKit.Green;
            Color amber = UiKit.C("amber");
            slider.generateVisualContent += mgc =>
            {
                var p = mgc.painter2D;
                Rect r = slider.contentRect;
                float y = r.height * 0.62f, x0 = 0f, x1 = r.width, x = Mathf.Lerp(x0, x1, Fraction(value));
                p.lineCap = LineCap.Round;
                p.lineWidth = 22f; p.strokeColor = UiKit.SandDark;
                p.BeginPath(); p.MoveTo(new Vector2(x0, y)); p.LineTo(new Vector2(x1, y)); p.Stroke();
                p.lineWidth = 16f; p.strokeColor = track;
                p.BeginPath(); p.MoveTo(new Vector2(x0, y)); p.LineTo(new Vector2(x1, y)); p.Stroke();
                p.lineWidth = 16f; p.strokeColor = fill;
                p.BeginPath(); p.MoveTo(new Vector2(x0, y)); p.LineTo(new Vector2(Mathf.Max(x0 + 1f, x), y)); p.Stroke();
                if (a.Max < a.Span) // room the other loads hold: a darker stretch the coin can't enter
                {
                    float held = Mathf.Lerp(x0, x1, Fraction(a.Max));
                    p.lineWidth = 16f; p.strokeColor = UiKit.Grey;
                    p.BeginPath(); p.MoveTo(new Vector2(held, y)); p.LineTo(new Vector2(x1, y)); p.Stroke();
                }
                if (a.Mark >= 0)
                {
                    float m = Mathf.Lerp(x0, x1, Fraction(a.Mark));
                    p.lineCap = LineCap.Butt; p.lineWidth = 6f; p.strokeColor = amber;
                    p.BeginPath(); p.MoveTo(new Vector2(m, y - 34f)); p.LineTo(new Vector2(m, y + 34f)); p.Stroke();
                    p.lineCap = LineCap.Round;
                }
                p.fillColor = UiKit.C("pickLow");
                p.BeginPath(); p.Arc(new Vector2(x, y + 4f), 40f, 0f, 360f); p.Fill();
                p.fillColor = UiKit.C("pickMid");
                p.BeginPath(); p.Arc(new Vector2(x, y), 36f, 0f, 360f); p.Fill();
                p.fillColor = UiKit.C("pickHigh");
                p.BeginPath(); p.Arc(new Vector2(x - 8f, y - 8f), 16f, 0f, 360f); p.Fill();
            };
            if (a.Mark >= 0)
            {
                Label mark = UiKit.Text(a.MarkCaption, 24, UiKit.SaffronInk, UiKit.BodyBold); // the line amber, its words darker (amber on cream was 2.8:1)
                mark.pickingMode = PickingMode.Ignore;
                mark.style.position = Position.Absolute;
                mark.style.top = -30;
                mark.style.left = Length.Percent(Mathf.Clamp(Fraction(a.Mark) * 100f, 0f, 70f));
                slider.Add(mark);
            }

            // Drag: the coin follows the finger in steps; the scroll view doesn't take the drag (the pointer is captured).
            long At(Vector2 local) { return a.Snap(a.Min + (long)((a.Span - a.Min) * (double)Mathf.Clamp01(local.x / Mathf.Max(1f, slider.contentRect.width)))); }
            slider.RegisterCallback<PointerDownEvent>(e =>
            {
                field.Blur();
                slider.CapturePointer(e.pointerId);
                Choose(At(e.localPosition), false);
                e.StopPropagation();
            });
            slider.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!slider.HasPointerCapture(e.pointerId)) return;
                long v = At(e.localPosition);
                if (v != value) Choose(v, false);
                e.StopPropagation();
            });
            slider.RegisterCallback<PointerUpEvent>(e => { if (slider.HasPointerCapture(e.pointerId)) { slider.ReleasePointer(e.pointerId); Commit(); } e.StopPropagation(); });

            // Type: any whole number of coins; the slider follows. The box only takes focus when tapped.
            field.RegisterValueChangedCallback(e =>
            {
                string digits = System.Text.RegularExpressions.Regex.Replace(e.newValue ?? "", "[^0-9]", "");
                if (digits.Length > 9) digits = digits.Substring(0, 9); // more than any cash: the line says the most you can
                if (digits != e.newValue) field.SetValueWithoutNotify(digits);
                long whole = digits.Length == 0 ? 0 : long.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
                Choose(whole * a.Scale, true);
            });
            field.RegisterCallback<FocusInEvent>(_ => { _typing = true; field.SetValueWithoutNotify(Digits(value)); }); // plain digits to edit
            field.RegisterCallback<FocusOutEvent>(_ =>
            {
                _typing = false;
                Choose(string.IsNullOrEmpty(field.value) ? a.Start : value, false); // back to "32,000 coins"
                Commit();
            });
            Choose(value, false);
            return box;
        }

        /// <summary>A pie slice's colour by its key (spec 014's budgets, spec 019's wealth), from the skin's <c>slice.*</c> colours.</summary>
        private static Color SliceColour(string key)
        {
            foreach (string n in UiKit.Skin.ColourNames) if (n == "slice." + key) return UiKit.C(n);
            return UiKit.Grey;
        }

        /// <summary>Net worth's trend (spec 019 §3.2): a line over a tan field with a dot on each close, the first and last captions under it.</summary>
        private static VisualElement TrendChart(TrendVm trend)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.paddingTop = 8; box.style.paddingBottom = 8;
            var chart = new VisualElement { pickingMode = PickingMode.Ignore };
            chart.style.height = 190;
            chart.style.backgroundColor = UiKit.CreamDark;
            UiKit.Radius(chart, 18);
            chart.generateVisualContent += mgc =>
            {
                var p = mgc.painter2D;
                Rect r = chart.contentRect;
                long lo = long.MaxValue, hi = long.MinValue;
                foreach (long v in trend.Values) { if (v < lo) lo = v; if (v > hi) hi = v; }
                if (hi == lo) { hi++; lo--; }
                int n = trend.Values.Count;
                const float pad = 26f;
                Vector2 At(int i) => new Vector2(pad + (r.width - 2 * pad) * i / Mathf.Max(1, n - 1), r.height - pad - (r.height - 2 * pad) * (float)(trend.Values[i] - lo) / (hi - lo));
                p.strokeColor = UiKit.Green;
                p.lineWidth = 8f;
                p.lineJoin = LineJoin.Round;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                for (int i = 0; i < n; i++) { if (i == 0) p.MoveTo(At(i)); else p.LineTo(At(i)); }
                p.Stroke();
                p.fillColor = UiKit.Green;
                for (int i = 0; i < n; i++) { p.BeginPath(); p.Arc(At(i), 11f, 0f, 360f); p.Fill(); }
            };
            box.Add(chart);
            var caps = new VisualElement { pickingMode = PickingMode.Ignore };
            caps.style.flexDirection = FlexDirection.Row;
            caps.style.justifyContent = Justify.SpaceBetween;
            caps.style.marginTop = 4;
            caps.Add(UiKit.Text(trend.FirstCaption, 24, UiKit.Wood, UiKit.Body));
            caps.Add(UiKit.Text(trend.LastCaption, 24, UiKit.Wood, UiKit.Body));
            box.Add(caps);
            return box;
        }

        /// <summary>A household's budget (spec 014 §7): a pie drawn with the vector painter, and its legend beside it.</summary>
        private static VisualElement PieChart(System.Collections.Generic.List<PieSliceVm> slices)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.paddingTop = row.style.paddingBottom = 8;
            var pie = new VisualElement { pickingMode = PickingMode.Ignore };
            pie.style.width = 200; pie.style.height = 200; pie.style.flexShrink = 0;
            pie.style.marginRight = 30;
            pie.generateVisualContent += mgc =>
            {
                var p = mgc.painter2D;
                Vector2 c = pie.contentRect.center;
                float r = Mathf.Min(pie.contentRect.width, pie.contentRect.height) * 0.5f - 3f;
                int total = 0;
                foreach (PieSliceVm sl in slices) total += sl.Percent;
                float at = -90f;
                foreach (PieSliceVm sl in slices)
                {
                    float sweep = total == 0 ? 0 : 360f * sl.Percent / total;
                    if (sweep <= 0f) continue;
                    p.fillColor = SliceColour(sl.Colour);
                    p.BeginPath();
                    p.MoveTo(c);
                    p.Arc(c, r, at, at + sweep);
                    p.ClosePath();
                    p.Fill();
                    at += sweep;
                }
                p.strokeColor = UiKit.Cream;
                p.lineWidth = 3f;
                p.BeginPath();
                p.Arc(c, r, 0f, 360f);
                p.Stroke();
            };
            row.Add(pie);
            var legend = new VisualElement { pickingMode = PickingMode.Ignore };
            legend.style.flexGrow = 1;
            legend.style.flexDirection = FlexDirection.Row;
            legend.style.flexWrap = Wrap.Wrap;
            bool one = false; // crore figures don't fit two to a line: one ran into the next slice's colour (Sprint 51, C5)
            foreach (PieSliceVm sl in slices) one |= sl.Label.Length + sl.Value.Length > 27;
            foreach (PieSliceVm sl in slices)
            {
                var item = new VisualElement { pickingMode = PickingMode.Ignore };
                item.style.flexDirection = FlexDirection.Row;
                item.style.alignItems = Align.Center;
                item.style.width = Length.Percent(one ? 100 : 50);
                item.style.marginBottom = 6;
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.style.width = 28; dot.style.height = 28; dot.style.marginRight = 12; dot.style.flexShrink = 0;
                dot.style.backgroundColor = SliceColour(sl.Colour);
                UiKit.Radius(dot, 8);
                item.Add(dot);
                item.Add(UiKit.Text(sl.Label + " " + sl.Percent + "% · " + sl.Value, 28, UiKit.Ink, UiKit.Body));
                legend.Add(item);
            }
            row.Add(legend);
            return row;
        }

        /// <summary>
        /// The household's own family (spec 014 §7): a row per generation, centred, a spouse joined by a line, a short stem between
        /// generations; a tap on anyone opens their card.
        /// </summary>
        private VisualElement FamilyTree(FamilyTreeVm tree)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.alignItems = Align.Center;
            box.style.paddingTop = 10; box.style.paddingBottom = 10;
            box.style.marginBottom = 6;
            box.style.backgroundColor = UiKit.CreamDark;
            UiKit.Radius(box, 26);
            for (int g = 0; g < tree.Generations.Count; g++)
            {
                if (g > 0)
                {
                    var stem = new VisualElement { pickingMode = PickingMode.Ignore };
                    stem.style.width = 5; stem.style.height = 26; stem.style.backgroundColor = UiKit.Wood;
                    box.Add(stem);
                }
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.style.justifyContent = Justify.Center;
                foreach (TreePersonVm p in tree.Generations[g])
                {
                    if (p.SpouseOfPrevious)
                    {
                        var tie = new VisualElement { pickingMode = PickingMode.Ignore };
                        tie.style.width = 40; tie.style.height = 5; tie.style.backgroundColor = UiKit.Wood;
                        row.Add(tie);
                    }
                    else if (row.childCount > 0)
                    {
                        var gap = new VisualElement { pickingMode = PickingMode.Ignore };
                        gap.style.width = 34;
                        row.Add(gap);
                    }
                    long id = p.CitizenId;
                    var person = new Button(() => { if (OnOpenRow != null) OnOpenRow(id == Sim.Core.People.Citizen.FounderId ? new SheetRequest("Founder", 0) : new SheetRequest("Citizen", id)); }) { text = "", name = "tree:" + id }; // you are not a citizen: your place opens your own sheet
                    person.style.flexDirection = FlexDirection.Row;
                    person.style.alignItems = Align.Center;
                    person.style.backgroundColor = UiKit.Cream;
                    UiKit.Radius(person, 22);
                    UiKit.Border(person, 3, UiKit.Sand);
                    UiKit.Padding(person, 4, 14);
                    person.style.marginLeft = person.style.marginRight = 0;
                    Sprite face = Thumbnail(p.Icon);
                    if (face != null)
                    {
                        VisualElement pic = UiKit.Icon(face, 64);
                        pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                        pic.style.marginRight = 8;
                        pic.pickingMode = PickingMode.Ignore;
                        person.Add(pic);
                    }
                    Label name = UiKit.Text(p.Text, 30, UiKit.Ink, UiKit.Heading);
                    name.pickingMode = PickingMode.Ignore;
                    person.Add(name);
                    row.Add(person);
                }
                box.Add(row);
            }
            return box;
        }

        /// <summary>A choice among the rows with its name at the left ("Where", "Who pays"), its options beside it (Preview 63).</summary>
        private VisualElement PickRow(LineVm line)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.flexShrink = 0;
            Label name = UiKit.Heading1(line.Label, 36, UiKit.Wood);
            name.style.width = line.WhyKey == null ? 210 : 270; name.style.flexShrink = 0; // a setting's name is longer ("Atta laddoo, kg a day", Preview 65)
            name.style.whiteSpace = WhiteSpace.Normal;
            row.Add(name);
            VisualElement strip = TabStrip(line.Tabs, line.TabOn, line.WhyKey == null ? 28 : 16); // up to five beside the name
            strip.style.flexGrow = 1; strip.style.flexShrink = 1; strip.style.flexBasis = 0;
            row.Add(strip);
            AddWhyChip(row, line);
            if (line.Note == null) return row;
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.Add(row);
            Label note = UiKit.Text(line.Note, 28, line.NoteTone == Tone.Warn ? UiKit.Warn : UiKit.Wood, UiKit.Body);
            note.style.whiteSpace = WhiteSpace.Normal;
            box.Add(note);
            return box;
        }

        /// <summary>The name of a tab row's sideways scroll (spec 030 §3.2).</summary>
        public const string TabScroll = "tabScroll";

        /// <summary>
        /// Tabs over the rows (People: Workers and Town): the showing one filled, the others plain buttons. Tabs are as wide as their words and
        /// share the row when they fit; a row that doesn't fit scrolls sideways with a fade at each edge that has more, and opens with the
        /// showing tab in view (spec 030 §3.2: the Hiring board's seven roles ran past the sheet).
        /// </summary>
        private VisualElement TabStrip(System.Collections.Generic.List<ActionVm> tabs, string showing, float side = 28)
        {
            var holder = new VisualElement { pickingMode = PickingMode.Ignore };
            holder.style.marginTop = 10;
            var scroll = new ScrollView(ScrollViewMode.Horizontal) { name = TabScroll };
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            scroll.contentContainer.style.flexDirection = FlexDirection.Row;
            scroll.contentContainer.style.flexGrow = 1;
            Button current = null;
            for (int i = 0; i < tabs.Count; i++)
            {
                ActionVm tab = tabs[i];
                bool on = tab.Id == showing;
                Button b = UiKit.MakeButton(tab.Label, on ? ActionLook.Primary : ActionLook.Secondary, () => { if (!on && OnAction != null) OnAction(tab); }, tab.Detail, tab.Enabled || on);
                b.name = tab.Id;
                b.style.minWidth = 0;
                b.style.flexGrow = 1; b.style.flexShrink = 0;
                b.style.paddingLeft = side; b.style.paddingRight = side;
                b.style.marginTop = 0; b.style.marginRight = i == tabs.Count - 1 ? 0 : 14;
                if (tab.Detail != null)
                {
                    b.style.paddingTop = 4; b.style.paddingBottom = 4; // two lines in a one-line button's height: five settings fit a phone (Preview 65)
                    Label title = b.Q<Label>(UiKit.TitleName);
                    title.style.marginTop = -10; title.style.marginBottom = -14;
                }
                scroll.Add(b);
                if (on) current = b;
            }
            holder.Add(scroll);
            VisualElement left = UiKit.EdgeFade(true), right = UiKit.EdgeFade(false);
            holder.Add(left);
            holder.Add(right);
            void Fades()
            {
                // The scroller's own range: the content container reports the viewport's width however far the tabs run on.
                float max = scroll.horizontalScroller.highValue;
                float x = scroll.horizontalScroller.value;
                left.style.display = max > 2f && x > 2f ? DisplayStyle.Flex : DisplayStyle.None;
                right.style.display = max > 2f && x < max - 2f ? DisplayStyle.Flex : DisplayStyle.None;
            }
            scroll.horizontalScroller.valueChanged += _ => Fades();
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Fades());
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Fades());
            left.style.display = right.style.display = DisplayStyle.None;
            scroll.schedule.Execute(Fades).StartingIn(50); // once the first layout has set the range
            if (current != null)
                scroll.schedule.Execute(() => { if (!(scroll.userData is string)) scroll.ScrollTo(current); }).StartingIn(80); // after layout; a refresh keeps the offset it had
            return holder;
        }

        /// <summary>
        /// An advisor's line (spec 018 §3.4): on the season report a panel under the title (portrait, name and role, the quote); under an
        /// alert one indented line, "Name: “…”", with a small portrait. Only words: nothing to tap.
        /// </summary>
        private static VisualElement AdvisorLine(AdvisorVm a)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore, name = "advisor" };
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            VisualElement portrait = UiKit.Icon(IconBank.Good(a.Portrait), a.Compact ? 72 : 128);
            portrait.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            portrait.style.flexShrink = 0;
            portrait.style.marginRight = a.Compact ? 14 : 24;
            box.Add(portrait);
            var words = new VisualElement { pickingMode = PickingMode.Ignore };
            words.style.flexShrink = 1;
            words.style.flexGrow = 1;
            if (!a.Compact) words.Add(UiKit.Text(a.Who, 32, UiKit.Wood, UiKit.Heading));
            Label text = UiKit.Text(a.Text, a.Compact ? 29 : 31, UiKit.Ink, UiKit.Body);
            text.style.whiteSpace = WhiteSpace.Normal;
            words.Add(text);
            box.Add(words);
            if (a.Compact)
            {
                box.style.marginLeft = 40;
                box.style.paddingTop = box.style.paddingBottom = 4;
                box.style.borderBottomWidth = 2;
                box.style.borderBottomColor = UiKit.Hairline;
                return box;
            }
            box.style.backgroundColor = UiKit.CreamDark;
            UiKit.Border(box, 3, UiKit.Wood);
            UiKit.Radius(box, 24);
            UiKit.Padding(box, 14, 24);
            box.style.marginTop = 6;
            box.style.marginBottom = 12;
            return box;
        }

        /// <summary>
        /// One thing in a list you compare (the Businesses hub, Preview 67): picture, name with its stars and tag, a small line under it, its figure at
        /// the right with what it means, the ? and one button. The total over them is the same without the picture, in wood over a rule.
        /// </summary>
        private VisualElement CompactRow(LineVm line)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.flexShrink = 0;
            row.style.paddingTop = row.style.paddingBottom = 4;
            row.style.borderBottomWidth = line.Total ? 3 : 2;
            row.style.borderBottomColor = line.Total ? UiKit.Wood : UiKit.Hairline;
            Tappable(row, line);
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.style.flexGrow = 1; text.style.flexShrink = 1;
            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.style.flexDirection = FlexDirection.Row;
            top.style.alignItems = Align.Center;
            Label name = UiKit.Heading1(line.Label, 36, line.Total ? UiKit.Wood : UiKit.Ink);
            name.style.marginTop = name.style.marginBottom = -6; // Baloo's own line is tall: the row stays low
            top.Add(name);
            if (line.Aside != null)
            {
                Label aside = UiKit.Text(line.Aside, 26, UiKit.Wood, UiKit.BodyBold);
                aside.style.marginLeft = 14;
                top.Add(aside);
            }
            if (line.Tag != null)
            {
                Label tag = UiKit.Text(line.Tag, 24, UiKit.White, UiKit.Heading);
                tag.name = "tag";
                tag.style.backgroundColor = UiKit.SaffronInk;
                tag.style.marginLeft = 14;
                UiKit.Radius(tag, 16);
                UiKit.Padding(tag, 0, 14);
                top.Add(tag);
            }
            text.Add(top);
            if (line.Note != null)
            {
                Label note = UiKit.Text(line.Note, 27, line.NoteTone == Tone.Warn ? UiKit.Warn : UiKit.Detail, line.NoteTone == Tone.Warn ? UiKit.BodyBold : UiKit.Body);
                note.style.whiteSpace = WhiteSpace.Normal;
                text.Add(note);
            }
            VisualElement left = line.Icon == null ? text : WithIcon(line.Icon, 76, text);
            left.style.flexGrow = 1; left.style.flexShrink = 1; left.style.flexBasis = 0;
            row.Add(left);
            Color ink = line.ValueTone == Tone.Warn ? UiKit.Warn : line.ValueTone == Tone.Good ? UiKit.GreenDark : UiKit.Ink;
            var right = new VisualElement { pickingMode = PickingMode.Ignore };
            right.style.alignItems = Align.FlexEnd;
            right.style.flexShrink = 0;
            right.style.marginLeft = 16;
            Label value = UiKit.Heading1(line.Value, 36, ink);
            value.style.marginTop = value.style.marginBottom = -6;
            right.Add(value);
            if (line.ValueNote != null) right.Add(UiKit.Text(line.ValueNote, 24, line.ValueTone == Tone.Plain ? UiKit.Detail : ink, UiKit.Body));
            row.Add(right);
            AddWhyChip(row, line);
            if (line.Action != null)
            {
                VisualElement button = ActionColumn(line.Action);
                button.style.flexShrink = 0;
                button.style.maxWidth = 250;
                Button b = button.Q<Button>();
                b.style.minWidth = 180; b.style.marginTop = 0; b.style.marginRight = 0;
                row.Add(button);
            }
            return row;
        }

        /// <summary>A button as wide as the sheet, and the line under it ("20 of 294 families"; US-343, Preview 75).</summary>
        private VisualElement WideRow(LineVm line)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.marginTop = 14; box.style.marginBottom = 8;
            ActionVm a = line.Wide;
            Button b = UiKit.MakeButton(a.Label, ActionLook.Secondary, () => { if (OnAction != null) OnAction(a); }, a.Detail, a.Enabled);
            b.name = "wide:" + a.Id;
            b.style.marginLeft = 0; b.style.marginRight = 16; // as wide as the rows
            box.Add(b);
            if (line.Label != null)
            {
                Label under = UiKit.Text(line.Label, 32, UiKit.Wood, UiKit.Body);
                under.style.marginTop = 6;
                box.Add(under);
            }
            return box;
        }

        /// <summary>The box a sheet is searched with, over its rows (Find a family): the rows change with every letter, and the box keeps its keyboard.</summary>
        private VisualElement SearchBox(SearchVm search, ScrollView rows)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.flexShrink = 0;
            row.style.marginTop = 10;
            var field = new TextField { name = "searchField", value = search.Text, maxLength = 24, keyboardType = TouchScreenKeyboardType.Default };
            field.textEdition.placeholder = search.Hint;
            field.textEdition.hidePlaceholderOnFocus = false;
            field.style.flexGrow = 1;
            field.style.fontSize = 44;
            field.style.marginLeft = 0; field.style.marginRight = 18;
            UiKit.SetFont(field, UiKit.Heading);
            VisualElement input = field.Q(className: TextField.inputUssClassName);
            if (input != null)
            {
                input.style.backgroundColor = UiKit.C("inputBg");
                UiKit.Border(input, 4, UiKit.Wood);
                UiKit.Radius(input, 20);
                UiKit.Padding(input, 6, 20);
                input.style.color = string.IsNullOrEmpty(search.Text) ? UiKit.Grey : UiKit.Ink; // the hint is paler than what is typed
            }
            void Look(string text)
            {
                if (input != null) input.style.color = string.IsNullOrEmpty(text) ? UiKit.Grey : UiKit.Ink;
                rows.contentContainer.Clear();
                foreach (LineVm l in search.Find(text)) rows.Add(Row(l));
                rows.scrollOffset = Vector2.zero;
                if (OnSearch != null) OnSearch(text);
            }
            field.RegisterValueChangedCallback(e => Look(e.newValue));
            field.RegisterCallback<FocusInEvent>(_ => _typing = true);
            field.RegisterCallback<FocusOutEvent>(_ => _typing = false);
            field.RegisterCallback<DetachFromPanelEvent>(_ => _typing = false); // a family opened from the rows takes the box away without a focus-out
            row.Add(field);
            Button clear = UiKit.MakeButton(search.ClearLabel, ActionLook.Secondary, () => { field.value = ""; field.Focus(); });
            clear.name = "searchClear";
            clear.style.marginRight = 16;
            row.Add(clear);
            if (string.IsNullOrEmpty(search.Text)) field.schedule.Execute(() => field.Focus()).ExecuteLater(260); // once the sheet has slid in: ready to type
            return row;
        }

        private VisualElement PlainRow(LineVm line)
        {
            if (line.Buttons != null) return PictureButtons(line.Buttons);
            if (line.Wide != null) return WideRow(line);
            if (line.Total || line.ValueRight && line.Action != null) return CompactRow(line);
            if (line.IsHeader)
            {
                // A section heading: a wood title with a rule under it, a little air above.
                Label h = UiKit.Heading1(line.Label, 40, UiKit.Wood);
                if (line.Value != null) // its total at the right edge (the treasury's money in and out)
                {
                    var totalled = new VisualElement { pickingMode = PickingMode.Ignore };
                    totalled.style.flexDirection = FlexDirection.Row;
                    totalled.style.justifyContent = Justify.SpaceBetween;
                    totalled.style.marginTop = 18;
                    totalled.style.borderBottomWidth = 3;
                    totalled.style.borderBottomColor = UiKit.Wood;
                    totalled.Add(h);
                    totalled.Add(UiKit.Heading1(line.Value, 40, UiKit.Wood));
                    return totalled;
                }
                if (line.Icon == null)
                {
                    h.style.marginTop = 18;
                    h.style.borderBottomWidth = 3;
                    h.style.borderBottomColor = UiKit.Wood;
                    return h;
                }
                VisualElement withIcon = WithIcon(line.Icon, 56, h); // a Codex group under its icon (spec 018 §7)
                withIcon.style.marginTop = 18;
                withIcon.style.borderBottomWidth = 3;
                withIcon.style.borderBottomColor = UiKit.Wood;
                return withIcon;
            }
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.alignItems = Align.Center;
            row.style.paddingTop = row.style.paddingBottom = 6;
            row.style.borderBottomWidth = 2;
            row.style.borderBottomColor = UiKit.Hairline;
            Tappable(row, line);
            if (line.Action == null && line.Note == null && line.Badge == null)
            {
                Label name = UiKit.Text(line.Label, 31, UiKit.Ink, UiKit.Body);
                bool noValue = string.IsNullOrEmpty(line.Value), wide = line.Label.Length >= 28 || line.Stars.HasValue;
                if (wide)
                {
                    // A long plain line (Savings: "Interest is Other money, not farm profit…") takes the width left after its value and the ? chip:
                    // at its full text width it pushed the ? off the sheet's edge, out of reach.
                    name.style.flexBasis = 0; name.style.flexGrow = 1; name.style.flexShrink = 1; name.style.minWidth = 0; name.style.whiteSpace = WhiteSpace.Normal;
                }
                VisualElement nameBox = WithIcon(line.Icon, 56, name);
                if (nameBox != name) { nameBox.style.minWidth = 0; if (wide) { nameBox.style.flexGrow = 1; nameBox.style.flexBasis = 0; nameBox.style.flexShrink = 1; } }
                row.Add(nameBox);
                Label v = UiKit.Text(line.Value, 33, UiKit.Ink, UiKit.Heading);
                v.style.unityTextAlign = TextAnchor.MiddleRight;
                v.style.flexShrink = 1;
                v.style.flexGrow = wide ? 0 : 1; // right-aligned against the ? chip, not floating mid-row; beside a wide name it keeps its own width
                if (wide) v.style.maxWidth = Length.Percent(line.Stars.HasValue ? 100 : 60); // two long halves: neither squeezes the other out
                v.style.marginLeft = noValue ? 0 : 24;
                if (line.Stars.HasValue)
                {
                    var right = new VisualElement { pickingMode = PickingMode.Ignore };
                    right.style.flexDirection = FlexDirection.Row;
                    right.style.alignItems = Align.Center;
                    right.style.maxWidth = Length.Percent(66);
                    right.style.marginLeft = 16;
                    right.Add(Stars(line.Stars.Value));
                    right.Add(v);
                    row.Add(right);
                }
                else row.Add(v);
                AddWhyChip(row, line);
                return row;
            }
            if (line.ValueRight && line.Action == null && line.Badge == null)
            {
                // An amount in a list under its total: the name and a small note, the amount at the right edge (Preview 62).
                var named = new VisualElement { pickingMode = PickingMode.Ignore };
                named.style.flexBasis = 0; named.style.flexGrow = 1; named.style.flexShrink = 1;
                Label what = UiKit.Text(line.Label, 33, UiKit.Ink, UiKit.Body), small = UiKit.Text(line.Note, 27, line.NoteTone == Tone.Warn ? UiKit.Warn : UiKit.Detail, UiKit.Body);
                what.style.whiteSpace = small.style.whiteSpace = WhiteSpace.Normal;
                named.Add(what); named.Add(small);
                row.Add(named);
                Label amount = UiKit.Text(line.Value, 33, UiKit.Ink, UiKit.Heading);
                amount.style.marginLeft = 24;
                row.Add(amount);
                if (line.Dim) named.style.opacity = amount.style.opacity = 0.55f;
                AddWhyChip(row, line);
                return row;
            }
            // A row with its own button (the store's Sell): name and details on the left, the button on the right.
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.style.flexShrink = 1;
            text.style.flexGrow = 1; // the full width up to the ? chip: a wrapped note measured narrower than its value spilled into the next row
            if (line.Tag == null) text.Add(UiKit.Heading1(line.Label, 40));
            else
            {
                // Not yet looked at (a Codex card's New): an orange tag right after the name.
                var named = new VisualElement { pickingMode = PickingMode.Ignore };
                named.style.flexDirection = FlexDirection.Row;
                named.style.alignItems = Align.Center;
                named.Add(UiKit.Heading1(line.Label, 40));
                Label tag = UiKit.Text(line.Tag, 26, UiKit.White, UiKit.Heading);
                tag.name = "tag";
                tag.style.backgroundColor = UiKit.SaffronInk; // white on saffron was 2.6:1
                tag.style.marginLeft = 14;
                UiKit.Radius(tag, 18);
                UiKit.Padding(tag, 2, 16);
                named.Add(tag);
                text.Add(named);
            }
            if (line.Stars.HasValue)
            {
                var starLine = new VisualElement { pickingMode = PickingMode.Ignore };
                starLine.style.flexDirection = FlexDirection.Row;
                starLine.style.alignItems = Align.Center;
                starLine.Add(Stars(line.Stars.Value));
                Label value = UiKit.Text(line.Value, 30, UiKit.Wood, UiKit.Body);
                value.style.flexShrink = 1; value.style.flexBasis = 0; value.style.flexGrow = 1; value.style.whiteSpace = WhiteSpace.Normal; // at Large text it wraps beside the stars
                starLine.Add(value);
                text.Add(starLine);
            }
            else if (!string.IsNullOrEmpty(line.Value) || line.Note == null) text.Add(UiKit.Text(line.Value, 30, UiKit.Wood, UiKit.Body)); // a row with a note and no value has no empty line in between
            if (line.Note != null)
            {
                // The row's state (an order: when to sow, what's fresh, how much is delivered), in its colour.
                Label note = UiKit.Text(line.Note, 30, line.NoteTone == Tone.Good ? UiKit.GreenDark : line.NoteTone == Tone.Warn ? UiKit.Warn : UiKit.Ink, UiKit.Heading);
                note.style.whiteSpace = WhiteSpace.Normal;
                note.style.marginTop = 2;
                text.Add(note);
            }
            VisualElement left = WithIcon(line.Icon, 84, text);
            left.style.flexGrow = 1; // the ? chip and the button sit together on the right
            if (line.Dim) left.style.opacity = 0.55f; // not yet reached (a milestone)
            row.Add(left);
            AddWhyChip(row, line);
            if (line.Badge != null)
            {
                // Something done ("Delivered"): a green tag where the button was.
                Label tag = UiKit.Text(line.Badge, 32, UiKit.White, UiKit.Heading);
                tag.name = "badge";
                tag.style.backgroundColor = line.NoteTone == Tone.Warn ? UiKit.SaffronInk : UiKit.GreenDark; // "Missed" is not good news
                tag.style.flexShrink = 0;
                tag.style.minWidth = 350;
                tag.style.unityTextAlign = TextAnchor.MiddleCenter;
                UiKit.Radius(tag, 24);
                UiKit.Padding(tag, 10, 24);
                row.Add(tag);
            }
            else if (line.Action != null)
            {
                if (line.Also != null)
                {
                    VisualElement also = ActionColumn(line.Also);
                    also.style.alignItems = Align.FlexEnd;
                    also.style.flexShrink = 0;
                    also.Q<Button>().style.minWidth = 200;
                    row.Add(also);
                }
                VisualElement button = ActionColumn(line.Action);
                button.style.alignItems = Align.FlexEnd;
                button.style.flexShrink = 0;
                if (line.Also != null) button.Q<Button>().style.minWidth = 200;
                row.Add(button);
            }
            return row;
        }

        /// <summary>
        /// Big picture buttons side by side (the Store's shortcuts, ADR 0059 §2): a picture, what it opens, a line under it, and a
        /// red count in the corner when there's something waiting.
        /// </summary>
        private VisualElement PictureButtons(System.Collections.Generic.List<ActionVm> actions)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginTop = 14; row.style.marginBottom = 8;
            foreach (ActionVm a in actions)
            {
                ActionVm action = a;
                var b = new Button(() => { if (OnAction != null) OnAction(action); }) { text = "", name = "tile:" + a.Id };
                b.SetEnabled(a.Enabled); // greyed, its reason in place of the detail (a hut with no room or cash)
                b.style.flexGrow = 1; b.style.flexBasis = 0;
                b.style.marginLeft = 0; b.style.marginRight = 16;
                b.style.flexDirection = FlexDirection.Row;
                b.style.alignItems = Align.Center;
                b.style.backgroundColor = a.Chosen ? UiKit.Gold : UiKit.CreamDark; // the setting you have, among a row of choices
                UiKit.Radius(b, 26);
                UiKit.Border(b, 4, a.Chosen ? UiKit.SandDark : UiKit.Sand);
                UiKit.Padding(b, 14, 18);
                Sprite pic = Thumbnail(a.Icon);
                VisualElement icon = null;
                if (pic != null)
                {
                    icon = UiKit.ListPicture(pic, 92); // a map picture on its plate (spec 033 §3.7, gap 1)
                    icon.style.marginRight = 16;
                    icon.style.flexShrink = 0;
                    icon.pickingMode = PickingMode.Ignore;
                    b.Add(icon);
                }
                var words = new VisualElement { pickingMode = PickingMode.Ignore };
                words.style.flexShrink = 1;
                Label title = UiKit.Heading1(a.Label, 38);
                title.pickingMode = PickingMode.Ignore;
                title.style.whiteSpace = WhiteSpace.Normal;
                title.style.unityTextAlign = TextAnchor.MiddleLeft; // a Button centres its text by default
                words.Add(title);
                string under = a.Enabled || a.DisabledReason == null ? a.Detail : NoOrphan(a.DisabledReason);
                Label detail = null;
                if (!string.IsNullOrEmpty(under))
                {
                    detail = UiKit.Text(under, 28, UiKit.Detail, UiKit.Body); // a darker brown than wood (spec 033 gap 6, 5.5:1)
                    detail.pickingMode = PickingMode.Ignore;
                    detail.style.whiteSpace = WhiteSpace.Normal;
                    detail.style.unityTextAlign = TextAnchor.MiddleLeft;
                    words.Add(detail);
                }
                b.Add(words);
                if (a.Count > 0)
                {
                    Label count = UiKit.Text(a.Count.ToString(), 30, UiKit.White, UiKit.Heading);
                    count.pickingMode = PickingMode.Ignore;
                    count.style.position = Position.Absolute;
                    count.style.top = -14; count.style.right = -10;
                    count.style.width = 52; count.style.height = 52;
                    count.style.unityTextAlign = TextAnchor.MiddleCenter;
                    count.style.backgroundColor = UiKit.Red;
                    UiKit.Radius(count, 26);
                    UiKit.Border(count, 3, UiKit.White);
                    b.Add(count);
                }
                if (!a.Enabled || a.LooksLocked) UiKit.Locked(b, title, detail, icon); // grey and faded, but its reason readable (spec 033 §3.7, gap 2)
                row.Add(b);
            }
            return row;
        }

        private static bool HasWhy(LineVm line) { return line.WhyKey != null && WhyView.Has(line.WhyKey); }

        /// <summary>
        /// A row that opens a sheet (a good in the Store) opens it on a tap; a tap on the row's own button or ? stays theirs. Rows never
        /// open a Why? themselves: a held finger while scrolling did (owner, Sprint 7 device run; ADR 0044 §3).
        /// </summary>
        private void Tappable(VisualElement row, LineVm line)
        {
            if (!line.Opens.HasValue) return;
            row.pickingMode = PickingMode.Position;
            row.RegisterCallback<ClickEvent>(e => { if (!OnButton(e.target) && OnOpenRow != null) OnOpenRow(line.Opens.Value); });
        }

        private static bool OnButton(IEventHandler target)
        {
            for (var e = target as VisualElement; e != null; e = e.parent) if (e is Button) return true;
            return false;
        }

        /// <summary>The small round ? at the end of a row that has a Why? (ADR 0043 §3).</summary>
        private void AddWhyChip(VisualElement row, LineVm line)
        {
            if (!HasWhy(line)) return;
            AddWhyChip(row, line.WhyKey, line.WhyId);
        }

        /// <summary>The same ? for a Why? that isn't a sheet row's (a sow row's hourly figure, spec 020 §3.6).</summary>
        private Button AddWhyChip(VisualElement row, string whyKey, long whyId)
        {
            if (whyKey == null || !WhyView.Has(whyKey)) return null;
            var chip = new Button(() => { if (OnWhy != null) OnWhy(whyKey, whyId); }) { text = "" };
            chip.name = "why:" + whyKey;
            chip.style.width = 56; chip.style.height = 56;
            chip.style.marginLeft = 14; chip.style.marginRight = 6;
            chip.style.flexShrink = 0;
            chip.style.backgroundColor = UiKit.CreamDark;
            UiKit.Radius(chip, 28);
            UiKit.Border(chip, 3, UiKit.Wood);
            chip.style.alignItems = Align.Center;
            chip.style.justifyContent = Justify.Center;
            UiKit.Padding(chip, 0, 0);
            Label q = UiKit.Text("?", 36, UiKit.Wood, UiKit.Heading);
            q.style.marginTop = -4;
            chip.Add(q);
            row.Add(chip);
            return chip;
        }

        /// <summary>
        /// A Why? card stacked over the sheet (spec 008 §3.6, §3.12): the number, one row per cause in words with its effect, and the
        /// lesson. A tap anywhere closes it.
        /// </summary>
        public void ShowWhy(WhyVm vm)
        {
            var veil = new VisualElement();
            veil.name = "WhyVeil";
            UiKit.Veil(veil);
            veil.style.backgroundColor = UiKit.VeilTint;
            veil.style.justifyContent = Justify.Center;
            veil.style.alignItems = Align.Center;
            VisualElement card = UiKit.Panel(32);
            UiKit.Padding(card, 22, 36);
            card.style.width = Length.Percent(66);
            card.style.maxWidth = 1300;
            card.style.maxHeight = Length.Percent(88);
            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.style.flexDirection = FlexDirection.Row;
            head.style.justifyContent = Justify.SpaceBetween;
            head.style.alignItems = Align.Center;
            head.style.flexShrink = 0; // a long title wraps and pushes the rows down; the rows scroll instead (US-122)
            var titles = new VisualElement { pickingMode = PickingMode.Ignore };
            titles.style.flexShrink = 1;
            Label why = UiKit.Text(vm.Kicker ?? WhyLabel, 30, UiKit.Wood, UiKit.Heading);
            titles.Add(why);
            titles.Add(UiKit.Heading1(vm.Title, 48));
            head.Add(vm.Icon == null ? titles : WithIcon(vm.Icon, 84, titles)); // a Codex card: its group's icon
            if (!string.IsNullOrEmpty(vm.Value))
            {
                Label value = UiKit.Text(vm.Value, 52, UiKit.Ink, UiKit.Heading);
                value.style.marginLeft = 20;
                head.Add(value);
            }
            card.Add(head);
            var scroll = NewScroll();
            scroll.style.flexShrink = 1;
            scroll.style.marginTop = 8;
            foreach (WhyRowVm r in vm.Rows)
            {
                if (r.Heading)
                {
                    // A Codex card's section: "Your numbers", "In the real world".
                    Label h = UiKit.Text(r.Label, 32, UiKit.Wood, UiKit.Heading);
                    h.style.marginTop = 12;
                    scroll.Add(h);
                    continue;
                }
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.style.flexDirection = FlexDirection.Row;
                row.style.justifyContent = Justify.SpaceBetween;
                row.style.alignItems = Align.Center;
                row.style.paddingTop = row.style.paddingBottom = 8;
                row.style.borderBottomWidth = 2;
                row.style.borderBottomColor = UiKit.Hairline;
                Label label = UiKit.Text(r.Label, 32, UiKit.Ink, UiKit.Body);
                label.style.flexShrink = 1;
                label.style.whiteSpace = WhiteSpace.Normal;
                VisualElement words = label;
                if (!string.IsNullOrEmpty(r.Note))
                {
                    // Its small note under it (Preview 89): written since the mall, never drawn before.
                    words = new VisualElement { pickingMode = PickingMode.Ignore };
                    words.style.flexShrink = 1;
                    words.Add(label);
                    Label note = UiKit.Text(r.Note, 27, UiKit.Wood, UiKit.Body);
                    note.style.whiteSpace = WhiteSpace.Normal;
                    words.Add(note);
                }
                row.Add(words);
                if (!string.IsNullOrEmpty(r.Value))
                {
                    bool less = r.Value.EndsWith("less") || r.Value.StartsWith("−");
                    bool more = r.Value.EndsWith("more") || r.Value.StartsWith("+");
                    Label v = UiKit.Text(r.Value, 34, less ? UiKit.Warn : more ? UiKit.GreenDark : UiKit.Ink, UiKit.Heading);
                    v.style.marginLeft = 20;
                    Share(label, v);
                    row.Add(v);
                }
                scroll.Add(row);
            }
            if (!string.IsNullOrEmpty(vm.Footnote))
            {
                Label foot = UiKit.Text(vm.Footnote, 30, UiKit.Wood, UiKit.Body);
                foot.style.whiteSpace = WhiteSpace.Normal;
                foot.style.unityFontStyleAndWeight = FontStyle.Italic;
                foot.style.marginTop = 12;
                scroll.Add(foot);
            }
            card.Add(scroll);
            Button ok = UiKit.MakeButton(OkLabel, ActionLook.Primary, () => veil.RemoveFromHierarchy());
            ok.style.alignSelf = Align.Center;
            card.Add(ok);
            veil.Add(card);
            veil.RegisterCallback<ClickEvent>(e => { if (e.target == veil) veil.RemoveFromHierarchy(); });
            _holder.parent.Add(veil);
            card.style.opacity = 0;
            card.style.scale = new Scale(new Vector3(0.92f, 0.92f, 1f));
            _tweens.Run(card, 0.2f, Ease.OutBack, k => { card.style.opacity = Mathf.Clamp01(k * 2f); card.style.scale = new Scale(new Vector3(0.92f + 0.08f * k, 0.92f + 0.08f * k, 1f)); });
        }

        /// <summary>The Why? card's button label (from the string table, set by the host).</summary>
        public string OkLabel { get; set; } = "OK";

        public string WhyLabel { get; set; } = "Why?";

        /// <summary>
        /// The While you were away card (spec 008 §3.9, ADR 0043 §8): the rows, "and N more" to see the rest, Collect all, See the
        /// report when a season closed, and Close.
        /// </summary>
        public void Away(AwayCard.Vm vm, string collectLabel, string reportLabel, string closeLabel, string moreLabel, Action collect, Action report)
        {
            var veil = new VisualElement();
            veil.name = "AwayVeil";
            UiKit.Veil(veil);
            veil.style.backgroundColor = UiKit.VeilTintLight;
            veil.style.justifyContent = Justify.Center;
            veil.style.alignItems = Align.Center;
            VisualElement card = UiKit.Panel(36);
            UiKit.Padding(card, 22, 36);
            card.style.width = Length.Percent(74);
            card.style.maxHeight = Length.Percent(90);
            card.Add(UiKit.Heading1(vm.Title, 54));
            if (!string.IsNullOrEmpty(vm.Subtitle)) card.Add(UiKit.Text(vm.Subtitle, 30, UiKit.Warn, UiKit.Body));
            var scroll = NewScroll();
            scroll.style.flexShrink = 1;
            foreach (LineVm l in vm.Lines) scroll.Add(Row(l));
            if (vm.More.Count > 0)
            {
                Button more = null;
                more = UiKit.MakeButton(moreLabel, ActionLook.Secondary, () =>
                {
                    int at = scroll.IndexOf(more);
                    scroll.Remove(more);
                    foreach (LineVm l in vm.More) scroll.Insert(at++, Row(l));
                });
                more.style.alignSelf = Align.FlexStart;
                scroll.Add(more);
            }
            card.Add(scroll);
            var buttons = new VisualElement { name = "SheetActions", pickingMode = PickingMode.Ignore };
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.marginTop = 8;
            buttons.style.flexShrink = 0; // the list scrolls; the buttons stay whole inside the card
            if (vm.ReadyCount > 0) buttons.Add(UiKit.MakeButton(collectLabel, ActionLook.Primary, () => { veil.RemoveFromHierarchy(); collect(); }));
            if (vm.ReportPeriod >= 0) buttons.Add(UiKit.MakeButton(reportLabel, ActionLook.Secondary, () => { veil.RemoveFromHierarchy(); report(); }));
            buttons.Add(UiKit.MakeButton(closeLabel, vm.ReadyCount > 0 ? ActionLook.Secondary : ActionLook.Primary, () => veil.RemoveFromHierarchy()));
            card.Add(buttons);
            veil.Add(card);
            _holder.parent.Add(veil);
            card.style.translate = new Translate(0, -120);
            _tweens.Run(card, 0.35f, Ease.OutBack, k => card.style.translate = new Translate(0, -120 * (1f - k)));
        }

        /// <summary>One money figure on a sow row: bold, in its colour, with room after it.</summary>
        private static Label Figure(string text, Color colour)
        {
            Label l = UiKit.Text(text, 30, colour, UiKit.Heading);
            l.style.marginRight = 26;
            return l;
        }

        /// <summary>A good's rendered picture before a row's label, when the row has one (the store).</summary>
        private static VisualElement WithIcon(string goodId, float size, VisualElement label)
        {
            if (goodId == null) return label;
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            box.style.flexShrink = 1;
            VisualElement pic = UiKit.ListPicture(IconBank.Good(goodId), size); // a map picture on its plate (spec 033 §3.7)
            pic.style.marginRight = 16;
            pic.style.flexShrink = 0;
            box.Add(pic);
            box.Add(label);
            return box;
        }

        private VisualElement ActionColumn(ActionVm a)
        {
            var col = new VisualElement { pickingMode = PickingMode.Ignore };
            col.style.alignItems = Align.FlexStart;
            col.style.maxWidth = 520;
            ActionLook look = a.Kind == ActionKind.Danger ? ActionLook.Danger : a.Kind == ActionKind.Secondary || a.Kind == ActionKind.Open ? ActionLook.Secondary : ActionLook.Primary;
            if (a.Kind == ActionKind.Open) look = ActionLook.Primary;
            VisualElement button = UiKit.MakeButton(a.Label, look, () => { if (OnAction != null) OnAction(a); }, a.Detail, a.Enabled);
            button.style.minWidth = 350; // a column of row buttons lines up instead of ragged widths (panel points)
            col.Add(button);
            if (!a.Enabled && !string.IsNullOrEmpty(a.DisabledReason))
            {
                Label why = UiKit.Text(NoOrphan(a.DisabledReason), 27, UiKit.Warn, UiKit.Body);
                why.name = "reason";
                why.style.marginTop = 6;
                why.style.maxWidth = 420;
                col.Add(why);
            }
            return col;
        }

        /// <summary>A greyed button's reason, or the nudge, never leaves one word alone on its last line (US-327): its last two words stay together.</summary>
        internal static string NoOrphan(string text)
        {
            int at = text == null ? -1 : text.LastIndexOf(' ');
            return at < 0 ? text : text.Substring(0, at) + '\u00A0' + text.Substring(at + 1);
        }

        /// <summary>The open sheet's root element and the model it was built from, for the Editor's layout check (US-265, <c>Game.Editor.SheetLayoutCheck</c>).</summary>
        public VisualElement Root { get { return _sheet; } }
        public SheetVm Last { get; private set; }

        public void Show(SheetVm vm, bool refresh = false)
        {
            bool samePage = Last == null || Last.Page == vm.Page;
            Last = vm;
            var key = new System.Text.StringBuilder(vm.Title).Append('|').Append(vm.Subtitle).Append('|').Append(vm.Tab).Append('|').Append(vm.SwitchOn).Append(vm.Amber);
            foreach (LineVm l in vm.Lines)
            {
                if (l.Trend != null) foreach (long v in l.Trend.Values) key.Append('|').Append(v);
                if (l.Pie != null) foreach (PieSliceVm p in l.Pie) key.Append('|').Append(p.Label).Append(p.Percent).Append(p.Value);
                if (l.Tree != null) foreach (var g in l.Tree.Generations) foreach (TreePersonVm p in g) key.Append('|').Append(p.Text);
                key.Append('|').Append(l.Label).Append('=').Append(l.Value).Append(l.Aside).Append(l.ValueNote).Append((int)l.ValueTone).Append(l.Note).Append(l.Badge).Append(l.Tag).Append(l.WhyKey).Append(l.Stars.HasValue ? l.Stars.Value.Solid * 10 + l.Stars.Value.Faded : -1);
                if (l.Figures != null) foreach (FigureVm f in l.Figures) key.Append('|').Append(f.Label).Append(f.Value);
                if (l.Tabs != null) foreach (ActionVm t in l.Tabs) key.Append('|').Append(t.Label).Append(t.Detail).Append(t.Enabled).Append(l.TabOn);
                if (l.Buttons != null) foreach (ActionVm b in l.Buttons) key.Append('|').Append(b.Label).Append(b.Detail).Append(b.Count).Append(b.Enabled).Append(b.Chosen);
                if (l.Wide != null) key.Append('|').Append(l.Wide.Label);
                if (l.Action != null) key.Append('|').Append(l.Action.Label).Append(l.Action.Detail).Append(l.Action.Enabled).Append(l.Action.DisabledReason);
                if (l.Amount != null) key.Append('|').Append(l.Amount.Id).Append(l.Amount.Min).Append(',').Append(l.Amount.Max).Append(',').Append(l.Amount.Mark).Append(',').Append(l.Amount.Span).Append(',').Append(l.Amount.Start);
                key.Append(l.Meter);
            }
            foreach (ActionVm a in vm.Actions) key.Append('|').Append(a.Label).Append(a.Detail).Append(a.Enabled).Append(a.DisabledReason);
            if (refresh && _typing && IsOpen) return; // the number pad is up: don't rebuild under the player's thumb
            if (refresh && _closing) return; // on its way out: a refresh would bring it back, and the old slide would then forget the new one
            if (!refresh) _amounts.Clear();
            if (Unchanged(key.ToString(), refresh)) return;
            VisualElement sheet = NewSheet(vm.Title, vm.Subtitle, vm.Icon, Close);
            if (vm.Amber) // a warning (spec 027 §7): an amber frame and title
            {
                UiKit.Border(sheet, 5, UiKit.C("eventEdge"));
                sheet.style.borderBottomWidth = 9;
                sheet.style.backgroundColor = UiKit.C("eventSheetBg");
                VisualElement ribbon = sheet.Q("ribbon"); // an amber title, not the madder ribbon (spec 027 §7)
                if (ribbon != null) ribbon.parent.Insert(ribbon.parent.IndexOf(ribbon), UiKit.Heading1(vm.Title, 52, UiKit.C("eventInk")));
                if (ribbon != null) ribbon.RemoveFromHierarchy();
            }
            if (vm.Tabs != null) sheet.Add(TabStrip(vm.Tabs, vm.Tab));
            if (vm.Switch != null)
            {
                // A smaller strip under the tabs (This season | Last season), indented and slimmer so it reads as part of the tab above.
                VisualElement sw = TabStrip(vm.Switch, vm.SwitchOn);
                sw.style.marginLeft = 60; sw.style.marginRight = 46;
                sw.Query<Button>().ForEach(b =>
                {
                    b.style.minHeight = 56;
                    b.style.borderBottomWidth = 5;
                    b.style.paddingTop = b.style.paddingBottom = 2;
                    b.Query<Label>().ForEach(l => l.style.fontSize = 30);
                });
                sheet.Add(sw);
            }
            var scroll = NewScroll();
            scroll.style.marginTop = 8;
            scroll.style.flexShrink = 1;
            foreach (LineVm l in vm.Lines) scroll.Add(Row(l));
            if (vm.Search != null) sheet.Add(SearchBox(vm.Search, scroll));
            scroll.style.flexGrow = 1; // the buttons stay at the bottom of the full-height sheet
            sheet.Add(scroll);
            if (vm.Actions.Count > 0)
            {
                // The buttons stay fixed under the rows: they are what the player came for.
                var actions = new VisualElement { name = "SheetActions", pickingMode = PickingMode.Ignore };
                actions.style.flexDirection = FlexDirection.Row;
                actions.style.flexWrap = Wrap.Wrap;
                actions.style.marginTop = 6;
                actions.style.flexShrink = 0;
                foreach (ActionVm a in vm.Actions)
                {
                    VisualElement col = ActionColumn(a);
                    if (vm.WideActions)
                    {
                        actions.style.flexWrap = Wrap.NoWrap;
                        col.style.flexGrow = 1; col.style.flexBasis = 0; col.style.maxWidth = StyleKeyword.None; col.style.alignItems = Align.Stretch;
                        col.Q<Button>().style.minWidth = 0;
                        Label reason = col.Q<Label>("reason");
                        if (reason != null) { reason.style.maxWidth = StyleKeyword.None; reason.style.unityTextAlign = TextAnchor.MiddleCenter; }
                        if (a == vm.Actions[vm.Actions.Count - 1]) col.Q<Button>().style.marginRight = 0; // flush with the rows above
                    }
                    actions.Add(col);
                }
                sheet.Add(actions);
            }
            Show(sheet, refresh && samePage);
        }

        /// <summary>Scrolls a laid-out list to <paramref name="y"/>, never past its last row.</summary>
        private static void ScrollWithin(ScrollView scroll, float y)
        {
            scroll.scrollOffset = new Vector2(0, Mathf.Clamp(y, 0f, Mathf.Max(0f, scroll.contentContainer.layout.height - scroll.contentViewport.layout.height)));
        }

        /// <summary>How far down the open sheet is scrolled; set once the sheet is laid out.</summary>
        public float ScrollY
        {
            get { return _sheet?.Q<ScrollView>(SheetScroll)?.scrollOffset.y ?? 0f; }
            set { ScrollView scroll = _sheet?.Q<ScrollView>(SheetScroll); scroll?.schedule.Execute(() => ScrollWithin(scroll, value)).ExecuteLater(50); }
        }

        /// <summary>Brings the section headed <paramref name="header"/> to the top of the open sheet, once it is laid out.</summary>
        public void ScrollToHeader(string header)
        {
            ScrollView scroll = _sheet?.Q<ScrollView>(SheetScroll);
            Label found = scroll?.contentContainer.Query<Label>().Where(l => l.text == header).First();
            if (found != null) scroll.schedule.Execute(() => ScrollWithin(scroll, scroll.contentContainer.WorldToLocal(found.worldBound.position).y)).ExecuteLater(50);
        }

        /// <summary>
        /// The crop calendar (spec 020 §3.6b): a column per season (this one tinted, with "now"), a row per rung of the ladder and
        /// fodder, each crop as its picture and name; a tap opens the crop's page. No money on the grid.
        /// </summary>
        public void Show(CropCalendarVm vm, bool refresh = false)
        {
            var key = new System.Text.StringBuilder(vm.Title).Append('|').Append(vm.Now);
            foreach (CalendarRowVm row in vm.Rows)
            {
                key.Append('|').Append(row.Label);
                foreach (var cell in row.Cells) { key.Append('/'); foreach (CalendarCropVm c in cell) key.Append(c.CropId).Append(c.From).Append(','); }
            }
            if (Unchanged(key.ToString(), refresh)) return;
            VisualElement sheet = NewSheet(vm.Title, vm.Subtitle, null, Close);
            var scroll = NewScroll();
            scroll.style.marginTop = 8;
            scroll.style.flexGrow = 1;
            scroll.style.flexShrink = 1;
            var nowTint = UiKit.C("nowTint");
            var line = UiKit.Hairline;

            VisualElement GridRow()
            {
                var r = new VisualElement { pickingMode = PickingMode.Ignore };
                r.style.flexDirection = FlexDirection.Row;
                r.style.alignItems = Align.Stretch;
                r.style.borderBottomWidth = 2;
                r.style.borderBottomColor = line;
                return r;
            }
            VisualElement Column(VisualElement r, int season)
            {
                var c = new VisualElement { pickingMode = PickingMode.Ignore };
                c.style.flexGrow = 1; c.style.flexBasis = 0; c.style.minWidth = 0;
                c.style.justifyContent = Justify.Center;
                c.style.paddingTop = c.style.paddingBottom = 8;
                c.style.paddingLeft = 8;
                if (season == vm.Now) c.style.backgroundColor = nowTint;
                r.Add(c);
                return c;
            }
            VisualElement RungLabel(VisualElement r, string text)
            {
                var l = UiKit.Text(text ?? "", 30, UiKit.Wood, UiKit.Heading);
                l.style.width = 190; l.style.flexShrink = 0;
                l.style.alignSelf = Align.Center;
                r.Add(l);
                return l;
            }

            VisualElement head = GridRow();
            RungLabel(head, "");
            for (int season = 0; season < vm.Seasons.Count; season++)
            {
                VisualElement c = Column(head, season);
                c.style.alignItems = Align.Center;
                c.Add(UiKit.Text(vm.Seasons[season], 34, season == vm.Now ? UiKit.GreenDark : UiKit.Ink, UiKit.Heading));
                if (season == vm.Now) c.Add(UiKit.Text(vm.NowText, 26, UiKit.GreenDark, UiKit.Heading));
            }
            scroll.Add(head);

            foreach (CalendarRowVm row in vm.Rows)
            {
                VisualElement r = GridRow();
                RungLabel(r, row.Label);
                for (int season = 0; season < row.Cells.Count; season++)
                {
                    VisualElement c = Column(r, season);
                    var cell = row.Cells[season];
                    if (cell.Count == 0)
                    {
                        Label dash = UiKit.Text("–", 30, UiKit.Wood, UiKit.Body);
                        dash.style.alignSelf = Align.Center;
                        c.Add(dash);
                        continue;
                    }
                    bool many = cell.Count > 1; // smaller pictures when crops share a cell (Winter's day rung)
                    foreach (CalendarCropVm crop in cell)
                    {
                        ActionVm open = crop.Open;
                        var b = new Button(() => { if (OnAction != null) OnAction(open); }) { text = "", name = "crop:" + crop.CropId + ":" + season };
                        b.style.flexDirection = FlexDirection.Row;
                        b.style.alignItems = Align.Center;
                        b.style.backgroundColor = UiKit.Clear;
                        b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0;
                        UiKit.Padding(b, many ? 2 : 4, 0);
                        b.style.marginLeft = b.style.marginRight = 0;
                        VisualElement pic = UiKit.Icon(IconBank.Good(crop.Icon), many ? 40 : 60);
                        pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                        pic.style.marginRight = 10;
                        pic.style.flexShrink = 0;
                        b.Add(pic);
                        Label name = UiKit.Text(crop.Name, many ? 28 : 32, UiKit.Ink, UiKit.Heading);
                        name.style.flexShrink = 1;
                        name.style.whiteSpace = WhiteSpace.Normal; // a short name is one line by default: "Fodder sorghum" ran past its column, so it wraps instead
                        name.style.unityTextAlign = TextAnchor.MiddleLeft;
                        if (crop.From == null) b.Add(name);
                        else
                        {
                            var words = new VisualElement { pickingMode = PickingMode.Ignore }; // the name, and the era it opens in under it
                            words.style.flexShrink = 1;
                            words.Add(name);
                            Label from = UiKit.Text(crop.From, 26, UiKit.Wood, UiKit.Body);
                            from.style.whiteSpace = WhiteSpace.Normal;
                            from.style.unityTextAlign = TextAnchor.MiddleLeft;
                            words.Add(from);
                            b.Add(words);
                        }
                        c.Add(b);
                    }
                }
                scroll.Add(r);
            }
            sheet.Add(scroll);
            Show(sheet, refresh);
        }

        public void Show(SowSheetVm vm, bool refresh = false)
        {
            var key = new System.Text.StringBuilder(vm.Title).Append('|').Append(vm.Subtitle).Append('|').Append(vm.FreeHoursText);
            foreach (FertiliserVm f in vm.Fertilisers) key.Append('|').Append(f.Id).Append(f.Selected);
            foreach (LineVm l in vm.Lines) key.Append('|').Append(l.Label).Append('=').Append(l.Value);
            foreach (ActionVm a in vm.Actions) key.Append('|').Append(a.Label).Append(a.Enabled);
            foreach (CropRowVm r in vm.Rows)
                key.Append('|').Append(r.Name).Append(r.TimeText).Append(r.SuitsText).Append(r.HarvestText)
                   .Append(r.SpendText).Append(r.GetText).Append(r.ProfitText).Append(r.InputsText)
                   .Append(r.LabourText).Append(r.SoilText).Append(r.CostText).Append(r.Sow == null ? "" : r.Sow.Enabled + r.Sow.DisabledReason)
                   .Append(r.ReadyText).Append(r.PerHourText).Append(r.NoteText).Append(r.InsuranceText);
            key.Append('|').Append(vm.AllCrops != null);
            if (Unchanged(key.ToString(), refresh)) return;
            VisualElement sheet = NewSheet(vm.Title, vm.Subtitle, null, Close);
            var scroll = NewScroll();
            scroll.style.marginTop = 8;
            scroll.style.flexGrow = 1;
            scroll.style.flexShrink = 1;
            if (vm.FreeHoursText != null) scroll.Add(UiKit.Text(vm.FreeHoursText, 32, UiKit.Wood, UiKit.Body));

            // The fertiliser choice (owner, Sprint 6): three equal cards, each with what it does; the chosen one is green, and every
            // crop row below shows its effect on the harvest and its cost.
            Label fertHead = UiKit.Heading1(vm.FertiliserHeading, 36, UiKit.Wood);
            fertHead.style.marginTop = 14;
            scroll.Add(fertHead);
            var chips = new VisualElement { pickingMode = PickingMode.Ignore };
            chips.style.flexDirection = FlexDirection.Row;
            chips.style.marginTop = 6; chips.style.marginBottom = 6;
            foreach (FertiliserVm f in vm.Fertilisers)
            {
                FertiliserVm fert = f;
                Button chip = UiKit.MakeButton(f.Name, f.Selected ? ActionLook.Primary : ActionLook.Secondary, () => { if (OnFertiliser != null) OnFertiliser(fert.Id); }, f.EffectText);
                chip.style.flexGrow = 1; chip.style.flexBasis = 0; chip.style.marginTop = 0; chip.style.marginRight = 14;
                // Its effect may take two lines: at text size 125% "+5% harvest · holds water" is wider than a third of the sheet.
                Label effect = chip.Query<Label>().Last();
                if (effect != null && effect.name != UiKit.TitleName) { effect.style.whiteSpace = WhiteSpace.Normal; effect.style.flexShrink = 1; }
                chips.Add(chip);
            }
            scroll.Add(chips);
            Label note = UiKit.Text(vm.NoteText, 27, UiKit.Wood, UiKit.Body);
            note.style.marginTop = 6; note.style.marginBottom = 4;
            scroll.Add(note);
            foreach (LineVm l in vm.Lines) scroll.Add(Row(l)); // a hand's order: the order now, "Let him choose"

            foreach (CropRowVm r in vm.Rows)
            {
                var card = new VisualElement { pickingMode = PickingMode.Ignore };
                card.style.flexDirection = FlexDirection.Row;
                card.style.alignItems = Align.Center;
                card.style.paddingTop = card.style.paddingBottom = 10;
                card.style.borderBottomWidth = 2;
                card.style.borderBottomColor = UiKit.Hairline;

                var name = new VisualElement { pickingMode = PickingMode.Ignore };
                name.style.width = 260; // "Green peas" clear of the figures, "Fodder sorghum" on two lines
                name.style.flexShrink = 0;
                name.style.paddingRight = 14;
                Label cropName = UiKit.Heading1(r.Name, 46);
                cropName.style.whiteSpace = WhiteSpace.Normal;
                name.Add(cropName);
                name.Add(UiKit.Text(r.TimeText, 30, UiKit.Wood, UiKit.Body));
                card.Add(name);

                var info = new VisualElement { pickingMode = PickingMode.Ignore };
                info.style.flexGrow = 1;
                info.style.flexShrink = 1;
                info.style.flexBasis = 0;   // the figures wrap inside; the Sow button keeps its width on the right
                info.style.minWidth = 0;
                {
                    var chipRow = new VisualElement { pickingMode = PickingMode.Ignore };
                    chipRow.style.flexDirection = FlexDirection.Row;
                    chipRow.style.alignItems = Align.Center;
                    var tag = UiKit.Text(r.SuitsText, 28, UiKit.White, UiKit.Heading);
                    tag.style.backgroundColor = r.Suits == Suits.Good ? UiKit.GreenDark : r.Suits == Suits.Fair ? UiKit.SandDark : UiKit.RedDark;
                    UiKit.Radius(tag, 18);
                    UiKit.Padding(tag, 2, 16);
                    chipRow.Add(tag);
                    Label harvest = UiKit.Text(r.HarvestText, 34, UiKit.Ink, UiKit.Heading);
                    harvest.style.marginLeft = 16;
                    chipRow.Add(harvest);
                    info.Add(chipRow);
                    // When it's ready if sown now (spec 020 §3.6): the ladder's first question.
                    if (r.ReadyText != null)
                    {
                        Label ready = UiKit.Text(r.ReadyText, 30, UiKit.GreenDark, UiKit.Heading);
                        ready.style.marginTop = 4;
                        info.Add(ready);
                    }
                    // Money in, money out (owner, Sprint 6), each in its own colour; then what's left and what each hour of growing
                    // earns, with its ? (spec 020 §3.6, layout A).
                    var money = new VisualElement { pickingMode = PickingMode.Ignore };
                    money.style.flexDirection = FlexDirection.Row;
                    money.style.flexWrap = Wrap.Wrap;
                    money.style.marginTop = 4;
                    money.Add(Figure(r.SpendText, UiKit.RedDark));
                    money.Add(Figure(r.GetText, UiKit.GreenDark));
                    info.Add(money);
                    var profitRow = new VisualElement { pickingMode = PickingMode.Ignore };
                    profitRow.style.flexDirection = FlexDirection.Row;
                    profitRow.style.alignItems = Align.Center;
                    profitRow.style.marginTop = 2;
                    Label profit = Figure(r.PerHourText == null ? r.ProfitText : r.ProfitText + " · " + r.PerHourText, r.Profit >= 0 ? UiKit.Ink : UiKit.Warn);
                    profit.style.whiteSpace = WhiteSpace.Normal;
                    profit.style.flexShrink = 1;
                    profit.style.marginRight = 0;
                    profitRow.Add(profit);
                    Button perHourWhy = AddWhyChip(profitRow, r.PerHourWhyKey, r.PerHourWhyId);
                    if (perHourWhy != null) perHourWhy.name = "why:" + r.PerHourWhyKey + ":" + r.CropId; // one per crop, for scripted touch
                    info.Add(profitRow);
                    if (r.NoteText != null)
                    {
                        Label cropNote = UiKit.Text(r.NoteText, 27, UiKit.Wood, UiKit.Body);
                        cropNote.style.whiteSpace = WhiteSpace.Normal;
                        info.Add(cropNote);
                    }
                    if (r.InsuranceText != null) // crop insurance on (spec 027 §7): the premium and when it pays, with its ?
                    {
                        var insuranceRow = new VisualElement { pickingMode = PickingMode.Ignore };
                        insuranceRow.style.flexDirection = FlexDirection.Row;
                        insuranceRow.style.alignItems = Align.Center;
                        Label insured = UiKit.Text(r.InsuranceText, 27, r.InsuranceWarn ? UiKit.Warn : UiKit.GreenDark, UiKit.Body);
                        insured.style.whiteSpace = WhiteSpace.Normal;
                        insured.style.flexShrink = 1;
                        insuranceRow.Add(insured);
                        Button insuredWhy = AddWhyChip(insuranceRow, r.InsuranceWhyKey, r.InsuranceWhyId);
                        if (insuredWhy != null) insuredWhy.name = "why:" + r.InsuranceWhyKey + ":" + r.CropId; // one per crop, for scripted touch
                        info.Add(insuranceRow);
                    }
                    info.Add(UiKit.Text(r.InputsText + " · " + r.LabourText, 27, UiKit.Wood, UiKit.Body));
                    info.Add(UiKit.Text(r.SoilText, 27, r.SoilFalls ? UiKit.Warn : UiKit.GreenDark, UiKit.Body));
                }
                card.Add(info);

                VisualElement sow = ActionColumn(r.Sow);
                sow.style.flexShrink = 0;
                sow.style.marginLeft = 12;
                card.Add(sow);
                scroll.Add(card);
            }
            // Every crop by season is on the crop calendar (spec 020 §3.6): a link at the foot, ← comes back.
            if (vm.AllCrops != null)
            {
                ActionVm all = vm.AllCrops;
                var link = new Button(() => { if (OnAction != null) OnAction(all); }) { text = "", name = "allCrops" };
                link.style.alignSelf = Align.FlexEnd;
                link.style.backgroundColor = UiKit.Clear;
                link.style.borderTopWidth = link.style.borderBottomWidth = link.style.borderLeftWidth = link.style.borderRightWidth = 0;
                link.style.marginTop = 10; link.style.marginBottom = 10;
                UiKit.Padding(link, 12, 18); // a finger-sized target around the words
                link.Add(UiKit.Text(all.Label, 34, UiKit.GreenDark, UiKit.Heading));
                scroll.Add(link);
            }
            sheet.Add(scroll);
            if (vm.Actions.Count > 0)
            {
                var actions = new VisualElement { pickingMode = PickingMode.Ignore };
                actions.style.flexDirection = FlexDirection.Row;
                actions.style.marginTop = 6;
                actions.style.flexShrink = 0;
                foreach (ActionVm a in vm.Actions) actions.Add(ActionColumn(a));
                sheet.Add(actions);
            }
            Show(sheet, refresh);
        }
    }
}
