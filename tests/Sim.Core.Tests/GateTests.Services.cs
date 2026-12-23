using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-321's and US-322's balance and exploit checks (spec 043 §9, AC-17).</summary>
    public partial class GateTests
    {
        private static int ServiceSeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 8; } }

        // Sends word and offers until someone takes the job: with the town at work they come from outside, and one may decline.
        private static void HireGm(Simulation sim)
        {
            for (int hour = 0; hour < 2000 && sim.State.Businesses.Holding == null; hour++)
            {
                if (P(sim).PostAt(HiringRules.HoldingPlace) == null) Ok(sim, new PostJob(sim.State.Clock.SimTime, HiringRules.HoldingPlace, false));
                Applicant a = P(sim).ApplicantsFor(HiringRules.HoldingPlace).FirstOrDefault();
                if (a == null) sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
                else Ok(sim, new HireGeneralManager(sim.State.Clock.SimTime, a.Id, OfferLevel.High));
            }
            Assert.That(sim.State.Businesses.Holding, Is.Not.Null, "a general manager was found");
        }

        // A group of businesses under a general manager, four closes: what buying together saved against what they cost, at the last close.
        private static (double bought, double saved, double pay, int stars) Held(ulong seed, params string[] types)
        {
            Simulation sim = Uses.Town(seed);
            CashTo(sim, 50_000_000 * Coin);
            var list = new List<Business.Business>();
            foreach (string t in types) list.Add(t == "rice_oil_mill" ? RiceMill.Open(sim) : InvoiceTests.Found(sim, t, list.Select(b => b.TileId).ToArray()));
            HireGm(sim);
            foreach (Business.Business b in list) Ok(sim, new JoinHolding(sim.State.Clock.SimTime, b.Id));
            for (int close = 0; close < 4; close++)
            {
                sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                sim.State.Township.Events.Effects.Clear();
                CashTo(sim, 50_000_000 * Coin);
            }
            GrowthReconciles(sim);
            Holding h = sim.State.Businesses.Holding;
            return (list.Sum(b => b.HoldingPurchases) / (double)Coin, h.ReportSaved / (double)Coin, (h.Wage + h.ReportShare) / (double)Coin, HoldingRules.Stars(sim));
        }

        // A holding pays only for a group that buys a great deal (the owner's 1% to 3%, US-321): stalls never, a rice mill's group can.
        [TestCase(false, "veg_stall", "tea_stall")]
        [TestCase(false, "flour_mill", "bakery", "dairy", "sweet_shop")]
        [TestCase(true, "rice_oil_mill", "flour_mill", "bakery", "dairy")]
        public void HoldingTargets(bool pays, params string[] types)
        {
            var net = new List<double>();
            var lines = new System.Text.StringBuilder();
            for (int i = 0; i < ServiceSeeds; i++) // in turn: the test kit builds a town through static switches
            {
                var r = Held((ulong)(i + 1), types);
                net.Add(r.saved - r.pay);
                if (i < 3) lines.Append("bought " + r.bought.ToString("0") + " saved " + r.saved.ToString("0") + " pay " + r.pay.ToString("0") + " stars " + r.stars + "; ");
            }
            net.Sort();
            double median = net[net.Count / 2];
            TestContext.Out.WriteLine("HOLDING " + string.Join("+", types) + ": saved less pay, median " + median.ToString("0") + " over " + net.Count + " seeds; " + lines);
            if (pays) Assert.That(median, Is.GreaterThan(0), "a big buyer's group earns its manager");
            else Assert.That(median, Is.LessThan(0), "a small group does not");
        }

        // No money loop: leaving and rejoining every day saves no more than staying, and never more than the top rate of what was bought.
        [Test]
        public void HoldingChurn()
        {
            long Run(bool churn, out long bought)
            {
                Simulation sim = Uses.Town(5);
                CashTo(sim, 50_000_000 * Coin);
                Business.Business mill = InvoiceTests.Found(sim, "flour_mill"), bakery = InvoiceTests.Found(sim, "bakery", mill.TileId);
                HireGm(sim);
                Ok(sim, new JoinHolding(sim.State.Clock.SimTime, mill.Id));
                Ok(sim, new JoinHolding(sim.State.Clock.SimTime, bakery.Id));
                long end = TreasuryTests.NextClose(sim) + 3600;
                while (sim.State.Clock.SimTime < end)
                {
                    sim.AdvanceTo(Math.Min(end, sim.State.Clock.SimTime + 86_400));
                    if (!churn || sim.State.Clock.SimTime >= end) continue;
                    foreach (Business.Business b in new[] { mill, bakery })
                    {
                        Ok(sim, new LeaveHolding(sim.State.Clock.SimTime, b.Id));
                        Ok(sim, new JoinHolding(sim.State.Clock.SimTime, b.Id));
                    }
                }
                GrowthReconciles(sim);
                bought = mill.HoldingPurchases + bakery.HoldingPurchases;
                return mill.HoldingSaved + bakery.HoldingSaved;
            }
            long steady = Run(false, out long all), churned = Run(true, out long since);
            TestContext.Out.WriteLine("HOLDING churn: saved " + churned / Coin + " against " + steady / Coin + " steady");
            Assert.That(churned, Is.LessThanOrEqualTo(steady));
            Assert.That(steady, Is.LessThanOrEqualTo(Money.MulRate(all, Fixed.Parse("0.03")) + Coin));
            Assert.That(since, Is.LessThanOrEqualTo(all), "only what was bought since the last joining counts");
        }

        // Spec 043 §9: what a graduate earns above unskilled outside work repays the study within 10 seasons.
        [Test]
        public void ScholarshipPayback()
        {
            Simulation sim = Uses.Town();
            ScholarshipDefOf(sim, out var d);
            var c = new Citizen { Education = SecondarySchoolRules.Level };
            long outside = SchoolRules.WithPremium(sim, c, HouseholdRules.OutsideSeasonPay(sim));
            long Wage(string type) { return MarketRules.Indexed(sim, sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType(type)].Wage); }
            var wages = new[] { Math.Max(Wage("tuition"), MarketRules.Indexed(sim, d.TeacherFamilyPay)), ScholarshipRules.NurseWage(sim), Wage("construction_firm") + Money.MulRate(Wage("construction_firm"), d.EngineerWageBoost), Wage("private_clinic") };
            for (int s = 0; s < 4; s++)
            {
                long cost = ScholarshipRules.Cost(sim) * d.Seasons[s];
                double payback = cost / (double)(wages[s] - outside);
                TestContext.Out.WriteLine("SCHOLAR " + (ScholarSubject)s + ": costs " + cost / Coin + ", wage " + wages[s] / Coin + " against " + outside / Coin + " outside; the family's gain repays it in " + payback.ToString("0.0") + " seasons");
                Assert.That(payback, Is.InRange(0.0001, 10.0), ((ScholarSubject)s).ToString());
            }
        }

        private static void ScholarshipDefOf(Simulation sim, out Definitions.ScholarshipDef d) { d = sim.Config.Game.Scholarships; }

        // What you get back: an engineer's extra work covers the extra wage and the study within the bond, even at the lowest (outside) rate.
        [Test]
        public void ScholarshipEngineerRepaysWithinTheBond()
        {
            Simulation sim = Uses.Town();
            var d = sim.Config.Game.Scholarships;
            var firm = sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType("construction_firm")];
            long days = Money.MulRate(firm.Crew.Sizes[0].Capacity, d.MasonDaysBoost);
            long gain = MarketRules.Indexed(sim, firm.Firm.RateOutside * days) - Money.MulRate(MarketRules.Indexed(sim, firm.Wage), d.EngineerWageBoost);
            long cost = ScholarshipRules.Cost(sim) * d.Seasons[(int)ScholarSubject.Engineer];
            TestContext.Out.WriteLine("SCHOLAR engineer, small firm: " + gain / Coin + " a season on " + cost / Coin);
            Assert.That(gain * d.BondSeasons, Is.GreaterThanOrEqualTo(cost - 2 * Coin), "repaid within the bond");
        }

        // No money loop: a scholarship only spends; stopping brings nothing back.
        [Test]
        public void ScholarshipOnlySpends()
        {
            long Worth_(bool sponsor)
            {
                Simulation sim = Uses.Town(3);
                CashTo(sim, 5_000_000 * Coin);
                Household x = AddFamily(sim, 0, 45, 42, 17);
                x.Savings = 1_000_000 * Coin;
                sim.State.Citizens.Citizen(x.Members[2]).Education = SecondarySchoolRules.Level;
                ClinicState clinic = ClinicRules.State(sim);
                typeof(ClinicState).GetProperty("Status").GetSetMethod(true).Invoke(clinic, new object[] { ClinicStatus.Open });
                sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                if (sponsor)
                {
                    long id = sim.State.Citizens.ScholarOffers.Single();
                    Ok(sim, new SponsorStudent(sim.State.Clock.SimTime, id, ScholarSubject.Nurse));
                    Ok(sim, new StopScholarship(sim.State.Clock.SimTime, id));
                }
                sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                GrowthReconciles(sim);
                return Worth(sim);
            }
            long without = Worth_(false), with = Worth_(true);
            TestContext.Out.WriteLine("SCHOLAR stop: net worth " + (with - without) / Coin);
            Assert.That(with, Is.LessThan(without));
        }
    }
}
