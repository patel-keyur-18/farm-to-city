using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 034 §3.1 (US-288): the naming card, the renames and the names where they show.</summary>
    public class NamingViewTests
    {
        private static Simulation Named(string founder = "Ravi", string town = "Kesarpur")
        {
            Simulation sim = ViewKit.NewGame();
            Assert.That(sim.Execute(new NameTown(sim.State.Clock.SimTime, founder, town)).Accepted, Is.True);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_00), new Posting(Account.Sales, -50_000_00)); // a new town's cash is mostly the season's food, paid ahead
            return sim;
        }

        private static void Pay(Simulation sim, long keep)
        {
            long spend = sim.State.Ledger.Cash - keep;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.LivingCosts, spend), new Posting(Account.Cash, -spend));
        }

        // AC-1: the card offers a suggestion in each box and Start at once; the letter greets by name.
        [Test]
        public void NamingBeforeLetter()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            NameCardVm card = NamingCard.New(ctx);
            Assert.That(card.Title, Is.EqualTo("Name your founder and your town"));
            Assert.That(card.Fields.Select(f => f.Label), Is.EqualTo(new[] { "Founder", "Family name", "Town" }));
            Assert.That(card.Fields.All(f => !string.IsNullOrEmpty(f.Value) && f.Error == null), Is.True, "a suggestion in each box");
            Assert.That((card.CanSubmit, card.CancelLabel, card.SubmitLabel), Is.EqualTo((true, (string)null, "Start")), "the new town's card has to be answered");
            Assert.That(card.Hint, Is.EqualTo("The family name can wait. Each can be changed once, for coins."));
            Assert.That(NamingCard.Suggest(ctx, NamingCard.TownField, 3), Is.EqualTo(NamingCard.Suggest(ctx, NamingCard.TownField, 3)), "the die is the town's own");
            Assert.That(Letter.Page(ctx, "welcome", false, GuideKit.Info(sim), 0).Text, Does.StartWith("My dear beta,"), "unnamed: as it was");
            Assert.That(sim.Execute(NamingCard.Command(card, sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(Letter.Page(ctx, "welcome", false, GuideKit.Info(sim), 0).Text, Does.StartWith("My dear " + sim.State.Farm.Founder.Name + ","));
            foreach (var n in sim.Config.Game.People.Names.Where(x => !x.Female))
                Assert.That(NamingRules.Check(sim.Config.Game.Naming, ctx.Strings.Get(n.NameKey)), Is.EqualTo(NameProblem.None), "every founder suggestion is a valid name");
        }

        // AC-2 on the card: each reason under its box, and Start greyed.
        [Test]
        public void CardReasons()
        {
            ViewContext ctx = ViewKit2.Context(ViewKit.NewGame());
            NameCardVm card = NamingCard.New(ctx);
            card.Fields[0].Value = "R";
            card.Fields[1].Value = ""; // the family name can wait
            card.Fields[2].Value = "Kesarpur2";
            NamingCard.Check(ctx, card);
            Assert.That(card.Fields.Select(f => f.Error), Is.EqualTo(new[] { "Use 2–16 letters", null, "Letters only" }));
            Assert.That(card.CanSubmit, Is.False);
        }

        // AC-3: the other town's name can't be taken, capitals ignored, and is never the card's suggestion (the sprint's review).
        [Test]
        public void TownNameDiffers()
        {
            ViewContext ctx = ViewKit2.Context(ViewKit.NewGame());
            ctx.Towns = new[] { new TownInfo { Slot = 1, Exists = true, Open = true }, new TownInfo { Slot = 2, Exists = true, Name = "Kesarpur" } };
            NameCardVm card = NamingCard.New(ctx);
            card.Fields[2].Value = "kesarpur";
            NamingCard.Check(ctx, card);
            Assert.That(card.Fields[2].Error, Is.EqualTo("Your other town is already called Kesarpur"));
            Assert.That(card.CanSubmit, Is.False);
            card.Fields[2].Value = "Neelgaon";
            NamingCard.Check(ctx, card);
            Assert.That((card.Fields[2].Error, card.CanSubmit), Is.EqualTo(((string)null, true)));

            // The other town already holds this town's first suggestion: the card suggests the next one and opens ready.
            ViewContext alone = ViewKit2.Context(ctx.Sim);
            string first = NamingCard.Suggest(alone, NamingCard.TownField, 0);
            ctx.Towns = new[] { new TownInfo { Slot = 1, Exists = true, Open = true }, new TownInfo { Slot = 2, Exists = true, Name = first.ToUpperInvariant() } };
            card = NamingCard.New(ctx);
            NamingCard.Check(ctx, card);
            Assert.That((card.Fields[2].Value == first, card.Fields[2].Error, card.CanSubmit), Is.EqualTo((false, (string)null, true)));
        }

        // AC-4 on screen: the rename row's price, "Need …" when short, "Name set for good" once used; the card's price on its button.
        [Test]
        public void RenameRows()
        {
            Simulation sim = Named();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm founder = FounderSheet.Build(ctx);
            LineVm row = founder.Lines.Single(l => l.Label == "Your name");
            Assert.That((row.Value, row.Action.Id, row.Action.Label, row.Action.Enabled), Is.EqualTo(("Ravi", NamingCard.RenameFounderId, "Change name", true)));
            NameCardVm card = NamingCard.Rename(ctx, false);
            Assert.That((card.Title, card.SubmitDetail, card.CancelLabel), Is.EqualTo(("Change your founder's name", "Pay 5,000", "Not now")));
            Assert.That(card.CanSubmit, Is.False, "the same name is no change");
            card.Fields[0].Value = "Mohan";
            NamingCard.Check(ctx, card);
            Assert.That(card.CanSubmit, Is.True);
            Assert.That(sim.Execute(NamingCard.Command(card, sim.State.Clock.SimTime)).Accepted, Is.True);
            row = FounderSheet.Build(ctx).Lines.Single(l => l.Label == "Your name");
            Assert.That((row.Value, row.Action.Label, row.Action.Enabled), Is.EqualTo(("Mohan", "Name set for good", false)));

            NameCardVm town = NamingCard.Rename(ctx, true);
            Assert.That(town.SubmitDetail, Is.EqualTo("Pay 20,000"));
            Pay(sim, NamingRules.RenameCost(sim, true) - 100);
            ActionVm need = NamingCard.RenameAction(ctx, true);
            Assert.That((need.Enabled, need.Detail), Is.EqualTo((false, "Need 20,000")));
            town.Fields[0].Value = "Neelgaon";
            NamingCard.Check(ctx, town);
            Assert.That(town.CanSubmit, Is.False, "never on credit");
        }

        // AC-6: the name everywhere "Town 1" showed.
        [Test]
        public void NameEverywhere()
        {
            Simulation sim = Named("Ravi", "Amla Ghat");
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(SettingsSheet.HudTownName(ctx, false), Is.EqualTo("Amla Ghat"), "always, not only with two towns");
            ctx.TownName = SettingsSheet.HudTownName(ctx, false);
            Assert.That(HudView.Build(ctx).DateText, Does.StartWith("Amla Ghat · "));
            Simulation unnamed = ViewKit.NewGame();
            ViewContext plain = ViewKit2.Context(unnamed);
            Assert.That(SettingsSheet.HudTownName(plain, false), Is.Null, "one unnamed town: as it was");
            Assert.That(SettingsSheet.HudTownName(plain, true), Is.EqualTo("Town 1"));

            ctx.Towns = new[] { new TownInfo { Slot = 1, Exists = true, Open = true }, new TownInfo { Slot = 2, Exists = true, Name = "Neelgaon", Day = 3 } };
            var info = new SettingsInfo { OpenTown = 1, Towns = ctx.Towns, NowWallUtc = TestSimWall, UtcOffsetMinutes = 330 };
            SheetVm settings = SettingsSheet.Build(ctx, info);
            LineVm open = settings.Lines.Single(l => l.Label == "Amla Ghat");
            Assert.That((open.Action.Id, open.Action.Label, open.Note), Is.EqualTo((NamingCard.RenameTownId, "Change name", "Open now")));
            Assert.That(settings.Lines.Any(l => l.Label == "Neelgaon" && l.Action.Label == "Switch"), Is.True, "the other town by its own name");
            Assert.That(Cards.SwitchTown(ctx, 1, 2).Title, Is.EqualTo("Switch to Neelgaon?"));
            Assert.That(NotificationText.For(ctx, new PlannedNotification { Kind = NotifyKind.LoanMissed, Count = 1 }, 2).Title, Is.EqualTo("Neelgaon · A loan payment was missed"));
            Assert.That(SettingsSheet.TownName(ctx, 1), Is.EqualTo("Amla Ghat"));
            Assert.That(LoaderView.Words(ctx.Strings, LoaderStep.Content, LoaderView.TownName(ctx.Strings, 1, "Amla Ghat"), 0), Is.EqualTo("Opening Amla Ghat…"), "the loader (US-289)");
        }

        private const long TestSimWall = 1_800_000_000;
    }
}
