using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A City with some graduates looking for work, and an IT firm on the town's plot between the college and the hospital.</summary>
    internal static class ItKit
    {
        public static Simulation City(int graduates, int people = 300, ulong seed = 42)
        {
            Simulation sim = MallKit.City(people, seed);
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Tower;
            Graduate(sim, graduates);
            return sim;
        }

        /// <summary>So many of the town's jobless adults have finished college.</summary>
        public static List<Citizen> Graduate(Simulation sim, int n)
        {
            List<Citizen> who = CrewRules.Candidates(sim, LandUseRules.TownPlot(sim, "it_plot")[0], false).Where(c => !ItFirmRules.IsGraduate(sim, c) && CitizenRules.Age(sim, c) < 40).Take(n).ToList();
            Assert.That(who.Count, Is.EqualTo(n), "enough young adults");
            foreach (Citizen c in who) c.Education = CollegeRules.Level;
            return who;
        }

        public static BusinessTypeDef Def(Simulation sim) { return BusinessRules.Defs(sim).Types.Single(t => t.IsIt); }

        public static CommandResult Found(Simulation sim, int size = 0, bool self = false) { return sim.Execute(new FoundBusiness(Uses.T(sim), "it_firm", -1, 6_000_000 * Coin, self, size: size)); }

        public static Business.Business Open(Simulation sim, int size = 0)
        {
            Assert.That(Found(sim, size).Reason, Is.EqualTo(RejectReason.None));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            sim.DrainEvents();
            return b;
        }

        /// <summary>To a moment past the next close, live, with no event of the town in the way.</summary>
        public static void Close(Simulation sim) { MallKit.Close(sim); }

        public static double Coins(Simulation sim, long amount) { return amount / (double)Coin / ((double)sim.State.Market.PriceIndex.Raw / (1L << Fixed.FractionBits)); }

        public static BusinessReport Last(Business.Business b) { return b.Reports[b.Reports.Count - 1]; }
    }

    /// <summary>US-355 (spec 051 §3.5; AC-1, AC-8 to AC-11): the IT firm, its desks, its work, its one risk and its power.</summary>
    public class ItFirmTests
    {
        // On the town's two acres and nowhere else, from the City, with the town's water and the grid; one firm; you may run it.
        [Test]
        public void Ready()
        {
            Assert.That(ItKit.Found(SolarKit.Town()).Reason, Is.EqualTo(RejectReason.EraLocked));
            Simulation sim = MallKit.City(300);
            sim.State.Township.UtilitiesBuilt = 0;
            Assert.That(ItKit.Found(sim).Reason, Is.EqualTo(RejectReason.PlotNotReady), "no water, no grid");
            sim = ItKit.City(0);
            Assert.That(ItKit.Found(sim, 1, true).Reason, Is.EqualTo(RejectReason.None));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(new[] { b.TileId, b.SecondTile }, Is.EqualTo(LandUseRules.TownPlot(sim, "it_plot")));
            Assert.That(b.TileId, Is.GreaterThan(CollegeRules.Def(sim).Tiles.Max()).And.LessThan(HospitalRules.Def(sim).Tiles.Min()), "between the college and the hospital");
            Assert.That(ItKit.Found(sim).Reason, Is.EqualTo(RejectReason.AlreadyHaveOne));
        }

        // AC-8: graduates take desks by themselves, people from other cities the rest; a new graduate takes one of theirs at the next close.
        [Test]
        public void Desks()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Assert.That((b.Crewed.Members.Count, b.It.Outsiders), Is.EqualTo((4, 6)));
            Assert.That(b.Crewed.Members.All(id => ItFirmRules.IsGraduate(sim, sim.State.Citizens.Citizen(id))), Is.True);
            Citizen first = sim.State.Citizens.Citizen(b.Crewed.Members[0]);
            Assert.That((first.Job, first.Employer), Is.EqualTo((CitizenJob.Business, b.Id)), "a town job");
            ItKit.Close(sim);
            Citizen late = ItKit.Graduate(sim, 1)[0];
            sim.AdvanceTo(Uses.T(sim) + 7 * 3600);
            Assert.That((b.Crewed.Members.Count, b.It.Outsiders), Is.EqualTo((4, 6)), "every desk is paid for until the season ends");
            ItKit.Close(sim);
            Assert.That((b.Crewed.Members.Contains(late.Id), b.Crewed.Members.Count, b.It.Outsiders), Is.EqualTo((true, 5, 5)));
            BusinessTypeDef t = ItKit.Def(sim);
            Assert.That(b.Ledger.Balance(Account.HiredLabour), Is.EqualTo(5 * ItFirmRules.OwnWage(sim, t) + 5 * ItFirmRules.OutsiderWage(sim, t) + sim.State.People.StaffAt(b.Id).Wage), "everyone a season ahead");

            Ok(sim, new SetOutsiders(Uses.T(sim), b.Id, false));
            Assert.That(b.It.Outsiders, Is.EqualTo(5), "they are paid for this season");
            ItKit.Close(sim);
            Assert.That((b.Crewed.Members.Count, b.It.Outsiders), Is.EqualTo((5, 0)));
            Citizen third = ItKit.Graduate(sim, 1)[0];
            sim.AdvanceTo(Uses.T(sim) / 86400 * 86400 + 86400 + 6 * 3600 + 60);
            Assert.That((third.Employer, b.Crewed.Members.Count), Is.EqualTo((b.Id, 6)), "an empty desk is taken at 6:00");
        }

        // AC-8: while it has a desk for them, no other crew takes a graduate; once it is full, they work where there is a post.
        [Test]
        public void GraduatesFirst()
        {
            Simulation sim = ItKit.City(0);
            Business.Business b = ItKit.Open(sim);
            Citizen c = ItKit.Graduate(sim, 1)[0];
            Assert.That(CrewRules.Candidates(sim, b.TileId, false), Does.Not.Contain(c));
            Assert.That(CrewRules.Candidates(sim, b.TileId, true), Is.EqualTo(new[] { c }));
            Ok(sim, new CloseBusiness(Uses.T(sim), b.Id));
            Assert.That(CrewRules.Candidates(sim, b.TileId, false), Does.Contain(c));
        }

        // AC-9: a steady desk earns its pay a season whole, a festival's day included; a project desk more; an empty one nothing.
        [Test]
        public void Work()
        {
            Simulation sim = ItKit.City(3);
            Business.Business b = ItKit.Open(sim);
            b.It.RolledSeason = long.MaxValue; // no client walks away here
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 4));
            Assert.That((b.It.Projects, b.It.NextProjects), Is.EqualTo((0, 4)), "from the next close");
            Assert.That(sim.Execute(new SetDesks(Uses.T(sim), b.Id, 11)).Reason, Is.EqualTo(RejectReason.InvalidArgument));
            ItKit.Close(sim);
            Assert.That(b.It.Projects, Is.EqualTo(4));
            ItFirmRules.Ahead a = ItFirmRules.Season(sim, ItKit.Def(sim), 0, b.Crewed.Members.Count, b.It.Outsiders, 4, ItFirmRules.HeadWage(sim, b), ItFirmRules.Output(sim, b), false);
            ItKit.Close(sim);
            long sales = -ItKit.Last(b).Balance(Account.Sales);
            Assert.That((double)sales, Is.EqualTo((double)a.Pays).Within(a.Pays * 0.03), "6 steady and 4 projects, by the head's output");

            Ok(sim, new SetOutsiders(Uses.T(sim), b.Id, false));
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 0));
            ItKit.Close(sim);
            ItKit.Close(sim);
            Assert.That(ItKit.Coins(sim, -ItKit.Last(b).Balance(Account.Sales)), Is.EqualTo(3 * 60_000.0).Within(3 * 60_000 * 0.12), "three people at ten desks");
        }

        // AC-9: a client walks away by one roll a season, made in its first hour that you are there and never while you are away; then the project desks earn nothing.
        [Test]
        public void Roll()
        {
            Simulation sim = ItKit.City(3);
            Business.Business b = ItKit.Open(sim);
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 10));
            ItKit.Close(sim);
            int left = 0;
            bool any = false;
            for (int i = 0; i < 40; i++)
            {
                sim.State.Township.Events.Waiting.Clear();
                sim.State.Township.Events.Effects.Clear();
                sim.DrainEvents();
                sim.AdvanceTo(Uses.T(sim) + 2 * 3600);
                bool gone = b.It.Left;
                Assert.That((b.It.RolledSeason, sim.DrainEvents().OfType<ClientLeft>().Count()), Is.EqualTo((sim.Period, gone ? 1 : 0)), "in the season's first hour, told once");
                if (gone) left++;
                CashTo(sim, 20_000_000 * Coin);
                Ok(sim, new PutCash(Uses.T(sim), b.Id, 2_000_000 * Coin));
                ItKit.Close(sim);
                if (b.Reports.Count > 0 && gone) { any = true; Assert.That(ItKit.Last(b).Balance(Account.Sales), Is.EqualTo(0L), "nothing, and their pay is spent"); }
            }
            Assert.That(any, Is.True);
            Assert.That(left, Is.InRange(3, 14), "about one season in five");
            sim.State.Township.Events.Effects.Clear();
            Assert.That(ItFirmRules.Chance(sim, ItKit.Def(sim).It), Is.EqualTo(Fixed.FromRatio(20, 100)));
            EventRules.StartRecession(sim, EventRules.State(sim), sim.State.Clock.SimTime);
            Assert.That(ItFirmRules.Chance(sim, ItKit.Def(sim).It), Is.EqualTo(Fixed.FromRatio(40, 100)));
        }

        // AC-9, the owner's rule: what waited for you happens when you next open the game, also for a player who sleeps through every close.
        [Test]
        public void Away()
        {
            Simulation sim = ItKit.City(3);
            Business.Business b = ItKit.Open(sim);
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 10));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) - 2 * 3600);
            long before = b.It.RolledSeason;
            Ok(sim, new DebugAdvance(24 * 3600, AdvanceMode.Away));
            Assert.That((before, b.It.RolledSeason), Is.EqualTo((sim.Period - 1, sim.Period)), "rolled on return");
            Assert.That(b.It.Projects, Is.EqualTo(10), "the desks changed at the close itself");
        }

        // AC-9: a firm nobody could be paid for makes no roll until its people are back: a season's projects always carry their risk.
        [Test]
        public void RollWaitsForItsPeople()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 10));
            for (int i = 0; i < 3; i++)
            {
                sim.AdvanceTo(TreasuryTests.NextClose(sim) - 3600);
                b.It.SteadyHours = b.It.ProjectHours = Fixed.Zero; // as after a client left, with the cash taken out the last evening
                if (b.Ledger.Cash >= Coin) Ok(sim, new TakeCash(Uses.T(sim), b.Id, b.Ledger.Cash / Coin * Coin));
                ItKit.Close(sim);
                sim.AdvanceTo(Uses.T(sim) + 2 * 3600);
                Assert.That((ItFirmRules.People(b), b.It.RolledSeason < sim.Period), Is.EqualTo((0, true)), "nobody sits there: no roll");
                CashTo(sim, 20_000_000 * Coin);
                if (b.Worker == WorkerKind.None) BusinessTests.Staff(sim, b);
                Ok(sim, new PutCash(Uses.T(sim), b.Id, 2_000_000 * Coin));
                sim.AdvanceTo(Uses.T(sim) + 7 * 3600);
                Assert.That((ItFirmRules.People(b), b.It.RolledSeason), Is.EqualTo((10, sim.Period)), "back at 6:00, and rolled");
            }
        }

        // AC-9: a player who sleeps through every close still has one roll a season, on the way back.
        [Test]
        public void SleepsThroughEveryClose()
        {
            Simulation sim = ItKit.City(3);
            Business.Business b = ItKit.Open(sim);
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 10));
            CashTo(sim, 20_000_000 * Coin);
            Ok(sim, new PutCash(Uses.T(sim), b.Id, 15_000_000 * Coin));
            int left = 0;
            for (int i = 0; i < 25; i++)
            {
                sim.State.Township.Events.Waiting.Clear();
                sim.AdvanceTo(TreasuryTests.NextClose(sim) - 2 * 3600);
                sim.DrainEvents();
                sim.AdvanceAway(10 * 3600, 10 * 3600, false);
                Assert.That(b.It.RolledSeason, Is.EqualTo(sim.Period), "close " + i);
                Assert.That(sim.DrainEvents().OfType<ClientLeft>().Count(), Is.EqualTo(b.It.Left ? 1 : 0), "told once, on the way back");
                if (b.It.Left) left++;
            }
            Assert.That(left, Is.InRange(1, 11), "about one season in five");
        }

        // AC-10: with the grid or the solar park stopped the desks earn nothing for those hours; told once.
        [Test]
        public void NoPower()
        {
            Simulation sim = ItKit.City(3);
            Business.Business b = ItKit.Open(sim);
            ItKit.Close(sim);
            long noon = Uses.T(sim) / 86400 * 86400 + 12 * 3600;
            sim.AdvanceTo(noon + 60);
            Fixed worked = b.It.SteadyHours;
            Assert.That(b.It.PowerHours, Is.EqualTo(30), "ten people from 9:00 to 12:00");
            SolarRules.State(sim).Status = DistrictBuildStatus.None;
            sim.DrainEvents();
            sim.AdvanceTo(noon + 3 * 3600);
            Assert.That((b.It.Idle, b.It.SteadyHours, b.It.PlotHours), Is.EqualTo((true, worked, 6L)));
            Assert.That(sim.DrainEvents().OfType<PlantIdle>().Count(), Is.EqualTo(1));
            SolarKit.Works(sim);
            sim.AdvanceTo(noon + 4 * 3600);
            Assert.That((b.It.Idle, b.It.PowerHours), Is.EqualTo((false, 40L)));
        }

        // The page's three figures are what the books then show, partway through a season and in one a client left.
        [TestCase(false)]
        [TestCase(true)]
        public void LooksAhead(bool lost)
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 5));
            ItKit.Close(sim);
            sim.AdvanceTo(Uses.T(sim) + 38 * 3600);
            b.It.RolledSeason = sim.Period;
            b.It.Left = lost;
            ItFirmRules.Ahead now = ItFirmRules.ThisSeason(sim, b);
            long pays = now.Pays, costs = now.Costs;
            ItKit.Close(sim);
            BusinessReport r = ItKit.Last(b);
            Assert.That((double)-r.Balance(Account.Sales), Is.EqualTo((double)pays).Within(pays * 0.02));
            Assert.That((double)(-r.Balance(Account.Sales) - BusinessBooks.NetProfit(r) - r.Balance(Account.BusinessTax)), Is.EqualTo((double)costs).Within(costs * 0.02));
            Assert.That(b.It.Left, Is.False, "a new season, new clients");
        }

        // With a loan its interest is in the three figures, as in the books.
        [Test]
        public void LooksAhead_WithALoan()
        {
            Simulation sim = ItKit.City(4);
            CashTo(sim, 20_000_000 * Coin);
            var d = BusinessRules.Defs(sim);
            long loan = BusinessBooks.MaxLoan(sim, ItKit.Def(sim));
            Ok(sim, new FoundBusiness(Uses.T(sim), "it_firm", -1, 3_000_000 * Coin, false, new Financing(d.LenderId, loan, d.TermSeasons)));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            ItKit.Close(sim);
            sim.AdvanceTo(Uses.T(sim) + 38 * 3600);
            b.It.RolledSeason = sim.Period;
            ItFirmRules.Ahead now = ItFirmRules.ThisSeason(sim, b);
            Assert.That(now.Interest, Is.GreaterThan(0L));
            ItKit.Close(sim);
            BusinessReport r = ItKit.Last(b);
            Assert.That((double)now.Interest, Is.EqualTo((double)r.Balance(Account.Interest)).Within(100.0));
            Assert.That((double)(-r.Balance(Account.Sales) - BusinessBooks.NetProfit(r) - r.Balance(Account.BusinessTax)), Is.EqualTo((double)now.Costs).Within(now.Costs * 0.02));
        }

        // The town gets the plot's rent, and a firm closed partway is paid for the work done.
        [Test]
        public void ClosedPartway()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            ItKit.Close(sim);
            Assert.That(b.Ledger.Entries.Any(e => e.DescriptionKey == "ledger.itPlot") || ItKit.Last(b).Balance(Account.Rent) > 0, Is.True);
            sim.AdvanceTo(Uses.T(sim) + 2 * 86400);
            List<long> crew = b.Crewed.Members.ToList();
            int first = b.TileId, second = b.SecondTile;
            Ok(sim, new CloseBusiness(Uses.T(sim), b.Id));
            Assert.That(b.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.itSteady"), Is.GreaterThan(1), "the days worked are paid");
            Assert.That(crew.All(id => sim.State.Citizens.Citizen(id).Job == CitizenJob.None), Is.True);
            Assert.That((b.It.Outsiders, sim.State.Land.Tiles[first].Occupied, sim.State.Land.Tiles[second].Occupied), Is.EqualTo((0, false, false)));
        }

        // Nothing to pay them with: everybody goes, and they come back once there is.
        [Test]
        public void Unpaid()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Ok(sim, new TakeCash(Uses.T(sim), b.Id, b.Ledger.Cash / Coin * Coin));
            b.It.SteadyHours = Fixed.Zero;
            b.It.Projects = 10;
            b.It.Left = true;
            b.It.RolledSeason = long.MaxValue;
            sim.State.Township.Events.Waiting.Clear();
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            Assert.That((ItFirmRules.People(b), CrewRules.Paid(sim, b)), Is.EqualTo((0, false)));
            Assert.That(sim.DrainEvents().OfType<WagesMissed>().Any(e => e.BusinessId == b.Id), Is.True);
            Citizen one = sim.State.Citizens.Citizens.First(c => c.Living && ItFirmRules.IsGraduate(sim, c) && c.Story.Any(x => x.Kind == StoryKind.Hired));
            int hired = one.Story.Count(x => x.Kind == StoryKind.Hired);
            Ok(sim, new SetOutsiders(Uses.T(sim), b.Id, true));
            b.Ledger.Post(Uses.T(sim), sim.Period, "test", "test", new Posting(Account.Repairs, BusinessBooks.OverdraftLimit(sim, b)), new Posting(Account.Overdraft, -BusinessBooks.OverdraftLimit(sim, b))); // its overdraft is used up
            sim.AdvanceTo(Uses.T(sim) + 2 * 86400);
            Assert.That((ItFirmRules.People(b), one.Story.Count(x => x.Kind == StoryKind.Hired)), Is.EqualTo((0, hired)), "nobody is hired on a morning that can't be paid");
            Ok(sim, new PutCash(Uses.T(sim), b.Id, 2_000_000 * Coin));
            sim.AdvanceTo(Uses.T(sim) + 86400);
            Assert.That(ItFirmRules.People(b), Is.EqualTo(10));
        }

        // Twice the desks on the same plot: the new ones are filled and paid for the days left when they are ready.
        [Test]
        public void Enlarged()
        {
            Simulation sim = ItKit.City(13);
            Business.Business b = ItKit.Open(sim);
            Assert.That((b.Crewed.Members.Count, b.It.Outsiders), Is.EqualTo((10, 0)));
            Ok(sim, new PutCash(Uses.T(sim), b.Id, 2_000_000 * Coin));
            Ok(sim, new EnlargeBusiness(Uses.T(sim), b.Id, 1));
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Open), "it works on meanwhile");
            sim.AdvanceTo(Uses.T(sim) + ItKit.Def(sim).BuildHours * 3600 + 60);
            Assert.That((ItFirmRules.Desks(sim, b), b.Crewed.Members.Count, b.It.Outsiders), Is.EqualTo((20, 13, 7)));
        }

        // The plan counts the graduates looking for work today, the plot's rent and a season's pay ahead; with more of your own it leaves more.
        [Test]
        public void Plan()
        {
            Simulation sim = ItKit.City(8);
            BusinessTypeDef t = ItKit.Def(sim);
            BusinessRules.Projection p = ItFirmRules.Projected(sim, t, false, 0, 1), all = ItFirmRules.Projected(sim, t, false, 0, 1, 20), none = ItFirmRules.Projected(sim, t, false, 0, 1, 0);
            Assert.That((p.OwnGrams, p.AreaGrams), Is.EqualTo((8L, 12L)));
            Assert.That(p.CashNeeded, Is.EqualTo(p.Cost + 8 * ItFirmRules.OwnWage(sim, t) + 12 * ItFirmRules.OutsiderWage(sim, t) + BusinessRules.Wage(sim, t)));
            Assert.That(ItKit.Coins(sim, p.Profit), Is.EqualTo(44_500).Within(500.0));
            Assert.That(ItKit.Coins(sim, all.Profit), Is.EqualTo(176_500).Within(500.0));
            Assert.That(none.Profit, Is.LessThan(0L), "nobody of yours to sit there: the plan says it loses");
        }

        // No event of a business falls on it: its one risk is its client.
        [Test]
        public void NoOtherTrouble()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Assert.That(sim.Execute(new SetBusinessInsurance(Uses.T(sim), b.Id, true)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "so there is nothing to insure");
            for (int i = 0; i < 30; i++)
            {
                sim.AdvanceTo(Uses.T(sim) + 86400);
                Assert.That(sim.State.Township.Events.Waiting.Any(c => c.Target == b.Id && (c.Target2 == 1 || sim.Config.Game.Events.Events[c.Def].Id == "supplier_strike")), Is.False);
            }
        }

        // AC-11: a clone and a save hold it and go on alike.
        [Test]
        public void SaveAndGoOn()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Ok(sim, new SetDesks(Uses.T(sim), b.Id, 5));
            sim.AdvanceTo(Uses.T(sim) + 30 * 3600);
            Saves.LoadResult r = Saves.SaveCodec.Read(Saves.SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(Saves.SaveError.None), r.Detail);
            Simulation again = Simulation.FromState(sim.Config, r.State);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            sim.AdvanceTo(Uses.T(sim) + 5 * 86400);
            again.AdvanceTo(Uses.T(sim));
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
