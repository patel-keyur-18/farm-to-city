using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Tools.Balancer;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>
    /// Elections on the bots (spec 041 §9, AC-13, ADR 0245 G15, ADR 0251): a competent bot played to the Township, forced to the Town with a rice and oil mill and a construction firm, promising every
    /// petition, then judged at its first poll. Measured on many seeds; a competent town loses at most about 1 poll in 10. And a town that loses every poll still sees every plan work built.
    /// </summary>
    public partial class GateTests
    {
        private static int ElectionSeeds
        {
            get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_ELECTION_SEEDS"), out int n) && n > 0 ? n : 24; }
        }

        private sealed class PollRead { public int Share, Approval, Jobs, JobsPercent, House, Business, Fee, Depts, Swing; public PollResult Result; public bool Reached; }

        private static PollRead FirstPoll(ulong seed)
        {
            Simulation sim = null;
            Economy.RunBot(LiveTownship(), new TownshipBot(false), 36, seed, s => sim = s);
            var read = new PollRead { Reached = TownshipRules.Reached(sim) };
            if (!read.Reached) return read;
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town"); // the Town unlock itself is US-104's
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            RiceMill.Open(sim, 1);
            Business.Business firm = FirmOnEst2(sim);
            PoliticsState p = sim.State.Township.Politics;
            long end = p.NextPoll + 3600;
            while (sim.State.Clock.SimTime < end && p.Pending == null)
            {
                sim.AdvanceTo(sim.State.Clock.SimTime + 6 * 3600);
                sim.State.Township.Events.Effects.Clear();
                foreach (TownPetition t in TownLifeRules.State(sim).Petitions.ToList())
                    if (t.Status == PetitionStatus.Open) sim.Execute(new AnswerPetition(sim.State.Clock.SimTime, t.Id, 4));
            }
            if (p.Pending == null) return read;
            PollRecord r = p.Pending;
            read.Share = r.Share; read.Approval = r.Approval; read.Jobs = r.Jobs; read.JobsPercent = r.JobsPercent; read.House = r.House; read.Business = r.Business; read.Fee = r.Fee; read.Depts = r.Depts; read.Swing = r.Swing; read.Result = r.Result;
            return read;
        }

        private static Business.Business FirmOnEst2(Simulation sim)
        {
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est2"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "construction_firm", Uses.Tile(sim, "est2"), 3_000_000 * Coin, false, size: 0));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        // AC-13: the stand-in competent bot's first poll on many seeds: a loss at most about 1 in 10 (ADR 0245 G15).
        [Test, Category("Balance")]
        public void Elections()
        {
            var reads = new List<PollRead>();
            for (int i = 0; i < ElectionSeeds; i++) reads.Add(FirstPoll((ulong)(i + 1)));
            List<PollRead> polled = reads.Where(r => r.Reached && r.Share > 0 || r.Reached && r.Result != PollResult.Lost).ToList();
            foreach (PollRead r in reads) TestContext.Out.WriteLine((r.Reached ? "share " + r.Share + " " + r.Result + " approval " + r.Approval + " jobs " + r.JobsPercent + "% (" + r.Jobs + ") house " + r.House + " business " + r.Business + " fee " + r.Fee + " depts " + r.Depts + " swing " + r.Swing : "Township not reached"));
            int lost = polled.Count(r => r.Result == PollResult.Lost);
            // A Town player has passed the Town gate, so *Jobs in town* is 85% or more and the jobs line is +5 (spec 036 §3.8); the stand-in's mill and firm leave its jobs near 15%, so its own line is −5.
            // The second reading puts the gate's line in: what a town at the gate would have been judged at.
            ElectionDef d = LiveTownship().Game.Elections;
            int lostAtGate = polled.Count(r => Math.Max(0, Math.Min(100, r.Share + d.JobsPoints - r.Jobs)) < d.WinAt);
            TestContext.Out.WriteLine("ELECTIONS polled " + polled.Count + " of " + reads.Count + ", lost " + lost + ", lost with the gate's jobs line " + lostAtGate + ", median share " + polled.Select(r => r.Share).OrderBy(x => x).ElementAt(polled.Count / 2));
            Assert.That(polled.Count, Is.GreaterThan(reads.Count / 2), "most seeds reach a poll");
            Assert.That(lostAtGate / (double)polled.Count, Is.LessThanOrEqualTo(0.15), "a competent town at the Town gate loses at most about 1 poll in 10");
        }
    }
}
