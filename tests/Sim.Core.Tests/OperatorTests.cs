using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Equipment;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-326, spec 044, ADR 0299: who works the plough and the tractor.</summary>
    public class OperatorTests
    {
        private static int Kind(Simulation sim, string id) { return sim.Config.Game.Equipment.IndexOf(id); }

        private static Machine Of(Simulation sim, string id) { return EquipmentRules.OfKind(sim, Kind(sim, id)); }

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        /// <summary>A Village farm at the start of a season with a bought tractor nobody works yet.</summary>
        internal static Simulation Farm()
        {
            Simulation sim = EquipmentTests.WithSheds();
            EquipmentTests.Era(sim, "village");
            EquipmentTests.Give(sim, 1_00_00_000);
            Ok(sim, new BuyMachine(Now(sim), "tractor"));
            sim.AdvanceTo(Market.GodownRules.SeasonEnd(sim) + 2 * Hour);
            return sim;
        }

        internal static void Drive(Simulation sim, string id = "tractor") { Ok(sim, new SetMachineOperator(Now(sim), Of(sim, id).Id, OperatorKind.Founder)); }

        internal static void Give(Simulation sim, Hand h, string id = "tractor") { Ok(sim, new SetMachineOperator(Now(sim), Of(sim, id).Id, OperatorKind.Hand, h.Id)); }

        /// <summary>Sows radish on <paramref name="n"/> of your fields, from the machine's first.</summary>
        internal static void Sown(Simulation sim, int n)
        {
            foreach (int t in EquipmentRules.Fields(sim).Where(t => sim.State.Farm.Crops.All(c => c.TileId != t)).Take(n).ToList())
                Ok(sim, new Sow(Now(sim), t, "radish", SeedSource.Certified, "none"));
        }

        private static Fixed Taken(Simulation sim, string id) { return OperatorRules.Hours(sim, Of(sim, id), EquipmentRules.Cover(sim)); }

        internal static Applicant Hire(Simulation sim, string id)
        {
            long place = OperatorRules.Place(Kind(sim, id));
            Ok(sim, new PostJob(Now(sim), place, false));
            for (int i = 0; i < 24 * 8 && P(sim).ApplicantsFor(place).Count == 0; i++) sim.AdvanceTo(Now(sim) + Hour);
            for (int tries = 0; tries < 20 && OperatorRules.HiredFor(sim, Kind(sim, id)) == null; tries++)
            {
                for (int i = 0; i < 24 * 8 && P(sim).ApplicantsFor(place).Count == 0; i++) sim.AdvanceTo(Now(sim) + Hour);
                if (P(sim).PostAt(place) == null && P(sim).ApplicantsFor(place).Count == 0) Ok(sim, new PostJob(Now(sim), place, false));
                Applicant a = P(sim).ApplicantsFor(place).FirstOrDefault();
                if (a != null) { Ok(sim, new OfferContract(Now(sim), a.Id)); if (OperatorRules.HiredFor(sim, Kind(sim, id)) != null) return a; }
            }
            Assert.Fail("nobody accepted");
            return null;
        }

        private static void Near(Fixed actual, Fixed expected)
        {
            Fixed gap = actual > expected ? actual - expected : expected - actual;
            Assert.That(gap < Fixed.FromRatio(1, 1000), Is.True, actual + " against " + expected);
        }

        private static void Close(Simulation sim) { sim.AdvanceTo(Market.GodownRules.SeasonEnd(sim)); }

        [Test]
        public void IdleWithoutOperator()
        {
            Simulation sim = Farm();
            Assert.That(EquipmentRules.Running(sim, Of(sim, "tractor")), Is.False);
            Assert.That(EquipmentRules.Cover(sim).All(k => k < 0), Is.True, "it covers nothing");
            Drive(sim);
            Assert.That(EquipmentRules.Running(sim, Of(sim, "tractor")), Is.True);
            Sown(sim, 1);
            Crop c = sim.State.Farm.Crops.Last();
            Fixed tools = EquipmentRules.ToolsOf(sim, c);
            Ok(sim, new ClearMachineOperator(Now(sim), Of(sim, "tractor").Id));
            Assert.That(EquipmentRules.ToolsOf(sim, c), Is.EqualTo(tools), "a crop sown under it keeps its Tools");
            Assert.That(sim.Execute(new ClearMachineOperator(Now(sim), Of(sim, "tractor").Id)).Reason, Is.EqualTo(RejectReason.NoOperator));
        }

        [Test]
        public void DieselOnlyWhenWorking()
        {
            Simulation sim = Farm();
            long power = sim.State.Ledger.Balance(Account.Power);
            Close(sim);
            Assert.That(sim.State.Ledger.Balance(Account.Power), Is.EqualTo(power), "nobody works it: no diesel");
            Drive(sim);
            Assert.That(sim.State.Ledger.Balance(Account.Power), Is.GreaterThan(power), "the rest of the season's, once");
            long paid = sim.State.Ledger.Balance(Account.Power);
            HireHand(sim);
            Give(sim, P(sim).Hands[0]);
            Assert.That(sim.State.Ledger.Balance(Account.Power), Is.EqualTo(paid), "changing who drives buys no more");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void Hours()
        {
            Simulation sim = Farm();
            Drive(sim);
            Sown(sim, 4);
            Near(Taken(sim, "tractor"), Fixed.FromInt(1));
        }

        [Test]
        public void FounderDrives()
        {
            Simulation sim = Farm();
            Fixed before = FounderRules.FieldHours(sim);
            Drive(sim);
            Sown(sim, 4);
            Fixed taken = Taken(sim, "tractor");
            Near(FounderRules.FieldHours(sim), before - taken);
            Assert.That(FounderRules.Breakdown(sim).Machines, Is.EqualTo(taken));
            Ok(sim, new SetLabourSplit(Now(sim), 100));
            Near(FounderRules.DayLabourRate(sim), FounderRules.LabourRate(sim) - taken);
            Near(FounderRules.FieldHours(sim), Fixed.Zero);
        }

        [Test]
        public void HandGivenMachine()
        {
            Simulation sim = Farm();
            Hand h = HireHand(sim);
            long wage = h.Wage;
            Sown(sim, 4);
            Fixed hired = PeopleRules.HiredHours(sim);
            Give(sim, h);
            Assert.That(h.Wage, Is.EqualTo(wage));
            Near(PeopleRules.HiredHours(sim), hired - Taken(sim, "tractor"));
            Assert.That(sim.Execute(new SetMachineOperator(Now(sim), Of(sim, "tractor").Id, OperatorKind.Hand, 999)).Reason, Is.EqualTo(RejectReason.NoHand));
        }

        [Test]
        public void Cap()
        {
            Simulation sim = Farm();
            Drive(sim);
            Sown(sim, 6);
            FounderState f = sim.State.Farm.Founder;
            f.TodayHours = Fixed.One; // under an hour: three acres at 0.25 h and no more
            int[] cover = EquipmentRules.Cover(sim);
            int worked = OperatorRules.AcresToday(sim, Of(sim, "tractor"), cover);
            int expect = (int)(OperatorRules.AvailableHours(sim, Of(sim, "tractor")) * Fixed.FromInt(4)).FloorToLong();
            Assert.That(worked, Is.EqualTo(expect));
            Assert.That(worked, Is.LessThan(6));
        }

        [Test]
        public void OneEach()
        {
            Simulation sim = Farm();
            Ok(sim, new BuyMachine(Now(sim), "ox_plough"));
            Drive(sim);
            sim.DrainEvents();
            Drive(sim, "ox_plough");
            Assert.That(Of(sim, "tractor").Operator, Is.EqualTo(OperatorKind.None));
            Assert.That(sim.DrainEvents().OfType<MachineIdle>().Single().Reason, Is.EqualTo(IdleReason.Moved));
        }

        [Test]
        public void HiredOperator()
        {
            Simulation sim = Farm();
            Fixed care = PeopleRules.CareSupply(sim);
            Hire(sim, "tractor");
            Worker w = OperatorRules.HiredFor(sim, Kind(sim, "tractor"));
            Assert.That(Of(sim, "tractor").Operator, Is.EqualTo(OperatorKind.Hired));
            Assert.That(w.Wage, Is.EqualTo(HiringRules.AskedWage(sim, w.Place, w.Skill, false)));
            Assert.That(HiringRules.MarketWage(sim, w.Place), Is.EqualTo(27_000 * Coin));
            Assert.That(PeopleRules.CareSupply(sim), Is.EqualTo(care), "nothing for the fields");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void Unpaid()
        {
            Simulation sim = Farm();
            Hire(sim, "tractor");
            CashTo(sim, 0);
            sim.DrainEvents();
            Close(sim);
            Assert.That(OperatorRules.HiredFor(sim, Kind(sim, "tractor")), Is.Null);
            Assert.That(Of(sim, "tractor").Operator, Is.EqualTo(OperatorKind.None));
            Assert.That(sim.DrainEvents().OfType<MachineIdle>().Single().Reason, Is.EqualTo(IdleReason.Unpaid));
        }

        [Test]
        public void Leaves()
        {
            Simulation sim = Farm();
            Hand h = HireHand(sim);
            Give(sim, h);
            sim.DrainEvents();
            Ok(sim, new DismissHand(Now(sim), h.Id));
            Assert.That(EquipmentRules.Running(sim, Of(sim, "tractor")), Is.False, "idle at once");
            sim.AdvanceTo(Now(sim) + Hour);
            Assert.That(sim.DrainEvents().OfType<MachineIdle>().Single().Reason, Is.EqualTo(IdleReason.Gone));

            Hire(sim, "tractor");
            Ok(sim, new ClearMachineOperator(Now(sim), Of(sim, "tractor").Id));
            Assert.That(OperatorRules.HiredFor(sim, Kind(sim, "tractor")), Is.Null, "let go");
        }

        [Test]
        public void NeighboursCount()
        {
            Simulation sim = Farm();
            Drive(sim);
            Sown(sim, 4);
            Ok(sim, new SetHireOut(Now(sim), Of(sim, "tractor").Id, true));
            sim.State.Farm.Founder.TodayHours = Fixed.FromInt(2); // about 2 h: 1 h own, the rest for neighbours at 0.25 h
            int[] cover = EquipmentRules.Cover(sim);
            int n = OperatorRules.NeighbourAcres(sim, Of(sim, "tractor"), cover);
            Fixed left = OperatorRules.AvailableHours(sim, Of(sim, "tractor")) - Fixed.One;
            Assert.That(n, Is.EqualTo(System.Math.Min(8, (int)(left * Fixed.FromInt(4)).FloorToLong())).Within(1));
            Assert.That(n, Is.InRange(1, 7));
        }

        [Test]
        public void DayHireUnchanged()
        {
            Simulation sim = EquipmentTests.WithSheds();
            EquipmentTests.Era(sim, "village");
            EquipmentTests.Give(sim, 1_00_000);
            Ok(sim, new HireMachine(Now(sim), "tractor"));
            Assert.That(EquipmentRules.Cover(sim)[86], Is.EqualTo(Kind(sim, "tractor")));
            Assert.That(sim.Config.Game.Equipment.Machines.Single(m => m.Id == "tempo").NeedsOperator, Is.False);
        }

        [Test]
        public void FounderAlone()
        {
            Simulation sim = EquipmentTests.WithSheds();
            Ok(sim, new BuyMachine(Now(sim), "ox_plough"));
            Sown(sim, 6);
            Fixed before = FarmSystem.LabourDemand(sim);
            Drive(sim, "ox_plough");
            Fixed saved = before - FarmSystem.LabourDemand(sim);
            Assert.That(saved, Is.GreaterThan(Taken(sim, "ox_plough")), "saves more than it takes");
        }

        // AC-10: an older town's machine works on unnamed to the season's end, then stands idle; naming ends the grace.
        [Test]
        public void Grace()
        {
            Simulation sim = Farm();
            OperatorRules.Migrate(sim.State, sim.Config);
            Machine m = Of(sim, "tractor");
            Assert.That(EquipmentRules.Running(sim, m), Is.True);
            Assert.That(Taken(sim, "tractor"), Is.EqualTo(Fixed.Zero), "nobody's time yet");
            Assert.That(m.GraceUntil, Is.EqualTo(Market.GodownRules.SeasonEnd(sim)));
            sim.DrainEvents();
            Close(sim);
            Assert.That(EquipmentRules.Running(sim, m), Is.False);
            Assert.That(sim.DrainEvents().OfType<MachineIdle>().Single().Reason, Is.EqualTo(IdleReason.GraceEnded));
        }

        [Test]
        public void GraceEnds()
        {
            Simulation sim = Farm();
            OperatorRules.Migrate(sim.State, sim.Config);
            Drive(sim);
            Assert.That(Of(sim, "tractor").GraceUntil, Is.EqualTo(0), "naming someone ends it");
            Close(sim);
            Assert.That(EquipmentRules.Running(sim, Of(sim, "tractor")), Is.True);
        }

        [Test]
        public void TempoUnchanged()
        {
            Simulation sim = EquipmentTests.WithSheds();
            EquipmentTests.Era(sim, "township");
            EquipmentTests.Give(sim, 1_00_00_000);
            Ok(sim, new BuyMachine(Now(sim), "tempo"));
            Assert.That(EquipmentRules.Running(sim, Of(sim, "tempo")), Is.True, "nobody to name");
            Assert.That(sim.Execute(new SetMachineOperator(Now(sim), Of(sim, "tempo").Id, OperatorKind.Founder)).Reason, Is.EqualTo(RejectReason.UnknownMachine));
        }

        // AC-2: the plough takes 0.4 h an acre it works.
        [Test]
        public void PloughHours()
        {
            Simulation sim = EquipmentTests.WithSheds();
            Ok(sim, new BuyMachine(Now(sim), "ox_plough"));
            Sown(sim, 6);
            Drive(sim, "ox_plough");
            int acres = OperatorRules.AcresToday(sim, Of(sim, "ox_plough"), EquipmentRules.Cover(sim));
            Assert.That(acres, Is.GreaterThanOrEqualTo(5));
            Near(Taken(sim, "ox_plough"), Fixed.Parse("0.4") * Fixed.FromInt(acres));
        }

        // A lease given back and taken again in the same hour: the driver of the first goes with it, not left on the wage bill.
        [Test]
        public void LeaseGivenBack_LeavesNoDriverBehind()
        {
            Simulation sim = Farm();
            Ok(sim, new SellMachine(Now(sim), Of(sim, "tractor").Id));
            Ok(sim, new LeaseMachine(Now(sim), "tractor"));
            Hire(sim, "tractor");
            Ok(sim, new SellMachine(Now(sim), Of(sim, "tractor").Id));
            Assert.That(OperatorRules.HiredFor(sim, Kind(sim, "tractor")), Is.Null);
            Ok(sim, new LeaseMachine(Now(sim), "tractor"));
            Assert.That(Of(sim, "tractor").Operator, Is.EqualTo(OperatorKind.None));
            Assert.That(P(sim).Workers.Count(w => OperatorRules.IsPlace(w.Place)), Is.EqualTo(0));
        }

        [Test]
        public void NoDieselMoney_RefusesTheName()
        {
            Simulation sim = Farm();
            CashTo(sim, 0);
            Assert.That(sim.Execute(new SetMachineOperator(Now(sim), Of(sim, "tractor").Id, OperatorKind.Founder)).Reason, Is.EqualTo(RejectReason.InsufficientFunds));
            CashTo(sim, 1_00_000 * Coin);
            Drive(sim);
            Assert.That((Of(sim, "tractor").Unpaid, EquipmentRules.Running(sim, Of(sim, "tractor"))), Is.EqualTo((false, true)));
        }

        // AC-9: an operator who dies or grows old leaves the machine idle, and so does a hand whose contract lapses.
        [TestCase(true)]
        [TestCase(false)]
        public void TownOperatorGone(bool dies)
        {
            Simulation sim = Start();
            Household x = HiringTests.Townsfolk(sim);
            EquipmentTests.Era(sim, "village");
            EquipmentTests.Give(sim, 1_00_00_000);
            Ok(sim, new BuyMachine(Now(sim), "tractor"));
            long place = OperatorRules.Place(Kind(sim, "tractor"));
            Ok(sim, new PostJob(Now(sim), place, false));
            Ok(sim, new OfferContract(Now(sim), P(sim).ApplicantsFor(place).First(y => y.CitizenId == x.Members[1]).Id, OfferLevel.High));
            Citizen c = sim.State.Citizens.Citizen(x.Members[1]);
            sim.DrainEvents();
            if (dies) sim.State.Citizens.Depart(c, CitizenGone.Died);
            else c.BornSeason -= 100;
            OperatorRules.Sweep(sim);
            Assert.That(OperatorRules.HiredFor(sim, Kind(sim, "tractor")), Is.Null);
            Assert.That(Of(sim, "tractor").Operator, Is.EqualTo(OperatorKind.None));
            Assert.That(sim.DrainEvents().OfType<MachineIdle>().Single().Reason, Is.EqualTo(IdleReason.Gone));
            if (!dies) Assert.That(c.Job, Is.EqualTo(CitizenJob.Retired));
        }

        [Test]
        public void LapsedHandLeavesIt()
        {
            Simulation sim = Farm();
            Hand h = HireHand(sim);
            Give(sim, h);
            sim.DrainEvents();
            h.Contract = ContractState.Lapsed;
            OperatorRules.Sweep(sim);
            Assert.That(sim.DrainEvents().OfType<MachineIdle>().Single().Reason, Is.EqualTo(IdleReason.Gone));
        }

        [Test]
        public void SaveFixture()
        {
            Simulation sim = Farm();
            Drive(sim);
            byte[] bytes = Saves.SaveCodec.Write(sim.State, sim.Config, 0);
            var loaded = Saves.SaveCodec.Read(bytes, sim.Config, 3);
            Assert.That(loaded.State.Equipment.Machines.Single().Operator, Is.EqualTo(OperatorKind.Founder));
        }

        [Test]
        public void FounderFatigue()
        {
            Simulation sim = Farm();
            Drive(sim);
            Fixed rested = OperatorRules.AvailableHours(sim, Of(sim, "tractor"));
            sim.State.Farm.Founder.Fatigue = Fixed.Parse("0.3");
            sim.AdvanceTo((Now(sim) / Day + 1) * Day + Hour); // the day's hours are set from how tired you are
            Assert.That(OperatorRules.AvailableHours(sim, Of(sim, "tractor")) < rested, Is.True, "a tired founder gives the machine less");
        }

        [Test]
        public void NoHousing()
        {
            Simulation sim = Farm();
            Assert.That(PeopleRules.EmptyHut(sim), Is.Null, "no hut anywhere");
            Hire(sim, "tractor");
            Assert.That(OperatorRules.HiredFor(sim, Kind(sim, "tractor")), Is.Not.Null);
        }

        [Test]
        public void TownJob()
        {
            Simulation sim = Start();
            Household x = HiringTests.Townsfolk(sim);
            EquipmentTests.Era(sim, "village");
            EquipmentTests.Give(sim, 1_00_00_000);
            Ok(sim, new BuyMachine(Now(sim), "tractor"));
            long place = OperatorRules.Place(Kind(sim, "tractor"));
            Ok(sim, new PostJob(Now(sim), place, false));
            Applicant a = P(sim).ApplicantsFor(place).First(y => y.CitizenId == x.Members[1]);
            Ok(sim, new OfferContract(Now(sim), a.Id, OfferLevel.High));
            Citizen c = sim.State.Citizens.Citizen(x.Members[1]);
            Assert.That(c.Job, Is.EqualTo(CitizenJob.Machine));
            Assert.That(HouseholdRules.WorksOutside(sim, c), Is.False, "a town job");
            int jobs = JobsInTownRules.Count(sim).Jobs;
            Ok(sim, new ClearMachineOperator(Now(sim), Of(sim, "tractor").Id));
            Assert.That(c.Job, Is.EqualTo(CitizenJob.None));
            Assert.That(JobsInTownRules.Count(sim).Jobs, Is.EqualTo(jobs - 1), "it counted as a job in town");
        }

        [Test]
        public void BuyWithOperator()
        {
            Simulation sim = EquipmentTests.WithSheds();
            EquipmentTests.Era(sim, "village");
            EquipmentTests.Give(sim, 1_00_00_000);
            long next = sim.State.Equipment.NextMachineId;
            Ok(sim, new BuyMachine(Now(sim), "tractor"));
            Ok(sim, new SetMachineOperator(Now(sim), next, OperatorKind.Founder));
            Assert.That(EquipmentRules.Running(sim, Of(sim, "tractor")), Is.True);
        }

        [Test]
        public void DecideLater()
        {
            Simulation sim = EquipmentTests.WithSheds();
            EquipmentTests.Era(sim, "village");
            EquipmentTests.Give(sim, 1_00_00_000);
            Ok(sim, new BuyMachine(Now(sim), "tractor"));
            Assert.That(EquipmentRules.Running(sim, Of(sim, "tractor")), Is.False);
        }

        [Test]
        public void AwayLine()
        {
            Simulation sim = Farm();
            OperatorRules.Migrate(sim.State, sim.Config);
            sim.DrainEvents();
            sim.AdvanceAway(sim.Clock.SecondsPerSeason, sim.Clock.SecondsPerSeason, false);
            Assert.That(sim.DrainEvents().OfType<MachineIdle>().Count(), Is.EqualTo(1), "told on the return");
        }

        // AC-15: naming someone never adds hours to the fields, and hiring out can't pay a driver's wage (no money or hours loop).
        [Test]
        public void NoLoop()
        {
            Simulation sim = Farm();
            Hand h = HireHand(sim);
            Sown(sim, 4);
            Fixed before = PeopleRules.CareSupply(sim);
            Give(sim, h);
            Assert.That(PeopleRules.CareSupply(sim) <= before, Is.True);
            Drive(sim);
            Assert.That(PeopleRules.CareSupply(sim) <= before, Is.True);
            Hire(sim, "tractor");
            Ok(sim, new SetHireOut(Now(sim), Of(sim, "tractor").Id, true));
            Assert.That(EquipmentRules.HireNetPerSeason(sim, Of(sim, "tractor")), Is.LessThan(OperatorRules.HiredFor(sim, Kind(sim, "tractor")).Wage));
        }
    }
}
