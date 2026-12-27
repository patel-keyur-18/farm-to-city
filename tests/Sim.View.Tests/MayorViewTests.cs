using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-104 (spec 036 §3.9, ADR 0264 G16, Preview 40): your title, the council button's badge and the Town's goals on the progress sheet.</summary>
    public class MayorViewTests
    {
        private static void Set(object o, string property, object value) { o.GetType().GetProperty(property).GetSetMethod(true).Invoke(o, new[] { value }); }

        private static Simulation Named(Simulation sim)
        {
            Set(sim.State.Farm.Founder, "Name", "Sanjay");
            Set(sim.State.Farm.Founder, "TownName", "Chandanwadi");
            return sim;
        }

        // Mayor while you hold the chair, Founder in opposition: the Town sheet's heading, the Founder sheet's subtitle, the hall's row, and a Why?.
        [Test]
        public void Title()
        {
            Simulation sim = Named(Situations.Elections());
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(Mayor.On(sim), Is.True);
            Assert.That(TownSheet.Build(ctx).Title, Is.EqualTo("Mayor Sanjay · Chandanwadi"));
            Assert.That(FounderSheet.Build(ctx).Subtitle, Is.EqualTo("Mayor · Chandanwadi"));
            LineVm chair = FieldSheets.ForTile(ctx, sim.Config.Game.Map.Places.First(p => p.Kind == "council_hall").Tile).Lines.First(l => l.WhyKey == Mayor.Why);
            Assert.That((chair.Label, chair.Value), Is.EqualTo(("The chair", "Mayor Sanjay")));
            WhyVm why = WhyView.Build(ctx, Mayor.Why, 0);
            WhyTests.AssertWords("mayor", why);
            Assert.That(why.Title, Is.EqualTo("Mayor"));

            Simulation opposed = Named(Situations.Opposed());
            ViewContext oc = ViewKit2.Context(opposed);
            Assert.That(TownSheet.Build(oc).Title, Is.EqualTo("Founder Sanjay · Chandanwadi"));
            Assert.That(FounderSheet.Build(oc).Subtitle, Is.EqualTo("Founder · Chandanwadi"));
            WhyVm w = WhyView.Build(oc, Mayor.Why, 0);
            WhyTests.AssertWords("founder", w);
            Assert.That(w.Title, Is.EqualTo("Founder"));
        }

        [Test]
        public void NoTitleBeforeTheTown()
        {
            Simulation sim = Situations.Township();
            Assert.That(Mayor.On(sim), Is.False);
            Assert.That(TownSheet.Build(ViewKit2.Context(sim)).Title, Is.EqualTo("Your people"));
        }

        // ADR 0339: the Treasury button stands from the Township, with the petitions waiting on it, and opens on them; none before the town has a treasury.
        [Test]
        public void TreasuryButtonFromTheTownship()
        {
            Assert.That(HudView.Build(ViewKit2.Context(Situations.Town())).HasCouncil, Is.False, "a Village has no treasury");
            Simulation sim = Situations.TownshipBuilt();
            if (!TownLifeRules.Known(sim)) TownLifeRules.AtClose(sim);
            ViewContext ctx = ViewKit2.Context(sim);
            int open = TownLifeRules.State(sim).Petitions.Count(p => p.Status == PetitionStatus.Open);
            Assert.That((HudView.Build(ctx).HasCouncil, HudView.Build(ctx).CouncilBadge), Is.EqualTo((true, open)));
            Assert.That(ctx.Strings.Get("hud.council"), Is.EqualTo("Treasury"));
            TownLifeRules.State(sim).Petitions.Clear();
            Assert.That(Mayor.Open(sim), Is.EqualTo(new SheetRequest(TreasurySheet.Kind, 0)), "nothing waits: this season's page");
        }

        // The round button: the badge counts petitions waiting and a staged budget change put to a hostile council; a rival's chair means nothing waits.
        [Test]
        public void Button()
        {
            Simulation sim = Situations.Elections();
            HudVm hud = HudView.Build(ViewKit2.Context(sim));
            Assert.That(hud.HasCouncil, Is.True);
            int petitions = TownLifeRules.State(sim).Petitions.Count(p => p.Status == PetitionStatus.Open);
            Assert.That(hud.CouncilBadge, Is.EqualTo(petitions));
            TownLifeRules.State(sim).Petitions.Add(new TownPetition { Id = 91, Topic = Sim.Core.Definitions.PetitionDef.Hall, Side = 1, Households = 5, Status = PetitionStatus.Open });
            Assert.That(HudView.Build(ViewKit2.Context(sim)).CouncilBadge, Is.EqualTo(petitions + 1));
            Assert.That(Mayor.Open(sim).Kind, Is.EqualTo(TreasurySheet.Kind));
            Assert.That(Mayor.Open(sim).Arg, Is.EqualTo(TreasurySheet.LifeTab), "a petition waits: the Town life tab");

            Simulation opposed = Situations.Opposed();
            Assert.That(HudView.Build(ViewKit2.Context(opposed)).CouncilBadge, Is.EqualTo(0), "a rival chair answers petitions");
        }

        // *Becoming a Town*: four goals, each with a Why?, Done once met; the numbers are the gate's.
        [Test]
        public void Goals()
        {
            Simulation sim = Situations.Township();
            Set(sim.State.Era, "Current", sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "township"));
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = ProgressSheet.Build(ctx);
            Assert.That(vm.Title, Is.EqualTo("Becoming a Town"));
            LineVm[] goals = vm.Lines.Where(l => l.WhyKey == "era" && l.WhyId >= 13).ToArray();
            Assert.That(goals.Select(g => g.Label), Is.EqualTo(new[] { "People living in the town", "The secondary school", "Jobs in town", "A budget in surplus" }));
            Assert.That(goals[3].Value, Does.Match(@"^\d of 2 seasons in a row$"));
            // Before 350 people the jobs row says when it counts (ADR 0265), and its Why says why.
            Assert.That(goals[2].Value, Does.EndWith("counts from 350 people"));
            Assert.That(goals[2].Badge, Is.Null);
            Assert.That(WhyView.Build(ctx, goals[2].WhyKey, goals[2].WhyId).Rows.Any(x => (x.Label + x.Value + x.Note).Contains("350 people")), Is.True);
            foreach (LineVm g in goals)
            {
                WhyVm why = WhyView.Build(ctx, g.WhyKey, g.WhyId);
                WhyTests.AssertWords(g.Label, why);
                Assert.That(why.Rows.Count, Is.GreaterThanOrEqualTo(2), g.Label);
            }
            Assert.That(goals.Count(g => g.Badge != null), Is.EqualTo(0));
            TownGateRules.Latch(sim);
            vm = ProgressSheet.Build(ctx);
            Assert.That(vm.Lines.Count(l => l.WhyKey == "era" && l.WhyId >= 13 && l.Badge == "Done"), Is.EqualTo(TownGateRules.Goals.Count(g => TownGateRules.IsMet(sim, g))));
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("The council's first election, a season after the Town; your title is Mayor while you hold the chair"));
        }

        // Spec 036 §3.7, Preview 44: the Jobs Why? lists jobs by kind, who is still looking, and what an employer not yet open would add.
        [Test]
        public void JobsWhyNamesWhatWouldAddJobs()
        {
            Simulation sim = Situations.Township();
            Set(sim.State.Era, "Current", sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "township"));
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm goal = ProgressSheet.Build(ctx).Lines.Single(l => l.Label == "Jobs in town");
            WhyVm why = WhyView.Build(ctx, goal.WhyKey, goal.WhyId);
            WhyTests.AssertWords("jobs gate", why);
            Assert.That(why.Title, Is.EqualTo("Jobs in town"));
            Assert.That(why.Value, Is.EqualTo(TownGateRules.JobsNow(sim) + " of 35"));
            Assert.That(why.Rows.Select(r => r.Label), Does.Contain("Farm hands").And.Contain("Still looking"));
            Assert.That(why.Rows.Single(r => r.Label == "A rice and oil mill would employ").Value, Is.EqualTo("6 to 20"));
            Assert.That(why.Rows.Single(r => r.Label == "A construction firm would employ").Value, Is.EqualTo("6 to 20"));
            Assert.That(why.Rows.Any(r => r.Label.Contains("food processing plant")), Is.False, "a Town business is not named before the Town");
            Assert.That(why.Footnote, Is.EqualTo("The Town needs 35 of them. Found or grow a business, or hire hands."));

            // Once the Town has come the Town sheet's row says the same, and names the Town's own employers.
            Set(sim.State.Era, "Current", sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "town"));
            ctx = ViewKit2.Context(sim);
            LineVm row = TownSheet.Build(ctx, TownSheet.ByHappiness).Lines.Single(l => l.Label == "Jobs in town");
            why = WhyView.Build(ctx, row.WhyKey, row.WhyId);
            Assert.That(why.Rows.Single(r => r.Label == "A food processing plant would employ").Value, Is.EqualTo("10 to 30"));
            Assert.That(why.Footnote, Is.Null, "the goal is behind you");
        }

        [Test]
        public void ChronicleAndCodex()
        {
            Simulation sim = Situations.Township();
            Assert.That(sim.Config.Game.Codex.Cards.Any(c => c.Id == "townCouncil"), Is.True);
            Assert.That(Sim.Core.Definitions.ChronicleDefs.Once(Sim.Core.Definitions.ChronicleKind.Town), Is.True);
        }
    }
}
