using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-371 and US-372 (ADR 0387, Preview 101): the places a shop can stand, the shared acre, moving there, and the workers' row, card and *Why?*.</summary>
    public class SmallShopViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }
        private static ViewContext Ctx(Simulation sim) { return ViewKit2.Context(sim); }
        private static int Type(Simulation sim, string id) { return sim.Config.Game.Businesses.IndexOfType(id); }

        private static Simulation Town()
        {
            Simulation sim = Situations.Township();
            Situations.SetCash(sim, 20_000_000_00);
            return sim;
        }

        /// <summary>An empty farm acre made yours, set for shops.</summary>
        private static int Acre(Simulation sim, int not = -1)
        {
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Parcel p = sim.State.Land.Parcels[t.ParcelId];
                if (t.Id == not || t.Terrain != Terrain.Farm || t.Occupied || p.Locked || p.Protected || p.Owned) continue;
                typeof(Parcel).GetProperty("Owned").SetValue(p, true);
                typeof(Parcel).GetProperty("Zone").SetValue(p, BusinessRules.Defs(sim).Types[Type(sim, "tea_stall")].Use);
                if (BusinessRules.Place(sim, t.Id) == RejectReason.None) return t.Id;
            }
            Assert.Fail("no such acre");
            return -1;
        }

        private static Business Found(Simulation sim, string id, int tile, int pitch = -1)
        {
            Ok(sim, new FoundBusiness(Now(sim), id, pitch >= 0 ? 0 : tile, 400_000_00, false, null, pitch));
            Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        // A tap on the acre: the shop with See, the free place with Add a shop; what each kind would bring, its plan, and it is built there. Two stand: no place is offered.
        [Test]
        public void SharedAcre_AddAShop()
        {
            Simulation sim = Town();
            int acre = Acre(sim);
            Business tea = Found(sim, "tea_stall", acre);
            SheetVm page = FieldSheets.ForTile(Ctx(sim), acre);
            Assert.That(page.Title, Is.EqualTo("Your shops' acre"));
            Assert.That(page.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Your tea stall", "A free place beside it" }));
            Assert.That(page.Lines[0].Action.Opens.Value.Id, Is.EqualTo(tea.Id));
            Assert.That(page.Lines[1].Note, Does.Contain("egetable stall").And.Contain("only a second tea stall would share them"));
            Assert.That(page.Lines[1].Action.Opens.Value.Kind, Is.EqualTo(ShopAcreSheet.AddKind));

            SheetVm add = ShopAcreSheet.Add(Ctx(sim), acre);
            Assert.That(add.Lines.Select(l => l.Label), Does.Contain("Vegetable stall").And.Contain("Sweet shop").And.Contain("Tea stall").And.Not.Contain("Restaurant"));
            Assert.That(add.Lines.Single(l => l.Label == "Tea stall").Note, Does.StartWith("You already have a tea stall"));
            LineVm veg = add.Lines.Single(l => l.Label == "Vegetable stall");
            Assert.That(veg.Value, Does.Match(@"^[\d.,]+ kg a day · [+−][\d,]+ coins a season$"));
            SheetRequest to = veg.Action.Opens.Value;
            SheetVm plan = BusinessPlanSheet.Build(Ctx(sim), (int)to.Id, BusinessWords.Self(to.Arg), BusinessWords.Loan(to.Arg), 0, -1, BusinessWords.House(to.Arg));
            Assert.That(plan.Lines.Single(l => l.WhyKey == "planProfit").Value, Is.EqualTo(veg.Value.Split("· ")[1].Replace(" a season", "").TrimStart('+')), "the plan is for this very acre");
            foreach (LineVm l in plan.Lines) if (l.WhyKey != null) Assert.That(WhyView.Build(Ctx(sim), l.WhyKey, l.WhyId).Title, Is.Not.Empty, l.Label);
            Ok(sim, plan.Actions.Single().Create(Now(sim)));
            Business stall = sim.State.Businesses.Businesses.Last();
            Assert.That((stall.TileId, stall.Spot), Is.EqualTo((acre, 1)));
            Assert.That(FieldSheets.ForTile(Ctx(sim), acre).Lines.Select(l => l.Label), Is.EqualTo(new[] { "Your tea stall", "Your vegetable stall" }));
            Assert.That(MapView.Build(Ctx(sim)).Businesses.Where(b => b.TileId == acre).Select(b => b.Side), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(BusinessPlacement.ReasonFor(Ctx(sim), acre, Type(sim, "sweet_shop")), Is.EqualTo("Two small shops stand here already"));
        }

        // Every place with its figures and its *Why?*, one of them the best: it has the tag and the green button.
        [Test]
        public void Places_ShowWhatEachBrings([Values("tea_stall", "veg_stall", "sweet_shop", "restaurant")] string id)
        {
            Simulation sim = Town();
            int shop = Acre(sim);
            Found(sim, "kirana", shop);
            Acre(sim, shop);
            SheetVm sheet = ShopPlaceSheet.Build(Ctx(sim), Type(sim, id), "hire");
            var places = sheet.Lines.Where(l => l.WhyKey == ShopSite.Why).ToList();
            Assert.That(places.Count, Is.GreaterThan(1));
            Assert.That(places.Any(l => l.Label == "Beside your kirana"), Is.EqualTo(id != "restaurant"), "a restaurant keeps its acre to itself");
            Assert.That(places.Count(l => l.Tag == "Best place free"), Is.EqualTo(1));
            long Profit(LineVm l) { string v = l.Value.Split("· ")[1]; return long.Parse(new string(v.Where(char.IsDigit).ToArray())) * (v[0] == '−' ? -1 : 1); }
            Assert.That(Profit(places.Single(l => l.Tag != null)), Is.EqualTo(places.Max(Profit)));
            foreach (LineVm l in places)
            {
                WhyVm why = WhyView.Build(Ctx(sim), l.WhyKey, l.WhyId);
                Assert.That(l.Value, Does.EndWith("· " + why.Value), l.Label);
                Assert.That(why.Rows.Count, Is.GreaterThan(3));
                long sum = why.Rows.Where(r => r.Value.EndsWith("coins")).Sum(r => long.Parse(new string(r.Value.Where(char.IsDigit).ToArray())) * (r.Value[0] == '−' ? -1 : 1));
                Assert.That(sum, Is.EqualTo(Profit(l)).Within(5), "its rows add up: " + l.Label);
            }
        }

        // Spec 017 §3.4: the old village comes to the square first, so an acre out of the village gets fewer of it.
        [Test]
        public void TheSquareHasTheOldVillage()
        {
            Simulation sim = Situations.Dairy();
            Acre(sim);
            SheetVm sheet = ShopPlaceSheet.Build(Ctx(sim), Type(sim, "tea_stall"), "hire");
            double Village(LineVm l) { return double.Parse(WhyView.Build(Ctx(sim), l.WhyKey, l.WhyId).Rows[1].Label.Split(": ")[1].Split('%')[0]); }
            var acres = sheet.Lines.Where(l => l.WhyKey == ShopSite.Why && !l.Label.StartsWith("Pitch")).ToList();
            Assert.That(acres, Is.Not.Empty);
            Assert.That(acres.Max(Village), Is.LessThan(Village(sheet.Lines.First(l => l.Label.StartsWith("Pitch")))));
        }

        // A pitch shop moves to your own acre: where it is now first, the places beside it, the card, and it stands there.
        [Test]
        public void MoveToYourAcre()
        {
            Simulation sim = Town();
            int acre = Acre(sim);
            Found(sim, "kirana", acre);
            Business tea = Found(sim, "tea_stall", 0, ShopRules.FreePitch(sim));
            SheetVm move = ShopMoveSheet.Build(Ctx(sim), tea.Id);
            Assert.That(move.Title, Is.EqualTo("Move your tea stall"));
            LineVm now = move.Lines.First(l => l.WhyKey == ShopSite.Why), there = move.Lines.Single(l => l.Label == "Beside your kirana");
            Assert.That(now.Label, Does.StartWith("Where it is now: pitch"));
            Assert.That(now.Action, Is.Null);
            ConfirmCardVm card = ConfirmCards.For(Ctx(sim), there.Action.Create(Now(sim)));
            Assert.That(card.Subtitle, Does.Contain("to Beside your kirana").Or.Contain("to beside your kirana"));
            Ok(sim, there.Action.Create(Now(sim)));
            Assert.That((tea.Pitch, tea.TileId, tea.Spot), Is.EqualTo((-1, acre, 1)));

            // And on to another acre, chosen on the map.
            sim.AdvanceTo(tea.ReadyAt + 60);
            int other = Acre(sim, acre);
            string arg = BusinessWords.MoveArg(tea);
            Assert.That(BusinessWords.Moving(sim, arg), Is.SameAs(tea));
            Assert.That(BusinessPlacement.ReasonFor(Ctx(sim), acre, tea.Type, tea), Is.EqualTo("It stands here now"));
            Assert.That(BusinessPlacement.Hint(Ctx(sim), other, tea.Type, arg), Does.Contain("cups a day").And.Contain("from the middle of your homes"));
            Ok(sim, BusinessPlacement.Move(Ctx(sim), other, tea).Create(Now(sim)));
            Assert.That(tea.TileId, Is.EqualTo(other));
        }

        // The cooks' row: what one more would leave, the card's sum, its *Why?* adds up, the button closes when everybody is served, and letting go.
        [Test]
        public void Team_HireAndLetGo()
        {
            Simulation sim = Town();
            Sim.Core.Tests.BigTown.Fill(sim, 1200);
            Business r = Found(sim, "restaurant", Acre(sim));
            Ok(sim, new RunBusinessYourself(Now(sim), r.Id));
            LineVm Cooks() { return BusinessSheet.Build(Ctx(sim), r.Id).Lines.Single(l => l.WhyKey == TeamView.More); }
            LineVm row = Cooks();
            Assert.That(row.Label, Is.EqualTo("Cooks"));
            Assert.That(row.Value, Does.StartWith("1 of 6 · serving up to 240 portions"));
            Assert.That(row.Action.Enabled, Is.True, row.Note);
            Assert.That(row.Note, Does.Contain("A second cook would leave about"));
            WhyVm why = WhyView.Build(Ctx(sim), row.WhyKey, row.WhyId);
            long Coins(string v) { return long.Parse(new string(v.Where(char.IsDigit).ToArray())) * (v[0] == '−' ? -1 : 1); }
            Assert.That(why.Rows.Where(x => x.Value.EndsWith("coins")).Sum(x => Coins(x.Value)), Is.EqualTo(Coins(why.Value)).Within(3));

            ConfirmCardVm card = ConfirmCards.For(Ctx(sim), row.Action.Create(Now(sim)));
            Assert.That(card.Title, Is.EqualTo("Hire a second cook?"));
            Assert.That(card.Reassure, Is.True);
            Assert.That(card.Warning, Does.Contain(Ctx(sim).Fmt.Coins(HelperRules.Wage(sim, BusinessRules.TypeOf(sim, r))) + " a season"), "the wage of every season after");
            Assert.That(card.Rows.Last().Total, Is.True);
            Ok(sim, row.Action.Create(Now(sim)));
            Assert.That(Cooks().Value, Does.StartWith("2 of 6"));
            Cooks();
            Assert.That(r.Helpers.Count, Is.EqualTo(1), "looking at the page hires nobody");
            LineVm Others() { return BusinessSheet.Build(Ctx(sim), r.Id).Lines.Single(l => l.WhyKey == TeamView.Others); }
            Assert.That(Others().Label, Is.EqualTo("One more cook"));
            Assert.That(WhyView.Build(Ctx(sim), TeamView.Others, r.Id).Rows.Count, Is.EqualTo(4));
            Ok(sim, Others().Action.Create(Now(sim)));
            Assert.That(Others().Note, Is.EqualTo("One goes at the season's end."));
            Assert.That(Others().Action.Label, Is.EqualTo("Keep them"));
            Ok(sim, Others().Action.Create(Now(sim)));
            Assert.That(r.Helpers.Leaving, Is.Zero);

            for (int i = 0; i < 4 && Cooks().Action.Enabled; i++) Ok(sim, Cooks().Action.Create(Now(sim)));
            Assert.That(Cooks().Action.Enabled, Is.False);
        }

        // A tuition centre's acre on the map says its pupils and how near your homes it is.
        [Test]
        public void TuitionHint()
        {
            Simulation sim = Town();
            Assert.That(BusinessPlacement.Hint(Ctx(sim), Acre(sim), Type(sim, "tuition"), "hire"), Does.Match("^\\d+ pupils? · .* a season\\. [\\d,]+ m from the middle of your homes"));
        }
    }
}
