using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-354 (spec 051 §7, AC-12; Preview 86): the mall's screens, every number with its Why?.</summary>
    public class MallViewTests
    {
        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label ?? l.WhyKey, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (FigureVm f in vm.Lines.Where(l => l.Figures != null).SelectMany(l => l.Figures)) WhyTests.AssertWords(f.Label, WhyView.Build(ctx, f.WhyKey, f.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note }).Concat(new[] { vm.Title, vm.Subtitle })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Contain("mall.").And.Not.Contain("⟦"));
        }

        private static Business Mall(Simulation sim) { return MallRules.Of(sim); }

        [Test]
        public void Plan()
        {
            Simulation sim = Situations.NewMall();
            ViewContext ctx = ViewKit2.Context(sim);
            int type = BusinessRules.Defs(sim).IndexOfType("mall");
            SheetVm vm = BusinessResearchSheet.Build(ctx, type);
            Assert.That(vm.Lines.Where(l => l.IsHeader).Select(l => l.Label).First(), Is.EqualTo("What it needs"));
            Assert.That((vm.Lines[1].Label, vm.Lines[1].Value), Is.EqualTo(("Its plot by the highway", "Ready · rented from the town")));
            LineVm land = vm.Lines.Single(l => l.Label == "Rent for the town's land");
            Assert.That(land.Value, Does.StartWith("−"));
            Assert.That((vm.Actions.Single().Label, vm.Actions[0].Enabled), Is.EqualTo(("Build it", false)), "one mall");
            Words(ctx, vm);
            Words(ctx, BusinessPlanSheet.Build(ctx, type, false, true)); // with a loan
            sim.State.Township.Solar.Status = DistrictBuildStatus.None;
            Assert.That(BusinessResearchSheet.Build(ctx, type).Lines.Single(l => l.Label == "The solar park").Value, Does.StartWith("Not working"));

            // The card: what it costs, the land's rent, and who asks.
            Simulation none = Situations.NewMall();
            Situations.Ok(none, new CloseBusiness(Situations.T(none), Mall(none).Id));
            ViewContext c2 = ViewKit2.Context(none);
            ActionVm build = BusinessPlanSheet.Build(c2, type, false).Actions.Single();
            Assert.That(build.Enabled, Is.True, build.DisabledReason);
            ConfirmCardVm card = ConfirmCards.For(c2, build.Create(Situations.T(none)));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("Rent for the town's land"));
            Assert.That((card.Warning, card.GoLabel.StartsWith("Build it")), Is.EqualTo(("Ready in 4 days. 8 shopkeepers ask for a unit the day it opens.", true)));
            Assert.That(FieldSheets.ForTile(c2, 398).Actions.Single().Label, Is.EqualTo("Build it"), "a tap on the empty plot opens the plan");
            Assert.That(FieldSheets.ForTile(ctx, 398).Title, Is.EqualTo("Shopping mall"));
            Assert.That(FieldSheets.ForTile(ctx, 398).Tabs, Has.Count.EqualTo(3), "on the built mall, its own page");
            Assert.That(MapView.Build(c2).MallPlot, Is.EqualTo(new[] { 397, 398 }), "its sign stands on the plot again");
        }

        [Test]
        public void WhoAsks()
        {
            Simulation sim = Situations.NewMall();
            Business b = Mall(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm page = BusinessSheet.Build(ctx, b.Id, null);
            Assert.That((page.Title, page.Icon, page.Tabs.Select(t => t.Label)), Is.EqualTo(("Shopping mall", "mall", new[] { "Today", "Books", "Settings" })));
            LineVm empty = page.Lines.Single(l => l.Label == "12 empty units");
            Assert.That((empty.Value, empty.Action.Label, empty.Action.Opens.Value.Kind), Is.EqualTo(("8 shopkeepers ask", "See who asks", MallSheets.AskKind)));
            Words(ctx, page);
            SheetVm vm = MallSheets.Asking(ctx, b.Id);
            Assert.That(vm.Subtitle, Is.EqualTo("12 of 12 units are empty"));
            LineVm big = vm.Lines.Single(l => l.Icon == "trade_supermarket"), small = vm.Lines.Single(l => l.Icon == "trade_clothes");
            Assert.That(big.Note, Does.StartWith("Supermarket · 4 units on the ground floor. Brings visitors: every other shop sells 33% more."));
            Assert.That((big.Value.EndsWith("always the same"), small.Value.StartsWith("About "), small.Note), Is.EqualTo((true, true, "Clothes · 1 unit")));
            Words(ctx, vm);
            ConfirmCardVm card = ConfirmCards.For(ctx, small.Action.Create(Situations.T(sim)));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Units", "Rent a season", "Never less than", "Lease" }));
            Assert.That((card.Warning, card.Reassure, card.GoLabel), Is.EqualTo(("It opens tomorrow.", true, "Let to them")));
            card = ConfirmCards.For(ctx, big.Action.Create(Situations.T(sim)));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("Every other shop here"));

            // Nine units let: the supermarket finds no room, and the button says why.
            foreach (MallName n in b.Mall.Asking.Where(n => n.Trade != "supermarket").ToList()) Situations.Ok(sim, new LetUnit(Situations.T(sim), b.Id, n.Id));
            b.Mall.Asking.Add(new MallName { Id = 99, Trade = "clothes", Name = "Test Clothes" });
            Situations.Ok(sim, new LetUnit(Situations.T(sim), b.Id, 99));
            ActionVm shut = MallSheets.Asking(ctx, b.Id).Lines.Single(l => l.Icon == "trade_supermarket").Action;
            Assert.That((shut.Enabled, shut.DisabledReason), Is.EqualTo((false, "Needs 4 empty units on the ground floor")));
            Assert.That(MallSheets.Tenant(ctx, 99).Lines[0].Label, Does.StartWith("It opens in "));
        }

        [Test]
        public void ItsShops()
        {
            Simulation sim = Situations.Mall();
            Business b = Mall(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm page = BusinessSheet.Build(ctx, b.Id, null);
            FigureVm[] f = page.Lines.Single(l => l.Figures != null).Figures.ToArray();
            long Whole(string s) { return long.Parse(s.Replace(",", "").Replace("+", "").Replace("−", "-")); }
            Assert.That(Whole(f[0].Value) - Whole(f[1].Value), Is.EqualTo(Whole(f[2].Value)), "to the coin");
            Assert.That(page.Lines.Any(l => l.Label != null && l.Label.StartsWith("The shops pay on the season's last day, in 3 days.")), Is.True);
            foreach (string tab in new[] { null, "books", "settings" })
            {
                SheetVm v = BusinessSheet.Build(ctx, b.Id, tab);
                Words(ctx, v);
                foreach (LineVm l in v.Lines) if (l.WhyKey != null) Assert.That(WhyView.Build(ctx, l.WhyKey, l.WhyId).Title, Is.Not.Null.And.Not.Empty, tab + ": " + l.Label);
            }

            MallTenant bad = b.Mall.Tenants.Single(t => t.Trade == "shoes"), good = b.Mall.Tenants.Single(t => t.Trade == "clothes");
            Assert.That(page.Lines.Single(l => l.Label == bad.Name).Note, Is.EqualTo("It can't carry its rent: it leaves in 3 days"));
            Assert.That(page.Lines.Single(l => l.Label == good.Name).Note, Is.EqualTo("Its lease ends in 3 days"));
            foreach (MallTenant t in b.Mall.Tenants) Words(ctx, MallSheets.Tenant(ctx, t.Id));
            Assert.That(MallSheets.Tenant(ctx, bad.Id).Actions, Is.Empty, "it can't stay");
            SheetVm shop = MallSheets.Tenant(ctx, good.Id);
            Assert.That(shop.Actions.Select(a => a.Label), Is.EqualTo(new[] { "Keep them", "Let them go" }));
            Assert.That(ConfirmCards.For(ctx, shop.Actions[0].Create(Situations.T(sim))), Is.Null, "keeping costs nothing");
            Assert.That(ConfirmCards.For(ctx, shop.Actions[1].Create(Situations.T(sim))).Title, Is.EqualTo("Let " + good.Name + " go?"));
            Situations.Ok(sim, shop.Actions[1].Create(Situations.T(sim)));
            Assert.That(MallSheets.Tenant(ctx, good.Id).Actions.Single().Label, Is.EqualTo("Keep them"), "you can change your mind");
            Situations.Ok(sim, MallSheets.Tenant(ctx, good.Id).Actions.Single().Create(Situations.T(sim)));
            Assert.That(MallSheets.Tenant(ctx, good.Id).Lines[0].Label, Is.EqualTo("It stays for 4 more seasons."));

            var bell = Alerts.Build(ctx).Select(a => a.Text).ToList();
            Assert.That(bell, Does.Contain(bad.Name + " can't carry its rent and leaves in 3 days."));
            Assert.That(bell, Does.Not.Contain(good.Name + "'s lease ends in 3 days."), "answered");
            Assert.That(bell.Any(x => x.StartsWith("The mall has ")), Is.True);
            sim.State.Township.Solar.Status = DistrictBuildStatus.None;
            b.Mall.Dark = true;
            Assert.That(Alerts.Build(ctx).Any(a => a.Text == "The mall is dark: its shops sell nothing."), Is.True);
            Assert.That(BusinessSheet.Build(ctx, b.Id, null).Lines[0].Note, Does.Contain("solar park"));
        }

        // With the list empty the row says why: others come at the season's end, or the town is too small.
        [Test]
        public void NobodyAsking()
        {
            Simulation sim = Situations.NewMall();
            Business b = Mall(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (MallName n in b.Mall.Asking.ToList()) if (n.Trade != "toys") Situations.Ok(sim, new LetUnit(Situations.T(sim), b.Id, n.Id));
            b.Mall.Asking.Clear();
            MallTenant gone = b.Mall.Tenants.Single(t => t.Trade == "supermarket");
            b.Mall.Tenants.Remove(gone);
            string Row() { return BusinessSheet.Build(ctx, b.Id, null).Lines.Single(l => l.Label != null && l.Label.Contains("empty unit")).Value; }
            Assert.That((MallRules.AnyWouldCome(sim, b), Row()), Is.EqualTo((true, "Others ask when the season ends")));
            foreach (Sim.Core.People.Household h in sim.State.Citizens.Households) { h.Clothing /= 50; h.Leisure /= 50; }
            b.Mall.Tenants.Add(gone); // both big tenants are here, and the families spend little
            Assert.That((MallRules.AnyWouldCome(sim, b), Row()), Is.EqualTo((false, "Nobody asks: the town is too small for one more shop")));
        }

        // The second floor's row, its card and its picture.
        [Test]
        public void SecondFloor()
        {
            Simulation sim = Situations.Mall();
            Business b = Mall(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm floor = BusinessSheet.Build(ctx, b.Id, null).Lines.Single(l => l.Label == "A second floor");
            ConfirmCardVm card = ConfirmCards.For(ctx, floor.Action.Create(Situations.T(sim)));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Cost, from your wallet", "Ready in", "Shops would take today", "Rents, when those are let", "Left over a season" }));
            Assert.That((card.Title, card.Rows[1].Value, card.Warning.StartsWith("The ground floor stays open")), Is.EqualTo(("Build the second floor?", "3 days", true)));
            Situations.Ok(sim, floor.Action.Create(Situations.T(sim)));
            Assert.That(BusinessSheet.Build(ctx, b.Id, null).Lines.Single(l => l.Label == "A second floor").Value, Is.EqualTo("Being built. The ground floor stays open."));
            sim.AdvanceTo(Situations.T(sim) + 73 * 3600);
            Assert.That(BusinessSheet.Build(ctx, b.Id, null).Icon, Is.EqualTo("mall_1"));
            BusinessVm onMap = MapView.Build(ctx).Businesses.Single(x => x.TypeId == "mall");
            Assert.That((onMap.TileId, onMap.SecondTile, onMap.Picture), Is.EqualTo((397, 398, "mall_1_s")));
        }

        // Your kirana's customers page names the mall's supermarket, and the away card names who came and went.
        [Test]
        public void YourShops()
        {
            Simulation sim = Situations.Mall();
            ViewContext ctx = ViewKit2.Context(sim);
            Business stall = sim.State.Businesses.Businesses.First(x => BusinessRules.TypeOf(sim, x).Kind == ShopKind.Veg);
            SheetVm vm = BusinessSheet.Build(ctx, stall.Id, ShopSheet.Customers);
            LineVm mall = vm.Lines.Single(l => l.Label == "The supermarket in your mall");
            Assert.That((mall.Icon, mall.Note), Is.EqualTo(("trade_supermarket", "15% of customers while the mall is open")));
            WhyTests.AssertWords(mall.Label, WhyView.Build(ctx, mall.WhyKey, mall.WhyId));
            Assert.That(MallSheets.Away(ctx, new TenantMovedIn(0, 1, 1, "Radha Shoes")), Is.EqualTo("Radha Shoes opened in your mall."));
            Assert.That(MallSheets.Away(ctx, new TenantLeft(0, 1, 1, "Radha Shoes", true)), Does.Contain("couldn't carry its rent"));
            LineVm One(params SimEvent[] e) { return MallSheets.Gone(ctx, e); }
            Assert.That(One(new TenantMovedIn(0, 1, 1, "Radha Shoes")), Is.Null);
            Assert.That(One(new TenantLeft(0, 1, 1, "Radha Shoes", false)).Value, Is.EqualTo("Radha Shoes left your mall: its lease ended."));
            Assert.That(One(new TenantLeft(0, 1, 1, "Radha Shoes", false), new TenantLeft(0, 1, 2, "Halo Mobiles", true)).Value, Is.EqualTo("Radha Shoes and Halo Mobiles left your mall."));
        }
    }
}
