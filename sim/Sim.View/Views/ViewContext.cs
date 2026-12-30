using System;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Maths;
using Sim.View.Content;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>
    /// What every view builder needs: the simulation (read only), the string table, the formatter and the look data. A view model
    /// is built from this and is a plain object: it keeps no reference into the game state (spec 008 §3.1).
    /// </summary>
    public sealed class ViewContext
    {
        public Simulation Sim { get; }
        public StringTable Strings { get; }
        public Formatter Fmt { get; }
        public UiDef Ui { get; }

        public ViewContext(Simulation sim, StringTable strings, Formatter fmt, UiDef ui)
        {
            Sim = sim;
            Strings = strings;
            Fmt = fmt;
            Ui = ui;
        }

        public long Now { get { return Sim.State.Clock.SimTime; } }

        /// <summary>"Town 2" once a second town exists, else null (spec 031 §3: the time card leads with it). The presentation sets it.</summary>
        public string TownName { get; set; }

        /// <summary>The open town's save slot (spec 031): its name is read from the sim, the other town's from <see cref="Towns"/>.</summary>
        public int OpenSlot { get; set; } = 1;

        /// <summary>The towns' rows as Settings shows them, for the *Why?* of a row (the presentation sets it when it builds the sheet).</summary>
        public System.Collections.Generic.IReadOnlyList<TownInfo> Towns { get; set; }

        /// <summary>The weather the map shows when the presentation's dev picker overrides it (spec 034 §3.4: people follow it), else null for the sim's.</summary>
        public string WeatherShown { get; set; }

        /// <summary>The lots the open work's sheet has chosen to buy with its bond (spec 040 §3.7): 0 for none, <c>int.MaxValue</c> for the most. The presentation sets it from the sheet's <c>lots:N</c> argument.</summary>
        public int PayLots { get; set; }

        /// <summary>How many of the college's students its page lists (spec 049 §3.2): more with each *Show 20 more*.</summary>
        public int StudentsShown { get; set; }

        private DateTime? _localNow;

        /// <summary>
        /// The phone's local time now, for day names ("tomorrow", "Sat"; ADR 0043 §2). The presentation sets it; without it a fixed
        /// date at the game's time of day is used, so views stay deterministic in tests.
        /// </summary>
        public DateTime LocalNow
        {
            get { return _localNow ?? new DateTime(2026, 1, 1).AddSeconds(Now % 86400); }
            set { _localNow = value; }
        }

        /// <summary>The text of a rejection as a sentence (spec 008 AC-13).</summary>
        public string Reject(RejectReason r, params string[] args)
        {
            if (r == RejectReason.NotTheChair && args.Length == 0) args = new[] { "rival", global::Sim.Core.Town.RivalRules.Holder(Sim)?.Name ?? "" }; // names who holds the chair (spec 041 §3.7)
            return Strings.Get("reject." + r, args);
        }

        /// <summary>A yield factor (Care, Water, Weather) as a word a player reads at a glance: good, fair or poor (thresholds in ui.json).</summary>
        public string Rating(Fixed factor)
        {
            if (factor >= Fixed.FromRatio(Ui.RatingGoodPercent, 100)) return Strings.Get("rating.good");
            return Strings.Get(factor >= Fixed.FromRatio(Ui.RatingFairPercent, 100) ? "rating.fair" : "rating.poor");
        }
    }

    public enum ActionKind
    {
        Primary = 0,
        Secondary = 1,
        Danger = 2,

        /// <summary>Opens another sheet (see <see cref="ActionVm.Opens"/>); sends no command.</summary>
        Open = 3,
    }

    /// <summary>
    /// A sheet to open: Sow (tile), Store, Garden (bed), Tree (slot), Land (tile), People, Hand (hand id), Order (tile, or a tree
    /// slot with Arg "tree"; Arg carries the step chosen so far), HutPlacement.
    /// </summary>
    public readonly struct SheetRequest
    {
        public string Kind { get; }
        public long Id { get; }
        public string Arg { get; }

        public SheetRequest(string kind, long id, string arg = null)
        {
            Kind = kind;
            Id = id;
            Arg = arg;
        }
    }

    /// <summary>
    /// A question before an action (ADR 0039 §6): "Change Ramesh's order to potato?". Yes sends <see cref="Yes"/>'s commands;
    /// No sends the action's own command.
    /// </summary>
    public sealed class ConfirmVm
    {
        public string Question { get; }
        public string YesLabel { get; }
        public string NoLabel { get; }

        /// <summary>True: No still sends the action's own command ("Just this once"). False: No only cancels ("Keep them").</summary>
        public bool NoSends { get; }

        /// <summary>Yes is the destructive choice (red), as in "Let go".</summary>
        public bool YesIsDanger { get; internal set; }
        private readonly Func<long, Command[]> _yes;

        internal ConfirmVm(string question, string yesLabel, string noLabel, Func<long, Command[]> yes, bool noSends = true)
        {
            Question = question;
            YesLabel = yesLabel;
            NoLabel = noLabel;
            _yes = yes;
            NoSends = noSends;
        }

        public Command[] Yes(long at) { return _yes(at); }
    }

    /// <summary>Skill as stars (ADR 0039 §7): solid up to the sure part, faded up to the possible part, out of 5.</summary>
    public readonly struct StarsVm
    {
        public int Solid { get; }
        public int Faded { get; }

        public StarsVm(int solid, int faded)
        {
            Solid = solid;
            Faded = faded;
        }
    }

    /// <summary>
    /// A button on a sheet: its label, whether it is enabled and, if not, why (a sentence), and the command it sends. The command
    /// is made when pressed, stamped with the sim time then (<see cref="Create"/>): there are no view-only shortcuts.
    /// </summary>
    public sealed class ActionVm
    {
        public string Id { get; }
        public string Label { get; }

        /// <summary>A second line, for example the cost: "Seed 1,400 coins".</summary>
        public string Detail { get; }
        public ActionKind Kind { get; }
        public bool Enabled { get; }
        public string DisabledReason { get; }

        /// <summary>The sim's own reason for a greyed button, when it was asked (<see cref="Checked"/>).</summary>
        internal RejectReason Why { get; private set; }

        /// <summary>The town's button when only its money is missing: the reason names the town's coins, not yours. Any other reason (a rival in the chair) stands.</summary>
        internal ActionVm OfTown(ViewContext ctx, long cash, long cost)
        {
            if (Why != RejectReason.InsufficientFunds) return this;
            return new ActionVm(Id, Label, Detail, Kind, false, ctx.Strings.Get("civic.poorReason", "cash", ctx.Fmt.Coins(cash), "cost", ctx.Fmt.Coins(cost)), null) { Why = Why };
        }
        public SheetRequest? Opens { get; }

        /// <summary>Asked before the command is sent, or null.</summary>
        public ConfirmVm Confirm { get; internal set; }

        /// <summary>A picture for a big picture button (the Store's shortcuts), or null.</summary>
        public string Icon { get; internal set; }

        /// <summary>A red count on a picture button (open orders), 0 for none.</summary>
        public int Count { get; internal set; }

        /// <summary>The one of a row of choices that is the setting now (a marketing budget, a khata limit): drawn gold.</summary>
        public bool Chosen { get; internal set; }

        /// <summary>A picture button drawn as locked that still opens its page (a kind of business you sold: its page says how long to wait).</summary>
        public bool LooksLocked { get; internal set; }
        private readonly Func<long, Command> _make;

        internal ActionVm(string id, string label, string detail, ActionKind kind, bool enabled, string disabledReason, Func<long, Command> make, SheetRequest? opens = null)
        {
            Id = id;
            Label = label;
            Detail = detail;
            Kind = kind;
            Enabled = enabled;
            DisabledReason = disabledReason;
            _make = make;
            Opens = opens;
        }

        /// <summary>The same action under another label, for a row's small button ("Build" for "Build a family house").</summary>
        internal ActionVm As(string label, string disabledReason = null)
        {
            return new ActionVm(Id, label, null, Kind, Enabled && disabledReason == null, disabledReason ?? DisabledReason, _make, Opens);
        }

        /// <summary>A second command the same press sends after the first (a machine bought and its operator named), or null.</summary>
        public Func<long, Command> Then { get; internal set; }

        /// <summary>The sheet itself showed the numbers: no confirm card on top (the "Who works it?" sheet).</summary>
        public bool Asked { get; internal set; }

        /// <summary>The command to execute now (null for an action that only opens a sheet).</summary>
        public Command Create(long at) { return _make == null ? null : _make(at); }

        /// <summary>
        /// Builds an action by asking the simulation what the command would say right now (a preview on a copy of the state), so a
        /// greyed button always shows the sim's own reason (spec 008 §3.6).
        /// </summary>
        internal static ActionVm Checked(ViewContext ctx, string id, string label, string detail, ActionKind kind, Func<long, Command> make, params string[] reasonArgs)
        {
            CommandResult r = ctx.Sim.Preview(make(ctx.Now));
            return new ActionVm(id, label, detail, kind, r.Accepted, r.Accepted ? null : ctx.Reject(r.Reason, reasonArgs), make) { Why = r.Reason };
        }

        internal static ActionVm Open(string id, string label, SheetRequest opens, string detail = null)
        {
            return new ActionVm(id, label, detail, ActionKind.Open, true, null, null, opens);
        }
    }

    /// <summary>One large figure on its own tile: what it is, the number, its colour and its Why?.</summary>
    public sealed class FigureVm
    {
        public string Label { get; internal set; }
        public string Value { get; internal set; }
        public Tone Tone { get; internal set; }
        public string WhyKey { get; internal set; }
        public long WhyId { get; internal set; }
    }

    /// <summary>The colour of a row's note: plain, good news (green) or a warning (amber).</summary>
    public enum Tone
    {
        Plain = 0,
        Good = 1,
        Warn = 2,
    }

    /// <summary>One label and value row on a sheet.</summary>
    public sealed class LineVm
    {
        public string Label { get; }
        public string Value { get; internal set; }

        /// <summary>A string key for a Why? sheet behind the value, or null.</summary>
        public string WhyKey { get; }

        /// <summary>What the Why? is about (a tile, slot, good, loan or hour id), with <see cref="WhyKey"/>.</summary>
        public long WhyId { get; internal set; }

        /// <summary>A button on the row itself (the store's Sell per good), or null.</summary>
        public ActionVm Action { get; internal set; }

        /// <summary>A second button on the row, drawn before <see cref="Action"/> (Your land's Show beside Sell), or null.</summary>
        public ActionVm Also { get; internal set; }

        /// <summary>A sheet a tap on the row opens (a good's row opens the good), or null: then the row's tap opens its Why?.</summary>
        public SheetRequest? Opens { get; internal set; }

        /// <summary>Skill stars shown before the value, or null.</summary>
        public StarsVm? Stars { get; internal set; }

        /// <summary>A section heading ("Day labourers"): drawn as a title row, no value or button.</summary>
        public bool IsHeader { get; internal set; }

        /// <summary>A good's id for a small picture before the label (the store's rows), or null.</summary>
        public string Icon { get; internal set; }

        /// <summary>A third line under the value, in <see cref="NoteTone"/>'s colour (an order's state), or null.</summary>
        public string Note { get; internal set; }

        /// <summary>With a note: the value at the right edge beside the ?, not under the label (a list of amounts under a total, Preview 62).</summary>
        public bool ValueRight { get; internal set; }

        /// <summary>On a row with its value at the right and a button (the Businesses hub, Preview 67): a small word after the name ("★ 4.2"), or null.</summary>
        public string Aside { get; internal set; }

        /// <summary>With the value at the right: a small line under it ("pay still to cover") and the colour of both, or null.</summary>
        public string ValueNote { get; internal set; }
        public Tone ValueTone { get; internal set; }

        /// <summary>The total over a list of such rows: a wood heading, its value at the right.</summary>
        public bool Total { get; internal set; }

        /// <summary>Drawn faded: something not yet reached (a milestone).</summary>
        public bool Dim { get; internal set; }
        public Tone NoteTone { get; internal set; }

        /// <summary>A green tag where a button would be, for something done ("Delivered"), or null.</summary>
        public string Badge { get; internal set; }

        /// <summary>An orange tag right after the label, for something not yet looked at (a Codex card's "New"), or null.</summary>
        public string Tag { get; internal set; }

        /// <summary>A row of big picture buttons side by side instead of a label and value (the Store's shortcuts), or null.</summary>
        public System.Collections.Generic.List<ActionVm> Buttons { get; internal set; }

        /// <summary>A button as wide as the sheet in place of the row ("Show 20 more"), or null; <see cref="Label"/> stands under it.</summary>
        public ActionVm Wide { get; internal set; }

        /// <summary>A pie drawn under the label (a household's budget), slices in order, or null.</summary>
        public System.Collections.Generic.List<PieSliceVm> Pie { get; internal set; }

        /// <summary>A line chart drawn under the label (net worth's trend), or null.</summary>
        public TrendVm Trend { get; internal set; }

        /// <summary>A small family tree drawn instead of a label and value (the household card), or null.</summary>
        public FamilyTreeVm Tree { get; internal set; }

        /// <summary>An advisor's line drawn instead of a label and value (spec 018 §3.4), or null.</summary>
        public AdvisorVm Advisor { get; internal set; }

        /// <summary>An amount to drag or type, with its button and note, drawn instead of a label and value (the savings sheet), or null.</summary>
        public AmountVm Amount { get; internal set; }

        /// <summary>A boxed line across the sheet, green or (with <see cref="NoteTone"/> Warn) amber: "Town money: not yours" (spec 021 §7).</summary>
        public bool Banner { get; internal set; }

        /// <summary>Tabs drawn as a row among the lines (the treasury's This season | Budget, under its picture buttons), with the id of the one showing.</summary>
        public System.Collections.Generic.List<ActionVm> Tabs { get; internal set; }
        public string TabOn { get; internal set; }

        /// <summary>A bar under the row filled this many percent (the mandi trolley), or −1.</summary>
        public int Meter { get; internal set; } = -1;

        /// <summary>Figures side by side, each with its Why? (the treasury's comes in, goes out, left over), or null.</summary>
        public System.Collections.Generic.List<FigureVm> Figures { get; internal set; }

        /// <summary>A section heading, with its total at the right edge when it has one.</summary>
        internal static LineVm Header(string text, string total = null) { return new LineVm(text, total) { IsHeader = true }; }

        public LineVm(string label, string value, string whyKey = null, long whyId = 0)
        {
            Label = label;
            Value = Text.Formatter.NoMinusZero(value);
            WhyKey = whyKey;
            WhyId = whyId;
        }
    }

    /// <summary>One slice of a pie: what it is ("Food"), its share in percent, its coins, and a colour key the presentation knows.</summary>
    public sealed class PieSliceVm
    {
        public string Label { get; }
        public int Percent { get; }
        public string Value { get; }
        public string Colour { get; }

        public PieSliceVm(string label, int percent, string value, string colour)
        {
            Label = label;
            Percent = percent;
            Value = value;
            Colour = colour;
        }
    }

    /// <summary>
    /// An amount of money the player drags on a slider or types (the savings sheet, owner 2026-11-13). Money is 1/100 coin. The slider moves in
    /// <see cref="Step"/>s and its right end is exactly <see cref="Max"/>; <see cref="Pick"/> says what any amount would do.
    /// </summary>
    public sealed class AmountVm
    {
        public string Id { get; }
        public long Min { get; }
        public long Max { get; }
        public long Step { get; }

        /// <summary>How many units make the whole number typed in the box: 100 for coins, 1,000 for kg.</summary>
        public long Scale { get; internal set; } = 100;

        /// <summary>The track's full length when it runs past <see cref="Max"/> (the room the other loads hold, drawn hatched).</summary>
        public long Span { get; internal set; }

        /// <summary>For a row with no button of its own (the mandi's crops): the sheet to show, in place, once the amount is let go or typed.</summary>
        public Func<long, SheetRequest> Then { get; internal set; }

        /// <summary>For a row with no button of its own that sends a command when the amount is let go or typed (a tax rate, spec 022 §3.4): the action for that amount.</summary>
        public Func<long, ActionVm> Set { get; internal set; }

        /// <summary>Where the slider starts.</summary>
        public long Start { get; }

        /// <summary>An amber mark on the slider and its caption ("keep 18,238 for the close"), or −1.</summary>
        public long Mark { get; internal set; } = -1;
        public string MarkCaption { get; internal set; }
        public string MinCaption { get; internal set; }
        public string MaxCaption { get; internal set; }
        private readonly Func<long, AmountPick> _pick;
        private readonly Func<long, string> _words;

        internal AmountVm(string id, long min, long max, long step, long start, Func<long, AmountPick> pick, Func<long, string> words)
        {
            Id = id; Min = min; Max = max; Step = step; Span = max; Start = Snap(start); _pick = pick; _words = words;
        }

        /// <summary>The amount as the box shows it while not being typed in ("32,000 coins").</summary>
        public string Words(long amount) { return _words(amount); }

        /// <summary>A dragged amount on the slider: within Min and Max, to the nearest step, the last half step reaching Max exactly.</summary>
        public long Snap(long amount)
        {
            if (amount <= Min) return Min;
            if (amount >= Max - Step / 2) return Max;
            long stepped = (amount + Step / 2) / Step * Step;
            return System.Math.Min(Max, System.Math.Max(Min, stepped));
        }

        /// <summary>What this amount would do: the button (greyed with the reason when out of range) and the line under it.</summary>
        public AmountPick Pick(long amount) { return _pick(amount); }
    }

    /// <summary>One amount's button and note.</summary>
    public sealed class AmountPick
    {
        public ActionVm Action { get; internal set; }
        public string Note { get; internal set; }
        public Tone Tone { get; internal set; }
    }

    /// <summary>Points of a line chart, oldest first, in coins; the first and last captions are drawn under it.</summary>
    public sealed class TrendVm
    {
        public System.Collections.Generic.List<long> Values { get; } = new System.Collections.Generic.List<long>();
        public string FirstCaption { get; internal set; }
        public string LastCaption { get; internal set; }
    }

    /// <summary>A person on a small family tree: name and age ("Manoj (38)"), whether they married in, and the card a tap opens.</summary>
    public sealed class TreePersonVm
    {
        public string Text { get; }
        public string Icon { get; }
        public long CitizenId { get; }

        /// <summary>Joined to the person before them in the row as their spouse (drawn "──").</summary>
        public bool SpouseOfPrevious { get; internal set; }

        public TreePersonVm(string text, string icon, long citizenId)
        {
            Text = text;
            Icon = icon;
            CitizenId = citizenId;
        }
    }

    /// <summary>A household's own family as rows by generation (spec 014 §7): elders above, the couple, the children below.</summary>
    public sealed class FamilyTreeVm
    {
        public System.Collections.Generic.List<System.Collections.Generic.List<TreePersonVm>> Generations { get; } =
            new System.Collections.Generic.List<System.Collections.Generic.List<TreePersonVm>>();
    }

    /// <summary>A sheet's search box: what is typed now, what it says while empty, and the rows for any text.</summary>
    public sealed class SearchVm
    {
        public string Text { get; internal set; }
        public string Hint { get; internal set; }
        public string ClearLabel { get; internal set; }
        public System.Func<string, System.Collections.Generic.List<LineVm>> Find { get; internal set; }
    }

    /// <summary>A bottom sheet: title, subtitle, rows and buttons.</summary>
    public sealed class SheetVm
    {
        public string Title { get; internal set; }
        public string Subtitle { get; internal set; }

        /// <summary>Tabs over the rows (People: Workers and Town), each opening its sheet in place; null for none.</summary>
        public System.Collections.Generic.List<ActionVm> Tabs { get; internal set; }

        /// <summary>The id of the tab showing.</summary>
        public string Tab { get; internal set; }

        /// <summary>A second, smaller strip under the tabs (Money and loans: This season | Last season), or null; and the one showing.</summary>
        public System.Collections.Generic.List<ActionVm> Switch { get; internal set; }
        public string SwitchOn { get; internal set; }

        /// <summary>Which of a sheet's pages this is, when one takes another's place under the same title (a festival planned, booked, over): a new page opens at its top. Null for a sheet with one.</summary>
        public string Page { get; internal set; }

        /// <summary>The bottom buttons share the sheet's width (the treasury's three), instead of standing at its left.</summary>
        public bool WideActions { get; internal set; }

        /// <summary>The picture beside the title: a sprite id the presentation knows (a crop, a tree, "hut", "land").</summary>
        public string Icon { get; internal set; }

        /// <summary>Drawn in amber, a warning (a disaster's card, spec 027 §7).</summary>
        public bool Amber { get; internal set; }
        /// <summary>A box to type in above the rows; the rows change with what is typed (Find a family). Null for none.</summary>
        public SearchVm Search { get; internal set; }
        public System.Collections.Generic.List<LineVm> Lines { get; } = new System.Collections.Generic.List<LineVm>();
        public System.Collections.Generic.List<ActionVm> Actions { get; } = new System.Collections.Generic.List<ActionVm>();
    }
}
