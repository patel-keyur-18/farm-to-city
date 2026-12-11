using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>The mills (spec 038 §3.3; spec 016 §3.5c).</summary>
    public class MillTests
    {
        // Spec 038 AC-17 (G13): neither mill takes grain a forward contract you accepted still needs.
        [Test]
        public void ContractGrain()
        {
            Simulation sim = ForwardKit.WithOffers();
            Contract c = ForwardKit.Accept(sim, "wheat");
            CashTo(sim, 500_000_00);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "flour_mill", HomeTile, 150_000_00, true));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, b.OpenHour, b.CloseHour, b.Fee, 400_000, false));
            int wheat = ForwardKit.Good(sim, "wheat");
            sim.State.Market.Stock[wheat] = c.Left + 100_000;

            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * 86_400);

            // What the mill itself took (the kitchen eats from the store too, so the store alone can't tell).
            Assert.That(b.OwnSeason, Is.GreaterThan(0), "it milled what was spare");
            Assert.That(b.OwnSeason, Is.LessThanOrEqualTo(100_000), "never the contract's wheat");
        }
    }
}
