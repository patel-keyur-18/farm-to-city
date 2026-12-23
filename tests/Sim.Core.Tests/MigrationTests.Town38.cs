using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town38Fixture { get { return Path.Combine(Dir, "schema38-town.ftc"); } }

        /// <summary>
        /// Sprint 47 (US-316 to US-320): what schema 38 added, in one Town: the hardware store, the dairy farm with its herd, the private clinic with a fee
        /// waiting for tomorrow, the hotel after a checkout, tourism promotion, the embankment on its way and a recession running. Written while schema 38 is
        /// current (<c>FTC_UPDATE_SAVES=1</c>).
        /// </summary>
        private static void WriteTown38Fixture()
        {
            Simulation sim = HotelKit.Town();
            CashTo(sim, 100_000_000 * Coin);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_000 * Coin), new Posting(Account.GiftsFromFounder, -50_000_000 * Coin));
            HardwareKit.Open(sim);
            DairyFarmKit.Open(sim);
            Business.Business clinic = PrivateClinicKit.Open(sim);
            HotelKit.Open(sim);
            CommandResult r = sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "embankment"));
            while (r.Reason == RejectReason.CodeOfConduct) { sim.AdvanceTo(sim.State.Clock.SimTime + 24 * Hour); r = sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "embankment")); }
            Assert.That(r.Accepted, Is.True, "embankment " + r.Reason);
            r = sim.Execute(new EnactPolicy(sim.State.Clock.SimTime, PolicyId.Tourism));
            while (r.Reason == RejectReason.CodeOfConduct) { sim.AdvanceTo(sim.State.Clock.SimTime + 24 * Hour); r = sim.Execute(new EnactPolicy(sim.State.Clock.SimTime, PolicyId.Tourism)); }
            Assert.That(r.Accepted, Is.True, "tourism " + r.Reason);
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + 13 * Hour); // after the hotel's checkout
            Ok(sim, new SetFeePreset(sim.State.Clock.SimTime, clinic.Id, 2));
            sim.State.Township.Events.Effects.Clear();
            EventRules.StartRecession(sim, EventRules.State(sim), sim.State.Clock.SimTime);
            sim.DrainEvents();
            File.WriteAllBytes(Town38Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
        }

        private static Business.Business Of(Simulation sim, string type)
        {
            return sim.State.Businesses.Businesses.First(b => b.Status != BusinessStatus.Closed && BusinessRules.TypeOf(sim, b).Id == type);
        }

        // Sprint 47: the four businesses, the waiting fee, the policy, the embankment and the recession load as they were, and the town carries on.
        [Test]
        public void Schema38_Town()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town38Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(Of(sim, "hardware_store").Hardware, Is.Not.Null);
            Assert.That(Of(sim, "dairy_farm").Dairy.Sheds.Count, Is.EqualTo(1));
            Assert.That(Of(sim, "private_clinic").NextFee, Is.EqualTo(3), "tomorrow's fee waits");
            Assert.That(Of(sim, "hotel").Hotel.NightsYesterday, Is.GreaterThan(0));
            Assert.That(PolicyRules.Holds(PolicyRules.Of(sim, PolicyId.Tourism)), Is.True);
            Assert.That(FloodRules.State(sim).Status, Is.Not.EqualTo(DistrictBuildStatus.None));
            Assert.That(EventRules.RecessionOn(sim), Is.True);
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");

            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
