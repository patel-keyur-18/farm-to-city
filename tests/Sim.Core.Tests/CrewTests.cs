using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.People;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A crew (spec 038 §3.1, G1): the head you hire, townspeople by themselves, neighbours for the rest.</summary>
    public class CrewTests
    {
        /// <summary>A Town where only the people this test adds are looking for work.</summary>
        private static Simulation Jobless(int adults)
        {
            Simulation sim = Uses.Town();
            foreach (Citizen c in sim.State.Citizens.Citizens) if (HouseholdRules.WorksOutside(sim, c)) c.Job = CitizenJob.Retired;
            for (int i = 0; i < adults; i++) KiranaTests.Family(sim, InvoiceTests.FreeTile(sim), 20_000, 30);
            return sim;
        }

        // AC-1: 4 jobless adults and a small mill: 6 posts, the head, 4 from your town and 1 from a neighbouring village.
        [Test]
        public void Fill()
        {
            Simulation sim = Jobless(4);
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Day(sim, b);
            Assert.That(CrewRules.Posts(sim, b), Is.EqualTo(6));
            Assert.That(b.Crewed.Members.Count, Is.EqualTo(4));
            foreach (long id in b.Crewed.Members)
            {
                Citizen c = sim.State.Citizens.Citizen(id);
                Assert.That((c.Job, c.Employer), Is.EqualTo((CitizenJob.Business, b.Id)));
            }
            int Metres(long id) { long home = sim.State.Citizens.Household(sim.State.Citizens.Citizen(id).HouseholdId).HomeId; return ShopRules.Between(sim, b.TileId, sim.State.Land.Buildings.Find(h => h.Id == home).TileId); }
            Assert.That(b.Crewed.Members.Select(Metres), Is.Ordered, "the nearest home first");
        }

        // AC-1: townspeople in the crew count as jobs in town; the neighbour does not.
        [Test]
        public void JobsInTown()
        {
            Simulation sim = Jobless(4);
            HouseholdRules.Jobs(sim, out int before, out _);
            Business.Business b = RiceMill.Open(sim, head: false);
            RiceMill.Day(sim, b);
            HouseholdRules.Jobs(sim, out int after, out _);
            Assert.That(after - before, Is.EqualTo(4));
        }

        // AC-2: a crew member who goes elsewhere leaves; the post is refilled at 6:00.
        [Test]
        public void Leaving()
        {
            Simulation sim = Jobless(5);
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Day(sim, b);
            Assert.That(b.Crewed.Members.Count, Is.EqualTo(5), "all five");
            long gone = b.Crewed.Members[0];
            sim.State.Citizens.Citizen(gone).Job = CitizenJob.Retired;
            KiranaTests.Family(sim, InvoiceTests.FreeTile(sim), 20_000, 40);
            RiceMill.Day(sim, b);
            Assert.That(b.Crewed.Members, Does.Not.Contain(gone));
            Assert.That(b.Crewed.Members.Count, Is.EqualTo(5));
        }

        // AC-2: the crew is one wage line, posts less the head × 27,000, paid upfront; each townsperson's household earns a post's wage.
        [Test]
        public void Wage()
        {
            Simulation sim = Jobless(4);
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Day(sim, b);
            sim.DrainEvents();
            sim.AdvanceTo(BusinessTests.NextClose(sim) + 60);
            long line = b.Ledger.Entries.Last(e => e.DescriptionKey == "ledger.crewWages").Postings.Where(p => p.Account == Account.HiredLabour).Sum(p => p.Amount);
            Assert.That(line, Is.EqualTo(5 * MarketRules.Indexed(sim, 27_000 * Coin)));
            Citizen member = sim.State.Citizens.Citizen(b.Crewed.Members[0]);
            Assert.That(sim.State.Citizens.Household(member.HouseholdId).Income, Is.EqualTo(MarketRules.Indexed(sim, 27_000 * Coin)));
        }
    }
}
