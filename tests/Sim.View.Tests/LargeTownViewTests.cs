using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.People;
using Sim.Core.Tests;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-343.T5 (Preview 75): the Town page and Hire labourers stay short and quick in a large town.</summary>
    public class LargeTownViewTests
    {
        private static Simulation Town(int people)
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Assert.That(sim.Execute(new DebugNextEra()).Accepted, Is.True);
            BigTown.Fill(sim, people);
            sim.DrainEvents();
            return sim;
        }

        private static List<LineVm> Families(SheetVm vm) { return vm.Lines.Where(l => l.Opens.HasValue && l.Opens.Value.Kind == "Household").ToList(); }

        private static LineVm Wide(SheetVm vm, string id) { return vm.Lines.SingleOrDefault(l => l.Wide != null && l.Wide.Id == id); }

        [Test]
        public void TownPage_TwentyAtATime()
        {
            Simulation sim = Town(300);
            ViewContext ctx = ViewKit2.Context(sim);
            int all = sim.State.Citizens.Households.Count;
            Assert.That(all, Is.GreaterThan(60));
            SheetVm vm = TownSheet.Build(ctx);
            Assert.That(Families(vm).Count, Is.EqualTo(20));
            Assert.That(vm.Lines.Single(l => l.Action?.Id == "find").Action.Opens.Value.Kind, Is.EqualTo(FindFamilySheet.Kind));
            LineVm more = Wide(vm, "replace:more");
            Assert.That(more.Label, Is.EqualTo("20 of " + all + " families"));
            Assert.That(more.Wide.Label, Is.EqualTo("Show 20 more"));

            // Page after page, in the same order, every family once.
            var seen = new List<long>();
            for (int guard = 0; more != null && guard < 100; guard++)
            {
                SheetRequest next = more.Wide.Opens.Value;
                Assert.That(next.Kind, Is.EqualTo("Town"));
                vm = TownSheet.Build(ctx, next.Arg, (int)next.Id);
                more = Wide(vm, "replace:more");
            }
            seen.AddRange(Families(vm).Select(l => l.Opens.Value.Id));
            Assert.That(seen.Count, Is.EqualTo(all));
            Assert.That(seen.Distinct().Count(), Is.EqualTo(all));
            Assert.That(seen.Select(id => sim.State.Citizens.Household(id).Happiness), Is.Ordered, "least happy first");
        }

        [Test]
        public void TownPage_NewsFiveThenAll()
        {
            Simulation sim = Town(300);
            var ctx = ViewKit2.Context(sim);
            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 3600);
            int news = TownNews.ThisSeason(ctx).Count;
            Assert.That(news, Is.GreaterThan(6), "a close in a town of 300 has births, weddings and deaths");
            SheetVm vm = TownSheet.Build(ctx);
            Assert.That(vm.Lines.Count(l => TownNews.ThisSeason(ctx).Contains(l.Label)), Is.EqualTo(5));
            LineVm all = Wide(vm, "replace:news");
            Assert.That(all.Wide.Label, Is.EqualTo("Show all " + news));
            SheetVm open = TownSheet.Build(ctx, all.Wide.Opens.Value.Arg, (int)all.Wide.Opens.Value.Id);
            Assert.That(open.Lines.Count(l => TownNews.ThisSeason(ctx).Contains(l.Label)), Is.EqualTo(news));
            Assert.That(Wide(open, "replace:news"), Is.Null);
            Assert.That(Families(open).Select(l => l.Opens.Value.Id), Is.EqualTo(Families(vm).Select(l => l.Opens.Value.Id)), "the order is kept");
        }

        [Test]
        public void SmallTown_NoSearch_NoButton()
        {
            Simulation sim = Town(40);
            SheetVm vm = TownSheet.Build(ViewKit2.Context(sim));
            Assert.That(sim.State.Citizens.Households.Count, Is.LessThanOrEqualTo(20));
            Assert.That(Families(vm).Count, Is.EqualTo(sim.State.Citizens.Households.Count));
            Assert.That(vm.Lines.Any(l => l.Wide != null && l.Wide.Id == "replace:more" || l.Action?.Id == "find"), Is.False);
        }

        [Test]
        public void FindFamily_ByStartOfAnyName()
        {
            Simulation sim = Town(300);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(FindFamilySheet.Build(ctx).Lines, Is.Empty, "nothing typed, nothing listed");
            Household x = sim.State.Citizens.Households[7];
            string head = TownWords.Name(ctx, sim.State.Citizens.Citizen(x.Members[0]));
            foreach (string typed in new[] { head, head.ToLowerInvariant(), " " + head.Substring(0, 3) + " " })
            {
                List<Household> found = FindFamilySheet.Find(ctx, typed);
                Assert.That(found, Does.Contain(x), typed);
                Assert.That(found.Distinct().Count(), Is.EqualTo(found.Count));
                foreach (Household f in found)
                    Assert.That(f.Members.Any(m => TownWords.Name(ctx, sim.State.Citizens.Citizen(m)).IndexOf(typed.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0), Is.True);
            }
            SheetVm all = FindFamilySheet.Build(ctx, "a");
            int n = FindFamilySheet.Find(ctx, "a").Count;
            Assert.That(n, Is.GreaterThan(20));
            Assert.That(Families(all).Count, Is.EqualTo(20));
            Assert.That(all.Lines[0].Label, Is.EqualTo("The first 20 of " + n + " families found"));
            // A family found by somebody other than its head says who.
            Household other = sim.State.Citizens.Households.First(f => f.Members.Count > 1);
            // Give the next family the same name: now two of them have it.
            foreach (long m in sim.State.Citizens.Households.Last(f => f.Members.Count > 1).Members) sim.State.Citizens.Citizen(m).Name = sim.State.Citizens.Citizen(m).Name.With(sim.State.Citizens.Citizen(other.Members[0]).Name.Family);
            Citizen wife = sim.State.Citizens.Citizen(other.Members[1]);
            LineVm found1 = Families(FindFamilySheet.Build(ctx, TownWords.Name(ctx, wife))).Single();
            Assert.That((found1.Opens.Value.Id, found1.Note), Is.EqualTo((other.Id, found1.Note)), "a full name is one person's (spec 048)");
            Assert.That(found1.Note, Does.StartWith(TownWords.First(ctx, wife) + " lives here"));
            // By the family name: every family that has it, and two of them also say whose they are.
            string family = ctx.Strings.Get(sim.Config.Game.People.FamilyNames[wife.Name.Family].NameKey);
            List<LineVm> same = Families(FindFamilySheet.Build(ctx, family));
            Assert.That(same.Select(l => l.Label), Is.Unique.And.All.Contains(family).And.All.Contains("family ("));
            Assert.That(FindFamilySheet.Build(ctx, "zzz").Lines.Single().Label, Is.EqualTo("Nobody by that name"));
            Assert.That(all.Search.Find("zzz").Single().Label, Is.EqualTo("Nobody by that name"), "the box asks the same");
        }

        [TestCase(700, 0, new[] { 1 })]
        [TestCase(700, 4, new[] { 1, 2, 3, 4 })]
        [TestCase(700, 7, new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase(700, 14, new[] { 1, 2, 3, 4, 5, 6, 8, 10, 14 })]
        [TestCase(700, 20, new[] { 1, 2, 3, 4, 5, 6, 8, 10, 15, 20 })]
        [TestCase(700, 90, new[] { 1, 2, 3, 4, 5, 6, 8, 10, 15, 20 })]
        [TestCase(3, 9, new[] { 1, 2, 3 })]
        [TestCase(0, 9, new int[0])]
        public void HireCounts(int free, int enough, int[] rows)
        {
            Assert.That(PeopleSheet.HireCounts(free, enough), Is.EqualTo(rows));
        }

        // "Enough" is the first number whose hours reach the most care a field can use, and the row says so.
        [Test]
        public void Hire_StopsAtEnough()
        {
            Simulation sim = Town(300);
            foreach (var p in sim.State.Land.Parcels.Where(p => !p.BuilderOwned && sim.Config.Game.Map.Parcels[p.Id].ForSale)) p.Owned = true;
            int sown = 0;
            foreach (var t in sim.State.Land.Tiles.Where(t => t.Terrain == Sim.Core.Definitions.Terrain.Farm))
            {
                if (sown == 12) break;
                foreach (var crop in sim.Config.Game.Farm.Crops)
                    if (sim.Execute(new Sow(sim.State.Clock.SimTime, t.Id, crop.Id, SeedSource.Certified, "none")).Accepted) { sown++; break; }
            }
            ViewContext ctx = ViewKit2.Context(sim);
            int enough = PeopleWords.Enough(ctx);
            TestContext.Out.WriteLine(sown + " fields sown, enough: " + enough);
            Assert.That(enough, Is.InRange(1, 20));
            var cap = sim.Config.Game.Farm.Farm.CareCap;
            var hours = sim.Config.Game.People.Pool.HoursPerDay;
            Assert.That((PeopleRules.CareSupply(sim) + hours.MulRatio(enough, 1)) / FarmSystem.LabourDemand(sim), Is.GreaterThanOrEqualTo(cap));
            Assert.That((PeopleRules.CareSupply(sim) + hours.MulRatio(enough - 1, 1)) / FarmSystem.LabourDemand(sim), Is.LessThan(cap));
            SheetVm vm = PeopleSheet.Hire(ctx);
            List<LineVm> rows = vm.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("hire:")).ToList();
            Assert.That(rows.Count, Is.LessThanOrEqualTo(10));
            Assert.That(rows.Last().Action.Id, Is.EqualTo("hire:" + enough));
            Assert.That(rows.Single(l => l.Note != null).Note, Is.EqualTo("Enough for all your fields"));
            Assert.That(vm.Lines.Last().Label, Does.StartWith("More labourers would add nothing"));
        }

        // Spec 047 §3.6: no page takes over 0.1 s to open at 2,500 people (both took seconds).
        [Test, NonParallelizable]
        public void PagesOpenQuickly()
        {
            Simulation sim = Town(2500);
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (var page in new Dictionary<string, System.Func<SheetVm>> { { "Town", () => TownSheet.Build(ctx) }, { "Hire", () => PeopleSheet.Hire(ctx) }, { "People", () => PeopleSheet.Build(ctx) }, { "Find a family", () => FindFamilySheet.Build(ctx, "a") } })
            {
                double best = double.MaxValue;
                for (int i = 0; i < 4; i++)
                {
                    var w = Stopwatch.StartNew();
                    page.Value();
                    best = System.Math.Min(best, w.Elapsed.TotalMilliseconds);
                }
                TestContext.Out.WriteLine(page.Key + ": " + best.ToString("0.0") + " ms");
                Assert.That(best, Is.LessThan(100), page.Key);
            }
        }
    }
}
