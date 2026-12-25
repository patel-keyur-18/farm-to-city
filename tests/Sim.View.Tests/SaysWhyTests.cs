using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Screens that did not explain themselves in the Sprint 51 Editor check (docs/test-checklists/s51-editor-check-findings.md, B).</summary>
    public class SaysWhyTests
    {
        // B1: shut in its hours, a business says by what and until when.
        [TestCase("breakdown", "a broken machine")]
        [TestCase("flood", "flood water")]
        [TestCase("fire", "a fire's repair")]
        [TestCase("supplier_strike", "the supplier's strike")]
        public void ShutBy(string id, string why)
        {
            Simulation sim = Situations.Insured();
            Business b = sim.State.Businesses.Businesses.First(x => x.Status == BusinessStatus.Open && x.Worker != WorkerKind.None);
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + 11 * 3600);
            EventRules.State(sim).Effects.Clear();
            EventRules.State(sim).Effects.Add(new EventEffect { Kind = EventEffect.Shut, Code = EventEffect.ShutBusiness, Target = b.Id, Until = sim.State.Clock.SimTime + 4 * 3600, Def = EventRules.Def(sim).IndexOf(id) });
            Assert.That(BusinessSheet.StatusText(ViewKit2.Context(sim), b), Does.StartWith("Closed until ").And.EndsWith(" · " + why));
        }

        // B2: a flood's card says who it reached and what each lost, halved when you prepared.
        [Test]
        public void FloodTold()
        {
            ViewContext ctx = ViewKit2.Context(Situations.Flood());
            string plain = EventSheet.FloodCard(ctx, new FloodStruck(0, 1, 6, 0, false, false)).Text, ready = EventSheet.FloodCard(ctx, new FloodStruck(0, 1, 6, 0, true, false)).Text;
            Assert.That(plain, Does.StartWith("The river flooded: 1 family, 6 businesses and 0 acres reached.").And.Contain("lost 50% of its stock").And.Contain("shut for 2 d").And.Not.Contain("crops"));
            Assert.That(ready, Does.Contain("lost 25% of its stock"));
        }

        // B4: past the 8 seasons, the motion's row and button name what still keeps it from being filed.
        [Test]
        public void MotionSaysWhy()
        {
            Simulation sim = Situations.Opposed();
            PoliticsState st = ElectionRules.State(sim);
            st.NextPoll = sim.State.Clock.SimTime + 30 * sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(sim.State.Clock.SimTime + 9 * sim.Clock.SecondsPerSeason);
            Assert.That(ElectionRules.InOpposition(sim), Is.True);
            sim.State.People.Reputation = 80;
            st.Shares.Clear();
            st.Shares.AddRange(new[] { 65, 67 });
            string Button() { var vm = new SheetVm(); RivalSheet.HallSection(ViewKit2.Context(sim), vm); return vm.Actions.Single(a => a.Id == "motion").DisabledReason; }
            Assert.That(Button(), Is.EqualTo("The rival's share was 67: it needs to be under 45 at 2 closes in a row"));
            Assert.That(RivalSheet.MotionRow(ViewKit2.Context(sim)).Value, Is.EqualTo(Button()));
            sim.State.People.Reputation = 40;
            Assert.That(Button(), Does.StartWith("Your name as an employer is 40"));
            st.NextPoll = sim.State.Clock.SimTime + 1000;
            Assert.That(Button(), Is.EqualTo("The poll is within a season: it decides first"));
        }

        // B7: hard times still on are on the Events sheet, with the time left.
        [Test]
        public void HardTimesShown()
        {
            Simulation sim = Situations.Events();
            EventRules.State(sim).Effects.Add(new EventEffect { Kind = EventEffect.Recession, Until = sim.State.Clock.SimTime + 6 * 86_400, Def = EventRules.Def(sim).IndexOf(EventsDef.Recession) });
            LineVm row = EventSheet.List(ViewKit2.Context(sim)).Lines.Single(l => l.Label == "Hard times" && l.Value != null && l.Value.EndsWith("more"));
            Assert.That(row.Value, Is.EqualTo("6 d more"));
            Assert.That(row.Note, Does.StartWith("Buyers pay 8.0% less"));
        }

        // B10: a card answered or lapsed while it is open has nothing left to show: the app closes it.
        [Test]
        public void LapsedCardCloses() { Assert.That(EventSheet.Card(ViewKit2.Context(Situations.Events()), 987654), Is.Null); }

        // B12: in opposition a promise is greyed with the reason, like the decline beside it.
        [Test]
        public void NoPromiseInOpposition()
        {
            Simulation sim = Situations.Opposed();
            TownLifeRules.State(sim).Petitions.Add(new TownPetition { Id = 7001, Topic = PetitionDef.Hall, Side = 1, Households = 5, Status = PetitionStatus.Open });
            LineVm row = TreasurySheet.Build(ViewKit2.Context(sim), TownLifeSheet.Tab).Lines.Single(l => l.WhyKey == "lifePetition" && l.WhyId == 7001);
            Assert.That((row.Action.Enabled, row.Action.DisabledReason), Is.EqualTo((false, row.Also.DisabledReason)));
        }

        // D20: the bell lists what is urgent first, then what to decide, then notes.
        [Test]
        public void UrgentFirst()
        {
            Simulation sim = Situations.Council();
            var levels = Alerts.Build(ViewKit2.Context(sim)).Select(a => (int)a.Level).ToList();
            Assert.That(levels, Is.Ordered);
        }

        // A11: a grant the district holds back only because the town is rich is not a shortfall.
        [Test]
        public void GuardCountsAHeldGrant()
        {
            Simulation sim = Situations.Bonds();
            long before = TreasuryRules.ShortBy(sim, 0);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.opening", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 90_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.OpeningEquity, -90_000_000_00));
            if (!TownDebtRules.GrantsWait(sim)) Assert.Ignore("the town has no closed season yet");
            Assert.That(TreasuryRules.ShortBy(sim, 0), Is.LessThanOrEqualTo(before));
        }

        // A14: a course is paid from the business's own cash: the card says what it costs and what the business has left, not "0 coins".
        [Test]
        public void BusinessCostsAreShown()
        {
            Simulation sim = Situations.Council();
            ViewContext ctx = ViewKit2.Context(sim);
            int seen = 0;
            foreach (Sim.Core.People.Worker w in sim.State.People.Workers.Where(w => w.Place > 0))
            {
                ConfirmCardVm card = ConfirmCards.For(ctx, new Sim.Core.Commands.SendOnCourse(sim.State.Clock.SimTime, w.Place, w.Id));
                if (card == null) continue; // already on one, or it can't pay
                seen++;
                long cost = Sim.Core.People.WorkRules.CourseCost(sim), has = sim.State.Businesses.Find(w.Place).Ledger.Cash;
                Assert.That(card.Rows.First().Value, Is.EqualTo(ctx.Fmt.Coins(cost)));
                Assert.That((card.Rows.Last().Label, card.Rows.Last().Value), Is.EqualTo(("The business's cash after", ctx.Fmt.Coins(System.Math.Max(0, has - cost)))));
            }
            Assert.That(seen, Is.GreaterThan(0));
        }

        // ---- the sprint review's findings ----

        // B1: the vote ends at 13:00, and at 13:10 the business is at work: "Open now", not "opens at 8:00" for an hour.
        [Test]
        public void OpenAsSoonAsTheVoteEnds()
        {
            Simulation sim = Situations.Council();
            Business b = sim.State.Businesses.Businesses.First(x => x.Status == BusinessStatus.Open && x.Worker != WorkerKind.None && BusinessRules.TypeOf(sim, x).Kind == Sim.Core.Definitions.ShopKind.None && !BusinessRules.TypeOf(sim, x).IsHotel);
            long day = (sim.State.Clock.SimTime / 86_400 + 1) * 86_400;
            sim.AdvanceTo(day + 12 * 3600 + 1800);
            EventRules.State(sim).Effects.Clear();
            ElectionRules.State(sim).NextPoll = day + 86_400;
            Assert.That(BusinessSheet.StatusText(ViewKit2.Context(sim), b), Is.EqualTo("Closed until 13:00 · everyone is voting"));
            sim.AdvanceTo(day + 13 * 3600 + 600);
            EventRules.State(sim).Effects.Clear();
            Assert.That(BusinessSheet.StatusText(ViewKit2.Context(sim), b), Does.StartWith("Open now"));
        }

        // B6: your own builds take stock at the store's cost and are not in "Sold today"; the line names the town's builders. After midnight nothing is sold yet.
        [Test]
        public void HardwareSoldToday()
        {
            Simulation sim = Situations.Hardware();
            Business b = sim.State.Businesses.Businesses.First(x => BusinessRules.TypeOf(sim, x).IsHardware);
            LineVm Row() { return BusinessSheet.Build(ViewKit2.Context(sim), b.Id).Lines.Single(l => l.Label == "At market value"); }
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + 10 * 3600 + 60);
            Assert.That(Row().Note, Does.Contain("to the town's builders so far").And.Contain("Your own builds take theirs at the store's cost"));
            b.Day = sim.State.Clock.SimTime / 86_400;
            b.ServedToday = 40_000_00;
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + 600);
            b.Day = sim.State.Clock.SimTime / 86_400 - 1;
            b.ServedToday = 40_000_00;
            Assert.That(Row().Note, Does.Contain("to the villages").And.Not.Contain("so far"), "ten past midnight: yesterday's day, closed");
        }

        // A14: closing pays the business's own debts from its own cash: that is no cost of yours.
        [Test]
        public void ClosingIsNotACost()
        {
            Simulation sim = Situations.Council();
            int loans = 0;
            foreach (Business b in sim.State.Businesses.Businesses.Where(x => x.Status == BusinessStatus.Open).ToList())
            {
                long debt = 9_000_000_00 + (b.Ledger.Cash + b.Ledger.Balance(Sim.Core.Finance.Account.Overdraft)) % 100; // the shortfall in whole coins: what the bank lends
                b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.HiredLabour, debt), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Overdraft, -debt));
                ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new Sim.Core.Commands.CloseBusiness(sim.State.Clock.SimTime, b.Id));
                if (card == null) continue;
                Assert.That(card.Rows.Any(r => r.Label == "The business's cash after"), Is.False, BusinessRules.TypeOf(sim, b).Id);
                if (card.LoanTaken > 0) loans++;
                if (card.LoanTaken > 0) Assert.That(card.Rows.Any(r => r.Label == "Its debts become your loan" && r.Value == ViewKit2.Context(sim).Fmt.Coins(card.LoanTaken)), Is.True, "what you take on is said");
            }
            Assert.That(loans, Is.GreaterThan(0), "no closing here left a debt");
        }

        // A11: a grant an inquiry holds for one close is no lasting shortfall either.
        [Test]
        public void GuardCountsAnInquirysHold()
        {
            Simulation sim = Situations.Bonds();
            long cash = sim.State.Treasury.Ledger.Cash; // spent: the district pays its grants again
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.OpeningEquity, cash), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, -cash));
            Assert.That(TownDebtRules.GrantsWait(sim), Is.False);
            long before = TreasuryRules.ShortBy(sim, 1_000_000_00);
            ElectionRules.State(sim).HoldNextGrant = true;
            Assert.That(TreasuryRules.ShortBy(sim, 1_000_000_00), Is.EqualTo(before));
        }

        // D4: a crew with no head is waiting, not working.
        [Test]
        public void ACrewWithNoHeadWaits()
        {
            Simulation sim = Situations.RiceMill();
            Business mill = sim.State.Businesses.Businesses.First(x => BusinessRules.TypeOf(sim, x).IsMillTrade);
            Assert.That(BusinessSheet.Build(ViewKit2.Context(sim), mill.Id).Lines.Single(l => l.Label == "Workers").Value, Does.Contain("working"));
            mill.Worker = WorkerKind.None;
            Assert.That(BusinessSheet.Build(ViewKit2.Context(sim), mill.Id).Lines.Single(l => l.Label == "Workers").Value, Does.EndWith(" waiting for a head miller"));
        }

        // B2: the flood card tells an embankment that is not there from one being built and one unpaid.
        [TestCase(DistrictBuildStatus.None, "tap the empty plot on the bank")]
        [TestCase(DistrictBuildStatus.Building, "still being built")]
        [TestCase(DistrictBuildStatus.Open, "its upkeep is unpaid")]
        public void FloodCardKnowsTheBank(DistrictBuildStatus status, string says)
        {
            Simulation sim = Situations.Flood();
            FloodRules.State(sim).Status = status;
            Assert.That(EventSheet.FloodCard(ViewKit2.Context(sim), new FloodStruck(0, 1, 6, 0, false, false)).Text, Does.Contain(says));
            Assert.That(EventSheet.FloodCard(ViewKit2.Context(sim), new FloodStruck(0, 1, 6, 0, false, true)).Text, Does.Contain("kept most of it away"));
        }
    }
}
