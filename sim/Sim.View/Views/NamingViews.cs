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

        /// <summary>What the die last put there: a box that still holds it may change with the one beside it.</summary>
        internal string Suggested { get; set; }

        /// <summary>May be left empty: the founder's family name (spec 048 §3.7).</summary>
        public bool Optional { get; internal set; }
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

        /// <summary>The founder's family name alone (spec 048 §3.7): an older town's, once, or from *You and your family*.</summary>
        public bool FamilyName { get; internal set; }

        /// <summary>Dadi's match: the bride's name, and the wedding paid on the button (spec 035 §3.2).</summary>
        public bool Match { get; internal set; }

        /// <summary>A newborn's name (spec 035 §3.7): the child, else 0.</summary>
        public long Child { get; internal set; }

        /// <summary>A grown child's match (spec 035 §3.6): the child, else 0. No box; the button holds the wedding, Not yet lets it lapse.</summary>
        public long MatchFor { get; internal set; }
    }

    public static class NamingCard
    {
        public const string FounderField = "founder", FamilyField = "family", TownField = "town", BrideField = "bride", SonField = "son", DaughterField = "daughter";
        public const string RenameFounderId = "rename:founder", RenameTownId = "rename:town", AddFamilyId = "name:family";
        public const string MatchId = "match"; // *Find a match* (spec 035 §3.2)

        /// <summary>The new town's card, with a suggestion in each box (an older town's names are asked the same way, once, free).</summary>
        public static NameCardVm New(ViewContext ctx)
        {
            var s = ctx.Strings;
            var vm = new NameCardVm { Title = s.Get("naming.title"), Text = s.Get("naming.text"), Hint = s.Get("naming.hint"), SubmitLabel = s.Get("naming.start") };
            vm.Fields.Add(new NameFieldVm { Id = FounderField, Label = s.Get("naming.founder"), Value = Suggest(ctx, FounderField, 0) });
            vm.Fields.Add(new NameFieldVm { Id = FamilyField, Label = s.Get("naming.family"), Optional = true });
            vm.Fields.Add(new NameFieldVm { Id = TownField, Label = s.Get("naming.town"), Value = Suggest(ctx, TownField, 0) });
            Roll(ctx, vm, FamilyField, 0);
            Check(ctx, vm);
            return vm;
        }

        /// <summary>
        /// The founder's family name (spec 048 §3.7, Preview 74): free, asked once when a town from before family names is opened, and any time later from *You and your family*.
        /// A name of two words offers its last one.
        /// </summary>
        public static NameCardVm Family(ViewContext ctx)
        {
            var s = ctx.Strings;
            FounderState f = ctx.Sim.State.Farm.Founder;
            int last = f.Name.LastIndexOf(' ');
            string own = last > 0 ? NamingRules.Tidy(f.Name.Substring(last + 1)) : null;
            if (own != null && NamingRules.Check(ctx.Sim.Config.Game.Naming, own) != NameProblem.None) own = null;
            var vm = new NameCardVm
            {
                FamilyName = true, Title = s.Get("naming.familyTitle"), Text = s.Get("naming.familyText", "town", f.TownName, "name", own == null ? f.Name : f.Name.Substring(0, last)),
                Hint = s.Get(f.FamilyNameAsked ? "naming.familyHint" : "naming.familyHintFirst"), SubmitLabel = s.Get("naming.familyKeep"), CancelLabel = s.Get("naming.notNow"),
            };
            vm.Fields.Add(new NameFieldVm { Id = FamilyField, Label = s.Get("naming.family"), Value = own });
            if (own == null) Roll(ctx, vm, FamilyField, 0);
            Check(ctx, vm);
            return vm;
        }

        /// <summary>The row that adds it while there is none (*You and your family*), or null.</summary>
        public static LineVm FamilyRow(ViewContext ctx)
        {
            var s = ctx.Strings;
            if (ctx.Sim.State.Farm.Founder.FamilyName != null) return null;
            return new LineVm(s.Get("founder.familyName"), s.Get("founder.familyNone")) { Action = new ActionVm(AddFamilyId, s.Get("naming.add"), s.Get("naming.free"), ActionKind.Primary, true, null, null) };
        }

        /// <summary>The one paid rename of the founder or the town, its box holding today's name.</summary>
        public static NameCardVm Rename(ViewContext ctx, bool town)
        {
            var s = ctx.Strings;
            FounderState f = ctx.Sim.State.Farm.Founder;
            long cost = NamingRules.RenameCost(ctx.Sim, town);
            bool both = !town && f.FamilyName != null; // one payment, either name or both (spec 048 §3.7)
            var vm = new NameCardVm
            {
                Rename = true, Town = town,
                Title = s.Get(town ? "naming.renameTownTitle" : both ? "naming.renameNamesTitle" : "naming.renameFounderTitle"),
                Text = s.Get(town ? "naming.renameTownText" : both ? "naming.renameNamesText" : "naming.renameFounderText", "town", f.TownName, "name", f.Name),
                Hint = s.Get(both ? "naming.renameNamesHint" : "naming.renameHint"),
                SubmitLabel = s.Get("naming.change"), SubmitDetail = s.Get("naming.pay", "cost", ctx.Fmt.Amount(cost)), CancelLabel = s.Get("naming.notNow"),
            };
            vm.Fields.Add(town ? new NameFieldVm { Id = TownField, Label = s.Get("naming.town"), Value = f.TownName }
                : new NameFieldVm { Id = FounderField, Label = s.Get(both ? "naming.first" : "naming.founder"), Value = f.Name });
            if (both) vm.Fields.Add(new NameFieldVm { Id = FamilyField, Label = s.Get("naming.family"), Value = f.FamilyName });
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
            string name = TownWords.First(ctx, c), village = FamilyCard.VillageName(ctx, FamilyRules.MatchVillageOf(sim, c)), money = ctx.Fmt.Amount(cost);
            string hint = c.Female ? FamilyCollegeSheet.LeavesPost(ctx, c) + s.Get("family.childMatch.hintDaughter", "cost", money, "village", village, "living", ctx.Fmt.Amount(FamilyRules.LivingCostAt(sim, plan, pct - adult)))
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
                Title = s.Get("family.born." + g), Text = s.Get("family.bornText." + g, "wife", mother == null ? "" : TownWords.First(ctx, mother)),
                Hint = s.Get("family.bornHint." + g), SubmitLabel = s.Get("family.nameIt." + g),
            };
            vm.Fields.Add(new NameFieldVm { Id = c.Female ? DaughterField : SonField, Label = s.Get("family.bornField." + g), Value = PeopleWords.First(ctx, c.Name) });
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
                f.Error = f.Optional && name.Length == 0 ? null
                    : p == NameProblem.Length ? s.Get("naming.error.length", "min", ctx.Fmt.Integer(d.MinLength), "max", ctx.Fmt.Integer(d.MaxLength))
                    : p == NameProblem.Letters ? s.Get("naming.error.letters")
                    : f.Id == TownField && NamingRules.SameName(name, other) ? s.Get("naming.error.taken", "name", other)
                    : null;
                if (f.Error != null) ok = false;
            }
            if (vm.Rename)
            {
                FounderState fs = ctx.Sim.State.Farm.Founder;
                bool same = vm.Fields.TrueForAll(f => NamingRules.Tidy(f.Value) == (f.Id == TownField ? fs.TownName : f.Id == FamilyField ? fs.FamilyName : fs.Name));
                if (ok && same) ok = false; // the same name is no change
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
            if (field == FamilyField) return FamilySuggestion(ctx, ctx.Sim.State.Farm.Founder.Name, roll);
            bool female = field == BrideField || field == DaughterField; // a bride's or a daughter's name from the women's names (spec 035 §3.2, §3.7)
            var names = new List<string>();
            // Your bride's and your children's names belong with yours (spec 048 §3.1); the founder's own may be anybody's.
            bool[] uses = field == FounderField ? null : g.People.NameGroups[NameRules.FounderGroup(ctx.Sim)].Uses;
            foreach (NameDef n in g.People.Names) if (n.Female == female && (uses == null || uses[n.Group] && NameRules.BelongTogether(ctx.Sim, ctx.Strings.Get(n.NameKey), ctx.Sim.State.Farm.Founder.FamilyName))) names.Add(ctx.Strings.Get(n.NameKey));
            return names[NamingRules.Suggestion(ctx.Sim.State.Seed, female ? 2 : 0, roll, names.Count)];
        }

        /// <summary>
        /// A family name that belongs with the first name beside it, never the one in the box now, so that the die always turns. While enough of them are nobody's in the town, one of
        /// those: his is his own (spec 048 §3.7).
        /// </summary>
        private static string FamilySuggestion(ViewContext ctx, string first, int roll, string now = null)
        {
            Simulation sim = ctx.Sim;
            int[] families = NameRules.FamiliesNow(sim);
            List<string> free = new List<string>(), all = new List<string>();
            for (int i = 0; i < families.Length; i++)
            {
                string name = ctx.Strings.Get(sim.Config.Game.People.FamilyNames[i].NameKey);
                if (name == now || !NameRules.BelongTogether(sim, first, name)) continue;
                all.Add(name);
                if (families[i] == 0) free.Add(name);
            }
            if (free.Count >= 5) all = free;
            return all[NamingRules.Suggestion(sim.State.Seed, 3, roll, all.Count)];
        }

        /// <summary>
        /// The die beside a box on the founder's cards: puts the next suggestion in it. A new first name may not belong with the family name beside it: that one changes too,
        /// but only while it is still a suggestion, never one the player typed.
        /// </summary>
        public static string Roll(ViewContext ctx, NameCardVm vm, string field, int roll)
        {
            NameFieldVm box = vm.Fields.Find(f => f.Id == field), first = vm.Fields.Find(f => f.Id == FounderField), family = vm.Fields.Find(f => f.Id == FamilyField);
            box.Value = box.Suggested = field == FamilyField ? FamilySuggestion(ctx, first != null ? first.Value : ctx.Sim.State.Farm.Founder.Name, roll, box.Value) : Suggest(ctx, field, roll);
            if (field == FounderField && family?.Suggested != null && family.Value == family.Suggested && !NameRules.BelongTogether(ctx.Sim, first.Value, family.Value))
                family.Value = family.Suggested = FamilySuggestion(ctx, first.Value, roll);
            return box.Value;
        }

        /// <summary>The command the card's button sends.</summary>
        public static Command Command(NameCardVm vm, long at)
        {
            if (vm.Match) return new Marry(at, vm.Fields[0].Value);
            if (vm.Child != 0) return new NameChild(at, vm.Child, vm.Fields[0].Value);
            if (vm.MatchFor != 0) return new AnswerMatch(at, vm.MatchFor, true);
            if (vm.FamilyName) return new SetFamilyName(at, vm.Fields[0].Value);
            if (vm.Rename) return new Rename(at, vm.Town, vm.Fields[0].Value, vm.Fields.Count > 1 ? vm.Fields[1].Value : null);
            return new NameTown(at, vm.Fields[0].Value, vm.Fields[2].Value, vm.Fields[1].Value);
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
