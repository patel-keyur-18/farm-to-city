using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-357 (spec 053 §7, AC-12; Preview 91): the share market's pages, its cards, the bell and the phone note, every number with its Why?.</summary>
    public class ShareViewTests
    {
        private const int Salt = 0, Power = 1, Lorries = 3, Cement = 4, Computers = 5;

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (FigureVm f in vm.Lines.Where(l => l.Figures != null).SelectMany(l => l.Figures)) WhyTests.AssertWords(f.Label, WhyView.Build(ctx, f.WhyKey, f.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note }).Concat(new[] { vm.Title, vm.Subtitle })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Match(@"\bshare\.[a-z]").And.Not.Contain("\u27e6"));
        }

        private static LineVm Line(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        private static long Number(string text) { return long.Parse(new string(text.Where(c => char.IsDigit(c)).ToArray())) * (text.Contains('\u2212') || text.StartsWith("-") ? -1 : 1); }

        // From the City a fourth button on Your wealth; before it, the three there were.
        [Test]
        public void WhereItStarts()
        {
            ViewContext ctx = ViewKit2.Context(Situations.Shares());
            SheetVm vm = MoneySheet.Build(ctx, MoneySheet.Wealth);
            var rows = vm.Lines.Where(l => l.Buttons != null).ToList();
            Assert.That(rows.Select(l => string.Join(",", l.Buttons.Select(b => b.Label))), Is.EqualTo(new[] { "Borrow,Savings deposit", "Shares,Your books" }));
            Assert.That((rows[1].Buttons[0].Detail, rows[1].Buttons[0].Opens?.Kind), Is.EqualTo(("worth 4,40,785 coins", ShareSheets.Kind)));
            Assert.That(vm.Lines.Single(l => l.Pie != null).Pie.Any(p => p.Label == "Shares"), Is.True, "in what your wealth is made of");
            SheetVm town = MoneySheet.Build(ViewKit2.Context(Situations.Rich()), MoneySheet.Wealth);
            Assert.That(town.Lines.Single(l => l.Buttons != null).Buttons.Select(b => b.Label), Is.EqualTo(new[] { "Borrow", "Savings deposit", "Your books" }));
        }

        [Test]
        public void TheSix()
        {
            Simulation sim = Situations.Shares();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ShareSheets.Build(ctx);
            Words(ctx, vm);
            var f = vm.Lines.Single(l => l.Figures != null).Figures;
            Assert.That((f[0].Label, f[0].Value, f[1].Label, f[2].Value), Is.EqualTo(("Worth today", "4,40,785", "Gain so far", "3,869")));
            Assert.That(vm.Lines.Where(l => l.IsHeader).Select(l => l.Label), Is.EqualTo(new[] { "Safe: small steps and a dividend every season", "In the middle: bigger steps, a smaller dividend", "Risky: the biggest steps, no dividend, and it can fail" }));
            LineVm salt = Line(vm, "Meethapani Salt and Soap"), lorries = Line(vm, "Chalta Pahiya Lorries");
            Assert.That((salt.Value, salt.Note), Is.EqualTo(("104.20 a share \u00b7 up 0.4% today", "You hold 1,900 shares: 1,97,980 coins")));
            Assert.That((lorries.Value, lorries.Note), Is.EqualTo(("91.40 a share \u00b7 down 8.4% today", "A flood is feared")));
            Assert.That(Line(vm, "Room to buy").Note, Is.EqualTo("Your 8,12,000 coins, less the 1,12,000 you owe"));
            // The Why? of each total adds up to it, and a price's rows to the price.
            foreach (FigureVm x in f) Assert.That(WhyView.Build(ctx, x.WhyKey, x.WhyId).Rows.Sum(r => Number(r.Value)), Is.EqualTo(Number(x.Value)).Within(2), x.Label);
            WhyVm price = WhyView.Build(ctx, lorries.WhyKey, lorries.WhyId);
            Assert.That(price.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Yesterday", "A flood is feared", "Ordinary buying and selling", "Today" }));
            Assert.That(price.Rows.Take(3).Sum(r => Number(r.Value)), Is.EqualTo(9_140));
        }

        [Test]
        public void ACompany()
        {
            Simulation sim = Situations.Shares();
            ViewContext ctx = ViewKit2.Context(sim);
            for (int i = 0; i < 6; i++) Words(ctx, ShareSheets.Company(ctx, i));
            SheetVm vm = ShareSheets.Company(ctx, Salt);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("Meethapani Salt and Soap", "Safe \u00b7 salt and soap that everybody buys")));
            Assert.That(vm.Lines.Single(l => l.Trend != null).Trend.LastCaption, Is.EqualTo("Today \u00b7 104.20"));
            Assert.That((Line(vm, "Usually").Value, Line(vm, "Usually").Note), Is.EqualTo(("about 1,09,000 coins", "With its dividends. The savings deposit would give 1,06,000.")));
            Assert.That((Line(vm, "In one year of ten").Value, Line(vm, "Dividend").Value, Line(vm, "News that moves it").Value), Is.EqualTo(("98,000 or less", "1.5% of its price, every season", "None")));
            Assert.That(Line(vm, "Dividend").Note, Does.StartWith("The next: 2,970 coins, in ").Or.StartWith("The next: 2,969 coins, in "));
            Assert.That(vm.Actions.Select(a => (a.Label, a.Enabled)), Is.EqualTo(new[] { ("Sell", true), ("Buy", true) }));
            vm = ShareSheets.Company(ctx, Lorries);
            Assert.That(Line(vm, "News that moves it").Value, Is.EqualTo("A flood warning: 8.0% down \u00b7 a recession: 6.0% down"));
            Assert.That((vm.Actions[0].Enabled, vm.Actions[0].DisabledReason), Is.EqualTo((false, "You hold none")));
            Assert.That(Line(ShareSheets.Company(ctx, Cement), "Dividend").Value, Is.EqualTo("None"));
        }

        [Test]
        public void BuyingAndSelling()
        {
            Simulation sim = Situations.Shares();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ShareSheets.Buy(ctx, Salt);
            Words(ctx, vm);
            var buys = vm.Lines.Where(l => l.Action?.Label == "Buy").ToList();
            Assert.That(buys.Count, Is.EqualTo(4), "three set amounts and all you may");
            Assert.That(buys.All(l => l.Action.Enabled), Is.True);
            Assert.That(buys.Last().Label, Does.StartWith("All you may: "));
            Assert.That(Line(vm, "First dividend").Value, Does.StartWith("in 6 d"));
            Assert.That(Line(vm, "You may buy for").Note, Does.StartWith("At most ").And.EndsWith(" It keeps your money spread."));
            ConfirmCardVm card = ConfirmCards.For(ctx, buys[1].Action.Create(Situations.T(sim)));
            Assert.That((card.Title, card.Hold, card.Warning), Is.EqualTo(("Buy " + buys[1].Label + "?", false, (string)null)), "you know the lesson: you hold some");
            Assert.That(Number(card.Rows[2].Value), Is.EqualTo(812_000 + Number(card.Rows[0].Value) + Number(card.Rows[1].Value)).Within(1));

            vm = ShareSheets.Sell(ctx, Salt);
            Words(ctx, vm);
            Assert.That(vm.Lines.Last().Label, Is.EqualTo("All 1,900 shares"));
            card = ConfirmCards.For(ctx, vm.Lines.Last().Action.Create(Situations.T(sim)));
            Assert.That((card.Title, card.Hold, card.SafeLabel, card.Rows.Last().Value), Is.EqualTo(("Sell all 1,900 shares?", true, "Keep them", "1,96,990 coins")));
            Assert.That(card.Warning, Does.Match(@"^It is [\d,]+ (more|less) than you paid\. You give up 2,9\d\d coins of the next dividend, in "));

            // The first time, one line says that a share can fall.
            Simulation fresh = Situations.NewMall();
            Situations.SetCash(fresh, 1_000_000_00);
            ctx = ViewKit2.Context(fresh);
            Words(ctx, ShareSheets.Build(ctx));
            vm = ShareSheets.Buy(ctx, Power);
            Assert.That(ConfirmCards.For(ctx, vm.Lines.First(l => l.Action?.Label == "Buy").Action.Create(Situations.T(fresh))).Warning, Is.EqualTo("A share can fall as well as rise, so spread your money over several."));

            // Owing more than you have: nothing to buy with, and the way to your loans.
            sim = Situations.Shares();
            Situations.SetCash(sim, 60_000_00);
            ctx = ViewKit2.Context(sim);
            vm = ShareSheets.Buy(ctx, Salt);
            Words(ctx, vm);
            LineVm may = Line(vm, "You may buy for");
            Assert.That((may.Value, may.Note, may.Action.Label), Is.EqualTo(("0 coins", "You have 60,000 coins and owe 1,12,000. Shares are bought only with money you do not owe.", "Your loans")));
            Assert.That(vm.Lines.Where(l => l.Action?.Label == "Buy").Select(l => l.Action.Enabled), Is.EqualTo(new[] { false, false, false }));
        }

        [Test]
        public void InTrouble()
        {
            Simulation sim = Situations.Shares(true);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ShareSheets.Build(ctx);
            Words(ctx, vm);
            Assert.That(vm.Lines.Single(l => l.Banner).Label, Is.EqualTo("Pakki Neev Cement is in trouble. Its price has halved."));
            Assert.That((Line(vm, "Pakki Neev Cement").Value, Line(vm, "Ganak Computers").Value), Is.EqualTo(("60.70 a share \u00b7 in trouble", "It has failed")));
            vm = ShareSheets.Company(ctx, Cement);
            Words(ctx, vm);
            Assert.That(vm.Lines[0].Label, Does.StartWith("In trouble. When this season ends, in ").And.EndsWith(" Either is as likely."));
            Assert.That((Line(vm, "If you sell now").Value, Line(vm, "If you keep them and it recovers").Value, Line(vm, "If you keep them and it fails").Value), Is.EqualTo(("30,198 coins", "54,630 coins", "6,070 coins")));
            Assert.That(vm.Lines.Any(l => l.Label == "Usually"), Is.False);
            Words(ctx, ShareSheets.Buy(ctx, Cement));
            Words(ctx, ShareSheets.Sell(ctx, Cement));
            Assert.That(ConfirmCards.For(ctx, new BuyShares(Situations.T(sim), "cement", 10)).Warning, Does.StartWith("It is in trouble. If it fails, only 10% "));
            vm = ShareSheets.Company(ctx, Computers);
            Words(ctx, vm);
            Assert.That((vm.Lines[0].Banner, Line(vm, "You got back").Value, vm.Actions.Count), Is.EqualTo((true, "9,223 coins", 0)));
            Assert.That(ShareSheets.Buy(ctx, Computers).Title, Is.EqualTo("Ganak Computers"), "nothing to buy");

            var bell = Alerts.Build(ctx).Where(a => a.Action?.Opens?.Kind == ShareSheets.CompanyKind).Select(a => a.Text).ToList();
            Assert.That(bell, Is.EqualTo(new[] { "Pakki Neev Cement is in trouble: its price has halved", "Ganak Computers has failed: you got 9,223 coins for your 700 shares" }));
            CompanyState c = ShareRules.Of(sim, "computers");
            c.Status = CompanyStatus.Trading; c.Name = 1; c.LostShares = 0; c.News = ShareRules.New; c.NewsDay = sim.State.Finance.Shares.Day; c.NewsMove = 0; c.Price = Fixed.FromInt(100);
            CompanyState cement = ShareRules.Of(sim, "cement");
            cement.Status = CompanyStatus.Trading; cement.News = ShareRules.Mended;
            foreach (int since in new[] { 0, 1, 2 }) // it lands at midnight or when you open the game: there after the next 6:00 too, gone after the one after
            {
                c.NewsDay = cement.NewsDay = sim.State.Finance.Shares.Day - since;
                bell = Alerts.Build(ctx).Where(a => a.Action?.Opens?.Kind == ShareSheets.CompanyKind).Select(a => a.Text).ToList();
                Assert.That(bell, Is.EqualTo(since == 2 ? new string[0] : new[] { "Pakki Neev Cement has recovered: 60.70 coins a share", "Ankganit Computers is new on the market, at 100 coins a share" }));
            }
        }

        // What touches your shares is told, and nothing of a company you don't hold.
        [Test]
        public void TheNews()
        {
            ViewContext ctx = ViewKit2.Context(Situations.Shares());
            long t = Situations.T(ctx.Sim);
            Assert.That(ShareSheets.News(ctx, new SharePriceNews(t, "lorries", "flood", Fixed.Parse("-0.08"))), Is.Null);
            Assert.That(ShareSheets.News(ctx, new SharePriceNews(t, "foods", "drought", Fixed.Parse("-0.08"))), Is.EqualTo("A drought came: Thalibhar Foods fell 8.0%."));
            Assert.That(new[] { "lorries", "cement", "computers" }.Select(id => ShareSheets.News(ctx, new SharePriceNews(t, id, "recession", Fixed.Parse("-0.1")))), Is.EqualTo(new[] { null, "A recession began: Pakki Neev Cement fell 15% and Ganak Computers fell 10%.", null }), "one line for one piece of news");
            Assert.That(ShareSheets.News(ctx, new DividendPaid(t, 386_800)), Is.EqualTo("Your shares paid 3,868 coins in dividends."));
            Assert.That(ShareSheets.News(ctx, new CompanyFailed(t, "cement", 0, 500, 607_000)), Is.EqualTo("Pakki Neev Cement has failed. You got 6,070 coins back."));
            Assert.That(ShareSheets.News(ctx, new CompanyInTrouble(t, "cement", 0, 0)), Is.Null);
            ctx.Sim.State.Guidance.Skipped = true;
            Assert.That(CodexWatch.Observe(ctx.Sim, new SimEvent[] { new SharesTraded(t, "salt", 95, -994_900) }).Select(f => f.Id), Does.Contain("pieceOfCompany"));
        }

        // Sprint 58's review: a net worth's parts add up to it, now, in a season's report and on the balance sheet, shares, bonds, the deposit and machines among them.
        [Test]
        public void NetWorthAddsUp()
        {
            foreach (Simulation sim in new[] { Situations.Shares(), Situations.Bonds(), Situations.Managed(), Situations.Rich() })
            {
                if (sim.State.Ledger.Cash > 200_000_00) Situations.Ok(sim, new DepositSavings(Situations.T(sim), 50_000_00));
                ViewContext ctx = ViewKit2.Context(sim);
                long Sum(WhyVm why) { return why.Rows.TakeWhile(r => r.Label != "In your books (land and goods at what they cost)" && r.Value != null).Sum(r => Number(r.Value)); }
                WhyVm now = WhyView.Build(ctx, "netWorth", 0);
                Assert.That(Sum(now), Is.EqualTo(Number(now.Value)).Within(8), "now");
                sim.State.Township?.Events.Waiting.Clear();
                sim.AdvanceTo((sim.Period + 1) * sim.Clock.SecondsPerSeason + 3600);
                ctx = ViewKit2.Context(sim);
                NetWorthSnapshot n = sim.State.Finance.Reports.Last().NetWorth;
                SheetVm sheet = StatementSheet.Build(ctx, sim.Period - 1, StatementSheet.BalanceTab);
                int own = sheet.Lines.FindIndex(l => l.IsHeader && l.Label.StartsWith("What you own")), owe = sheet.Lines.FindIndex(own + 1, l => l.IsHeader);
                Assert.That(sheet.Lines.GetRange(own + 1, owe - own - 1).Sum(l => Number(l.Value)), Is.EqualTo(StatementSheet.Item(n, "own") / 100).Within(8), "the balance sheet's rows");
                WhyVm then = WhyView.Build(ctx, "report.netWorth", sim.Period - 1);
                Assert.That(Sum(then), Is.EqualTo(Number(then.Value)).Within(8), "at the close");
            }
        }

        // A founder richer than the limits sees what the companies still take, not all the cash (US-359).
        [Test]
        public void RoomToBuy_NeverMoreThanTheCompaniesTake()
        {
            Simulation sim = Situations.NewMall();
            Situations.SetCash(sim, 26_00_00_000_00L);
            Situations.Ok(sim, new BuyShares(Situations.T(sim), "salt", 1000));
            ViewContext ctx = ViewKit2.Context(sim);
            long limits = ShareRules.State(sim).Companies.Sum(c => ShareRules.Limit(sim) - c.Paid);
            LineVm room = Line(ShareSheets.Build(ctx), "Room to buy");
            Assert.That(room.Value, Is.EqualTo(ctx.Fmt.Coins(limits)));
            Assert.That(room.Note, Does.StartWith("What the companies still take from you: at most "));
            WhyVm why = WhyView.Build(ctx, room.WhyKey, room.WhyId);
            Assert.That(why.Value, Is.EqualTo(room.Value));
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("What the companies still take"));
            LineVm one = Line(ShareSheets.Buy(ctx, Salt), "You may buy for");
            Assert.That(WhyView.Build(ctx, one.WhyKey, one.WhyId).Rows.Select(r => r.Label), Has.None.EqualTo("What the companies still take"), "one company's page keeps to its own limit");
        }

        // With what is left after "All you may" there is not enough for one share: the page says what one costs, and its amounts are greyed with their reason.
        [Test]
        public void NothingLeftToBuyWith()
        {
            Simulation sim = Situations.NewMall();
            Situations.SetCash(sim, 100_000_00);
            Situations.Ok(sim, new BuyShares(Situations.T(sim), "salt", ShareRules.For(sim, ShareRules.Of(sim, "salt"), ShareRules.Room(sim, ShareRules.Of(sim, "salt")))));
            Assert.That(ShareRules.Room(sim, ShareRules.Of(sim, "salt")), Is.GreaterThan(0));
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ShareSheets.Buy(ctx, Salt);
            Words(ctx, vm);
            Assert.That(Line(vm, "You may buy for").Note, Does.StartWith("One share costs 10").And.EndsWith(" coins with the fee."));
            var amounts = vm.Lines.Where(l => l.Action?.Label == "Buy").ToList();
            Assert.That((amounts.Count, amounts.Any(l => l.Action.Enabled), amounts.All(l => l.Action.DisabledReason != null)), Is.EqualTo((3, false, true)));
        }
    }
}
