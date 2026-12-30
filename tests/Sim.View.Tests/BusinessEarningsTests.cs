using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.View.Text;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Preview 64 A (ADR 0323): every business's first page opens on what it earned this season, the season's pay and rent, and its profit so far, and a line saying how it stands.</summary>
    public class BusinessEarningsTests
    {
        private static Business Of(Simulation sim, string type) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == type); }

        private static List<LineVm> Top(Simulation sim, Business b) { return BusinessSheet.Build(ViewKit2.Context(sim), b.Id).Lines; }

        private static void Post(Simulation sim, Business b, Account account, long amount)
        {
            typeof(Ledger).GetMethod("Post", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(b.Ledger, new object[] { sim.State.Clock.SimTime, sim.Period, "test", "test", new[] { new Posting(account, amount), new Posting(Account.OwnersCapital, -amount) } });
        }

        private static long Profit(Simulation sim, Business b) { return Formatter.WholeCoins(BusinessBooks.NetProfit(BusinessBooks.Report(b, sim.Period))); }

        // Finding B16: on every open business of every situation the three figures lead, add up to the coin, and the last is the Books' profit; each has its Why?.
        [Test]
        public void FiguresAddUp()
        {
            var kinds = new HashSet<string>();
            foreach (Simulation sim in Situations.All())
            {
                if (sim.State.Businesses == null) continue;
                ViewContext ctx = ViewKit2.Context(sim);
                foreach (Business b in sim.State.Businesses.Businesses.Where(x => x.Status == BusinessStatus.Open))
                {
                    string type = BusinessRules.TypeOf(sim, b).Id;
                    kinds.Add(type);
                    if (type == "mall" || type == "it_firm") continue; // paid at the season's end: their figures look ahead (MallViewTests.ItsShops, ItFirmViewTests.ItsPage)
                    if (type == "export_house" && ExportRules.State(sim).Contracts.Count == 0) continue; // nothing earned yet: its page says when the cities write (ExportViewTests.NoContractYet)
                    LineVm top = BusinessSheet.Build(ctx, b.Id).Lines[0];
                    Assert.That(top.Figures, Is.Not.Null, type);
                    BusinessReport r = BusinessBooks.Report(b, sim.Period);
                    long profit = Profit(sim, b), pay = Formatter.WholeCoins(r.Balance(Account.HiredLabour) + r.Balance(Account.Rent));
                    Assert.That(top.Figures.Select(f => f.Value), Is.EqualTo(new[] { ctx.Fmt.Integer(profit + pay), ctx.Fmt.Integer(pay), (profit > 0 ? "+" : "") + ctx.Fmt.Integer(profit) }), type);
                    foreach (FigureVm f in top.Figures) Assert.That(WhyView.Build(ctx, f.WhyKey, f.WhyId).Value, Is.Not.Empty, type + " " + f.Label);
                }
            }
            Assert.That(kinds.Count, Is.GreaterThan(12), string.Join(" ", kinds));
        }

        // Finding B17: below zero because the season's pay went out ahead is said to be that, with what is still to cover, the days left and how last season ended.
        [Test]
        public void Line_PaidAhead_Covered_Losing()
        {
            Simulation sim = Situations.Shops();
            Business b = Of(sim, "flour_mill");
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((sim.State.Clock.SimTime / season + 1) * season + 3600);
            LineVm line = Top(sim, b)[1];
            Assert.That(line.Banner, Is.True);
            Assert.That(line.Label, Does.Contain("new season").And.Contain("Last season ended at"));
            Assert.That(line.NoteTone, Is.EqualTo(Tone.Plain), "every season starts like this: no alarm");
            Assert.That(line.Dim, Is.True);

            sim.AdvanceTo(sim.State.Clock.SimTime + 86400 + 10 * 3600);
            long to = -Profit(sim, b);
            if (to <= 0) { Post(sim, b, Account.HiredLabour, (1000 - to) * 100); to = -Profit(sim, b); }
            ViewContext ctx = ViewKit2.Context(sim);
            line = Top(sim, b)[1];
            Assert.That(line.Label, Does.Contain(ctx.Fmt.Integer(to) + " more").And.Contain("2 days left").And.Contain("Last season ended at"));
            Assert.That(line.NoteTone, Is.EqualTo(Tone.Plain));

            Post(sim, b, Account.ServiceIncome, -(to + 500) * 100);
            List<LineVm> top = Top(sim, b);
            Assert.That(top[1].Label, Does.Contain("covered").And.Contain("Today it earned"));
            Assert.That(top[1].NoteTone, Is.EqualTo(Tone.Good));
            Assert.That(top[0].Figures[2].Tone, Is.EqualTo(Tone.Good));

            Post(sim, b, Account.Power, 5_000_000 * 100L);
            top = Top(sim, b);
            Assert.That(top[1].Label, Does.Contain("loses money even before").And.Contain("Today it lost"));
            Assert.That(top[1].NoteTone, Is.EqualTo(Tone.Warn));
            Assert.That(top[0].Figures[2].Tone, Is.EqualTo(Tone.Warn));
        }

        // The last day with pay still to cover is a warning; nobody working is said first.
        [Test]
        public void Line_LastDay_Nobody()
        {
            Simulation sim = Situations.Shops();
            Business b = Of(sim, "flour_mill");
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((sim.State.Clock.SimTime / season + 2) * season - 3600);
            long profit = Profit(sim, b);
            if (profit >= 0) Post(sim, b, Account.HiredLabour, (profit + 700) * 100);
            LineVm line = Top(sim, b)[1];
            Assert.That(line.Label, Does.Contain("last day"));
            Assert.That(line.NoteTone, Is.EqualTo(Tone.Warn));
            Assert.That(sim.Execute(new LetWorkerGo(sim.State.Clock.SimTime, b.Id)).Accepted, Is.True);
            line = Top(sim, b)[1];
            Assert.That(line.Label, Does.StartWith("Nobody works here").And.Not.Contain("even before").And.Not.Contain("went out ahead"));
            Assert.That(line.NoteTone, Is.EqualTo(Tone.Warn));
        }

        // Run by you, with no pitch: there is no pay to cover. A first season has no last one: its plan stands in.
        [Test]
        public void Line_RunByYou_FirstSeason()
        {
            Simulation sim = Situations.Mill();
            Business b = Of(sim, "flour_mill");
            ViewContext ctx = ViewKit2.Context(sim);
            if (b.Worker == WorkerKind.None) Assert.That(sim.Execute(new RunBusinessYourself(sim.State.Clock.SimTime, b.Id)).Accepted, Is.True);
            string text = string.Join(" ", Top(sim, b).Take(2).Select(l => l.Label));
            if (b.Reports.Count == 0) Assert.That(text, Does.Contain("plan"));
            if (b.Worker == WorkerKind.Founder && Profit(sim, b) >= 0 && BusinessBooks.Report(b, sim.Period).Balance(Account.HiredLabour) == 0) Assert.That(text, Does.Contain("You run it yourself"));
        }
    }
}
