using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Equipment;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>
    /// Who works the plough and the tractor (spec 044 §3.6, §3.9, Preview 55): each machine's operator row on Menu → Equipment, and the
    /// "Who works it?" sheet shown when you buy, lease or change. Its request's argument is the mode (buy, lease, loan:term, change) and,
    /// after a "|", the choice picked (founder, hand:id, hire, later, nobody, keep).
    /// </summary>
    public static class OperatorSheet
    {
        public const string Kind = "Operator";

        public static SheetRequest Request(int machine, string mode, string pick = null) { return new SheetRequest(Kind, machine, pick == null ? mode : mode + "|" + pick); }

        /// <summary>"tractor", "ox plough", as said in a sentence.</summary>
        internal static string MachineName(ViewContext ctx, MachineDef d) { return ctx.Strings.Get(d.NameKey).ToLowerInvariant(); }

        /// <summary>"You", "Ramu, your hand", "Mohan, your driver", or null.</summary>
        internal static string Who(ViewContext ctx, Machine m)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            switch (OperatorRules.Of(sim, m))
            {
                case OperatorKind.Founder: return s.Get("operator.you");
                case OperatorKind.Hand: return s.Get("operator.hand", "name", PeopleWords.Name(ctx, sim.State.People.Hand(m.OperatorId).Name));
                case OperatorKind.Hired:
                    return s.Get("operator.hired." + EquipmentRules.Defs(sim).Machines[m.Kind].Id, "name", PeopleWords.Name(ctx, OperatorRules.HiredFor(sim, m.Kind).Name));
                default: return null;
            }
        }

        /// <summary>The "Worked by" row under a machine of yours, with its button.</summary>
        internal static void Row(ViewContext ctx, SheetVm vm, Machine m, MachineDef d)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string who = Who(ctx, m), label = s.Get("operator.workedBy");
            var open = ActionVm.Open("operator:" + m.Kind, s.Get(who == null ? "operator.choose" : "operator.change"), Request(m.Kind, "change"));
            if (who == null)
            {
                bool graced = OperatorRules.Graced(sim, m);
                vm.Lines.Add(new LineVm(label, s.Get(graced ? "operator.nameOne" : "operator.nobody"), "machine", m.Kind)
                {
                    Icon = EquipmentSheet.Icon(d), Action = open, NoteTone = Tone.Warn,
                    Note = graced ? s.Get("operator.graceNote") : m.Leased ? s.Get("operator.idleLeased", "cost", ctx.Fmt.Coins(EquipmentRules.Lease(sim, d))) : s.Get("operator.idleNote"),
                });
                return;
            }
            int[] cover = EquipmentRules.Cover(sim);
            int worked = OperatorRules.AcresToday(sim, m, cover), wanted = OperatorRules.AcresWanted(sim, m, cover), neighbours = OperatorRules.NeighbourAcres(sim, m, cover);
            // The row weighs your own fields' hours against what they save; the neighbours' time is paid work, said apart.
            string value = s.Get("operator.row", "who", who, "takes", WhyView.Hours(ctx, d.OperatorHoursPerAcre * Fixed.FromInt(worked)), "saves", WhyView.Hours(ctx, OperatorRules.SavedHours(sim, m, cover)));
            if (neighbours > 0) value += " · " + s.Get("operator.rowNeighbours", "hours", WhyView.Hours(ctx, d.OperatorHoursPerAcre * Fixed.FromInt(neighbours)));
            var line = new LineVm(label, value, "operatorHours", m.Id) { Icon = EquipmentSheet.Icon(d), Action = open };
            if (EquipmentRules.Running(sim, m) && worked < wanted)
            {
                line.Note = s.Get("operator.capped", "worked", ctx.Fmt.Integer(worked), "wanted", ctx.Fmt.Integer(wanted));
                line.NoteTone = Tone.Warn;
            }
            vm.Lines.Add(line);
        }

        public static SheetVm Build(ViewContext ctx, int kind, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            MachineDef d = EquipmentRules.Defs(sim).Machines[kind];
            string[] parts = (arg ?? "change").Split('|');
            string mode = parts[0];
            bool buying = mode != "change";
            Machine m = EquipmentRules.OfKind(sim, kind);
            var vm = new SheetVm { Icon = EquipmentSheet.Icon(d), Title = s.Get("operator.title", "machine", MachineName(ctx, d)) };
            if (!buying && m == null) return vm;
            OperatorKind now = m == null ? OperatorKind.None : OperatorRules.Of(sim, m);
            string current = now == OperatorKind.Hired ? "keep" : now == OperatorKind.Hand ? "hand:" + m.OperatorId : "founder";
            string pick = parts.Length > 1 ? parts[1] : buying ? "founder" : current;

            var choices = new List<string>();
            if (now == OperatorKind.Hired) choices.Add("keep");
            choices.Add("founder");
            if (sim.State.People != null)
                foreach (Hand h in sim.State.People.Hands) if (h.Contract == ContractState.Active) choices.Add("hand:" + h.Id);
            if (sim.State.People != null && now != OperatorKind.Hired) choices.Add("hire");
            if (buying) choices.Add("later");
            else if (now != OperatorKind.None || m.GraceUntil != 0) choices.Add("nobody");
            if (!choices.Contains(pick)) pick = "founder";

            foreach (string c in choices)
            {
                var line = Choice(ctx, kind, d, m, c);
                bool on = c == pick;
                line.Action = new ActionVm("replace:pick:" + c, s.Get(on ? "operator.chosen" : "operator.pick"), null, on ? ActionKind.Open : ActionKind.Secondary, true, null, null, Request(kind, mode, c)); // green: the one picked
                vm.Lines.Add(line);
            }
            Confirm(ctx, vm, kind, d, m, mode, pick);
            return vm;
        }

        private static LineVm Choice(ViewContext ctx, int kind, MachineDef d, Machine m, string c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string takes = WhyView.Hours(ctx, d.OperatorHoursPerAcre * Fixed.FromInt(d.Acres));
            string other = null; // the machine this person leaves for this one
            if (c == "founder" || c.StartsWith("hand:", System.StringComparison.Ordinal))
            {
                OperatorKind who = c == "founder" ? OperatorKind.Founder : OperatorKind.Hand;
                long id = c == "founder" ? 0 : long.Parse(c.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
                foreach (Machine x in sim.State.Equipment.Machines)
                    if (x.Kind != kind && x.Operator == who && x.OperatorId == id) other = MachineName(ctx, EquipmentRules.Defs(sim).Machines[x.Kind]);
            }
            string note, name, icon = "person_hand_m";
            if (c == "founder")
            {
                name = s.Get("operator.drive");
                note = s.Get("operator.driveNote", "hours", takes);
                icon = "person_founder";
            }
            else if (c == "keep")
            {
                Worker w = OperatorRules.HiredFor(sim, kind);
                name = Who(ctx, m);
                note = s.Get("operator.wage", "wage", ctx.Fmt.Coins(w.Wage));
                icon = PeopleWords.Female(ctx, w.Name) ? "person_hand_f" : "person_hand_m";
            }
            else if (c == "hire")
            {
                name = s.Get("operator.hire." + d.Id);
                note = s.Get("operator.hireNote", "wage", ctx.Fmt.Coins(HiringRules.AskedWage(sim, OperatorRules.Place(kind), Fixed.FromInt(50), false)),
                    "work", ctx.Fmt.Coins(WorthASeason(sim, d)), "acres", ctx.Fmt.Integer(d.Acres));
                icon = "letter";
            }
            else if (c == "later")
            {
                name = s.Get("operator.later");
                note = s.Get("operator.laterNote");
                icon = EquipmentSheet.Icon(d);
            }
            else if (c == "nobody")
            {
                name = s.Get("operator.nobodyPick");
                note = s.Get("operator.nobodyNote");
                icon = EquipmentSheet.Icon(d);
            }
            else
            {
                Hand h = sim.State.People.Hand(long.Parse(c.Substring(5), System.Globalization.CultureInfo.InvariantCulture));
                name = s.Get("operator.hand", "name", PeopleWords.Name(ctx, h.Name));
                note = s.Get("operator.handNote", "has", WhyView.Hours(ctx, PeopleRules.HandHours(sim, h)), "hours", takes);
                icon = PeopleWords.Female(ctx, h.Name) ? "person_hand_f" : "person_hand_m";
            }
            if (other != null) note += " " + s.Get("operator.leaves", "machine", other);
            return new LineVm(name, null) { Icon = icon, Note = note };
        }

        /// <summary>What the labour it saves on its full acres of wheat is worth a season, at a hand's wage: the figure a driver's wage is set against.</summary>
        private static long WorthASeason(Simulation sim, MachineDef d)
        {
            CropDef wheat = sim.Config.Game.Farm.Crops[sim.Config.Game.Farm.IndexOfCrop("wheat")];
            Fixed saved = wheat.LabourPerAcrePerDay * d.LabourCut * Fixed.FromInt(d.Acres);
            long hand = HiringRules.AskedWage(sim, 0, Fixed.FromInt(50), false); // a season of a hand's usual day
            return Sim.Core.Finance.Money.RoundToCoin(Sim.Core.Finance.Money.MulRate(hand, saved / sim.Config.Game.People.Hand.HoursPerDay));
        }

        /// <summary>The bottom line: one press does the purchase and the naming; "Not now" goes back.</summary>
        private static void Confirm(ViewContext ctx, SheetVm vm, int kind, MachineDef d, Machine m, string mode, string pick)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string id = d.Id;
            bool drives = pick == "founder" || pick.StartsWith("hand:", System.StringComparison.Ordinal);
            long handId = pick.StartsWith("hand:", System.StringComparison.Ordinal) ? long.Parse(pick.Substring(5), System.Globalization.CultureInfo.InvariantCulture) : 0;
            OperatorKind who = handId != 0 ? OperatorKind.Hand : OperatorKind.Founder;
            long place = OperatorRules.Place(kind);
            string back = pick == "keep" ? s.Get("operator.keep", "name", PeopleWords.First(ctx, OperatorRules.HiredFor(sim, kind).Name)) : s.Get("operator.notNow");
            vm.Actions.Add(ActionVm.Open("operator:back", back, new SheetRequest("Back", 0)));

            System.Func<long, Command> make, then = null;
            string label;
            long diesel = 0;
            if (mode == "change")
            {
                if (pick == "keep")
                {
                    vm.Subtitle = s.Get("operator.now", "who", Who(ctx, m));
                    return;
                }
                long mid = m.Id;
                string who2 = Who(ctx, m);
                vm.Subtitle = who2 == null ? s.Get("operator.nobody") : s.Get("operator.now", "who", who2);
                if (pick == "hire" && sim.State.People.PostAt(place) != null) // word is already out: go and see who's asking
                {
                    vm.Actions.Add(ActionVm.Open("operator:go", s.Get("operator.seeAsking"), new SheetRequest("Word", place)));
                    return;
                }
                if (pick != "hire" && pick != "nobody")
                {
                    long due = OperatorRules.DieselDue(sim, m); // bought when someone takes it on
                    if (due > 0) vm.Subtitle += " · " + s.Get("operator.dieselNow", "cost", ctx.Fmt.Coins(due));
                }
                if (pick != "hire" && OperatorRules.Of(sim, m) == OperatorKind.Hired)
                {
                    Worker leaving = OperatorRules.HiredFor(sim, kind);
                    long severance = OperatorRules.Severance(sim, leaving);
                    if (severance > 0) vm.Subtitle += " · " + s.Get("operator.severance", "name", PeopleWords.First(ctx, leaving.Name), "cost", ctx.Fmt.Coins(severance));
                }
                if (pick == "hire") make = at => new PostJob(at, place, false);
                else if (pick == "nobody") make = at => new ClearMachineOperator(at, mid);
                else make = at => new SetMachineOperator(at, mid, who, handId);
                label = pick == "hire" ? s.Get("operator.post." + id) : pick == "nobody" ? s.Get("operator.takeOff") : pick == "founder" ? s.Get("operator.drive")
                    : s.Get("operator.give", "name", PeopleWords.First(ctx, sim.State.People.Hand(handId).Name));
                if (OperatorRules.Of(sim, m) == OperatorKind.Hired && pick != "hire")
                    label = s.Get("operator.letGo", "name", PeopleWords.First(ctx, OperatorRules.HiredFor(sim, kind).Name));
            }
            else
            {
                bool lease = mode == "lease";
                Financing loan = null;
                long pay = lease ? EquipmentRules.RestOfSeason(sim, EquipmentRules.Lease(sim, d)) : EquipmentRules.Price(sim, d) + EquipmentRules.BullocksPrice(sim, d);
                if (mode.StartsWith("loan:", System.StringComparison.Ordinal))
                {
                    int bank = LandLoanSheet.Bank(sim), term = int.Parse(mode.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
                    long amount = MachineLoanSheet.Loan(sim, bank, EquipmentRules.Price(sim, d));
                    loan = new Financing(sim.Config.Game.Credit.Lenders[bank].Id, amount, term);
                    pay -= amount;
                }
                if (lease) make = at => new LeaseMachine(at, id);
                else make = at => new BuyMachine(at, id, loan);
                long next = sim.State.Equipment.NextMachineId; // the id the purchase takes
                if (drives) then = at => new SetMachineOperator(at, next, who, handId);
                else if (pick == "hire") then = at => new PostJob(at, place, false);
                if (drives) diesel = EquipmentSheet.DieselNow(sim, kind, d);
                long fee = pick == "hire" ? Sim.Core.Market.MarketRules.Indexed(sim, sim.Config.Game.People.JobPost.Cost) : 0;
                label = pick == "hire" ? s.Get((lease ? "operator.leasePost." : "operator.buyPost.") + id) : s.Get(lease ? "operator.leaseFor" : "operator.buyFor", "cost", ctx.Fmt.Coins(pay));
                vm.Subtitle = s.Get(lease ? "operator.leaseNow" : "operator.buyNow", "cost", ctx.Fmt.Coins(pay));
                if (diesel > 0) vm.Subtitle += " · " + s.Get("operator.diesel", "cost", ctx.Fmt.Coins(diesel));
                if (fee > 0) vm.Subtitle += " · " + s.Get("operator.postFee", "cost", ctx.Fmt.Coins(fee));
                if (!sim.State.Ledger.CanAfford(pay + diesel + fee) && sim.Preview(make(ctx.Now)).Accepted)
                {
                    vm.Actions.Add(new ActionVm("operator:go", label, null, ActionKind.Primary, false, s.Get("equipment.short", "cost", ctx.Fmt.Coins(pay + diesel + fee)), make));
                    return;
                }
            }
            ActionVm go = ActionVm.Checked(ctx, "operator:go", label, null, ActionKind.Primary, make);
            go.Then = then;
            go.Asked = true;
            vm.Actions.Add(go);
        }
    }
}
