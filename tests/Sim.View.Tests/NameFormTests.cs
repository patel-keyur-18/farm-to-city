using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-347 (spec 048 §3.4, §3.7, Preview 74): where the full name shows, where the first, where the family's; and the founder's own family name on its cards.</summary>
    public class NameFormTests
    {
        private static Citizen Named(ViewContext ctx, string first) { return ctx.Sim.State.Citizens.Citizens.Single(c => c.Living && TownWords.First(ctx, c) == first); }

        // AC-9.
        [Test]
        public void EachPlace()
        {
            Simulation sim = Situations.Town();
            ViewContext ctx = ViewKit2.Context(sim);
            Citizen manoj = Named(ctx, "Manoj"), kamala = Named(ctx, "Kamala");
            Household home = sim.State.Citizens.Household(manoj.HouseholdId);

            // A person's card gives both names; where they live, the family inside the sentence.
            SheetVm card = CitizenSheet.Build(ctx, manoj.Id);
            Assert.That(card.Title, Is.EqualTo("Manoj Negi"));
            Assert.That(card.Lines.Single(l => l.Label == "Lives in").Value, Is.EqualTo("Family house 1 · the Negi family"));

            // The family's own page has the name on top, so its members and tree go by first names.
            SheetVm page = HouseholdSheet.Build(ctx, home.Id);
            Assert.That(page.Title, Is.EqualTo("The Negi family"));
            Assert.That(page.Lines.Where(l => l.Opens?.Kind == "Citizen").Select(l => l.Label), Is.EquivalentTo(new[] { "Kamala", "Manoj", "Usha", "Ravi", "Asha" }));
            Assert.That(page.Lines.First(l => l.Tree != null).Tree.Generations[0].Single().Text, Is.EqualTo("Kamala (66)"));
            LineVm row = TownSheet.Build(ctx).Lines.Single(l => l.Opens?.Kind == "Household" && l.Opens.Value.Id == home.Id);
            Assert.That((row.Label, row.Value.Split('·')[0].Trim()), Is.EqualTo(("The Negi family", "5 people")));

            // The hiring board introduces people; the offer's title, a button's words, has the first name.
            var a = new Applicant { Id = 900, Name = manoj.Name, Skill = 60, CitizenId = manoj.Id, SkillKnown = true, SecondTraitKnown = true };
            Assert.That(PeopleWords.Name(ctx, a.Name), Is.EqualTo("Manoj Negi"));
            sim.State.People.Applicants.Add(a);
            Assert.That(HiringBoard.TownOffer(ctx, manoj.Id).Title, Is.EqualTo("Offer Manoj the job"));

            // A phone note: a person by both names, a family by its name; one without a family name as before.
            string Note(NotifyKind k, string who) { return NotificationText.For(ctx, new PlannedNotification { Kind = k, Count = 1, CropId = who }).Title; }
            Assert.That(Note(NotifyKind.HandRetired, "name.manoj|surname.negi"), Is.EqualTo("Manoj Negi has retired"));
            Assert.That(Note(NotifyKind.HrEvent, "name.manoj|surname.negi"), Is.EqualTo("Manoj Negi needs a word with you"));
            Assert.That(Note(NotifyKind.FamilyMovedIn, "name.manoj|surname.negi"), Is.EqualTo("The Negi family moved in"));
            Assert.That(Note(NotifyKind.HouseholdLeft, "name.manoj"), Is.EqualTo("Manoj's family has left"));
            Assert.That(Note(NotifyKind.HouseholdLeft, AbsenceItem.Alone + "name.manoj|surname.negi"), Is.EqualTo("Manoj Negi has left"), "somebody who lived alone");

            // Two families of one name on a page also say whose they are.
            Assert.That(TownWords.Household(ctx, home), Is.EqualTo("The Negi family"));
            var other = new Household { Id = 9_999, HomeId = home.HomeId };
            other.Members.AddRange(new[] { kamala.Id, manoj.Id });
            Assert.That(TownWords.HouseholdMid(ctx, other, new List<Household> { home, other }), Is.EqualTo("the Negi family (Kamala)"));
        }

        // The sprint's review: two families of one name quarrel, each by its head; a family's name inside a sentence is not capitalised.
        [Test]
        public void InsideASentence()
        {
            Simulation sim = Situations.TownshipBuilt();
            ViewContext ctx = ViewKit2.Context(sim);
            var hs = sim.State.Citizens.Households.Where(h => h.Members.Count > 1).Take(2).ToList();
            Citizen a = sim.State.Citizens.Citizen(hs[0].Members[0]), b = sim.State.Citizens.Citizen(hs[1].Members[0]);
            b.Name = b.Name.With(a.Name.Family);
            string family = ctx.Strings.Get(sim.Config.Game.People.FamilyNames[a.Name.Family].NameKey);
            var e = new Sim.Core.Town.PendingEvent { Id = 77, Def = Sim.Core.Town.EventRules.Def(sim).IndexOf("dispute"), Target = hs[0].Id, Target2 = hs[1].Id };
            Sim.Core.Town.EventRules.State(sim).Waiting.Add(e);
            Assert.That(EventSheet.Card(ctx, 77).Lines.Select(l => l.Label), Does.Contain("The " + family + " family (" + TownWords.First(ctx, a) + ") and the " + family + " family (" + TownWords.First(ctx, b) + ") are quarrelling over a boundary."));
        }

        // The dice: a first and a family name that belong together; a name the player typed stays.
        [Test]
        public void TheDice()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            NameCardVm card = NamingCard.New(ctx);
            NameFieldVm first = card.Fields[0], family = card.Fields[1];
            var seen = new HashSet<string>();
            for (int roll = 1; roll <= 60; roll++)
            {
                string before = family.Value;
                NamingCard.Roll(ctx, card, roll % 3 == 0 ? NamingCard.FamilyField : NamingCard.FounderField, roll);
                Assert.That(NameRules.BelongTogether(sim, first.Value, family.Value), Is.True, first.Value + " " + family.Value);
                if (roll % 3 == 0) Assert.That(family.Value, Is.Not.EqualTo(before), "the die always turns");
                seen.Add(family.Value);
            }
            Assert.That(seen.Count, Is.GreaterThan(15), "many of them");
            family.Value = "Patel"; // typed
            for (int roll = 61; roll <= 90; roll++) NamingCard.Roll(ctx, card, NamingCard.FounderField, roll);
            Assert.That(family.Value, Is.EqualTo("Patel"));

            // A bride's and children's names belong with the founder's.
            Assert.That(sim.Execute(new NameTown(sim.State.Clock.SimTime, "Yusuf", "Kesarpur", "Khan")).Accepted, Is.True);
            for (int roll = 0; roll < 40; roll++) Assert.That(NameRules.BelongTogether(sim, NamingCard.Suggest(ctx, NamingCard.BrideField, roll), "Khan"), Is.True);
        }

        // AC-10 on screen: the third box, the one-box card, the row, and both names on the rename.
        [Test]
        public void TheFoundersFamilyName()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            NameCardVm card = NamingCard.New(ctx);
            NameFieldVm family = card.Fields.Single(f => f.Id == NamingCard.FamilyField);
            Assert.That(family.Value, Is.Not.Empty, "a suggestion");
            Assert.That(sim.State.People.Roster.Select(n => PeopleWords.Name(ctx, n.Name)), Has.None.EndsWith(" " + family.Value), "one nobody has, on a card nobody has seen the town before");
            family.Value = "K";
            NamingCard.Check(ctx, card);
            Assert.That((family.Error, card.CanSubmit), Is.EqualTo(("Use 2–16 letters", false)));
            family.Value = "";
            NamingCard.Check(ctx, card);
            Assert.That((family.Error, card.CanSubmit), Is.EqualTo(((string)null, true)), "it can wait");
            card.Fields[0].Value = "Ravi Patel";
            Assert.That(sim.Execute(NamingCard.Command(card, sim.State.Clock.SimTime)).Accepted, Is.True);

            // The row while there is none; its card offers the last word of a name typed as two.
            LineVm Row() { return FounderSheet.Build(ctx).Lines.SingleOrDefault(l => l.Label == "Your family name"); }
            Assert.That((Row().Value, Row().Action.Label, Row().Action.Detail, Row().Action.Id), Is.EqualTo(("None yet: your wife and children will carry it", "Add", "Free", NamingCard.AddFamilyId)));
            card = NamingCard.Family(ctx);
            Assert.That((card.Title, card.Fields.Single().Value, card.SubmitLabel, card.CancelLabel), Is.EqualTo(("Your family name", "Patel", "Keep this name", "Not now")));
            Assert.That(card.Text, Does.EndWith("What is yours, Ravi?"));
            Assert.That(card.Hint, Is.EqualTo("It is free. Your wife and children will carry it."));
            sim.State.Farm.Founder.FamilyNameAsked = false; // as in a town from before
            Assert.That(NamingCard.Family(ctx).Hint, Does.EndWith("in You and your family."));
            Assert.That(sim.Execute(NamingCard.Command(card, sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(Row(), Is.Null);
            Assert.That(FounderSheet.Build(ctx).Lines.Single(l => l.Label == "Your name").Value, Is.EqualTo("Ravi Patel"));

            // One payment, either name or both.
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_00), new Posting(Account.Sales, -50_000_00));
            card = NamingCard.Rename(ctx, false);
            Assert.That(card.Fields.Select(f => (f.Label, f.Value)), Is.EqualTo(new[] { ("First name", "Ravi"), ("Family name", "Patel") }));
            Assert.That(card.CanSubmit, Is.False, "nothing changed yet");
            card.Fields[1].Value = "Shah";
            NamingCard.Check(ctx, card);
            Assert.That(card.CanSubmit, Is.True);
            Assert.That(sim.Execute(NamingCard.Command(card, sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That((sim.State.Farm.Founder.Name, sim.State.Farm.Founder.FamilyName, sim.State.Farm.Founder.RenameUsed), Is.EqualTo(("Ravi", "Shah", true)));
        }
    }
}
