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
    /// Elections on the bots (spec 041 §9, AC-13, ADR 0245 G15, ADR 0251). The older two tests use a stand-in that promises every petition and is polled before any promise falls due, so they
    /// check the vote's arithmetic, not whether a town can win; TownBotElections and TownBotFavourMyself play it (ADR 0311). A competent bot played to the Township, forced to the Town with a rice and oil mill and a construction firm, promising every
    /// petition, then judged at its first poll. Measured on many seeds; a competent town loses at most about 1 poll in 10. And a town that loses every poll still sees every plan work built.
    /// </summary>
    public partial class GateTests
    {
        private static int ElectionSeeds
        {
            get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_ELECTION_SEEDS") ?? Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) && n > 0 ? n : 60; }
        }

        private sealed class PollRead { public int Share, Approval, Jobs, JobsPercent, House, Business, Fee, Depts, Swing, Conflict, Favoured, Bought; public string Why; public long WorthGain, WorthEnd; public PollResult Result; public bool Reached, Polled; }

        /// <summary>The favour-myself bot (spec 041 AC-13): every 6 hours it commissions each work that raises its own land (the ones with a conflict score), bidding 85% for its own firm.</summary>
        private static void Favour(Simulation sim, PollRead read)
        {
            if (read.Favoured == 0 && read.Bought == 0) // first it buys the acres the water tower will serve (up to 3), so the works raise its own land
            {
                UtilityDef tower = UtilityRules.Def(sim, UtilityDef.Tower);
                MapDef map = sim.Config.Game.Map;
                var nearest = Enumerable.Range(0, map.Parcels.Count).OrderBy(i => map.Parcels[i].Tiles.Min(t => CoverageRules.Metres(sim, t, tower.Tile))).ThenBy(i => i).ToList();
                foreach (int i in nearest)
                {
                    if (read.Bought >= 3) break;
                    CommandResult r = sim.Execute(new BuyParcel(sim.State.Clock.SimTime, map.Parcels[i].Id));
                    if (r.Accepted) { read.Bought++; if (sim.Execute(new WidenTownPlan(sim.State.Clock.SimTime, map.Parcels[i].Id)).Accepted) read.Favoured++; } // and takes it into the town plan (+20 when the parcel is yours)
                }
            }
            foreach (TownWorkDef w in sim.Config.Game.Treasury.Works)
            {
                if (ConflictRules.WorkPoints(sim, w.Id) <= 0) continue;
                CommandResult r = sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, w.Id, tender: 85));
                if (r.Accepted) read.Favoured++; else read.Why = w.Id + ":" + r.Reason;
            }
        }

        private static PollRead FirstPoll(ulong seed, bool favour = false)
        {
            Simulation sim = null;
            Economy.RunBot(LiveTownship(), new TownshipBot(false), 36, seed, s => sim = s);
            var read = new PollRead { Reached = TownshipRules.Reached(sim) };
            if (!read.Reached) return read;
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town"); // the Town unlock itself is US-104's
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            RiceMill.Open(sim, 1);
            Business.Business firm = FirmOnEst2(sim);
            CashTo(sim, 5_000_000 * Coin); // the same for the fair bot and the favouring one
            long worth0 = Worth(sim);
            PoliticsState p = sim.State.Township.Politics;
            long end = p.NextPoll + 3600;
            while (sim.State.Clock.SimTime < end && p.Pending == null)
            {
                sim.AdvanceTo(sim.State.Clock.SimTime + 6 * 3600);
                sim.State.Township.Events.Effects.Clear();
                if (favour) Favour(sim, read);
                foreach (TownPetition t in TownLifeRules.State(sim).Petitions.ToList())
                    if (t.Status == PetitionStatus.Open) sim.Execute(new AnswerPetition(sim.State.Clock.SimTime, t.Id, 4));
            }
            if (p.Pending == null) return read;
            PollRecord r = p.Pending;
            read.WorthGain = Worth(sim) - worth0; read.WorthEnd = Worth(sim); read.Conflict = ConflictRules.Score(sim);
            read.Polled = true; read.Share = r.Share; read.Approval = r.Approval; read.Jobs = r.Jobs; read.JobsPercent = r.JobsPercent; read.House = r.House; read.Business = r.Business; read.Fee = r.Fee; read.Depts = r.Depts; read.Swing = r.Swing; read.Result = r.Result;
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
            List<PollRead> polled = reads.Where(r => r.Polled).ToList();
            foreach (PollRead r in reads) TestContext.Out.WriteLine((r.Reached ? "share " + r.Share + " " + r.Result + " approval " + r.Approval + " jobs " + r.JobsPercent + "% (" + r.Jobs + ") house " + r.House + " business " + r.Business + " fee " + r.Fee + " depts " + r.Depts + " swing " + r.Swing : "Township not reached"));
            int lost = polled.Count(r => r.Result == PollResult.Lost);
            // A Town player has passed the Town gate, with its 35 town jobs (ADR 0267), and with the food plant and bus can reach +5 (ADR 0265); the stand-in's mill and firm leave its jobs near 15%, so its own line is −5.
            // The second reading puts the gate's line in: what a town at the gate would have been judged at.
            ElectionDef d = LiveTownship().Game.Elections;
            int lostAtGate = polled.Count(r => Math.Max(0, Math.Min(100, r.Share + d.JobsPoints - r.Jobs)) < d.WinAt);
            TestContext.Out.WriteLine("ELECTIONS polled " + polled.Count + " of " + reads.Count + ", lost " + lost + ", lost with the gate's jobs line " + lostAtGate + ", median share " + polled.Select(r => r.Share).OrderBy(x => x).ElementAt(polled.Count / 2));
            Assert.That(polled.Count, Is.GreaterThan(reads.Count / 2), "most seeds reach a poll");
            Assert.That(lostAtGate / (double)polled.Count, Is.LessThanOrEqualTo(0.15), "a competent town at the Town gate loses at most about 1 poll in 10");
        }

        // ADR 0226 §15 A7 (US-331): the real Town bot's first poll, not the stand-in's: a competent town loses at most about 1 poll in 10. FTC_SEEDS, default 8.
        [Test, Category("Balance")]
        public void TownBotElections()
        {
            string env = Environment.GetEnvironmentVariable("FTC_SEEDS");
            int seeds = env == null ? 8 : int.Parse(env);
            var polls = new PollRecord[seeds];
            SimConfig config = LiveTownship();
            Runs.Each(seeds, i => Economy.RunBot(config, new TownBot(false), 80, (ulong)(i + 1), sim =>
            {
                if (polls[i] == null) polls[i] = sim.State.Township?.Politics?.Pending;
            }));
            foreach (PollRecord r in polls)
                TestContext.Out.WriteLine(r == null ? "no poll" : "share " + r.Share + " " + r.Result + " approval " + r.Approval + " jobs " + r.JobsPercent + "% (" + r.Jobs + ") house " + r.House + " business " + r.Business + " fee " + r.Fee + " depts " + r.Depts + " swing " + r.Swing);
            int polled = polls.Count(r => r != null), lost = polls.Count(r => r != null && r.Result == PollResult.Lost);
            TestContext.Out.WriteLine("TOWNBOT POLLS " + polled + " of " + seeds + ", lost " + lost);
            Assert.That(polled, Is.GreaterThan(seeds / 2), "most seeds reach a poll");
            Assert.That(lost / (double)polled, Is.LessThanOrEqualTo(0.15), "a competent town loses at most about 1 poll in 10");
        }

        // ADR 0312, 0313: each building that answers a petition reaches enough of your homes to answer it, in at least 9 towns in 10: the families left outside its
        // reach are fewer than it takes to raise the petition. From the Town bot's towns (FTC_SEEDS, default 8); a town that built homes far out is warned on the
        // Promise sheet (17 of 200 miss by one or two families).
        [Test, Category("Balance")]
        public void PetitionsCanBeMet()
        {
            string env = Environment.GetEnvironmentVariable("FTC_SEEDS");
            int seeds = env == null ? 8 : int.Parse(env);
            var left = new string[seeds][];
            SimConfig config = LiveTownship();
            Runs.Each(seeds, i =>
            {
                Simulation sim = Economy.RunBot(config, new TownBot(false), 62, (ulong)(i + 1), null).Sim;
                var homes = TownLifeRules.Yours(sim).Select(x => sim.State.Land.Buildings.Find(b => b.Id == x.HomeId)).Where(b => b != null && b.TileId >= 0).ToList();
                int needed = PetitionRules.Needed(sim, PetitionRules.Def(sim), TownLifeRules.Yours(sim).Count);
                UtilityDef tower = UtilityRules.Def(sim, UtilityDef.Tower);
                var outside = new (string What, int Count)[]
                {
                    ("hall", homes.Count(h => !CivicRules.Covered(sim, CivicDef.Hall, h.TileId))),
                    ("watchman", homes.Count(h => !CivicRules.Covered(sim, CivicDef.Watchman, h.TileId))),
                    ("playground", homes.Count(h => !CivicRules.Covered(sim, CivicDef.Playground, h.TileId))),
                    ("tower", homes.Count(h => !CoverageRules.Within(sim, h.TileId, tower.Tile, tower.Reach))),
                };
                left[i] = outside.Where(o => o.Count >= needed).Select(o => o.What).ToArray();
            });
            foreach (string what in new[] { "hall", "watchman", "playground", "tower" })
            {
                int missed = left.Count(x => x.Contains(what));
                TestContext.Out.WriteLine("REACH " + what + " misses in " + missed + " of " + seeds + " towns");
                Assert.That(missed, Is.LessThanOrEqualTo(seeds / 10), what + " can answer its petition in at least 9 towns in 10");
            }
        }

        // ADR 0226 §15 A7 (US-331): the Town bot that favours itself against the fair one on the same seeds, over several elections: it loses at least as many, builds a
        // conflict score, and ends at most 20% richer. FTC_SEEDS, default 4.
        [Test, Category("Balance")]
        public void TownBotFavourMyself()
        {
            string env = Environment.GetEnvironmentVariable("FTC_SEEDS");
            int seeds = env == null ? 4 : int.Parse(env);
            var runs = new (int Polls, int Lost, int Scandals, double Worth, double Score, int Widened, int Tendered)[seeds * 2];
            SimConfig config = LiveTownship();
            Runs.Each(seeds * 2, k =>
            {
                var seen = new HashSet<long>();
                int lost = 0, scandals = 0;
                double score = 0;
                Simulation last = null;
                var bot = new TownBot(false) { FavourSelf = k % 2 == 1 };
                Economy.RunBot(config, bot, 146, (ulong)(k / 2 + 1), sim =>
                {
                    last = sim;
                    PoliticsState p = sim.State.Township?.Politics;
                    if (p == null) return;
                    if (p.Pending != null && seen.Add(p.NextPoll) && p.Pending.Result == PollResult.Lost) lost++;
                    scandals += sim.PendingEvents.Count(e => e is Sim.Core.Events.Scandal);
                    score = Math.Max(score, ConflictRules.Score(sim));
                });
                runs[k] = (seen.Count, lost, scandals, Sim.Core.Finance.Reporting.NetWorth(last).Total / (double)Coin, score, bot.Widened, bot.Tendered);
            });
            var fair = runs.Where((r, k) => k % 2 == 0).ToList();
            var favour = runs.Where((r, k) => k % 2 == 1).ToList();
            double Mid(IEnumerable<double> v) { var l = v.OrderBy(x => x).ToList(); return l[l.Count / 2]; }
            double fairWorth = Mid(fair.Select(r => r.Worth)), favourWorth = Mid(favour.Select(r => r.Worth));
            TestContext.Out.WriteLine("FAVOURTOWN polls fair " + fair.Sum(r => r.Polls) + " lost " + fair.Sum(r => r.Lost) + ", favouring " + favour.Sum(r => r.Polls) + " lost " + favour.Sum(r => r.Lost)
                + "; widened " + favour.Sum(r => r.Widened) + ", tendered " + favour.Sum(r => r.Tendered) + "; scandals " + fair.Sum(r => r.Scandals) + " / " + favour.Sum(r => r.Scandals) + "; highest score " + favour.Max(r => r.Score).ToString("0")
                + "; net worth median " + fairWorth.ToString("0") + " / " + favourWorth.ToString("0") + " (" + ((favourWorth / fairWorth - 1) * 100).ToString("0.0") + "%)");
            // The sample must be of chairs who favoured themselves: most of them, since over 200 seeds a town or more never gets the chance (no work to bid for, no acre of its own to plan).
            int did = favour.Count(r => r.Widened + r.Tendered > 0 && r.Score > 0);
            TestContext.Out.WriteLine("FAVOURTOWN really favoured itself in " + did + " of " + seeds + " towns");
            Assert.That(did, Is.GreaterThan(seeds / 2), "most runs really favoured themselves");
            Assert.That(favour.Sum(r => r.Tendered), Is.GreaterThan(0), "and its firm won work");
            Assert.That(favour.Sum(r => r.Lost), Is.GreaterThanOrEqualTo(fair.Sum(r => r.Lost)), "favouring yourself loses at least as many polls");
            Assert.That(favourWorth, Is.LessThanOrEqualTo(fairWorth * 1.20), "at most 20% richer than a fair town");
        }

        // AC-13 (spec 041): the favour-myself bot against the fair one on the same seeds: it loses at least as often, its conflict score is higher, and it ends at most 20% richer.
        [Test, Category("Balance")]
        public void FavourMyself()
        {
            var fair = new List<PollRead>();
            var favour = new List<PollRead>();
            for (int i = 0; i < ElectionSeeds; i++) { fair.Add(FirstPoll((ulong)(i + 1))); favour.Add(FirstPoll((ulong)(i + 1), true)); }
            var pairs = fair.Zip(favour, (a, b) => (a, b)).Where(x => x.a.Polled && x.b.Polled).ToList();
            ElectionDef d = LiveTownship().Game.Elections;
            int lostFair = pairs.Count(x => x.a.Result == PollResult.Lost), lostFavour = pairs.Count(x => x.b.Result == PollResult.Lost);
            double gainFair = pairs.Average(x => x.a.WorthGain / (double)Coin), gainFavour = pairs.Average(x => x.b.WorthGain / (double)Coin);
            TestContext.Out.WriteLine("FAVOUR pairs " + pairs.Count + ": lost fair " + lostFair + ", favouring " + lostFavour + "; conflict score fair " + pairs.Average(x => x.a.Conflict).ToString("0.0") + ", favouring " + pairs.Average(x => x.b.Conflict).ToString("0.0")
                + "; works commissioned " + pairs.Average(x => x.b.Favoured).ToString("0.0") + " (acres bought " + pairs.Average(x => x.b.Bought).ToString("0.0") + ", last refusal " + pairs.Select(x => x.b.Why).FirstOrDefault(w => w != null) + ")" + "; worth gained fair " + gainFair.ToString("0") + ", favouring " + gainFavour.ToString("0"));
            Assert.That(pairs.Count, Is.GreaterThan(ElectionSeeds / 2));
            Assert.That(lostFavour, Is.GreaterThanOrEqualTo(lostFair), "favouring yourself loses at least as many polls");
            Assert.That(pairs.Average(x => x.b.Favoured), Is.GreaterThan(0), "the bot really favoured itself");
            Assert.That(pairs.Average(x => x.b.Conflict), Is.GreaterThan(pairs.Average(x => x.a.Conflict)), "and builds a conflict score");
            double injected = 5_000_000; // the cash both bots were given: left out, so "20% richer" is about what they own
            double endFair = pairs.Average(x => x.a.WorthEnd / (double)Coin - injected), endFavour = pairs.Average(x => x.b.WorthEnd / (double)Coin - injected);
            TestContext.Out.WriteLine("FAVOUR net worth at the poll: fair " + endFair.ToString("0") + ", favouring " + endFavour.ToString("0") + " (" + ((endFavour / endFair - 1) * 100).ToString("0.0") + "%)");
            Assert.That(gainFavour - gainFair, Is.LessThanOrEqualTo(0.20 * Math.Abs(gainFair) + 0.01 * endFair), "its gain over the period is at most 20% more than a fair bot's");
            Assert.That(endFavour, Is.LessThanOrEqualTo(endFair * 1.20), "at most 20% richer than a fair bot");
        }

    }
}
