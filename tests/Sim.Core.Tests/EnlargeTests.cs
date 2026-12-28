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
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-346 (spec 047 §3.5, AC-7, AC-8): public buildings enlarged where they stand.</summary>
    public class EnlargeTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static RejectReason Start(Simulation sim, string work) { return sim.Execute(new CommissionWorks(Now(sim), work)).Reason; }

        /// <summary>A Town with cash, a clinic, the hall, the playground, the recycling yard and both plants standing.</summary>
        private static Simulation Town(System.Func<string, string, string> edit = null, bool town = true)
        {
            Simulation sim = PoliceTests.Start(edit, town);
            foreach (int i in new[] { CivicDef.Hall, CivicDef.Playground }) CivicRules.Post(sim, i).Built = true;
            foreach (int u in new[] { UtilityDef.Grid, UtilityDef.Collection, UtilityDef.Recycling, UtilityDef.Treatment, UtilityDef.Sewage }) sim.State.Township.UtilitiesBuilt |= 1 << u;
            ClinicRules.State(sim).Status = ClinicStatus.Open;
            return sim;
        }

        private static void Finish(Simulation sim, int building)
        {
            for (int h = 0; h < 24 * 60 && EnlargeRules.Underway(sim, building); h++) sim.AdvanceTo(Now(sim) + Hour);
            Assert.That(EnlargeRules.Underway(sim, building), Is.False, RepairRules.Ids[building] + " is finished");
        }

        // AC-7: the content's steps, at the spec's prices, each doubling back to the building's upkeep and big repair.
        [TestCase("hall", 600, new[] { 1500, 2500 }, new[] { 84000.0, 93333.33 })]
        [TestCase("playground", 150, new[] { 400, 750 }, new[] { 23333.33, 32666.67 })]
        [TestCase("clinic", 400, new[] { 800 }, new[] { 33600.0 })]
        [TestCase("police", 800, new[] { 1500, 2500 }, new[] { 98000.0, 140000.0 })]
        [TestCase("recycling", 1000, new[] { 1500, 2500 }, new[] { 42000.0, 84000.0 })]
        [TestCase("secondary", 120, new[] { 240 }, new[] { 67200.0 })]
        [TestCase("treatment", 1500, new[] { 2500 }, new[] { 140000.0 })]
        [TestCase("sewage", 1500, new[] { 2500 }, new[] { 112000.0 })]
        public void Prices(string id, int built, int[] steps, double[] prices)
        {
            Simulation sim = Town();
            EnlargeBuildingDef b = EnlargeRules.Of(sim, RepairRules.Ids.ToList().IndexOf(id));
            Assert.That(b.Built, Is.EqualTo(built));
            Assert.That(b.Steps, Is.EqualTo(steps));
            for (int i = 0; i < steps.Length; i++)
            {
                TownWorkDef w = TreasuryRules.Def(sim).Works.Single(x => x.Id == b.Works[i]);
                Assert.That(w.Cost / 100.0, Is.EqualTo(prices[i]).Within(0.01), w.Id);
                BuildKindDef k = sim.Config.Game.Township.Construction.KindOfWork(w.Id);
                if (k == null) continue;
                ConstructionDef c = sim.Config.Game.Township.Construction;
                long parts = ConstructionRules.Value(c, 0, k.Bricks) + ConstructionRules.Value(c, 1, k.Cement) + ConstructionRules.Value(c, 2, k.Timber) + ConstructionRules.Value(c, 3, k.Steel) + k.MasonDays * c.MasonDay + k.Fittings;
                Assert.That(parts, Is.EqualTo(w.Cost), "materials, masons and fittings make up the price");
            }
        }

        [Test]
        public void Steps()
        {
            Simulation sim = Town();
            int hall = RepairRules.Hall;
            long upkeep = CivicRules.Upkeep(sim, CivicDef.Hall), one = Sim.Core.Market.MarketRules.Indexed(sim, 3000 * Coin);
            Assert.That(upkeep, Is.EqualTo(one));
            sim.AdvanceTo(TreasuryTests.NextClose(sim)); // its lines have joined the budget
            long budget = sim.State.Treasury.Budget[4];
            Assert.That(Start(sim, "community_hall_2"), Is.EqualTo(RejectReason.None));
            Assert.That(EnlargeRules.Underway(sim, hall), Is.True);
            Assert.That(CivicRules.Capacity(sim, CivicDef.Hall), Is.EqualTo(600), "it serves as many as before while it is enlarged");
            Assert.That(CivicRules.Built(sim, CivicDef.Hall), Is.True);
            Finish(sim, hall);
            Assert.That(CivicRules.Capacity(sim, CivicDef.Hall), Is.EqualTo(1500));
            Assert.That(sim.PendingEvents.OfType<BuildingEnlarged>().Single().Places, Is.EqualTo(1500));
            Assert.That((double)CivicRules.Upkeep(sim, CivicDef.Hall) / Sim.Core.Market.MarketRules.Indexed(sim, 3000 * Coin), Is.EqualTo(2.05).Within(0.0001), "1 + 0.70 × 900 ÷ 600");
            Assert.That((double)RepairRules.Whole(sim, hall) / CivicRules.Cost(sim, CivicDef.Hall), Is.EqualTo(2.05).Within(0.0001));
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Treasury.Works.Any(w => w.WorkId == "community_hall_2"), Is.True, "kept at cost and depreciated");

            Assert.That(Start(sim, "community_hall_3"), Is.EqualTo(RejectReason.None));
            Finish(sim, hall);
            Assert.That(CivicRules.Capacity(sim, CivicDef.Hall), Is.EqualTo(2500));
            Assert.That(EnlargeRules.Next(sim, hall), Is.Null, "its last size");
        }

        // AC-7: each building's own rules serve the new number, not only its page.
        [Test]
        public void EveryBuildingServesMore()
        {
            Simulation sim = Town();
            for (int i = 0; i < 2; i++) StationRules.State(sim, i).Status = DistrictBuildStatus.Open;
            SecondarySchoolRules.State(sim).Status = DistrictBuildStatus.Open;
            var serves = new (int Building, System.Func<int> Room)[]
            {
                (RepairRules.Hall, () => CivicRules.Capacity(sim, CivicDef.Hall)), (RepairRules.Playground, () => CivicRules.Capacity(sim, CivicDef.Playground)), (RepairRules.Clinic, () => ClinicRules.Capacity(sim)),
                (RepairRules.Police, () => StationRules.Capacity(sim, StationRules.Police)), (RepairRules.Secondary, () => SecondarySchoolRules.Capacity(sim)),
                (RepairRules.OfUtility(UtilityDef.Recycling), () => UtilityRules.Capacity(sim, UtilityDef.Recycling)), (RepairRules.OfUtility(UtilityDef.Treatment), () => UtilityRules.Capacity(sim, UtilityDef.Treatment)),
                (RepairRules.OfUtility(UtilityDef.Sewage), () => UtilityRules.Capacity(sim, UtilityDef.Sewage)),
            };
            Assert.That(serves.Select(x => x.Building), Is.EquivalentTo(EnlargeRules.Def(sim).Buildings.Select(b => b.Building)), "every one of them");
            foreach ((int building, System.Func<int> room) in serves)
            {
                EnlargeBuildingDef b = EnlargeRules.Of(sim, building);
                ElectionRules.State(sim).NextPoll = Now(sim) + 100 * 96 * Hour; // no code of conduct in the way
                int extra = room() - b.Built; // the clinic's nurses and your private clinic beside it
                Assert.That(Start(sim, b.Works[0]), Is.EqualTo(RejectReason.None), b.Works[0]);
                Finish(sim, building);
                Assert.That(room() - extra, Is.EqualTo(b.Steps[0]), RepairRules.Ids[building]);
            }
        }

        // The budget takes the upkeep's growth the hour the step is done, so a service that was fully paid stays so.
        [Test]
        public void BudgetFollows()
        {
            Simulation sim = Town();
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(sim.State.Treasury.Budget[4], Is.EqualTo(TreasuryRules.Needs(sim, 4)));
            Assert.That(Start(sim, "playground_2"), Is.EqualTo(RejectReason.None));
            while (EnlargeRules.Underway(sim, RepairRules.Playground) && sim.Period < 100) sim.AdvanceTo(Now(sim) + Hour);
            long before = sim.State.Treasury.Budget[4] - TreasuryRules.Needs(sim, 4);
            Assert.That(before, Is.EqualTo(0).Within(2), "still whole");
        }

        // The district's own builds take no materials from the town's day and are done after 96 hours; the clinic from the Township, from the town's money.
        [Test]
        public void DistrictBuilds()
        {
            Simulation sim = Town(town: false);
            long cash = sim.State.Treasury.Cash, t = Now(sim);
            Assert.That(ClinicRules.Places(sim), Is.EqualTo(400));
            Assert.That(Start(sim, "clinic_2"), Is.EqualTo(RejectReason.None), "from the Township");
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(Sim.Core.Market.MarketRules.Indexed(sim, 33_600 * Coin)));
            Assert.That(sim.State.Township.Projects, Is.Empty);
            sim.AdvanceTo(t + 95 * Hour);
            Assert.That(ClinicRules.Places(sim), Is.EqualTo(400));
            sim.AdvanceTo(t + 97 * Hour);
            Assert.That(ClinicRules.Places(sim), Is.EqualTo(800));
            Assert.That(Start(sim, "community_hall_2"), Is.EqualTo(RejectReason.EraLocked), "the rest from the Town");
        }

        [Test]
        public void Refused()
        {
            Simulation sim = Town();
            Assert.That(Start(sim, "police_station_2"), Is.EqualTo(RejectReason.BuildFirst));
            Assert.That(Start(sim, "community_hall_3"), Is.EqualTo(RejectReason.StepBefore));
            Assert.That(Start(sim, "community_hall_2"), Is.EqualTo(RejectReason.None));
            Assert.That(Start(sim, "community_hall_2"), Is.EqualTo(RejectReason.BeingEnlarged));
            Assert.That(Start(sim, "community_hall_3"), Is.EqualTo(RejectReason.StepBefore));
            Assert.That(Start(sim, "clinic_2"), Is.EqualTo(RejectReason.None));
            Assert.That(Start(sim, "clinic_2"), Is.EqualTo(RejectReason.BeingEnlarged));
            Finish(sim, RepairRules.Hall);
            Assert.That(TreasuryRules.CanCommission(sim, "community_hall_2"), Is.EqualTo(RejectReason.AlreadyBuilt));

            Simulation poor = Town();
            long all = poor.State.Treasury.Cash;
            poor.State.Treasury.Ledger.Post(Now(poor), poor.Period, "test", "test", new Posting(Account.GiftsFromFounder, all), new Posting(Account.Cash, -all));
            Assert.That(Start(poor, "water_treatment_2"), Is.EqualTo(RejectReason.InsufficientFunds));
        }

        // AC-8: a gift on the same tap, a loan, a bond with your lots, a tender and the regional grant, as for any work.
        [Test]
        public void PaidAsAWork()
        {
            Simulation gift = Town();
            gift.State.Ledger.Post(Now(gift), gift.Period, "test", "test", new Posting(Account.Cash, 500_000 * Coin), new Posting(Account.Sales, -500_000 * Coin));
            long mine = gift.State.Ledger.Cash;
            Assert.That(gift.Execute(new CommissionWorks(Now(gift), "community_hall_2", 50_000 * Coin)).Reason, Is.EqualTo(RejectReason.None));
            Assert.That(mine - gift.State.Ledger.Cash, Is.EqualTo(50_000 * Coin));

            Simulation loan = Town();
            BorrowingTests.Books(loan, 1_000_000);
            long cost = TreasuryRules.WorkCost(loan, "water_treatment_2"), borrow = cost / 2;
            CommandResult r = loan.Execute(new CommissionWorks(Now(loan), "water_treatment_2", 0, borrow, false, 16));
            Assert.That(r.Reason, Is.EqualTo(RejectReason.None), "a loan, as for any work of a lakh or more");
            Assert.That(loan.State.Treasury.Debts.Single().WorkId, Is.EqualTo("water_treatment_2"));

            Simulation grant = Town();
            ElectionRules.State(grant).GrantLeft = 30_000 * Coin;
            long expected = ElectionRules.GrantFor(grant, TreasuryRules.WorkCost(grant, "water_treatment_2")), before = grant.State.Treasury.Cash;
            Assert.That(expected, Is.GreaterThan(0));
            Assert.That(Start(grant, "water_treatment_2"), Is.EqualTo(RejectReason.None));
            Assert.That(before - grant.State.Treasury.Cash, Is.EqualTo(grant.State.Treasury.Works.Last().Cost - expected));

            Assert.That(TenderRules.KindOf(Town(), "community_hall_2"), Is.Not.Null, "a firm can bid for it");
            Assert.That(TenderRules.KindOf(Town(), "police_station_2"), Is.Null, "the district's own build has no tender");
        }

        // AC-8: a rival chair takes the next step of a building over 100% full, after the plan's own works.
        [Test]
        public void Rival()
        {
            Simulation sim = Town((name, json) => name == "township.json" ? json.Replace("\"reach\": 100000, \"capacity\": 600", "\"reach\": 100000, \"capacity\": 100") : json);
            Assume.That(CivicRules.Capacity(sim, CivicDef.Hall), Is.EqualTo(100));
            Assert.That(EnlargeRules.TooSmall(sim, RepairRules.Hall), Is.True);
            Assert.That(EnlargeRules.Crowded(sim).First(), Is.EqualTo(RepairRules.Hall));
            Assert.That(RivalRules.InPlan(sim, "community_hall_2"), Is.True);
            Assert.That(RivalRules.InPlan(sim, "sewage_plant_2"), Is.False, "it has room");
            Assert.That(RivalRules.NextItem(sim), Is.Not.EqualTo("community_hall_2"), "the plan's own works first");
            foreach (string id in sim.Config.Game.Elections.Plan) sim.State.Treasury.Works.Add(new WorkRecord { WorkId = id, Cost = 1, LifeSeasons = 100, At = Now(sim) });
            Assert.That(RivalRules.NextItem(sim), Is.EqualTo("community_hall_2"));
            ElectionRules.SetChair(sim, 1, 60);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(EnlargeRules.Underway(sim, RepairRules.Hall) || EnlargeRules.State(sim, RepairRules.Hall).Step > 0, Is.True, "started at the rival's close");
        }

        [Test]
        public void SavedAndCloned()
        {
            Simulation sim = Town();
            Start(sim, "clinic_2");
            Start(sim, "community_hall_2");
            Assert.That(sim.State.Clone(false).ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            LoadResult r = SaveTests.RoundTrip(sim);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(r.State.Township.Enlarged[RepairRules.Clinic].ReadyAt, Is.EqualTo(EnlargeRules.State(sim, RepairRules.Clinic).ReadyAt));
        }
    }
}
