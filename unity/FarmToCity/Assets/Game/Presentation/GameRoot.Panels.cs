using System;
using Game.Presentation.Motion;
using Game.Presentation.Ui;
using Game.Services;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.View.Text;
using Sim.View.Views;
using HiringRules = Sim.Core.People.HiringRules;
using UnityEngine;

namespace Game.Presentation
{
    /// <summary>
    /// The Sprint 7 panels and settings (spec 008 §3.3–§3.6, §3.13, ADR 0043): the HUD's and the sheets' wiring, every panel's sheet,
    /// the Why? card, and how the game looks and sounds (number format, text size, reduced motion, sound, haptics).
    /// </summary>
    public sealed partial class GameRoot
    {
        private Sounds _sounds;

        // ---- the settings file (spec 008 §3.13): PlayerPrefs, never in the town ----

        /// <summary>The text size in percent: 80, 100 or 125 (ADR 0044 §4); a size no longer offered (150) reads as 100.</summary>
        private static int TextSize { get { int t = PlayerPrefs.GetInt("look.text", 100); return Array.IndexOf(SettingsIds.TextSizes, t) >= 0 ? t : 100; } set { PlayerPrefs.SetInt("look.text", value); PlayerPrefs.Save(); } }
        private static bool SoundOn { get { return PlayerPrefs.GetInt("look.sound", 1) == 1; } set { PlayerPrefs.SetInt("look.sound", value ? 1 : 0); PlayerPrefs.Save(); } }
        private static bool HapticsOn { get { return PlayerPrefs.GetInt("look.haptics", 1) == 1; } set { PlayerPrefs.SetInt("look.haptics", value ? 1 : 0); PlayerPrefs.Save(); } }

        /// <summary>Reduced motion: the player's choice once made, iOS's Reduce Motion until then.</summary>
        private static bool ReducedMotion
        {
            get { return PlayerPrefs.HasKey("look.reducedMotion") ? PlayerPrefs.GetInt("look.reducedMotion") == 1 : NativeFeel.SystemReducesMotion; }
            set { PlayerPrefs.SetInt("look.reducedMotion", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Numbers: the player's choice once made, the phone's region until then (spec 008 §3.11).</summary>
        private NumberFormat Numbers
        {
            get { return PlayerPrefs.HasKey("look.numbers") ? (NumberFormat)PlayerPrefs.GetInt("look.numbers") : Formatter.FormatForRegion(RegionCode()); }
            set { PlayerPrefs.SetInt("look.numbers", (int)value); PlayerPrefs.Save(); }
        }

        private void ApplyLookAndSound()
        {
            _tweens.ReducedMotion = ReducedMotion;
            _sounds.Enabled = SoundOn;
            _document.panelSettings.scale = TextSize / 100f;
            if (Numbers != _format)
            {
                _format = Numbers;
                _fmt = new Formatter(_strings, _format);
                NewContext();
            }
        }

        private void Haptic() { if (HapticsOn) NativeFeel.LightTap(); }

        /// <summary>Settings' look and sound rows (ADR 0043 §9). True when handled.</summary>
        private bool LookAction(string id)
        {
            NumberFormat before = _format;
            int size = TextSize;
            if (id == SettingsIds.NumbersIndian) Numbers = NumberFormat.Indian;
            else if (id == SettingsIds.NumbersWestern) Numbers = NumberFormat.Western;
            else if (id.StartsWith(SettingsIds.TextPrefix, StringComparison.Ordinal)) TextSize = int.Parse(id.Substring(SettingsIds.TextPrefix.Length));
            else if (id == SettingsIds.ReducedMotion) ReducedMotion = !ReducedMotion;
            else if (id == SettingsIds.Sound) SoundOn = !SoundOn;
            else if (id == SettingsIds.Haptics) { HapticsOn = !HapticsOn; Haptic(); }
            else return false;
            ApplyLookAndSound();
            if (_format != before || TextSize != size)
            {
                // The formatter or the scale changed: a fresh HUD and Settings sheet in the new look, its way back kept.
                BuildUi();
                Refresh(false);
                Display(new SheetRequest("Settings", 0));
            }
            return true;
        }

        // ---- the HUD and the sheets ----

        /// <summary>Builds the HUD, the sheet presenter, the toast and the developer panel (again after the look changes).</summary>
        private void BuildUi()
        {
            _safeRoot.Clear();
            _fx = new Fx(_safeRoot, _tweens, _ui.MaxFlyingPerEvent, _ui.MaxFlyingTotal);
            _hud = new HudPresenter(_safeRoot, _tweens, _strings, _fmt)
            {
                OnStore = () => OpenSheet(new SheetRequest("Store", 0)),
                OnCollect = CollectAll,
                OnPeople = () => OpenSheet(new SheetRequest("People", 0)),
                OnTown = () => OpenSheet(new SheetRequest("Town", 0)),
                OnForecast = () => OpenSheet(new SheetRequest("Forecast", 0)),
                OnMoney = () => OpenSheet(new SheetRequest("Money", 0)),
                OnMenu = () => OpenSheet(new SheetRequest("Menu", 0)),
                OnAlerts = () => OpenSheet(new SheetRequest("Alerts", 0)),
                OnFestival = () => OpenSheet(new SheetRequest(FestivalSheet.Kind, 0)),
                OnOrders = () => OpenSheet(new SheetRequest("Orders", 0)),
                OnBusinesses = () => OpenSheet(new SheetRequest(BusinessHub.Kind, 0)),
                OnCouncil = () => OpenSheet(Mayor.Open(Sim)),
                OnOverlays = OnOverlaysButton,
                OnUrgent = () => _sounds.Play("urgent"),
            };
            _sheet = new SheetPresenter(_safeRoot, _tweens)
            {
                OnAction = OnSheetAction,
                OnFertiliser = OnFertiliser,
                OnClosed = OnSheetClosed,
                OnWhy = ShowWhy,
                OnOpenRow = Push,
                OnAmountSet = ReplaceSheet,
                CanGoBack = () => _back.Count > 0,
                OnBack = Back,
                OnSearch = text => { if (_open.HasValue) _open = new SheetRequest(_open.Value.Kind, _open.Value.Id, text); },
                OkLabel = _strings.Get("action.ok"),
                WhyLabel = _strings.Get("why.label"),
            };
            BuildOverlays();
            BuildToast();
            BuildCodexToast();
            BuildStoryToast();
            BuildMilestoneToast();
            StartPopUps();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            _dev = new DevTools.DevPanel(_safeRoot, new DevTools.DevPanel.Host
            {
                Sim = () => Sim,
                Advance = (s, mode) => { Sim.Execute(new DebugAdvance(s, mode)); AfterCommands(); },
                Snapshot = () => _snapshot = Sim.State.Clone(),
                NextEra = () =>
                {
                    CommandResult r = Sim.Execute(new DebugNextEra());
                    AfterCommands();
                    return r.Accepted ? "Era: " + Sim.Config.Game.Onboarding.Eras[Sim.State.Era.Current].Id : "Next era: " + r.Reason;
                },
                Restore = RestoreSnapshot,
                Status = () => "snapshot " + (_snapshot == null ? "none" : "saved") + " · era " + (Sim.State.Era == null ? "none" : Sim.Config.Game.Onboarding.Eras[Sim.State.Era.Current].Id),
                Visibility = v => _hud.SetVisible(v),
            });
            _hud.OnTimeHeld = () => _dev.Open();
#endif
        }

        private void ShowWhy(string key, long id)
        {
            _ctx.LocalNow = DateTime.Now;
            WhyVm why = WhyView.Build(_ctx, key, id);
            // On the next UI tick: a card built inside a click handler misses its first touch (STATUS, Editor quirks).
            _safeRoot.schedule.Execute(() => _sheet.ShowWhy(why));
        }

        /// <summary>The Sprint 7 sheets (ADR 0043 §4–§7).</summary>
        private SheetRequest ShedSheetRequest() { return new SheetRequest("Tile", Sim.Config.Game.Livestock.Livestock.ShedTile); }

        private void ShowPanel(SheetRequest r, bool refreshOnly)
        {
            switch (r.Kind)
            {
                case "Menu": _sheet.Show(MenuSheet.Build(_ctx), refreshOnly); break;
                case "Letter": _sheet.Show(Letter.List(_ctx), refreshOnly); break;
                case "Progress": _sheet.Show(ProgressSheet.Build(_ctx), refreshOnly); break;
                case ChronicleSheet.Kind: _sheet.Show(ChronicleSheet.Build(_ctx, r.Arg), refreshOnly); break;
                case AlmanacSheet.Kind: _sheet.Show(AlmanacSheet.Build(_ctx, r.Id), refreshOnly); break; // the year's card (spec 029 §7) // spec 029 §7
                case CodexSheet.Kind: _sheet.Show(CodexSheet.Build(_ctx), refreshOnly); break; // spec 018 §7
                case "Lands": _sheet.Show(LandsSheet.Build(_ctx, r.Arg), refreshOnly); break;
                case CropCalendar.Sheet: _sheet.Show(CropCalendar.Build(_ctx), refreshOnly); break; // spec 020 §3.6b
                case CropCalendar.PageSheet: _sheet.Show(CropCalendar.Page(_ctx, (int)r.Id), refreshOnly); break;
                case "Money": _sheet.Show(MoneySheet.Build(_ctx, r.Arg), refreshOnly); break;
                case "Report": _sheet.Show(ReportSheet.Build(_ctx, r.Id, r.Arg), refreshOnly); break;
                case "Year": _sheet.Show(YearSheet.Build(_ctx, r.Id), refreshOnly); break;
                case "Lenders": _sheet.Show(LendersSheet.Build(_ctx), refreshOnly); break;
                case SavingsSheet.Kind: _sheet.Show(SavingsSheet.Build(_ctx), refreshOnly); break;
                case "Books": _sheet.Show(BooksSheet.Build(_ctx), refreshOnly); break;
                case TreasurySheet.Kind: // spec 021 §7
                    _sheet.Show(TreasurySheet.Build(_ctx, r.Arg), refreshOnly);
                    if (r.Id == 1 && !refreshOnly) _sheet.ScrollToHeader(_ctx.Strings.Get("river.header")); // See the river (spec 042 §3.6): the section sits low on the tab
                    break;
                case BuildingSheet.Kind: _sheet.Show(BuildingSheet.Build(_ctx), refreshOnly); break; // spec 025 §3.2: building materials
                case TreasurySheet.BudgetKind: _sheet.Show(TreasurySheet.BudgetSet(_ctx, (int)r.Id), refreshOnly); break; // US-139
                case TaxSheet.Kind: _sheet.Show(TaxSheet.Build(_ctx), refreshOnly); break; // spec 022 §7, US-140
                case PolicySheet.Kind: _sheet.Show(PolicySheet.Build(_ctx), refreshOnly); break; // spec 022 §7, US-141
                case EnlargeSheet.ListKind: _sheet.Show(EnlargeSheet.List(_ctx), refreshOnly); break; // spec 047 §3.5: too small for the town
                case EnlargeSheet.Kind:
                    if (!EnlargeSheet.Offers(Sim, (int)r.Id)) // under way or at its last size: the building's own page says so (after its own command, AfterRun goes there)
                    {
                        if (!refreshOnly) Return(EnlargeSheet.Building(Sim, (int)r.Id));
                        break;
                    }
                    _sheet.Show(EnlargeSheet.Build(_ctx, (int)r.Id), refreshOnly);
                    break;
                case TreasurySheet.GiveKind: _sheet.Show(TreasurySheet.Give(_ctx), refreshOnly); break;
                case TreasurySheet.BooksKind: _sheet.Show(TreasurySheet.Books(_ctx), refreshOnly); break;
                case TreasurySheet.StatementKind: _sheet.Show(TreasurySheet.Statement(_ctx, r.Id, r.Arg), refreshOnly); break;
                case "Borrow": _sheet.Show(BorrowSheet.Build(_ctx, (int)r.Id, r.Arg), refreshOnly); break;
                case "Repay":
                    Loan loan = Sim.State.Credit.Loans.Find(l => l.Id == r.Id);
                    if (loan == null || !loan.IsOpen) { Return(new SheetRequest("Money", 0, MoneySheet.Wealth)); break; } // repaid in full
                    _sheet.Show(Repay.Build(_ctx, r.Id), refreshOnly);
                    break;
                case "LandLoan": _sheet.Show(LandLoanSheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case "SellLand": _sheet.Show(SellLandSheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case "Founder": _sheet.Show(FounderSheet.Build(_ctx), refreshOnly); break;
                case "Good": _sheet.Show(GoodSheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case "Offer": _sheet.Show(GoodSheet.Offer(_ctx, (int)r.Id, r.Arg), refreshOnly); break;
                case "BuyInputs": _sheet.Show(BuyInputsSheet.Build(_ctx), refreshOnly); break;
                case "BuyInput": _sheet.Show(BuyInputsSheet.One(_ctx, (int)r.Id), refreshOnly); break;
                case "Mandi": _sheet.Show(MandiSheet.Build(_ctx, r.Arg), refreshOnly); break;
                case GodownSheet.Kind: _sheet.Show(GodownSheet.Build(_ctx), refreshOnly); break;
                case ColdStoreSheet.Kind: _sheet.Show(ColdStoreSheet.Build(_ctx), refreshOnly); break;
                case "Forecast": _sheet.Show(ForecastView.Sheet(_ctx), refreshOnly); break;
                case "Alerts": _sheet.Show(Alerts.Sheet(_ctx), refreshOnly); break;
                case "Orders": _sheet.Show(OrdersSheet.Build(_ctx), refreshOnly); break;
                case "BuyAnimal": _sheet.Show(AnimalBuySheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case "AnimalLoan": _sheet.Show(AnimalLoanSheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case "HouseLoan": _sheet.Show(HouseLoanSheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case SchoolSheet.LoanKind: _sheet.Show(SchoolSheet.LoanSheet(_ctx), refreshOnly); break; // spec 018 §7
                case RoadSheet.LoanKind: _sheet.Show(RoadSheet.LoanSheet(_ctx), refreshOnly); break; // spec 023 §3.3
                case ClinicSheet.ClinicLoanKind: _sheet.Show(ClinicSheet.LoanSheet(_ctx, false), refreshOnly); break; // spec 023 §3.1
                case ClinicSheet.QuartersLoanKind: _sheet.Show(ClinicSheet.LoanSheet(_ctx, true), refreshOnly); break;
                case EventSheet.CardKind: ShowOrClose(EventSheet.Card(_ctx, r.Id), refreshOnly); break; // spec 027: one card, its choices and what each costs
                case EventSheet.ListKind: _sheet.Show(EventSheet.List(_ctx), refreshOnly); break; // Menu → Events
                case FestivalSheet.Kind: _sheet.Show(FestivalSheet.Build(_ctx, r.Arg), refreshOnly); break; // spec 026 §3.1: where, who pays, which day
                case TownLifeSheet.PromiseKind: _sheet.Show(TownLifeSheet.Promise(_ctx, r.Id), refreshOnly); break; // spec 026 §3.2: when to keep a petition by
                case EquipmentSheet.Kind: _sheet.Show(EquipmentSheet.Build(_ctx), refreshOnly); break; // spec 013 §7
                case MachineLoanSheet.Kind: _sheet.Show(MachineLoanSheet.Build(_ctx, (int)r.Id), refreshOnly); break;
                case OperatorSheet.Kind: _sheet.Show(OperatorSheet.Build(_ctx, (int)r.Id, r.Arg), refreshOnly); break; // spec 044 §3.6
                case "Animal":
                    if (global::Sim.Core.Livestock.LivestockRules.Find(Sim, r.Id) == null) { Return(ShedSheetRequest()); break; } // sold
                    _sheet.Show(AnimalSheet.Build(_ctx, r.Id), refreshOnly);
                    break;
            }
        }

        /// <summary>
        /// After a sheet's command: the sheet closes when the work is done (Hay Day style), stays open where the next choice follows
        /// (the store, people, the founder, money, a good, alerts), and returns to its hub after a step (an offer to its good, a loan
        /// to Money and loans, a purchase to Buy inputs). A spray keeps its sheet.
        /// </summary>
        private void AfterRun(Command[] commands)
        {
            if (!_open.HasValue) return;
            SheetRequest r = _open.Value;
            switch (r.Kind)
            {
                case ExportSheets.OfferKind: Return(new SheetRequest("Business", global::Sim.Core.Business.ExportRules.Of(Sim)?.Id ?? 0)); return; // signed or refused: the house, the contract or the next offer there
                case ShareSheets.BuyKind: case ShareSheets.SellKind: Return(new SheetRequest(ShareSheets.CompanyKind, r.Id)); return; // bought or sold: the company's page, what you hold there
                case TitleSheet.Kind: _sheet.Close(); return; // chosen: its banner comes in over the town (spec 053 §3.4)
                case TrafficViews.Kind: Return(new SheetRequest("Tile", Sim.Config.Game.Roads.Roads[(int)r.Id].Tiles[0])); return; // asked or paid: the road's page says how far it is
                case ExportSheets.CityKind: return; // ended: the city's page says what it cost
                case MallSheets.AskKind: case MallSheets.TenantKind: // the next name to let to, or what the lease does now (spec 051 §3.2)
                case "Store": case "People": case "Hand": case "Town": case "Household": case "Citizen": case "Business": case "Founder": case "Money": case "Good": case "Alerts": case SavingsSheet.Kind: case TreasurySheet.Kind: case TaxSheet.Kind: case PolicySheet.Kind: case "Settings": case "Orders": case GodownSheet.Kind: case ColdStoreSheet.Kind: case EquipmentSheet.Kind: case BuildingSheet.Kind: case FestivalSheet.Kind: return; // the godown's sheet stays: see what moved there (ADR 0087)
                case "Offer": Return(new SheetRequest("Good", r.Id)); return;
                case ZoningViews.SheetKind: case FlatViews.MakeKind: case FlatViews.BuildKind: if (_back.Count > 0) Back(); else _sheet.Close(); return; // chosen: back to the field, what was chosen there
                case TownLifeSheet.PromiseKind: Return(new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.LifeTab)); return; // promised: back to the Town life tab, the petition marked
                case EnlargeSheet.Kind: Return(EnlargeSheet.Building(Sim, (int)r.Id)); return; // started: its page shows the work
                case TreasurySheet.GiveKind: Return(new SheetRequest(TreasurySheet.Kind, 0)); return; // given: back to the treasury to see its balance
                case TreasurySheet.BudgetKind: Return(new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)); return; // set: back to the Budget tab, the new figure there
                case "Borrow": case "Repay": Return(new SheetRequest("Money", 0, MoneySheet.Wealth)); return;
                case "BusinessCash": Return(_back.Count > 0 && _back[_back.Count - 1].Kind == BusinessHub.Kind ? new SheetRequest(BusinessHub.Kind, 0, BusinessHub.CashTab) : new SheetRequest("Business", r.Id, BusinessSheet.Books)); return; // the hub it came from (take from the next), else see the cash move in its books
                case "BusinessClose": Return(new SheetRequest("Businesses", 0)); return;
                case SupplySheet.CapKind: Return(new SheetRequest("Business", r.Id, SupplySheet.Tab)); return; // chosen: back to the Supply tab, the new cap there
                case "BuyInput":
                    // Back where the purchase started: Buy inputs, the shed's Fill, a buy card, an alert.
                    if (_back.Count > 0) Back(); else Return(new SheetRequest("BuyInputs", 0));
                    return;
                case "BuyAnimal": case "AnimalLoan": case "Animal": Return(ShedSheetRequest()); return;
                case MachineLoanSheet.Kind: Return(new SheetRequest(EquipmentSheet.Kind, 0)); return; // bought: see it among yours
                case OperatorSheet.Kind: // posted for: the board with the applicants; otherwise the machine among yours
                    if (commands[commands.Length - 1] is PostJob posted) Return(new SheetRequest("Word", posted.Place));
                    else Return(new SheetRequest(EquipmentSheet.Kind, 0));
                    return;
                case "Hire": if (_back.Count > 0) Back(); else Return(new SheetRequest("People", 0)); return; // back to People: who's working
                case "Word": return; // the board stays: the post, a reference asked, a talk
                case EventSheet.CardKind: if (_back.Count > 0) Back(); else _sheet.Close(); return; // answered: the card is gone; back to the Events list or the bell it came from
                case "HrEvent": if (_back.Count > 0) Back(); else _sheet.Close(); return; // answered: back to the alerts it came from
                case PlantSheets.LineKind: return; // a line switched or its own crop chosen: the sheet stays and shows it
                case ExitSheet.Kind: return; // listed, rushed or cancelled: the sheet stays and shows it
                case YourBondSheet.Kind: return; // lots bought or sold: the sheet stays and shows the lots now (spec 040 §3.7)
                case OwnerSheet.OwnersKind: return; // a share bought back: the sheet stays and shows the owners now
                case OwnerSheet.CardKind: if (_back.Count > 0) Back(); else _sheet.Close(); return; // answered: the card is gone; back to the owners or the bell it came from
                case BusinessHub.Kind: return; // added, taken out or changed: the sheet stays and shows it
                case FamilyCollegeSheet.Kind: case ScholarSheet.SubjectKind: case ScholarSheet.BackKind: if (_back.Count > 0) Back(); else _sheet.Close(); return; // answered: back to where it was opened
                case HoldingSheet.OfferKind: Return(new SheetRequest("Word", HiringRules.HoldingPlace)); return; // back to the general manager's page
                case ManagerSheet.OfferKind: Return(new SheetRequest("Word", HiringRules.ManagerPlace)); return; // back to the manager's page: hired, countered or gone
                case "TownOffer": Return(new SheetRequest("Citizen", r.Id)); return; // back to their card: hired, countered or not
                case "JobOffer":
                    long place = r.Arg == null ? 0 : long.Parse(r.Arg, System.Globalization.CultureInfo.InvariantCulture);
                    if (global::Sim.Core.Equipment.OperatorRules.IsPlace(place) && Sim.State.People.Workers.Exists(w => w.Place == place)) Return(new SheetRequest(EquipmentSheet.Kind, 0)); // hired: see them on the machine
                    else Return(new SheetRequest("Word", place)); // back to the job's page: countered or gone
                    return;
            }
            Command done = commands[commands.Length - 1];
            if (done is MoveShop) { if (_back.Count > 0) Back(); else _sheet.Close(); return; } // moved: back to where you chose (spec 037 §3.5)
            if (done is LetShop || done is EndShopLease || done is RenewShopLease) return; // the house sheet stays: see the shop's row change
            if (done is FoundBusiness onAcre && r.Kind == "BusinessPlan" && ShopAcreSheet.Is(Sim, onAcre.TileId)) { Return(new SheetRequest("Tile", onAcre.TileId)); return; } // beside another shop: see the two (ADR 0387)
            if (done is FoundBusiness inHouse && inHouse.House > 0)
            {
                Return(new SheetRequest("Tile", Sim.State.Land.Buildings.Find(x => x.Id == inHouse.House).TileId)); // opened in your shop-house: see it there
                return;
            }
            if (done is PickGarden && r.Kind == "Tile") return; // the yard's list stays: pick the next bed (US-327)
            // The shed sheet stays open: building, buying from neighbours on or off, the hand's animals order (spec 012 §7).
            if (r.Kind == "Tile" && Sim.Config.Game.Livestock != null && r.Id == Sim.Config.Game.Livestock.Livestock.ShedTile) return;
            if (r.Kind == "Tile" && Sim.State.Businesses != null && Sim.State.Businesses.Businesses.Exists(x => x.TileId == r.Id)) return; // a business's card stays: its worker, its settings
            if (commands[commands.Length - 1] is Spray || commands[commands.Length - 1] is HireLabourers) return; // the field sheet stays: see who's on it
            Command last = commands[commands.Length - 1];
            if (last is WidenTownPlan || last is BuyEstatePlot || last is LeaseEstatePlot || last is EndEstateLease || last is SetHouseLayout) return; // the sheet stays: see it inside the plan, or the plot taken
            if (last is InstallPump || last is SetPumpAcres || last is SetBorewellAcres || last is DrillBorewell || last is BuildChannel || last is LayDrip)
                return; // the field sheet stays: see its water change (spec 013 §7)
            _sheet.Close();
        }
    }
}
