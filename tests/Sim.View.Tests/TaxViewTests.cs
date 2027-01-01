using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-140 (spec 022 §7): the Taxes sheet, its preview, a pending rate and your side's rows.</summary>
    public class TaxViewTests
    {
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name); }

        // The sheet: the town's money line, a slider for each tax set from the next season, a note of what a rate would do, who pays and whether the close is covered.
        [Test]
        public void Sheet()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            ulong hash = sim.State.ComputeHash();
            SheetVm vm = TaxSheet.Build(ctx);
            Assert.That(vm.Title, Is.EqualTo("Taxes and policies"));
            Assert.That(vm.Lines.First().Banner, Is.True);
            LineVm house = vm.Lines.Single(l => l.Label == "House tax"), biz = vm.Lines.Single(l => l.Label == "Business tax");
            Assert.That((house.Amount.Min, house.Amount.Max, house.Amount.Start), Is.EqualTo((0L, 24L, 16L)), "tenths of a percent: 0 to 2.4%, now 1.6%");
            Assert.That((biz.Amount.Min, biz.Amount.Max, biz.Amount.Start), Is.EqualTo((0L, 20L, 10L)));
            Assert.That(house.Amount.Words(16), Is.EqualTo("1.6% a year"));
            Assert.That(house.Amount.Set(20).Create(ctx.Now), Is.TypeOf<SetTaxRate>());
            Assert.That(house.WhyKey, Is.EqualTo("taxHouse"));
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash), "a view reads and never changes");
        }

        // AC-7: the preview's revenue change is exactly what the next close does with nothing else changed.
        [Test]
        public void Preview()
        {
            Simulation sim = Situations.Township();
            Sim.Core.Town.LandValueRules.Read(sim); // the first reading of crime adds its term to land value at the next close: settle it before the preview
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm house = TaxSheet.Build(ctx).Lines.Single(l => l.Label == "House tax");
            AmountPick same = house.Amount.Pick(16), up = house.Amount.Pick(24);
            Assert.That(same.Note, Does.Contain("a season · you"));
            // Sprint 51, A10: the whole house tax first (the old village and the builders' homes pay it too), then your part of it.
            long all = TaxRules.Expected(sim, Fixed.Parse("0.016"), Fixed.Zero, out _, out _, out long mine, out _);
            Assert.That(all, Is.GreaterThan(mine));
            Assert.That(same.Note, Does.StartWith(ctx.Fmt.Coins(all) + " a season · you " + ctx.Fmt.Coins(mine)));
            long was = TaxRules.Expected(sim, Fixed.Parse("0.016"), Fixed.Parse("0.10"), out _, out _, out long youNow, out _);
            long will = TaxRules.Expected(sim, Fixed.Parse("0.024"), Fixed.Parse("0.10"), out _, out _, out long youUp, out _);
            Assert.That(up.Note, Does.StartWith("+" + ctx.Fmt.Coins(will - was)).And.Contain("you " + ctx.Fmt.Coins(youUp - youNow)));

            // The close then bills what the preview said, from the rate set now.
            Ok(sim, new SetTaxRate(ctx.Now, TaxKind.House, Fixed.Parse("0.024")));
            long billed = CloseDues.Next(sim).Single(d => d.Kind == DueKind.HouseTax).Amount; // priced at the index the close will have, at the rate in force
            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 3600);
            Assert.That(sim.State.Ledger.Entries.Last(e => e.DescriptionKey == "ledger.houseTax").Postings.Single(p => p.Account == Account.HouseTax).Amount, Is.EqualTo(billed),
                "the season that ended was billed at the rate in force, the new rate starts with the next");
        }

        // ADR 0388, Preview 102: once builders own houses, the slider's line, the treasury's row and the *Why?* name what they pay, and the parts add up.
        [Test]
        public void BuildersPay()
        {
            Simulation sim = Situations.Township();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(TaxSheet.Build(ctx).Lines.Single(l => l.Label == "House tax").Note, Does.Not.Contain("builders"), "none yet");
            Sim.Core.Land.Building mine = sim.State.Land.Buildings.First(b => Sim.Core.People.HouseRules.IsHouse(sim, b));
            var theirs = new Sim.Core.Land.Building();
            foreach ((string name, object value) in new (string, object)[] { ("Id", 9000L), ("Def", mine.Def), ("TileId", mine.TileId), ("Cost", mine.Cost), ("Owner", 1), ("Pucca", true), ("Layout", Sim.Core.Land.HouseLayout.Flats) })
                typeof(Sim.Core.Land.Building).GetProperty(name).SetValue(theirs, value);
            sim.State.Land.Buildings.Add(theirs);
            ctx = ViewKit2.Context(sim);
            Fixed rate = TaxRules.Rate(sim, TaxKind.House);
            string pays = ctx.Fmt.Coins(TaxRules.BuildersPay(sim, rate));
            LineVm house = TaxSheet.Build(ctx).Lines.Single(l => l.Label == "House tax");
            Assert.That(house.Note, Does.EndWith(", 4 of the builders"));
            Assert.That(house.Amount.Pick(16).Note, Does.Contain(" · builders " + pays + " · old village "));
            Assert.That(house.Amount.Pick(24).Note, Does.Contain(" · builders " + ctx.Fmt.Coins(TaxRules.BuildersPay(sim, Fixed.Parse("0.024")) - TaxRules.BuildersPay(sim, rate))));
            Assert.That(TreasurySheet.Build(ctx).Lines.Single(l => l.Label == "House tax").Note, Does.Contain("builders " + pays.Replace(" coins", "")));
            WhyVm why = WhyView.Build(ctx, "taxHouse", 0);
            Assert.That(why.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Your houses", "The builders' houses", "The old village", "Never more than", "Collected by the office" }));
            Assert.That(why.Rows[1].Value, Does.StartWith("4 homes"));
            long Coins(string v) { return long.Parse(new string(v.Split("· ").Last().Where(char.IsDigit).ToArray())); }
            Assert.That(why.Rows.Take(3).Sum(r => Coins(r.Value)), Is.GreaterThanOrEqualTo(Coins(why.Rows[4].Value) - 2), "the office collects no more than is billed");
        }

        // A rate set now is pending: the sheet says from when, and Undo takes it back.
        [Test]
        public void Pending()
        {
            Simulation sim = Situations.Township();
            Ok(sim, new SetTaxRate(sim.State.Clock.SimTime, TaxKind.Business, Fixed.Parse("0.15")));
            SheetVm vm = TaxSheet.Build(ViewKit2.Context(sim));
            LineVm pending = vm.Lines.Single(l => l.Label != null && l.Label.StartsWith("From "));
            Assert.That(pending.Label, Does.Contain("15%").And.Contain("now 10%"));
            Assert.That(vm.Lines.Single(l => l.Label == "Business tax").Amount.Start, Is.EqualTo(15L), "the slider stands on the pending rate");
            Ok(sim, pending.Action.Create(sim.State.Clock.SimTime));
            Assert.That(TaxSheet.Build(ViewKit2.Context(sim)).Lines.Any(l => l.Label != null && l.Label.StartsWith("From ")), Is.False);
        }

        // Your side: the house tax is on Next season, already due, with the number of houses, and on the season's Spent once paid.
        [Test]
        public void YourSide()
        {
            Simulation sim = Situations.Township();
            SeasonVm due = SeasonBook.Build(ViewKit2.Context(sim), false);
            SeasonLineVm tax = due.Due.Single(l => l.Key == "houseTax");
            Assert.That(tax.Label, Does.StartWith("House tax,").And.Contain("houses"));
            Assert.That(tax.Amount, Is.GreaterThan(0));
            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 3600);
            SeasonVm spent = SeasonBook.Build(ViewKit2.Context(sim), false);
            Assert.That(spent.Spent.Any(l => l.Label == "House tax"), Is.True);
        }
    }
}
