using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The rival chair on screen (spec 041 §3.5 to §3.7, US-310, Preview 34; AC-8 to AC-12): the lost count, the Town life rows, the council hall, the greyed sheets, the cards, the Whys, the away row, the bell and the way back.</summary>
    public class RivalViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("rival.").And.Not.Contain("election."));
        }

        // Screen 1: the lost count names the rival, why, and what stays yours.
        [Test]
        public void LostCount()
        {
            Simulation sim = Situations.Elections();
            PollRecord r = sim.State.Township.Politics.Pending;
            r.Result = PollResult.Lost;
            r.Rival = 0;
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ElectionSheet.Count(ctx);
            string banner = vm.Lines.Single(l => l.Banner).Label;
            Assert.That(banner, Does.StartWith("Lost. Harbans Lal, the tax-cutter, takes the chair: taxes were your weakest line.").And.Contain("You keep your farm, businesses and land."));
            Words(ctx, vm);
            Assert.That(vm.Actions.Single().Label, Is.EqualTo("Understood"));
            Assert.That(ElectionRules.InOpposition(sim), Is.False, "nothing changes until the count is seen");
        }

        // Screens 2 and 7: Town life in opposition, the chair and the motion rows, each with a Why?.
        [Test]
        public void TownLifeInOpposition()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Build(ctx, TreasurySheet.LifeTab);
            int header = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "The next election");
            Assert.That(vm.Lines.Skip(header + 1).Take(4).Select(l => l.Label), Is.EqualTo(new[] { "If the election were today", "Next poll", "The chair", "No-confidence motion" }));
            LineVm today = vm.Lines[header + 1], chair = vm.Lines[header + 3], motion = vm.Lines[header + 4];
            Assert.That(today.Note, Does.StartWith("100 − the rival's ").And.Contain("for your name as an employer"));
            Assert.That(chair.Value, Is.EqualTo("Harbans Lal"));
            Assert.That(chair.Note, Does.StartWith("tax-cutter · since ").And.Contain("neutral council"));
            Assert.That(motion.Value, Is.EqualTo("in 8 seasons"));
            Words(ctx, vm);
            WhyVm why = WhyView.Build(ctx, chair.WhyKey, chair.WhyId);
            WhyTests.AssertWords("chair", why);
            Assert.That(why.Title, Is.EqualTo("The chair"));
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("You lost with").And.Contain("Your weakest line").And.Contain("If the poll were today"));
            WhyVm m = WhyView.Build(ctx, motion.WhyKey, motion.WhyId);
            WhyTests.AssertWords("motion", m);
            Assert.That(WhyView.Build(ctx, today.WhyKey, today.WhyId).Rows.Select(r => r.Label), Does.Contain("100 minus the rival's share").And.Contain("Your name as an employer (reputation 62, 1 for each 2)"));
        }

        // Screen 3 and 4: the council hall's section, the greyed taxes and policies and budget.
        [Test]
        public void HallAndGreyedSheets()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm hall = FieldSheets.ForTile(ctx, sim.Config.Game.Map.Places.First(p => p.Kind == "council_hall").Tile);
            Assert.That(hall.Lines.Select(l => l.Label), Does.Contain("Harbans Lal holds the chair").And.Contain("The rival's rates").And.Contain("The council plan").And.Contain("The watchman's post").And.Contain("The highway junction"));
            Assert.That(hall.Lines.Single(l => l.Label == "The rival's rates").Value, Does.Match(@"^1\.2% · 7% · 0%$").Or.Contain("·"));
            LineVm post = hall.Lines.Single(l => l.Label == "The watchman's post");
            Assert.That(post.Action.Label, Is.EqualTo("Pay the share"));
            Assert.That(post.Note, Does.StartWith("Next · ").And.Contain("starts when Harbans Lal has the cash"));
            ActionVm motion = hall.Actions.Single(a => a.Id == "motion");
            Assert.That(motion.Enabled, Is.False);
            Assert.That(motion.Detail, Is.EqualTo("in 8 seasons"));
            Words(ctx, hall);
            foreach (SheetVm vm in new[] { TaxSheet.Build(ctx), PolicySheet.Build(ctx), TreasurySheet.Build(ctx) })
            {
                Assert.That(vm.Lines.Any(l => l.Banner && l.Label.StartsWith("Harbans Lal holds the chair. Taxes, policies and the budget are the chair's until the next poll")), Is.True, vm.Title);
                Words(ctx, vm);
            }
            // Sprint 51, A6: no slider that moves and sets nothing: the rate, what it raises and a greyed button with the reason.
            foreach (string tax in new[] { "House tax", "Business tax", "Market fee" })
            {
                LineVm line = TaxSheet.Build(ctx).Lines.Single(l => l.Label == tax);
                Assert.That(line.Amount, Is.Null, tax);
                Assert.That(line.Value, Does.Contain("%"), tax);
                Assert.That(line.Action.Enabled, Is.False);
                Assert.That(line.Action.DisabledReason, Is.EqualTo("Not yours while Harbans Lal holds the chair."));
            }
        }

        // Screen 5 and 6: the junction's ways to pay and the pay-the-share card.
        [Test]
        public void PayTheShare()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            int tile = HighwayRules.Def(sim).Tile;
            SheetVm vm = FieldSheets.ForTile(ctx, tile);
            LineVm town = vm.Lines.Single(l => l.Label == "Town money");
            Assert.That(town.Note, Does.Contain("Harbans Lal holds the chair"));
            Assert.That(town.Action.Enabled, Is.False);
            LineVm pay = vm.Lines.Single(l => l.Label == "Pay the council's share yourself");
            Command c = pay.Action.Create(Now(sim));
            Assert.That(c, Is.InstanceOf<PayPlanShare>());
            ConfirmCardVm card = ConfirmCards.For(ctx, c);
            Assert.That(card.Title, Is.EqualTo("Pay the council's share?"));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "You give the town", "Your cash after", "The district starts", "Harbans Lal's start this year" }));
            Assert.That(card.Rows[0].Value, Is.EqualTo(ctx.Fmt.Coins(TreasuryRules.WorkCost(sim, "highway_junction"))));
            Assert.That(card.Rows[3].Value, Is.EqualTo("still theirs"));
            Assert.That(card.Warning, Does.Contain("It does not use Harbans Lal's one start for the year."));
            Assert.That(card.GoLabel, Does.StartWith("Pay "));
            Assert.That(sim.Execute(c).Accepted, Is.True);
            Assert.That(HighwayRules.Status(sim), Is.EqualTo(JunctionStatus.Building));
        }

        // Screen 8 and 9: the motion's card and the bell once it can be filed.
        [Test]
        public void TheMotion()
        {
            Simulation sim = Situations.Opposed();
            long nine = 9 * sim.Clock.SecondsPerSeason;
            if (Now(sim) < nine + 3600) sim.AdvanceTo(nine + 3600); // out for 8 seasons already
            PoliticsState p = sim.State.Township.Politics;
            p.OutSince = 1;
            p.Shares.Clear();
            p.Shares.Add(43);
            p.Shares.Add(41);
            sim.State.People.Reputation = 62;
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(Alerts.Build(ctx).Select(a => a.Text), Has.Some.StartsWith("You can file a motion. Harbans Lal's share fell under 45 twice running"));
            ActionVm file = FieldSheets.ForTile(ctx, sim.Config.Game.Map.Places.First(p => p.Kind == "council_hall").Tile).Actions.Single(a => a.Id == "motion");
            Assert.That(file.Enabled, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ctx, file.Create(Now(sim)));
            Assert.That(card.Title, Is.EqualTo("File a motion of no confidence?"));
            Assert.That(card.Rows.Select(r => r.Value), Is.EqualTo(new[] { "43 and 41", "under 45", "62 (55 needed)", "you take the chair at the next close" }));
            Assert.That(card.GoLabel, Is.EqualTo("File the motion"));
            Assert.That(sim.Execute(file.Create(Now(sim))).Accepted, Is.True);
            Assert.That(TreasurySheet.Build(ViewKit2.Context(sim), TreasurySheet.LifeTab).Lines.Single(l => l.Label == "No-confidence motion").Value, Does.StartWith("filed"));
        }

        // Screen 10: what the chair did while you were away.
        [Test]
        public void AwayRow()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            var e = new RivalActed(Now(sim), 0, true, 1, 0, "watchman_post", false);
            LineVm row = TownAway.Rows(ctx, new SimEvent[] { e }).Single(l => l.Label == "The council under Harbans Lal");
            Assert.That(row.Note, Does.StartWith("Set the house tax at").And.Contain("ended 1 policy").And.Contain("started the watchman's post").And.EndWith("."));
        }

        // Screen 11: the count when you win the chair back, and the chronicle's two lines.
        [Test]
        public void WonBack()
        {
            Simulation sim = Situations.Opposed();
            PoliticsState p = sim.State.Township.Politics;
            p.Pending = new PollRecord { Close = Now(sim), Chair = 0, Rival = -1, RivalShare = 47, Reputation = 6, Swing = -1, Share = 58, Result = PollResult.Neutral, Approval = 50 };
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ElectionSheet.Count(ctx);
            Assert.That(vm.Lines.Select(l => l.Label), Is.EqualTo(new[] { "100 − the rival's share, 47", "Your name as an employer, 62", "The swing", "Your share", "Won. You have the chair again, with a neutral council until the next poll. Approval starts at 50. Harbans Lal's taxes and policies stand until you change them." }));
            Words(ctx, vm);
            WhyTests.AssertWords("count", WhyView.Build(ctx, ElectionSheet.Why, ElectionSheet.TheCount));
            Assert.That(sim.Execute(vm.Actions.Single().Create(Now(sim))).Accepted, Is.True);
            Assert.That(ElectionRules.InOpposition(sim), Is.False);
            string[] lines = sim.State.Chronicle.Entries.Where(e => e.Kind == Sim.Core.Definitions.ChronicleKind.PollHeld).Select(e => ChronicleWords.Line(ctx, e)).ToArray();
            Assert.That(lines.Last(), Does.StartWith("The chair is won back: 58 of 100 against Harbans Lal."));
            Assert.That(lines.Any(x => x.StartsWith("The chair is lost: 42 of 100. Harbans Lal, the tax-cutter, takes the chair.")), Is.True);
        }

        // A carried motion: the away row and the Chronicle's line.
        [Test]
        public void MotionCarriedWords()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(TownAway.Rows(ctx, new SimEvent[] { new MotionCarried(Now(sim), 0, 41) }).Single().Value, Does.Contain("Your motion carried at the close"));
            var entry = new Sim.Core.History.ChronicleEntry();
            typeof(Sim.Core.History.ChronicleEntry).GetProperty("Kind").GetSetMethod(true).Invoke(entry, new object[] { Sim.Core.Definitions.ChronicleKind.PollHeld });
            typeof(Sim.Core.History.ChronicleEntry).GetProperty("B").GetSetMethod(true).Invoke(entry, new object[] { Sim.Core.History.ChronicleRules.MotionResult });
            typeof(Sim.Core.History.ChronicleEntry).GetProperty("Id").GetSetMethod(true).Invoke(entry, new object[] { "taxCutter" });
            Assert.That(ChronicleWords.Line(ctx, entry), Is.EqualTo("The chair is won back by a motion of no confidence against Harbans Lal. The council is neutral."));
        }

        // Review minor 3: a poll lost to the rival who already holds the chair reads "stays lost", not "takes the chair".
        [Test]
        public void KeptLine()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            var entry = new Sim.Core.History.ChronicleEntry();
            var t = typeof(Sim.Core.History.ChronicleEntry);
            t.GetProperty("Kind").GetSetMethod(true).Invoke(entry, new object[] { Sim.Core.Definitions.ChronicleKind.PollHeld });
            t.GetProperty("A").GetSetMethod(true).Invoke(entry, new object[] { 38L });
            t.GetProperty("B").GetSetMethod(true).Invoke(entry, new object[] { Sim.Core.History.ChronicleRules.KeptResult });
            t.GetProperty("Id").GetSetMethod(true).Invoke(entry, new object[] { "taxCutter" });
            Assert.That(ChronicleWords.Line(ctx, entry), Is.EqualTo("The chair stays lost: 38 of 100. Harbans Lal keeps it."));
        }

        // Review I7: in opposition the bell leaves out the petitions and the planner's line (they ask for the chair's powers).
        [Test]
        public void NothingToDoInOpposition()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(Alerts.Build(ctx).Select(a => a.Text), Has.None.Contain("petition").IgnoreCase);
            Assert.That(AdvisorWords.Planner(ctx), Is.Null);
        }

        // Spec 041 §3.7: the day before a poll in opposition says the chair is yours to win.
        [Test]
        public void TomorrowInOpposition()
        {
            Simulation sim = Situations.Opposed();
            sim.AdvanceTo(sim.State.Township.Politics.NextPoll - 2 * 86_400 + 3600);
            Assert.That(Alerts.Build(ViewKit2.Context(sim)).Select(a => a.Text), Has.Some.StartsWith("The chair is yours to win: the poll is tomorrow."));
        }

        [Test]
        public void ReadOnly()
        {
            Simulation sim = Situations.Opposed();
            ViewContext ctx = ViewKit2.Context(sim);
            ulong hash = sim.State.ComputeHash();
            TreasurySheet.Build(ctx, TreasurySheet.LifeTab);
            FieldSheets.ForTile(ctx, sim.Config.Game.Map.Places.First(p => p.Kind == "council_hall").Tile);
            ConfirmCards.For(ctx, new PayPlanShare(Now(sim), "highway_junction"));
            Alerts.Build(ctx);
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash));
        }
    }
}
