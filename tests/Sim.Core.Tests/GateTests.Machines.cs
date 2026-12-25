using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Equipment;
using Sim.Core.Finance;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    public partial class GateTests
    {
        // ADR 0306 and 0308: no archetype bot owns a machine, so the operator rules are scripted here. The competent bot buys a tractor once it has 10,00,000 coins (it costs
        // 6,00,000), hires its driver and lets it work for neighbours after your fields (ADR 0299), over 40 seasons: the books stay exact, the machine is driven, and owning it makes the town no more than 20% richer
        // (FTC_SEEDS, default 4).
        [Test, Category("Balance")]
        public void MachineOwnerWithADriver()
        {
            string env = System.Environment.GetEnvironmentVariable("FTC_SEEDS");
            int seeds = env == null ? 4 : int.Parse(env);
            var worth = new long[seeds * 2];
            var driven = new int[seeds];
            SimConfig config = Live();
            Runs.Each(seeds * 2, k =>
            {
                bool owns = k % 2 == 1;
                Simulation last = null;
                Economy.RunBot(config, new VillageBot(false, "HMS"), 40, (ulong)(k / 2 + 1), sim =>
                {
                    last = sim;
                    if (!owns || sim.State.Equipment == null || sim.State.Clock.SimTime % 86_400 / 3600 != 9) return;
                    long t = sim.State.Clock.SimTime;
                    Machine m = sim.State.Equipment.Machines.FirstOrDefault();
                    if (m == null)
                    {
                        if (sim.State.Ledger.Cash > 10_00_000 * Money.Coin) sim.Execute(new BuyMachine(t, "tractor"));
                        return;
                    }
                    int kind = sim.Config.Game.Equipment.IndexOf("tractor");
                    if (OperatorRules.HiredFor(sim, kind) != null) { driven[k / 2]++; if (!m.HireOut) sim.Execute(new SetHireOut(t, m.Id, true)); return; } // days with a driver on the wage bill
                    long place = OperatorRules.Place(kind);
                    var a = sim.State.People.ApplicantsFor(place).FirstOrDefault();
                    if (a != null) sim.Execute(new OfferContract(t, a.Id));
                    else if (sim.State.People.PostAt(place) == null) sim.Execute(new PostJob(t, place, false));
                });
                Assert.That(last.State.Ledger.Reconcile(), Is.Null, "run " + k);
                worth[k] = Reporting.NetWorth(last).Total;
            });
            for (int i = 0; i < seeds; i++)
            {
                TestContext.Out.WriteLine("MACHINE seed " + (i + 1) + ": net worth " + worth[i * 2] / Money.Coin + " without, " + worth[i * 2 + 1] / Money.Coin + " with a tractor; days with a driver " + driven[i]);
                Assert.That(driven[i], Is.GreaterThanOrEqualTo(12), "seed " + (i + 1) + ": a driver was on the wage bill for at least three seasons");
                Assert.That(worth[i * 2 + 1], Is.LessThanOrEqualTo(worth[i * 2] * 12 / 10), "seed " + (i + 1) + ": no more than 20% richer");
            }
        }
    }
}
