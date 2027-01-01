using System;
using System.Collections;
using System.Collections.Generic;
using Game.Presentation.Art;
using Game.Presentation.Map;
using Game.Presentation.Motion;
using Game.Presentation.Ui;
using Game.Services;
using Sim.Content;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.People;
using Sim.View.Content;
using Sim.View.Text;
using Sim.View.Views;
using UnityEngine;
using UnityEngine.UIElements;
using ViewCollect = Sim.View.Views.CollectAll;
using OwnerRules = Sim.Core.Business.OwnerRules;

namespace Game.Presentation
{
    /// <summary>
    /// The composition root (ADR 0017), like a Spring Boot application class: it loads content, builds the simulation and the
    /// view layer, and wires the map, the HUD and the sheets. Nothing is placed in the scene by hand: Unity calls
    /// <see cref="Boot"/> after the bootstrap scene loads, and everything else is created here in code. The presentation only
    /// reads view models and sends ordinary commands (spec 008 §3.1).
    /// </summary>
    public sealed partial class GameRoot : MonoBehaviour
    {
        public Simulation Sim { get; private set; }
        public IEntitlementService Entitlements { get; } = new AlwaysUnlockedEntitlementService();

        private SimConfig _config;
        private StringTable _strings;
        private UiDef _ui;
        private Formatter _fmt;
        private NumberFormat _format;
        private ViewContext _ctx;

        private Camera _camera;
        private Tweens _tweens;
        private MapPresenter _map;
        private WeatherPresenter _weather;
        private MapInput _input;
        private HudPresenter _hud;
        private SheetPresenter _sheet;
        private Fx _fx;
        private UIDocument _document;
        private VisualElement _safeRoot, _toast;
        private Rect _lastSafe;
        private Label _toastText;

        private long _lastSyncWall;
        private bool _alignPending; // match the game's time of day to the phone's before the next Sync
        private long _holdUntil;    // wall time until which the sim waits for the phone's clock to reach it
        private MapVm _mapVm;
        private Hit _selected = Hit.None;
        private SheetRequest? _open;
        private readonly List<SheetRequest> _back = new List<SheetRequest>(); // the sheets behind the open one (ADR 0044 §1)
        private string _fertiliser = "none";

        // Placing a hand's hut (ADR 0039 §2): the ghost's acre and the bar with Build here / Cancel.
        private int _ghostTile = -1;
        private enum PlaceKind { Hut, House, Business, Shed, WatchPost }

        private PlaceKind _placing; // a hand's hut, a family house (spec 014 §3.13) or a business (spec 016 §3.3)
        private int _placeType;     // the business type being placed, and its plan ("hire" or "self", ":loan" when it borrows)
        private string _placeArg;

        private bool _placingHouse { get { return _placing == PlaceKind.House; } }
        private VisualElement _placeBar;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private DevTools.DevPanel _dev;
        private GameState _snapshot;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("Game");
            DontDestroyOnLoad(go);
            go.AddComponent<GameRoot>();
        }

        private static long WallNow() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Simulation.SystemFailed = (system, pass, e) => Debug.LogError("System " + system.GetType().Name + " failed in the " + pass + " pass; the others carried on: " + e); // ADR 0143
            // What the loader needs to say anything comes first (spec 034 §3.2): the strings, the UI's timing, which town opens and its name.
            _strings = StringTable.Load(ContentSource.Read("strings/en.json"));
            _strings.ThrowOnMissing = false; // a gap shows as ⟦key⟧ instead of crashing the player
            _ui = UiLoader.Load(ContentSource.Read("ui.json"));
            _savesDefs = ContentLoader.LoadSaves(ContentSource.Read("saves.json"));
            _slot = OpenSlotAtLaunch(); // spec 031 §3: the one last open, Town 1 by default
            _booting = true;
            _loader = ShowLoader(SummaryName(_slot));
        }

        /// <summary>
        /// The boot, over frames behind the loader (spec 034 §3.2): (1) content, (2) the save read, (3) the away catch-up in slices, (4) the scene built,
        /// then the town's cards and the away card, and (5) the fade.
        /// </summary>
        private IEnumerator Start()
        {
            yield return null; // the loader's first frame on screen
            WeatherSet weather = ContentLoader.LoadWeather(ContentSource.Read("weather.json"));
            GameDefs game = ContentLoader.LoadGame(ContentSource.Read, weather);
            bool dev = Debug.isDebugBuild || Application.isEditor; // development builds and the Editor only (ADR 0038)
            _config = new SimConfig(ContentLoader.LoadClock(ContentSource.Read("clock.json")), weather, new SimOptions { DevCommandsEnabled = dev }, game: game);
            _format = Formatter.FormatForRegion(RegionCode());
            _fmt = new Formatter(_strings, _format);
            _loader.SetTips(LoaderView.Tips(_strings, game.Codex));
            _loader.Bar.Set(LoaderStep.Content, 1f);
            yield return null;

            CardVm first = LoadTown(); // the saved town, a backup after a crash, or a new town (spec 007 §3.3)
            _loader.Words(Opening(SettingsSheet.TownName(_ctx, _slot)));
            _loader.Bar.Set(LoaderStep.Save, 1f);
            yield return null;

            yield return CatchUpBehind(_loader);
            _loader.Words(LoaderView.Words(_strings, LoaderStep.Scene, null, 0));
            _loader.Bar.Set(LoaderStep.Scene, 0f);
            yield return null;

            BuildScene();
            _input.enabled = false; // the map takes no touch until the loader has gone
            if (Art.ArtCheck.On) StartCoroutine(Art.ArtCheck.LoadBallast()); // the art check: every real picture plus a small ballast (spec 032 §3.5; Development builds only)
            RestoreCamera();
            Refresh(false);
            if (first != null) ShowCard(first, _ => AskWhichToRun());
            else AskWhichToRun();
            yield return EndLoader();
        }

        private static string RegionCode()
        {
            try { return System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName; }
            catch (Exception) { return ""; }
        }

        // ---- building the scene (all code, ADR 0017) ----

        private void BuildScene()
        {
            _camera = Camera.main;
            _camera.orthographic = true;

            _tweens = Tweens.Create(transform);

            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/DefaultTheme");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;
            _document = gameObject.AddComponent<UIDocument>();
            _document.panelSettings = settings;
            VisualElement root = _document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            UiKit.SetFont(root, UiKit.Body);

            // Everything sits inside the device's safe area (notch, home indicator).
            _safeRoot = new VisualElement { pickingMode = PickingMode.Ignore };
            _safeRoot.style.position = Position.Absolute;
            _safeRoot.style.left = 0; _safeRoot.style.right = 0; _safeRoot.style.top = 0; _safeRoot.style.bottom = 0;
            root.Add(_safeRoot);

            _mapVm = MapView.Build(_ctx);
            _map = MapPresenter.Create(transform, _tweens, _ui);
            _map.Refresh(_mapVm, false);
            _input = MapInput.Create(gameObject, _camera, _map, _document, OnTap, _ui.Camera);
            _input.ApplyRing(_mapVm);
            _input.Focus(_mapVm.HomeX, _mapVm.HomeY); // the yard (spec 010 §3.5)

            _sounds = new Sounds(gameObject);
            ApplyLookAndSound();
            // The weather on the map (ADR 0083, US-222): the sim's spell, reduced motion and Sound as Settings has them, night from the day tint.
            if (_ui.WeatherLook != null)
                _weather = WeatherPresenter.Create(transform, _camera, _map, _ui.WeatherLook, () => Sim.CurrentWeather.Id, () => _tweens.ReducedMotion,
                    () => _sounds.Enabled, () => _ui.TintAt(_mapVm.SecondOfDay).R);
            BuildUi();
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private void RestoreSnapshot()
        {
            if (_snapshot == null) return;
            Sim = Simulation.FromState(_config, _snapshot.Clone());
            _lastSyncWall = WallNow(); // the time between is not an away advance: the clock re-anchors
            Sim.State.Clock.Reanchor(_lastSyncWall);
            _holdUntil = 0;
            _alignPending = true;
            NewContext();
            _sheet.Close();
            Refresh(false);
        }
#endif

        private void BuildToast()
        {
            _toast = UiKit.Panel(26);
            _toast.pickingMode = PickingMode.Ignore;
            _toast.style.position = Position.Absolute;
            _toast.style.top = 150;
            _toast.style.alignSelf = Align.Center;
            _toast.style.left = Length.Percent(25); _toast.style.right = Length.Percent(25);
            UiKit.Padding(_toast, 14, 26);
            _toastText = UiKit.Text("", 36, UiKit.Ink, UiKit.Heading);
            _toastText.style.unityTextAlign = TextAnchor.MiddleCenter;
            _toast.Add(_toastText);
            _toast.style.display = DisplayStyle.None;
            _safeRoot.Add(_toast);
        }

        private string _heldToast; // said while an era's banner was up: shown once it has gone (the Phase 3 Editor check, C10)

        private void Toast(string text)
        {
            if (_celebrating) { _heldToast = text; return; }
            _toast.style.top = _sheet.IsOpen || _sheet.OverlayOpen ? 6 : 150; // over the title of an open page or card, never over what you are reading (C1)
            _toastText.text = text;
            _toast.style.display = DisplayStyle.Flex;
            _tweens.Run(_toast, 2.2f, Ease.Linear, k => _toast.style.opacity = k < 0.8f ? 1f : 1f - (k - 0.8f) / 0.2f, () => _toast.style.display = DisplayStyle.None);
        }

        // ---- the loop ----

        private void Update()
        {
            if (Sim == null || _booting) return; // a domain reload in the Editor nulls the fields until the scene is rebuilt; the loader runs the town meanwhile
            ApplySafeArea();
            CodexCovered();
            StoryCovered();
            MilestoneCovered();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (_dev != null && _dev.IsOpen) { return; }
#endif
            if (_tapTown != 0 && _safeRoot != null && _sheet != null) { int town = _tapTown; _tapTown = 0; OpenFromNote(town); return; }
            if (_choosing || _naming) return; // an older town runs several businesses itself, or the town is being named: time waits for the answer (spec 030 §7.3, spec 034 §3.1)
            // Sync once per wall-clock second: the sim's time unit is a whole second (spec 001 §3.4).
            long now = WallNow();
            if (_alignPending) { _alignPending = false; AlignClock(); }
            if (_holdUntil > 0)
            {
                if (now < _holdUntil) return; // the game clock is ahead of the phone's: the sim waits, its saved anchor unchanged
                Sim.State.Clock.Reanchor(_holdUntil);
                _holdUntil = 0;
            }
            if (now == _lastSyncWall) return;
            _lastSyncWall = now;
            Sim.Execute(new Sync(now));
            AfterCommands();
            AutosaveIfDue(now);
        }

        private void ApplySafeArea()
        {
            Rect safe = Screen.safeArea;
            if (safe == _lastSafe || _safeRoot.panel == null) return;
            _lastSafe = safe;
            float k = _safeRoot.panel.scaledPixelsPerPoint;
            _safeRoot.style.left = safe.xMin / k;
            _safeRoot.style.right = (Screen.width - safe.xMax) / k;
            _safeRoot.style.top = (Screen.height - safe.yMax) / k;
            _safeRoot.style.bottom = safe.yMin / k;
        }

        /// <summary>After any command or Sync: play the events' motion, then redraw from fresh view models.</summary>
        private void AfterCommands()
        {
            List<SimEvent> events = Sim.DrainEvents();
            HandleEvents(events);
            OnTownEvents(events);
            GuideAfter(events);
            MilestoneAfter(events);
            Refresh(true);
        }

        private void Refresh(bool animate)
        {
            _ctx.LocalNow = DateTime.Now;
            _ctx.WeatherShown = WeatherPresenter.DevOverride; // people follow the weather the map shows (spec 034 §3.4)
            _mapVm = MapView.Build(_ctx);
            _map.Refresh(_mapVm, animate);
            if (_input != null) _input.ApplyRing(_mapVm); // the Township opens the ring (spec 025 §3.4)
            _hud.Refresh(HudView.Build(_ctx), animate);
            RefreshOverlay();
            if (_open.HasValue && _sheet.IsOpen) ShowCurrentSheet(refreshOnly: true);
        }

        // ---- events drive motion (spec 008 §3.12) ----

        private void HandleEvents(List<SimEvent> events)
        {
            bool coins = false, produce = false, away = false, card = false, ready = false, sown = false;
            long earned = 0, closed = -1;
            foreach (SimEvent e in events) if (e is AwayAdvanceCompleted a) { away = true; card = a.Capped || a.AppliedSeconds >= _ctx.Ui.AwayCardMinHours * 3600L; } // card: the *While you were away* card tells it
            foreach (SimEvent e in events)
            {
                switch (e)
                {
                    case SoldToTrader t: earned += t.Amount; break;
                    case MarketSales m: earned += m.Amount; break;
                    case MandiTripReturned r: earned += r.Net; break;
                    case DayLabourPaid d: earned += d.Amount; break;
                    case OrderPaid op: earned += op.Amount; break;
                    case CropReady _: case BedReady _: case FruitRipe _: ready |= !away; break;
                    case CropSown _: case TreePlanted _: sown |= !away; break;
                    case SeasonClosed c: if (!away) closed = c.Period; break;
                }
                switch (e)
                {
                    case CropHarvested h:
                        produce |= FlyProduce(IconBank.Good(h.CropId), _map.WorldOf(new Hit(HitKind.Tile, h.TileId)), 5);
                        break;
                    case GardenPicked g:
                        produce |= FlyProduce(IconBank.Good(g.GoodId), _map.WorldOf(new Hit(HitKind.Bed, g.BedId)), 4);
                        break;
                    case FruitPicked f:
                        produce |= FlyProduce(IconBank.Good(f.TreeId), _map.WorldOf(new Hit(HitKind.Slot, f.SlotId)), 4);
                        break;
                    case SoldToTrader _:
                    case MarketSales _:
                    case MandiTripReturned _:
                    case DayLabourPaid _:
                    case OrderPaid _:
                        coins = true;
                        break;
                    case SolarParkOpened _: if (!away) Toast(_strings.Get("away.solar", "pct", _fmt.Percent(global::Sim.Core.Town.SolarRules.Def(Sim).PowerCut))); break; // spec 049 §3.4
                    case HospitalOpened _: if (!away) Toast(_strings.Get("away.hospital")); break; // spec 049 §3.3
                    case ChildGraduated cg: if (!away && FamilyCollegeSheet.News(_ctx, cg.CitizenId, cg.Subject) is string done) Toast(done); break; // spec 049 §3.5
                    case ChildCameHome ch: if (!away && FamilyCollegeSheet.News(_ctx, ch.CitizenId, null) is string home) Toast(home); break;
                    case CollegeOpened co: if (!away) Toast(_strings.Get(co.Withdrawn > 0 ? "away.collegeOffers" : "away.college")); break; // spec 049 §3.2
                    case BigBuildingDone bd when bd.Owner == 0: if (!away) Toast(_strings.Get("toast.bigBuilding")); break; // spec 047 §3.3
                    case BuildingEnlarged be: if (!away) Toast(EnlargeSheet.Done(_ctx, be)); break; // spec 047 §3.5
                    case ClientLeft gone: _popUps.Add(PopUp.Card, () => { if (ItSheets.Card(_ctx, gone.BusinessId) == null) return false; OpenSheet(new SheetRequest(ItSheets.CardKind, gone.BusinessId)); return true; }); break; // spec 051 §5: also when it waited for you
                    case ContractSeason cn when !global::Sim.Core.Business.ExportRules.Full(cn.Delivered, cn.Amount): // spec 052 §3.5: a season that fell short is told when you are next there
                        long shortGood = Sim.Config.Game.Market.IndexOf(cn.GoodId);
                        _popUps.Add(PopUp.Card, () => { if (ExportSheets.Short(_ctx, shortGood) == null) return false; OpenSheet(new SheetRequest(ExportSheets.ShortKind, shortGood)); return true; });
                        break;
                    case SharePriceNews _: case CompanyInTrouble _: case CompanyFailed _: case CompanyRecovered _: case DividendPaid _: if (!away && ShareSheets.News(_ctx, e) is string shares) Toast(shares); break; // spec 053 §5
                    case TrafficPoliceChanged tp: if (!away && TrafficPoliceViews.News(_ctx, tp) is string wave) Toast(wave); break; // ADR 0381
                    case TrafficChanged _: case AvenueOpened _: if (!away) Toast(TrafficViews.News(_ctx, e)); break; // spec 053 §3.5
                    case ContractsOffered _: case ContractBehind _: case ContractEnded _: if (!away && ExportSheets.News(_ctx, e) is string trade) Toast(trade); break;
                    case TenantMovedIn _: case TenantLeft _: if (!card) Toast(MallSheets.Away(_ctx, e)); break; // spec 051 §5
                    case RepairMissed rm: if (!away) Toast(RepairViews.Toast(_ctx, rm)); break; // spec 046 §3.4
                    case PetitionDue _: case PetitionEnded _: if (!away) { string said = PetitionNotes.Toast(_ctx, e); if (said != null) Toast(said); } break; // ADR 0336
                    case OrdersPosted _: if (!away) Toast(_strings.Get("toast.orders")); break;
                    case OrderDelivered d:
                        // To the supermarket's van at the truck stop: from the store pill to the van (spec 011 §7).
                        if (!away) _fx.Fly(IconBank.Good(d.GoodId), _hud.ScreenCentre(_hud.StoreTarget), _input.WorldToScreen(_map.VanWorld), 3, null);
                        break;
                    case PestWarning p:
                        Toast(_strings.Get("toast.pests"));
                        _map.Shake(p.TileId);
                        break;
                    case FounderSick _: Toast(_strings.Get("toast.sick")); break;
                    case FounderMarried m: Toast(FamilyView.Married(_ctx, m)); break; // spec 035 §3.2
                    case ApplicantArrived _: Toast(_strings.Get("toast.applicant")); break;
                    case HandHutBuilt _: Toast(_strings.Get("toast.hutBuilt")); break;
                    case CouncilVoted cv: if (!away) Toast(CouncilSheet.Toast(_ctx, cv)); break; // spec 041 §3.10: the revision vote
                    case TenderDecided td: if (!away) Toast(TenderSheet.Toast(_ctx, td)); break; // spec 041 §3.8: how a tender came out, the outside bids now shown
                    case TreasuryOpened t: Toast(_strings.Get("toast.treasuryOpened", "grant", _ctx.Fmt.Coins(t.Grant))); break; // spec 021 §3.1: public money, not yours
                    case BudgetWindowOpened bw: if (!away && !bw.Revision && Sim.State.Treasury.Reports.Count == 0) ShowBudgetCard(); break; // the first window's card (ADR 0115)
                    case DepartmentUnpaid u: if (!away) Toast(_strings.Get("toast.townUnpaid", "dept", TreasurySheet.Department(_ctx, u.Department))); break;
                    case HandHired hh:
                        // One of your townspeople stays at home (ADR 0083): nobody moved in.
                        Hand hired = Sim.State.People.Hand(hh.HandId);
                        Toast(hired != null && hired.HutId == 0
                            ? _strings.Get("toast.townHandHired", "name", PeopleWords.First(_ctx, hired.Name))
                            : _strings.Get("toast.handHired"));
                        break;
                    case EventRaised er: // spec 027: a card comes up on its own in its turn; closing it keeps it on the bell
                        if (!away) { long cardId = er.Id; QueueSheet(new SheetRequest(EventSheet.CardKind, cardId), () => EventSheet.Card(_ctx, cardId) != null); }
                        break;
                    case OverdueTaken ot: Toast(LoanWords.Taken(_ctx, ot)); break; // spec 005 §3.9: the notice ran out, your cash paid
                    case ForeclosureCompleted fc: QueueCard(() => LoanWords.Foreclosed(_ctx, fc), _ => { }); break; // and when it was not enough, what was sold
                    case FloodStruck fs: if (!away) QueueCard(() => EventSheet.FloodCard(_ctx, fs), _ => { }); break; // what the water took, told as it happens
                    case DealOffered dofr: // spec 028 §3.4: an investor's, a partner's or a buyer's card comes up on its own in its turn; closing it keeps it on the bell
                        if (!away) { long dealId = dofr.OfferId; QueueSheet(new SheetRequest(OwnerSheet.CardKind, dealId), () => global::Sim.Core.Business.OwnerRules.Find(Sim, dealId) != null); }
                        break;
                    case StoryStepped ss: if (!away) QueueStory(ss); break; // spec 029 §3.6: a toast with the person's portrait
                    case OrderCompleted _: Toast(_strings.Get("toast.orderDone")); break;
                    case ContractLapsed _: Toast(_strings.Get("toast.lapsed")); break;
                }
            }
            if (away) ShowAway();
            if (produce) { _sounds.Harvest(); Haptic(); }
            if (ready) _sounds.Play("ready");
            if (sown) _sounds.Sow();
            if (closed >= 0)
            {
                if (YearSheet.EndsYear(closed)) { _yearAfter = closed; _almanacAfter = closed / 4 + 1; } // Your year opens once the season page is put away (ADR 0101 §5), then the Almanac
                long period = closed;
                _popUps.Add(PopUp.Report, () => { OpenSheet(new SheetRequest("Report", period)); return true; }); // the season's report (spec 008 §3.8)
            }
            if (coins)
            {
                _sounds.CoinsIn(earned / 100);
                Haptic();
                Vector2 from = new Vector2(Screen.width * 0.5f, Screen.height * 0.45f);
                _fx.Fly(IconBank.Coin, from, _hud.ScreenCentre(_hud.CashTarget), 4, _hud.BounceCash);
            }
        }

        private bool FlyProduce(Sprite icon, Vector2 world, int count)
        {
            Vector2 from = _input.WorldToScreen(world);
            _fx.Fly(icon, from, _hud.ScreenCentre(_hud.StoreTarget), count, _hud.BounceStore);
            return true;
        }

        // ---- taps, sheets and commands ----

        private void OnTap(Vector2 screen)
        {
            if (_sheet.IsOpen) { _sheet.Close(); return; }
            if (_overlay != OverlayKind.None || _overlayUi.ChooserOpen) { OnOverlayTap(screen); return; } // an overlay's tap opens a small card, not the sheet (spec 024 §3.8)
            Hit hit = _map.Pick(_input.ScreenToWorld(screen));
            if (hit.Kind == HitKind.None) return;
            _selected = hit;
            _map.Select(hit, _mapVm);
            _map.Bounce(hit);
            switch (hit.Kind)
            {
                case HitKind.Hut: OpenSheet(new SheetRequest("Founder", 0)); break; // You and your family (ADR 0043 §6)
                case HitKind.HandHut:
                {
                    Hand who = hit.Id > 0 ? Sim.State.People.Hands.Find(h => h.HutId == hit.Id) : null;
                    OpenSheet(who != null ? new SheetRequest("Hand", who.Id) : new SheetRequest("People", 0));
                    break;
                }
                case HitKind.Truck: OpenSheet(new SheetRequest("Store", 0)); break; // the trader's truck (spec 011 §7)
                case HitKind.Van: OpenSheet(new SheetRequest("Orders", 0)); break;
                case HitKind.Slot: OpenSheet(new SheetRequest("Slot", hit.Id)); break;
                case HitKind.Bed: OpenSheet(new SheetRequest("Bed", hit.Id)); break;
                default: OpenSheet(new SheetRequest("Tile", hit.Id)); break;
            }
        }

        /// <summary>The first budget window's card (spec 021 §3.6, ADR 0115): Accept takes the proposal, Change opens the Budget tab. Shown in its turn, after the era's banner.</summary>
        private void ShowBudgetCard()
        {
            _popUps.Add(PopUp.Card, () =>
            {
                ConfirmCardVm card = TreasurySheet.WindowCard(_ctx);
                if (card == null) return false;
                _sheet.ConfirmCard(card, () => Run(new Command[] { new AcceptBudget(Sim.State.Clock.SimTime) }),
                    () => OpenSheet(new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)), key => _strings.Get(key));
                return true;
            });
        }

        /// <summary>A sheet on its own (from the map, the HUD, a card): nothing to go back to.</summary>
        private void OpenSheet(SheetRequest request)
        {
            if (request.Kind == CodexSheet.CardKind) { ShowCodexCard((int)request.Id); return; } // a popup over what's open (spec 018 §7)
            _back.Clear();
            Display(request);
        }

        /// <summary>A sheet opened from the open one: the back button returns to it.</summary>
        private void Push(SheetRequest request)
        {
            if (request.Kind == CodexSheet.CardKind) { ShowCodexCard((int)request.Id); return; }
            if (_open.HasValue && _sheet.IsOpen) { _back.Add(_open.Value); _scrolls[ScrollKey(_open.Value)] = _sheet.ScrollY; }
            Display(request);
        }

        private void Back()
        {
            if (_back.Count == 0) return;
            SheetRequest r = _back[_back.Count - 1];
            _back.RemoveAt(_back.Count - 1);
            Display(r);
            RestoreScroll(r);
        }

        /// <summary>Where each sheet behind the open one was scrolled to: going back shows the row the player left from, not the top (Sprint 51, B13).</summary>
        private readonly Dictionary<string, float> _scrolls = new Dictionary<string, float>();

        private static string ScrollKey(SheetRequest r) { return r.Kind + "|" + r.Id + "|" + r.Arg; }

        private void RestoreScroll(SheetRequest r) { if (_scrolls.TryGetValue(ScrollKey(r), out float y) && y > 0) _sheet.ScrollY = y; }

        /// <summary>The open sheet again with a new request, in place: no new place to go back to, and the scroll stays (the mandi's loads).</summary>
        private void ReplaceSheet(SheetRequest request)
        {
            _open = request;
            ShowCurrentSheet(refreshOnly: true);
        }

        /// <summary>After a step, back to its hub: the way it came if the hub is behind, otherwise straight to it.</summary>
        private void Return(SheetRequest hub)
        {
            int at = _back.FindLastIndex(r => r.Kind == hub.Kind && r.Id == hub.Id);
            if (at < 0) { OpenSheet(hub); return; }
            _back.RemoveRange(at, _back.Count - at);
            Display(hub);
            RestoreScroll(hub);
        }

        private void Display(SheetRequest request)
        {
            EndOverlay(); // a sheet ends the overlay (spec 024 §3.8); a Why? from its card is not a sheet
            if (request.Kind == "ShowTile")
            {
                // From the Menu's land list: pan to the parcel and open its sheet.
                _selected = new Hit(HitKind.Tile, request.Id);
                _map.Select(_selected, _mapVm);
                request = new SheetRequest("Tile", request.Id);
            }
            if (request.Kind == "Settings") _townFiles = _saves.TownFiles().Count;
            _guide.SheetVisited(request.Kind, Sim, request.Id);
            _ctx.LocalNow = DateTime.Now;
            _open = request;
            ShowCurrentSheet(refreshOnly: false);
            if (_selected.Kind != HitKind.None) _input.Reveal(_map.WorldOf(_selected));
        }

        /// <summary>Shows a card that may have nothing left to say (answered or lapsed while it was open): then it closes.</summary>
        private void ShowOrClose(SheetVm vm, bool refreshOnly)
        {
            if (vm == null) _sheet.Close();
            else _sheet.Show(vm, refreshOnly);
        }

        private void ShowCurrentSheet(bool refreshOnly)
        {
            SheetRequest r = _open.Value;
            switch (r.Kind)
            {
                case "People": _sheet.Show(PeopleSheet.Build(_ctx), refreshOnly); break;
                case "Hire": _sheet.Show(PeopleSheet.Hire(_ctx), refreshOnly); break;
                case HiringBoard.ListKind: _sheet.Show(HiringBoard.OpenJobs(_ctx), refreshOnly); break;
                case "Word": _sheet.Show(HiringBoard.Build(_ctx, r.Id, r.Arg), refreshOnly); break;
                case "HrEvent":
                    if (Sim.State.People?.HrEvents.Find(x => x.Id == r.Id) == null) { _sheet.Close(); break; } // answered
                    _sheet.Show(HrEventSheet.Build(_ctx, r.Id), refreshOnly);
                    break;
                case "JobOffer":
                    if (Sim.State.People.Applicant(r.Id) == null) { _sheet.Close(); break; } // hired, or gone while it was open
                    _sheet.Show(HiringBoard.Offer(_ctx, r.Id), refreshOnly);
                    break;
                case ManagerSheet.OfferKind:
                    if (Sim.State.People.Applicant(r.Id) == null) { _sheet.Close(); break; } // hired, or gone while it was open
                    _sheet.Show(ManagerSheet.Offer(_ctx, r.Id, r.Arg), refreshOnly);
                    break;
                case HoldingSheet.OfferKind:
                    if (Sim.State.People.Applicant(r.Id) == null) { _sheet.Close(); break; } // hired, or gone while it was open
                    _sheet.Show(HoldingSheet.Offer(_ctx, r.Id), refreshOnly);
                    break;
                case ScholarSheet.Kind: ShowOrClose(ScholarSheet.Offer(_ctx), refreshOnly); break; // spec 043 §3.7: the scholarship card
                case ScholarSheet.SubjectKind: ShowOrClose(ScholarSheet.Subjects(_ctx, r.Id), refreshOnly); break;
                case FamilyCollegeSheet.Kind: ShowOrClose(FamilyCollegeSheet.Build(_ctx, r.Id), refreshOnly); break; // spec 049 §3.5: what should your child study
                case ScholarSheet.BackKind: ShowOrClose(ScholarSheet.Back(_ctx, r.Id), refreshOnly); break; // a graduate is back
                case HoldingSheet.ReportKind: _sheet.Show(HoldingSheet.Report(_ctx), refreshOnly); break; // your general manager's report (spec 043 §3.6)
                case ExitSheet.Kind: _sheet.Show(ExitSheet.Build(_ctx, r.Id), refreshOnly); break; // sell or expand (spec 028 §3.3)
                case OwnerSheet.OwnersKind: _sheet.Show(OwnerSheet.Owners(_ctx, r.Id), refreshOnly); break; // who owns it (spec 028 §3.4)
                case OwnerSheet.CardKind:
                    if (OwnerRules.Find(Sim, r.Id) == null) { _sheet.Close(); break; } // answered, lapsed or gone while it was open
                    _sheet.Show(OwnerSheet.Card(_ctx, r.Id), refreshOnly);
                    break;
                case ExitSheet.ReceiptKind: _sheet.Show(ExitSheet.Receipt(_ctx, r.Id), refreshOnly); break; // where every coin of a sale went
                case ManagerSheet.ReportKind: _sheet.Show(ManagerSheet.Report(_ctx, r.Id), refreshOnly); break; // a manager's report at the close (spec 028 §3.2)
                case "TownOffer": _sheet.Show(HiringBoard.TownOffer(_ctx, r.Id), refreshOnly); break; // offering work from a card (ADR 0083)
                case "Hand":
                    if (Sim.State.People.Hand(r.Id) == null) { _sheet.Close(); break; } // the hand left
                    _sheet.Show(HandSheet.Build(_ctx, r.Id), refreshOnly);
                    break;
                case "Order":
                    OrderTargetKind kind = OrderSheet.KindOf(r.Arg);
                    // A field's crop is chosen on the sow sheet, with the fertiliser and every figure (ADR 0059 §3). With several hands and none
                    // chosen yet, Build asks who first.
                    if (OrderSheet.IsCropStep(kind, r.Arg) && PeopleWords.OrderHand(Sim, kind, r.Id, OrderSheet.HandIn(r.Arg)) != null) _sheet.Show(OrderSheet.Crops(_ctx, r.Id, r.Arg), refreshOnly);
                    else _sheet.Show(OrderSheet.Build(_ctx, kind, r.Id, r.Arg), refreshOnly);
                    break;
                case OrderSheet.WhoSheet: _sheet.Show(OrderSheet.Who(_ctx, OrderSheet.KindOf(r.Arg), r.Id), refreshOnly); break; // which hand looks after it
                case OrderSheet.FieldsSheet:
                    if (Sim.State.People.Hand(r.Id) == null) { _sheet.Close(); break; }
                    _sheet.Show(OrderSheet.Fields(_ctx, r.Id), refreshOnly); // a hand's Give an order: which field
                    break;
                case OrderSheet.OtherSheet: _sheet.Show(OrderSheet.Other(_ctx, r.Id, r.Arg), refreshOnly); break; // another season's crop (spec 020 G22)
                case "HutPlacement": if (!refreshOnly) StartPlacing(PlaceKind.Hut); break;
                case "HousePlacement": if (!refreshOnly) StartPlacing(PlaceKind.House); break;
                case "BusinessPlacement": if (!refreshOnly) StartPlacing(PlaceKind.Business, (int)r.Id, r.Arg); break;
                case ShopPlaceSheet.Kind: _sheet.Show(ShopPlaceSheet.Build(_ctx, (int)r.Id, r.Arg), refreshOnly); break; // a pitch in the square or your acre (spec 017 §3.4)
                case "ShedPlacement": if (!refreshOnly) StartPlacing(PlaceKind.Shed); break;
                case "Businesses": _sheet.Show(BusinessesSheet.Build(_ctx), refreshOnly); break;
                case BusinessWhere.EstateKind: _sheet.Show(EstateViews.Build(_ctx), refreshOnly); break; // the industrial estate: what can open there, and its plots (ADR 0379)
                case BusinessHub.Kind: _sheet.Show(BusinessHub.Build(_ctx, r.Arg), refreshOnly); break;
                case SupplySheet.CapKind: _sheet.Show(SupplySheet.Cap(_ctx, r.Id, r.Arg), refreshOnly); break;
                case DairyFarmSheets.AddKind: _sheet.Show(DairyFarmSheets.AddShed(_ctx, r.Id), refreshOnly); break; // a shed to add to the dairy farm (Preview 47)
                case PlantSheets.LineKind: _sheet.Show(PlantSheets.Line(_ctx, r.Id, r.Arg), refreshOnly); break; // a line of the food plant (spec 042, Preview 37)
                case "BusinessResearch": _sheet.Show(BusinessResearchSheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case "BusinessPlan": _sheet.Show(BusinessPlanSheet.Build(_ctx, (int)r.Id, BusinessWords.Self(r.Arg), BusinessWords.Loan(r.Arg), BusinessWords.Size(r.Arg), BusinessWords.Animal(r.Arg), BusinessWords.House(r.Arg)), refreshOnly); break;
                case ShopAcreSheet.AddKind: _sheet.Show(ShopAcreSheet.Add(_ctx, (int)r.Id), refreshOnly); break; // a shop beside another (ADR 0387)
                case ShopHereSheet.Kind: _sheet.Show(ShopHereSheet.Build(_ctx, r.Id), refreshOnly); break; // your shop-house: a new shop or one moved in (spec 037 §3.5)
                case ShopMoveSheet.Kind: _sheet.Show(ShopMoveSheet.Build(_ctx, r.Id), refreshOnly); break;
                case "BusinessClose": _sheet.Show(BusinessCloseSheet.Build(_ctx, r.Id), refreshOnly); break;
                case "Business": _sheet.Show(BusinessSheet.Build(_ctx, r.Id, r.Arg), refreshOnly); break;
                case ItSheets.CardKind: _sheet.Show(ItSheets.Card(_ctx, r.Id) ?? BusinessSheet.Build(_ctx, r.Id), refreshOnly); break; // a client walked away (spec 051 §3.5)
                case TitleSheet.Kind: _sheet.Show(TitleSheet.Build(_ctx), refreshOnly); break; // spec 053 §3.4
                case ShareSheets.Kind: _sheet.Show(ShareSheets.Build(_ctx), refreshOnly); break; // spec 053 §3.1
                case ShareSheets.CompanyKind: _sheet.Show(ShareSheets.Company(_ctx, r.Id), refreshOnly); break;
                case ShareSheets.BuyKind: _sheet.Show(ShareSheets.Buy(_ctx, r.Id), refreshOnly); break;
                case ShareSheets.SellKind: _sheet.Show(ShareSheets.Sell(_ctx, r.Id), refreshOnly); break;
                case TrafficViews.Kind: _sheet.Show(TrafficViews.Avenue(_ctx, r.Id) ?? FieldSheets.ForTile(_ctx, Sim.Config.Game.Roads.Roads[(int)r.Id].Tiles[0]), refreshOnly); break; // spec 053 §3.6; begun: the road's own page
                case ExportSheets.CityKind: _sheet.Show(ExportSheets.CityPage(_ctx, r.Id), refreshOnly); break; // spec 052 §7
                case ExportSheets.OfferKind: // signed, refused or gone: back to the house
                case ExportSheets.ShortKind:
                {
                    SheetVm trade = r.Kind == ExportSheets.OfferKind ? ExportSheets.Offer(_ctx, r.Id) : ExportSheets.Short(_ctx, r.Id);
                    long houseId = global::Sim.Core.Business.ExportRules.Of(Sim)?.Id ?? 0;
                    if (trade == null && houseId == 0) { _sheet.Close(); break; }
                    _sheet.Show(trade ?? BusinessSheet.Build(_ctx, houseId), refreshOnly);
                    break;
                }
                case MallSheets.AskKind: _sheet.Show(MallSheets.Asking(_ctx, r.Id), refreshOnly); break; // spec 051 §3.2
                case MallSheets.TenantKind: _sheet.Show(MallSheets.Tenant(_ctx, r.Id), refreshOnly); break;
                case "BusinessReport": _sheet.Show(BusinessReportSheet.Build(_ctx, r.Id, r.Arg), refreshOnly); break;
                case "BusinessCash": _sheet.Show(BusinessCashSheet.Build(_ctx, r.Id, r.Arg), refreshOnly); break;
                case "Town": _sheet.Show(TownSheet.Build(_ctx, r.Arg, (int)r.Id), refreshOnly); break;
                case FindFamilySheet.Kind: _sheet.Show(FindFamilySheet.Build(_ctx, r.Arg), refreshOnly); break;
                case "Household":
                    if (Sim.State.Citizens?.Household(r.Id) == null) { _sheet.Close(); break; } // the family left
                    _sheet.Show(HouseholdSheet.Build(_ctx, r.Id), refreshOnly);
                    break;
                case "Citizen": _sheet.Show(CitizenSheet.Build(_ctx, r.Id), refreshOnly); break;
                case "Departed": _sheet.Show(CitizenSheet.Departed(_ctx, r.Id), refreshOnly); break;
                case WatchPostSheet.Placement: if (!refreshOnly) StartPlacing(PlaceKind.WatchPost); break; // ADR 0380
                case "Tile" when r.Arg == WatchPostSheet.RoadArg: _sheet.Show(FieldSheets.Road(_ctx, (int)r.Id), refreshOnly); break; // the road beside a watchman's post
                case "Tile": _ctx.PayLots = YourBondSheet.LotsIn(r.Arg); _ctx.StudentsShown = CollegeSheet.ShownIn(r.Arg); _sheet.Show(FieldSheets.ForTile(_ctx, (int)r.Id), refreshOnly); break; // lots:N chosen on a bond's issue row (spec 040 §3.7)
                case ElectionSheet.Kind: _sheet.Show(ElectionSheet.Count(_ctx), refreshOnly); break; // spec 041 §3.3: the count of a poll
                case ConflictSheet.Kind: _sheet.Show(ConflictSheet.Scandal(_ctx), refreshOnly); break; // spec 041 §3.9: the newspaper
                case YourBondSheet.Kind:
                    if (global::Sim.Core.Town.YourBondRules.Find(Sim, r.Id) == null) { _sheet.Close(); break; } // the bond matured
                    _sheet.Show(YourBondSheet.Build(_ctx, r.Id, r.Arg), refreshOnly);
                    break;
                case ZoningViews.SheetKind: _sheet.Show(ZoningViews.UseSheet(_ctx, (int)r.Id), refreshOnly); break; // spec 036 §3.2
                case FlatViews.MakeKind: _sheet.Show(FlatViews.Make(_ctx, r.Id), refreshOnly); break; // spec 037 §7
                case FlatViews.BuildKind: _sheet.Show(FlatViews.Build(_ctx, (int)r.Id), refreshOnly); break;
                case OrchardSheet.Kind: // once planted, the field's own sheet shows the orchard
                    if (global::Sim.Core.Farm.OrchardRules.Of(Sim, (int)r.Id) != null) Return(new SheetRequest("Tile", r.Id));
                    else _sheet.Show(OrchardSheet.Build(_ctx, (int)r.Id), refreshOnly);
                    break;
                case "Slot": _sheet.Show(FieldSheets.ForSlot(_ctx, r.Id), refreshOnly); break;
                case "Bed":
                    if (!Sim.State.Farm.Beds.Exists(b => b.Id == r.Id)) { _sheet.Close(); break; } // a town with fewer beds (a switch, New game, import)
                    _sheet.Show(FieldSheets.ForBed(_ctx, r.Id), refreshOnly);
                    break;
                case "Store": _sheet.Show(StoreSheet.Build(_ctx), refreshOnly); break;
                case "Settings": _sheet.Show(SettingsSheet.Build(_ctx, InfoWithTowns()), refreshOnly); break;
                case "Import":
                    if (!refreshOnly) ScanImports();
                    _sheet.Show(ImportSheet.Build(_ctx, _importFiles, Info()), refreshOnly);
                    break;
                case "Sow": ShowSow((int)r.Id, refreshOnly); break;
                default: ShowPanel(r, refreshOnly); break;
            }
        }

        /// <summary>A fertiliser chip: on the sow sheet it changes this sowing; on a hand's order, the order's (ADR 0059 §3).</summary>
        private void OnFertiliser(string f)
        {
            if (_open.Value.Kind == "Order")
            {
                long hand = OrderSheet.HandIn(_open.Value.Arg); // the chosen hand stays chosen
                _open = new SheetRequest("Order", _open.Value.Id, hand == 0 ? "+" + f : OrderSheet.Tag(hand, "+" + f));
                ShowCurrentSheet(refreshOnly: true);
                return;
            }
            _fertiliser = f;
            ShowSow((int)_open.Value.Id, refresh: true);
        }

                private void ShowSow(int tile, bool refresh = false)
        {
            _open = new SheetRequest("Sow", tile);
            _sheet.Show(SowSheet.Build(_ctx, tile, _fertiliser), refresh);
        }

        /// <summary>The Winter close whose season page is open: Your year follows it (spec 019 §3.7).</summary>
        private long? _yearAfter;

        /// <summary>The year whose Almanac opens once <i>Your year</i> is put away (spec 029 §3.4): after it, before Dadi's letters and the Codex toast.</summary>
        private long? _almanacAfter;

        private void OnSheetClosed()
        {
            if (_yearAfter.HasValue && _open.HasValue && _open.Value.Kind == "Report" && _open.Value.Id == _yearAfter.Value)
            {
                long winter = _yearAfter.Value;
                _yearAfter = null;
                _popUps.Add(PopUp.Report, () => { OpenSheet(new SheetRequest("Year", winter)); return true; }); // before Dadi's letters and the Codex toast, which wait for it
            }
            else if (_almanacAfter.HasValue && _open.HasValue && _open.Value.Kind == "Year")
            {
                long year = _almanacAfter.Value;
                _almanacAfter = null;
                if (AlmanacSheet.Find(_ctx, year) != null) _popUps.Add(PopUp.Report, () => { OpenSheet(new SheetRequest(AlmanacSheet.Kind, year)); return true; });
            }
            _open = null;
            _back.Clear();
            _selected = Hit.None;
            _map.ClearSelection();
            _fertiliser = "none";
            UpdateNudge();
            _safeRoot.schedule.Execute(MaybeOpenLetter); // a page that came while the sheet was open
        }

        private void OnSheetAction(ActionVm action)
        {
            if (action.Id == Alerts.CollectId) { _sheet.Close(); CollectAll(); return; }
            if (action.Id == AlmanacSheet.CloseId) { _sheet.Close(); return; }
            if (!action.Opens.HasValue && action.Confirm == null && SettingsAction(action)) return;
            if (action.Opens.HasValue)
            {
                if (action.Opens.Value.Kind == "LetterPage")
                {
                    // Reading a page again (AC-12): over the letter's list, which stays open; nothing is sent.
                    string id = Sim.Config.Game.Onboarding.Chapters[(int)action.Opens.Value.Id].Id;
                    _safeRoot.schedule.Execute(() => ShowLetter(id, reading: true));
                    return;
                }
                if (action.Opens.Value.Kind == "HutPlacement" || action.Opens.Value.Kind == "HousePlacement" || action.Opens.Value.Kind == "BusinessPlacement" || action.Opens.Value.Kind == "ShedPlacement" || action.Opens.Value.Kind == WatchPostSheet.Placement)
                {
                    // Start on the next UI tick, outside this click: a bar built inside the handler never got its own clicks on touch.
                    SheetRequest place = action.Opens.Value;
                    PlaceKind kind = place.Kind == "HousePlacement" ? PlaceKind.House : place.Kind == "BusinessPlacement" ? PlaceKind.Business
                        : place.Kind == "ShedPlacement" ? PlaceKind.Shed : place.Kind == WatchPostSheet.Placement ? PlaceKind.WatchPost : PlaceKind.Hut;
                    _sheet.Close();
                    _safeRoot.schedule.Execute(() => StartPlacing(kind, (int)place.Id, place.Arg));
                    return;
                }
                // A new set of loads (the mandi's Fill) changes the sheet in place, keeping its scroll (US-252).
                if (action.Id.StartsWith("replace:", StringComparison.Ordinal)) { ReplaceSheet(action.Opens.Value); return; }
                // A tab or a sort changes the sheet in place: nothing new to go back to.
                if (action.Id.StartsWith("tab:", StringComparison.Ordinal) || action.Id.StartsWith("switch:", StringComparison.Ordinal) || action.Id.StartsWith("sort:", StringComparison.Ordinal)) { Display(action.Opens.Value); return; }
                if (action.Opens.Value.Kind == "Overlay") { _sheet.Close(); ShowOverlay((OverlayKind)action.Opens.Value.Id); return; } // a sheet's Show the reach (spec 043 §3.1)
                if (action.Opens.Value.Kind == "Back") { if (_back.Count > 0) Back(); else _sheet.Close(); return; } // Not now
                Push(action.Opens.Value);
                return;
            }
            Command first = action.Create(Sim.State.Clock.SimTime);
            if (action.Asked) // the sheet showed the numbers: the purchase and the naming in one press (spec 044 §3.6)
            {
                Run(action.Then == null ? new[] { first } : new[] { first, action.Then(Sim.State.Clock.SimTime) });
                return;
            }
            ConfirmCardVm confirm = first == null ? null : ConfirmCards.For(_ctx, first);
            if (confirm != null)
            {
                // Spending on something that lasts, or selling and ending, asks first with its numbers (spec 008 §3.15, ADR 0101 §12).
                _sheet.ConfirmCard(confirm, () => Run(new[] { action.Create(Sim.State.Clock.SimTime) }), () => { }, key => _strings.Get(key));
                return;
            }
            if (action.Confirm != null)
            {
                // ADR 0039 §6: an ordered field sown with another crop asks whether the order changes too.
                _sheet.Confirm(action.Confirm, () => Run(action.Confirm.Yes(Sim.State.Clock.SimTime)), () => { if (action.Confirm.NoSends) Run(new[] { action.Create(Sim.State.Clock.SimTime) }); });
                return;
            }
            Run(new[] { action.Create(Sim.State.Clock.SimTime) });
        }

        private void Run(Command[] commands)
        {
            long cashBefore = Sim.State.Ledger.Cash;
            foreach (Command command in commands)
            {
                CommandResult result = Sim.Execute(command);
                if (!result.Accepted)
                {
                    _guide.Rejected(Sim, command, result.Reason);
                    CodexRejected(result.Reason);
                    Toast(_ctx.Reject(result.Reason));
                    AfterCommands();
                    return;
                }
            }
            if (Sim.State.Ledger.Cash < cashBefore) _sounds.Play("coins_out");
            AfterCommands();
            AfterRun(commands);
        }

        // ---- placing a hand's hut (ADR 0039 §2) ----

        private void StartPlacing(PlaceKind kind, int type = 0, string arg = null)
        {
            _open = null;
            _map.ClearSelection();
            _placing = kind;
            _placeType = type;
            _placeArg = arg;
            List<HutPlaceVm> places = kind == PlaceKind.House ? HousePlacement.Places(_ctx) : kind == PlaceKind.Business ? BusinessPlacement.Places(_ctx, _placeType, BusinessWords.Moving(Sim, arg))
                : kind == PlaceKind.Shed ? ShedPlacement.Places(_ctx) : kind == PlaceKind.WatchPost ? WatchPostSheet.Places(_ctx) : HutPlacement.Places(_ctx);
            HutPlaceVm first = places.Find(p => p.Allowed) ?? (places.Count > 0 ? places[0] : null);
            if (first == null) return;
            if (kind != PlaceKind.Hut) _map.LightPlaces(places.FindAll(p => p.Allowed).ConvertAll(p => p.TileId));
            _input.Placing = w => { int tile = _map.TileOfCell(_map.Grid.Pick(w.x, w.y)); if (tile >= 0) MoveGhost(tile); };
            MoveGhost(first.TileId);
            if (kind == PlaceKind.WatchPost) _input.ZoomOut(); // a kilometre each way
            _input.Reveal(_map.WorldOf(new Hit(HitKind.Tile, first.TileId)));
        }

        private void MoveGhost(int tile)
        {
            string reason = _placingHouse ? HousePlacement.ReasonFor(_ctx, tile) : _placing == PlaceKind.Business ? BusinessPlacement.ReasonFor(_ctx, tile, _placeType, BusinessWords.Moving(Sim, _placeArg))
                : _placing == PlaceKind.Shed ? ShedPlacement.ReasonFor(_ctx, tile) : _placing == PlaceKind.WatchPost ? WatchPostSheet.ReasonFor(_ctx, tile) : HutPlacement.ReasonFor(_ctx, tile);
            if (tile == _ghostTile && _placeBar != null) return;
            _ghostTile = tile;
            if (_placing == PlaceKind.Business)
            {
                _map.ShowBusinessGhost(tile, reason == null, Sim.Config.Game.Businesses.Types[_placeType].Id + global::Sim.View.Views.MillSheets.PictureSuffix(BusinessWords.Size(_placeArg)),
                    Sim.Config.Game.Businesses.Types[_placeType].Acres == 2 ? global::Sim.Core.Business.BusinessRules.Beside(Sim, tile) : -1, reason == null ? ShopSite.SideBeside(Sim, tile) : -1);
                _map.ShowSmoke(BusinessPlacement.SmokeTiles(_ctx, _placeType, tile)); // a kiln's red footprint (US-243); none for the others
            }
            else if (_placing == PlaceKind.Shed) _map.ShowShedGhost(tile, reason == null);
            else if (_placing == PlaceKind.WatchPost)
            {
                _map.ShowWatchPostGhost(_mapVm, tile, reason == null);
                WatchPostSheet.Reach(_ctx, tile, out List<int> more, out List<int> already);
                _map.ShowReach(more, already);
            }
            else if (_placingHouse)
                _map.ShowHouseGhost(tile, reason == null, global::Sim.Core.People.HouseRules.HousesOn(Sim, tile), Sim.State.Land.Tiles[tile].Terrain == global::Sim.Core.Definitions.Terrain.Quarters);
            else _map.ShowGhost(tile, reason == null);
            if (_placeBar != null) _safeRoot.Remove(_placeBar);
            _placeBar = UiKit.Panel(30);
            _placeBar.name = "SheetActions"; // its buttons stay on one line (ADR 0233)
            _placeBar.style.position = Position.Absolute;
            _placeBar.style.bottom = 24;
            int side = _placingHouse || _placing == PlaceKind.WatchPost ? 3 : 18; // the house's bar has a third button (a home loan, ADR 0071), a watchman's post more to say
            _placeBar.style.left = Length.Percent(side); _placeBar.style.right = Length.Percent(side);
            _placeBar.style.flexDirection = FlexDirection.Row;
            _placeBar.style.alignItems = Align.Center;
            UiKit.Padding(_placeBar, 10, 24);
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.style.flexGrow = 1;
            text.style.flexShrink = 1;
            string what = _placingHouse ? "place.house" : _placing == PlaceKind.Business ? "place.business" : _placing == PlaceKind.Shed ? "place.shed" : "place.";
            if (_placing == PlaceKind.WatchPost) what = global::Sim.Core.Town.StationRules.IsOpen(Sim, global::Sim.Core.Town.StationRules.Police) ? "watch.placeOutpost" : "watch.place";
            Label heading = UiKit.Heading1(_strings.Get(what + (what == "place." ? "title" : "Title"), "name",
                _placing == PlaceKind.Business ? BusinessWords.InSentence(_ctx, Sim.Config.Game.Businesses.Types[_placeType]) : ""), 40);
            heading.style.whiteSpace = WhiteSpace.Normal;
            text.Add(heading);
            string hint = reason ?? (_placing == PlaceKind.WatchPost ? WatchPostSheet.Hint(_ctx, tile) + " " + _strings.Get("watch.placeHint") : _placing == PlaceKind.Business ? BusinessPlacement.Hint(_ctx, tile, _placeType, _placeArg) : _strings.Get(what + (what == "place." ? "hint" : "Hint")));
            if (reason == null && _placing == PlaceKind.Business && BusinessPlacement.SmokeTiles(_ctx, _placeType, tile).Count > 0) hint += " " + _strings.Get("place.kilnSmoke"); // the red acres (US-243)
            text.Add(UiKit.Text(hint, 28, reason == null ? UiKit.Wood : UiKit.Warn, UiKit.Body));
            _placeBar.Add(text);
            ActionVm build = _placingHouse ? HousePlacement.Confirm(_ctx, tile) : _placing == PlaceKind.Shed ? ShedPlacement.Confirm(_ctx, tile) : _placing == PlaceKind.WatchPost ? WatchPostSheet.Confirm(_ctx, tile)
                : _placing == PlaceKind.Business && BusinessWords.Moving(Sim, _placeArg) is global::Sim.Core.Business.Business moving ? BusinessPlacement.Move(_ctx, tile, moving)
                : _placing == PlaceKind.Business ? BusinessPlacement.Confirm(_ctx, tile, _placeType, BusinessWords.Self(_placeArg), BusinessWords.Loan(_placeArg), BusinessWords.Size(_placeArg), BusinessWords.Animal(_placeArg)) : HutPlacement.Confirm(_ctx, tile);
            void Build()
            {
                Command c = build.Create(Sim.State.Clock.SimTime);
                CommandResult r = Sim.Execute(c);
                if (!r.Accepted) { _guide.Rejected(Sim, c, r.Reason); CodexRejected(r.Reason); Toast(_ctx.Reject(r.Reason)); return; }
                StopPlacing();
                AfterCommands();
            }
            _placeBar.Add(UiKit.MakeButton(build.Label, ActionLook.Primary, () =>
            {
                if (build.Opens.HasValue) // from the Township the kind of home is chosen first (US-303)
                {
                    StopPlacing();
                    _safeRoot.schedule.Execute(() => OpenSheet(build.Opens.Value));
                    return;
                }
                // A house, hut, shed or business asks first with its numbers (spec 008 §3.15).
                ConfirmCardVm card = ConfirmCards.For(_ctx, build.Create(Sim.State.Clock.SimTime));
                if (card == null) Build();
                else _sheet.ConfirmCard(card, Build, () => { }, key => _strings.Get(key));
            }, build.Detail, build.Enabled));
            if (_placingHouse)
            {
                // ADR 0071: build with the bank's home loan, choosing the term on its sheet.
                ActionVm loan = HousePlacement.WithLoan(_ctx, tile);
                _placeBar.Add(UiKit.MakeButton(loan.Label, ActionLook.Secondary, () =>
                {
                    StopPlacing();
                    _safeRoot.schedule.Execute(() => OpenSheet(loan.Opens.Value)); // built on the next tick, so its buttons take touches
                }, loan.Detail, loan.Enabled));
            }
            _placeBar.Add(UiKit.MakeButton(_strings.Get("action.cancel"), ActionLook.Secondary, StopPlacing));
            _safeRoot.Add(_placeBar);
        }

        private void StopPlacing()
        {
            _input.Placing = null;
            _ghostTile = -1;
            _map.HideGhost();
            if (_placeBar != null) { _safeRoot.Remove(_placeBar); _placeBar = null; }
        }

        // ---- While you were away, the people part (US-182) ----

        private void ShowAway()
        {
            AwayCard.Vm vm = AwayCard.Build(_ctx, Sim.LastAwayReport);
            if (vm == null) return; // nothing happened: no card (ADR 0043 §8)
            _guide.AwayCardShown(Sim); // "Welcome back" follows the card (spec 009 §3.3)
            _popUps.Add(PopUp.Away, () => { OpenAway(vm); return true; });
        }

        private void OpenAway(AwayCard.Vm vm)
        {
            _sheet.Away(vm, _strings.Plural("hud.collect", vm.ReadyCount), _strings.Get("away.seeReport"), _strings.Get("action.close"),
                _strings.Plural("away.more", vm.More.Count), CollectAll, () => OpenSheet(new SheetRequest("Report", vm.ReportPeriod)));
        }

        private void CollectAll()
        {
            foreach (Command c in CollectAllCommands()) Sim.Execute(c);
            AfterCommands();
            // What didn't fit: one prompt to sell the rest to the trader, never without asking (spec 008 §3.9).
            CollectRestVm rest = CollectAllRest.Build(Sim);
            if (rest == null) return;
            ShowCard(Cards.SellRest(_ctx, rest), id =>
            {
                if (id != SettingsIds.Yes) return;
                CollectRestVm now = CollectAllRest.Build(Sim); // stamped now: a second may have passed since the card opened
                if (now == null) return;
                foreach (Command c in now.Commands) Sim.Execute(c);
                AfterCommands();
            });
        }

        private List<Command> CollectAllCommands() { return ViewCollect.Commands(Sim, Sim.State.Clock.SimTime); }
    }
}
