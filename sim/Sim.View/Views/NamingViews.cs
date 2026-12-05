using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;

namespace Sim.View.Views
{
    /// <summary>One text box on the naming card: its label, the name in it and why it can't be used (null when it can).</summary>
    public sealed class NameFieldVm
    {
        public string Id { get; internal set; }
        public string Label { get; internal set; }
        public string Value { get; set; } // the presentation writes what is typed
        public string Error { get; internal set; }
    }

    /// <summary>
    /// The naming card (spec 034 §3.1, §7, Preview 44): a new town's founder and town names, free, before Dadi's letter; or the one paid
    /// rename of either. The presentation draws it and asks <see cref="NamingCard.Check"/> at every keystroke.
    /// </summary>
    public sealed class NameCardVm
    {
        public string Title { get; internal set; }
        public string Text { get; internal set; }
        public string Hint { get; internal set; }
        public List<NameFieldVm> Fields { get; } = new List<NameFieldVm>();
        public string SubmitLabel { get; internal set; }

        /// <summary>The price under a rename's button ("Pay 20,000"), or null.</summary>
        public string SubmitDetail { get; internal set; }

        /// <summary>"Not now" on a rename; null on the new town's card, which has to be answered.</summary>
        public string CancelLabel { get; internal set; }
        public bool CanSubmit { get; internal set; }

        /// <summary>A rename (else the new town's card), and of the town (else of the founder).</summary>
        public bool Rename { get; internal set; }
        public bool Town { get; internal set; }
    }

    public static class NamingCard
    {
        public const string FounderField = "founder", TownField = "town";
        public const string RenameFounderId = "rename:founder", RenameTownId = "rename:town";

        /// <summary>The new town's card, with a suggestion in each box (an older town's names are asked the same way, once, free).</summary>
        public static NameCardVm New(ViewContext ctx)
        {
            var s = ctx.Strings;
            var vm = new NameCardVm { Title = s.Get("naming.title"), Text = s.Get("naming.text"), Hint = s.Get("naming.hint"), SubmitLabel = s.Get("naming.start") };
            vm.Fields.Add(new NameFieldVm { Id = FounderField, Label = s.Get("naming.founder"), Value = Suggest(ctx, FounderField, 0) });
            vm.Fields.Add(new NameFieldVm { Id = TownField, Label = s.Get("naming.town"), Value = Suggest(ctx, TownField, 0) });
            Check(ctx, vm);
            return vm;
        }

        /// <summary>The one paid rename of the founder or the town, its box holding today's name.</summary>
        public static NameCardVm Rename(ViewContext ctx, bool town)
        {
            var s = ctx.Strings;
            FounderState f = ctx.Sim.State.Farm.Founder;
            long cost = NamingRules.RenameCost(ctx.Sim, town);
            var vm = new NameCardVm
            {
                Rename = true, Town = town,
                Title = s.Get(town ? "naming.renameTownTitle" : "naming.renameFounderTitle"),
                Text = s.Get(town ? "naming.renameTownText" : "naming.renameFounderText", "town", f.TownName, "name", f.Name),
                Hint = s.Get("naming.renameHint"),
                SubmitLabel = s.Get("naming.change"), SubmitDetail = s.Get("naming.pay", "cost", ctx.Fmt.Amount(cost)), CancelLabel = s.Get("naming.notNow"),
            };
            vm.Fields.Add(town ? new NameFieldVm { Id = TownField, Label = s.Get("naming.town"), Value = f.TownName }
                : new NameFieldVm { Id = FounderField, Label = s.Get("naming.founder"), Value = f.Name });
            Check(ctx, vm);
            return vm;
        }

        /// <summary>
        /// Sets each box's reason and whether the button can be pressed, for the names in the boxes now: the rules (§3.1), the town's name
        /// unlike the other town's, a rename to something new, and the rename's cost in the wallet.
        /// </summary>
        public static void Check(ViewContext ctx, NameCardVm vm)
        {
            NamingDefs d = ctx.Sim.Config.Game.Naming;
            var s = ctx.Strings;
            bool ok = true;
            foreach (NameFieldVm f in vm.Fields)
            {
                string name = NamingRules.Tidy(f.Value);
                NameProblem p = NamingRules.Check(d, name);
                string other = SettingsSheet.OtherTownName(ctx);
                f.Error = p == NameProblem.Length ? s.Get("naming.error.length", "min", ctx.Fmt.Integer(d.MinLength), "max", ctx.Fmt.Integer(d.MaxLength))
                    : p == NameProblem.Letters ? s.Get("naming.error.letters")
                    : f.Id == TownField && NamingRules.SameName(name, other) ? s.Get("naming.error.taken", "name", other)
                    : null;
                if (f.Error != null) ok = false;
            }
            if (vm.Rename)
            {
                FounderState fs = ctx.Sim.State.Farm.Founder;
                string now = vm.Town ? fs.TownName : fs.Name;
                if (vm.Fields[0].Error == null && NamingRules.Tidy(vm.Fields[0].Value) == now) ok = false; // the same name is no change
                if (!ctx.Sim.State.Ledger.CanAfford(NamingRules.RenameCost(ctx.Sim, vm.Town))) ok = false;
            }
            vm.CanSubmit = ok;
        }

        /// <summary>The <paramref name="roll"/>-th suggestion for a box (the die): a man's name from the people's names, or an invented valley name.</summary>
        public static string Suggest(ViewContext ctx, string field, int roll)
        {
            GameDefs g = ctx.Sim.Config.Game;
            if (field == TownField)
            {
                // Never the other town's name (the card would open refusing its own suggestion): the next roll instead.
                string other = SettingsSheet.OtherTownName(ctx), town = null;
                for (int i = 0; i < g.Naming.TownSuggestions.Count; i++)
                {
                    town = g.Naming.TownSuggestions[NamingRules.Suggestion(ctx.Sim.State.Seed, 1, roll + i, g.Naming.TownSuggestions.Count)];
                    if (other == null || !string.Equals(town, other, System.StringComparison.OrdinalIgnoreCase)) break;
                }
                return town;
            }
            var men = new List<string>();
            foreach (NameDef n in g.People.Names) if (!n.Female) men.Add(ctx.Strings.Get(n.NameKey));
            return men[NamingRules.Suggestion(ctx.Sim.State.Seed, 0, roll, men.Count)];
        }

        /// <summary>The command the card's button sends.</summary>
        public static Command Command(NameCardVm vm, long at)
        {
            if (vm.Rename) return new Rename(at, vm.Town, vm.Fields[0].Value);
            return new NameTown(at, vm.Fields[0].Value, vm.Fields[1].Value);
        }

        /// <summary>
        /// The row's button that opens a rename (*You and your family*, Settings → *Your towns*): its price, greyed with "Need …" when the
        /// wallet can't pay, and "Name set for good" once used.
        /// </summary>
        public static ActionVm RenameAction(ViewContext ctx, bool town)
        {
            var s = ctx.Strings;
            FounderState f = ctx.Sim.State.Farm.Founder;
            string id = town ? RenameTownId : RenameFounderId;
            if (town ? f.TownRenameUsed : f.RenameUsed) return new ActionVm(id, s.Get("naming.setForGood"), null, ActionKind.Secondary, false, null, null); // the expected end, not a warning
            long cost = NamingRules.RenameCost(ctx.Sim, town);
            bool afford = ctx.Sim.State.Ledger.CanAfford(cost);
            return new ActionVm(id, s.Get("naming.change"), afford ? ctx.Fmt.Coins(cost) : s.Get("naming.need", "cost", ctx.Fmt.Amount(cost)), ActionKind.Primary, afford,
                afford ? null : s.Get("naming.needWhy", "cost", ctx.Fmt.Amount(cost)), null);
        }
    }
}
