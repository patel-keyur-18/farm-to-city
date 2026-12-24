using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>The vote, poll day and the council's mood (spec 041 §3.1–§3.4, US-164, ADR 0249 and 0250).</summary>
    public class ElectionTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static PoliticsState P(Simulation sim) { return sim.State.Township.Politics; }
        private static long Day { get { return ClockDef.SecondsPerDay; } }

        /// <summary>A Town, an hour on, so the first poll's date is set.</summary>
        internal static Simulation Ready()
        {
            Simulation sim = Uses.Town();
            sim.AdvanceTo(Now(sim) + 3600);
            return sim;
        }

        // AC-3: the first poll is the first close at least a season after the Town forms, then every 20 seasons; the share is fixed at the close; nothing applies until the count is seen.
        [Test]
        public void Dates()
        {
            Simulation sim = Ready();
            long season = sim.Clock.SecondsPerSeason, formed = P(sim).TownFormedAt, first = P(sim).NextPoll;
            Assert.That(formed, Is.GreaterThan(0));
            Assert.That(first % season, Is.EqualTo(0));
            Assert.That(first, Is.GreaterThanOrEqualTo(formed + season));
            Assert.That(first, Is.LessThan(formed + 2 * season));
            Assert.That(P(sim).Pending, Is.Null);

            sim.AdvanceTo(first - 1);
            Assert.That(P(sim).Pending, Is.Null, "nothing before the close");
            sim.AdvanceTo(first);
            PollRecord r = P(sim).Pending;
            Assert.That(r, Is.Not.Null);
            Assert.That((P(sim).Polls, P(sim).NextPoll), Is.EqualTo((1, first + 20 * season)));
            Assert.That(r.Close, Is.EqualTo(first));
            Assert.That(r.Closes, Is.InRange(1, 2), "the closes since the Town: the one that fell inside its first season and the poll's own");
            Assert.That(P(sim).Mood, Is.EqualTo(CouncilMood.Neutral), "applies only when seen");
            Assert.That(sim.PendingEvents.OfType<VoteCounted>().Count(), Is.EqualTo(1));

            Ok(sim, new SeeCount(Now(sim)));
            Assert.That(P(sim).Pending, Is.Null);
            Assert.That(P(sim).Last.Share, Is.EqualTo(r.Share));
            Assert.That(sim.Execute(new SeeCount(Now(sim))).Reason, Is.EqualTo(RejectReason.NoCount));
            Sim.Core.History.ChronicleEntry line = sim.State.Chronicle.Entries.Single(e => e.Kind == ChronicleKind.PollHeld);
            Assert.That((line.A, line.B), Is.EqualTo(((long)r.Share, (long)r.Result)), "a Chronicle line for each count seen");
        }

        // AC-2: 49 loses the chair, 50 won (hostile), 55 neutral, 65 supportive.
        [Test]
        public void Bands()
        {
            ElectionDef d = Ready().Config.Game.Elections;
            Assert.That(new[] { 0, 49, 50, 54, 55, 64, 65, 100 }.Select(x => ElectionRules.Band(d, x)).ToArray(), Is.EqualTo(new[]
            {
                PollResult.Lost, PollResult.Lost, PollResult.Hostile, PollResult.Hostile, PollResult.Neutral, PollResult.Neutral, PollResult.Supportive, PollResult.Supportive,
            }));
        }

        // AC-1: share = approval + each card line + a swing within ±5, clamped; the same seed and poll give the same swing; the count fixes it.
        [Test]
        public void Swing()
        {
            Simulation a = Ready(), b = Ready();
            for (int poll = 0; poll < 40; poll++)
            {
                int s = ElectionRules.Swing(a, poll);
                Assert.That(s, Is.InRange(-5, 5));
                Assert.That(ElectionRules.Swing(b, poll), Is.EqualTo(s), "a reload draws the same");
            }
            Assert.That(Enumerable.Range(0, 200).Select(i => ElectionRules.Swing(a, i)).Distinct().Count(), Is.EqualTo(11), "every swing from −5 to +5 turns up");
            a.AdvanceTo(P(a).NextPoll);
            PollRecord r = P(a).Pending;
            Assert.That(r.Swing, Is.EqualTo(ElectionRules.Swing(b, 0)));
            Assert.That(r.Share, Is.EqualTo(System.Math.Max(0, System.Math.Min(100, r.Before + r.Swing))));
            Assert.That(ElectionRules.ShareOf(new PollRecord { Approval = 98, Jobs = 5, Depts = 5 }, 5), Is.EqualTo(100));
            Assert.That(ElectionRules.ShareOf(new PollRecord { Approval = 3, Jobs = -5, Depts = -5 }, -5), Is.EqualTo(0));
        }

        // AC-1: each card line from the closes since the Town: jobs, three taxes, the bonus, the departments.
        [Test]
        public void Card()
        {
            Simulation sim = Ready();
            ElectionDef d = sim.Config.Game.Elections;
            TaxDef tax = sim.Config.Game.Treasury.Taxes;
            var s = P(sim);
            s.History.Clear();
            void Closes(Fixed house, Fixed business, Fixed market, params int[] jobs)
            {
                s.History.Clear();
                foreach (int j in jobs) s.History.Add(new ClosePoint { House = house, Business = business, Market = market, JobsPercent = j });
            }

            Closes(tax.HouseRate, tax.BusinessRate, tax.MarketRate, 35, 35, 35, 35);
            PollRecord c = ElectionRules.Card(sim);
            Assert.That((c.Jobs, c.House, c.Business, c.Fee, c.Bonus), Is.EqualTo((5, 0, 0, 0, 0)), "35% and the usual rates");

            Closes(tax.HouseRate, tax.BusinessRate, tax.MarketRate, 20, 20, 19, 20);
            Assert.That(ElectionRules.Card(sim).Jobs, Is.EqualTo(-5), "average 19.75 floors to 19: under 20 costs 5");
            Closes(tax.HouseRate, tax.BusinessRate, tax.MarketRate, 20, 20, 20, 34);
            Assert.That(ElectionRules.Card(sim).Jobs, Is.EqualTo(0), "average 23.5: between the bars");
        }

        // Nobody of working age reads as no jobs line, not a perfect one; the approval before the first reading stands at its start.
        [Test]
        public void CardWithoutWorkers()
        {
            Simulation sim = Ready();
            var s = P(sim);
            s.History.Clear();
            s.History.Add(new ClosePoint { House = Fixed.Zero, Business = Fixed.Zero, Market = Fixed.Zero, JobsPercent = -1 });
            PollRecord c = ElectionRules.Card(sim);
            Assert.That((c.JobsPercent, c.Jobs), Is.EqualTo((-1, 0)), "nothing to read, no points");
            s.History.Add(new ClosePoint { House = Fixed.Zero, Business = Fixed.Zero, Market = Fixed.Zero, JobsPercent = 90 });
            c = ElectionRules.Card(sim);
            Assert.That((c.JobsPercent, c.Jobs), Is.EqualTo((90, 5)), "the closes with workers only");
            Assert.That(TownLifeRules.Known(sim), Is.False);
            Assert.That(c.Approval, Is.EqualTo(TownLifeRules.Def(sim).ApprovalStart), "before the first reading");
        }

        // The taxes: above the default on average costs 3 each; both under and no fee earns 3.
        [Test]
        public void CardTaxes()
        {
            // The fixtures zero the taxes; this town keeps the real defaults (1.6% and 10%).
            Simulation sim = TownshipTests.Start(cohort: true, edit: (f, j) => f == "treasury.json" ? j.Replace("\"rate\": 0.016", "\"rate\":0.016").Replace("\"rate\": 0.10", "\"rate\":0.10") : j);
            TownshipTests.Families(sim, 2);
            TreasuryTests.Township(sim);
            Ok(sim, new DebugNextEra());
            sim.AdvanceTo(Now(sim) + 3600);
            TaxDef tax = sim.Config.Game.Treasury.Taxes;
            var s = P(sim);
            Assert.That(tax.HouseRate, Is.EqualTo(Fixed.Parse("0.016")));
            Fixed up = tax.HouseRate + Fixed.Parse("0.01");
            s.History.Clear();
            s.History.Add(new ClosePoint { House = up, Business = tax.BusinessRate, Market = tax.MarketRate, JobsPercent = 80 });
            s.History.Add(new ClosePoint { House = tax.HouseRate, Business = tax.BusinessRate, Market = tax.MarketRate, JobsPercent = 80 });
            PollRecord c = ElectionRules.Card(sim);
            Assert.That(c.House, Is.EqualTo(-3), "one close above and one at the default averages above it");
            Assert.That((c.Business, c.Fee, c.Bonus), Is.EqualTo((0, 0, 0)));

            s.History.Clear();
            Fixed down = tax.HouseRate - Fixed.Parse("0.001");
            s.History.Add(new ClosePoint { House = down, Business = Fixed.Zero, Market = Fixed.Zero, JobsPercent = 80 });
            c = ElectionRules.Card(sim);
            Assert.That((c.House, c.Business, c.Fee, c.Bonus), Is.EqualTo((0, 0, 0, 3)), "both under and no fee");

            s.History[0].Market = Fixed.Parse("0.005");
            c = ElectionRules.Card(sim);
            Assert.That((c.Fee, c.Bonus), Is.EqualTo((-3, 0)), "a market fee above its default of none costs and spoils the bonus");
        }

        // The departments line reads the treasury's own reports of the same closes.
        [Test]
        public void CardDepartments()
        {
            Simulation sim = Ready();
            var s = P(sim);
            var reports = sim.State.Treasury.Reports;
            reports.Clear();
            s.History.Clear();
            DepartmentRow Row(long needs, long paid) { return new DepartmentRow { Needs = needs, Paid = paid }; }
            void Close(bool unpaid)
            {
                s.History.Add(new ClosePoint { House = Fixed.Zero, Business = Fixed.Zero, Market = Fixed.Zero, JobsPercent = 80 });
                reports.Add(new TreasuryReport { Rows = new[] { Row(100, 100), Row(100, unpaid ? 50 : 100) } });
            }

            Close(false); Close(false);
            Assert.That(ElectionRules.Card(sim).Depts, Is.EqualTo(5), "every department paid at every close");
            Close(true);
            Assert.That(ElectionRules.Card(sim).Depts, Is.EqualTo(0), "one close unpaid");
            Close(true);
            Assert.That(ElectionRules.Card(sim).Depts, Is.EqualTo(-5), "unpaid at two");
        }

        // AC-4: under the code of conduct the listed commands are refused and nothing else.
        [Test]
        public void Conduct()
        {
            Simulation sim = Ready();
            long poll = P(sim).NextPoll;
            sim.AdvanceTo(poll - Day - 1);
            Assert.That(ElectionRules.Conduct(sim), Is.False);
            Assert.That(sim.Execute(new SetTaxRate(Now(sim), TaxKind.House, Fixed.Zero)).Accepted, Is.True, "before it, a tax can change");
            sim.AdvanceTo(poll - Day);
            Assert.That(ElectionRules.Conduct(sim), Is.True);
            Assert.That(sim.PendingEvents.OfType<ConductStarted>().Count(), Is.EqualTo(1));
            RejectReason Of(Command c) { return sim.Preview(c).Reason; }
            long t = Now(sim);
            Assert.That(Of(new SetTaxRate(t, TaxKind.Business, Fixed.Zero)), Is.EqualTo(RejectReason.CodeOfConduct));
            Assert.That(Of(new UndoTaxRate(t, TaxKind.House)), Is.EqualTo(RejectReason.CodeOfConduct));
            Assert.That(Of(new EnactPolicy(t, PolicyId.Subsidy)), Is.EqualTo(RejectReason.CodeOfConduct));
            Assert.That(Of(new RepealPolicy(t, PolicyId.Subsidy)), Is.EqualTo(RejectReason.CodeOfConduct));
            Assert.That(Of(new CommissionWorks(t, "water_tower")), Is.EqualTo(RejectReason.CodeOfConduct));
            Assert.That(Of(new PaveRoad(t, 0, false)), Is.EqualTo(RejectReason.CodeOfConduct));
            Assert.That(Of(new RepairRoad(t, 0)), Is.EqualTo(RejectReason.CodeOfConduct));
            Assert.That(Of(new ScheduleFestival(t, 0, 0, 1)), Is.EqualTo(RejectReason.CodeOfConduct), "the treasury's festival waits");
            Assert.That(Of(new ScheduleFestival(t, 0, 1, 1)), Is.Not.EqualTo(RejectReason.CodeOfConduct), "your own gift to a festival doesn't");
            Assert.That(Of(new SeeCount(t)), Is.EqualTo(RejectReason.NoCount), "not refused by the code, only by its own rule");

            sim.AdvanceTo(poll);
            Assert.That(ElectionRules.Conduct(sim), Is.False, "the close ends it");
            Assert.That(Of(new SetTaxRate(Now(sim), TaxKind.Business, Fixed.Zero)), Is.Not.EqualTo(RejectReason.CodeOfConduct));
        }

        // AC-15 (owner, G20): poll day's morning to 13:00 is a holiday for everyone who works; the stalls stay open; a day's wages and rents aren't cut.
        [Test]
        public void VotingMorning()
        {
            Simulation sim = Ready();
            long poll = P(sim).NextPoll, pollDay = poll / Day - 1;
            BusinessTypeDef mill = Sim.Core.Business.BusinessRules.Defs(sim).Types.First(x => x.Kind == ShopKind.None);
            BusinessTypeDef stall = Sim.Core.Business.BusinessRules.Defs(sim).Types.First(x => x.Kind != ShopKind.None);
            sim.AdvanceTo(poll - Day + 3600 * 6);
            Assert.That(FestivalRules.Resting(sim), Is.True, "6:00 on poll day: nobody works");
            Assert.That(ElectionRules.IsPollDay(sim, pollDay), Is.True);
            Assert.That(FestivalRules.ClosedForFestival(sim, mill, Now(sim) - 3600), Is.True, "a mill makes nothing");
            Assert.That(FestivalRules.ClosedForFestival(sim, stall, Now(sim) - 3600), Is.False, "a stall stays open");
            Assert.That(FestivalRules.ClosedForFestival(sim, Sim.Core.Business.BusinessRules.Defs(sim).Types.First(x => x.IsHotel), Now(sim) - 3600), Is.False, "so does a hotel");
            sim.AdvanceTo(poll - Day + 3600 * 13);
            Assert.That(FestivalRules.Resting(sim), Is.True, "the pass at 13:00 covers 12:00 to 13:00");
            sim.AdvanceTo(poll - Day + 3600 * 14);
            Assert.That(FestivalRules.Resting(sim), Is.False, "from 13:00 work resumes");
            Assert.That(FestivalRules.ClosedForFestival(sim, mill, Now(sim) - 3600), Is.False);
            Assert.That(FestivalRules.ClosedForFestival(sim, mill, poll - Day + 3600 * 12), Is.True, "12:00 to 13:00 was a voting hour");
            Assert.That(FestivalRules.ClosedForFestival(sim, mill, poll - Day + 3600 * 13), Is.False);
            Assert.That(ElectionRules.PollDaySeconds(sim, poll - 2 * Day, poll), Is.EqualTo(Day), "a whole poll day, none of the day before");
            Assert.That(ElectionRules.PollDaySeconds(sim, poll - Day / 2, poll + Day), Is.EqualTo(Day / 2));
            sim.AdvanceTo(poll + Day);
            Assert.That(ElectionRules.IsPollDay(sim, pollDay), Is.True, "still known after the close");
            Assert.That(FestivalRules.Resting(sim), Is.False);
        }

        // AC-15: your own day labour earns half on poll day (the morning went to the vote).
        [Test]
        public void DayLabourHalf()
        {
            Simulation sim = Ready();
            sim.State.Farm.Founder.DayLabourShare = 50;
            long poll = P(sim).NextPoll, late = Day - 3600;
            Fixed Hours() { return sim.State.Farm.Founder.DayLabourHours; }
            sim.AdvanceTo(poll - 2 * Day + late);
            Fixed normal = Hours();
            sim.AdvanceTo(poll - Day + late);
            Fixed voting = Hours();
            Assert.That(normal, Is.GreaterThan(Fixed.Zero));
            Assert.That(System.Math.Abs((voting - normal.MulRatio(1, 2)).Raw), Is.LessThan(Fixed.Parse("0.001").Raw), "half a day's labour");
        }

        // AC-15 and AC-3: the same state whether the 72 hours over poll day pass in one jump or hour by hour.
        [Test]
        public void Away()
        {
            Simulation a = Ready(), b = Ready();
            long target = P(a).NextPoll + Day;
            a.AdvanceTo(target);
            for (long t = Now(b) + 3600; t <= target; t += 3600) b.AdvanceTo(t);
            Assert.That(b.State.ComputeHash(), Is.EqualTo(a.State.ComputeHash()));
            Assert.That(P(a).Pending, Is.Not.Null);
            Assert.That(P(a).Mood, Is.EqualTo(CouncilMood.Neutral), "nothing is applied while you are away");
        }

        // AC-5: each mood gives its slots, ceilings and grant; extra policies end; the grant pays a big work once and lapses.
        [Test]
        public void MoodGives()
        {
            Simulation sim = Ready();
            ElectionDef d = sim.Config.Game.Elections;
            Assert.That(ElectionRules.Slots(sim), Is.EqualTo(3), "neutral until the first count");
            P(sim).Mood = CouncilMood.Hostile; Assert.That(ElectionRules.Slots(sim), Is.EqualTo(2));
            P(sim).Mood = CouncilMood.Supportive; Assert.That(ElectionRules.Slots(sim), Is.EqualTo(4));
            P(sim).Mood = CouncilMood.Neutral;

            // Three policies enacted, then a hostile count: the newest ends.
            sim.State.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 50_000 * Coin), new Posting(Account.OpeningEquity, -50_000 * Coin));
            Ok(sim, new EnactPolicy(Now(sim), PolicyId.Subsidy));
            sim.AdvanceTo(Now(sim) + 3600);
            Ok(sim, new EnactPolicy(Now(sim), PolicyId.Grant));
            sim.AdvanceTo(Now(sim) + 3600);
            Ok(sim, new EnactPolicy(Now(sim), PolicyId.MinWage));
            Assert.That(PolicyRules.Used(sim), Is.EqualTo(3));
            P(sim).Pending = new PollRecord { Share = 52, Result = PollResult.Hostile, Close = Now(sim) };
            Ok(sim, new SeeCount(Now(sim)));
            Assert.That(P(sim).Mood, Is.EqualTo(CouncilMood.Hostile));
            Assert.That(PolicyRules.Used(sim), Is.EqualTo(3), "a season to choose: nothing ends at the count");
            Assert.That(sim.Execute(new EnactPolicy(Now(sim), PolicyId.RentControl)).Reason, Is.EqualTo(RejectReason.SlotsFull));
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(PolicyRules.Used(sim), Is.EqualTo(2), "at the close the newest ended");
            Assert.That(PolicyRules.Holds(PolicyRules.Of(sim, PolicyId.MinWage)), Is.False);
            Assert.That(PolicyRules.Holds(PolicyRules.Of(sim, PolicyId.Subsidy)), Is.True);
            Assert.That(sim.Execute(new EnactPolicy(Now(sim), PolicyId.RentControl)).Reason, Is.EqualTo(RejectReason.SlotsFull));
            Assert.That(TaxRules.Bound(sim, TaxKind.House), Is.EqualTo(d == null ? Fixed.Zero : sim.Config.Game.Treasury.Taxes.Ceiling(CouncilMood.Hostile, TaxKind.House)));
            Assert.That(P(sim).GrantLeft, Is.EqualTo(0));

            // A supportive count gives the grant.
            P(sim).Pending = new PollRecord { Share = 70, Result = PollResult.Supportive, Close = Now(sim) };
            Ok(sim, new SeeCount(Now(sim)));
            Assert.That(P(sim).Mood, Is.EqualTo(CouncilMood.Supportive));
            Assert.That(P(sim).GrantLeft, Is.EqualTo(Market.MarketRules.Indexed(sim, d.Grant)));
            Assert.That(ElectionRules.Slots(sim), Is.EqualTo(4));
        }

        // The grant pays a big work first, only that; borrowing is of what is left; the rest of it carries to the next work; the next poll takes what is left.
        [Test]
        public void GrantPays()
        {
            Simulation sim = Ready();
            sim.State.Township.Road.Status = RoadStatus.Built;
            RoadWayRules.Mend(sim);
            long grant = 150_000 * Coin;
            P(sim).Mood = CouncilMood.Supportive;
            P(sim).GrantLeft = grant;
            long small = Market.MarketRules.Indexed(sim, sim.Config.Game.Treasury.Borrowing.LoanMinWork);
            Assert.That(ElectionRules.GrantFor(sim, small - 1), Is.EqualTo(0), "under the loan's minimum, none");
            Assert.That(ElectionRules.GrantFor(sim, small), Is.EqualTo(small), "never more than the work costs");
            Assert.That(ElectionRules.GrantFor(sim, small * 4), Is.EqualTo(grant), "the whole grant when the work costs more");
            Assert.That(ElectionRules.GrantFor(sim, grant - 1), Is.LessThanOrEqualTo(grant - 1));
            P(sim).GrantLeft = 0;
            Assert.That(ElectionRules.GrantFor(sim, small * 10), Is.EqualTo(0));
        }

        // The grant is district money into the treasury before cash: a work costs the town its price less the grant; a work under the minimum gets none; what is left carries.
        [Test]
        public void GrantPaysAWork()
        {
            Simulation sim = Ready();
            TreasuryState t = sim.State.Treasury;
            t.Ledger.Post(Now(sim), sim.Period, "ledger.townGift", "test", new Posting(Account.Cash, 2_000_000 * Coin), new Posting(Account.GiftsFromFounder, -2_000_000 * Coin));
            P(sim).Mood = CouncilMood.Supportive;
            P(sim).GrantLeft = 150_000 * Coin;
            long cash = t.Cash;
            Ok(sim, new CommissionWorks(Now(sim), "community_hall"));
            Assert.That((cash - t.Cash, P(sim).GrantLeft), Is.EqualTo((t.Works.Last().Cost, 150_000 * Coin)), "under the loan's minimum: no grant");
            cash = t.Cash;
            sim.State.Township.Road.Status = RoadStatus.Built;
            Ok(sim, new CommissionWorks(Now(sim), "grid_connection"));
            Assert.That(cash - t.Cash, Is.EqualTo(t.Works.Last().Cost - 150_000 * Coin), "the town's own part: the cost less the 1,50,000 grant");
            Assert.That(P(sim).GrantLeft, Is.EqualTo(0));
            Assert.That(t.Ledger.Balance(Account.RegionalGrants), Is.EqualTo(-150_000 * Coin), "district money, never yours");
            Assert.That(t.Ledger.Reconcile(), Is.Null);
            WorksGrantPaid e = sim.PendingEvents.OfType<WorksGrantPaid>().Single();
            Assert.That((e.WorkId, e.Amount), Is.EqualTo(("grid_connection", 150_000 * Coin)));
            long yours = sim.State.Ledger.Cash;
            cash = t.Cash;
            Ok(sim, new CommissionWorks(Now(sim), "drains"));
            Assert.That((cash - t.Cash, sim.State.Ledger.Cash), Is.EqualTo((t.Works.Last().Cost, yours)), "the grant is spent; nothing flows to you");
        }

        // AC-12: a mid-term town (a count waiting, a mood, a grant, the history) saves, loads and hashes the same.
        [Test]
        public void SaveRoundTrip()
        {
            Simulation sim = Ready();
            sim.AdvanceTo(P(sim).NextPoll);
            P(sim).GrantLeft = 12_345;
            LoadResult loaded = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, TestSim.Wall0), sim.Config);
            Assert.That(loaded.Error, Is.EqualTo(SaveError.None), loaded.Detail);
            Assert.That(loaded.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            PoliticsState p = loaded.State.Township.Politics;
            Assert.That((p.Polls, p.NextPoll, p.GrantLeft, p.History.Count), Is.EqualTo((1, P(sim).NextPoll, 12_345L, P(sim).History.Count)));
            Assert.That(p.Pending.Share, Is.EqualTo(P(sim).Pending.Share));
            Ok(sim, new SeeCount(Now(sim)));
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, TestSim.Wall0), sim.Config).State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }

        // A town that never reaches the Town has no poll and hashes as before.
        [Test]
        public void NoTownNoPoll()
        {
            Simulation sim = Uses.Township();
            sim.AdvanceTo(Now(sim) + 3 * sim.Clock.SecondsPerSeason);
            Assert.That(P(sim).IsDefault, Is.True);
            Assert.That(ElectionRules.On(sim), Is.False);
            Assert.That(ElectionRules.Slots(sim), Is.EqualTo(3));
        }
    }

    /// <summary>Jobs in town (spec 036 §3.7, AC-14; built with US-164, ADR 0249).</summary>
    public class JobsInTownTests
    {
        // Town jobs over adults of working age: a hand, a business worker and the doctor are jobs; children, elders and pupils are not in the force; outside work isn't a job.
        [Test]
        public void Counts()
        {
            Simulation sim = Uses.Town();
            JobsCount none = JobsInTownRules.Count(sim);
            Assert.That(none.Force, Is.GreaterThan(0));
            Assert.That(none.Jobs, Is.EqualTo(none.Hands + none.Business + none.Fields + none.Doctor));

            var adults = sim.State.Citizens.Households.SelectMany(h => h.Members.Select(id => sim.State.Citizens.Citizen(id)))
                .Where(c => !HouseholdRules.IsChild(sim, c) && !HouseholdRules.IsElder(sim, c) && !SchoolRules.IsPupil(sim, c)).ToList();
            Assert.That(none.Force - (sim.State.Citizens.Family?.Members.Count ?? 0), Is.LessThanOrEqualTo(adults.Count));
            Citizen a = adults.First(c => c.Job != CitizenJob.Hand && c.Job != CitizenJob.Business);
            a.Job = CitizenJob.Hand;
            JobsCount one = JobsInTownRules.Count(sim);
            Assert.That((one.Hands, one.Force), Is.EqualTo((none.Hands + 1, none.Force)));
            a.Job = CitizenJob.Business;
            one = JobsInTownRules.Count(sim);
            Assert.That((one.Business, one.Hands, one.Force), Is.EqualTo((none.Business + 1, none.Hands, none.Force)));
            Assert.That(one.Percent, Is.EqualTo(one.Jobs * 100 / one.Force), "rounded down");
            a.Job = CitizenJob.None;
            Assert.That(JobsInTownRules.Count(sim).Jobs, Is.EqualTo(none.Jobs - (none.Hands + none.Business + none.Fields + none.Doctor - none.Jobs)), "outside work and nothing are not jobs");
        }

        // Nobody of working age: the rate reads 100 (nothing to look for).
        [Test]
        public void NoForce()
        {
            Assert.That(new JobsCount().Percent, Is.EqualTo(100));
            Assert.That(new JobsCount { Hands = 3, Force = 12 }.Percent, Is.EqualTo(25));
            Assert.That(new JobsCount { Hands = 1, Force = 3 }.Percent, Is.EqualTo(33));
        }
    }
}
