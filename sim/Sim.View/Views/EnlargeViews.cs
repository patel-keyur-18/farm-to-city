using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Public buildings enlarged, on screen (US-346, spec 047 §3.5, Previews 77 and 78): how full each building is on its own page, the page that enlarges it, its price card, the page
    /// <em>Too small for the town</em> and its row on the treasury. A row's *Why?* is the <see cref="Why"/> source: building × 10 + row.
    /// </summary>
    public static class EnlargeSheet
    {
        public const string Kind = "Enlarge", ListKind = "TooSmall", Why = "enlarge";
        public const int Room = 0, After = 1, Effect = 2, Cost = 3, Ready = 4, Upkeep = 5, Repair = 6;

        private static LineVm Row(ViewContext ctx, int b, string label, string value, int row) { return new LineVm(label, value, Why, b * 10 + row); }

        private static string N(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        /// <summary>Who a building's places are for: "people", "children" or "pupils".</summary>
        private static string Who(ViewContext ctx, int b) { return ctx.Strings.Get(b == RepairRules.Playground ? "enlarge.children" : b == RepairRules.Secondary ? "enlarge.pupils" : "enlarge.people"); }

        /// <summary>The map's picture of the building as it stands, with its steps.</summary>
        public static string Picture(Simulation sim, int b)
        {
            int step = EnlargeRules.State(sim, b).Step;
            return "village_" + RepairRules.Ids[b] + (step == 0 ? "" : "_" + step) + "_e";
        }

        /// <summary>It has walls to scaffold; a playground, a yard or a plant only has its materials beside it.</summary>
        internal static bool Walled(int b) { return b == RepairRules.Clinic || b == RepairRules.Hall || b == RepairRules.Police || b == RepairRules.Secondary; }

        internal static CivicDef Civic(Simulation sim, int b, out int civic)
        {
            civic = b == RepairRules.Hall ? CivicDef.Hall : b == RepairRules.Playground ? CivicDef.Playground : -1;
            return civic < 0 ? null : CivicRules.Def(sim, civic);
        }

        // ---- how full it is ----

        /// <summary>"Twice as many as it has room for", from how many times over the users fill it; null while there is room.</summary>
        private static string Crowd(ViewContext ctx, int b)
        {
            long users = EnlargeRules.Users(ctx.Sim, b), room = System.Math.Max(1, EnlargeRules.Room(ctx.Sim, b));
            var s = ctx.Strings;
            if (users <= room) return EnlargeRules.NearlyFull(ctx.Sim, b) ? s.Get("enlarge.nearly") : null;
            long pct = users * 100 / room;
            if (pct < 115) return s.Get("enlarge.few");
            if (pct < 138) return s.Get("enlarge.quarter");
            if (pct < 170) return s.Get("enlarge.half");
            if (pct < 195) return s.Get("enlarge.nearlyTwice");
            if (pct < 225) return s.Get("enlarge.twice");
            if (pct < 275) return s.Get("enlarge.overTwice");
            return s.Get("enlarge.times", "n", N(ctx, (pct + 50) / 100));
        }

        /// <summary>What crowding does to each family, in words; a full secondary school turns pupils away instead.</summary>
        private static string Shared(ViewContext ctx, int b)
        {
            long users = EnlargeRules.Users(ctx.Sim, b), room = EnlargeRules.Room(ctx.Sim, b);
            var s = ctx.Strings;
            if (b == RepairRules.Secondary) return s.Plural("enlarge.turned", users - room);
            long pct = room * 100 / users;
            return s.Get("enlarge.gets", "share", pct >= 85 ? s.Get("enlarge.share.most") : pct >= 71 ? s.Get("enlarge.share.threeQuarters") : pct >= 60 ? s.Get("enlarge.share.twoThirds")
                : pct >= 42 ? s.Get("enlarge.share.half") : pct >= 29 ? s.Get("enlarge.share.third") : pct >= 22 ? s.Get("enlarge.share.quarter") : ctx.Fmt.Percent(Fixed.FromRatio(pct, 100)));
        }

        /// <summary>"Being enlarged to 1,500 · ready in 1 d 3 h", or null.</summary>
        private static string Underway(ViewContext ctx, int b)
        {
            Simulation sim = ctx.Sim;
            if (!EnlargeRules.Underway(sim, b)) return null;
            EnlargeBuildingDef d = EnlargeRules.Of(sim, b);
            EnlargeState st = EnlargeRules.State(sim, b);
            BuildProject site = ConstructionRules.OfWork(sim, EnlargeRules.Next(sim, b));
            long left = st.ReadyAt > 0 ? st.ReadyAt - ctx.Now : ConstructionRules.EstimateReady(sim, site);
            string to = N(ctx, EnlargeRules.PlacesAt(d, st.Step + 1));
            return site != null && !site.Working
                ? ctx.Strings.Get("enlarge.waits", "to", to, "good", BuildingSheet.Good(ctx, ConstructionRules.Missing(sim, site)), "time", ctx.Fmt.Duration(left))
                : ctx.Strings.Get("enlarge.underway", "to", to, "time", ctx.Fmt.Duration(left));
        }

        private static string RoomLabel(ViewContext ctx, int b)
        {
            Simulation sim = ctx.Sim;
            int room = EnlargeRules.Room(sim, b);
            return ctx.Strings.Get(Helped(sim, b) ? "enlarge.roomHelped" : "enlarge.room", "n", N(ctx, room), "who", Who(ctx, b));
        }

        /// <summary>The clinic has more room than its own: trained nurses, or your private clinic.</summary>
        private static bool Helped(Simulation sim, int b) { return b == RepairRules.Clinic && EnlargeRules.Room(sim, b) > ClinicRules.Places(sim); }

        private static string UsersText(ViewContext ctx, int b)
        {
            if (Helped(ctx.Sim, b)) return ctx.Strings.Get("enlarge.usersShort", "n", N(ctx, EnlargeRules.Users(ctx.Sim, b))); // beside its long label the whole text took two lines
            return ctx.Strings.Get(b == RepairRules.Playground ? "enlarge.usersChildren" : b == RepairRules.Secondary ? "enlarge.usersPupils" : "enlarge.users", "n", N(ctx, EnlargeRules.Users(ctx.Sim, b)));
        }

        /// <summary>A building's page: its room comes first, in place of the capacity row it had, with the next size's button from its era.</summary>
        internal static void Add(ViewContext ctx, SheetVm vm, string plot)
        {
            Simulation sim = ctx.Sim;
            if (EnlargeRules.Def(sim) == null || !TreasuryRules.IsOpen(sim)) return;
            foreach (EnlargeBuildingDef d in EnlargeRules.Def(sim).Buildings)
            {
                int b = d.Building;
                if (RepairViews.Plot(b) != plot || !RepairRules.InUse(sim, b)) continue;
                var s = ctx.Strings;
                vm.Lines.RemoveAll(l => l.WhyKey == Old(b).Key && l.WhyId == Old(b).Id);
                if (EnlargeRules.State(sim, b).Step > 0) vm.Icon = Picture(sim, b);
                LineVm row = Row(ctx, b, RoomLabel(ctx, b), UsersText(ctx, b), Room);
                string working = Underway(ctx, b), crowd = Crowd(ctx, b), next = EnlargeRules.Next(sim, b);
                bool small = EnlargeRules.TooSmall(sim, b);
                row.Note = working != null ? working + " " + s.Get(b == RepairRules.Treatment || b == RepairRules.Sewage || b == RepairRules.Recycling ? "enlarge.worksOn" : "enlarge.staysOpen") : small ? crowd + ": " + Shared(ctx, b) : crowd;
                row.NoteTone = small && working == null ? Tone.Warn : Tone.Plain;
                if (next != null && working == null && EnlargeRules.CanCommission(sim, next) == RejectReason.None)
                    row.Action = new ActionVm("enlarge:" + b, s.Get("enlarge.button"), ctx.Fmt.Amount(TreasuryRules.WorkCost(sim, next)), EnlargeRules.NearlyFull(sim, b) ? ActionKind.Primary : ActionKind.Secondary, true, null, null, new SheetRequest(Kind, b));
                int at = 0;
                while (at < vm.Lines.Count && vm.Lines[at].Banner) at++; // a warning on the page stays on top
                vm.Lines.Insert(at, row);
            }
        }

        /// <summary>The capacity row a page had before, by its *Why?*.</summary>
        private static (string Key, long Id) Old(int b)
        {
            switch (b)
            {
                case RepairRules.Clinic: return ("clinic", ClinicSheet.Capacity);
                case RepairRules.Hall: return ("civic", CivicDef.Hall * 100 + CivicSheet.Capacity);
                case RepairRules.Playground: return ("civic", CivicDef.Playground * 100 + CivicSheet.Capacity);
                case RepairRules.Police: return (StationSheet.Why, StationRules.Police * 100 + StationSheet.Serves);
                case RepairRules.Treatment: return (UtilitySheet.Why, UtilityDef.Treatment * 100 + UtilitySheet.Capacity);
                case RepairRules.Sewage: return (UtilitySheet.Why, UtilityDef.Sewage * 100 + UtilitySheet.Capacity);
                case RepairRules.Recycling: return (UtilitySheet.Why, UtilityDef.Collection * 100 + UtilitySheet.Capacity); // the yard decides how many the post it stands by can serve
                default: return (null, -1); // the secondary school's row counts its pupils as well
            }
        }

        // ---- too small for the town ----

        /// <summary>The treasury's row, under its sentence on the close: how many buildings are too small (or nearly full), and the fullest of them. Null when there is room.</summary>
        internal static LineVm TreasuryRow(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            List<int> open = EnlargeRules.Crowded(sim).FindAll(b => !EnlargeRules.Underway(sim, b));
            if (open.Count == 0) return null;
            int small = open.FindAll(b => EnlargeRules.TooSmall(sim, b)).Count, first = open[0];
            string room = N(ctx, EnlargeRules.Room(sim, first)), users = N(ctx, EnlargeRules.Users(sim, first)), what = RepairViews.Title(ctx, first);
            string label = small > 0 ? s.Plural("enlarge.small", small) : s.Plural("enlarge.nearlySmall", open.Count);
            return new LineVm(label, s.Get(open.Count == 1 ? "enlarge.only" : "enlarge.first", "what", what, "room", room, "users", users))
                { Icon = Picture(sim, first), Action = new ActionVm("tooSmall", s.Get("action.see"), null, ActionKind.Primary, true, null, null, new SheetRequest(ListKind, 0)) };
        }

        public static SheetVm List(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "community_hall", Title = s.Get("enlarge.listTitle"), Subtitle = s.Get("enlarge.listSub", "n", N(ctx, TreasuryRules.Residents(sim))) };
            foreach (int b in EnlargeRules.Crowded(sim))
            {
                EnlargeBuildingDef d = EnlargeRules.Of(sim, b);
                string working = Underway(ctx, b), next = EnlargeRules.Next(sim, b);
                string room = s.Get(b == RepairRules.Playground ? "enlarge.listChildren" : b == RepairRules.Secondary ? "enlarge.listPupils" : "enlarge.room", "n", N(ctx, EnlargeRules.Room(sim, b)), "who", Who(ctx, b), "users", N(ctx, EnlargeRules.Users(sim, b)));
                vm.Lines.Add(new LineVm(RepairViews.Title(ctx, b), working != null ? room : s.Get("enlarge.listPrice", "room", room, "cost", ctx.Fmt.Coins(TreasuryRules.WorkCost(sim, next)), "to", N(ctx, EnlargeRules.PlacesAt(d, EnlargeRules.State(sim, b).Step + 1))), Why, b * 10 + Room)
                {
                    Icon = Picture(sim, b), Note = working ?? Crowd(ctx, b), NoteTone = working == null && EnlargeRules.TooSmall(sim, b) ? Tone.Warn : Tone.Plain,
                    Action = new ActionVm("see:" + b, s.Get("action.see"), null, ActionKind.Secondary, true, null, null, new SheetRequest("Tile", RepairViews.TileOf(sim, b))),
                });
            }
            if (vm.Lines.Count == 0) vm.Lines.Add(new LineVm(s.Get("enlarge.listNone"), null));
            return vm;
        }

        // ---- the page that enlarges it ----

        /// <summary>A step can be started from here: false once it is under way or at the last size (the page then gives way to the building's).</summary>
        public static bool Offers(Simulation sim, int b) { return EnlargeRules.Next(sim, b) != null && !EnlargeRules.Underway(sim, b); }

        public static SheetRequest Building(Simulation sim, int b) { return new SheetRequest("Tile", RepairViews.TileOf(sim, b)); }

        public static SheetVm Build(ViewContext ctx, int b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            EnlargeBuildingDef d = EnlargeRules.Of(sim, b);
            int step = EnlargeRules.State(sim, b).Step;
            string work = EnlargeRules.Next(sim, b);
            var vm = new SheetVm { Icon = Picture(sim, b), Title = s.Get("enlarge.title", "what", RepairViews.Name(ctx, b)), Subtitle = s.Get(CivicOrOpen(b) ? "enlarge.sub" : "enlarge.subWorks") };
            if (work == null) return vm;
            long cost = TreasuryRules.WorkCost(sim, work), cash = sim.State.Treasury.Cash, net = ElectionSheet.Net(sim, cost);
            bool poor = cash < net, dear = DebtSheet.Offers(sim, cost);
            ElectionSheet.Conduct(ctx, vm);
            vm.Lines.Add(Row(ctx, b, s.Get("enlarge.roomRow"), s.Get("enlarge.nowAfter", "now", N(ctx, EnlargeRules.PlacesAt(d, step)) + " " + Who(ctx, b), "after", N(ctx, EnlargeRules.PlacesAt(d, step + 1))), After));
            if (Civic(sim, b, out int civic) != null)
                vm.Lines.Add(Row(ctx, b, s.Get("civic." + CivicSheet.Ids[civic] + ".effect"), s.Get("enlarge.nowAfter", "now", ctx.Fmt.Percent(EffectAt(sim, civic, EnlargeRules.PlacesAt(d, step))), "after", ctx.Fmt.Percent(EffectAt(sim, civic, EnlargeRules.PlacesAt(d, step + 1)))), Effect));
            vm.Lines.Add(Row(ctx, b, s.Get(dear ? "enlarge.cost" : "civic.cost"), ctx.Fmt.Coins(cost), Cost));
            vm.Lines.Add(Row(ctx, b, s.Get("enlarge.ready"), ReadyText(ctx, work), Ready));
            long upkeep = UpkeepNow(sim, b);
            vm.Lines.Add(Row(ctx, b, s.Get("enlarge.upkeep"), s.Get("enlarge.nowAfter", "now", ctx.Fmt.Coins(upkeep), "after", ctx.Fmt.Amount(upkeep + EnlargeRules.Adds(sim, b))), Upkeep));
            if (RepairRules.On(sim))
                vm.Lines.Add(Row(ctx, b, s.Get("enlarge.repair", "years", ctx.Fmt.Integer(RepairRules.Def(sim).Seasons / ClockDef.SeasonsPerYear)), s.Get("enlarge.nowAfter", "now", ctx.Fmt.Coins(RepairRules.Price(sim, b)), "after", ctx.Fmt.Amount(RepairAfter(sim, d, step))), Repair));
            if (ElectionRules.InOpposition(sim)) { RivalSheet.PayRows(ctx, vm, work, cost); return vm; } // the town's money is the chair's
            if (dear) { DebtSheet.AddPayRows(ctx, vm, work, cost, poor ? UtilityRules.TopUp(sim, net) : 0); TenderSheet.Rows(ctx, vm, work, false); return vm; }
            var town = new LineVm(s.Get("civic.cash"), ctx.Fmt.Coins(cash), "civic", CivicSheet.Cash);
            if (poor) town.NoteTone = Tone.Warn;
            vm.Lines.Add(town);
            vm.Lines.Add(new LineVm(s.Get(poor ? "civic.poorNote" : "civic.townNote"), null));
            TenderSheet.Rows(ctx, vm, work, false); // your firm's bids are rows; the button below builds it with the town's masons
            if (poor)
                vm.Actions.Add(new ActionVm("commission", s.Get("enlarge.go"), null, ActionKind.Primary, false, s.Get("civic.poorReason", "cash", ctx.Fmt.Coins(cash), "cost", ctx.Fmt.Coins(net)), at => new CommissionWorks(at, work)));
            else vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get("enlarge.go"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(net)), ActionKind.Primary, at => new CommissionWorks(at, work)));
            vm.Actions.Add(new ActionVm("give", s.Get("clinic.give"), s.Get("enlarge.giveDetail"), ActionKind.Secondary, true, null, null, new SheetRequest(TreasurySheet.GiveKind, 0)));
            return vm;
        }

        /// <summary>It is open to people (a plant and a yard only work on).</summary>
        private static bool CivicOrOpen(int b) { return b != RepairRules.Treatment && b != RepairRules.Sewage && b != RepairRules.Recycling; }

        internal static string ReadyText(ViewContext ctx, string work)
        {
            BuildKindDef k = ConstructionRules.Def(ctx.Sim).KindOfWork(work);
            return k == null ? ctx.Fmt.Duration(EnlargeRules.Def(ctx.Sim).Hours * 3600L)
                : ctx.Strings.Get("enlarge.readyMaterials", "time", ctx.Fmt.Duration(ConstructionRules.Quote(ctx.Sim, k.Id, BuildProject.Town, 1).Hours * 3600L));
        }

        internal static long UpkeepNow(Simulation sim, int b) { return EnlargeRules.UpkeepAt(sim, b, EnlargeRules.State(sim, b).Step); }

        internal static long RepairAfter(Simulation sim, EnlargeBuildingDef d, int step)
        {
            return Sim.Core.Finance.Money.MulRate(EnlargeRules.GrownAt(sim, d, step + 1, RepairRules.Unenlarged(sim, d.Building)), RepairRules.Def(sim).Share);
        }

        /// <summary>The hall's Belonging or the playground's leisure for a home, if it had room for <paramref name="places"/>.</summary>
        internal static Fixed EffectAt(Simulation sim, int civic, int places)
        {
            int served = System.Math.Max(1, CivicRules.Served(sim, civic));
            Fixed e = CivicSheet.Without(sim, civic) + CivicRules.Def(sim, civic).Gain * CivicRules.Condition(sim) * (served <= places ? Fixed.One : Fixed.FromRatio(places, served));
            return e > Fixed.One ? Fixed.One : e;
        }

        // ---- the price card ----

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, CommissionWorks works, int b)
        {
            var s = ctx.Strings;
            EnlargeBuildingDef d = EnlargeRules.Of(sim, b);
            EnlargeRules.OfWork(sim, works.WorkId, out int step);
            vm.Title = s.Get("enlarge.cardTitle", "what", RepairViews.Name(ctx, b));
            vm.Subtitle = s.Get("enlarge.cardSub", "to", N(ctx, EnlargeRules.PlacesAt(d, step + 1)), "who", Who(ctx, b), "now", N(ctx, EnlargeRules.PlacesAt(d, step)));
            vm.Tight = true;
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), ctx.Fmt.Coins(sim.State.Treasury.Cash)));
            if (works.Gift > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("utility.cardGift"), "+ " + ctx.Fmt.Coins(works.Gift)));
            BuildKindDef k = ConstructionRules.Def(sim).KindOfWork(works.WorkId);
            if (k == null) vm.Rows.Add(new ConfirmRowVm(s.Get("enlarge.cardDistrict"), "− " + ctx.Fmt.Coins(TreasuryRules.WorkCost(sim, works.WorkId))));
            else
            {
                BuildQuote q = ConstructionRules.Quote(sim, k.Id, BuildProject.Town, 1);
                vm.Rows.Add(new ConfirmRowVm(s.Get("build.cardMaterials"), "− " + ctx.Fmt.Coins(q.Materials + q.Fittings)));
                vm.Rows.Add(new ConfirmRowVm(q.Firm ? s.Get("build.cardFirm", "days", N(ctx, q.MasonDays)) : q.Gang ? s.Get("build.cardGang", "days", N(ctx, q.MasonDays)) : s.Get("build.cardMasons", "days", N(ctx, q.MasonDays), "n", N(ctx, q.Masons.Count)), "− " + ctx.Fmt.Coins(q.MasonPay)));
            }
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
        }

        /// <summary>The card's warning (what it adds to its department and whether the town can pay it) and its button.</summary>
        internal static void Guard(ViewContext ctx, ConfirmCardVm vm, CommissionWorks works, int b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long added = EnlargeRules.Adds(sim, b), shortBy = TreasuryRules.ShortBy(sim, added);
            vm.Warning = s.Get("enlarge.cardAdds", "amount", ctx.Fmt.Coins(added), "dept", TreasurySheet.Department(ctx, EnlargeRules.Department(sim, b)))
                + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", ctx.Fmt.Coins(shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }

        internal static string Go(ViewContext ctx, CommissionWorks works)
        {
            return works.Gift > 0 ? ctx.Strings.Get("utility.cardGoGift", "gift", ctx.Fmt.Coins(works.Gift)) : ctx.Strings.Get("enlarge.cardGo", "amount", ctx.Fmt.Coins(ElectionSheet.Net(ctx.Sim, TreasuryRules.WorkCost(ctx.Sim, works.WorkId))));
        }

        // ---- when it is done ----

        public static string Done(ViewContext ctx, BuildingEnlarged e) { return ctx.Strings.Get("enlarge.done", "what", RepairViews.Title(ctx, e.Building), "n", N(ctx, e.Places), "who", Who(ctx, e.Building)); }
    }

    public static partial class WhyView
    {
        private static WhyVm EnlargeWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int b = (int)(id / 10), row = (int)(id % 10);
            EnlargeBuildingDef d = EnlargeRules.Of(sim, b);
            int step = EnlargeRules.State(sim, b).Step, next = System.Math.Min(step + 1, d.Steps.Count);
            string work = EnlargeRules.Next(sim, b);
            long added = EnlargeRules.PlacesAt(d, next) - EnlargeRules.PlacesAt(d, step);
            string share = ctx.Fmt.Percent(EnlargeRules.Def(sim).Share);
            WhyVm vm;
            switch (row)
            {
                case EnlargeSheet.Room:
                    long users = EnlargeRules.Users(sim, b), room = EnlargeRules.Room(sim, b);
                    vm = New(ctx, "why.enlarge.room.title", ctx.Fmt.Integer( room));
                    Row(vm, ctx, "why.enlarge.room.built", ctx.Fmt.Integer( d.Built));
                    if (step > 0) Row(vm, ctx, "why.enlarge.room.steps", "+" + ctx.Fmt.Integer( EnlargeRules.PlacesAt(d, step) - d.Built));
                    if (room > EnlargeRules.PlacesAt(d, step)) Row(vm, ctx, "why.enlarge.room.helped", "+" + ctx.Fmt.Integer( room - EnlargeRules.PlacesAt(d, step)));
                    Row(vm, ctx, "why.enlarge.room.users", ctx.Fmt.Integer( users));
                    Row(vm, ctx, "why.enlarge.room.share", ctx.Fmt.Percent(users <= room ? Fixed.One : Fixed.FromRatio(room, users)));
                    Text(vm, ctx, b == RepairRules.Secondary ? "why.enlarge.room.pupils" : "why.enlarge.room.text");
                    return vm;
                case EnlargeSheet.After:
                    vm = New(ctx, "why.enlarge.after.title", ctx.Fmt.Integer( EnlargeRules.PlacesAt(d, next)));
                    Row(vm, ctx, "why.enlarge.after.now", ctx.Fmt.Integer( EnlargeRules.PlacesAt(d, step)));
                    Row(vm, ctx, "why.enlarge.after.adds", "+" + ctx.Fmt.Integer( added));
                    Row(vm, ctx, "why.enlarge.room.users", ctx.Fmt.Integer( EnlargeRules.Users(sim, b)));
                    Text(vm, ctx, "why.enlarge.after.text");
                    return vm;
                case EnlargeSheet.Effect:
                    EnlargeSheet.Civic(sim, b, out int civic);
                    vm = New(ctx, "why.civic." + CivicSheet.Ids[civic] + ".effect.title", ctx.Fmt.Percent(EnlargeSheet.EffectAt(sim, civic, EnlargeRules.PlacesAt(d, next))));
                    Row(vm, ctx, "why.civic.effect.without", ctx.Fmt.Percent(CivicSheet.Without(sim, civic)));
                    Row(vm, ctx, "why.civic.effect.gain", ctx.Fmt.Percent(CivicRules.Def(sim, civic).Gain));
                    Row(vm, ctx, "why.civic.effect.service", ctx.Fmt.Percent(CivicRules.Condition(sim)));
                    Text(vm, ctx, "why.enlarge.effect.text");
                    return vm;
                case EnlargeSheet.Cost:
                    long cost = work == null ? 0 : TreasuryRules.WorkCost(sim, work);
                    vm = New(ctx, "why.enlarge.cost.title", ctx.Fmt.Coins(cost));
                    BuildKindDef k = work == null ? null : ConstructionRules.Def(sim).KindOfWork(work);
                    if (k != null)
                    {
                        BuildQuote q = ConstructionRules.Quote(sim, k.Id, BuildProject.Town, 1);
                        Row(vm, ctx, "why.civic.cost.materials", ctx.Fmt.Coins(q.Materials + q.Fittings));
                        Row(vm, ctx, q.Gang ? "why.civic.cost.gang" : "why.civic.cost.masons", ctx.Fmt.Coins(q.MasonPay));
                    }
                    Text(vm, ctx, "why.enlarge.cost.text", "share", share);
                    return vm;
                case EnlargeSheet.Ready:
                    vm = New(ctx, "why.enlarge.ready.title", work == null ? null : EnlargeSheet.ReadyText(ctx, work));
                    Text(vm, ctx, work != null && ConstructionRules.Def(sim).KindOfWork(work) != null ? "why.enlarge.ready.text" : "why.enlarge.ready.district");
                    return vm;
                case EnlargeSheet.Upkeep:
                    vm = New(ctx, "why.enlarge.upkeep.title", ctx.Fmt.Coins(EnlargeRules.UpkeepAt(sim, b, next)));
                    Row(vm, ctx, "why.enlarge.after.now", ctx.Fmt.Coins(EnlargeSheet.UpkeepNow(sim, b)));
                    Row(vm, ctx, "why.enlarge.after.adds", "+" + ctx.Fmt.Coins(EnlargeRules.UpkeepAt(sim, b, next) - EnlargeSheet.UpkeepNow(sim, b)));
                    Text(vm, ctx, "why.enlarge.upkeep.text", "share", share);
                    return vm;
                default:
                    long repair = EnlargeSheet.RepairAfter(sim, d, next - 1);
                    vm = New(ctx, "why.enlarge.repair.title", ctx.Fmt.Coins(repair));
                    Row(vm, ctx, "why.enlarge.after.now", ctx.Fmt.Coins(RepairRules.Price(sim, b)));
                    Row(vm, ctx, "why.enlarge.after.adds", "+" + ctx.Fmt.Coins(repair - RepairRules.Price(sim, b)));
                    Text(vm, ctx, "why.enlarge.repair.text", "share", ctx.Fmt.Percent(RepairRules.Def(sim).Share));
                    return vm;
            }
        }
    }
}
