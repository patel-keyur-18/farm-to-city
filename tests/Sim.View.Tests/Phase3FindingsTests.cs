using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Text;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The Phase 3 Editor check (docs/test-checklists/phase-3-editor-check-findings.md), a test for each finding fixed that no other test holds.</summary>
    public class Phase3FindingsTests
    {
        private static Business Of(Simulation sim, string type) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == type); }

        private static void Gift(Simulation sim, long coins)
        {
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, coins * 100L), new Posting(Account.GiftsFromFounder, -coins * 100L));
        }

        // A5: only a rise that a year of prices could make is laid on prices.
        [Test]
        public void A5_BudgetReason()
        {
            ViewContext ctx = ViewKit2.Context(Situations.Township());
            string Of(long budget, long needs) => TreasurySheet.Variance(ctx, new DepartmentRow { Budget = budget, Needs = needs, Paid = needs, Sentence = (int)VarianceSentence.PricesRose }, out _);
            Assert.That(Of(2_661_00, 39_608_00), Does.StartWith("It has more to pay for than when the budget was set").And.Not.Contain("rices rose"));
            Assert.That(Of(10_000_00, 10_300_00), Does.StartWith("Prices rose"));
        }

        // A6: with both rates changed, each tax says its own change.
        [Test]
        public void A6_EachTaxItsOwnChange()
        {
            Simulation sim = Situations.Township();
            LineVm Row(string label) => TaxSheet.Build(ViewKit2.Context(sim)).Lines.Single(l => l.Label == label && l.Amount != null);
            string houseAlone = Row("House tax").Amount.Pick(0).Note.Split('\n')[0], businessAlone = Row("Business tax").Amount.Pick(0).Note.Split('\n')[0];
            Situations.Ok(sim, new SetTaxRate(sim.State.Clock.SimTime, TaxKind.House, Fixed.Zero));
            Situations.Ok(sim, new SetTaxRate(sim.State.Clock.SimTime, TaxKind.Business, Fixed.Zero));
            Assert.That(Row("House tax").Amount.Pick(0).Note.Split('\n')[0], Is.EqualTo(houseAlone));
            Assert.That(Row("Business tax").Amount.Pick(0).Note.Split('\n')[0], Is.EqualTo(businessAlone));
        }

        // A7: a work's guard counts the rates that will bill the seasons it runs in, not today's.
        [Test]
        public void A7_GuardAtNextRates()
        {
            Simulation sim = Situations.Township();
            long before = TreasuryRules.ShortBy(sim, 10_000_000_00);
            Situations.Ok(sim, new SetTaxRate(sim.State.Clock.SimTime, TaxKind.House, Fixed.Zero));
            Assert.That(TreasuryRules.ShortBy(sim, 10_000_000_00), Is.GreaterThan(before));
        }

        // A8: the season's page adds up: what came in less what it cost is what is left.
        [Test]
        public void A8_InLessCostIsLeft()
        {
            Simulation sim = Situations.TownshipBuilt();
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((sim.State.Clock.SimTime / season + 1) * season + 3600);
            TreasuryReport r = sim.State.Treasury.Reports.Last();
            Assert.That(r.Balance(Account.Depreciation), Is.GreaterThan(0), "a town with works wears");
            SheetVm vm = TreasurySheet.Statement(ViewKit2.Context(sim), r.Period);
            long Head(string start) => long.Parse(string.Concat(vm.Lines.Single(l => l.IsHeader && l.Label.StartsWith(start)).Label.Split('·')[1].Where(c => char.IsDigit(c) || c == '−')).Replace('−', '-'));
            Assert.That(Head("Money in") - Head("What it cost"), Is.EqualTo(Head("What is left")).Within(1));
        }

        // A9: the lane sections still to build are named on the row and the card, and the council's part is 30% of the paving alone.
        [Test]
        public void A9_LaneSectionsNamed()
        {
            Simulation sim = Situations.Township();
            Gift(sim, 5_000_000);
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            int road = Enumerable.Range(1, RoadWayRules.Def(sim).Roads.Count - 1).First(i => RoadWayRules.LaneCost(sim, i) > 0);
            ViewContext ctx = ViewKit2.Context(sim);
            long lanes = RoadWayRules.LaneCost(sim, road);
            SheetVm sheet = FieldSheets.ForTile(ctx, RoadWayRules.Def(sim).Roads[road].Tiles[0]);
            Assert.That(sheet.Lines.Single(l => l.Label == "Ask the district").Value, Does.Contain(ctx.Fmt.Coins(lanes)));
            foreach (bool full in new[] { false, true })
            {
                ConfirmCardVm card = ConfirmCards.For(ctx, new PaveRoad(ctx.Now, road, full));
                ConfirmRowVm pays = card.Rows.Single(x => x.Label.StartsWith("The council pays"));
                Assert.That(card.Rows.Single(x => x.Label.Contains("lane sections")).Value, Is.EqualTo(ctx.Fmt.Coins(lanes)));
                long paving = RoadWayRules.Quote(sim, road).Total;
                Assert.That(pays.Value, Is.EqualTo(ctx.Fmt.Coins(full ? paving : Money.MulRate(paving, RoadWayRules.Def(sim).CouncilShare))));
            }
        }

        // A10: a family's income is the sum of its rows, for every family of every situation (the district's doctor aside).
        [Test]
        public void A10_IncomeAddsUp()
        {
            int families = 0;
            foreach (Simulation sim in Situations.All())
            {
                if (sim.State.Citizens == null) continue;
                ViewContext ctx = ViewKit2.Context(sim);
                foreach (Household x in sim.State.Citizens.Households)
                {
                    if (ClinicRules.IsDoctorHome(sim, x)) continue;
                    long income = HouseholdRules.Income(sim, x);
                    if (income != x.Income) continue; // its rows are today's wages: a family whose work changed since the close is read again then
                    long sum = WhyView.Build(ctx, "household.income", x.Id).Rows.Sum(r => Coins(r.Value));
                    Assert.That(sum, Is.EqualTo(Formatter.WholeCoins(income)).Within(x.Members.Count), TownWords.Household(ctx, x));
                    families++;
                }
            }
            Assert.That(families, Is.GreaterThan(50));
        }

        private static long Coins(string text)
        {
            if (text == null) return 0;
            string digits = string.Concat(text.Where(char.IsDigit));
            return digits == "" ? 0 : (text.StartsWith("−") ? -1 : 1) * long.Parse(digits);
        }

        // A11: a sale's card takes off what comes off: price less tax (and outside owners) is what you receive; severance was paid before, and is said after.
        [Test]
        public void A11_ReceiptAddsUp()
        {
            Simulation sim = Situations.Managed();
            Business b = Of(sim, "bakery");
            Situations.Ok(sim, new ListBusiness(sim.State.Clock.SimTime, b.Id, true));
            sim.AdvanceTo(sim.State.Clock.SimTime + 7 * 86_400);
            SaleRecord r = ExitRules.State(sim).Sales.Last();
            SheetVm vm = ExitSheet.Receipt(ViewKit2.Context(sim), r.Id);
            int receive = vm.Lines.FindIndex(l => l.Label == "You receive");
            Assert.That(vm.Lines.Take(receive).Sum(l => Coins(l.Value)), Is.EqualTo(Coins(vm.Lines[receive].Value)).Within(2));
            if (r.Severance > 0) Assert.That(vm.Lines[receive + 1].Label, Is.EqualTo("Severance, already paid from its own cash"));
        }

        // A13, A14: plan against actual gives reasons in the business's own words, and true ones.
        [Test]
        public void A13_A14_PlanReasons()
        {
            foreach (Simulation sim in new[] { Situations.RiceMill(), Situations.Firm(), Situations.Mill() })
            {
                foreach (Business b in sim.State.Businesses.Businesses.Where(x => x.Status == BusinessStatus.Open && x.Plan != null))
                {
                    long season = sim.Clock.SecondsPerSeason;
                    if (b.Reports.Count == 0) sim.AdvanceTo((sim.State.Clock.SimTime / season + 2) * season + 3600);
                    ViewContext ctx = ViewKit2.Context(sim);
                    var t = BusinessRules.TypeOf(sim, b);
                    foreach (int line in BusinessBooksSheet.PlanLinesOf(ctx, b))
                    {
                        string why = BusinessBooksSheet.Reason(ctx, b, line);
                        if (t.IsFirm) Assert.That(why, Does.Not.Contain("area brought"), "a firm is paid by the job");
                        if (t.IsMillTrade) Assert.That(why, Does.Not.Contain("of wheat"), "a rice and oil mill grinds rice and mustard");
                        if (line == BusinessBooksSheet.PlanOther) Assert.That(why, Does.Not.Contain("Prices have moved"), t.Id);
                    }
                    if (b.Plan.Wage > 0 && b.Worker == WorkerKind.None && BusinessBooksSheet.Average(b, BusinessBooksSheet.Wages) == 0)
                        Assert.That(BusinessBooksSheet.Reason(ctx, b, BusinessBooksSheet.Wages), Is.EqualTo("Nobody was paid to work there"));
                    break;
                }
            }
        }

        // A15: a shop nobody works at served nobody.
        [Test]
        public void A15_ShutShopServedNobody()
        {
            Simulation sim = Situations.Shops();
            Business tea = Of(sim, "tea_stall");
            Situations.Ok(sim, new LetWorkerGo(sim.State.Clock.SimTime, tea.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 5 * 86_400);
            var rows = WhyView.Build(ViewKit2.Context(sim), "shopStars", tea.Id).Rows.Select(r => r.Label).ToList();
            Assert.That(rows, Does.Contain("Shut: it served nobody (0%)"), string.Join(" | ", rows));
        }

        // A17: a hill acre says it is one, and offers nothing that may never stand there.
        [Test]
        public void A17_HillAcre()
        {
            Simulation sim = Situations.Hills();
            Tile hill = sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Hill && sim.State.Land.Parcels[t.ParcelId].Owned);
            sim.State.Orchards.Orchards.RemoveAll(o => o.TileId == hill.Id);
            SheetVm vm = FieldSheets.ForTile(ViewKit2.Context(sim), hill.Id);
            Assert.That(vm.Title, Is.EqualTo("Hill field"));
            Assert.That(vm.Subtitle, Does.Contain("Only crops and orchards"));
            Assert.That(vm.Lines.Any(l => l.Action != null && (l.Action.Id == "lease" || l.Action.Id == "use" || l.Label == "Family house")), Is.False);
            Assert.That(vm.Actions.Any(a => a.Id == "sow"), Is.True);
        }

        // A18: in a Township the town pays the school's upkeep, and the page says so.
        [Test]
        public void A18_SchoolUpkeep()
        {
            Simulation sim = Situations.Township();
            SchoolRules.State(sim).Status = SchoolStatus.Open;
            Assert.That(SchoolRules.IsOpen(sim) && TreasuryRules.IsOpen(sim), Is.True);
            WhyVm why = WhyView.Build(ViewKit2.Context(sim), "schoolUpkeep", 0);
            Assert.That(string.Join(" ", why.Rows.Select(r => r.Label)), Does.Contain("The town's Education department pays it").And.Not.Contain("gift"));
        }

        // A19, B44: what an unanswered card takes is named with its cost, whichever choice it is.
        [Test]
        public void A19_B44_UnansweredChoice()
        {
            Simulation sim = Situations.RiceMill();
            EventsState st = EventRules.State(sim);
            var defs = EventRules.Def(sim);
            st.Waiting.Clear();
            long mill = Of(sim, "rice_oil_mill").Id;
            EventRules.Raise(sim, st, defs.IndexOf("supplier_strike"), mill, 0, 0, sim.State.Clock.SimTime, false);
            EventRules.Raise(sim, st, defs.IndexOf("health_inspection"), mill, 0, 0, sim.State.Clock.SimTime, false);
            ViewContext ctx = ViewKit2.Context(sim);
            string Why(int i) => string.Join(" ", WhyView.Build(ctx, "event", st.Waiting[i].Id).Rows.Select(r => r.Label));
            Assert.That(Why(0), Does.Contain("Find a second supplier").And.Contain("a second supplier instead").And.Not.Contain("costs nothing"));
            Assert.That(Why(1), Does.Contain("Pay the fine").And.Not.Contain("costs nothing"));
            Assert.That(EventSheet.Card(ctx, st.Waiting[0].Id).Lines.Any(l => l.Dim && l.Label.StartsWith("A mill stops")), Is.True);
        }

        // B6: the minimum wage's row holds all it takes from the town: the inspector and the clerk's raise.
        [Test]
        public void B6_MinimumWageRow()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            long rise = PolicyRules.ClerkRaise(sim);
            Assert.That(rise, Is.GreaterThan(0));
            Assert.That(PolicySheet.Build(ctx).Lines.Single(l => l.Label == "Minimum wage").Value, Is.EqualTo(ctx.Fmt.Coins(PolicyRules.Cost(sim, PolicyId.MinWage) + rise) + " a season"));
        }

        // B18: a shop that turned people away says how many, and what would serve them.
        [Test]
        public void B18_SoldOut()
        {
            Simulation sim = Situations.Shops();
            Business tea = Of(sim, "tea_stall");
            tea.CustomersToday = 400; tea.ServedToday = 250;
            LineVm sold = BusinessSheet.Build(ViewKit2.Context(sim), tea.Id).Lines.Single(l => l.WhyKey == "shopToday");
            Assert.That(sold.Note, Does.StartWith("Customers for 150 cups more left"));
            Assert.That(sold.NoteTone, Is.EqualTo(Tone.Warn));
            tea.ServedToday = 399;
            Assert.That(BusinessSheet.Build(ViewKit2.Context(sim), tea.Id).Lines.Single(l => l.WhyKey == "shopToday").Note, Is.Null);

            // Empty shelves at the vegetable stall want more kg a day, not longer hours (review).
            Business veg = Of(sim, "veg_stall");
            veg.CustomersToday = 400_000; veg.ServedToday = 250_000;
            System.Array.Clear(veg.Stock, 0, veg.Stock.Length);
            Assert.That(BusinessSheet.Build(ViewKit2.Context(sim), veg.Id).Lines.Single(l => l.WhyKey == "shopToday").Note, Is.EqualTo("Customers for 150 kg more left: some goods sold out. Put out more kg a day in Settings."));
        }

        // B19: a marketing budget says what it would draw, more for more.
        [Test]
        public void B19_MarketingDraws()
        {
            Simulation sim = Situations.Kirana();
            Business shop = Of(sim, "kirana");
            Assert.That(KhataRules.WouldDraw(sim, shop, 8_000_00), Is.GreaterThan(KhataRules.WouldDraw(sim, shop, 2_000_00)));
            LineVm row = BusinessSheet.Build(ViewKit2.Context(sim), shop.Id, BusinessSheet.Settings).Lines.Single(l => l.WhyKey == GrowthSheet.MarketingWhy);
            Assert.That(row.Tabs.Last().Detail, Does.Match(@"^\+.* a day$"));

            // A day's customers, not an hour's (review): what it says is near what a day with the budget brings, and it says the same after closing time.
            shop.MarketLift = Fixed.Zero;
            long said = KhataRules.WouldDraw(sim, shop, 8_000_00);
            long Day(long budget)
            {
                Simulation run = Situations.Kirana();
                Business b = Of(run, "kirana");
                Situations.Ok(run, new SetMarketing(run.State.Clock.SimTime, b.Id, budget));
                b.MarketLift = KhataRules.Lift(run, budget);
                for (int g = 0; g < b.PutOut.Length; g++) b.PutOut[g] *= 4; // shelves that never run out: what it draws, not what it could sell
                run.AdvanceTo((run.State.Clock.SimTime / 86_400 + 1) * 86_400);
                long before = b.SeasonCustomers;
                run.AdvanceTo(run.State.Clock.SimTime + 86_400);
                return b.SeasonCustomers - before;
            }
            Assert.That(said, Is.EqualTo(Day(8_000_00) - Day(0)).Within(15).Percent);
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 - 60);
            Assert.That(shop.LastArrivals, Is.EqualTo(0), "shut");
            shop.MarketLift = KhataRules.Lift(sim, 2_000_00);
            Assert.That(BusinessSheet.Build(ViewKit2.Context(sim), shop.Id, BusinessSheet.Settings).Lines.Single(l => l.WhyKey == GrowthSheet.MarketingWhy).Tabs.Last().Detail, Does.Match(@"^\+.* a day$"));
            Assert.That(BusinessSheet.Build(ViewKit2.Context(sim), shop.Id).Lines.Single(l => l.WhyKey == GrowthSheet.MarketingWhy).Note, Does.Match(@"^Draws \+.* a day$"));
        }

        // B22: every card about a person, a business or a machine names it, for the commands the check found bare.
        [Test]
        public void B22_CardsNameTheirSubject()
        {
            Simulation sim = Situations.Managed();
            ViewContext ctx = ViewKit2.Context(sim);
            Business bakery = Of(sim, "bakery"), mill = Of(sim, "flour_mill");
            string worker = PeopleWords.Name(ctx, sim.State.People.StaffAt(mill.Id).Name);
            Assert.That(ConfirmCards.For(ctx, new LetWorkerGo(ctx.Now, mill.Id)).Subtitle, Is.EqualTo(worker + " · Flour mill"));
            Assert.That(ConfirmCards.For(ctx, new DismissManager(ctx.Now, bakery.Id)).Subtitle, Does.EndWith(" · Bakery"));
            Assert.That(ConfirmCards.For(ctx, new ListBusiness(ctx.Now, mill.Id, false)).Subtitle, Is.EqualTo("Flour mill"));
            Assert.That(ConfirmCards.For(ctx, new SetBenefit(ctx.Now, mill.Id, Benefit.Meal, true)).Subtitle, Does.EndWith(" · Flour mill"));
            Assert.That(sim.Config.Game.Equipment.Machines.Select(m => ConfirmCards.For(ctx, new BuyMachine(ctx.Now, m.Id, null))).First(c => c != null).Subtitle, Is.Not.Null.And.Not.Empty);
        }

        // B24, B25: a business for sale says so on its first page and in the hub; a price held up by what it holds says so.
        [Test]
        public void B24_B25_ForSale()
        {
            Simulation sim = Situations.Managed();
            Business b = Of(sim, "flour_mill");
            Situations.Ok(sim, new ListBusiness(sim.State.Clock.SimTime, b.Id, false));
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(BusinessSheet.Build(ctx, b.Id).Lines.Single(l => l.Label == "For sale").Action.Opens.Value.Kind, Is.EqualTo(ExitSheet.Kind));
            Assert.That(BusinessHub.Build(ctx).Lines.Single(l => l.WhyKey == "hubProfit" && l.WhyId == b.Id).Tag, Is.EqualTo("For sale"));

            sim = Situations.Managed();
            b = Of(sim, "flour_mill");
            Worth w = ExitRules.Valuation(sim, b);
            LineVm rush = ExitSheet.Build(ViewKit2.Context(sim), b.Id).Lines.Single(l => l.Action != null && l.Action.Id == "rush");
            Assert.That(rush.Value.Contains("what it holds"), Is.EqualTo(ExitRules.PriceAt(w, ExitRules.Defs(sim).RushedShare) == w.Book));
        }

        // B27 (ADR 0329): a manager hired part-way through a season has no target in it, and his first report says why.
        [Test]
        public void B27_LateManagerNotJudged()
        {
            Simulation sim = Situations.Managed();
            Business b = Of(sim, "bakery");
            Worker m = ManagerRules.Of(sim, b.Id);
            long season = sim.Clock.SecondsPerSeason;
            m.HiredAt = sim.Period * season + 2 * 86_400;
            SheetVm set = BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings);
            Assert.That(set.Lines.Single(l => l.Label == "Target this season").Value, Is.EqualTo("None: judged from next season"));
            m.HiredAt -= season; // the season his last report was on
            SheetVm report = ManagerSheet.Report(ViewKit2.Context(sim), b.Id);
            Assert.That(report.Lines[0].Label, Is.EqualTo("No target this season"));
            Assert.That(report.Lines[1].Note, Is.EqualTo("Started part-way through the season: judged from the next one."));
            Assert.That(report.Lines[1].Badge, Is.Null);
        }

        // B28: hiring a manager from a business's page keeps that business chosen through to the offer.
        [Test]
        public void B28_TheBusinessIsKept()
        {
            Simulation sim = Situations.Managed();
            Business mill = Of(sim, "flour_mill");
            SheetRequest board = BusinessSheet.Build(ViewKit2.Context(sim), mill.Id, BusinessSheet.Settings).Lines.Single(l => l.Action != null && l.Action.Id == "hireManager").Action.Opens.Value;
            Assert.That(board.Arg, Is.EqualTo(mill.Id.ToString()));
            Situations.Ok(sim, new PostJob(sim.State.Clock.SimTime, HiringRules.ManagerPlace, false));
            Applicant a = Situations.ManagerApplicant(sim);
            SheetVm vm = HiringBoard.Build(ViewKit2.Context(sim), board.Id, board.Arg);
            Assert.That(vm.Lines.Single(l => l.Action != null && l.Action.Id == "offer:" + a.Id).Action.Opens.Value.Arg, Is.EqualTo(board.Arg));
        }

        // B31: a petition's page names what would answer it, its price, and leads to its plot.
        [Test]
        public void B31_PetitionAnswers()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (int topic in new[] { PetitionDef.Clinic, PetitionDef.School, PetitionDef.Hall, PetitionDef.Watchman, PetitionDef.Playground, PetitionDef.Water })
            {
                LineVm answer = TownLifeSheet.Answer(ctx, topic);
                Assert.That(answer.Action.Opens.Value.Kind, Is.EqualTo("Tile"), topic.ToString());
                Assert.That(answer.Note, Does.Contain("coins from the town's money").Or.EqualTo("It stands already"));
            }
            Assert.That(TownLifeSheet.Answer(ctx, PetitionDef.Rent), Is.Null);
        }

        // B32: an empty field's page carries the name the lists use for it.
        [Test]
        public void B32_FieldNamedOnItsPage()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            Tile t = sim.State.Land.Tiles.First(x => x.Terrain == Terrain.Farm && sim.State.Land.Parcels[x.ParcelId].Owned && FieldSheets.ForTile(ctx, x.Id).Title.EndsWith(" field"));
            Assert.That(FieldSheets.ForTile(ctx, t.Id).Subtitle, Does.StartWith(PeopleWords.Field(ctx, t.Id) + " · "));
        }

        // B33: a lease to answer is the first thing on the family's page, and the green choice is the one that will happen.
        [Test]
        public void B33_LeaseFirst()
        {
            foreach (Simulation sim in Situations.All())
            {
                if (sim.State.Citizens == null) continue;
                Household x = sim.State.Citizens.Households.Find(h => h.Members.Count > 0 && LeaseRules.Applies(sim, h) && LeaseRules.InLastSeason(sim, h) && LeaseRules.Options(sim, h).CardDue && h.Renewal == LeaseChoice.None);
                if (x == null) continue;
                SheetVm vm = HouseholdSheet.Build(ViewKit2.Context(sim), x.Id);
                Assert.That(vm.Lines[0].Label, Is.EqualTo("The lease ends this season"));
                var choices = vm.Lines.Where(l => l.Label == null && l.Action != null).Select(l => l.Action).ToList();
                Assert.That(choices.Count(a => a.Kind == ActionKind.Primary), Is.EqualTo(1));
                ActionVm other = choices.First(a => a.Kind != ActionKind.Primary && a.Enabled);
                Situations.Ok(sim, other.Create(sim.State.Clock.SimTime));
                vm = HouseholdSheet.Build(ViewKit2.Context(sim), x.Id);
                Assert.That(vm.Lines.Single(l => l.Label == null && l.Action != null && l.Action.Kind == ActionKind.Primary).Action.Id, Is.EqualTo(other.Id));
                return;
            }
            Assert.Ignore("no lease is due in any situation");
        }

        // B34: no two families of yours read the same.
        [Test]
        public void B34_FamiliesToldApart()
        {
            Simulation sim = Situations.TownshipBuilt();
            var hs = sim.State.Citizens.Households.Where(h => h.Members.Count > 1).ToList();
            Assert.That(hs.Count, Is.GreaterThan(1));
            sim.State.Citizens.Citizen(hs[1].Members[0]).Name = sim.State.Citizens.Citizen(hs[0].Members[0]).Name;
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(TownWords.Household(ctx, hs[0]), Is.Not.EqualTo(TownWords.Household(ctx, hs[1])));

            // Two houses on one acre are told apart by the house, two flats of one house by the flat (review).
            Building one = sim.State.Land.Buildings.Find(b => b.Id == hs[0].HomeId), two = sim.State.Land.Buildings.Find(b => b.Id == hs[1].HomeId);
            two.TileId = one.TileId;
            Assert.That(TownWords.Household(ctx, hs[0]), Is.Not.EqualTo(TownWords.Household(ctx, hs[1])));
            hs[1].HomeId = hs[0].HomeId;
            hs[0].Flat = 1; hs[1].Flat = 2;
            Assert.That(TownWords.Household(ctx, hs[0]), Is.Not.EqualTo(TownWords.Household(ctx, hs[1])));
        }

        // B49: a panel that never pays for itself says so before you buy it.
        [Test]
        public void B49_SolarNeverPays()
        {
            Simulation sim = Situations.Irrigated();
            for (int i = 0; i < 2 && !Sim.Core.Town.TownshipRules.Reached(sim); i++) sim.Execute(new DebugNextEra());
            Situations.SetCash(sim, 5_000_000_00);
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new FitSolarPanel(sim.State.Clock.SimTime, 1));
            Assert.That(card, Is.Not.Null);
            bool never = IrrigationRules.PaybackSeasons(sim, 1) > IrrigationRules.LifeSeasons(sim, 1);
            Assert.That(card.Warning != null && card.Warning.Contains("never pays for itself"), Is.EqualTo(never));
        }

        // B50: becoming a Township lists what arrives with it.
        [Test]
        public void B50_WhatTheTownshipBrings()
        {
            Simulation sim = ViewKit.NewGame(options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 2; i++) Situations.Ok(sim, new DebugNextEra()); // a Village: the page lists what the Township brings
            string text = string.Join(" | ", ProgressSheet.Build(ViewKit2.Context(sim)).Lines.Select(l => l.Label));
            foreach (string s in new[] { "Festivals", "Petitions", "events", "Insurance", "Managers, investors", "Town works", "Builders", "hills" }) Assert.That(text, Does.Contain(s));
        }

        // D17: an insured fire in your last answers costs what was left to you, not the whole repair.
        [Test]
        public void D17_InsuredFire()
        {
            Simulation sim = Situations.Insured();
            int fire = EventRules.Def(sim).IndexOf(EventsDef.FireRepair);
            long at = sim.State.Clock.SimTime - 3600;
            EventRules.State(sim).History.Add(new EventRecord(fire, 0, false, at, -12_824_00, 0));
            InsuranceRules.State(sim).Claims.Add(new Claim(Claim.PropertyPolicy, 0, 0, 11_542_00, at));
            LineVm row = EventSheet.List(ViewKit2.Context(sim)).Lines.First(l => l.Label == "Fire damage");
            Assert.That(row.Value, Is.EqualTo("−1,282 coins"));
            Assert.That(row.Note, Does.Contain("insurance pays back 11,542 coins"));
        }

        // A20: a utility's page speaks of the Utilities service.
        [Test]
        public void A20_UtilitiesService()
        {
            Simulation sim = Situations.TownshipBuilt();
            ViewContext ctx = ViewKit2.Context(sim);
            for (int u = 0; u < UtilityRules.Defs(sim).Steps.Count; u++)
                foreach (WhyRowVm r in WhyView.Build(ctx, "utility", u * 100 + UtilitySheet.Service).Rows) Assert.That(r.Label, Does.Not.Contain("Safety"));
        }
    
        // F2: what a business owns less each thing it owes is its worth, on the page as in the books: a supplier's bill was listed again under loans.
        [Test]
        public void F2_BalanceSheetAddsUp()
        {
            int bills = 0, outside = 0;
            foreach (Simulation sim in Situations.All())
                foreach (Business b in sim.State.Businesses?.Businesses ?? new List<Business>())
                {
                    if (b.Status == BusinessStatus.Closed) continue;
                    BusinessReport r = BusinessBooks.Report(b, sim.Period);
                    long Line(int l) { return BusinessBooksSheet.Amount(r, l); }
                    if (Line(BusinessBooksSheet.Payable) != 0) bills++;
                    if (Line(BusinessBooksSheet.Outside) != 0) outside++;
                    long worth = Line(BusinessBooksSheet.Cash) + Line(BusinessBooksSheet.Stock) + Line(BusinessBooksSheet.Fixed) + Line(BusinessBooksSheet.Animals) + Line(BusinessBooksSheet.Receivable)
                        - Line(BusinessBooksSheet.Payable) - Line(BusinessBooksSheet.Owed) - Line(BusinessBooksSheet.Outside) - Line(BusinessBooksSheet.Debts);
                    Assert.That(worth, Is.EqualTo(Line(BusinessBooksSheet.Worth)), BusinessRules.TypeOf(sim, b).Id);
                    long loans = -r.Balance(Account.Overdraft) - r.Balance(Account.BankLoans) - r.Balance(Account.MoneylenderLoans) - r.Balance(Account.InterestPayable);
                    Assert.That(Line(BusinessBooksSheet.Debts), Is.EqualTo(loans), BusinessRules.TypeOf(sim, b).Id + ": loans are only loans");
                }
            Assert.That((bills > 0, outside > 0), Is.EqualTo((true, true)), "a business with a supplier's bill and one with an investor were read");
        }
    
        // F5 (ADR 0330): the bell's final notice says how long, how much, and what is taken first; the card says what a foreclosure sold.
        [Test]
        public void F5_FinalNotice()
        {
            Simulation sim = Situations.Kirana();
            Assert.That(sim.Execute(new TakeLoan(sim.State.Clock.SimTime, "moneylender", 20_000_00, 2)).Accepted, Is.True);
            Loan loan = sim.State.Credit.Loans.Last();
            loan.State = LoanState.Defaulted;
            loan.ArrearsPrincipal = loan.Principal;
            sim.State.Credit.PendingForeclosure = true;
            sim.State.Credit.NoticeLiveSeconds = 5 * 3600;
            string Bell() { return Alerts.Build(ViewKit2.Context(sim)).Select(a => a.Text).Single(x => x.StartsWith("Final notice")); }
            Assert.That(Bell(), Is.EqualTo("Final notice, 19 h of play left: 20,000 coins overdue. Pay it, or the lender takes it from your cash."));
            long cash = sim.State.Ledger.Cash;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "", new Posting(Account.OpeningEquity, cash - 5_000_00), new Posting(Account.Cash, -(cash - 5_000_00)));
            Situations.Ok(sim, new DepositSavings(sim.State.Clock.SimTime, 3_000_00));
            string all = Bell(); // 5,000 in cash and savings, and what the kirana holds
            Assert.That(all, Does.Contain("then 18,000 coins from your savings and your businesses.").Or.Contain("all your money is "));
            foreach (Business b in sim.State.Businesses.Businesses) if (BusinessBooks.Drawable(b) > 0) BusinessBooks.TakeCash(sim, b.Id, BusinessBooks.Drawable(b));
            cash = sim.State.Ledger.Cash;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "", new Posting(Account.OpeningEquity, cash - 2_000_00), new Posting(Account.Cash, -(cash - 2_000_00)));
            Assert.That(Bell(), Does.Contain("all your money is 15,000 coins short").And.Contain("then what you bought, one piece at a time"));

            CardVm card = LoanWords.Foreclosed(ViewKit2.Context(sim), new Sim.Core.Events.ForeclosureCompleted(0, new[] { "w1" }, new List<KeyValuePair<string, long>>(), 90_000_00, 0, 350));
            Assert.That(card.Text, Is.EqualTo("The final notice ran out and your money wasn't enough. The lenders sold some of what you bought for 90,000 coins. One piece of your land went with it. "
                + "That paid off all your own loans, and anything over is in your cash. The farm you inherited is safe. Your credit score is now 350, so the bank won't lend for a while."));
        }
    
        /// <summary>The newest business given a loan of 3,00,000 from the co-op bank, one instalment behind and in default, with the notice running.</summary>
        private static Loan Default(Simulation sim, Business b)
        {
            Loan loan = CreditSystem.Create(sim, sim.Config.Game.Credit.IndexOfLender("coop_bank"), 300_000_00, 12, b.Id);
            b.LoanId = loan.Id;
            loan.State = LoanState.Defaulted;
            loan.ArrearsPrincipal = loan.InstalmentBase;
            sim.State.Credit.PendingForeclosure = true;
            return loan;
        }

        // Review, 1: a business's overdue loan can be paid where the final notice sends you, from the business's cash, and that ends the notice.
        [Test]
        public void F5_BusinessLoanCanBePaid()
        {
            Simulation sim = Situations.Firm();
            Business b = Of(sim, "construction_firm");
            Loan loan = Default(sim, b);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(MoneySheet.Build(ctx, MoneySheet.Wealth).Lines.Single(l => l.WhyKey == "loan" && l.WhyId == loan.Id).Action.Opens.Value.Kind, Is.EqualTo("Repay"));
            Assert.That(BusinessSheet.Build(ctx, b.Id, BusinessSheet.Settings).Lines.Concat(BusinessSheet.Build(ctx, b.Id).Lines).First(l => l.WhyKey == "loan").Action.Opens.Value.Kind, Is.EqualTo("Repay"));
            Situations.SetCash(sim, 500_000_00);
            Situations.Ok(sim, new PutCash(sim.State.Clock.SimTime, b.Id, 200_000_00));
            SheetVm repay = Repay.Build(ctx, loan.Id);
            Assert.That(repay.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Cash in the construction firm", "What is overdue", "All of it", "Ask for more time" }));
            Situations.Ok(sim, repay.Lines[1].Action.Create(sim.State.Clock.SimTime));
            Assert.That((loan.State, loan.HasArrears, sim.State.Credit.PendingForeclosure), Is.EqualTo((LoanState.Active, false, false)));
        }

        // Review, 5: the card names the businesses a foreclosure closed.
        [Test]
        public void F6_CardNamesTheBusinesses()
        {
            Simulation sim = Situations.Plant();
            Default(sim, sim.State.Businesses.Businesses.Last());
            sim.DrainEvents();
            CreditSystem.Foreclose(sim);
            var done = sim.DrainEvents().OfType<Sim.Core.Events.ForeclosureCompleted>().Single();
            Assert.That(done.Businesses.Count, Is.GreaterThan(0));
            Assert.That(LoanWords.Foreclosed(ViewKit2.Context(sim), done).Text, Does.Contain("They closed your ").And.Not.Contain("for 0 coins"));
        }

        // Review, 6: a business with nobody working never reads as making profit.
        [Test]
        public void B20_NobodyIsNotGreen()
        {
            Simulation sim = Situations.Mill();
            Business b = sim.State.Businesses.Businesses.Last();
            b.Worker = WorkerKind.None;
            SheetVm vm = BusinessSheet.Build(ViewKit2.Context(sim), b.Id);
            LineVm line = vm.Lines.First(l => l.Banner);
            Assert.That(line.Label, Does.StartWith("Nobody works here").And.Not.Contain("is profit"));
            Assert.That(line.NoteTone, Is.EqualTo(Tone.Warn));
            LineVm row = BusinessHub.Build(ViewKit2.Context(sim)).Lines.First(l => l.WhyKey == "hubProfit" && l.WhyId == b.Id);
            Assert.That(row.ValueTone, Is.Not.EqualTo(Tone.Good));
        }

        // Review, 7: "short by" is all that is missing, debts included.
        [Test]
        public void B3_ShortCountsTheDebts()
        {
            Simulation sim = Situations.Bonds();
            var st = sim.State.Treasury;
            st.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "", new Posting(Account.GiftsFromFounder, st.Cash), new Posting(Account.Cash, -st.Cash));
            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            Assert.That(TownDebtRules.DebtCost(sim), Is.GreaterThan(0));
            Assert.That(f.Short, Is.EqualTo(System.Math.Max(0, f.Due - f.Cash - f.Income)));
        }

        // Review, 9: packed milk is sold by the litre, in the kirana too.
        [Test]
        public void D16_PackedMilkByTheLitre()
        {
            Simulation sim = Situations.Kirana();
            Business shop = Of(sim, "kirana");
            foreach (string tab in new[] { null, BusinessSheet.Settings })
                foreach (LineVm l in BusinessSheet.Build(ViewKit2.Context(sim), shop.Id, tab).Lines)
                    if (l.Icon == "packed_milk") Assert.That(l.Label + " " + l.Value, Does.Not.Contain("kg"));
        }
    }
}
