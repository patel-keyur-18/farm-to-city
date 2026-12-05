using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.People;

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

        /// <summary>Dadi's match: the bride's name, and the wedding paid on the button (spec 035 §3.2).</summary>
        public bool Match { get; internal set; }

        /// <summary>A newborn's name (spec 035 §3.7): the child, else 0.</summary>
        public long Child { get; internal set; }

        /// <summary>A grown child's match (spec 035 §3.6): the child, else 0. No box; the button holds the wedding, Not yet lets it lapse.</summary>
        public long MatchFor { get; internal set; }
    }

    public static class NamingCard
    {
        public const string FounderField = "founder", TownField = "town", BrideField = "bride", SonField = "son", DaughterField = "daughter";
        public const string RenameFounderId = "rename:founder", RenameTownId = "rename:town";
        public const string MatchId = "match"; // *Find a match* (spec 035 §3.2)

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
        /// Dadi's match (spec 035 §3.2, Preview 47): the bride's name with a suggestion, what the wedding costs and does to living costs,
        /// <b>Hold the wedding</b> (locked with "Need …" when the wallet can't pay) and <b>Not yet</b>.
        /// </summary>
        public static NameCardVm Match(ViewContext ctx)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            long cost = FamilyRules.WeddingCost(sim);
            int plan = sim.State.Farm.Founder.DietPlan, pct = FamilyRules.ScalePct(sim);
            string village = s.Get("village." + sim.Config.Game.Population.Villages[FamilyRules.MatchVillage(sim)]);
            var vm = new NameCardVm
            {
                Match = true,
                Title = s.Get("family.match.title"), Text = s.Get("family.match.text", "village", village),
                Hint = s.Get("family.match.hint", "cost", ctx.Fmt.Amount(cost), "now", ctx.Fmt.Amount(FamilyRules.LivingCost(sim, plan)),
                    "then", ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, plan, pct + FamilyRules.Defs(sim).AdultWeightPct)),
                    "hours", FamilyView.Hours(ctx, FamilyRules.Defs(sim).WifeHours)),
                SubmitLabel = s.Get("family.match.hold"), CancelLabel = s.Get("family.match.notYet"),
            };
            vm.Fields.Add(new NameFieldVm { Id = BrideField, Label = s.Get("family.match.her"), Value = Suggest(ctx, BrideField, 0) });
            Check(ctx, vm);
            return vm;
        }

        /// <summary>
        /// A grown child's match (spec 035 §3.6, Preview 48 pictures 6 and 7): the wedding card with no box (the family names the bride),
        /// what it costs and does to your living costs; a son's bride needs room at home, so with none <b>Hold the wedding</b> is locked.
        /// </summary>
        public static NameCardVm ChildMatch(ViewContext ctx, Citizen c)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            long cost = FamilyRules.WeddingCost(sim);
            int plan = sim.State.Farm.Founder.DietPlan, pct = FamilyRules.ScalePct(sim), adult = FamilyRules.Defs(sim).AdultWeightPct;
            string name = TownWords.Name(ctx, c), village = FamilyCard.VillageName(ctx, FamilyRules.MatchVillageOf(sim, c)), money = ctx.Fmt.Amount(cost);
            string hint = c.Female ? s.Get("family.childMatch.hintDaughter", "cost", money, "village", village, "living", ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, plan, pct - adult)))
                : FamilyRules.HasRoom(sim) ? s.Get("family.childMatch.hintSon", "cost", money, "living", ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, plan, pct + adult)),
                    "hours", FamilyView.Hours(ctx, FamilyRules.Defs(sim).GrownHours))
                : s.Get("family.childMatch.hintFull", "cost", money, "n", ctx.Fmt.Integer(FamilyRules.AtHome(sim)), "room", ctx.Fmt.Integer(FamilyRules.Room(sim))) + FamilyView.NextRoom(ctx);
            var vm = new NameCardVm
            {
                MatchFor = c.Id,
                Title = s.Get("family.childMatch.title", "name", name),
                Text = s.Get(c.Female ? "family.childMatch.textDaughter" : "family.childMatch.textSon", "name", name, "age", ctx.Fmt.Integer(CitizenRules.Age(sim, c)), "village", village),
                Hint = hint, SubmitLabel = s.Get("family.match.hold"), CancelLabel = s.Get("family.match.notYet"),
            };
            Check(ctx, vm);
            return vm;
        }

        /// <summary>
        /// A newborn's card (spec 035 §3.5, §3.7, Preview 48): "A son is born", the drawn name in the box (the die rolls others), one button.
        /// </summary>
        public static NameCardVm Child(ViewContext ctx, Citizen c)
        {
            var s = ctx.Strings;
            string g = c.Female ? "daughter" : "son";
            Citizen mother = ctx.Sim.State.Citizens.Citizen(c.Mother);
            var vm = new NameCardVm
            {
                Child = c.Id,
                Title = s.Get("family.born." + g), Text = s.Get("family.bornText." + g, "wife", mother == null ? "" : TownWords.Name(ctx, mother)),
                Hint = s.Get("family.bornHint." + g), SubmitLabel = s.Get("family.nameIt." + g),
            };
            vm.Fields.Add(new NameFieldVm { Id = c.Female ? DaughterField : SonField, Label = s.Get("family.bornField." + g), Value = PeopleWords.Name(ctx, c.Name) });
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
            if (vm.Match)
            {
                long cost = FamilyRules.WeddingCost(ctx.Sim);
                bool afford = ctx.Sim.State.Ledger.CanAfford(cost);
                vm.SubmitDetail = s.Get(afford ? "naming.pay" : "naming.need", "cost", ctx.Fmt.Amount(cost));
                if (!afford) ok = false;
            }
            if (vm.MatchFor != 0)
            {
                long cost = FamilyRules.WeddingCost(ctx.Sim);
                RejectReason why = FamilyRules.CanHoldMatch(ctx.Sim, ctx.Sim.State.Citizens.Citizen(vm.MatchFor));
                vm.SubmitDetail = why == RejectReason.NoRoom ? s.Get("family.childMatch.noRoom")
                    : s.Get(why == RejectReason.None ? "naming.pay" : "naming.need", "cost", ctx.Fmt.Amount(cost));
                if (why != RejectReason.None) ok = false;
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
            bool female = field == BrideField || field == DaughterField; // a bride's or a daughter's name from the women's names (spec 035 §3.2, §3.7)
            var names = new List<string>();
            foreach (NameDef n in g.People.Names) if (n.Female == female) names.Add(ctx.Strings.Get(n.NameKey));
            return names[NamingRules.Suggestion(ctx.Sim.State.Seed, female ? 2 : 0, roll, names.Count)];
        }

        /// <summary>The command the card's button sends.</summary>
        public static Command Command(NameCardVm vm, long at)
        {
            if (vm.Match) return new Marry(at, vm.Fields[0].Value);
            if (vm.Child != 0) return new NameChild(at, vm.Child, vm.Fields[0].Value);
            if (vm.MatchFor != 0) return new AnswerMatch(at, vm.MatchFor, true);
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
