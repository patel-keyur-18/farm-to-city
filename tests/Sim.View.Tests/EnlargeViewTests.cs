using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-346 (spec 047 §3.5, §7, Previews 77 and 78): how full each public building is, the page that enlarges it, its card, the treasury's row and the map's pictures.</summary>
    public class EnlargeViewTests
    {
        /// <summary>A Town where all eight stand and about 1,250 people live, most of them in the old village.</summary>
        private static Simulation Town()
        {
            Simulation sim = Situations.Township();
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town");
            Situations.SetCash(sim, 600_000_000_00);
            Assert.That(sim.Execute(new GiveToTreasury(sim.State.Clock.SimTime, 5_000_000 * 100)).Accepted, Is.True);
            foreach (int i in new[] { CivicDef.Hall, CivicDef.Playground }) CivicRules.Post(sim, i).Built = true;
            foreach (int u in new[] { UtilityDef.Grid, UtilityDef.Collection, UtilityDef.Recycling, UtilityDef.Treatment, UtilityDef.Sewage }) sim.State.Township.UtilitiesBuilt |= 1 << u;
            ClinicRules.State(sim).Status = ClinicStatus.Open;
            ClinicRules.State(sim).Doctor = DoctorStatus.InPost;
            SecondarySchoolRules.State(sim).Status = DistrictBuildStatus.Open;
            StationRules.State(sim, StationRules.Police).Status = DistrictBuildStatus.Open;
            sim.State.Township.Cohort.Joined = true;
            sim.State.Township.Cohort.Households = 0;
            sim.State.Township.Cohort.Households = (1253 - TreasuryRules.Residents(sim)) / CohortRules.Def(sim).PeoplePerHousehold;
            sim.DrainEvents();
            return sim;
        }

        private static SheetVm Page(Simulation sim, int b) { return FieldSheets.ForTile(ViewKit2.Context(sim), EnlargeRules.Tile(sim, b)); }

        private static LineVm Room(Simulation sim, int b) { return Page(sim, b).Lines.Single(l => l.WhyKey == EnlargeSheet.Why && l.WhyId == b * 10 + EnlargeSheet.Room); }

        private static void AssertWhys(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
        }

        private static ConfirmCardVm Card(Simulation sim, Command c) { return ConfirmCards.For(ViewKit2.Context(sim), c); }

        [Test]
        public void EveryBuilding_ItsRoomFirst()
        {
            Simulation sim = Town();
            int people = TreasuryRules.Residents(sim);
            Assert.That(people, Is.InRange(1240, 1253));
            foreach (EnlargeBuildingDef d in EnlargeRules.Def(sim).Buildings)
            {
                SheetVm vm = Page(sim, d.Building);
                LineVm room = Room(sim, d.Building);
                Assert.That(vm.Lines.First(l => !l.Banner).Label, Is.EqualTo(room.Label), RepairRules.Ids[d.Building] + ": first");
                Assert.That(room.Label, Does.StartWith("Room for "));
                Assert.That(room.Action, Is.Not.Null, RepairRules.Ids[d.Building] + " has a next size");
                Assert.That(vm.Lines.Count(l => l.Label == "Capacity"), Is.Zero, "said once");
                Assert.That(room.Action.Kind, Is.EqualTo(EnlargeRules.NearlyFull(sim, d.Building) ? ActionKind.Primary : ActionKind.Secondary));
                AssertWhys(sim, vm);
            }
            LineVm hall = Room(sim, RepairRules.Hall);
            Assert.That(hall.Label, Is.EqualTo("Room for 600 people"));
            Assert.That(hall.Note, Is.EqualTo("Twice as many as it has room for: each family gets about half of it."));
            Assert.That(hall.NoteTone, Is.EqualTo(Tone.Warn));
            Assert.That(Room(sim, RepairRules.Sewage).Note, Is.Null, "there is room");
        }

        [Test]
        public void ThePage_TheCard_TheWork()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            foreach (EnlargeBuildingDef d in EnlargeRules.Def(sim).Buildings)
            {
                SheetVm vm = EnlargeSheet.Build(ctx, d.Building);
                Assert.That(vm.Title, Is.EqualTo("Enlarge " + ctx.Strings.Get("repair.name." + RepairRules.Ids[d.Building])));
                Assert.That(vm.Lines.Count(l => l.WhyKey == EnlargeSheet.Why), Is.GreaterThanOrEqualTo(5));
                Assert.That(vm.Actions.Count, Is.LessThanOrEqualTo(2), "one line of buttons");
                AssertWhys(sim, vm);
            }
            SheetVm hall = EnlargeSheet.Build(ctx, RepairRules.Hall);
            Assert.That(hall.Lines.Single(l => l.Label == "Room").Value, Is.EqualTo("600 people now, 1,500 after"));
            Assert.That(hall.Lines.Single(l => l.Label == "Belonging for every home").Value, Does.EndWith("100% after"));
            Assert.That(hall.Actions.Select(a => a.Label), Is.EqualTo(new[] { "Enlarge it", "Give to the town" }));

            Command go = hall.Actions[0].Create(sim.State.Clock.SimTime);
            ConfirmCardVm card = Card(sim, go);
            Assert.That(card.Title, Is.EqualTo("Enlarge the community hall?"));
            Assert.That(card.GoLabel, Does.StartWith("Enlarge for "));
            Assert.That(card.Warning, Does.Contain(" a season to Safety. "));
            Assert.That(sim.Execute(go).Accepted, Is.True);
            LineVm room = Room(sim, RepairRules.Hall);
            Assert.That(room.Action, Is.Null);
            Assert.That(room.Note, Does.StartWith("Being enlarged to 1,500").And.EndsWith("It stays open."));
            Assert.That(EnlargeSheet.Offers(sim, RepairRules.Hall), Is.False);

            Assert.That(EnlargeSheet.Build(ctx, RepairRules.Treatment).Lines.Any(l => l.IsHeader && l.Label == "How to pay"), Is.True, "a dear step offers its ways to pay");
            ConfirmCardVm clinic = Card(sim, new CommissionWorks(sim.State.Clock.SimTime, "clinic_2"));
            Assert.That(clinic.Rows.Any(r => r.Label == "The district's builders"), Is.True);
            Assert.That(clinic.Warning, Does.Contain("Health"));
        }

        [Test]
        public void TheTreasury_And_TheList()
        {
            Simulation sim = Town();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm list = EnlargeSheet.List(ctx);
            Assert.That(list.Lines[0].Label, Is.EqualTo("The clinic"), "the fullest first");
            Assert.That(list.Lines[0].Note, Is.EqualTo("3 times as many as it has room for"));
            AssertWhys(sim, list);
            LineVm row = TreasurySheet.Build(ctx).Lines.Single(l => l.Action?.Opens?.Kind == EnlargeSheet.ListKind);
            Assert.That(row.Label, Does.EndWith("buildings are too small"));
            Assert.That(row.Value, Does.StartWith("The clinic first: room for 400, and "));
            sim.State.Township.Cohort.Households = 10;
            Assert.That(TreasurySheet.Build(ctx).Lines.Any(l => l.Action?.Opens?.Kind == EnlargeSheet.ListKind), Is.False, "room everywhere");
        }

        [Test]
        public void TheMap()
        {
            Simulation sim = Town();
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.Enlarged.Count, Is.EqualTo(8));
            Assert.That(map.Enlarged.All(e => !e.Works), Is.True);
            var rows = MarkArtTests.Rows(); // every size of every building has its picture (AC-7, Preview 78)
            foreach (EnlargeBuildingDef d in EnlargeRules.Def(sim).Buildings)
                for (int i = 0; i <= d.Steps.Count; i++)
                {
                    EnlargeRules.State(sim, d.Building).Step = i;
                    Assert.That(rows.ContainsKey(EnlargeSheet.Picture(sim, d.Building)), Is.True, EnlargeSheet.Picture(sim, d.Building));
                    if (i == d.Steps.Count) EnlargeRules.State(sim, d.Building).Step = 0;
                }
            EnlargeRules.State(sim, RepairRules.Hall).Step = 1;
            Assert.That(sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, "playground_2")).Accepted, Is.True);
            map = MapView.Build(ViewKit2.Context(sim));
            EnlargedVm hall = map.Enlarged.Single(e => e.Tile == EnlargeRules.Tile(sim, RepairRules.Hall)), ground = map.Enlarged.Single(e => e.Tile == EnlargeRules.Tile(sim, RepairRules.Playground));
            Assert.That((hall.Picture, hall.Works, hall.Walled), Is.EqualTo(("village_hall_1_e", false, true)));
            Assert.That((ground.Picture, ground.Works, ground.Walled), Is.EqualTo(("village_playground_e", true, false)));
        }
    }
}
