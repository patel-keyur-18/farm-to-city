using System;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Maths;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    /// <summary>
    /// The Phase 0 gate checks on the live content (US-015, US-016, ADR 0034 §7). They fail the build when a rule or a
    /// content change opens a money loop or makes the start unfair. `dotnet run --project tools/Tools.Balancer -- gate`
    /// prints the same numbers.
    /// </summary>
    [Category("Balance")]
    public partial class GateTests
    {
        private static SimConfig Live() { return LiveWith(null); }

        private static SimConfig LiveWith(System.Func<string, string, string> edit)
        {
            return new SimConfig(TestContent.Clock(), TestContent.Weather(), game: TestContent.Game(edit));
        }

        /// <summary>The live content with the old village (30 households join at the Township's unlock, spec 023 §3.5), as a player has it.</summary>
        internal static SimConfig LiveTownship(System.Func<string, string, string> edit = null)
        {
            TestContent.WithCohort = true;
            try { return LiveWith(edit); }
            finally { TestContent.WithCohort = false; }
        }

        // Spec 020 AC-8: no new crop leads a season or is a dud; each has its niche (§3.4).
        [Test]
        public void CropLadder_BalanceRule()
        {
            Assert.That(Gate.CropLadderRule(Live()), Is.Empty);
            foreach (var n in Gate.CropLadderNiches(Live()))
            {
                TestContext.Out.WriteLine(n.Key + ": " + string.Join(", ", n.Value));
                Assert.That(n.Value, Is.Not.Empty, n.Key + " has a niche");
            }
        }

        // Spec 020 AC-9: the ladder bot about the competent bot, the diversifier no money loop.
        [Test]
        public void CropLadder_Bots()
        {
            var results = Gate.CropLadderBots(Live(), 100);
            foreach (Gate.StressResult s in results) TestContext.Out.WriteLine(s.Bot + " " + s.Ratio.ToString("0.000"));
            Assert.That(results[1].Ratio, Is.InRange(0.90, 1.20), "ladder");
            Assert.That(results[2].Ratio, Is.LessThanOrEqualTo(1.20), "diversifier");
        }

        // Spec 020 AC-20: maize in Spring and mustard in Winter, each alone and together.
        [Test]
        public void CropLadder_BestMix()
        {
            foreach (Gate.StressResult s in Gate.CropLadderBestMix(Live(), 60).Skip(1))
            {
                TestContext.Out.WriteLine(s.Bot + " " + s.Ratio.ToString("0.000"));
                Assert.That(s.Ratio, Is.LessThanOrEqualTo(1.20), s.Bot);
            }
        }

        // Spec 020 AC-10.
        [Test]
        public void CropLadder_NeverOverCap()
        {
            Assert.That(Gate.CropLadderOverCap(Live(), 100), Is.Zero);
        }

        // Spec 020 AC-21.
        [Test]
        public void CropLadder_ExactLedger()
        {
            Assert.That(Gate.CropLadderLedger(Live(), 16), Is.Empty);
        }

        // US-015: no command buys produce or sells inputs.
        [Test]
        public void MoneyLoops_Structural()
        {
            Assert.That(Gate.Structural(Live()), Is.Empty);
        }

        // US-015: command sequences at one instant never raise net worth.
        [Test]
        public void MoneyLoops_ZeroTime()
        {
            Assert.That(Gate.ZeroTimeLoops(Live(), 200, 5, out long worst), Is.Empty);
            Assert.That(worst, Is.LessThanOrEqualTo(0));
        }

        // US-015: the stress bots never beat the competent bot by more than 20% (ADR 0016's rule).
        [Test]
        public void MoneyLoops_StressBots()
        {
            foreach (Gate.StressResult s in Gate.Stress(Live(), 100).Skip(1))
                Assert.That(s.Ratio, Is.LessThanOrEqualTo(1.2), s.Bot);
            Gate.StressResult flip = Gate.Stress(Live(), 100, 16, new System.Func<Bot>[] { () => new LandFlipperBot() })[1];
            Assert.That(flip.Ratio, Is.LessThanOrEqualTo(1.2), "land-flipper over 4 years");
        }

        // US-016: the fresh start (and bounded creation) across 1,000 seeds.
        [Test]
        public void Viability_FreshStart()
        {
            Gate.FreshStartResult r = Gate.FreshStart(Live(), 1000);
            Assert.That(r.SpringProfitable, Is.GreaterThanOrEqualTo(990), "farm profit > 0 in the first Spring");
            Assert.That(r.LivingAlwaysPaid, Is.EqualTo(1000), "living costs paid at every close");
            Assert.That(r.OverCapSeeds, Is.EqualTo(0), "no season's output above its realistic cap");
        }

        // US-016: the broke founder recovers through day labour across 1,000 seeds.
        [Test]
        public void Viability_BrokeFounder()
        {
            Gate.BrokeResult r = Gate.Broke(LiveWith, 1000);
            Assert.That(r.BasicWithinOneSeason, Is.EqualTo(1000));
            Assert.That(r.SeasonOfCostsWithinTwo, Is.GreaterThanOrEqualTo(990));
        }

        // Spec 005 AC-36, ADR 0016, 0038: leverage and strategic default never beat the competent bot by more than 20%.
        [Test]
        public void Stress_Debt()
        {
            var debt = new System.Func<Bot>[] { () => new LeverageBot(), () => new StrategicDefaulterBot() };
            foreach (Gate.StressResult s in Gate.Stress(Live(), 100, 8, debt).Skip(1))
                Assert.That(s.Ratio, Is.LessThanOrEqualTo(1.2), s.Bot);
        }

        // Spec 006 AC-23, ADR 0039 §10: people stress bots stay within 1.20 × competent; the absentee (orders) at least 0.80 ×.
        [Test]
        public void PeopleStress()
        {
            var people = new System.Func<Bot>[] { () => new DayLabourSpammerBot(), () => new HandChurnerBot(), () => new LapseGamerBot(), () => new AbsenteeBot() };
            var results = Gate.Stress(Live(), 100, 8, people);
            foreach (Gate.StressResult s in results.Skip(1))
            {
                TestContext.Out.WriteLine(s.Bot + " " + s.Ratio.ToString("0.000"));
                if (s.Bot == "absentee") Assert.That(s.Ratio, Is.GreaterThanOrEqualTo(0.8), s.Bot);
                else Assert.That(s.Ratio, Is.LessThanOrEqualTo(1.2), s.Bot);
            }
        }

        // Spec 009 AC-15 (ADR 0045): the competent bot unlocks the Hamlet at a median of day 7 ± 2, on the sim's own rule.
        [Test]
        public void HamletPace()
        {
            var days = Gate.HamletDays(Live(), 100);
            var met = days.Where(d => !double.IsNaN(d)).OrderBy(d => d).ToList();
            TestContext.Out.WriteLine("unlocked in " + met.Count + " of 100; median day " + (met.Count == 0 ? "-" : met[met.Count / 2].ToString("0.0")));
            Assert.That(met.Count, Is.GreaterThanOrEqualTo(50), "unlocked in most seeds");
            double median = days.Select(d => double.IsNaN(d) ? double.MaxValue : d).OrderBy(d => d).ElementAt(50);
            Assert.That(median, Is.InRange(5.0, 9.0));
        }

        // Spec 012 §9 (US-203): a buffalo's and a cow's payback over a lactation cycle, all feed bought and home-grown.
        [Test]
        public void Dairy()
        {
            Dairy.Result b = Tools.Balancer.Dairy.Cycle(LiveWith, "buffalo"), c = Tools.Balancer.Dairy.Cycle(LiveWith, "cow");
            foreach (Dairy.Result r in new[] { b, c })
                TestContext.Out.WriteLine(r.Kind + ": net " + (r.NetPerDay / 100).ToString("0") + " a day, home-grown " + (r.HomeNetPerDay / 100).ToString("0")
                    + "; payback " + r.PaybackYears.ToString("0.00") + " years, home-grown " + r.HomePaybackYears.ToString("0.00") + "; milk " + r.Milk / 100 + ", feed " + r.Feed / 100 + ", vet " + r.Vet / 100);
            double acre = 120_000.0 / 7.2 * 100; // an owner-operated acre's net a season (ADR 0033: land pays back in 7.2 seasons at 1,20,000)
            TestContext.Out.WriteLine("buffalo a season vs an acre: " + (b.HomeNetPerDay * 4 / acre).ToString("0.00") + " (home-grown), " + (b.NetPerDay * 4 / acre).ToString("0.00") + " (bought)");
            Assert.That(b.PaybackYears, Is.InRange(2.0, 3.5), "buffalo, all feed bought");
            Assert.That(b.HomePaybackYears, Is.InRange(1.0, 2.0), "buffalo, home-grown green and straw");
            Assert.That(c.HomePaybackYears / b.HomePaybackYears, Is.InRange(0.70, 0.90), "a cow pays back 10–30% faster per coin");
            Assert.That(b.HomeNetPerDay * 4 / acre, Is.InRange(0.7, 1.5), "a buffalo nets about what an owner-operated acre does");
        }

        // Spec 012 §9 (US-203): the competent bot keeps buffalo after the Hamlet; the dairy stress bot (a full shed on the biggest loans,
        // all feed bought) stays within 1.20 × and is never foreclosed in most seeds.
        [Test]
        public void Dairy_Bots()
        {
            int herd = 0;
            foreach (int seasons in new[] { 8, 10, 12 })
            {
                Economy.RunBot(Live(), new FarmerBot(), seasons, 1, sim => herd = sim.State.Livestock.Animals.Count);
                TestContext.Out.WriteLine("competent bot's herd after " + seasons + " seasons: " + herd);
            }
            // US-114: with renewals at the current wage and raises paid when asked, the second buffalo comes at about 10 seasons, not 8.
            // US-240: family houses let for about 2,100 instead of 6,000, so the first buffalo comes after 8 seasons: the bot has one by 12 (3 years).
            Assert.That(herd, Is.GreaterThanOrEqualTo(1), "keeps buffalo");
            var r = Gate.Stress(Live(), 100, 8, new System.Func<Bot>[] { () => new DairyBot() });
            TestContext.Out.WriteLine("dairy-max " + r[1].Ratio.ToString("0.000") + " × competent (" + r[0].MedianNetWorth.ToString("N0") + ")");
            Assert.That(r[1].Ratio, Is.LessThanOrEqualTo(1.2));
        }

        // Spec 011 §9 (US-194): the truck rarely fills and the supermarket's orders stay a bonus.
        [Test]
        public void TruckAndOrders()
        {
            Gate.TradeResult r = Gate.Trade(Live(), 100);
            TestContext.Out.WriteLine("truck full " + r.FullShare.ToString("0.000") + " of " + r.TruckDays + " days; orders " + r.OrderShare.ToString("0.000") + " of sales");
            Assert.That(r.TruckDays, Is.GreaterThan(0));
            Assert.That(r.FullShare, Is.LessThan(0.1), "the truck fills under 1 day in 10");
            Assert.That(r.Supermarket, Is.GreaterThan(0), "the bot fills orders");
            Assert.That(r.OrderShare, Is.LessThan(0.2), "orders under 20% of sales");
        }

        // ---- US-098 (ADR 0045 §4): the Phase 1 health checks, thresholds set from the measured runs with a margin ----

        // ADR 0016's stress set: the cautious saver at most 1.20 × competent, random below competent (leverage is Stress_Debt).
        [Test]
        public void Phase1_StressBots()
        {
            var results = Gate.Stress(Live(), 100, 8, new System.Func<Bot>[] { () => new CautiousSaverBot(), () => new RandomBot() });
            foreach (Gate.StressResult s in results.Skip(1)) TestContext.Out.WriteLine(s.Bot + " " + s.Ratio.ToString("0.000"));
            Assert.That(results[1].Ratio, Is.LessThanOrEqualTo(1.2), "cautious saver");
            Assert.That(results[2].Ratio, Is.LessThan(1.0), "random");
        }

        // Never stuck: no cash, an empty store and no credit; farm profit above 0 within 2 seasons (measured: every seed by season 2).
        [Test]
        public void NeverStuck()
        {
            var first = Gate.NeverStuck(LiveWith, 1000);
            int within = first.Count(k => k >= 1 && k <= 2);
            TestContext.Out.WriteLine("profitable within 2 seasons: " + within + " of 1000");
            Assert.That(within, Is.GreaterThanOrEqualTo(950));
        }

        // Recoverable bankruptcy: after a foreclosure, farm profit within 2 seasons and the Hamlet's conditions again within
        // 3 game years (the GDD's window; measured: 1 season, and a median of 8 days). 360 seeds so at least 40 runs reach a
        // foreclosure to measure (ADR 0085: with dry soil drying slower the defaulter is foreclosed less often; ADR 0330: its cash
        // often pays the overdue loan first; a sample size, not a rule, as spec 020 §9 allows).
        [Test]
        public void RecoverableBankruptcy()
        {
            Gate.RecoveryResult r = Gate.Recovery(Live(), 360);
            int profit = r.SeasonsToProfit.Count(k => k >= 1 && k <= 2);
            int hamlet = r.DaysToHamlet.Count(d => !double.IsNaN(d) && d <= 48);
            TestContext.Out.WriteLine(r.Foreclosed + " foreclosed; profit within 2 seasons " + profit + "; Hamlet within 48 days " + hamlet);
            Assert.That(r.Foreclosed, Is.GreaterThanOrEqualTo(40), "the defaulter is foreclosed");
            Assert.That(profit, Is.GreaterThanOrEqualTo(r.Foreclosed * 95 / 100));
            Assert.That(hamlet, Is.GreaterThanOrEqualTo(r.Foreclosed * 90 / 100), "US-240: rents are lower, so the Hamlet's conditions take a little longer (59 of 63 within 48 days)");
        }

        // Exact ledgers: every Phase 1 bot closes every season reconciled to the coin.
        [Test]
        public void ExactLedger()
        {
            Assert.That(Gate.ExactLedger(Live(), 50), Is.Empty);
        }

        // Bounded prices: the 0.5–2× rail clamps under 0.1% of good-hours.
        [Test]
        public void BoundedPrices()
        {
            double share = Gate.RailShare(Live(), 100);
            TestContext.Out.WriteLine("rail share " + share.ToString("0.00000"));
            Assert.That(share, Is.LessThan(0.001));
        }

        // ADR 0034 §7: every mechanic is used by at least one bot. The debt bots really borrow, and the defaulter really defaults.
        [Test]
        public void DebtBots_UseCredit()
        {
            Gate.DebtActivity leverage = Gate.DebtBotActivity(Live(), () => new LeverageBot(), 50);
            Assert.That(leverage.BankLoans, Is.GreaterThan(0), "the leverage bot borrows from the bank");
            Gate.DebtActivity defaulter = Gate.DebtBotActivity(Live(), () => new StrategicDefaulterBot(), 50);
            // Every default ends with the founder's cash paying it or, without enough, a foreclosure (ADR 0330). Where the farm earns enough to pay on time, the defaulter repays instead (ADR 0051).
            Assert.That(defaulter.SeedsDefaulted, Is.GreaterThanOrEqualTo(25), "the strategic defaulter defaults on at least half the seeds");
            Assert.That(defaulter.DefaultedNotSettled, Is.Zero, "and no default is left standing");
            TestContext.Out.WriteLine("defaulter: " + defaulter.SeedsDefaulted + " of 50 defaulted, " + defaulter.SeedsForeclosed + " foreclosed, score " + defaulter.MedianScoreAtEnd);
            Assert.That(defaulter.SeedsForeclosed, Is.GreaterThanOrEqualTo(5), "some without the cash are foreclosed");
            Assert.That(defaulter.MedianScoreAtEnd, Is.LessThanOrEqualTo(400));
        }
    
        private static double Median(System.Collections.Generic.IEnumerable<double> v)
        {
            var o = v.OrderBy(x => double.IsNaN(x) ? double.MaxValue : x).ToList();
            return o[o.Count / 2];
        }

        // Spec 014 §9 (US-211, ADR 0071): after the Hamlet the competent bot builds family houses on the bank's home loan and has 5
        // households by the Village pacing (day 21, ADR 0028; measured day 15–20), 12–25 people (10–20, median 16), town happiness
        // 65–85 (a town of renters with outside work scores about 68 by §3.8 until businesses bring town jobs; measured 68–70),
        // under 1 in 10 households leaving a year (0), rent under 15% of income (9–14%). The cautious saver, which never borrows,
        // gets there by day 48 (measured 29–43). The random bot never reaches the Hamlet, so it isn't measured (ADR 0071).
        [Test]
        public void Town()
        {
            Gate.TownResult c = Gate.Town(Live(), () => new FarmerBot(), 20);
            Gate.TownResult s = Gate.Town(Live(), () => new CautiousSaverBot(), 20, 12);
            TestContext.Out.WriteLine("competent: 5 households day " + Median(c.Day5).ToString("0.0") + " (" + c.Day5.Min().ToString("0.0") + "–" + c.Day5.Max().ToString("0.0")
                + "); people at day 21 " + Median(c.People21.Select(x => (double)x)) + " (" + c.People21.Min() + "–" + c.People21.Max() + "); happiness " + Median(c.Happiness).ToString("0")
                + "; leaving a year " + c.LeavingPerYear.Max().ToString("0.00") + "; rent share " + Median(c.RentShare).ToString("0.000") + " (max " + c.RentShare.Max().ToString("0.000") + ")");
            TestContext.Out.WriteLine("cautious: 5 households day " + Median(s.Day5).ToString("0.0") + " (latest " + s.Day5.Max().ToString("0.0") + ")");
            Assert.That(c.HamletRuns, Is.EqualTo(20));
            Assert.That(c.Day5.Count(d => !double.IsNaN(d) && d <= 21), Is.GreaterThanOrEqualTo(18), "5 households by the Village pacing (day 21)");
            Assert.That(Median(c.People21.Select(x => (double)x)), Is.InRange(12, 25));
            Assert.That(Median(c.Happiness), Is.InRange(65, 85));
            Assert.That(c.LeavingPerYear.Max(), Is.LessThan(0.1));
            Assert.That(c.RentShare.Max(), Is.LessThan(0.15));
            Assert.That(s.Day5.Count(d => !double.IsNaN(d) && d <= 48), Is.GreaterThanOrEqualTo(18), "the cautious saver within 48 days");
        }

        internal static string Days(System.Collections.Generic.List<double> days) { return string.Join(" ", days.Select(d => double.IsNaN(d) ? "-" : d.ToString("0.0"))); }

        // Spec 018 §9, AC-9 (US-102, ADR 0097): the Village is reachable whatever order a player goes for its three (homes, a mill, the
        // school), with loans or saving, never stuck (every run within 24 seasons). Homes first (then the mill, then the school) is quickest:
        // the competent bot at a median of day 28–45 (was 28–40 until the rents fell, US-240), the cautious saver at 50–75 (was 50–64); any order within 50 with loans and 80 saving. 8 seeds each;
        // each condition's day is printed so a miss shows its cause.
        [Test]
        public void Village()
        {
            foreach (string order in new[] { "HMS", "HSM", "MHS", "MSH", "SHM", "SMH" })
                foreach (bool saver in new[] { false, true })
                {
                    Gate.VillageResult r = Gate.Village(Live(), () => new VillageBot(saver, order), 8, 24);
                    TestContext.Out.WriteLine(r.Bot + ": Village day " + Days(r.Village) + "; Hamlet " + Days(r.Hamlet) + "; 5 households " + Days(r.Households)
                        + "; a business's 2 profitable seasons " + Days(r.Business) + "; the school open " + Days(r.School) + "; literacy at the Village " + string.Join(" ", r.Literacy) + "%; happiness a season on "
                        + string.Join(" ", r.Happiness.Select(h => h.ToString("0"))));
                    Assert.That(r.Village.Count(double.IsNaN), Is.Zero, r.Bot + ": every run gets there");
                    double median = r.Village.OrderBy(d => d).ElementAt(r.Village.Count / 2);
                    if (order == "HMS") Assert.That(median, saver ? Is.InRange(50.0, 75.0) : Is.InRange(28.0, 45.0), r.Bot); // US-240, ADR 0110: lower rents moved the competent bot from 28–40 (measured 32) to 28–45 (41) and the saver from 50–64 (56) to 50–75 (69)
                    else Assert.That(median, Is.LessThanOrEqualTo(saver ? 80.0 : 50.0), r.Bot);
                    // ADR 0100: literacy at the unlock is the adults' 60% over everyone 7+ (the village never had a school): about 45% homes
                    // first, more when the school came first and pupils finished; happiness a season on, the school open, about 72 (ADR 0095 §6).
                    Assert.That(Median(r.Literacy.Select(x => (double)x)), Is.InRange(35.0, 65.0), r.Bot + ": literacy at the Village");
                    Assert.That(Median(r.Happiness), Is.InRange(70.0, 76.0), r.Bot + ": happiness a season on");
                }
        }

        // Spec 023 §9, AC-15 (US-100, ADR 0107 §5): the Township is reachable, never stuck: the competent bot and the cautious saver, 8 seeds each;
        // each goal's day is printed so a miss shows its cause.
        [Test]
        public void Township()
        {
            foreach (bool saver in new[] { false, true })
            {
                Gate.TownshipResult r = Gate.Township(LiveTownship(), () => new TownshipBot(saver), 16, 80);
                TestContext.Out.WriteLine(r.Bot + ": Township day " + Days(r.Township) + "; Village " + Days(r.Village) + "; 20 households " + Days(r.Households) + "; clinic " + Days(r.Clinic)
                    + "; road " + Days(r.Road) + "; businesses " + Days(r.Businesses) + "; literacy " + Days(r.Literacy) + "; households at unlock " + string.Join(" ", r.HouseholdsAtUnlock)
                    + "; treasury at unlock " + string.Join(" ", r.TreasuryAtUnlock.Select(c => c / Sim.Core.Finance.Money.Coin)) + "; broken " + r.Broken);
                for (int k = 0; k < Gate.HouseholdSteps.Length; k++) TestContext.Out.WriteLine(r.Bot + ": " + Gate.HouseholdSteps[k] + " households on day " + Days(r.DaysAt[k]));
                Assert.That(r.Township.Count(double.IsNaN), Is.Zero, r.Bot + ": every run gets there (the 15 households are the last goal)");
                double median = r.Township.OrderBy(d => d).ElementAt(r.Township.Count / 2);
                Assert.That(median, saver ? Is.InRange(115.0, 160.0) : Is.InRange(100.0, 150.0), r.Bot + ": the Township's day (ADR 0309: about 125 for a bot that borrows only what it can repay; 15 households are the last goal)");
                // Counted after the unlock's own close. A bot that borrowed for every house (seed 3 of 16 after US-147 moved the draws: 24 loans, 8 lakh owed, in arrears for weeks) can be
                // foreclosed in that very close, after the gate counted its 15 households, and lose some of them; so all but one of the runs must show 15, and none may be padded (TownshipExploits).
                Assert.That(r.HouseholdsAtUnlock.Count(n => n >= 15), Is.GreaterThanOrEqualTo(r.HouseholdsAtUnlock.Count - 1), r.Bot);
                Assert.That(r.Broken, Is.Zero, r.Bot + ": the treasury never goes below zero and its books reconcile");
            }
        }

        /// <summary>These buildings' sizes made more than any town needs; each must be in the file, once.</summary>
        private static string Room(string json, params string[] sizes)
        {
            foreach (string size in sizes)
            {
                var whole = new System.Text.RegularExpressions.Regex(System.Text.RegularExpressions.Regex.Escape(size) + "\\b"); // 150, not 1500
                Assert.That(whole.Matches(json).Count, Is.EqualTo(1), size);
                json = whole.Replace(json, size.Substring(0, size.LastIndexOf(' ')) + " 9000");
            }
            return json;
        }

        // Spec 043 §9 (US-314, ADR 0270) and spec 042 AC-12 (US-315): a town that builds the stations and the treatment and sewage plants pays their upkeeps, its
        // treasury stays sound and its river never turns foul once the sewage plant works (FTC_SEEDS, default 4; 200 at the sprint's end). Printed beside the same runs without.
        [Test]
        public void Services()
        {
            string env = System.Environment.GetEnvironmentVariable("FTC_SEEDS");
            int seeds = env == null ? 4 : int.Parse(env);
            var rows = new (bool Open, long Cash, long Unpaid, int Broken, double Happiness, double Approval, int River, int Foul, int Recovering)[seeds * 2];
            // Since US-345 a town with every service puts up big buildings and grows to about 1,000 people, where one without stays at about 470: its hall, playground and clinic are then
            // crowded, which costs 4 to 6 points and is not what is compared here. So nobody is short of room on either side; US-346's bot enlarges them, and then the live sizes come back.
            SimConfig config = LiveTownship((f, j) => f == "township.json" ? Room(j, "\"reach\": 100000, \"capacity\": 600", "\"reach\": 100000, \"capacity\": 150", "\"reach\": 2000, \"capacity\": 400") : j); // loaded once: a load flips a shared test flag, so never from the parallel loop
            Runs.Each(seeds * 2, k =>
            {
                bool stations = k % 2 == 0;
                int broken = 0, foul = 0, recovering = 0;
                long unpaid = 0, sewageSince = -1; // since the sewage plant was finished, or a flood last stopped it
                Simulation last = null;
                Economy.RunBot(config, new TownBot(false, stations), 90, (ulong)(k / 2 + 1), sim =>
                {
                    last = sim;
                    var tr = sim.State.Treasury;
                    if (tr == null || !tr.Opened) return;
                    if (tr.Cash < 0 || tr.Ledger.Reconcile() != null) broken++;
                    // The river moves 10 points a close (spec 042 §3.6), so it may read foul until it has had two closes to recover: after the plant is finished, or
                    // after a flood stops it (spec 043 §3.3). Past that it never may.
                    foreach (Sim.Core.Events.SimEvent e in sim.PendingEvents) if (e is Sim.Core.Events.FloodStruck && sewageSince >= 0) sewageSince = e.SimTime;
                    if (Sim.Core.Town.UtilityRules.Built(sim, Sim.Core.Definitions.UtilityDef.Sewage))
                    {
                        if (sewageSince < 0) sewageSince = sim.State.Clock.SimTime;
                        if (Sim.Core.Town.RiverRules.StateNow(sim) == Sim.Core.Town.RiverRules.Foul)
                        {
                            if (sim.State.Clock.SimTime - sewageSince >= 2 * sim.Clock.SecondsPerSeason + 2 * 86_400) foul++; else recovering++; // the two days a flood stops it, then two closes
                        }
                    }
                    foreach (Sim.Core.Events.SimEvent e in sim.PendingEvents)
                        // Not under a rival chair: the policies it adds are its own bills (ADR 0313), and a competent town can lose a later poll.
                        if (e is Sim.Core.Events.DepartmentUnpaid u && Sim.Core.Town.StationRules.IsOpen(sim, Sim.Core.Town.StationRules.Police) && !Sim.Core.Town.ElectionRules.InOpposition(sim)) unpaid += u.Amount;
                });
                bool open = Sim.Core.Town.StationRules.IsOpen(last, Sim.Core.Town.StationRules.Police) && Sim.Core.Town.StationRules.IsOpen(last, Sim.Core.Town.StationRules.Fire)
                    && Sim.Core.Town.UtilityRules.Built(last, Sim.Core.Definitions.UtilityDef.Treatment) && Sim.Core.Town.UtilityRules.Built(last, Sim.Core.Definitions.UtilityDef.Sewage);
                var life = Sim.Core.Town.TownLifeRules.State(last);
                rows[k] = (open, last.State.Treasury.Cash / 100, unpaid / 100, broken, Sim.Core.People.HappinessRules.Town(last).RoundToLong(), life.Approval.RoundToLong(), Sim.Core.Town.RiverRules.Known(last) ? Sim.Core.Town.RiverRules.State(last).Quality : 100, foul, recovering);
            });
            for (int k = 0; k < rows.Length; k++)
                TestContext.Out.WriteLine("seed " + (k / 2 + 1) + (k % 2 == 0 ? " with" : " without") + ": stations open " + rows[k].Open + ", treasury " + rows[k].Cash + ", unpaid " + rows[k].Unpaid
                    + ", happiness " + rows[k].Happiness + ", approval " + rows[k].Approval + ", river " + rows[k].River + (rows[k].Recovering > 0 ? ", foul for " + rows[k].Recovering + " hours while recovering" : ""));
            Assert.Multiple(() => // every breach at once: at 200 seeds a run takes 20 minutes
            {
                for (int k = 0; k < rows.Length; k += 2)
                {
                    string town = "seed " + (k / 2 + 1) + ": ";
                    Assert.That(rows[k].Foul, Is.Zero, town + "never foul with the sewage plant");
                    Assert.That(rows[k].Broken, Is.Zero, town + "the treasury never goes below zero and reconciles");
                    Assert.That(rows[k].Unpaid, Is.Zero, town + "no department goes unpaid with the stations open");
                    if (!rows[k].Open) continue; // it lost the chair or is still saving, so it is no town with stations: nothing to compare (counted below)
                    Assert.That(rows[k].Happiness, Is.GreaterThanOrEqualTo(rows[k + 1].Happiness - 3.0), town + "the size term does not push happiness down");
                    Assert.That(rows[k].Approval, Is.GreaterThanOrEqualTo(rows[k + 1].Approval - 10.0), town + "nor approval");
                }
                // Not every one: over 200 seeds two lose a poll and sit out of the chair, and one is still saving for its last plant when the 90 seasons end.
                Assert.That(Enumerable.Range(0, seeds).Count(i => rows[i * 2].Open), Is.GreaterThanOrEqualTo(seeds * 19 / 20), "both stations and both plants get built in at least 19 towns in 20");
            });
        }

        // Spec 036 §3.8, AC-17 (US-104, ADR 0267): the Town is reachable and never stuck, for the competent bot and the cautious saver (FTC_SEEDS, default 8; 200
        // at the sprint's end); the day each goal was met is printed. Pace: a median of about day 260 (ADR 0269).
        [Test]
        public void TownGate()
        {
            string env = System.Environment.GetEnvironmentVariable("FTC_SEEDS");
            int seeds = env == null ? 8 : int.Parse(env);
            foreach (bool saver in new[] { false, true })
            {
                Gate.TownUnlockResult r = Gate.TownUnlock(LiveTownship(), () => new TownBot(saver), seeds);
                double median = r.Town.OrderBy(d => d).ElementAt(r.Town.Count / 2);
                TestContext.Out.WriteLine(r.Bot + ": median Town day " + median.ToString("0") + "; Township day " + Days(r.Township) + "; Town " + Days(r.Town) + "; people " + Days(r.Population) + "; school " + Days(r.School) + "; jobs " + Days(r.Jobs) + "; surplus " + Days(r.Surplus)
                    + "; residents at the end " + string.Join(" ", r.Residents) + "; jobs held " + string.Join(" ", r.JobsHeld) + "; surplus run " + string.Join(" ", r.SurplusRun) + "; broken " + r.Broken);
                Assert.That(r.Broken, Is.Zero, r.Bot + ": the treasury never goes below zero and its books reconcile");
                Assert.That(r.Town.Count(double.IsNaN), Is.Zero, r.Bot + ": every run gets there");
                Assert.That(median, Is.InRange(230.0, 290.0), r.Bot + ": the Town's day");
            }
        }

        // US-263 item 8 (spec 022 §9, decided with the numbers): can a default Township carry each policy on its own? The Township bot enacts one policy as
        // soon as it can; the treasury never goes below zero, every book reconciles, and the median town ends two years on still holding cash, though a policy
        // may be paused at a close it can't pay (that is the rule, not a failure: a policy is paid in full or paused, ADR 0118). Printed: the treasury and the
        // lowest service, to read how much each policy costs the town.
        [Test]
        public void PolicyAffordability()
        {
            SimConfig config = LiveTownship();
            foreach (Sim.Core.Town.PolicyId policy in new[] { Sim.Core.Town.PolicyId.Meals, Sim.Core.Town.PolicyId.Subsidy, Sim.Core.Town.PolicyId.Grant, Sim.Core.Town.PolicyId.MinWage, Sim.Core.Town.PolicyId.RentControl })
            {
                Gate.TownshipResult r = Gate.Township(config, () => new TownshipBot(false) { Policy = policy }, 12, 80);
                var after = r.TreasuryAfter.OrderBy(c => c).ToList();
                TestContext.Out.WriteLine("POLICY " + policy + ": treasury two years on " + string.Join(" ", r.TreasuryAfter.Select(c => c / Sim.Core.Finance.Money.Coin)) + "; lowest service " + string.Join(" ", r.LowestService.Select(x => x.ToString("0.00"))) + "; broken " + r.Broken);
                Assert.That(r.Broken, Is.Zero, policy + ": never below zero, books reconcile");
                Assert.That(after[after.Count / 2], Is.GreaterThan(0), policy + ": the median town still holds cash two years on");
            }
        }

        // Spec 024 §9 (US-142, US-143, US-261): the land stress bots. The same Township bot that leases every idle parcel out, zones every idle bought
        // parcel for builders, or buys a serviced parcel a season and sells it slowly once its land value has risen a tenth, over 16 seeds to 60 seasons
        // (the Township about season 25, so about 35 seasons of it): none ends above 1.2 × the plain bot's net worth (ADR 0016's 20%), so land is never
        // the best use of money. Leasing's rent is 2.5% of land value against 5,800 an acre a season from a hired hand and 20,000 farmed by you
        // (`economy`: an acre costs 6.0 seasons of an owner-operated acre's net at land value 1.0).
        [Test]
        public void LandStress()
        {
            SimConfig config = LiveTownship();
            double Worth(TownshipBot.LandUse use)
            {
                var worth = new double[16];
                var extra = new int[16]; // parcels beyond the inherited six that the bot ended up owning or sold to builders: a stress bot that does nothing proves nothing
                Runs.Each(16, i =>
                {
                    var bot = new TownshipBot(false) { Land = use };
                    Economy.Run run = Economy.RunBot(config, bot, 60, (ulong)(i + 1), null);
                    worth[i] = (double)Sim.Core.Finance.Reporting.NetWorth(run.Sim).Total / 100.0 / ((double)run.Sim.State.Market.PriceIndex.Raw / 4294967296.0);
                    extra[i] = run.Sim.State.Land.Parcels.Count(p => p.Owned && !p.Protected) + run.Sim.State.Land.Parcels.Count(p => p.BuilderOwned);
                });
                TestContext.Out.WriteLine("LAND " + use + ": extra parcels owned or sold on, median " + extra.OrderBy(x => x).ElementAt(8) + ", most " + extra.Max());
                return worth.OrderBy(w => w).ElementAt(8);
            }
            double plain = Worth(TownshipBot.LandUse.None);
            TestContext.Out.WriteLine("LAND plain net worth median " + plain.ToString("0"));
            foreach (TownshipBot.LandUse use in new[] { TownshipBot.LandUse.Lease, TownshipBot.LandUse.Zone, TownshipBot.LandUse.Hold })
            {
                double w = Worth(use);
                TestContext.Out.WriteLine("LAND " + use + " net worth median " + w.ToString("0") + " = " + (w / plain).ToString("0.000") + " × plain");
                Assert.That(w, Is.LessThanOrEqualTo(plain * 1.2), use + ": land is never the best use of money (ADR 0016)");
            }
        }

        // Spec 027 AC-19 and spec 026 §9 (ADR 0141, 0127): the risk exploit bots. The Township bot that switches every policy on, accepts every forward contract
        // the trader offers, or holds every festival (the treasury paying, as soon as one can be) is no better on the median than the plain bot: insurance is
        // priced above its expected payout (loading 1.30), a contract sits 3% under the expected price, a festival costs more than the shops gain.
        // 16 seeds to 60 seasons, the net worth in today's coins; printed so a miss shows its size.
        [Test]
        public void RiskExploits()
        {
            SimConfig config = LiveTownship();
            double Worth(TownshipBot.RiskUse use)
            {
                var worth = new double[16];
                var payout = new double[16]; // claims received ÷ premiums paid (spec 027 §9: 0.7 to 0.95, measured for `eventPart`)
                Runs.Each(16, i =>
                {
                    var bot = new TownshipBot(false) { Risk = use };
                    var prem = new long[3]; var claim = new long[3]; // crop, property, business
                    Economy.Run run = Economy.RunBot(config, bot, 60, (ulong)(i + 1), sim =>
                    {
                        foreach (Sim.Core.Events.SimEvent e in sim.PendingEvents)
                        {
                            if (e is Sim.Core.Events.PremiumCharged pc && pc.Policy >= 0 && pc.Policy < 3) prem[pc.Policy] += pc.Amount;
                            if (e is Sim.Core.Events.ClaimPaid cp && cp.Policy >= 0 && cp.Policy < 3) claim[cp.Policy] += cp.Amount;
                        }
                    });
                    worth[i] = (double)Sim.Core.Finance.Reporting.NetWorth(run.Sim).Total / 100.0 / ((double)run.Sim.State.Market.PriceIndex.Raw / 4294967296.0);
                    var ins = run.Sim.State.Township?.Insurance;
                    payout[i] = ins == null || ins.PremiumsPaid <= 0 ? double.NaN : (double)ins.ClaimsReceived / ins.PremiumsPaid;
                    if (use == TownshipBot.RiskUse.Insure && i < 6) TestContext.Out.WriteLine("RISK seed " + (i + 1) + " premiums crop/property/business " + string.Join("/", prem.Select(x => (x / 100).ToString())) + " claims " + string.Join("/", claim.Select(x => (x / 100).ToString())));
                });
                if (use == TownshipBot.RiskUse.Insure) TestContext.Out.WriteLine("RISK insured: claims ÷ premiums by seed " + string.Join(" ", payout.Select(x => x.ToString("0.00"))));
                return worth.OrderBy(w => w).ElementAt(8);
            }
            double plain = Worth(TownshipBot.RiskUse.None);
            TestContext.Out.WriteLine("RISK plain net worth median " + plain.ToString("0"));
            foreach (TownshipBot.RiskUse use in new[] { TownshipBot.RiskUse.Insure, TownshipBot.RiskUse.Contracts, TownshipBot.RiskUse.Festivals })
            {
                double w = Worth(use);
                TestContext.Out.WriteLine("RISK " + use + " net worth median " + w.ToString("0") + " = " + (w / plain).ToString("0.000") + " × plain");
                Assert.That(w, Is.LessThanOrEqualTo(plain * 1.02), use + ": no better than the plain bot on the median (a 2% margin for the seeds' noise)");
            }
        }

        // Measures what insurance really pays (spec 027 §9: claims ÷ premiums should be 0.7 to 0.95 with the loading of 1.30): the insure-everything bot on 48 seeds to 60 seasons,
        // premiums and claims pooled per policy. Used to set the crop premium's parts and the two rates (ADR 0149); run with `--filter RiskClaimCost`.
        [Test, Explicit("measure")]
        public void RiskClaimCost()
        {
            SimConfig config = LiveTownship();
            const int Seeds = 48;
            var prem = new long[Seeds, 3]; var claim = new long[Seeds, 3];
            Runs.Each(Seeds, i =>
            {
                Economy.RunBot(config, new TownshipBot(false) { Risk = TownshipBot.RiskUse.Insure }, 60, (ulong)(i + 1), sim =>
                {
                    foreach (Sim.Core.Events.SimEvent e in sim.PendingEvents)
                    {
                        if (e is Sim.Core.Events.PremiumCharged pc && pc.Policy >= 0 && pc.Policy < 3) prem[i, pc.Policy] += pc.Amount;
                        if (e is Sim.Core.Events.ClaimPaid cp && cp.Policy >= 0 && cp.Policy < 3) claim[i, cp.Policy] += cp.Amount;
                    }
                });
            });
            string[] names = { "crop", "property", "business" };
            for (int p = 0; p < 3; p++)
            {
                long pr = 0, cl = 0; int withClaim = 0;
                for (int i = 0; i < Seeds; i++) { pr += prem[i, p]; cl += claim[i, p]; if (claim[i, p] > 0) withClaim++; }
                TestContext.Out.WriteLine("CLAIMCOST " + names[p] + ": premiums " + pr / 100 + ", claims " + cl / 100 + ", ratio " + (pr == 0 ? 0 : (double)cl / pr).ToString("0.000") + ", seeds with a claim " + withClaim + " of " + Seeds);
            }
        }

        // Spec 023 §3.8, §9, AC-10 (US-100): a Township left alone at default taxes with no civic building breaks even within two years: the treasury
        // takes in what it pays out in the second year (measured −5,000 to +54,000 a second year, owner-approved 2026-11-18 with the clerk's wage 20,000, the
        // doctor's allowance 20,000 and the clinic's upkeep 1,500), every service stays at 100%, the doctor is in post and the old village stays.
        // `FTC_SEEDS=200` is the 200-seed hands-off run of spec 023 §12.
        [Test]
        public void TownshipSolvent()
        {
            string env = System.Environment.GetEnvironmentVariable("FTC_SEEDS");
            Gate.TownshipResult r = Gate.Township(LiveTownship(), () => new TownshipBot(false), env == null ? 16 : int.Parse(env), 80);
            TestContext.Out.WriteLine("solvent: treasury at unlock " + string.Join(" ", r.TreasuryStart.Select(c => c / Sim.Core.Finance.Money.Coin)) + "; one year on " + string.Join(" ", r.TreasuryMid.Select(c => c / Sim.Core.Finance.Money.Coin)) + "; two years on " + string.Join(" ", r.TreasuryAfter.Select(c => c / Sim.Core.Finance.Money.Coin)) + "; second year's change " + string.Join(" ", r.TreasuryAfter.Select((c, i) => (c - r.TreasuryMid[i]) / Sim.Core.Finance.Money.Coin))
                + "; lowest service " + string.Join(" ", r.LowestService.Select(x => x.ToString("0.00"))) + "; doctor in post " + r.DoctorIn.Count(x => x) + " of " + r.DoctorIn.Count + (r.DoctorOut.Count == 0 ? "" : " (" + string.Join(", ", r.DoctorOut) + ")") + "; old village households left " + string.Join(" ", r.OldVillageLeft));
            Assert.That(r.Broken, Is.Zero, "never below zero, books reconcile");
            Assert.That(r.TreasuryAfter.Count, Is.GreaterThan(0));
            var change = r.TreasuryAfter.Select((c, i) => c - r.TreasuryMid[i]).OrderBy(c => c).ToList();
            Assert.That(change[change.Count / 2], Is.GreaterThanOrEqualTo(0), "the median town takes in what it pays out in its second year");
            Assert.That(change[0], Is.GreaterThanOrEqualTo(-10_000 * Sim.Core.Finance.Money.Coin), "and the worst loses a little against a cushion of 100,000 or more");
            Assert.That(r.LowestService.Min(), Is.GreaterThanOrEqualTo(0.85), "every service at least 85%: a left-alone town has no drains, which holds Health at 85% (ADR 0130); the others stay at 100%");
            Assert.That(r.DoctorIn.All(x => x), Is.True, "the doctor stays (or a new one is on his way)");
            Assert.That(r.OldVillageLeft.All(n => n == 0), Is.True, "so does the old village");
        }

        // Spec 023 AC-16 (US-100, ADR 0107 §11): the exploits of the gate. Padding: empty houses are not households. Churn: a business that closes takes its
        // profitable season out of the count. Adult-class loops: a class needs someone to teach and costs coins each time. Milking the treasury is
        // TaxGateTests.MilkTheTreasury; rate dodging and policy flipping are TaxGateTests.RateDodger and PolicyFlipper.
        [Test]
        public void TownshipExploits()
        {
            Simulation sim = TownshipTests.Start();
            int before = Sim.Core.Town.TownshipRules.Households(sim);
            for (int i = 0; i < 20; i++) sim.State.Land.Buildings.Add(new Sim.Core.Land.Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = 0 });
            Assert.That(Sim.Core.Town.TownshipRules.Households(sim), Is.EqualTo(before), "twenty empty houses are not twenty households");

            TownshipTests.Businesses(sim, 3);
            Assert.That(Sim.Core.Town.TownshipRules.Businesses(sim), Is.EqualTo(3));
            foreach (var b in sim.State.Businesses.Businesses) b.Status = Sim.Core.Business.BusinessStatus.Closed;
            Assert.That(Sim.Core.Town.TownshipRules.Businesses(sim), Is.EqualTo(0), "closing them takes them out: open ones only");

            long cash = sim.State.Ledger.Cash;
            Assert.That(sim.Execute(new Sim.Core.Commands.StartAdultClass(sim.State.Clock.SimTime)).Accepted, Is.False, "no school, no class");
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash), "and nothing spent");
        }

        [Test, Explicit("measure")]
        public void TownshipLevers()
        {
            var variants = new (string Name, string[] From, string[] To)[]
            {
                ("as is (24,000 / 24,000 / 1,500)", new string[0], new string[0]),
                ("clerk 20,000", new[] { "\"clerkWage\": 24000" }, new[] { "\"clerkWage\": 20000" }),
                ("doctor 20,000", new[] { "\"doctorAllowance\": 24000" }, new[] { "\"doctorAllowance\": 20000" }),
                ("clerk 20,000 + doctor 20,000", new[] { "\"clerkWage\": 24000", "\"doctorAllowance\": 24000" }, new[] { "\"clerkWage\": 20000", "\"doctorAllowance\": 20000" }),
                ("untied grant 110", new[] { "\"grantUntied\": 100" }, new[] { "\"grantUntied\": 110" }),
            };
            foreach (var v in variants)
            {
                Gate.TownshipResult r = Gate.Township(LiveTownship((f, j) => { if (f != "treasury.json") return j; for (int i = 0; i < v.From.Length; i++) { Assert.That(j, Does.Contain(v.From[i])); j = j.Replace(v.From[i], v.To[i]); } return j; }), () => new TownshipBot(false), 12, 70);
                TestContext.Out.WriteLine("LEVER " + v.Name + ": unlock " + string.Join(" ", r.TreasuryStart.Select(c => c / Sim.Core.Finance.Money.Coin)) + " | second year's change " + string.Join(" ", r.TreasuryAfter.Select((c, i) => (c - r.TreasuryMid[i]) / Sim.Core.Finance.Money.Coin))
                    + " | lowest service " + string.Join(" ", r.LowestService.Select(x => x.ToString("0.00"))) + " | doctor in " + r.DoctorIn.Count(x => x) + "/" + r.DoctorIn.Count);
            }
        }

        // Spec 015 §9 (ADR 0082): the competent bot paying fair wages keeps motivation at 1.0–1.1 and the farm's profit within 2% of Phase 1's
        // output; a bot hiring 10% low and refusing every HR event saves on wages but earns less, its hands gone within about 2 seasons; HR
        // events 0–2 a season for 3 workers.
        [Test]
        public void Hr()
        {
            const int Samples = 256; // spec 020 §9: the 2% limit sits on the noise at 16 seeds (2.46% against 1.77% at 256)
            Gate.HrResult phase1 = Gate.Hr(LiveWith(Gate.Phase1Output), () => new FarmerBot(), Samples);
            Gate.HrResult fair = Gate.Hr(Live(), () => new FarmerBot(), Samples);
            Gate.HrResult low = Gate.Hr(Live(), () => new LowPayBot(), Samples);
            foreach (Gate.HrResult r in new[] { phase1, fair, low })
                TestContext.Out.WriteLine(r.Bot + ": motivation " + Median(r.Motivation).ToString("0.000") + ", farm profit " + Median(r.FarmProfit).ToString("0") + ", wages "
                    + Median(r.Wages).ToString("0") + ", events a worker-season " + Median(r.EventsPerWorkerSeason).ToString("0.000") + ", hands " + r.Hands + ", left " + r.Quits
                    + " (stayed " + Median(r.SeasonsToQuit.DefaultIfEmpty()).ToString("0.0") + " seasons)");
            Assert.That(Median(fair.Motivation), Is.InRange(0.99, 1.1), "fair: motivation");
            Assert.That(Math.Abs(Median(fair.FarmProfit) / Median(phase1.FarmProfit) - 1), Is.LessThan(0.02), "fair: farm profit as Phase 1's output");
            Assert.That(Median(low.Wages), Is.LessThan(Median(fair.Wages) * 0.9), "low pay saves at least 10% of wages");
            // It saves wages but loses output and its hands: after wages it earns no more than the fair bot (US-240: the two sit within 0.1%, so "earns
            // less" became "no more, within 1%"); the lesson is that low pay doesn't pay, with hands leaving within about 2 seasons (below).
            Assert.That(Median(low.FarmProfit), Is.LessThan(Median(fair.FarmProfit) * 1.01), "and earns no more: the lesson holds");
            Assert.That(Median(low.SeasonsToQuit), Is.LessThanOrEqualTo(3.0), "its hands gone within about 2 seasons");
            Assert.That(Median(fair.EventsPerWorkerSeason) * 3, Is.InRange(0.0, 2.0), "0–2 events a season for 3 workers");
        }

        // Spec 016 §9 (US-119, ADR 0079): a bot founds the bakery (measured from the Hamlet: the Village gate is spec 018's) and runs it,
        // hired, by itself, and on a business loan, selling the shops' pav and rusk and the trader's rusk; never stuck, the overdraft
        // never permanent, and its season profit inside ADR 0079's targets.
        [Test]
        public void Bakery()
        {
            var config = LiveWith(Gate.BakeryInHamlet);
            var results = new[] { () => new BusinessBot(false, false, "bakery"), () => new BusinessBot(true, false, "bakery"), (Func<Bot>)(() => new BusinessBot(false, true, "bakery")) }
                .Select(make => Gate.Business(config, make, 16, "bakery", 16)).ToList();
            foreach (Gate.MillResult m in results)
                TestContext.Out.WriteLine(m.Bot + ": founded " + m.Founded + "/" + m.Seeds + ", profit a season " + string.Join(", ", m.Profit.OrderBy(x => x).Select(x => x.ToString("0")))
                    + "; payback " + string.Join(", ", m.Payback.OrderBy(x => x).Select(x => x.ToString("0.0"))) + "; overdrawn runs " + string.Join(",", m.OverdrawnRun)
                    + "; closed " + m.Closed + ", foreclosed " + m.Foreclosed + "; end cash " + string.Join(", ", m.EndCash.Select(c => (c / 100).ToString()))
                    + "; workers left " + m.WorkersLeft + ", hands left " + m.HandsLeft + "; HR answers " + string.Join(", ", m.Answers.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value)));
            foreach (Gate.MillResult m in results)
            {
                Assert.That(m.Founded, Is.EqualTo(m.Seeds), m.Bot + ": founded in every seed");
                Assert.That(m.EndCash.All(c => c > 0), Is.True, m.Bot + ": never stuck: every run plays on with cash");
                Assert.That(m.OverdrawnRun.Max(), Is.LessThanOrEqualTo(3), m.Bot + ": the overdraft never permanent");
            }
            Assert.That(results[0].Foreclosed + results[2].Foreclosed, Is.Zero, "hired, the farm keeps its founder");
            Assert.That(results[1].Foreclosed, Is.LessThanOrEqualTo(results[1].Seeds / 4), "run by you: foreclosed in at most a quarter of runs (the farm loses your hours)");
            double Mid(System.Collections.Generic.List<double> v) { return v.OrderBy(x => x).ElementAt(v.Count / 2); }
            Assert.That(Mid(results[0].Profit), Is.InRange(15_000, 25_000), "hired");
            Assert.That(Mid(results[0].Payback), Is.InRange(5.0, 8.0), "hired, payback");
            Assert.That(Mid(results[1].Profit), Is.InRange(45_000, 60_000), "run by you");
            Assert.That(Mid(results[1].Payback), Is.InRange(2.0, 3.0), "run by you, payback");
            Assert.That(Mid(results[2].Profit), Is.InRange(15_000, 25_000), "hired, on a business loan");
        }

        // Spec 016 §9 (US-216, ADR 0080): a bot founds the dairy (from the Hamlet: the Village gate is spec 018's) with a buffalo and a cow
        // and runs it, hired and by itself, on its own and neighbours' milk; never stuck, the overdraft never permanent, and its season
        // profit inside ADR 0080's targets. On your herd's milk alone it loses: a village dairy runs on the village's milk.
        [Test]
        public void DairyBusiness()
        {
            var config = LiveWith(Gate.DairyInHamlet);
            var results = new[] { () => new BusinessBot(false, false, "dairy"), () => new BusinessBot(true, false, "dairy"), (Func<Bot>)(() => new BusinessBot(false, false, "dairy") { OwnMilkOnly = true }) }
                .Select(make => Gate.Business(config, make, 64, "dairy", 16)).ToList(); // 64 seeds (spec 020 §9): at 16 the hired median moves by 1,000 either way
            foreach (Gate.MillResult m in results)
                TestContext.Out.WriteLine(m.Bot + ": founded " + m.Founded + "/" + m.Seeds + ", profit a season " + string.Join(", ", m.Profit.OrderBy(x => x).Select(x => x.ToString("0")))
                    + "; payback " + string.Join(", ", m.Payback.OrderBy(x => x).Select(x => x.ToString("0.0"))) + "; overdrawn runs " + string.Join(",", m.OverdrawnRun)
                    + "; closed " + m.Closed + ", foreclosed " + m.Foreclosed + "; end cash " + string.Join(", ", m.EndCash.Select(c => (c / 100).ToString()))
                    + "; workers left " + m.WorkersLeft + ", hands left " + m.HandsLeft + "; HR answers " + string.Join(", ", m.Answers.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value)));
            foreach (Gate.MillResult m in results)
            {
                Assert.That(m.Founded, Is.EqualTo(m.Seeds), m.Bot + ": founded in every seed");
                Assert.That(m.EndCash.All(c => c > 0), Is.True, m.Bot + ": never stuck: every run plays on with cash");
                Assert.That(m.OverdrawnRun.Max(), Is.LessThanOrEqualTo(3), m.Bot + ": the overdraft never permanent");
            }
            Assert.That(results[0].Foreclosed + results[2].Foreclosed, Is.Zero, "hired, the farm keeps its founder");
            // ADR 0082: with fair pay's cost in (raises paid, a refused hand leaving), at most 10 of 16 runs, and a hired payback of 5–10.
            Assert.That(results[1].Foreclosed, Is.LessThanOrEqualTo(results[1].Seeds * 10 / 16), "run by you, with a herd and 6 acres, the farm loses your hours (ADR 0080, 0082)");
            double Mid(System.Collections.Generic.List<double> v) { return v.OrderBy(x => x).ElementAt(v.Count / 2); }
            Assert.That(Mid(results[0].Profit), Is.InRange(10_000, 20_000), "hired");
            Assert.That(Mid(results[0].Payback), Is.InRange(5.0, 10.0), "hired, payback");
            Assert.That(Mid(results[1].Profit), Is.InRange(35_000, 50_000), "run by you");
            Assert.That(Mid(results[1].Payback), Is.InRange(2.0, 4.0), "run by you, payback");
            Assert.That(Mid(results[2].Profit), Is.LessThan(0), "on your own herd's milk alone it loses");
        }

        // Spec 017 §9 (ADR 0093, 0095 §1): a bot founds a shop on a free pitch (measured from the Hamlet: the Village gate is spec 018's) and
        // runs it hired; never stuck, never foreclosed. Each kind priced 10% above the usual earns no more than at the usual price, since a
        // newcomer sets up against rich prices (median, 8 seeds × 12 seasons); the tea stall and the sweet shop at the usual price inside their
        // targets. The bot puts out what its customers take (BusinessBot.Restock), as a sensible owner would.
        [Test]
        public void Shops()
        {
            var config = LiveWith(Gate.ShopsInHamlet);
            Fixed above = Fixed.Parse("1.1");
            var runs = new (string Type, int Quality, Fixed Price)[]
            {
                ("tea_stall", 1, Fixed.One), ("tea_stall", 1, above), ("sweet_shop", 1, Fixed.One), ("sweet_shop", 1, above), ("veg_stall", 1, Fixed.One), ("veg_stall", 1, above),
            };
            var results = runs.Select(x => Gate.Business(config, () => new BusinessBot(false, false, x.Type) { Quality = x.Quality, Price = x.Price }, 8, x.Type, 12)).ToList();
            foreach (Gate.MillResult m in results)
            {
                TestContext.Out.WriteLine(m.Bot + ": founded " + m.Founded + "/" + m.Seeds + ", profit a season " + string.Join(", ", m.Profit.OrderBy(x => x).Select(x => x.ToString("0")))
                    + "; closed " + m.Closed + ", foreclosed " + m.Foreclosed);
                Assert.That(m.Founded, Is.EqualTo(m.Seeds), m.Bot + ": founded in every seed");
                Assert.That(m.EndCash.All(c => c > 0), Is.True, m.Bot + ": never stuck");
                Assert.That(m.Foreclosed, Is.Zero, m.Bot + ": hired, the farm keeps its founder");
            }
            double Mid(System.Collections.Generic.List<double> v) { return v.OrderBy(x => x).ElementAt(v.Count / 2); }
            for (int i = 0; i < runs.Length; i += 2)
                Assert.That(Mid(results[i + 1].Profit), Is.LessThanOrEqualTo(Mid(results[i].Profit)), runs[i].Type + ": 10% above earns no more than the usual price (ADR 0095 §1)");
            Assert.That(Mid(results[0].Profit), Is.InRange(5_000, 12_000), "the tea stall at the usual price (ADR 0093's target; good chai 10% above is what ADR 0095 §1 stops)");
            Assert.That(Mid(results[2].Profit), Is.InRange(8_000, 15_000), "the sweet shop, hired");
        }

        // Spec 043 §3.8 (US-329): the tailor and the carpenter on a pitch, hired, at the usual price, earn 4,000 to 12,000 a season; never
        // stuck, never foreclosed. FTC_SEEDS for the 200-seed run at a sprint's end.
        [TestCase("tailor")]
        [TestCase("carpenter")]
        public void Bazaar(string type)
        {
            int seeds = int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 8;
            Gate.MillResult m = Gate.Business(LiveWith(Gate.BazaarInHamlet), () => new BusinessBot(false, false, type), seeds, type, 12);
            double median = m.Profit.OrderBy(x => x).ElementAt(m.Profit.Count / 2);
            TestContext.Out.WriteLine(m.Bot + ": founded " + m.Founded + "/" + m.Seeds + ", median profit a season " + median.ToString("0") + " (" + m.Profit.Min().ToString("0") + " to " + m.Profit.Max().ToString("0") + "); closed " + m.Closed + ", foreclosed " + m.Foreclosed);
            Assert.That(m.Founded, Is.EqualTo(m.Seeds), "founded in every seed");
            Assert.That(m.EndCash.All(c => c > 0), Is.True, "never stuck");
            Assert.That(m.Foreclosed, Is.Zero, "hired, the farm keeps its founder");
            Assert.That(median, Is.InRange(4_000, 12_000), "hired, at the usual price (spec 043 §3.8)");
        }

        // Spec 017 §9 (ADR 0095 §1): with no shop of yours nobody's prices are rich, so a newcomer comes only for a gap: 0–1 of each kind
        // in 12 seasons from the Hamlet (the Township's weeks).
        [Test]
        public void Newcomers_NoShops()
        {
            var config = LiveWith(Gate.ShopsInHamlet);
            var counts = new System.Collections.Concurrent.ConcurrentBag<int[]>();
            Runs.Each(8, i =>
            {
                var opened = new int[4];
                Economy.RunBot(config, new FarmerBot(), 12, (ulong)(i + 1), sim =>
                {
                    foreach (Sim.Core.Events.SimEvent e in sim.PendingEvents) if (e is Sim.Core.Events.RivalOpened o) opened[(int)o.Kind]++;
                });
                counts.Add(opened);
            });
            TestContext.Out.WriteLine("newcomers by kind (veg, chai, sweets): " + string.Join("; ", counts.Select(c => c[1] + "," + c[2] + "," + c[3])));
            Assert.That(counts.All(c => c.Max() <= 1), Is.True, "0–1 of each kind");
        }

        // Spec 016 §9 (US-117, ADR 0072): a bot founds the flour mill in the Hamlet and runs it, hired, by itself, and on a business loan;
        // never stuck, the overdraft never permanent, and its season profit inside ADR 0073's targets.
        // 24 seeds (8 until Sprint 51): over 96 a mill you run yourself is foreclosed in about one run in ten, so 8 runs cross "a quarter" by chance about one time in fifteen.
        private static int FlourMillSeeds { get { return int.TryParse(System.Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 24; } }

        [Test]
        public void Mill()
        {
            var results = new[] { () => new MillBot(false), () => new MillBot(true), (Func<Bot>)(() => new MillBot(false, true)) }.Select(make => Gate.Mill(Live(), make, FlourMillSeeds)).ToList();
            foreach (Gate.MillResult m in results)
                TestContext.Out.WriteLine(m.Bot + ": founded " + m.Founded + "/" + m.Seeds + ", profit a season " + string.Join(", ", m.Profit.OrderBy(x => x).Select(x => x.ToString("0")))
                    + "; payback " + string.Join(", ", m.Payback.OrderBy(x => x).Select(x => x.ToString("0.0"))) + "; overdrawn runs " + string.Join(",", m.OverdrawnRun)
                    + "; closed " + m.Closed + ", foreclosed " + m.Foreclosed + "; end cash " + string.Join(", ", m.EndCash.Select(c => (c / 100).ToString()))
                    + "; workers left " + m.WorkersLeft + ", hands left " + m.HandsLeft + "; HR answers " + string.Join(", ", m.Answers.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value)));
            foreach (Gate.MillResult m in results)
            {
                Assert.That(m.Founded, Is.EqualTo(m.Seeds), m.Bot + ": founded in every seed");
                Assert.That(m.EndCash.All(c => c > 0), Is.True, m.Bot + ": never stuck: every run plays on with cash");
                Assert.That(m.Foreclosed, Is.LessThanOrEqualTo(m.Seeds / 4), m.Bot + ": foreclosed in at most a quarter of runs (running it yourself costs the farm)");
                // A hired mill on a business loan earns 3,000 to 12,000 a season, so one seed in 8 sits overdrawn three seasons running (the run was 0 to 1 until US-147's new goods and parcels
            // moved every later random draw; the same bot is the same bot). Three seasons of 12 is not permanent: it clears on its own every time.
                // Over 96 seeds the longest was four seasons: nearly every run is within three, and none is overdrawn half its seasons.
                Assert.That(m.OverdrawnRun.Count(x => x > 3), Is.LessThanOrEqualTo(m.Seeds / 20), m.Bot + ": the overdraft clears within three seasons");
                Assert.That(m.OverdrawnRun.Max(), Is.LessThan(6), m.Bot + ": the overdraft never permanent");
            }
            // ADR 0073's targets, on the median run.
            double Mid(System.Collections.Generic.List<double> v) { return v.OrderBy(x => x).ElementAt(v.Count / 2); }
            Assert.That(Mid(results[0].Profit), Is.InRange(5_000, 10_000), "hired");
            Assert.That(Mid(results[1].Profit), Is.InRange(30_000, 40_000), "run by you");
            Assert.That(Mid(results[1].Payback), Is.InRange(3.0, 4.0), "run by you, payback");
            Assert.That(Mid(results[2].Profit), Is.InRange(5_000, 10_000), "hired, on a business loan");
        }
    }
}
