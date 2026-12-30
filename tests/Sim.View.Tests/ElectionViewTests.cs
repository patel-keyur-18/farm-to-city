using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The election on screen (spec 041 §3.1–§3.4, US-164, Preview 33; AC-1 to AC-5, AC-14, AC-15): the Town life section, the count, the code of conduct, the policies' limit, the grant and the Whys.</summary>
    public class ElectionViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("election."));
        }

        // Screen 1 and 2 and 3: three rows above approval, each number with a Why?.
        [Test]
        public void TownLifeSection()
        {
            Simulation sim = Situations.Estate();
            sim.AdvanceTo(Now(sim) + 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TreasurySheet.Build(ctx, TreasurySheet.LifeTab);
            int header = vm.Lines.FindIndex(l => l.IsHeader && l.Label == "The next election");
            Assert.That(header, Is.GreaterThanOrEqualTo(0));
            Assert.That(vm.Lines.Skip(header + 1).Take(3).Select(l => l.Label), Is.EqualTo(new[] { "If the election were today", "Next poll", "Council" }));
            LineVm today = vm.Lines[header + 1], next = vm.Lines[header + 2], council = vm.Lines[header + 3];
            Assert.That(today.Value, Does.Match(@"^\d+ · (safe|close|behind)$"));
            Assert.That(today.Note, Does.Contain("before the swing of up to 5 either way"));
            Assert.That(next.Value, Does.StartWith("end of "));
            Assert.That(next.Note, Does.Contain("the day before, the code of conduct holds"));
            Assert.That(council.Value, Is.EqualTo("Neutral"));
            Assert.That(council.Note, Is.EqualTo("3 policies at once · today's tax ceilings"));
            Words(ctx, vm);
            WhyVm why = WhyView.Build(ctx, today.WhyKey, today.WhyId);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Approval").And.Contain("Your share before the swing"));
            Assert.That(WhyView.Build(ctx, council.WhyKey, council.WhyId).Rows.Select(r => r.Label), Does.Contain("Policies at once").And.Contain("Regional grant"));
            ulong hash = sim.State.ComputeHash();
            TreasurySheet.Build(ctx, TreasurySheet.LifeTab);
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash), "read only");
        }

        // Screen 12: from the Town the Town sheet's employment row is Jobs in town, with its Why?.
        [Test]
        public void JobsRow()
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = TownSheet.Build(ctx, TownSheet.ByHappiness);
            LineVm row = vm.Lines.Single(l => l.Label == "Jobs in town");
            Assert.That(row.Value, Does.EndWith("%"));
            Assert.That(row.Note, Does.Match(@"^\d+ of \d+ workers have a town job$"));
            WhyVm why = WhyView.Build(ctx, row.WhyKey, row.WhyId);
            WhyTests.AssertWords("jobs", why);
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Farm hands").And.Contain("Still looking"));
        }

        // Screens 5, 6 to 8: a bell alert for the count; the count's sheet, a line each with its Why?, and the result applied when it is seen.
        [Test]
        public void TheCount()
        {
            Simulation sim = Situations.Elections();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(Alerts.Build(ctx).Select(a => a.Text), Has.Some.StartsWith("The count is in"));
            Assert.That(TreasurySheet.Build(ctx, TreasurySheet.LifeTab).Lines.Any(l => l.Label == "The count is in" && l.Action != null && l.Action.Label == "See the count"), Is.True);
            SheetVm count = ElectionSheet.Count(ctx);
            Assert.That(count.Title, Is.EqualTo("The count"));
            Assert.That(count.Lines.Select(l => l.Label), Does.Contain("Approval").And.Contain("The swing").And.Contain("Your share"));
            Assert.That(count.Lines.Where(l => !l.Banner).All(l => l.WhyKey == ElectionSheet.Why), Is.True, "each line is the count's Why?");
            Words(ctx, count);
            PollRecord r = sim.State.Township.Politics.Pending;
            Assert.That(count.Lines.Single(l => l.Label == "Your share").Value, Is.EqualTo(r.Share + " · " + (r.Result == PollResult.Lost ? "lost" : "won")));
            WhyVm why = WhyView.Build(ctx, ElectionSheet.Why, ElectionSheet.TheCount);
            Assert.That(why.Title, Is.EqualTo("The count"));
            Assert.That(why.Rows.Select(w => w.Label), Has.Some.StartsWith("The swing"));

            ActionVm see = count.Actions.Single();
            Assert.That(see.Enabled, Is.True);
            Assert.That(see.Create(Now(sim)), Is.InstanceOf<SeeCount>());
            Assert.That(sim.Execute(see.Create(Now(sim))).Accepted, Is.True);
            Assert.That(Alerts.Build(ViewKit2.Context(sim)).Select(a => a.Text), Has.None.StartsWith("The count is in"));
            Assert.That(ElectionSheet.Count(ViewKit2.Context(sim)).Lines, Has.Count.EqualTo(0).Or.Empty, "nothing waits any more");
        }

        // Each result's words: the council's mood and what it gives; hostile names the policies over the limit.
        [Test]
        public void ResultWords()
        {
            Simulation sim = Situations.Elections();
            PoliticsState p = sim.State.Township.Politics;
            foreach (PollResult result in new[] { PollResult.Hostile, PollResult.Neutral, PollResult.Supportive, PollResult.Lost })
            {
                p.Pending.Result = result;
                SheetVm vm = ElectionSheet.Count(ViewKit2.Context(sim));
                string banner = vm.Lines.Single(l => l.Banner).Label;
                Assert.That(banner, Does.Not.Contain("{"));
                if (result == PollResult.Hostile) Assert.That(banner, Does.Contain("2 policies at once").And.Contain("You run 3 policies: end one before the close or the newest ends then."));
                if (result == PollResult.Supportive) Assert.That(banner, Does.Contain("4 policies at once").And.Match(@"regional grant of [\d,]+ coins"));
                if (result == PollResult.Neutral) Assert.That(banner, Does.Contain("3 policies at once"));
                Assert.That(vm.Actions.Single().Label, Is.EqualTo(result == PollResult.Hostile || result == PollResult.Lost ? "Understood" : "Thank you"));
            }
        }

        // Screen 9: the Policies sheet names the limit and what happens at the close; the tab counts against the council's slots.
        [Test]
        public void TooManyPolicies()
        {
            Simulation sim = Situations.Elections();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(ElectionRules.Slots(sim), Is.EqualTo(2));
            SheetVm vm = PolicySheet.Build(ctx);
            Assert.That(vm.Lines.Any(l => l.Banner && l.Label.StartsWith("Your council allows 2 policies at once, and 3 are running.")), Is.True);
            Assert.That(vm.Tabs.Single(t => t.Id == "tab:policies").Label, Does.Contain("3 of 2").Or.Contain("3/2").Or.Contain("3"));
            sim.State.Township.Politics.Mood = CouncilMood.Neutral;
            Assert.That(PolicySheet.Build(ViewKit2.Context(sim)).Lines.Any(l => l.Banner && l.Label.Contains("allows")), Is.False);
        }

        // Screen 4: on poll day the sheets say so, and every refused button names the code of conduct.
        [Test]
        public void ConductDay()
        {
            Simulation sim = Situations.Conducted();
            Assert.That(ElectionRules.Conduct(sim), Is.True);
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (SheetVm vm in new[] { TreasurySheet.Build(ctx), TaxSheet.Build(ctx), PolicySheet.Build(ctx), FieldSheets.ForTile(ctx, HighwayRules.Def(sim).Tile) })
            {
                Assert.That(vm.Lines.Any(l => l.Banner && l.Label.StartsWith("It is poll day.")), Is.True, vm.Title);
                Words(ctx, vm);
            }
            Assert.That(TaxSheet.Build(ctx).Lines.Single(l => l.Label == "House tax").Action.DisabledReason, Is.EqualTo("Not during the code of conduct: the poll is at the close."), "Sprint 51, A6");
            SheetVm junction = FieldSheets.ForTile(ctx, HighwayRules.Def(sim).Tile);
            var buttons = junction.Lines.Where(l => l.Action != null && (l.Action.Id == "commission" || l.Action.Id.StartsWith("loan:") || l.Action.Id.StartsWith("bond:"))).Select(l => l.Action).ToList();
            Assert.That(buttons, Is.Not.Empty);
            Assert.That(buttons.Where(a => a.Enabled), Is.Empty, "nothing can be commissioned on poll day");
            Assert.That(buttons.Select(a => a.DisabledReason).Distinct(), Is.EqualTo(new[] { "Not during the code of conduct: the poll is at the close." }));
            Assert.That(Alerts.Build(ctx).Select(a => a.Text), Has.None.StartsWith("Poll day is tomorrow"), "the warning was the day before");

        }

        // AC-15 (owner, G20): on poll day's voting morning everyone who works stands at the council hall (7:00 to 13:00); at 14:00 they are back at work.
        [Test]
        public void VotingCrowd()
        {
            Simulation sim = Situations.Conducted();
            long poll = sim.State.Township.Politics.NextPoll;
            int hall = sim.Config.Game.Map.Places.Single(p => p.Kind == "council_hall").Tile; // not the community hall (Sprint 51, A4)
            sim.AdvanceTo(poll - 86_400 + 10 * 3600);
            MapVm morning = MapView.Build(ViewKit2.Clear(sim));
            var gone = morning.People.Where(p => p.Kind != PersonKind.Customer && p.Kind != PersonKind.Worker).ToList();
            Assert.That(gone, Is.Not.Empty, "the founder, at least");
            Assert.That(gone.All(p => p.Festival && p.AtHall && p.TileId == hall && p.Patrol.Count == 0 && !p.Working), Is.True, "everyone is at the council hall to vote");
            sim.AdvanceTo(poll - 86_400 + 14 * 3600);
            Assert.That(MapView.Build(ViewKit2.Clear(sim)).People.Any(p => p.Festival), Is.False, "after 13:00 work resumes");
            sim.AdvanceTo(poll - 86_400 + 6 * 3600);
            Assert.That(MapView.Build(ViewKit2.Clear(sim)).People.Any(p => p.Festival), Is.False, "nobody gathers before 7:00");
        }

        [Test]
        public void TomorrowAlert()
        {
            Simulation sim = Situations.Estate();
            sim.AdvanceTo(Now(sim) + 3600);
            sim.AdvanceTo(sim.State.Township.Politics.NextPoll - 2 * 86_400 + 3600);
            string text = Alerts.Build(ViewKit2.Context(sim)).Single(a => a.Text.StartsWith("Poll day is tomorrow")).Text;
            Assert.That(text, Does.Contain("The code of conduct starts at midnight").And.Match(@"Your share is \d+ · (safe|close|behind)\.$"));
        }

        // Screen 10: a supportive council's grant is a row on the work's ways to pay, a row on its card, and the borrowed part is the cost less the grant.
        [Test]
        public void GrantOnTheWork()
        {
            Simulation sim = Situations.Conducted();
            sim.AdvanceTo(sim.State.Township.Politics.NextPoll); // the code of conduct ends at the close
            sim.State.Township.Politics.GrantLeft = 150_000_00;
            ViewContext ctx = ViewKit2.Context(sim);
            int tile = HighwayRules.Def(sim).Tile;
            SheetVm vm = FieldSheets.ForTile(ctx, tile);
            LineVm grant = vm.Lines.SingleOrDefault(l => l.Label == "The regional grant");
            Assert.That(grant, Is.Not.Null);
            Assert.That(grant.Value, Is.EqualTo("1,50,000 coins"));
            WhyTests.AssertWords("grant", WhyView.Build(ctx, grant.WhyKey, grant.WhyId));
            long cost = HighwayRules.Cost(sim);
            ActionVm loan = vm.Lines.Where(l => l.Action != null && l.Action.Id == "loan:16").Select(l => l.Action).Single();
            Command c = loan.Create(Now(sim));
            Assert.That(((CommissionWorks)c).Borrow, Is.EqualTo(cost - 150_000_00), "the grant pays first, the rest is borrowed");
            ConfirmCardVm card = ConfirmCards.For(ctx, vm.Lines.Single(l => l.Action != null && l.Action.Id == "commission").Action.Create(Now(sim)));
            Assert.That(card.Rows.Single(r => r.Label == "The regional grant pays").Value, Is.EqualTo("1,50,000 coins"), "under the price it pays part of");
        }

        // US-359: with a grant, every work's card that reads from the town's cash now to its cash after adds up, whatever the grant pays: some of it or all.
        [Test]
        public void GrantCards_AddUp()
        {
            int seen = 0, whole = 0;
            foreach (Simulation town in new[] { Situations.Conducted(), Situations.Traffic(), Situations.Township() })
                foreach (long grant in new[] { 0L, 50_000_00L, 90_000_000_00L })
                {
                    town.State.Township.Politics.GrantLeft = grant;
                    town.State.Treasury.Ledger.Post(Now(town), town.Period, "test.gift", null, new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 90_000_000_00L), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.StartUpGrant, -90_000_000_00L));
                    ViewContext ctx = ViewKit2.Context(town);
                    foreach (TownWorkDef w in town.Config.Game.Treasury.Works)
                    {
                        var c = new CommissionWorks(Now(town), w.Id);
                        Simulation probe = Simulation.FromState(town.Config, town.State.Clone());
                        if (!probe.Execute(c).Accepted) continue;
                        ConfirmCardVm card = ConfirmCards.For(ctx, c);
                        long paid = town.State.Treasury.Cash - probe.State.Treasury.Cash;
                        Assert.That(card.GoLabel, Does.Not.Contain(" 0 coins"), w.Id);
                        if (paid == 0 && grant > 0) { whole++; Assert.That(card.GoLabel, Is.EqualTo("Build with the grant"), w.Id); }
                        if (!card.Rows.Any(r => r.Total) || card.Rows.Last(r => r.Total).Value != ctx.Fmt.Coins(probe.State.Treasury.Cash) || card.Rows[0].Value != ctx.Fmt.Coins(town.State.Treasury.Cash)) continue;
                        long sum = 0;
                        foreach (ConfirmRowVm r in card.Rows.Where(r => r.Value.StartsWith("− ") || r.Value.StartsWith("+ "))) sum += (r.Value[0] == '+' ? 1 : -1) * long.Parse(new string(r.Value.Where(char.IsDigit).ToArray()));
                        Assert.That(sum, Is.EqualTo(probe.State.Treasury.Cash / 100 - town.State.Treasury.Cash / 100).Within(1), w.Id + " with a grant of " + grant / 100 + ": " + string.Join(" · ", card.Rows.Select(r => r.Label + " " + r.Value)));
                        seen++;
                    }
                }
            Assert.That((seen > 12, whole > 3), Is.EqualTo((true, true)), seen + " cards, " + whole + " paid whole by the grant");
        }
    }
}
