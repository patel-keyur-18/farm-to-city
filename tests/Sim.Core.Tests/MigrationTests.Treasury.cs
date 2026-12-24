using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.People;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        // AC-16 (US-138, schema 19): a schema-18 town loads with a treasury that hasn't opened, hashing as it did; the Township then opens it
        // once, and the open treasury round-trips at 19 to the same hash.
        [Test]
        public void Schema18_Treasury()
        {
            Simulation sim = TreasuryTests.Start();
            Ok(sim, new BuildSchool(sim.State.Clock.SimTime));
            sim.AdvanceTo(sim.State.Clock.SimTime + 48 * Hour);
            Assert.That(sim.State.Treasury.Opened, Is.False);

            ChronicleTests.Forget(sim.State.Chronicle); // the Chronicle is schema 24: a schema-18 write can't hold it
            ForgetBazaar(sim); // so are the tailor's and carpenter's figures (schema 40)
            byte[] old = SaveCodec.Write(sim.State, sim.Config, Wall0, schema: 18);
            LoadResult r = SaveCodec.Read(old, sim.Config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.Treasury, Is.Not.Null, "the content has a treasury");
            Assert.That(r.State.Treasury.Opened, Is.False, "but nothing opened it in a schema-18 town");
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()), "an unopened treasury adds nothing to the hash");

            Simulation loaded = Simulation.FromState(sim.Config, r.State);
            Ok(loaded, new DebugNextEra());
            Assert.That(loaded.State.Treasury.Opened, Is.True);
            LoadResult again = SaveCodec.Read(SaveCodec.Write(loaded.State, sim.Config, Wall0), sim.Config, MinSchema);
            Assert.That(again.Error, Is.EqualTo(SaveError.None), again.Detail);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(loaded.State.ComputeHash()), "round-trips at schema 19");
            Assert.That(again.State.Treasury.Cash, Is.EqualTo(loaded.State.Treasury.Cash));
        }

        private static void ForgetBazaar(Simulation sim)
        {
            if (sim.State.Citizens != null) foreach (Sim.Core.People.Household x in sim.State.Citizens.Households) x.WantsFurniture = false;
            Sim.Core.Business.ShopsState s = sim.State.Shops;
            if (s == null) return;
            s.MoveInPieces = 0;
            for (int k = (int)Sim.Core.Definitions.ShopKind.Tailor; k < s.LostToday.Length; k++) s.LostToday[k] = s.LostSeason[k] = 0;
            foreach (Sim.Core.Business.Rival r in s.Rivals)
            {
                if (!Sim.Core.Business.BazaarRules.Is(r.Kind)) continue;
                r.LastArrivals = r.CustomersToday = r.SeasonServed = r.ChangedAt = 0;
                r.LastShare = Sim.Core.Maths.Fixed.Zero;
            }
        }
    }
}
