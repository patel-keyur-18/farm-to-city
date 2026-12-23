using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    internal static class PrivateClinicKit
    {
        /// <summary>A Town whose public clinic has its doctor.</summary>
        public static Simulation Town(int families = 0, ulong seed = 42)
        {
            Simulation sim = Uses.Town(seed);
            ClinicState s = ClinicRules.State(sim);
            typeof(ClinicState).GetProperty("Status").GetSetMethod(true).Invoke(s, new object[] { ClinicStatus.Open });
            typeof(ClinicState).GetProperty("Doctor").GetSetMethod(true).Invoke(s, new object[] { DoctorStatus.InPost });
            TownshipTests.Families(sim, families);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600); // a close gives the new families their budgets
            sim.State.Township.Events.Effects.Clear();
            return sim;
        }

        public static Business.Business Open(Simulation sim, bool staffed = true)
        {
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "private_clinic", HardwareKit.FreeTile(sim, Zone.Commercial), 1_000_000 * Coin, false));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (staffed) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }
    }

    /// <summary>The private clinic (spec 043 §3.2, US-317, ADR 0282; AC-3).</summary>
    public class PrivateClinicTests
    {
        private static long Season(Simulation sim, Business.Business b) { return PrivateClinicRules.SeasonVisits(sim, b); }

        // ADR 0282: a new fee applies from the next day; today's patients pay the fee they came for.
        [Test]
        public void ANewFee_AppliesFromTomorrow()
        {
            Simulation sim = PrivateClinicKit.Town(20);
            Business.Business b = PrivateClinicKit.Open(sim);
            long day = sim.State.Clock.SimTime / 86_400 + 1;
            sim.AdvanceTo(day * 86_400 + 10 * 3600);
            long usual = PrivateClinicRules.FeeNow(sim, b);
            Ok(sim, new SetFeePreset(sim.State.Clock.SimTime, b.Id, 2));
            Assert.That(PrivateClinicRules.FeeNow(sim, b), Is.EqualTo(usual), "still today's");
            sim.AdvanceTo((day + 1) * 86_400 + 3600);
            Assert.That(PrivateClinicRules.FeeNow(sim, b), Is.GreaterThan(usual));
        }

        // Its day is fixed and its fee is a preset: the general setting command would break both (and a fee past the list threw every hour).
        [Test]
        public void SetBusiness_IsRefused()
        {
            Simulation sim = PrivateClinicKit.Town(20);
            Business.Business b = PrivateClinicKit.Open(sim);
            CommandResult r = sim.Execute(new SetBusiness(sim.State.Clock.SimTime, b.Id, 8, 18, Fixed.FromInt(50), 0, false));
            Assert.That(r.Accepted, Is.False);
            Simulation inn = HotelKit.Town();
            Business.Business h = HotelKit.Open(inn);
            Assert.That(inn.Execute(new SetBusiness(inn.State.Clock.SimTime, h.Id, 8, 18, Fixed.FromInt(2), 0, false)).Accepted, Is.False);
        }

        // About half of one visit a person goes private; a cheaper fee draws more, a dearer one fewer.
        [Test]
        public void Choice_HalfAtTheUsualFee()
        {
            Simulation sim = PrivateClinicKit.Town(20);
            Business.Business b = PrivateClinicKit.Open(sim);
            b.Stars = Fixed.FromInt(3);
            int people = ClinicRules.Served(sim);
            Assert.That(people, Is.LessThanOrEqualTo(400), "no overflow yet");
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + 21 * 3600); // after closing a new fee applies at once
            long usual = Season(sim, b);
            Assert.That(usual, Is.InRange(people * 40 / 100, people * 65 / 100), "about half of about one visit a person");
            Ok(sim, new SetFeePreset(sim.State.Clock.SimTime, b.Id, 2));
            long dear = Season(sim, b);
            Ok(sim, new SetFeePreset(sim.State.Clock.SimTime, b.Id, 0));
            Assert.That(Season(sim, b), Is.GreaterThan(usual));
            Assert.That(dear, Is.LessThan(usual));
        }

        // People the public clinic cannot fit come private too; the private clinic adds capacity and takes nothing away.
        [Test]
        public void Capacity_OverflowComes_AndThePublicQueueShortens()
        {
            Simulation sim = PrivateClinicKit.Town(140);
            int people = ClinicRules.Served(sim);
            Assert.That(people, Is.GreaterThan(400));
            Fixed before = ClinicRules.Scale(sim);
            Business.Business b = PrivateClinicKit.Open(sim);
            b.Stars = Fixed.FromInt(3);
            Assert.That(ClinicRules.Scale(sim), Is.GreaterThan(before));
            Assert.That(Season(sim, b), Is.GreaterThan(people * 50 / 100), "half and the overflow");
        }

        [Test]
        public void ADaysFeesArrive_AndNoneWithoutADoctor()
        {
            Simulation sim = PrivateClinicKit.Town(20);
            Business.Business b = PrivateClinicKit.Open(sim);
            long before = b.Ledger.Balance(Account.Sales);
            sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);
            Assert.That(before - b.Ledger.Balance(Account.Sales), Is.GreaterThan(0));
            Simulation bare = PrivateClinicKit.Town(20);
            Business.Business empty = PrivateClinicKit.Open(bare, staffed: false);
            bare.AdvanceTo(bare.State.Clock.SimTime + 86_400);
            Assert.That(empty.Ledger.Balance(Account.Sales), Is.Zero);
        }

        // Stars follow the doctor, the fee and the queue (not the shops' score): a day moves them up toward a fair doctor's three.
        [Test]
        public void Stars_FollowTheDoctor()
        {
            Simulation sim = PrivateClinicKit.Town(20);
            Business.Business b = PrivateClinicKit.Open(sim);
            Fixed before = b.Stars, target = PrivateClinicRules.Target(sim, b);
            Assert.That(target, Is.GreaterThan(before));
            sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);
            Assert.That(b.Stars, Is.GreaterThan(before).And.LessThan(target));
        }

        [Test]
        public void YouCannotRunIt_AndThereIsOne()
        {
            Simulation sim = PrivateClinicKit.Town();
            CashTo(sim, 5_000_000 * Coin);
            var self = new FoundBusiness(sim.State.Clock.SimTime, "private_clinic", HardwareKit.FreeTile(sim, Zone.Commercial), 1_000_000 * Coin, true);
            Assert.That(sim.Execute(self).Accepted, Is.False);
            Business.Business b = PrivateClinicKit.Open(sim, staffed: false);
            Assert.That(sim.Execute(new RunBusinessYourself(sim.State.Clock.SimTime, b.Id)).Accepted, Is.False);
            var second = new FoundBusiness(sim.State.Clock.SimTime, "private_clinic", HardwareKit.FreeTile(sim, Zone.Commercial), 1_000_000 * Coin, false);
            Assert.That(sim.Execute(second).Reason, Is.EqualTo(RejectReason.AlreadyHaveOne));
        }
    }
}
