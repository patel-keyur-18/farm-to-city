using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>The rival chair, opposition and the way back (spec 041 §3.5 to §3.7, US-310, ADR 0251; AC-6 to AC-8, AC-12).</summary>
    public class RivalTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static PoliticsState P(Simulation sim) { return sim.State.Township.Politics; }
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }
        private static long Day { get { return ClockDef.SecondsPerDay; } }
        private static long Season(Simulation sim) { return sim.Clock.SecondsPerSeason; }

        /// <summary>A Town an hour on, 20,00,000 in the treasury, and a plan of two works the town can start (the test fixture has no paved main road for the junction).</summary>
        internal static Simulation Town(string plan = "[\"watchman_post\", \"community_hall\"]")
        {
            Simulation sim = TownshipTests.Start(cohort: true, edit: (f, j) => f == "elections.json" ? j.Replace("[\"watchman_post\", \"highway_junction\", \"solar_park\", \"hospital\", \"college\"]", plan) : j);
            TownshipTests.Families(sim, 2);
            TreasuryTests.Township(sim);
            Ok(sim, new DebugNextEra());
            sim.DrainEvents();
            sim.AdvanceTo(Now(sim) + 3600);
            T(sim).Ledger.Post(Now(sim), sim.Period, "ledger.townGift", "test", new Posting(Account.Cash, 2_000_000 * Coin), new Posting(Account.GiftsFromFounder, -2_000_000 * Coin));
            return sim;
        }

        /// <summary>The same Town with a rival of this style in the chair, since now.</summary>
        internal static Simulation Opposed(int style, string plan = "[\"watchman_post\", \"community_hall\"]")
        {
            Simulation sim = Town(plan);
            ElectionRules.SetChair(sim, style, 40);
            sim.DrainEvents();
            return sim;
        }

        private static PollRecord Card(int jobs = 0, int house = 0, int business = 0, int fee = 0, int depts = 0, int approval = 50, int scandals = 0)
        {
            return new PollRecord { Jobs = jobs, House = house, Business = business, Fee = fee, Depts = depts, Approval = approval, Scandals = scandals };
        }

        // AC-6: the weakest line picks the rival: taxes, services or jobs, approval or scandals; a tie goes in that order.
        [Test]
        public void Chosen()
        {
            Simulation sim = Town();
            Assert.That(RivalRules.Choose(sim, Card(house: -3, business: -3, jobs: -5, depts: 5)), Is.EqualTo(0), "taxes −6 against services 0");
            Assert.That(RivalRules.Choose(sim, Card(house: -3, jobs: -5)), Is.EqualTo(1), "services −5 against taxes −3");
            Assert.That(RivalRules.Choose(sim, Card(house: -3, approval: 40)), Is.EqualTo(2), "approval 10 under the bar");
            Assert.That(RivalRules.Choose(sim, Card(scandals: -8)), Is.EqualTo(2), "scandals");
            Assert.That(RivalRules.Choose(sim, Card(house: -3, approval: 47)), Is.EqualTo(0), "a tie goes taxes first");
            Assert.That(RivalRules.Choose(sim, Card(jobs: -5, approval: 45)), Is.EqualTo(1), "a tie goes services before approval");
            Assert.That(RivalRules.Choose(sim, Card()), Is.EqualTo(0), "nothing wrong: taxes");
        }

        // A lost poll: the chair passes when the count is seen, not before; approval is 50, the council neutral, the rival named.
        [Test]
        public void LostPoll()
        {
            Simulation sim = Town();
            TownLifeState life = TownLifeRules.State(sim);
            life.Read = true;
            life.Approval = Fixed.FromInt(5);
            long poll = P(sim).NextPoll;
            sim.AdvanceTo(poll);
            PollRecord r = P(sim).Pending;
            Assert.That(r.Result, Is.EqualTo(PollResult.Lost));
            Assert.That(r.Rival, Is.InRange(0, 2));
            Assert.That(P(sim).Rival, Is.EqualTo(-1), "nothing applies until the count is seen");
            Ok(sim, new SeeCount(Now(sim)));
            Assert.That(P(sim).Rival, Is.EqualTo(r.Rival));
            Assert.That((P(sim).Mood, P(sim).OutSince), Is.EqualTo((CouncilMood.Neutral, Now(sim))));
            Assert.That(life.Approval, Is.EqualTo(Fixed.FromInt(50)), "approval resets to 50");
            ChairChanged e = sim.PendingEvents.OfType<ChairChanged>().Single();
            Assert.That((e.From, e.To), Is.EqualTo((-1, r.Rival)));
            Assert.That(ElectionRules.InOpposition(sim), Is.True);
        }

        // AC-6: each rival sets its taxes and policies within the rules at the first close, budgets at needs, keeps posts filled.
        [Test]
        public void Governs()
        {
            for (int style = 0; style < 3; style++)
            {
                Simulation sim = Town();
                if (style == 0) { Ok(sim, new EnactPolicy(Now(sim), PolicyId.Subsidy)); Ok(sim, new EnactPolicy(Now(sim), PolicyId.Grant)); }
                ElectionRules.SetChair(sim, style, 40);
                RivalChairDef r = sim.Config.Game.Elections.Rivals[style];
                sim.AdvanceTo(TreasuryTests.NextClose(sim));
                string who = r.Name;
                if (r.HasRates)
                {
                    Assert.That(TaxRules.Next(sim, TaxKind.House), Is.EqualTo(r.House), who);
                    Assert.That(TaxRules.Next(sim, TaxKind.Business), Is.EqualTo(r.Business), who);
                    Assert.That(TaxRules.Next(sim, TaxKind.Market), Is.EqualTo(r.Fee), who);
                }
                foreach (int p in r.EndPolicies) Assert.That(PolicyRules.Holds(PolicyRules.Of(sim, (PolicyId)p)), Is.False, who + " ends policy " + p);
                foreach (int p in r.AddPolicies.Where(x => x != 0)) Assert.That(PolicyRules.Holds(PolicyRules.Of(sim, (PolicyId)p)), Is.True, who + " adds policy " + p);
                Assert.That(T(sim).Ledger.Cash, Is.GreaterThanOrEqualTo(0));
                Assert.That(P(sim).Rival, Is.EqualTo(style));
                Assert.That(sim.PendingEvents.OfType<RivalActed>().Count(), Is.GreaterThanOrEqualTo(1), who);
                Assert.That(FestivalRules.DoneThisSeason(sim), Is.EqualTo(r.Festivals), who + (r.Festivals ? " holds a festival" : " holds none"));
                for (int post = 0; post < CivicDef.Count; post++) Assert.That(CivicRules.CanPost(sim, post), Is.Not.EqualTo(RejectReason.None), who + " keeps public post " + post + " filled or not postable");
            }
        }

        // The tax-cutter keeps a season's spending in hand; the builder keeps none: a poor treasury shows the difference.
        [Test]
        public void ReserveAndBorrowing()
        {
            Simulation poor = Opposed(0);
            TreasuryRules.State(poor).Ledger.Post(Now(poor), poor.Period, "test", "test", new Posting(Account.Cash, -(T(poor).Cash - 40_000 * Coin)), new Posting(Account.GiftsFromFounder, T(poor).Cash - 40_000 * Coin));
            T(poor).Reports.Add(new TreasuryReport { Outflows = 30_000 * Coin, Rows = new DepartmentRow[0], Balances = new List<KeyValuePair<Account, long>>() });
            Assert.That(RivalRules.Reserve(poor, poor.Config.Game.Elections.Rivals[0]), Is.EqualTo(30_000 * Coin), "one season of what the last close spent");
            Assert.That(RivalRules.Reserve(poor, poor.Config.Game.Elections.Rivals[1]), Is.EqualTo(0), "the builder keeps nothing");
            Assert.That(RivalRules.Reserve(poor, poor.Config.Game.Elections.Rivals[2]), Is.EqualTo(60_000 * Coin), "the populist two seasons");
            Assert.That(sim_Borrows(poor, 0), Is.False);
            Assert.That(sim_Borrows(poor, 1), Is.True);
            Assert.That(sim_Borrows(poor, 2), Is.False);
        }

        private static bool sim_Borrows(Simulation sim, int style) { return sim.Config.Game.Elections.Rivals[style].Borrows; }

        // AC-7: in opposition the chair's commands are refused with the holder's name; gifts, bonds and a festival you pay for are not.
        [Test]
        public void Powers()
        {
            Simulation sim = Opposed(0);
            long t = Now(sim);
            RejectReason Of(Command c) { return sim.Preview(c).Reason; }
            foreach (Command c in new Command[]
            {
                new SetBudget(t, 0, 1), new AcceptBudget(t), new SetTaxRate(t, TaxKind.House, Fixed.Zero), new UndoTaxRate(t, TaxKind.House), new EnactPolicy(t, PolicyId.Subsidy), new RepealPolicy(t, PolicyId.Subsidy),
                new CommissionWorks(t, "water_tower"), new CommissionWorks(t, "water_tower", 0, 100_000 * Coin, true, 8), new PaveRoad(t, 0, false), new RepairRoad(t, 0), new RepairBuilding(t, 0, false),
                new WidenTownPlan(t, "e1"), new NarrowTownPlan(t, "e1"), new PostCivicJob(t, 0), new DismissStaff(t, 0), new AnswerPetition(t, 1, 0), new ScheduleFestival(t, 0, 0, 1),
            })
                Assert.That(Of(c), Is.EqualTo(RejectReason.NotTheChair), c.GetType().Name);
            Assert.That(Of(new ScheduleFestival(t, 0, 1, 1)), Is.Not.EqualTo(RejectReason.NotTheChair), "a festival you pay for");
            Assert.That(Of(new GiveToTreasury(t, 10_000 * Coin)), Is.Not.EqualTo(RejectReason.NotTheChair), "a gift");
            Assert.That(Of(new RepairBuilding(t, 0, true)), Is.Not.EqualTo(RejectReason.NotTheChair), "a repair you give (spec 046)");
            Assert.That(Of(new SeeCount(t)), Is.EqualTo(RejectReason.NoCount));
            Assert.That(Of(new PetitionRoad(t)), Is.Not.EqualTo(RejectReason.NotTheChair), "a road petition you pay a share of");
            Ok(sim, new GiveToTreasury(t, 10_000 * Coin));
            ElectionRules.SetChair(sim, -1, 60);
            Assert.That(Of(new SetTaxRate(t, TaxKind.House, Fixed.Zero)), Is.Not.EqualTo(RejectReason.NotTheChair), "yours again");
        }

        // AC-7: the rival starts one plan item a game year from the treasury's cash; your share starts one at once and doesn't use his year.
        [Test]
        public void Plan()
        {
            Simulation sim = Opposed(1); // the builder keeps nothing in hand
            long S = Season(sim);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(RivalRules.Done(sim, "watchman_post"), Is.True, "the first item at the first close");
            long first = P(sim).LastStart;
            Assert.That(first, Is.GreaterThan(0));
            Assert.That(RivalRules.Done(sim, "community_hall"), Is.False);
            sim.AdvanceTo(Now(sim) + 3 * S);
            Assert.That(RivalRules.Done(sim, "community_hall"), Is.False, "not twice in a game year");
            sim.AdvanceTo(first + 4 * S);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(RivalRules.Done(sim, "community_hall"), Is.True, "the next, a year on");
        }

        // Spec 049 §3.8, AC-9: the City's three buildings end his published plan; he starts one a game year from the treasury's cash, or at once when you pay the share.
        [Test]
        public void City()
        {
            string[] city = { "solar_park", "hospital", "college" };
            Assert.That(ElectionRules.Def(SolarKit.Town()).Plan.Skip(2), Is.EqualTo(city));
            Simulation sim = Opposed(1, "[\"solar_park\", \"hospital\", \"college\"]");
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid | 1 << UtilityDef.Tower;
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(city.Select(id => RivalRules.Done(sim, id)), Is.EqualTo(new[] { true, false, false }), "he starts the first from the treasury's cash");
            Ok(sim, new PayPlanShare(Now(sim), "college"));
            Assert.That(CollegeRules.State(sim).Status, Is.EqualTo(DistrictBuildStatus.Building), "your share starts another at once");
            sim.AdvanceTo(P(sim).LastStart + 4 * Season(sim));
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(city.All(id => RivalRules.Done(sim, id)), Is.True, "and he the last, a year on");
        }

        // ADR 0358: a town without clean water or the grid isn't stuck under a rival: both go into his plan just before the solar park, he builds them one a year or your share starts them at once.
        [Test]
        public void City_WithoutWaterOrTheGrid()
        {
            Simulation sim = Opposed(1, "[\"watchman_post\", \"solar_park\", \"hospital\", \"college\"]");
            sim.State.Township.UtilitiesBuilt = 0;
            string[] Plan() { return RivalRules.Items(sim).Take(6).ToArray(); }
            Assert.That(Plan(), Is.EqualTo(new[] { "watchman_post", "water_tower", "grid_connection", "solar_park", "hospital", "college" }));
            Assert.That(sim.Execute(new PayPlanShare(Now(sim), "solar_park")).Reason, Is.EqualTo(RejectReason.NoGrid));
            Ok(sim, new PayPlanShare(Now(sim), "grid_connection"));
            Assert.That(UtilityRules.Built(sim, UtilityDef.Grid), Is.True, "connected the day it is paid");
            Assert.That(Plan(), Does.Not.Contain("grid_connection"), "it stands: no longer in the plan");
            Ok(sim, new PayPlanShare(Now(sim), "solar_park"));

            Simulation his = Opposed(1, "[\"solar_park\", \"hospital\", \"college\"]");
            his.State.Township.UtilitiesBuilt = 0;
            for (int i = 0; i < 6 * 4 && !RivalRules.Done(his, "solar_park"); i++) his.AdvanceTo(TreasuryTests.NextClose(his));
            Assert.That(new[] { "water_tower", "grid_connection", "solar_park" }.All(id => RivalRules.Done(his, id)), Is.True, "or he builds all three himself");

            Simulation has = Opposed(1, "[\"solar_park\", \"hospital\", \"college\"]");
            has.State.Township.UtilitiesBuilt = 1 << UtilityDef.Grid | 1 << UtilityDef.Treatment;
            Assert.That(RivalRules.Items(has).Take(3), Is.EqualTo(new[] { "solar_park", "hospital", "college" }), "a treatment plant is clean water too");
        }

        [Test]
        public void PayTheShare()
        {
            Simulation sim = Opposed(0, "[\"watchman_post\", \"community_hall\"]");
            long cost = TreasuryRules.WorkCost(sim, "watchman_post"), cash = sim.State.Ledger.Cash, town = T(sim).Cash;
            Assert.That(sim.Execute(new PayPlanShare(Now(sim), "water_tower")).Reason, Is.EqualTo(RejectReason.UnknownWork), "only plan items");
            Ok(sim, new PayPlanShare(Now(sim), "watchman_post"));
            Assert.That(RivalRules.Done(sim, "watchman_post"), Is.True, "it starts at once");
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash - cost), "your gift is the work's cost");
            Assert.That(T(sim).Cash, Is.EqualTo(town), "the treasury paid it with your gift: unchanged");
            Assert.That(P(sim).LastStart, Is.EqualTo(-1), "his start for the year is still his");
            Assert.That(sim.Execute(new PayPlanShare(Now(sim), "watchman_post")).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            Ok(sim, new PayPlanShare(Now(sim), "community_hall"));
            Assert.That(RivalRules.NextItem(sim), Is.Null, "the plan is built");
            ElectionRules.SetChair(sim, -1, 60);
            Assert.That(sim.Execute(new PayPlanShare(Now(sim), "watchman_post")).Reason, Is.EqualTo(RejectReason.NotActive), "only in opposition");
        }

        // AC-7: under the code of conduct paying a share waits too (no new works, paid or gifted).
        [Test]
        public void PayTheShareConduct()
        {
            Simulation sim = Opposed(0);
            sim.AdvanceTo(P(sim).NextPoll - Day);
            Assert.That(sim.Preview(new PayPlanShare(Now(sim), "watchman_post")).Reason, Is.EqualTo(RejectReason.CodeOfConduct));
        }

        // AC-13: a town that loses every poll still sees every plan work built, whoever holds the chair, with the treasury never below zero (the City is never blocked, ADR 0227).
        [Test]
        public void AlwaysLosing()
        {
            for (int style = 0; style < 3; style++)
            {
                Simulation sim = Town("[\"watchman_post\", \"highway_junction\"]");
                sim.State.Township.Road.Status = RoadStatus.Built;
                RoadWayRules.Mend(sim);
                ElectionRules.SetChair(sim, style, 40);
                for (int season = 0; season < 16; season++)
                {
                    sim.AdvanceTo(TreasuryTests.NextClose(sim));
                    Assert.That(T(sim).Ledger.Cash, Is.GreaterThanOrEqualTo(0));
                }
                string who = sim.Config.Game.Elections.Rivals[style].Name;
                Assert.That(RivalRules.Done(sim, "watchman_post"), Is.True, who + " builds the post");
                Assert.That(RivalRules.Done(sim, "highway_junction"), Is.True, who + " builds the junction");
                Assert.That(T(sim).Ledger.Reconcile(), Is.Null, who);
            }
        }

        // Review B1: a count nobody opened is applied at the next poll at the latest, so ignoring the bell never dodges a loss.
        [Test]
        public void UnseenCountApplied()
        {
            Simulation sim = Town();
            TownLifeState life = TownLifeRules.State(sim);
            life.Read = true;
            life.Approval = Fixed.FromInt(5);
            sim.AdvanceTo(P(sim).NextPoll);
            PollRecord first = P(sim).Pending;
            Assert.That(first.Result, Is.EqualTo(PollResult.Lost));
            Assert.That(P(sim).Rival, Is.EqualTo(-1), "unseen: nothing applied yet");
            sim.AdvanceTo(P(sim).NextPoll);
            Assert.That(P(sim).Last, Is.SameAs(first), "the first count was applied");
            Assert.That(P(sim).Pending.Chair, Is.EqualTo(first.Rival), "the second poll judges the rival the first one chose");
            Assert.That(P(sim).Rival, Is.EqualTo(first.Rival));
        }

        // Review minor 1: a motion is never filed in the season of a poll (the poll decides then).
        [Test]
        public void NoMotionInPollSeason()
        {
            Simulation sim = Opposed(0);
            PeopleRep(sim, 60);
            P(sim).OutSince = Now(sim) - 8 * Season(sim);
            P(sim).Shares.Clear(); P(sim).Shares.AddRange(new[] { 40, 41 });
            P(sim).NextPoll = Now(sim) + 2 * Season(sim);
            Assert.That(RivalRules.CanFile(sim), Is.EqualTo(RejectReason.None));
            P(sim).NextPoll = Now(sim) + Season(sim) - 1;
            Assert.That(RivalRules.CanFile(sim), Is.EqualTo(RejectReason.MotionNotDue));
        }

        // Review I3: the same without the injected 20 lakh: the treasury starts with 1,00,000 and lives on its own income and the district's grants. The tax-cutter and the builder build the post;
        // the populist spends her income on meals, subsidy and rent control; a plan item needs only its cost in cash for every rival (the reserve is for festivals, ADR 0253),
        // so all three styles build the post at once from a treasury that holds it; later items wait for cash or for you. *Pay the share* (`PayTheShare`) stays as the other way.
        [Test]
        public void AlwaysLosingOnItsOwnIncome()
        {
            for (int style = 0; style < 3; style++)
            {
                Simulation sim = Town("[\"watchman_post\", \"community_hall\"]");
                long excess = T(sim).Cash - 100_000 * Coin;
                T(sim).Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, -excess), new Posting(Account.GiftsFromFounder, excess));
                ElectionRules.SetChair(sim, style, 40);
                for (int season = 0; season < 24; season++)
                {
                    sim.AdvanceTo(TreasuryTests.NextClose(sim));
                    Assert.That(T(sim).Ledger.Cash, Is.GreaterThanOrEqualTo(0));
                }
                string who = sim.Config.Game.Elections.Rivals[style].Name;
                Assert.That(RivalRules.Done(sim, "watchman_post"), Is.True, who + " builds the post on the town's own income");
            }
        }

        // AC-8: at the poll the town judges the rival: your share = 100 − his + half your employer reputation above 50 + the swing; 50 or more and you have the chair, with the mood of your share.
        [Test]
        public void ReturnPoll()
        {
            Simulation sim = Opposed(0);
            sim.State.People.GetType().GetProperty("Reputation").GetSetMethod(true).Invoke(sim.State.People, new object[] { 62 });
            sim.AdvanceTo(P(sim).NextPoll);
            PollRecord r = P(sim).Pending;
            Assert.That(r.Chair, Is.EqualTo(0));
            Assert.That(r.Reputation, Is.EqualTo(6), "half of 12 above 50");
            Assert.That(r.Share, Is.EqualTo(Math.Max(0, Math.Min(100, 100 - r.RivalShare + 6 + r.Swing))));
            if (r.Result != PollResult.Lost)
            {
                Assert.That(r.Rival, Is.EqualTo(-1));
                Ok(sim, new SeeCount(Now(sim)));
                Assert.That(P(sim).Rival, Is.EqualTo(-1));
                Assert.That(P(sim).Mood, Is.EqualTo(r.Result == PollResult.Supportive ? CouncilMood.Supportive : r.Result == PollResult.Neutral ? CouncilMood.Neutral : CouncilMood.Hostile));
                Assert.That(P(sim).OutSince, Is.EqualTo(0));
            }
            else
            {
                Ok(sim, new SeeCount(Now(sim)));
                Assert.That(P(sim).Rival, Is.EqualTo(r.Rival), "the rival (chosen again from their own weakest line) stays");
            }
        }

        // The way back by a formula that can be forced both ways.
        [Test]
        public void ReturnPollBothWays()
        {
            foreach (bool win in new[] { true, false })
            {
                Simulation sim = Opposed(0);
                TownLifeState life = TownLifeRules.State(sim);
                life.Read = true;
                life.Approval = Fixed.FromInt(win ? 5 : 100); // the rival's own approval: low means he is judged badly
                sim.AdvanceTo(P(sim).NextPoll);
                PollRecord r = P(sim).Pending;
                Assert.That(r.Result == PollResult.Lost, Is.EqualTo(!win), "rival share " + r.RivalShare + ", yours " + r.Share);
                Ok(sim, new SeeCount(Now(sim)));
                Assert.That(P(sim).Rival == -1, Is.EqualTo(win));
            }
        }

        // AC-8: the motion: 8 seasons out, the rival's share under 45 at 2 closes in a row, your name as an employer 55 or more; you take the chair at the next close.
        [Test]
        public void Motion()
        {
            Simulation sim = Opposed(0);
            PeopleRep(sim, 60);
            Assert.That(sim.Execute(new FileMotion(Now(sim))).Reason, Is.EqualTo(RejectReason.MotionNotDue), "too soon");
            P(sim).OutSince = Now(sim) - 8 * Season(sim);
            Assert.That(RivalRules.SeasonsUntilMotion(sim), Is.EqualTo(0));
            Assert.That(sim.Execute(new FileMotion(Now(sim))).Reason, Is.EqualTo(RejectReason.MotionNotDue), "no shares read yet");
            P(sim).Shares.AddRange(new[] { 44, 46 });
            Assert.That(sim.Execute(new FileMotion(Now(sim))).Reason, Is.EqualTo(RejectReason.MotionNotDue), "one close under 45 is not two in a row");
            P(sim).Shares.Clear(); P(sim).Shares.AddRange(new[] { 50, 44, 41 });
            PeopleRep(sim, 54);
            Assert.That(sim.Execute(new FileMotion(Now(sim))).Reason, Is.EqualTo(RejectReason.MotionNotDue), "reputation 54");
            PeopleRep(sim, 55);
            Ok(sim, new FileMotion(Now(sim)));
            Assert.That(P(sim).Motion, Is.True);
            Assert.That(sim.Execute(new FileMotion(Now(sim))).Reason, Is.EqualTo(RejectReason.MotionNotDue), "once");
            Assert.That(P(sim).Rival, Is.EqualTo(0), "not before the close");
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(P(sim).Rival, Is.EqualTo(-1));
            Assert.That((P(sim).Mood, P(sim).Motion, P(sim).OutSince), Is.EqualTo((CouncilMood.Neutral, false, 0L)));
            Assert.That(sim.PendingEvents.OfType<ChairChanged>().Last().To, Is.EqualTo(-1));
            Assert.That(sim.PendingEvents.OfType<MotionCarried>().Single().Rival, Is.EqualTo(0), "the motion carried");
            Sim.Core.History.ChronicleEntry line = sim.State.Chronicle.Entries.Last(e => e.Kind == Sim.Core.Definitions.ChronicleKind.PollHeld);
            Assert.That((line.B, line.Id), Is.EqualTo((Sim.Core.History.ChronicleRules.MotionResult, "taxCutter")), "the Chronicle keeps it");
        }

        private static void PeopleRep(Simulation sim, int n)
        {
            sim.State.People.GetType().GetProperty("Reputation").GetSetMethod(true).Invoke(sim.State.People, new object[] { n });
        }

        // The rival's shares are kept at each close (the last two).
        [Test]
        public void SharesKept()
        {
            Simulation sim = Opposed(0);
            for (int i = 0; i < 3; i++) sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(P(sim).Shares.Count, Is.EqualTo(2), "the content's closes");
        }

        // A town in opposition saves, loads and replays to the same hash; an absence over a close changes nothing a stepped run wouldn't.
        [Test]
        public void SaveAndAway()
        {
            Simulation a = Opposed(2), b = Opposed(2);
            long target = TreasuryTests.NextClose(a) + 2 * Day;
            a.AdvanceTo(target);
            for (long t = Now(b) + 3600; t <= target; t += 3600) b.AdvanceTo(t);
            Assert.That(b.State.ComputeHash(), Is.EqualTo(a.State.ComputeHash()));
            LoadResult loaded = SaveCodec.Read(SaveCodec.Write(a.State, a.Config, TestSim.Wall0), a.Config);
            Assert.That(loaded.Error, Is.EqualTo(SaveError.None), loaded.Detail);
            Assert.That(loaded.State.ComputeHash(), Is.EqualTo(a.State.ComputeHash()));
            PoliticsState p = loaded.State.Township.Politics;
            Assert.That((p.Rival, p.OutSince), Is.EqualTo((2, P(a).OutSince)));
        }

        // Approval under a rival moves with happiness only: petitions neither add nor take.
        [Test]
        public void ApprovalUnderRival()
        {
            Simulation sim = Opposed(0);
            TownLifeState life = TownLifeRules.State(sim);
            life.Read = true;
            Assert.That(ElectionRules.InOpposition(sim), Is.True);
            long before = life.Approval.RoundToLong();
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(Math.Abs(life.Approval.RoundToLong() - before), Is.LessThanOrEqualTo(TownLifeRules.Def(sim).Petition.StepMax), "only the happiness step");
        }
    }
}
