using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.View.Views
{
    public enum AlertLevel
    {
        Urgent = 0,
        Decision = 1,
        Info = 2,
    }

    public sealed class AlertVm
    {
        public AlertLevel Level { get; internal set; }
        public string Text { get; internal set; }

        /// <summary>The alert's action (Spray, Collect all, Open the store…), or null.</summary>
        public ActionVm Action { get; internal set; }

        /// <summary>The advisor note that can speak under it and what it's about (spec 018 §3.4), or null.</summary>
        internal string Note { get; set; }
        internal long NoteKey { get; set; }

        /// <summary>Picture buttons under the alert's line (the levers of a short close), or empty.</summary>
        public List<ActionVm> Levers { get; } = new List<ActionVm>();
    }

    /// <summary>A ripe field crop that a hand's order or hired labourers would harvest and that does not all fit the store (ADR 0111).</summary>
    public sealed class StandingHarvest
    {
        public int Tile { get; private set; }
        public string Crop { get; private set; }
        public string Field { get; private set; }
        public long Grams { get; private set; }
        public int Good { get; private set; }

        public static List<StandingHarvest> All(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var list = new List<StandingHarvest>();
            if (sim.State.People == null) return list;
            bool labourers = Sim.Core.People.PeopleRules.DayLabourHours(sim) > Sim.Core.Maths.Fixed.Zero;
            foreach (Crop c in sim.State.Farm.Crops)
            {
                if (c.State != CropState.Ready) continue;
                Sim.Core.Definitions.CropDef def = sim.Config.Game.Farm.Crops[c.Def];
                bool taken = labourers || sim.State.People.OrderFor(Sim.Core.People.OrderTargetKind.Field, c.TileId) != null;
                if (!taken || c.HarvestGrams <= Store.Fits(sim, def.OutputGood)) continue;
                list.Add(new StandingHarvest { Tile = c.TileId, Crop = ctx.Strings.Get(def.NameKey).ToLowerInvariant(), Field = PeopleWords.Field(ctx, c.TileId), Grams = c.HarvestGrams, Good = def.OutputGood });
            }
            return list;
        }
    }

    /// <summary>Alerts (spec 008 §3.10), derived from the state at each refresh, urgent first.</summary>
    public static class Alerts
    {
        /// <summary>
        /// On the season's last day, when the close would take more than your cash (spec 019 §3.5): what's short and what would go unpaid, with the
        /// levers (your savings, the store, a hand, a loan). Once you've said yes to your savings it says so, with a way back; with the standing
        /// choice and enough savings there is nothing to warn of.
        /// </summary>
        private static void CloseShort(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            SeasonVm season = SeasonBook.Build(ctx, false);
            long shortBy = season.Short;
            if (shortBy == 0) return;
            long deposit = SavingsRules.Balance(sim), saved = SavingsRules.WillCover(sim) ? deposit : 0; // what your savings will pay
            if (saved >= shortBy)
            {
                if (!SavingsRules.Consented(sim)) return;
                ActionVm back = SavingsCover.Lever(ctx, shortBy);
                var covered = new AlertVm { Level = AlertLevel.Info, Text = s.Get("alert.closeShortCovered", "amount", ctx.Fmt.Coins(shortBy)) };
                covered.Levers.Add(Pictured(back, "savings"));
                list.Add(covered);
                return;
            }
            var alert = new AlertVm
            {
                Level = AlertLevel.Urgent,
                Text = saved > 0 ? s.Get("alert.closeShortStill", "saved", ctx.Fmt.Coins(saved), "short", ctx.Fmt.Coins(shortBy - saved)) // your savings can't cover it all
                    : s.Get("alert.closeShort", "short", ctx.Fmt.Coins(shortBy), "who", season.ShortWho, "total", ctx.Fmt.Coins(season.DueTotal), "cash", ctx.Fmt.Coins(sim.State.Ledger.Cash)),
            };
            ActionVm cover = SavingsCover.Lever(ctx, shortBy);
            if (cover != null) alert.Levers.Add(Pictured(cover, "savings"));
            alert.Levers.Add(Pictured(ActionVm.Open("lever:store", s.Get("alert.lever.store"), new SheetRequest("Store", 0)), "store"));
            alert.Levers.Add(Pictured(ActionVm.Open("lever:people", s.Get("alert.lever.people"), new SheetRequest("People", 0)), "person_hand_m"));
            if (sim.State.Credit != null) alert.Levers.Add(Pictured(ActionVm.Open("lever:borrow", s.Get("alert.lever.borrow"), new SheetRequest("Lenders", 0)), "bank"));
            list.Add(alert);
        }

        private static ActionVm Pictured(ActionVm a, string icon) { a.Icon = icon; return a; }

        /// <summary>The id of the Collect all action: the presentation runs <see cref="CollectAll"/>.</summary>
        public const string CollectId = "collectAll";

        public static List<AlertVm> Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var list = new List<AlertVm>();
            long t = ctx.Now, S = sim.Clock.SecondsPerSeason;

            // Urgent: the close would take more than your cash on the season's last day (living, loans, hands, rent and the rest: ADR 0101 §2); a missed payment or a final notice.
            FounderState f = sim.State.Farm.Founder;
            if (S - t % S <= ClockDef.SecondsPerDay) CloseShort(ctx, list);
            if (sim.State.Credit != null)
            {
                if (sim.State.Credit.PendingForeclosure)
                    list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = LoanWords.FinalNotice(ctx), Note = "missedPayment", Action = ActionVm.Open("money", s.Get("action.open"), new SheetRequest("Money", 0, MoneySheet.Wealth)) });
                foreach (Loan l in sim.State.Credit.Loans)
                    if (l.IsOpen && l.HasArrears && l.BusinessId != 0)
                        list.Add(new AlertVm { Level = AlertLevel.Urgent, Note = "missedPayment", Text = s.Get("alert.businessMissed", "name", BusinessWords.InSentence(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, sim.State.Businesses.Find(l.BusinessId)))),
                            Action = ActionVm.Open("repay:" + l.Id, s.Get("money.repay"), new SheetRequest("Repay", l.Id)) });
                    else if (l.IsOpen && l.HasArrears)
                        list.Add(new AlertVm { Level = AlertLevel.Urgent, Note = "missedPayment", Text = s.Get("alert.missed", "lender", s.Get(sim.Config.Game.Credit.Lenders[l.Lender].NameKey)), Action = ActionVm.Open("repay:" + l.Id, s.Get("money.repay"), new SheetRequest("Repay", l.Id)) });
            }

            // A business short of cash (spec 016 §3.10): its card says why and what to do.
            if (sim.State.Businesses != null)
                foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                    if (Sim.Core.Business.BusinessBooks.Short(sim, b))
                        list.Add(new AlertVm
                        {
                            Level = AlertLevel.Urgent,
                            Note = "overdraft", NoteKey = b.Id,
                            Text = s.Get(b.Worker == Sim.Core.Business.WorkerKind.None ? "alert.businessNoWorker" : "alert.businessShort", "name", BusinessWords.InSentence(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, b))),
                            Action = ActionVm.Open("business:" + b.Id, s.Get("action.open"), new SheetRequest("Business", b.Id)),
                        });

            // A seller stopped delivering to a business that has not paid (spec 028 §3.1): its Orders tab says how to start it again.
            if (sim.State.Businesses != null && Sim.Core.Business.InvoiceRules.State(sim) != null)
                foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                    if (b.Status == Sim.Core.Business.BusinessStatus.Open && Sim.Core.Business.InvoiceRules.Of(sim, b, false).Exists(i => i.Stage == Sim.Core.Business.InvoiceStage.Overdue))
                        list.Add(new AlertVm
                        {
                            Level = AlertLevel.Urgent, Note = "invoiceStopped", NoteKey = b.Id,
                            Text = s.Get("alert.invoiceStopped", "name", BusinessWords.InSentence(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, b))),
                            Action = ActionVm.Open("business:" + b.Id, s.Get("action.open"), new SheetRequest("Business", b.Id, InvoiceSheet.Tab)),
                        });

            // A business sold in the last two days (spec 028 §3.3): the card says where every coin went.
            if (Sim.Core.Business.ExitRules.State(sim) != null)
                foreach (Sim.Core.Business.SaleRecord sale in Sim.Core.Business.ExitRules.State(sim).Sales)
                    if (t - sale.At < 2 * 86_400L)
                    {
                        long saleId = sale.Id;
                        list.Add(new AlertVm
                        {
                            Level = AlertLevel.Info, Note = "businessSold", NoteKey = saleId,
                            Text = s.Get("alert.businessSold", "name", s.Get(sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType(sale.TypeId)].NameKey).ToLowerInvariant(), "price", ctx.Fmt.Coins(sale.Price)),
                            Action = ActionVm.Open("sale:" + saleId, s.Get("action.open"), new SheetRequest(ExitSheet.ReceiptKind, saleId)),
                        });
                    }

            // An investor, a partner or a rival waiting for your answer (spec 028 §3.4).
            OwnerSheet.Alerts(ctx, list);

            // Decisions: pests, spoiling soon, the store nearly full.
            long grace = sim.Config.Game.Farm.Farm.ReadyGraceSeconds, warn = ctx.Ui.SpoilWarningHours * 3600L;
            foreach (Crop c in sim.State.Farm.Crops)
            {
                string crop = s.Get(sim.Config.Game.Farm.Crops[c.Def].NameKey), field = PeopleWords.Field(ctx, c.TileId);
                int tile = c.TileId;
                if (c.State == CropState.Growing && c.Outbreak != Outbreak.None && c.Spray == SprayState.None)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("alert.pests", "field", field), Note = "pests", NoteKey = tile, Action = ActionVm.Checked(ctx, "spray:" + tile, s.Get("action.spray"), null, ActionKind.Primary, at => new Spray(at, tile)) });
                long left = c.ReadyAt + grace - t;
                if (c.State == CropState.Ready && left > 0 && left <= warn)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("alert.spoiling", "crop", crop, "field", field, "time", ctx.Fmt.Duration(left)), Action = ActionVm.Checked(ctx, "harvest:" + tile, s.Get("action.harvest"), null, ActionKind.Primary, at => new Harvest(at, tile, Overflow.StoreOnly)) });
            }
            foreach (Tree tree in sim.State.Farm.Trees)
            {
                long left = tree.RipeAt + grace - t;
                long slot = tree.SlotId;
                if (tree.RipeGrams > 0 && left > 0 && left <= warn)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("alert.fruitSpoiling", "tree", s.Get(sim.Config.Game.Farm.Trees[tree.Def].NameKey), "time", ctx.Fmt.Duration(left)), Action = ActionVm.Checked(ctx, "pick:" + slot, s.Get("action.pick"), null, ActionKind.Primary, at => new PickFruit(at, slot, Overflow.StoreOnly)) });
            }
            if (sim.State.Orchards != null) // an orchard's batch: open its sheet to pick or sell on the trees (ADR 0090 §4)
                foreach (Orchard o in sim.State.Orchards.Orchards)
                {
                    long left = o.RipeAt + grace - t;
                    if (o.RipeGrams == 0 || left <= 0 || left > warn) continue;
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("alert.orchardSpoiling", "tree", s.Get(sim.Config.Game.Farm.Trees[o.Def].NameKey),
                        "field", PeopleWords.Field(ctx, o.TileId), "time", ctx.Fmt.Duration(left)), Action = ActionVm.Open("orchard:" + o.TileId, s.Get("action.see"), new SheetRequest("Tile", o.TileId)) });
                }
            // A ripe field a hand's order or hired labourers would harvest that doesn't all fit: what still stands (ADR 0111).
            foreach (StandingHarvest st in StandingHarvest.All(ctx))
            {
                var standing = new AlertVm { Level = AlertLevel.Decision, Text = s.Get("alert.standing", "qty", ctx.Fmt.Kg(st.Grams), "crop", st.Crop, "field", st.Field) };
                standing.Levers.Add(Pictured(ActionVm.Open("lever:sellSome:" + st.Tile, s.Get("alert.lever.sellSome"), new SheetRequest("Store", 0)), "store"));
                if (GodownRules.Holds(sim, st.Good)) // only for what a godown keeps: potatoes stay home (ADR 0103)
                    standing.Levers.Add(Pictured(ActionVm.Open("lever:rentSpace:" + st.Tile, s.Get("alert.lever.rentSpace"), new SheetRequest(GodownSheet.Kind, 0)), "granary"));
                list.Add(standing);
            }
            long used = Store.UsedGrams(sim), cap = Store.CapacityGrams(sim);
            if (cap > 0 && used * 100 >= cap * ctx.Ui.StoreNearlyFullPercent)
                list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("alert.storeFull"), Action = ActionVm.Open("store", s.Get("action.open"), new SheetRequest("Store", 0)) });

            // The shed (spec 012 §3.7): straw or feed running low, with Fill.
            Sim.Core.Livestock.LivestockState herd = sim.State.Livestock;
            if (herd != null && herd.Animals.Count > 0)
            {
                Sim.Core.Definitions.LivestockDefs ld = sim.Config.Game.Livestock;
                foreach (int good in new[] { ld.Straw, ld.Feed })
                {
                    bool low = good == ld.Straw ? herd.StrawLow : herd.FeedLow;
                    if (!low) continue;
                    long days = Sim.Core.Livestock.LivestockRules.DaysLeft(sim, good);
                    list.Add(new AlertVm
                    {
                        Level = AlertLevel.Decision,
                        Note = "feed", NoteKey = good,
                        Text = s.Get(days > 0 ? "alert.feedLow" : "alert.feedToday", "feed", s.Get(sim.Config.Game.Market.Goods[good].NameKey), "days", s.Plural("why.days", days)),
                        Action = ActionVm.Open("fill:" + good, s.Get("shed.fill"), new SheetRequest("BuyInput", good)),
                    });
                }
            }

            // A plough or tractor with nobody to work it (spec 044 §3.7, §3.8): until someone is named.
            if (Sim.Core.Equipment.EquipmentRules.On(sim))
                foreach (Sim.Core.Equipment.Machine m in sim.State.Equipment.Machines)
                {
                    var md = sim.Config.Game.Equipment.Machines[m.Kind];
                    if (!md.NeedsOperator || Sim.Core.Equipment.OperatorRules.Of(sim, m) != Sim.Core.Equipment.OperatorKind.None) continue;
                    list.Add(new AlertVm
                    {
                        Level = AlertLevel.Decision,
                        Text = s.Get(Sim.Core.Equipment.OperatorRules.Graced(sim, m) ? "alert.operatorGrace" : "alert.operatorNobody", "machine", OperatorSheet.MachineName(ctx, md)),
                        Action = ActionVm.Open("operator:" + m.Kind, s.Get("operator.choose"), OperatorSheet.Request(m.Kind, "change")),
                    });
                }

            // The village's shops this season (spec 017 §3.7): a newcomer set up, the grocer or tea stall changed its price; your shop of that kind opens.
            if (sim.State.Shops != null && sim.State.Businesses != null)
            {
                long season = t / S;
                foreach (Sim.Core.Business.Rival r in sim.State.Shops.All())
                {
                    bool came = r.Newcomer && r.OpenedAt / S == season && r.OpenedAt > 0, changed = r.ChangedAt > 0 && r.ChangedAt / S == season;
                    if (!came && !changed) continue;
                    Sim.Core.Business.Business mine = sim.State.Businesses.Businesses.Find(b => b.Status == Sim.Core.Business.BusinessStatus.Open
                        && Sim.Core.Business.BusinessRules.TypeOf(sim, b).Kind == r.Kind);
                    list.Add(new AlertVm
                    {
                        Level = AlertLevel.Info,
                        Text = came ? ShopAway.Opened(ctx, r.Kind, r.Pitch, r.Gap)
                            : r.PriceFactor < Sim.Core.Business.ShopRules.Defs(sim).Rivals[r.Def].PriceFactor
                            ? s.Get("alert.rivalBelow", "name", s.Get("shop.rival." + r.Id), "price", ShopWords.Price(ctx, r.Kind, r.PriceFactor))
                            : ShopAway.PriceChanged(ctx, r.Id, r.Kind, r.PriceFactor, true),
                        Action = mine == null ? null : ActionVm.Open("business:" + mine.Id, s.Get("action.open"), new SheetRequest("Business", mine.Id)),
                    });
                }
            }

            // Information: ready to collect, a sick day.
            int ready = CollectAll.ReadyCount(sim);
            if (ready > 0) list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Plural("alert.ready", ready), Action = new ActionVm(CollectId, s.Get("alert.collect"), null, ActionKind.Primary, true, null, null) });
            if (f.SickToday) list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get("alert.sick") });
            if (herd != null)
                foreach (Sim.Core.Livestock.Animal a in herd.Animals)
                    if (a.SickDays > 0)
                        list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get("alert.animalSick", "name", a.Name), Action = ActionVm.Open("animal:" + a.Id, s.Get("action.open"), new SheetRequest("Animal", a.Id)) });
            // HR events waiting for an answer (spec 015 §3.7): each opens its sheet with the two choices.
            if (sim.State.People != null)
                foreach (Sim.Core.People.HrEvent e in sim.State.People.HrEvents)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = HrEventSheet.Title(ctx, e), Note = e.Kind == Sim.Core.People.HrEventKind.RaiseRequest ? "raise" : null, NoteKey = e.Id, Action = ActionVm.Open("hr:" + e.Id, s.Get("hr.answer"), new SheetRequest("HrEvent", e.Id)) });
            // A free family house offered to a hand living alone (spec 014 §3.13): Yes from here, or the card.
            if (sim.State.Citizens != null && sim.State.Citizens.OfferHandId != 0)
            {
                Sim.Core.People.Citizen asks = sim.State.Citizens.OfHand(sim.State.Citizens.OfferHandId);
                long hand = sim.State.Citizens.OfferHandId;
                if (asks != null)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get(asks.Female ? "card.familyTitleF" : "card.familyTitleM", "name", TownWords.Name(ctx, asks)),
                        Action = ActionVm.Checked(ctx, "family:" + hand, s.Get("card.familyYes"), null, ActionKind.Primary, at => new AnswerFamilyRequest(at, hand, true)) });
            }
            // Leases in their last season that you haven't answered (US-240): the household sheet has the choices; the market rise applies if you don't.
            if (sim.State.Citizens != null)
            {
                List<Sim.Core.People.Household> due = sim.State.Citizens.Households.FindAll(x => Sim.Core.People.LeaseRules.Due(sim).Contains(x.Id));
                foreach (long lease in Sim.Core.People.LeaseRules.Due(sim))
                {
                    Sim.Core.People.Household lh = sim.State.Citizens.Household(lease);
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get("lease.alert", "family", TownWords.HouseholdMid(ctx, lh, due)), Action = ActionVm.Open("lease:" + lease, s.Get("lease.answer"), new SheetRequest("Household", lease)) });
                }
            }
            TreasuryAlerts(ctx, list);
            return System.Linq.Enumerable.ToList(System.Linq.Enumerable.ThenBy(System.Linq.Enumerable.OrderBy(list, a => (int)a.Level), a => a.Action != null && a.Action.Id == "festival" ? 0 : 1)); // urgent first, then what to decide, then notes; each kind in its own order
        }

        /// <summary>
        /// The town's money (spec 021 §3.6, §3.11): on a season's last day a close that would leave a department unpaid, with its levers (give,
        /// change a tax, revise the budget in its window); and a later budget window, proposed and in force, waiting for a look (ADR 0115).
        /// </summary>
        private static void TreasuryAlerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!TreasuryRules.IsOpen(sim)) return;
            var s = ctx.Strings;
            TreasuryState st = TreasuryRules.State(sim);
            long season = sim.Clock.SecondsPerSeason;
            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            if (season - ctx.Now % season <= ClockDef.SecondsPerDay && f.Short > 0)
            {
                var alert = new AlertVm { Level = AlertLevel.Urgent, Text = s.Get("alert.treasuryShort", "short", ctx.Fmt.Coins(f.Short), "dept", TreasurySheet.Department(ctx, f.FirstUnpaid)) };
                alert.Levers.Add(Pictured(ActionVm.Open("lever:give", s.Get("treasury.give"), new SheetRequest(TreasurySheet.GiveKind, 0)), "coin"));
                alert.Levers.Add(Pictured(ActionVm.Open("lever:tax", s.Get("alert.lever.tax"), new SheetRequest(TaxSheet.Kind, 0)), "deed"));
                alert.Levers.Add(Pictured(st.Window != BudgetWindow.None
                    ? ActionVm.Open("lever:budget", s.Get("alert.lever.budget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab))
                    : new ActionVm("lever:budget", s.Get("alert.lever.budget"), null, ActionKind.Secondary, false, s.Get("alert.lever.budgetLocked", "next", TreasurySheet.NextWindowName(ctx)), null), "menu"));
                list.Add(alert);
            }
            if (st.Window != BudgetWindow.None && !st.WindowSeen && st.Reports.Count > 0) // the first window has its card
                list.Add(new AlertVm
                {
                    Level = AlertLevel.Decision, Text = s.Get(st.Window == BudgetWindow.Revise ? "alert.budgetRevise" : "alert.budgetSet"),
                    Action = ActionVm.Open("budget", s.Get("action.open"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)),
                });
            RepairViews.Alerts(ctx, list); // spec 046 §7
            TrafficPoliceViews.Alerts(ctx, list); // ADR 0381: they left because the town couldn't pay them
            WatchPostSheet.Alerts(ctx, list); // ADR 0380: a watchman's post waiting for its job to be posted
            PetitionNotes.Alerts(ctx, list); // spec 026 §3.2, ADR 0336
            PlantSheets.Alerts(ctx, list); // spec 042 §3.2: a plant idle for want of the grid
            TitleSheet.Alerts(ctx, list); // spec 053 §3.4: a choice of titles, or a Winter that gave none
            ShareSheets.Alerts(ctx, list); // spec 053 §3.2: a company in trouble, its end, and who comes after it
            TrafficViews.Alerts(ctx, list); // spec 053 §3.5: a jam, and an avenue just opened
            ExportSheets.Alerts(ctx, list); // spec 052 §3.1: nobody runs it
            ItSheets.Alerts(ctx, list); // spec 051 §5: idle, a client gone
            MallSheets.Alerts(ctx, list); // spec 051 §5: dark, a lease ending, units standing empty
            FestivalSheet.Alerts(ctx, list); // spec 026 §3.1
            ElectionSheet.Alerts(ctx, list); // spec 041 §3.3: poll day tomorrow; the count is in
            EventSheet.Alerts(ctx, list); // spec 027: a card waits for an answer; a disaster's countdown
            ContractSheet.Alerts(ctx, list); // spec 027 §3.7: the trader has offers
            BuildingSheet.Alerts(ctx, list); // spec 025 §3.2: a build waiting for materials
            if (ClinicRules.InPost(sim) && st.Unpaid[1] > 0) // spec 023 §3.9: the doctor's allowance went unpaid
                list.Add(new AlertVm
                {
                    Level = AlertLevel.Urgent, Text = s.Get("alert.doctorUnpaid"),
                    Action = ActionVm.Open("clinic", s.Get("action.open"), new SheetRequest("Tile", ClinicRules.Def(sim).Tile)),
                });
        }

        /// <summary>The alert list sheet: one row per alert with its action.</summary>
        public static SheetVm Sheet(ViewContext ctx)
        {
            var vm = new SheetVm { Icon = "alert", Title = ctx.Strings.Get("alert.title") };
            List<AlertVm> alerts = Build(ctx);
            int under = AdvisorWords.ForAlerts(ctx, alerts, out AdvisorVm advisor); // one advisor line a sheet (spec 018 §3.4)
            for (int i = 0; i < alerts.Count; i++)
            {
                vm.Lines.Add(new LineVm(ctx.Strings.Get("alert.level." + alerts[i].Level) + " · " + alerts[i].Text, null) { Action = alerts[i].Action });
                if (alerts[i].Levers.Count > 0) vm.Lines.Add(new LineVm(null, null) { Buttons = alerts[i].Levers });
                if (i == under) vm.Lines.Add(new LineVm(advisor.Text, null) { Advisor = advisor });
            }
            if (vm.Lines.Count == 0) vm.Subtitle = ctx.Strings.Get("alert.none");
            return vm;
        }
    }

    /// <summary>What Collect all couldn't fit (spec 008 §3.9): the same commands with SellRestToTrader, priced on a copy of the town.</summary>
    public sealed class CollectRestVm
    {
        public List<Command> Commands { get; } = new List<Command>();
        public long Grams { get; internal set; }
        public long Coins { get; internal set; }
    }

    public static class CollectAllRest
    {
        /// <summary>Null when everything fitted. Run after the StoreOnly commands: what's still ready is offered to the trader.</summary>
        public static CollectRestVm Build(Simulation sim)
        {
            long at = sim.State.Clock.SimTime;
            List<Command> storeOnly = CollectAll.Commands(sim, at);
            if (storeOnly.Count == 0) return null;
            var rest = new CollectRestVm();
            foreach (Command c in storeOnly)
            {
                if (c is Harvest h) rest.Commands.Add(new Harvest(at, h.TileId, Overflow.SellRestToTrader));
                else if (c is PickGarden p) rest.Commands.Add(new PickGarden(at, p.BedId, Overflow.SellRestToTrader));
                else if (c is PickFruit f) rest.Commands.Add(new PickFruit(at, f.SlotId, Overflow.SellRestToTrader));
                else if (c is PickOrchard o) rest.Commands.Add(new PickOrchard(at, o.TileId, Overflow.SellRestToTrader));
            }
            // Exact: run them on a copy of the town and read what the trader paid and how much was sold.
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
            long cash = copy.State.Ledger.Cash;
            foreach (Command c in rest.Commands) copy.Execute(c);
            foreach (SimEvent e in copy.DrainEvents())
                if (e is SoldToTrader s) rest.Grams += s.Quantity;
            rest.Coins = copy.State.Ledger.Cash - cash;
            return rest.Grams == 0 ? null : rest;
        }
    }

    /// <summary>
    /// The full While you were away card (spec 008 §3.9, ADR 0043 §8): farm and people rows, money first, at most
    /// <c>awayRowsMax</c> with "and N more"; null when nothing happened.
    /// </summary>
    public static class AwayCard
    {
        public sealed class Vm
        {
            public string Title { get; internal set; }
            public string Subtitle { get; internal set; }
            public List<LineVm> Lines { get; } = new List<LineVm>();
            public List<LineVm> More { get; } = new List<LineVm>();
            public int ReadyCount { get; internal set; }

            /// <summary>The period of the last season closed while away, or −1.</summary>
            public long ReportPeriod { get; internal set; } = -1;

            // Totals over the events (AC-8).
            public long MarketSales, TraderSales, MandiSales, DayLabour, HomeUse, SpoiledGrams;
            public int Pests, SickDays, Seasons;
        }

        public static Vm Build(ViewContext ctx, IReadOnlyList<SimEvent> events)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new Vm();
            long applied = 0;
            bool capped = false;
            Fixed indexFrom = Fixed.Zero, indexTo = Fixed.Zero;
            var pests = new List<string>();
            int becameReady = 0;
            // Spec 011 §7: what the truck took, the orders and the hands' held sales.
            var truckGrams = new List<KeyValuePair<string, long>>();
            void Truck(string good, long q)
            {
                if (q <= 0) return;
                int i = truckGrams.FindIndex(x => x.Key == good);
                if (i < 0) truckGrams.Add(new KeyValuePair<string, long>(good, q));
                else truckGrams[i] = new KeyValuePair<string, long>(good, truckGrams[i].Value + q);
            }
            var orders = new List<long>();
            var delivered = new Dictionary<long, long>(); // keyed lookups only
            var lapsed = new Dictionary<long, long>();
            var orderGood = new Dictionary<long, string>();
            long paid = 0, held = 0;
            long milkMl = 0, milkPaid = 0, fodderBought = 0, fodderSold = 0, calves = 0, vet = 0, godownRent = 0, interest = 0, savingsPaid = 0, bondCoupon = 0, bondMatured = 0;
            int calfCount = 0, vetCount = 0, keptCount = 0, noRoomCount = 0, grownCount = 0;
            long silagePut = 0, silageFed = 0, hiredFee = 0, hiredDiesel = 0;
            int hiredAcres = 0, tempoLegs = 0;
            var stood = new SortedDictionary<string, Sim.Core.Equipment.IdleReason>(System.StringComparer.Ordinal);
            long tempoNet = 0;
            foreach (SimEvent e in events)
            {
                switch (e)
                {
                    case CropReady _: case BedReady _: case FruitRipe _: case OrchardRipe _: becameReady++; break;
                    case AwayAdvanceCompleted a: applied = a.AppliedSeconds; capped = a.Capped; break;
                    case MarketSales m:
                        long local = MarketRules.Value(sim, sim.Config.Game.Market.IndexOf(m.GoodId), m.LocalQuantity, m.Price);
                        vm.MarketSales += local;
                        vm.TraderSales += m.Amount - local;
                        Truck(m.GoodId, m.TraderQuantity);
                        break;
                    case SoldToTrader t: vm.TraderSales += t.Amount; Truck(t.GoodId, t.Quantity); break;
                    case HandSoldHeld hs: held += hs.Quantity; break;
                    case OrderPaid op: paid += op.Amount; break;
                    case OrdersPosted posted:
                        foreach (SupermarketOrder o in posted.Orders) { orders.Add(o.Id); orderGood[o.Id] = sim.Config.Game.Market.Goods[o.Good].Id; }
                        break;
                    case OrderDelivered od:
                        if (!orders.Contains(od.OrderId)) { orders.Add(od.OrderId); orderGood[od.OrderId] = od.GoodId; }
                        delivered.TryGetValue(od.OrderId, out long sofar);
                        delivered[od.OrderId] = sofar + od.Quantity;
                        break;
                    case OrderLapsed ol:
                        if (!orders.Contains(ol.OrderId)) { orders.Add(ol.OrderId); orderGood[ol.OrderId] = ol.GoodId; }
                        lapsed[ol.OrderId] = ol.Left;
                        break;
                    case MandiTripReturned r: vm.MandiSales += r.Net; break;
                    case MilkCollected mc: milkMl += mc.Millilitres - mc.HomeMillilitres; milkPaid += mc.Amount; break;
                    case MilkRoundSold mr: milkPaid += mr.Extra; break;
                    case TempoLetOut tl: tempoLegs += tl.Legs; tempoNet += tl.Pay - tl.Cost; break;
                    case MachineHiredOut mh: hiredAcres += mh.Acres; hiredFee += mh.Fee; hiredDiesel += mh.Diesel; break;
                    case Sim.Core.Events.MachineIdle mi:
                        if (mi.Reason != Sim.Core.Equipment.IdleReason.Cleared && mi.Reason != Sim.Core.Equipment.IdleReason.Moved) stood[mi.Kind] = mi.Reason;
                        break;
                    case AnimalsFed af: fodderBought += af.GreenBoughtAmount; fodderSold += af.GreenSoldAmount; silagePut += af.SilagePut; silageFed += af.SilageFed; break;
                    case CalfBorn cb: calves += cb.Amount; calfCount++; break;
                    case CalfNoRoom nr: calves += nr.Amount; calfCount++; noRoomCount++; break;
                    case CalfKept _: keptCount++; break;
                    case HeiferGrown _: grownCount++; break;
                    case AnimalSick sk: vet += sk.Cost; vetCount++; break;
                    case DayLabourPaid d: vm.DayLabour += d.Amount; break;
                    case GodownLet gl: godownRent += gl.Rent; break;
                    case InterestEarned ie: interest += ie.Amount; break;
                    case CoveredFromSavings cs: savingsPaid += cs.Amount; break;
                    case YourBondPaid yb: bondCoupon += yb.Coupon; bondMatured += yb.Principal; break; // spec 040 §3.7: your coupon, and the face of a bond that matured
                    case HomeUseEaten h: vm.HomeUse += h.Value; break;
                    case GoodsSpoiled g: vm.SpoiledGrams += Store.WeightGrams(sim.Config.Game.Market.Goods[sim.Config.Game.Market.IndexOf(g.GoodId)], g.Quantity); break;
                    case PestWarning p: vm.Pests++; string fld = PeopleWords.Field(ctx, p.TileId); if (!pests.Contains(fld)) pests.Add(fld); break;
                    case FounderSick _: vm.SickDays++; break;
                    case SeasonClosed c: vm.Seasons++; vm.ReportPeriod = c.Period; break;
                    case PriceIndexChanged i: if (indexFrom == Fixed.Zero) indexFrom = i.Old; indexTo = i.New; break;
                }
            }
            // A short absence is normal play: no card under the threshold (ADR 0046 §2); the HUD, the bell and the toasts cover it.
            if (!capped && applied < ctx.Ui.AwayCardMinHours * 3600L) return null;
            vm.Title = s.Get(capped ? "away.titleCapped" : "away.titleTime", "time", ctx.Fmt.Duration(applied));
            if (capped) vm.Subtitle = s.Get("away.capped", "hours", ctx.Fmt.Integer(sim.Clock.AwayCapHours));

            // Money rows, most valuable first.
            var money = new List<KeyValuePair<long, LineVm>>();
            void Money(long amount, string key, AwayRow row, string icon)
            {
                if (amount <= 0) return;
                money.Add(new KeyValuePair<long, LineVm>(amount, new LineVm(s.Get(key), ctx.Fmt.Coins(amount), "away", (long)row) { Icon = icon }));
            }
            Money(vm.MarketSales, "away.market", AwayRow.Sales, "coin");
            Money(vm.TraderSales, "away.trader", AwayRow.Sales, "coin");
            Money(vm.MandiSales, "away.mandi", AwayRow.Sales, "coin");
            Money(paid, "away.supermarketPaid", AwayRow.Orders, "coin");
            Money(vm.DayLabour, "away.dayLabour", AwayRow.DayLabour, "coin");
            Money(vm.HomeUse, "away.homeUse", AwayRow.HomeUse, "basket");
            if (milkPaid > 0)
                money.Add(new KeyValuePair<long, LineVm>(milkPaid, new LineVm(s.Get("away.milk", "milk", ctx.Fmt.Litres(milkMl)), ctx.Fmt.Coins(milkPaid), "away", (long)AwayRow.Dairy) { Icon = "milk" }));
            if (calves > 0)
                money.Add(new KeyValuePair<long, LineVm>(calves, new LineVm(s.Plural("away.calves", calfCount), ctx.Fmt.Coins(calves), "away", (long)AwayRow.Dairy) { Icon = "coin" }));
            Money(fodderSold, "away.fodderSold", AwayRow.Dairy, "green_fodder");
            Money(godownRent, "away.godownLet", AwayRow.Godown, "granary");
            Money(interest, "away.interest", AwayRow.Savings, "savings");
            Money(bondCoupon, "away.bondPaid", AwayRow.Bonds, "scroll");
            Money(bondMatured, "away.bondMatured", AwayRow.Bonds, "scroll");
            Money(savingsPaid, "away.savingsPaid", AwayRow.Savings, "savings"); // ADR 0101 §2: every movement the close makes by itself is on the card
            long rent = TownAway.Rent(events, out int payers);
            if (rent > 0) money.Add(new KeyValuePair<long, LineVm>(rent, new LineVm(s.Plural("away.rent", payers), ctx.Fmt.Coins(rent), "away", (long)AwayRow.Town) { Icon = "coin" }));
            money.Sort((a, b) => b.Key != a.Key ? b.Key.CompareTo(a.Key) : 0);
            var rows = new List<LineVm>();
            vm.ReadyCount = CollectAll.ReadyCount(sim);
            // Only what ripened while away is news; things already waiting before don't bring the card back (ADR 0043 §8).
            if (becameReady > 0 && vm.ReadyCount > 0) rows.Add(new LineVm(s.Get("away.ready"), s.Plural("away.readyValue", vm.ReadyCount), "away", (long)AwayRow.Ready) { Icon = "basket" });
            foreach (KeyValuePair<long, LineVm> m in money) rows.Add(m.Value);
            int moneyRows = rows.Count;
            var news = new List<LineVm>(); // what never waits under "more": a festival held, how a petition ended (ADR 0321, ADR 0336)

            // The truck, the orders and the hands' held sales (spec 011 §7).
            if (truckGrams.Count > 0)
            {
                truckGrams.Sort((a, b) => b.Value.CompareTo(a.Value));
                var parts = new List<string>();
                for (int i = 0; i < truckGrams.Count && i < 2; i++) parts.Add(s.Get("away.truckGood", "qty", ctx.Fmt.Kg(truckGrams[i].Value), "good", Names.Of(ctx, truckGrams[i].Key).ToLowerInvariant()));
                rows.Add(new LineVm(s.Get("away.truck"), string.Join(", ", parts) + (truckGrams.Count > 2 ? s.Get("away.andMore") : ""), "away", (long)AwayRow.Truck) { Icon = "coin" });
            }
            if (held > 0) rows.Add(new LineVm(s.Get("away.held"), ctx.Fmt.Kg(held), "away", (long)AwayRow.Held) { Icon = "person_hand_m" });
            var unfilled = new List<string>(); // orders nothing was sent for: one line for them all
            foreach (long id in orders)
            {
                delivered.TryGetValue(id, out long d);
                bool gone = lapsed.TryGetValue(id, out long left);
                if (gone && d == 0) { string g = Names.Of(ctx, orderGood[id]).ToLowerInvariant(); if (!unfilled.Contains(g)) unfilled.Add(g); continue; }
                if (d == 0 && !gone) continue; // still open, nothing done yet: the Orders sheet shows it
                bool open = false;
                foreach (SupermarketOrder o in sim.State.Market.SupermarketOrders) open |= o.Id == id && o.Left > 0;
                string value = !gone ? s.Get(open ? "away.orderSoFar" : "away.orderDelivered", "qty", ctx.Fmt.Kg(d))
                    : d > 0 ? s.Get("away.orderPart", "qty", ctx.Fmt.Kg(d), "left", ctx.Fmt.Kg(left)) : s.Get("away.orderLapsed");
                rows.Add(new LineVm(s.Get("away.supermarketOrder", "good", Names.Of(ctx, orderGood[id])), value, "away", (long)AwayRow.Orders) { Icon = "basket" });
            }

            if (unfilled.Count > 0) rows.Add(new LineVm(s.Get("away.ordersUnfilled"), ProgressSheet.And(ctx, unfilled), "away", (long)AwayRow.Orders) { Icon = "basket" });

            // The people rows (US-182) after the money.
            AwayVm people = AwayView.People(ctx, events);
            if (people != null)
                foreach (LineVm l in people.Lines)
                    if (l.Label != s.Get("away.dayLabour")) rows.Add(new LineVm(l.Label, l.Value, "away", (long)AwayRow.People) { Icon = "person_hand_m" });

            rows.AddRange(TownAway.Rows(ctx, events));
            // A festival's day of rest explains the sums: it stands right under them, never below a list of orders or "and N more".
            foreach (SimEvent e in events)
                if (e is FestivalHeld fh)
                    news.Add(new LineVm(s.Get("away.town"), s.Get("away.festival", "name", FestivalSheet.Name(ctx, fh.Kind), "venue", PeopleWords.Mid(FestivalSheet.VenueName(ctx, fh.Venue))), "away", (long)AwayRow.Town) { Icon = "place_council_hall", Note = s.Get("away.festivalNote") });
            foreach (SimEvent e in events) // spec 046 §3.4: a building that wore, never under "and N more"
                if (e is RepairMissed rm) news.Add(new LineVm(s.Get("away.town"), RepairViews.Toast(ctx, rm), "away", (long)AwayRow.Town) { Icon = "place_council_hall" });
            LineVm mall = MallSheets.Gone(ctx, events); // a shop that left waits for you to let its unit (spec 051 §3.2): never under it either
            if (mall != null) news.Add(mall);
            if (!ElectionRules.InOpposition(sim)) // a rival chair answers petitions
                foreach (SimEvent e in events)
                    if (e is PetitionEnded pe) news.Add(new LineVm(s.Get("away.town"), PetitionNotes.Ended(ctx, pe.Topic, pe.Status), "away", (long)AwayRow.Town) { Icon = "place_council_hall" });
            rows.AddRange(ShopAway.Rows(ctx, events));

            foreach (var x in stood) // spec 044 §3.7: in the machines' own order
                rows.Add(new LineVm(s.Get("machine." + x.Key), s.Get("away.operatorIdle"), "away", (long)AwayRow.Tractor)
                    { Icon = x.Key == "ox_plough" ? "plough_team" : x.Key, Note = s.Get("away.operatorIdle." + x.Value), NoteTone = Tone.Warn });
            if (hiredAcres > 0)
                rows.Add(new LineVm(s.Get("away.tractor"), s.Get("away.tractorValue", "acres", ctx.Fmt.Integer(hiredAcres), "fees", ctx.Fmt.Coins(hiredFee)), "away", (long)AwayRow.Tractor)
                    { Icon = "tractor", Note = s.Get("away.tractorNote", "diesel", ctx.Fmt.Coins(hiredDiesel)) });
            if (tempoLegs > 0)
                rows.Add(new LineVm(s.Get("away.tempo"), s.Get("away.tempoValue", "legs", ctx.Fmt.Integer(tempoLegs), "net", ctx.Fmt.Coins(tempoNet)), "away", (long)AwayRow.Tractor) { Icon = "tempo" });
            if (fodderBought > 0) rows.Add(new LineVm(s.Get("away.fodderBought"), "−" + ctx.Fmt.Coins(fodderBought), "away", (long)AwayRow.Dairy) { Icon = "green_fodder" });
            if (silagePut > 0) rows.Add(new LineVm(s.Get("away.silagePut"), ctx.Fmt.Kg(silagePut), "away", (long)AwayRow.Dairy) { Icon = "silage_pit" });
            if (silageFed > 0) rows.Add(new LineVm(s.Get("away.silageFed"), ctx.Fmt.Kg(silageFed), "away", (long)AwayRow.Dairy) { Icon = "silage_pit" });
            if (keptCount > 0) rows.Add(new LineVm(s.Plural("away.heifersKept", keptCount), null, "away", (long)AwayRow.Dairy) { Icon = "animal_cow" });
            if (noRoomCount > 0) rows.Add(new LineVm(s.Plural("away.heifersNoRoom", noRoomCount), null, "away", (long)AwayRow.Dairy) { Icon = "animal_cow" });
            if (grownCount > 0) rows.Add(new LineVm(s.Plural("away.heifersGrown", grownCount), null, "away", (long)AwayRow.Dairy) { Icon = "animal_cow" });
            if (vetCount > 0) rows.Add(new LineVm(s.Plural("away.vet", vetCount), "−" + ctx.Fmt.Coins(vet), "away", (long)AwayRow.Dairy) { Icon = "coin" });
            if (vm.SpoiledGrams > 0) rows.Add(new LineVm(s.Get("away.spoiled"), ctx.Fmt.Kg(vm.SpoiledGrams), "away", (long)AwayRow.Spoiled));
            foreach (string p in pests) rows.Add(new LineVm(s.Get("away.pests"), p, "away", (long)AwayRow.Pests));
            if (vm.SickDays > 0) rows.Add(new LineVm(s.Get("away.sick"), s.Plural("why.days", vm.SickDays), "away", (long)AwayRow.Sick));
            if (vm.Seasons > 0) rows.Add(new LineVm(s.Get("away.season"), ReportSheet.PeriodName(ctx, vm.ReportPeriod), "away", (long)AwayRow.Seasons));
            if (indexTo > indexFrom && indexFrom > Fixed.Zero)
                rows.Add(new LineVm(s.Get("away.prices"), s.Get("away.pricesValue", "pct", ctx.Fmt.Percent(indexTo / indexFrom - Fixed.One)), "away", (long)AwayRow.Index));

            int max = ctx.Ui.AwayRowsMax;
            rows.InsertRange(System.Math.Min(moneyRows, System.Math.Max(3, max - news.Count)), news);
            for (int i = 0; i < rows.Count; i++) (i < max ? vm.Lines : vm.More).Add(rows[i]);
            return rows.Count == 0 ? null : vm;
        }
    }

    /// <summary>The village's shops on the away card (spec 017 §3.7): newcomers coming and going, the grocer's and tea stall's price.</summary>
    public static class ShopAway
    {
        public static List<LineVm> Rows(ViewContext ctx, IReadOnlyList<SimEvent> events)
        {
            var s = ctx.Strings;
            var rows = new List<LineVm>();
            LineVm Row(string value, string icon) { return new LineVm(s.Get("away.shops"), value, "away", (long)AwayRow.Shops) { Icon = icon }; }
            foreach (SimEvent e in events)
                switch (e)
                {
                    case RivalOpened o: rows.Add(Row(Opened(ctx, o.Kind, o.Pitch, o.Gap), "newcomer_" + ShopWords.KindKey(o.Kind))); break;
                    case RivalClosed c: rows.Add(Row(s.Get("away.newcomerClosed", "name", s.Get("shop.newcomerKind." + ShopWords.KindKey(c.Kind))), "newcomer_" + ShopWords.KindKey(c.Kind))); break;
                    case ScholarReturned r: rows.Add(Scholar(ctx, "away.scholarBack", r.Name)); break;
                    case ScholarLeft l: rows.Add(Scholar(ctx, "away.scholarLeft", l.Name)); break;
                    case ScholarGone g: rows.Add(Scholar(ctx, "away.scholarGone", g.Name)); break;
                    case ShopLet let: rows.Add(ShopHouse(ctx, s.Get("away.shopLet", "trade", Trade(ctx, let.Trade), "rent", ctx.Fmt.Coins(let.Rent)))); break;
                    case ShopLeaseEnded end: rows.Add(ShopHouse(ctx, s.Get("away.shopLeft", "trade", Trade(ctx, end.Trade)))); break;
                    case ScholarshipStopped x: rows.Add(Scholar(ctx, x.CouldNotPay ? "away.scholarUnpaid" : "away.scholarStopped", x.Name)); break;
                    case GeneralManagerLeft _: rows.Add(Row(s.Get("away.generalManagerLeft"), "person_hand_m")); break;
                    case RivalPriceCut p: rows.Add(Row(PriceChanged(ctx, p.RivalId, p.Kind, p.PriceFactor, p.Raised), p.Kind == ShopKind.Veg || p.Kind == ShopKind.Grocery ? "place_grocery" : "place_tea_stall")); break;
                }
            return rows;
        }

        private static string Trade(ViewContext ctx, int trade) { return ctx.Strings.Get("shop.trade." + ctx.Sim.Config.Game.Town.Homes.ShopTrades[trade]); }

        private static LineVm ShopHouse(ViewContext ctx, string value)
        {
            return new LineVm(ctx.Strings.Get("away.shophouse"), value, "away", (long)AwayRow.Town) { Icon = "place_grocery" };
        }

        private static LineVm Scholar(ViewContext ctx, string key, Sim.Core.People.PersonName name)
        {
            return new LineVm(ctx.Strings.Get("away.scholar"), ctx.Strings.Get(key, "name", PeopleWords.Name(ctx, name)), "away", (long)AwayRow.Scholars) { Icon = "person_hand_m" };
        }

        /// <summary>"A newcomer's chai cart set up by the square: your prices are above the usual."</summary>
        public static string Opened(ViewContext ctx, Sim.Core.Definitions.ShopKind kind, int pitch, bool gap)
        {
            var s = ctx.Strings;
            string where = pitch >= 0 ? s.Get("shop.newcomerOn", "pitch", ShopWords.Pitch(ctx, pitch)) : s.Get("shop.newcomerCart");
            return s.Get(gap ? "away.newcomerGap" : "away.newcomerPrice", "name", s.Get("shop.newcomerKind." + ShopWords.KindKey(kind)), "where", where);
        }

        /// <summary>"The village tea stall cut its price to 11 coins a cup: it lost customers to you."</summary>
        public static string PriceChanged(ViewContext ctx, string rivalId, Sim.Core.Definitions.ShopKind kind, Fixed factor, bool raised)
        {
            return ctx.Strings.Get(raised ? "away.rivalBack" : "away.rivalCut", "name", ctx.Strings.Get("shop.rival." + rivalId), "price", ShopWords.Price(ctx, kind, factor));
        }
    }

    /// <summary>
    /// Your people's lines on the away card (spec 014 §3.9, §7): a hand gone home or retired, a family house finished, the season's rent,
    /// rent missed, a family that left and why. Information only, worded gently.
    /// </summary>
    public static class TownAway
    {
        public static List<LineVm> Rows(ViewContext ctx, IReadOnlyList<SimEvent> events)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var rows = new List<LineVm>();
            if (sim.State.Citizens == null) return rows;
            LineVm Row(string label, string value, string icon) { return new LineVm(label, value, "away", (long)AwayRow.Town) { Icon = icon }; }
            var pupils = new List<string>();
            var graduates = new List<string>();
            int adults = 0;
            var unanswered = new List<LeaseRenewed>();
            bool eventLines = false;
            foreach (SimEvent e in events)
            {
                switch (e)
                {
                    case CitizenRetired r:
                        rows.Add(Row(s.Get("away.town"), s.Get(r.WentHome ? "away.wentHome" : "away.retired", "name", PeopleWords.Name(ctx, r.Name), "age", ctx.Fmt.Integer(r.Age)),
                            PeopleWords.Female(ctx, r.Name) ? "portrait_elder_f" : "portrait_elder_m"));
                        break;
                    case CitizenBorn b:
                        rows.Add(Row(s.Get("away.town"), TownNews.Born(ctx, b.Name, b.Female, b.HouseholdId, b.MotherId), b.Female ? "portrait_girl" : "portrait_boy"));
                        break;
                    case MatchOffered mo: // a grown child's match (spec 035 §3.6): its card follows
                        rows.Add(Row(s.Get("away.town"), FamilyCard.MatchNews(ctx, mo), FamilyCard.Portrait(ctx, mo.CitizenId, false)));
                        break;
                    case CitizenMarried m when ctx.Sim.State.Citizens?.Family?.Id == m.HouseholdId: // your own child's wedding, by the name you gave
                        rows.Add(Row(s.Get("away.town"), FamilyCard.WeddingNews(ctx, m.CitizenId, m.Village, m.Name), FamilyCard.Portrait(ctx, m.CitizenId, m.MovedAway)));
                        break;
                    case CitizenMarried m:
                        rows.Add(Row(s.Get("away.town"), TownNews.Married(ctx, m.CitizenId, m.Name, m.MovedAway, m.SpouseId, m.Village, m.HomeHouseholdId == m.HouseholdId ? 0 : m.HomeHouseholdId),
                            m.MovedAway ? "portrait_town_f" : "portrait_town_m"));
                        break;
                    case FamilyMovedIn f:
                        rows.Add(Row(s.Get("away.town"), s.Get(f.HandId != 0 ? "away.handFamilyIn" : "away.familyIn", "family", f.People == 1 ? PeopleWords.Name(ctx, f.Name) : TownWords.FamilyOf(ctx, f.Name),
                            "n", ctx.Fmt.Integer(f.People), "home", TownWords.Home(ctx, f.HouseId)), "family_house"));
                        break;
                    case CitizenDied d:
                        rows.Add(Row(s.Get("away.town"), TownNews.Died(ctx, d.CitizenId, d.Name, d.Female, d.Age), d.Female ? "portrait_elder_f" : "portrait_elder_m"));
                        break;
                    case HouseSold hs: rows.Add(Row(s.Get("away.town"), s.Get("away.houseSold", "home", TownWords.Home(ctx, hs.BuildingId), "price", ctx.Fmt.Coins(hs.Price)), "family_house")); break;
                    case FamilyHouseBuilt b: rows.Add(Row(s.Get("away.town"), s.Get("away.houseBuilt", "home", TownWords.Home(ctx, b.BuildingId)), "family_house")); break;
                    case SchoolOpened _: rows.Add(Row(s.Get("away.town"), s.Get("away.schoolOpened"), "school")); break;
                    case RoadBuilt _: rows.Add(Row(s.Get("away.town"), s.Get("away.roadBuilt"), "place_council_hall")); break; // spec 023 §3.3
                    case HighwayOpened _: rows.Add(Row(s.Get("away.town"), s.Get("away.highwayOpened", "to", ctx.Fmt.PricePerKg(Sim.Core.Town.RoadRules.TransportPerKg(ctx.Sim))), "highway_gantry")); break; // spec 040 §3.5
                    case RoadSanctioned rs: rows.Add(Row(s.Get("away.town"), s.Get("away.roadSanctioned", "road", RoadWayViews.Name(ctx, rs.Road)), "place_council_hall")); break; // spec 039 §3.1
                    case RoadPaved rp: rows.Add(Row(s.Get("away.town"), s.Get("away.roadPaved", "road", RoadWayViews.Name(ctx, rp.Road)), "place_council_hall")); break;
                    case RoadRenewed rr: rows.Add(Row(s.Get("away.town"), s.Get("away.roadRenewed", "road", RoadWayViews.Name(ctx, rr.Road)), "place_council_hall")); break; // spec 039 §3.2
                    case RoadWorn rw: rows.Add(Row(s.Get("away.town"), s.Get(rw.Why == 2 ? "away.roadWornRenewal" : "away.roadWornUpkeep", "road", RoadWayViews.Name(ctx, rw.Road), "state", s.Get("road.condition." + rw.Condition)), "place_council_hall")); break; // spec 039 G7: named, with why
                    case ClinicBuilt _: rows.Add(Row(s.Get("away.town"), s.Get("away.clinicBuilt"), "place_clinic_plot")); break; // spec 023 §3.1
                    case QuartersBuilt _: rows.Add(Row(s.Get("away.town"), s.Get("away.quartersBuilt"), "family_house")); break;
                    case DoctorArrived d: rows.Add(Row(s.Get("away.town"), s.Get(d.Returned ? "away.doctorReturned" : "away.doctorArrived"), "portrait_town_m")); break;
                    case DoctorUnpaid u: rows.Add(Row(s.Get("away.town"), s.Get("away.doctorUnpaid"), "place_clinic_plot")); break; // spec 023 §3.9
                    case CohortHouseholdLeft _: rows.Add(Row(s.Get("away.town"), s.Get("away.cohortLeft"), "place_council_hall")); break; // spec 023 §3.5
                    case BuildHeld bh: rows.Add(Row(s.Get("away.town"), s.Get("away.buildHeld", "what", s.Get("build.kind." + bh.Kind), "good", BuildingSheet.Good(ctx, bh.Good)), "brick")); break; // spec 025 §3.2
                    case HomeUpgraded hm: rows.Add(Row(s.Get("away.land"), s.Get("away.homeUpgraded", "home", s.Get("home.short." + hm.Step)), HomeView.StepPicture(Sim.Core.Farm.HomeRules.Def(ctx.Sim).Steps[hm.Step]))); break; // US-290
                    case HouseholdMovedOut mo when mo.Yours && sim.State.Citizens.Household(mo.HouseholdId) is Sim.Core.People.Household gone && !BigBuildingSheet.Moves(sim, gone):
                        rows.Add(Row(s.Get("away.town"), s.Get(mo.ToBuildingId == 0 ? "away.movedRelatives" : "away.movedYours", "family", TownWords.Household(ctx, gone)), "family_house")); break; // US-303
                    case HouseholdMovedBack mb when sim.State.Citizens.Household(mb.HouseholdId) is Sim.Core.People.Household back && !BigBuildingSheet.Moves(sim, back) && sim.State.Land.FindBuilding(mb.BuildingId)?.Builders != true:
                        rows.Add(Row(s.Get("away.town"), s.Get("away.movedBack", "family", TownWords.Household(ctx, back)), "family_house")); break;
                    case HouseLayoutSet hl:
                        rows.Add(Row(s.Get("away.town"), s.Get(hl.Layout == 0 ? "away.joined" : "away.divided", "home", TownWords.Home(ctx, hl.BuildingId)), "family_house")); break;
                    case BigBuildingDone bd: rows.Add(Row(s.Get("away.town"), s.Get(bd.Owner != 0 ? "away.buildersBig" : "away.bigBuilding"), BigBuildingSheet.Icon)); break; // US-345: one line, not one a family
                    case HouseUpgraded hu when hu.Owner != 0:
                        rows.Add(Row(s.Get("away.town"), s.Get("away.buildersFloors"), "family_house")); break;
                    case HouseUpgraded hu when hu.Owner == 0: rows.Add(Row(s.Get("away.town"), s.Get("away.houseUpgraded", "home", TownWords.Home(ctx, hu.BuildingId)), "family_house")); break; // US-152
                    case SharePriceNews _: case CompanyInTrouble _: case CompanyFailed _: case CompanyRecovered _: case DividendPaid _: // spec 053 §5: what touches the shares you hold
                        if (ShareSheets.News(ctx, e) is string told) rows.Add(Row(s.Get("share.title"), told, ShareSheets.Icon));
                        break;
                    case TitleGiven _: case TitleLost _: case TitleToChoose _: rows.Add(Row(s.Get("title.page"), TitleSheet.News(ctx, e), TitleSheet.NewsIcon(e))); break; // spec 053 §3.4
                    case TrafficPoliceChanged tp when tp.How == TrafficPoliceChange.Unpaid: rows.Add(Row(s.Get("away.town"), TrafficPoliceViews.News(ctx, tp), TrafficPoliceViews.Icon)); break; // ADR 0381
                    case HelpersChanged hc when hc.How == HelperChange.Unpaid: if (sim.State.Businesses.Find(hc.BusinessId) is Sim.Core.Business.Business short_) { var kind = Sim.Core.Business.BusinessRules.TypeOf(sim, short_); rows.Add(Row(BusinessWords.Name(ctx, kind), s.Get("away.helpersUnpaid"), kind.Id)); } break; // ADR 0387
                    case TrafficChanged _: case AvenueOpened _: rows.Add(Row(s.Get("away.town"), TrafficViews.News(ctx, e), e is AvenueOpened ? TrafficViews.Icon : "road")); break; // spec 053 §5
                    case ContractsOffered _: case ContractSeason _: case ContractEnded _: // spec 052 §5
                        if (ExportSheets.News(ctx, e) is string trade) rows.Add(Row(s.Get("business.export_house"), trade, "export_house"));
                        break;
                    case TenantMovedIn _: case LeaseEnding _: rows.Add(Row(s.Get("business.mall"), MallSheets.Away(ctx, e), "mall")); break; // spec 051 §5
                    case RiverTurned rt: rows.Add(Row(s.Get("away.town"), s.Get("away.river." + rt.State), "place_council_hall")); break; // spec 042 §3.6
                    case BuildingEnlarged be: rows.Add(Row(s.Get("away.town"), EnlargeSheet.Done(ctx, be), EnlargeSheet.Picture(sim, be.Building))); break; // spec 047 §3.5
                    case UtilityBuilt ub: rows.Add(Row(s.Get("away.town"), s.Get("away.utilityBuilt", "name", PeopleWords.Mid(UtilitySheet.Name(ctx, ub.Utility))), ub.Utility == Sim.Core.Definitions.UtilityDef.Recycling ? "utility_recycling" : "place_" + UtilitySheet.Ids[ub.Utility] + "_plot")); break; // spec 025 §3.1
                    case GridConnected _: rows.Add(Row(s.Get("away.town"), s.Get("away.gridConnected"), "place_grid_plot")); break;
                    case EventDefaulted ed:
                        rows.Add(new LineVm(EventSheet.Title(ctx, ed.Def), null, "away", (long)AwayRow.Town) { Icon = EventSheet.Icon(ctx, ed.Def), Note = EventSheet.ByHead(ctx, ed) ? s.Get("away.eventHead", "choice", EventSheet.ChoiceName(ctx, ed.Def, ed.Choice)) : s.Get("away.eventDefault", "choice", EventSheet.ChoiceName(ctx, ed.Def, ed.Choice), "effect", EventSheet.Outcome(ctx, ed.Def, ed.Choice)) });
                        eventLines = true;
                        break;
                    case ClaimPaid cp: rows.Add(Row(s.Get("insurance.title"), s.Get("away.claimPaid", "what", InsuranceSheet.ClaimLabel(ctx, new Sim.Core.Town.Claim(cp.Policy, cp.Cause, cp.Target, cp.Amount, cp.SimTime)), "amount", ctx.Fmt.Coins(cp.Amount)), "shield")); break; // spec 027 §3.5
                    case ContractOffered co: rows.Add(Row(s.Get("contract.offersTitle"), s.Get("away.contractOffered", "crop", s.Get(sim.Config.Game.Market.Goods[sim.Config.Game.Market.IndexOf(co.GoodId)].NameKey).ToLowerInvariant(), "qty", ctx.Fmt.Kg(co.Quantity), "price", ctx.Fmt.PricePerKg(co.Price)), "scroll")); break;
                    case ContractSettled cs: rows.Add(Row(s.Get("contract.title"), s.Get(cs.Shortfall > 0 ? "away.contractShort" : "away.contractDone", "crop", s.Get(sim.Config.Game.Market.Goods[sim.Config.Game.Market.IndexOf(cs.GoodId)].NameKey).ToLowerInvariant(), "filled", ctx.Fmt.Kg(cs.Filled), "qty", ctx.Fmt.Kg(cs.Quantity), "amount", ctx.Fmt.Coins(cs.Shortfall)), "scroll")); break;
                    case InsuranceLapsed il: rows.Add(Row(s.Get("insurance.title"), s.Get("away.insuranceLapsed", "what", s.Get("insurance.policy." + il.Policy), "premium", ctx.Fmt.Coins(il.Premium)), "shield")); break;
                    case CropNotInsured ni: rows.Add(Row(s.Get("insurance.title"), s.Get("away.cropNotInsured", "crop", s.Get(sim.Config.Game.Farm.Crops[ni.Crop].NameKey).ToLowerInvariant(), "premium", ctx.Fmt.Coins(ni.Premium)), "shield")); break;
                    case DisasterPassed dp: rows.Add(Row(EventSheet.Title(ctx, dp.Def), s.Get("away.disasterPassed", "name", s.Get("event." + EventSheet.IdOf(ctx, dp.Def) + ".risk")), EventSheet.Icon(ctx, dp.Def))); eventLines = true; break;
                    case EpidemicEnded _: rows.Add(Row(s.Get("event.epidemic.title"), s.Get("away.epidemicOver"), "health")); break;
                    case RegionalGrantPaid rg: rows.Add(Row(s.Get("event.regional_grant.title"), rg.Amount > 0 ? s.Get("away.grantPaid", "amount", ctx.Fmt.Coins(rg.Amount)) : s.Get("away.grantRefused"), "deed")); break;
                    case CivicBuilt cb: rows.Add(Row(s.Get("away.town"), WatchPostSheet.Away(ctx, "civicBuilt", cb.Civic), "place_" + CivicSheet.Id(cb.Civic) + "_plot")); break; // spec 023 §3.7
                    case PostFilled pf: rows.Add(Row(s.Get("away.town"), WatchPostSheet.Away(ctx, "postFilled", pf.Civic), "place_" + CivicSheet.Id(pf.Civic) + "_plot")); break;
                    case PostUnpaid pu: rows.Add(Row(s.Get("away.town"), WatchPostSheet.Away(ctx, "postUnpaid", pu.Civic), "place_" + CivicSheet.Id(pu.Civic) + "_plot")); break;
                    case PostVacated pv: rows.Add(Row(s.Get("away.town"), WatchPostSheet.Away(ctx, "postVacated", pv.Civic), "place_" + CivicSheet.Id(pv.Civic) + "_plot")); break;
                    case DoctorLeft _: rows.Add(Row(s.Get("away.town"), s.Get("away.doctorLeft"), "place_clinic_plot")); break;
                    case StoryStepped ss: rows.Add(Row(s.Get("away.town"), StoryWords.Line(ctx, ss.CitizenId, Sim.Core.History.StoriesRules.Code((Sim.Core.Definitions.StoryArc)ss.Arc, ss.Step, ss.N), ss.Kind), "scroll")); break; // spec 029 §5: a story step while you were away, a worker who left to start a stall among them
                    case HrEventDefaulted hd: rows.Add(Row(s.Get("away.town"), WorkplaceSheet.Defaulted(ctx, hd), "person_hand_m")); break; // spec 028 §3.9: a card nobody answered
                    case SupervisorLeft sl when sl.Unpaid: rows.Add(Row(s.Get("away.town"), s.Get("away.supervisorUnpaid"), "person_hand_m")); break;
                    case ParcelSold ps: rows.Add(Row(s.Get("away.land"), s.Get("away.landSold", "price", ctx.Fmt.Coins(ps.Price)), "land")); break; // a slow sale's days came (spec 024 §3.4)
                    case AcreSoldToBuilder ab: rows.Add(Row(s.Get("away.land"), ab.Yours ? s.Get("away.builderYours", "price", ctx.Fmt.Coins(ab.Price)) : s.Get("away.builderTheirs"), "family_house")); break; // spec 024 §3.3
                    case SaleFailed _: rows.Add(Row(s.Get("away.land"), s.Get("away.saleFailed"), "land")); break;
                    case LandRentPaid lr: rows.Add(Row(s.Get("away.land"), s.Get("away.leaseRent", "what", LandLeaseViews.Label(ctx, lr.ParcelId), "amount", ctx.Fmt.Coins(lr.Amount)), "land")); break; // spec 024 §3.6
                    case LeaseEnded le: rows.Add(Row(s.Get("away.land"), s.Get("away.leaseEnded", "what", LandLeaseViews.Label(ctx, le.ParcelId)), "land")); break;
                    case TreasuryOpened t: rows.Add(Row(s.Get("away.town"), s.Get("away.treasuryOpened", "grant", ctx.Fmt.Coins(t.Grant)), "place_council_hall")); break; // spec 021 §3.1
                    case PolicyStarted ps: rows.Add(Row(s.Get("away.town"), s.Get("away.policyStarted", "policy", PolicySheet.Name(ctx, ps.Policy)), "place_council_hall")); break;
                    case PolicyPaused pp: rows.Add(Row(s.Get("away.town"), s.Get("away.policyPaused", "policy", PolicySheet.Name(ctx, pp.Policy)), "place_council_hall")); break;
                    case GrantWasted _: rows.Add(Row(s.Get("away.town"), s.Get("away.grantWasted"), "place_council_hall")); break;
                    case GrantOpenedShop _: rows.Add(Row(s.Get("away.town"), s.Get("away.grantOpened"), "place_council_hall")); break;
                    case MotionCarried mc: rows.Add(Row(s.Get("away.town"), s.Get("rival.awayMotion", "rival", sim.Config.Game.Elections.Rivals[mc.Rival].Name), "place_council_hall")); break; // the motion carried at a close
                    case RepairPaid rp: rows.Add(Row(s.Get("away.town"), s.Get("away.repairPaid", "what", RepairViews.Title(ctx, rp.Building), "amount", ctx.Fmt.Coins(rp.Price)), "place_council_hall")); break; // spec 046
                    case ProtestStarted ps: rows.Add(Row(s.Get("away.town"), s.Get("council.awayProtest", "text", CouncilSheet.PetitionText(ctx, ps.Id)), "place_council_hall")); break; // spec 041 §3.10
                    case ProtestEnded pe: rows.Add(Row(s.Get("away.town"), s.Get("council.awayProtestEnded", "text", CouncilSheet.PetitionText(ctx, pe.Id)), "place_council_hall")); break;
                    case RivalActed ra: rows.Add(new LineVm(s.Get("rival.awayTitle", "rival", sim.Config.Game.Elections.Rivals[ra.Rival].Name), null, "away", (long)AwayRow.Town) { Icon = sim.Config.Game.Elections.Rivals[ra.Rival].Portrait, Note = RivalSheet.Acted(ctx, ra) }); break; // spec 041 §3.5: what the chair did while you were away
                    case TaxRateCapped tc: rows.Add(Row(s.Get("away.town"), s.Get("away.taxCapped." + tc.Tax, "rate", ctx.Fmt.Percent(tc.To)), "place_council_hall")); break;
                    case DistrictAdvanced da: rows.Add(Row(s.Get("away.town"), s.Get("away.advanced", "amount", ctx.Fmt.Coins(da.Amount)), "place_council_hall")); break;
                    case GrantWaited gw: rows.Add(Row(s.Get("away.town"), s.Get("away.grantWaited", "amount", ctx.Fmt.Coins(gw.Amount)), "place_council_hall")); break;
                    case DepartmentUnpaid u: rows.Add(Row(s.Get("away.town"), s.Get("away.townUnpaid", "dept", TreasurySheet.Department(ctx, u.Department), "amount", ctx.Fmt.Coins(u.Amount)), "place_council_hall")); break;
                    case CitizenLiterate l when l.How == LiterateHow.School: pupils.Add(TownWords.Name(ctx, l.CitizenId, l.Name)); break;
                    case CitizenLiterate _: adults++; break;
                    case SecondarySchoolOpened _: rows.Add(Row(s.Get("away.town"), s.Get("away.secondaryOpened"), "school")); break; // spec 036 §3.6
                    case FloodStruck fl: rows.Add(Row(s.Get("event.flood.title"), s.Get("away.flood", "families", s.Plural("flood.families", fl.Families), "businesses", s.Plural("flood.businesses", fl.Businesses), "acres", s.Plural("land.acres", fl.Fields)), "weather_heavy_rain")); break;
                    case SolarParkOpened _: rows.Add(Row(s.Get("away.town"), s.Get("away.solar", "pct", SolarSheet.Cut(ctx)), "village_solar_e")); break; // spec 049 §3.4
                    case HospitalOpened _: rows.Add(Row(s.Get("away.town"), s.Get("away.hospital"), "village_hospital")); break; // spec 049 §3.3
                    case ChildGraduated cg when FamilyCollegeSheet.News(ctx, cg.CitizenId, cg.Subject) is string done: rows.Add(Row(s.Get("away.town"), done, "village_college")); break; // spec 049 §3.5
                    case ChildCameHome ch when FamilyCollegeSheet.News(ctx, ch.CitizenId, null) is string back: rows.Add(Row(s.Get("away.town"), back, "village_college")); break;
                    case CollegeOpened co: rows.Add(Row(s.Get("away.town"), s.Get(co.Withdrawn > 0 ? "away.collegeOffers" : "away.college"), "village_college")); break; // spec 049 §3.2
                    case EmbankmentOpened _: rows.Add(Row(s.Get("away.town"), s.Get("away.embankment"), "village_embankment_e")); break;
                    case RecessionEnded _: rows.Add(Row(s.Get("event.recession.title"), s.Get("away.recessionOver"), "coin")); break;
                    case StationOpened so: rows.Add(Row(s.Get("away.town"), s.Get(so.Station == Sim.Core.Town.StationRules.Fire ? "away.fireOpened" : Sim.Core.Town.CivicRules.Built(sim, Sim.Core.Definitions.CivicDef.Watchman) ? "away.policeOpenedStood" : "away.policeOpened"), so.Station == Sim.Core.Town.StationRules.Fire ? "village_fire_e" : "village_police_e")); break;
                    case PupilFinishedSecondary pf: graduates.Add(TownWords.Name(ctx, pf.CitizenId, pf.Name)); break;
                    case LeaseRenewed lr:
                    {
                        Sim.Core.People.Household lh = sim.State.Citizens.Household(lr.HouseholdId);
                        Sim.Core.Land.Building home = lh == null ? null : sim.State.Land.FindBuilding(lh.HomeId);
                        if (home != null && home.Owner != 0) break; // a builder's or a resident's home: not your lease, nothing was asked of you
                        if (!lr.Answered) { unanswered.Add(lr); break; } // told together below
                        rows.Add(Row(s.Get("away.town"), s.Get(lr.NewRent == lr.OldRent ? "away.leaseSame" : "away.leaseRenewed", "family", lh == null ? s.Get("away.aFamily") : TownWords.Household(ctx, lh),
                            "old", ctx.Fmt.Coins(lr.OldRent), "new", ctx.Fmt.Coins(lr.NewRent), "how", s.Get(lr.Answered ? "away.leaseAnswered" : "away.leaseDefault")), "family_house"));
                        break;
                    }
                    case RentMissed m:
                        Sim.Core.People.Household x = sim.State.Citizens.Household(m.HouseholdId);
                        rows.Add(Row(s.Get("away.town"), s.Get("away.rentMissed", "family", x == null ? s.Get("away.aFamily") : TownWords.Household(ctx, x),
                            "behind", s.Plural("needs.rentBehind", m.Behind)), "family_house"));
                        break;
                    case HouseholdLeft l:
                        rows.Add(Row(s.Get("away.town"), s.Get("away.left." + l.Reason, "family", l.People == 1 ? PeopleWords.Name(ctx, l.Name)
                            : TownWords.FamilyOf(ctx, l.Name)), "family_house"));
                        break;
                }
            }
            // Leases you didn't answer take the market rise by themselves: one line, however many (Sprint 51, A7).
            if (unanswered.Count > 0)
            {
                long was = 0, is_ = 0;
                foreach (LeaseRenewed lr in unanswered) { was += lr.OldRent; is_ += lr.NewRent; }
                rows.Add(Row(s.Get("away.town"), s.Plural("away.leasesDefault", unanswered.Count, "old", ctx.Fmt.Coins(was), "new", ctx.Fmt.Coins(is_)), "family_house"));
            }
            // Spec 018 §5: who learned to read, one line for the pupils and one for the adult class.
            if (pupils.Count == 1) rows.Add(Row(s.Get("away.town"), s.Get("away.literatePupil", "name", pupils[0]), "school"));
            else if (pupils.Count > 1) rows.Add(Row(s.Get("away.town"), s.Plural("away.literatePupils", pupils.Count), "school"));
            if (adults > 0) rows.Add(Row(s.Get("away.town"), s.Plural("away.literateClass", adults), "school"));
            if (graduates.Count == 1) rows.Add(Row(s.Get("away.town"), s.Get("away.secondaryPupil", "name", graduates[0]), "school"));
            else if (graduates.Count > 1) rows.Add(Row(s.Get("away.town"), s.Plural("away.secondaryPupils", graduates.Count), "school"));
            if (eventLines) rows.Add(new LineVm(s.Get("away.eventsNote"), null) { Dim = true }); // ADR 0002: nothing big starts in a town nobody is watching
            return rows;
        }

        /// <summary>The season's rent collected while away (a money row on the card), and from how many families.</summary>
        public static long Rent(IReadOnlyList<SimEvent> events, out int payers)
        {
            long rent = 0;
            payers = 0;
            foreach (SimEvent e in events) if (e is RentPaid p) { rent += p.Amount; payers++; }
            return rent;
        }
    }

    /// <summary>
    /// Every domain event's use in the presentation (spec 008 AC-9): a motion, an away row, an alert, or the state only.
    /// A new event type without an entry fails <c>MotionTests.EveryEventMapped</c>.
    /// </summary>
    public static class EventMap
    {
        public enum Use { Motion, Away, Alert, StateOnly }

        public static readonly Dictionary<string, Use> ByType = new Dictionary<string, Use>
        {
            // Spec 001.
            { "HourStarted", Use.StateOnly }, { "DayStarted", Use.StateOnly }, { "SeasonStarted", Use.StateOnly }, { "YearStarted", Use.StateOnly },
            { "WeatherSpellStarted", Use.StateOnly }, { "ForecastRevised", Use.StateOnly }, { "AwayAdvanceCompleted", Use.Away }, { "ClockAnomalyDetected", Use.StateOnly },
            // Specs 002, 003.
            { "ParcelBought", Use.Motion }, { "ParcelSold", Use.Motion }, { "ParcelListed", Use.StateOnly }, { "SaleCancelled", Use.StateOnly }, { "SaleFailed", Use.Away }, { "LeaseOut", Use.StateOnly }, { "LeaseEnded", Use.Away }, { "LandRentPaid", Use.Away }, { "AcreZoned", Use.StateOnly }, { "TownPlanChanged", Use.StateOnly }, { "EstatePlotChanged", Use.StateOnly }, { "AcreSoldToBuilder", Use.Away }, { "HomesBuilt", Use.StateOnly }, { "CropSown", Use.Motion }, { "CropReady", Use.Motion }, { "CropHarvested", Use.Motion },
            { "FounderSick", Use.Alert }, { "PestWarning", Use.Alert }, { "FieldCleared", Use.StateOnly }, { "BedReady", Use.Motion }, { "GardenPicked", Use.Motion },
            { "DayLabourPaid", Use.Away }, { "DietPlanChanged", Use.StateOnly }, { "HomeUseEaten", Use.Away }, { "TreePlanted", Use.Motion }, { "TreeMatured", Use.Motion },
            { "FruitRipe", Use.Motion }, { "FruitPicked", Use.Motion }, { "TreeRemoved", Use.StateOnly }, { "TreeSpent", Use.StateOnly }, 
            // Spec 004.
            { "MarketSales", Use.Motion }, { "GoodsSpoiled", Use.Away }, { "MandiTripStarted", Use.Motion }, { "MandiTripReturned", Use.Motion },
            { "PriceIndexChanged", Use.Away }, { "SoldToTrader", Use.Motion },
            // Spec 011.
            { "TruckArrived", Use.Motion }, { "TruckLeft", Use.Away }, { "HandSoldHeld", Use.Away },
            { "OrdersPosted", Use.Alert }, { "OrderDelivered", Use.Motion }, { "OrderLapsed", Use.Away }, { "OrderPaid", Use.Motion }, { "InputsBought", Use.Motion },
            // Spec 005.
            { "LedgerReconciliationFailed", Use.StateOnly }, { "SeasonClosed", Use.Away }, { "FieldSeasonClosed", Use.StateOnly }, { "LoanTaken", Use.Motion }, { "LoanRepayment", Use.Motion },
            { "LoanPaymentMissed", Use.Alert }, { "LoanRestructured", Use.StateOnly }, { "LoanDefaulted", Use.Alert }, { "FinalNotice", Use.Alert }, { "OverdueTaken", Use.Alert },
            { "ParcelSeized", Use.Alert }, { "ForeclosureCompleted", Use.Alert }, { "CreditScoreChanged", Use.StateOnly }, { "ObligationPaid", Use.StateOnly },
            { "ObligationUnpaid", Use.Alert },
            // Spec 006.
            { "LabourersHired", Use.Motion }, { "LabourersLeft", Use.Motion }, { "LabourersHarvested", Use.Motion }, { "ConstructionStarted", Use.Motion }, { "HandHutBuilt", Use.Motion },
            { "JobPosted", Use.StateOnly }, { "JobPostExpired", Use.StateOnly }, { "ApplicantArrived", Use.Motion }, { "RegularAsksToMoveIn", Use.Motion },
            { "ApplicantLeft", Use.StateOnly }, { "ApplicantInterviewed", Use.StateOnly }, { "OfferDeclined", Use.StateOnly }, { "HandHired", Use.Motion },
            { "ReferenceChecked", Use.Motion }, { "CounterOffer", Use.StateOnly }, { "WorkerHired", Use.Motion }, { "WorkerLeft", Use.StateOnly }, { "RunYourselfChosen", Use.StateOnly },
            { "CourseFinished", Use.Away }, { "LongDaysStopped", Use.Away },
            { "HrEventRaised", Use.Alert }, { "HrEventAnswered", Use.StateOnly }, { "HrEventDefaulted", Use.Away }, { "HrOutcome", Use.StateOnly }, { "SupervisorHired", Use.Motion }, { "SupervisorLeft", Use.Away }, { "AccidentHappened", Use.StateOnly }, { "ConflictRaised", Use.StateOnly }, { "AssociationFormed", Use.StateOnly }, { "ReputationChanged", Use.StateOnly },
            { "ContractRenewed", Use.Away }, { "ContractLapsed", Use.Away }, { "HandLeft", Use.Away }, { "CitizenRetired", Use.Away }, { "CitizenBorn", Use.Away }, { "CitizenMarried", Use.Away }, { "CitizenDied", Use.Away }, { "FamilyRequest", Use.Alert }, { "LeasesOffered", Use.Alert }, { "LeaseRenewed", Use.Away }, { "FamilyMovedIn", Use.Away },
            { "BusinessFounded", Use.Motion }, { "BusinessOpened", Use.Away }, { "WagesMissed", Use.Alert }, { "BusinessClosed", Use.Motion }, { "BusinessWorked", Use.StateOnly }, { "CrewChanged", Use.StateOnly }, { "HelpersChanged", Use.Away }, { "MillSettled", Use.StateOnly }, { "PlantIdle", Use.Alert }, { "TenantMovedIn", Use.Away }, { "TitleGiven", Use.Away }, { "TitleLost", Use.Away }, { "TitleToChoose", Use.Alert }, { "SharePriceNews", Use.Away }, { "CompanyInTrouble", Use.Away }, { "CompanyFailed", Use.Away }, { "CompanyRecovered", Use.Away }, { "CompanyCame", Use.Alert }, { "DividendPaid", Use.Away }, { "SharesTraded", Use.Motion }, { "TrafficChanged", Use.Away }, { "AvenueOpened", Use.Away }, { "ContractsOffered", Use.Away }, { "ContractSeason", Use.Away }, { "ContractEnded", Use.Away }, { "ContractBehind", Use.Alert }, { "ContractSigned", Use.Motion }, { "TenantLeft", Use.Away }, { "LeaseEnding", Use.Away }, { "ClientLeft", Use.Alert }, { "CleaningPlantBuilt", Use.StateOnly }, { "ShopSales", Use.StateOnly }, { "FamilyHouseStarted", Use.Motion }, { "FamilyHouseBuilt", Use.Away }, { "HouseSold", Use.Away }, { "RentPaid", Use.Away }, { "RentMissed", Use.Away }, { "HouseholdLeft", Use.Away }, { "HandDismissed", Use.StateOnly },
            { "HandSkillGrew", Use.StateOnly }, { "StandingOrderSet", Use.StateOnly }, { "StandingOrderCleared", Use.StateOnly }, { "OrderExecuted", Use.Away },
            { "OrderWaiting", Use.Away }, { "OrderCompleted", Use.StateOnly },
            // Spec 009.
            { "EraProgress", Use.StateOnly }, { "EraUnlocked", Use.Away },
            // Spec 012.
            { "ShedStarted", Use.Motion }, { "ShedBuilt", Use.Motion }, { "AnimalBought", Use.Motion }, { "AnimalSold", Use.Motion },
            // Spec 013 §3.4 (ADR 0087).
            { "BenefitChanged", Use.StateOnly }, { "NightShiftChanged", Use.StateOnly }, { "DealOffered", Use.StateOnly }, { "DealAnswered", Use.StateOnly }, { "ShareBoughtBack", Use.StateOnly }, { "BusinessListed", Use.StateOnly }, { "BusinessSaleCancelled", Use.StateOnly }, { "BusinessSold", Use.StateOnly }, { "ManagerHired", Use.StateOnly }, { "ManagerLeft", Use.StateOnly }, { "ManagerReported", Use.StateOnly }, { "ScholarshipsOffered", Use.StateOnly }, { "ScholarshipStarted", Use.StateOnly }, { "ScholarshipStopped", Use.Away }, { "ScholarReturned", Use.Away }, { "ScholarLeft", Use.Away }, { "ScholarGone", Use.Away }, { "GeneralManagerHired", Use.StateOnly }, { "GeneralManagerLeft", Use.Away }, { "HoldingReported", Use.StateOnly }, { "InvoiceIssued", Use.StateOnly }, { "InvoicePaid", Use.StateOnly }, { "InvoiceOverdue", Use.StateOnly }, { "SupplyStopped", Use.StateOnly }, { "KhataGranted", Use.StateOnly }, { "KhataWrittenOff", Use.StateOnly }, { "RivalOpened", Use.Alert }, { "RivalClosed", Use.Away }, { "RivalPriceCut", Use.Alert }, { "SchoolStarted", Use.Motion }, { "SchoolOpened", Use.Away }, { "SecondarySchoolOpened", Use.Away }, { "StationOpened", Use.Away }, { "FloodStruck", Use.Away }, { "EmbankmentOpened", Use.Away }, { "RecessionEnded", Use.Away }, { "RiverTurned", Use.Away }, { "PupilFinishedSecondary", Use.Away }, { "AdultClassStarted", Use.Motion }, { "CitizenLiterate", Use.Away }, { "CodexCardFound", Use.Motion }, { "MilestoneReached", Use.Motion }, { "GodownBought", Use.Motion }, { "WarehouseRented", Use.Motion }, { "ColdStoreRented", Use.Motion }, { "GodownLet", Use.Away }, { "GodownNotLet", Use.Alert },
            // Spec 029 (the Chronicle).
            { "ChronicleWritten", Use.StateOnly }, { "AlmanacWritten", Use.StateOnly }, { "StoryStepped", Use.Away }, { "LoanCleared", Use.StateOnly }, { "FireRepaired", Use.StateOnly },
            // Spec 023 (the Township).
            { "RoadPetitioned", Use.StateOnly }, { "RoadBuilt", Use.Away }, { "HighwayOpened", Use.Away }, { "YourBondPaid", Use.Away }, { "RoadSanctioned", Use.Away }, { "RoadPaved", Use.Away }, { "RoadRenewed", Use.Away }, { "RoadWorn", Use.Away },
            { "ClinicStarted", Use.Motion }, { "ClinicBuilt", Use.Away }, { "QuartersStarted", Use.Motion }, { "QuartersBuilt", Use.Away }, { "DoctorComing", Use.StateOnly },
            { "GateGoalMet", Use.StateOnly }, { "TownGoalMet", Use.StateOnly }, { "CityGoalMet", Use.StateOnly }, { "CohortJoined", Use.StateOnly }, { "ReputationRead", Use.StateOnly }, { "PetitionRaised", Use.StateOnly }, { "EventRaised", Use.Alert }, { "EventAnswered", Use.StateOnly }, { "EventDefaulted", Use.Away }, { "DisasterWarned", Use.Alert }, { "DisasterPassed", Use.Away }, { "FireStruck", Use.StateOnly }, { "EpidemicBegan", Use.StateOnly }, { "EpidemicEnded", Use.Away }, { "RegionalGrantPaid", Use.Away }, { "InsuranceStarted", Use.StateOnly }, { "InsuranceLapsed", Use.Away }, { "PremiumCharged", Use.StateOnly }, { "ClaimPaid", Use.Away }, { "CropNotInsured", Use.Away }, { "ContractOffered", Use.Away }, { "ContractAccepted", Use.StateOnly }, { "ContractFilled", Use.StateOnly }, { "ContractSettled", Use.Away }, { "PetitionEnded", Use.Away }, { "PetitionDue", Use.Alert }, { "BillsCollected", Use.StateOnly }, { "RepairPaid", Use.Away }, { "RepairMissed", Use.Away }, { "RepairDone", Use.StateOnly }, { "ApprovalMoved", Use.StateOnly }, { "FestivalScheduled", Use.StateOnly }, { "FestivalHeld", Use.Away }, { "CohortHouseholdLeft", Use.Away },
            { "DoctorArrived", Use.Away }, { "DoctorUnpaid", Use.Away }, { "DoctorLeft", Use.Away },
            { "HouseUpgradeStarted", Use.Motion }, { "WatchPostTakenDown", Use.Motion }, { "TrafficPoliceChanged", Use.Away }, { "BigBuildingDone", Use.Away }, { "BuildingEnlarged", Use.Away }, { "SolarParkOpened", Use.Away }, { "CollegeOpened", Use.Away }, { "ChildGraduated", Use.Away }, { "ChildCameHome", Use.Away }, { "HospitalOpened", Use.Away }, { "HouseLayoutSet", Use.Away }, { "HouseholdMovedOut", Use.Away }, { "HouseholdMovedBack", Use.Away }, { "HouseUpgraded", Use.Away }, { "HomeUpgradeStarted", Use.Motion }, { "FounderMarried", Use.Motion }, { "MatchOffered", Use.Away }, { "HomeUpgraded", Use.Away }, { "CivicBuilt", Use.Away }, { "UtilityBuilt", Use.Away }, { "GridConnected", Use.Away }, { "BuildStarted", Use.StateOnly }, { "BuildHeld", Use.Away }, { "BuildFinished", Use.StateOnly }, { "LaneBuilt", Use.StateOnly }, { "RingOpened", Use.StateOnly }, { "PostAdvertised", Use.StateOnly }, { "PostFilled", Use.Away }, { "PostUnpaid", Use.Away }, { "PostVacated", Use.Away },
            // Spec 021 (the town treasury).
            { "TreasuryOpened", Use.Away }, { "GrantPaid", Use.StateOnly }, { "DepartmentPaid", Use.StateOnly }, { "DepartmentUnpaid", Use.Away }, { "ConditionChanged", Use.StateOnly },
            { "GiftGiven", Use.Motion }, { "WorksCommissioned", Use.Motion },
            // Spec 040 §3.1 to §3.4 (town borrowing); the away card says when the district paid for the town or held its grant back.
            { "TownBorrowed", Use.Motion }, { "TownDebtPaid", Use.StateOnly }, { "DistrictAdvanced", Use.Away }, { "TownBondRedeemed", Use.StateOnly }, { "RatingChanged", Use.StateOnly }, { "GrantWaited", Use.Away },
            { "TenderDecided", Use.Motion }, { "CouncilVoted", Use.Motion }, { "ProtestStarted", Use.Away }, { "ProtestEnded", Use.Away }, { "ConflictChanged", Use.StateOnly }, { "Scandal", Use.StateOnly }, { "GrantHeld", Use.StateOnly }, { "ChairChanged", Use.StateOnly }, { "RivalActed", Use.Away }, { "MotionFiled", Use.StateOnly }, { "MotionCarried", Use.Away }, { "ConductStarted", Use.Alert }, { "VoteCounted", Use.Alert }, { "MoodSet", Use.StateOnly }, { "WorksGrantPaid", Use.StateOnly }, { "BudgetWindowOpened", Use.Alert }, { "BudgetSet", Use.StateOnly }, { "BudgetAccepted", Use.StateOnly }, { "TreasuryShortAhead", Use.Alert },
            { "TaxBilled", Use.StateOnly }, { "TaxOwed", Use.StateOnly }, { "TaxRateSet", Use.StateOnly }, { "TaxRateCapped", Use.Away },
            { "PolicyEnacted", Use.StateOnly }, { "PolicyRepealed", Use.StateOnly }, { "PolicyStarted", Use.Away }, { "PolicyPaused", Use.Away }, { "GrantWasted", Use.Away }, { "GrantOpenedShop", Use.Away },
            // Spec 019 §3.5 (the savings deposit).
            { "InterestEarned", Use.Away }, { "CoveredFromSavings", Use.Away }, { "CloseShortAhead", Use.Alert },
            // Spec 013 §3.1.
            { "PumpInstalled", Use.Motion }, { "SolarPanelFitted", Use.Motion }, { "BorewellDrilled", Use.Motion }, { "ChannelBuilt", Use.Motion }, { "DripLaid", Use.Motion }, { "WaterAcresSet", Use.StateOnly },
            // Spec 013 §3.2.
            { "OrchardPlanted", Use.Motion }, { "OrchardBearing", Use.Motion }, { "OrchardRipe", Use.Motion }, { "OrchardPicked", Use.Motion },
            { "OrchardSoldOnTrees", Use.Motion }, { "OrchardGone", Use.StateOnly },
            { "MachineBought", Use.Motion }, { "MachineLeased", Use.Motion }, { "MachineHired", Use.Motion }, { "MachineSold", Use.Motion }, { "MachineReturned", Use.Away },
            { "MachineBroke", Use.Alert }, { "MachineOperatorSet", Use.Motion }, { "MachineIdle", Use.Away }, { "MachineHiredOut", Use.Away }, { "TempoLetOut", Use.Away }, { "MachineRepaired", Use.Away }, { "MachineSeized", Use.Alert },
            { "MilkCollected", Use.Motion }, { "MilkRoundSold", Use.Motion }, { "ShopLet", Use.Away }, { "ShopLeaseEnded", Use.Away }, { "ShopRentPaid", Use.Motion }, { "StallEveningBuy", Use.Motion }, { "AnimalDry", Use.Away }, { "CalfBorn", Use.Away }, { "SilagePitBuilt", Use.Motion }, { "ChaffCutterBought", Use.Motion }, { "CalfKept", Use.Away }, { "CalfNoRoom", Use.Away }, { "HeiferGrown", Use.Away }, { "FeedLow", Use.Alert }, { "AnimalsFed", Use.Away }, { "FodderEnded", Use.Away }, { "VaccinationMissed", Use.Alert }, { "AnimalSick", Use.Away }, { "AnimalSeized", Use.Alert },
        };
    }
}
