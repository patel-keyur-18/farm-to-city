using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;

namespace Sim.View.Views
{
    /// <summary>Skill and hours in words and stars, never raw factors (ADR 0039 §7); names of people and places.</summary>
    public static class PeopleWords
    {
        /// <summary>A name inside a sentence: "The community hall" as "the community hall" (Sprint 51, D13).</summary>
        internal static string Mid(string name) { return string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name.Substring(1); }

        /// <summary>"Resting today · Seed Fair" on a festival's day, "Voting until 13:00" on a poll's morning, or null: nobody works then, whatever their orders.</summary>
        public static string Resting(ViewContext ctx)
        {
            if (Sim.Core.Town.FestivalRules.IsDay(ctx.Sim)) return ctx.Strings.Get("people.restingToday", "name", FestivalSheet.TodayName(ctx));
            return Sim.Core.Town.FestivalRules.Resting(ctx.Sim) ? ctx.Strings.Get("people.voting", "until", Sim.Core.Town.ElectionRules.Def(ctx.Sim).VoteUntilHour + ":00") : null;
        }

        /// <summary>Stars for a skill range: solid to the low end, faded to the high end (both rounded to the nearest star).</summary>
        public static StarsVm Stars(ViewContext ctx, int low, int high)
        {
            int per = ctx.Ui.SkillStarPoints;
            int solid = System.Math.Min(5, (low + per / 2) / per);
            int upto = System.Math.Min(5, System.Math.Max(solid, (high + per / 2) / per));
            return new StarsVm(solid, upto - solid);
        }

        /// <summary>Beginner, Capable, Skilled or Expert (thresholds in ui.json).</summary>
        public static string Band(ViewContext ctx, int skill)
        {
            string[] keys = { "skill.beginner", "skill.capable", "skill.skilled", "skill.expert" };
            int i = 0;
            while (i < 3 && skill >= ctx.Ui.SkillBands[i]) i++;
            return ctx.Strings.Get(keys[i]);
        }

        /// <summary>"Capable" or "Capable to Skilled".</summary>
        public static string Range(ViewContext ctx, int low, int high)
        {
            string a = Band(ctx, low), b = Band(ctx, high);
            return a == b ? a : ctx.Strings.Get("skill.range", "low", a, "high", b);
        }

        /// <summary>"Tends about 2½ acres": hours a day ÷ a reference acre's hours, to the nearest half.</summary>
        public static string Tends(ViewContext ctx, Fixed hours)
        {
            long halves = (hours * Fixed.FromInt(2) / Fixed.FromInt(ctx.Ui.ReferenceAcreHours)).RoundToLong();
            string acres = halves / 2 == 0 ? "½" : (halves / 2) + (halves % 2 == 1 ? "½" : "");
            return ctx.Strings.Get("people.tends", "acres", acres);
        }

        /// <summary>What a hand gets through a day: "Tends about 3 acres", or away on a course.</summary>
        public static string Work(ViewContext ctx, Hand h)
        {
            return h.CourseUntil != 0 ? ctx.Strings.Get("staff.awayOnCourse") : h.Hr.SickUntil != 0 ? ctx.Strings.Get("staff.offSick") : Tends(ctx, PeopleRules.FieldHoursOf(ctx.Sim, h));
        }

        /// <summary>The full name, "Ramesh Patil", wherever somebody is introduced: their card, the board, lists, letters, the Chronicle, notes (spec 048 §3.4).</summary>
        public static string Name(ViewContext ctx, PersonName name) { return WithFamily(ctx, First(ctx, name), name); }

        /// <summary>The first name alone: buttons, a family's own page, and once a text has given the full one.</summary>
        public static string First(ViewContext ctx, PersonName name) { return ctx.Strings.Get(ctx.Sim.Config.Game.People.Names[name.First].NameKey); }

        internal static string WithFamily(ViewContext ctx, string first, PersonName name)
        {
            string family = Family(ctx, name);
            return family == null ? first : ctx.Strings.Get("person.full", "first", first, "family", family);
        }

        /// <summary>The family name, the founder's as he typed it, or null: none known.</summary>
        internal static string Family(ViewContext ctx, PersonName name)
        {
            return name.Family >= 0 ? ctx.Strings.Get(ctx.Sim.Config.Game.People.FamilyNames[name.Family].NameKey) : name.Family == PersonName.Founders ? ctx.Sim.State.Farm.Founder.FamilyName : null;
        }

        public static bool Female(ViewContext ctx, PersonName name) { return ctx.Sim.Config.Game.People.Names[name.First].Female; }

        public static string Trait(ViewContext ctx, int trait) { return ctx.Strings.Get(ctx.Sim.Config.Game.People.Traits[trait].NameKey); }

        /// <summary>"Field 3": the player's farm acres numbered in map order.</summary>
        public static string Field(ViewContext ctx, int tileId)
        {
            int n = 0;
            foreach (Tile t in ctx.Sim.State.Land.Tiles)
            {
                if (!LandRules.Tillable(t.Terrain) || !ctx.Sim.State.Land.Parcels[t.ParcelId].Owned) continue;
                n++;
                if (t.Id == tileId) break;
            }
            return ctx.Strings.Get("place.field", "n", ctx.Fmt.Integer(n));
        }

        public static string Target(ViewContext ctx, OrderTargetKind kind, long target)
        {
            if (kind == OrderTargetKind.Field) return Field(ctx, (int)target);
            if (kind == OrderTargetKind.Animals) return ctx.Strings.Get("order.shed");
            Tree tree = ctx.Sim.State.Farm.TreeIn(target);
            return tree == null ? ctx.Strings.Get("place.treeSlot") : ctx.Strings.Get(ctx.Sim.Config.Game.Farm.Trees[tree.Def].NameKey);
        }

        /// <summary>"Keep wheat · sell at the market, not below 26" or "Pick · sell to the trader".</summary>
        public static string Order(ViewContext ctx, StandingOrder o)
        {
            // The animals order (spec 012 §3.11) and a fodder field (§3.8b) sell nothing.
            if (o.Kind == OrderTargetKind.Animals) return ctx.Strings.Get("order.lookAfter", "days", ctx.Strings.Plural("why.days", o.Days));
            bool fodder = o.Kind == OrderTargetKind.Field && o.Crop >= 0 && ctx.Sim.Config.Game.Farm.Crops[o.Crop].Fodder;
            string sell = o.Sell == SellRule.Store ? ctx.Strings.Get("order.sellStore")
                : o.Sell == SellRule.Trader ? ctx.Strings.Get("order.sellTrader")
                : ctx.Strings.Get("order.sellOffer", "min", ctx.Fmt.Integer(o.MinPrice.RoundToLong()));
            Sim.Core.Business.Business stall = Sim.Core.Business.StallOrderRules.Stall(ctx.Sim, o);
            string what = o.Kind != OrderTargetKind.Field ? ctx.Strings.Get("order.pick")
                : stall != null ? ForStall(ctx, stall)
                : o.Crop < 0 ? ctx.Strings.Get("order.handChooses", "name", Name(ctx, ctx.Sim.State.People.Hand(o.HandId).Name))
                : ctx.Strings.Get("order.keep", "crop", ctx.Strings.Get(ctx.Sim.Config.Game.Farm.Crops[o.Crop].NameKey));
            if (o.Kind == OrderTargetKind.Field) what += With(ctx, ctx.Sim.Config.Game.Farm.Fertilisers[o.Fertiliser].Id);
            // The hand's pick on the field now, when it isn't the order's crop (out of season, or his choice; ADR 0048).
            Crop now = o.Kind == OrderTargetKind.Field ? ctx.Sim.State.Farm.CropOn((int)o.Target) : null;
            if (now != null && now.Def != o.Crop) what += " " + ctx.Strings.Get("order.now", "crop", ctx.Strings.Get(ctx.Sim.Config.Game.Farm.Crops[now.Def].NameKey));
            return what + (fodder ? "" : " · " + sell) + " · " + ctx.Strings.Get(o.Once ? "order.once" : "order.every");
        }

        /// <summary>Where a stall is: its pitch, or the acre it stands on.</summary>
        public static string StallPlace(ViewContext ctx, Sim.Core.Business.Business b) { return b.House > 0 ? TownWords.Home(ctx, b.House) : b.Pitch >= 0 ? ShopWords.Pitch(ctx, b.Pitch) : Field(ctx, b.TileId); }

        /// <summary>"For your vegetable stall", with its place when you have more than one open (spec 030 §3.6).</summary>
        public static string ForStall(ViewContext ctx, Sim.Core.Business.Business b)
        {
            string name = ctx.Strings.Get("order.forStall");
            return Sim.Core.Business.StallOrderRules.OpenStalls(ctx.Sim).Count > 1 ? name + " · " + StallPlace(ctx, b) : name;
        }

        /// <summary>
        /// A stall order's own line on the hand's and the field's sheets: what the stall will still need tomorrow, or that it is gone and he chooses
        /// (spec 030 §3.6, §7.5). Null for any other order.
        /// </summary>
        public static string StallLine(ViewContext ctx, StandingOrder o)
        {
            if (o.ForBusiness == 0) return null;
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            Sim.Core.Business.Business b = Sim.Core.Business.StallOrderRules.Stall(sim, o);
            if (b == null) return s.Get("order.stallGone", "name", Name(ctx, sim.State.People.Hand(o.HandId).Name));
            var list = new List<string>();
            foreach (KeyValuePair<int, long> want in Sim.Core.Business.StallOrderRules.Wanted(sim, b))
            {
                if (list.Count == 3) break; // the three it lacks most; the ? has the rest
                CropDef c = sim.Config.Game.Farm.Crops[want.Key];
                list.Add(s.Get(c.NameKey).ToLowerInvariant() + " " + ctx.Fmt.Quantity(sim.Config.Game.Market.Goods[c.OutputGood], want.Value));
            }
            return list.Count == 0 ? s.Get("order.stallPreorderNone") : s.Get("order.stallPreorder", "list", string.Join(", ", list));
        }

        /// <summary>The order's words with its last action and, for a stall order, its preorder, one to a line.</summary>
        public static string OrderLines(ViewContext ctx, StandingOrder o)
        {
            string text = Order(ctx, o);
            if (Last(ctx, o) is string last) text += "\n" + last;
            if (StallLine(ctx, o) is string stall) text += "\n" + stall;
            return text;
        }

        /// <summary>The ? of an order's line: the stall's working for a stall order, else the order's own.</summary>
        public static void OrderWhy(StandingOrder o, Simulation sim, long handId, out string key, out long id)
        {
            key = "order";
            id = handId;
            if (Sim.Core.Business.StallOrderRules.Stall(sim, o) != null) { key = "stallPick"; id = o.ForBusiness * 1000 + o.Target; }
        }

        /// <summary>" with compost" for an order's fertiliser, nothing without one.</summary>
        public static string With(ViewContext ctx, string fertiliserId)
        {
            return fertiliserId == "none" ? "" : " " + ctx.Strings.Get("order.with." + fertiliserId);
        }

        /// <summary>"Last: harvested 1,200 kg, 3 h ago", or the waiting reason, or null before the first action.</summary>
        public static string Last(ViewContext ctx, StandingOrder o)
        {
            if (o.Waiting != OrderWait.None) return ctx.Strings.Get("order.wait." + o.Waiting);
            if (o.LastAction == OrderAction.None) return null;
            string ago = ctx.Fmt.Duration(ctx.Now - o.LastAt);
            if (o.LastAction == OrderAction.Bought) return ctx.Strings.Get("order.lastBought", "qty", ctx.Fmt.Kg(o.LastQuantity), "amount", ctx.Fmt.Coins(o.LastAmount), "ago", ago);
            return o.LastAction == OrderAction.Sowed ? ctx.Strings.Get("order.lastSowed", "ago", ago)
                : ctx.Strings.Get(o.LastAction == OrderAction.Picked ? "order.lastPicked" : "order.lastHarvested", "qty", ctx.Fmt.Kg(o.LastQuantity), "ago", ago);
        }

        /// <summary>
        /// The hand who takes orders for a target: the one the player chose (<paramref name="chosen"/>), else the one holding it, else
        /// the only hand. With several hands and none chosen it is null: the player is asked who (<see cref="OrderSheet.Who"/>).
        /// </summary>
        public static Hand OrderHand(Simulation sim, OrderTargetKind kind, long target, long chosen = 0)
        {
            PeopleState p = sim.State.People;
            if (p == null || p.Hands.Count == 0) return null;
            Hand pick = chosen == 0 ? null : p.Hand(chosen);
            if (pick != null) return pick;
            StandingOrder o = p.OrderFor(kind, target);
            if (o != null) return p.Hand(o.HandId);
            return p.Hands.Count == 1 ? p.Hands[0] : null;
        }

        /// <summary>The farm's Care in a sentence: what the crops need and what you and your helpers give, in hours a day.</summary>
        public static string CareNote(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            return ctx.Strings.Get("care.note", "need", ctx.Fmt.Decimal1(FarmSystem.LabourDemand(sim)), "give", ctx.Fmt.Decimal1(PeopleRules.CareSupply(sim)));
        }

        /// <summary>Care today as a word, with <paramref name="extraHours"/> more hours a day in the pool.</summary>
        internal static string CareWith(ViewContext ctx, Fixed extraHours)
        {
            Simulation sim = ctx.Sim;
            Fixed demand = FarmSystem.LabourDemand(sim);
            Fixed cap = sim.Config.Game.Farm.Farm.CareCap;
            Fixed ratio = demand == Fixed.Zero ? cap : (PeopleRules.CareSupply(sim) + extraHours) / demand;
            return ctx.Rating(ratio > cap ? cap : ratio);
        }

        /// <summary>The fewest labourers whose hours give the fields all the care they can use (the care cap); 0 when they have it.</summary>
        public static int Enough(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            Fixed missing = FarmSystem.LabourDemand(sim) * sim.Config.Game.Farm.Farm.CareCap - PeopleRules.CareSupply(sim);
            if (missing <= Fixed.Zero) return 0;
            Fixed hours = sim.Config.Game.People.Pool.HoursPerDay;
            int n = (int)(missing / hours).FloorToLong();
            while (hours.MulRatio(n, 1) < missing) n++;
            return n;
        }
    }

    /// <summary>
    /// The People sheet (ADR 0039 §8, laid out like the Store by the owner's choice, US-215): picture buttons to hire labourers, build a
    /// hut and send word; then pictured rows for the labourers at work, the hands, the people asking for work and the huts.
    /// </summary>
    public static class PeopleSheet
    {
        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            PeopleState p = sim.State.People;
            PeopleDefs defs = sim.Config.Game.People;
            var s = ctx.Strings;
            var vm = new SheetVm
            {
                Icon = "people", Title = s.Get("people.title"),
                Subtitle = s.Get("people.subtitle", "population", ctx.Fmt.Integer(sim.State.Citizens?.Population ?? p.Population), "huts", ctx.Fmt.Integer(PeopleRules.HutCount(sim)),
                    "max", ctx.Fmt.Integer(defs.Hand.MaxHandHuts)),
            };
            TownSheet.Tabs(ctx, vm, "tab:workers");
            vm.Lines.Add(new LineVm(s.Get("people.care"), ctx.Rating(sim.State.Farm.CareRatio), "care") { Note = PeopleWords.CareNote(ctx) });
            vm.Lines.Add(new LineVm(s.Get("people.reputation"), StaffView.Reputation(ctx), "reputation"));

            // The hub's picture buttons, each saying what it opens.
            int free = PeopleRules.FreeNow(sim);
            long hutCost = MarketRules.Indexed(sim, sim.Config.Game.Buildings[defs.HandHut].Value);
            int huts = PeopleRules.HutCount(sim);
            bool room = huts < defs.Hand.MaxHandHuts, cash = sim.State.Ledger.CanAfford(hutCost);
            var buttons = new List<ActionVm>
            {
                Picture(ActionVm.Open("hire", s.Get("people.hireButton"), new SheetRequest("Hire", 0),
                    free == 0 ? s.Get("people.hireButtonNone") : s.Plural("people.hireButtonFree", free)), "person_labourer_m"),
                Picture(new ActionVm("buildHut", s.Get("people.hutButton"),
                    room ? s.Get("people.hutButtonDetail", "cost", ctx.Fmt.Coins(hutCost), "built", ctx.Fmt.Integer(huts), "max", ctx.Fmt.Integer(defs.Hand.MaxHandHuts))
                        : s.Get("people.hutButtonFull", "max", ctx.Fmt.Integer(defs.Hand.MaxHandHuts)),
                    ActionKind.Open, room && cash, !room ? ctx.Reject(RejectReason.TooManyHuts) : !cash ? ctx.Reject(RejectReason.InsufficientFunds) : null, null,
                    new SheetRequest("HutPlacement", 0)), "hand_hut"),
                Picture(ActionVm.Open("word", s.Get("people.wordButton"), new SheetRequest(HiringBoard.ListKind, 0),
                    p.Applicants.Count > 0 ? s.Plural("people.wordButtonAsking", p.Applicants.Count)
                        : p.Posts.Count > 0 ? s.Plural("people.wordButtonPosts", p.Posts.Count) : s.Get("people.wordButtonDetail")), "letter"),
            };
            vm.Lines.Add(new LineVm(null, null) { Buttons = buttons });

            // Labourers at work: your townspeople by name (ADR 0083 §6), then the neighbours together; out of working hours, home for the night.
            bool night = !MapView.WorkingHours(ctx.Now % 86400);
            long morning = ctx.Now / 86400 * 86400 + 7 * 3600 + (ctx.Now % 86400 >= 7 * 3600 ? 86400 : 0); // the next 7:00
            string resting = PeopleWords.Resting(ctx);
            bool feastNext = Sim.Core.Town.FestivalRules.WasFestival(sim, morning / 86400); // the next working day is a festival's: nobody is back at 7:00
            string Night(long hiredUntil) => s.Get(hiredUntil > morning && !feastNext ? "people.nightNote" : "people.nightOff"); // back only if still hired
            var town = new List<Citizen>();
            foreach (Citizen c in PeopleRules.TownLabourers(sim)) if (c.Labouring(ctx.Now)) town.Add(c);
            int working = 0;
            long until = 0;
            foreach (Neighbour n in p.Roster) if (n.Hired) { working++; if (n.Until > until) until = n.Until; }
            if (town.Count + working > 0) vm.Lines.Add(LineVm.Header(s.Plural("people.labourersN", town.Count + working)));
            foreach (Citizen c in town)
            {
                long home = sim.State.Citizens.Household(c.HouseholdId)?.HomeId ?? 0;
                vm.Lines.Add(new LineVm(TownWords.Name(ctx, c), s.Get("people.workingTill", "time", ForecastView.AtTime(ctx, c.LabourUntil)), "free")
                {
                    Icon = TownWords.Portrait(ctx, c), Note = night ? Night(c.LabourUntil) : resting ?? TownWords.Home(ctx, home),
                    Action = ActionVm.Open("citizen:" + c.Id, s.Get("action.see"), new SheetRequest("Citizen", c.Id)),
                });
            }
            if (working > 0)
                vm.Lines.Add(new LineVm(s.Plural("people.neighboursN", working), s.Get("people.workingTill", "time", ForecastView.AtTime(ctx, until)), "free")
                    { Icon = "person_labourer_m", Note = night ? Night(until) : resting ?? s.Get("people.workingNote") });

            // Hands.
            vm.Lines.Add(LineVm.Header(s.Get("people.hands")));
            if (p.Hands.Count == 0) vm.Lines.Add(new LineVm(s.Get("people.noHands"), s.Get(huts == 0 ? "people.noHandsHut" : p.Applicants.Count > 0 ? "people.noHandsChoose" : "people.noHandsWait")));
            foreach (Hand h in p.Hands)
            {
                Hand hand = h;
                int skill = (int)h.Skill.RoundToLong();
                bool lapsed = h.Contract == ContractState.Lapsed;
                var targets = new List<string>();
                foreach (StandingOrder o in p.Orders) if (o.HandId == h.Id) targets.Add(PeopleWords.Target(ctx, o.Kind, o.Target));
                var line = new LineVm(PeopleWords.Name(ctx, h.Name), PeopleWords.Band(ctx, skill) + " · " + PeopleWords.Work(ctx, h),
                    lapsed ? "hand.lapse" : "hand.hours", h.Id)
                {
                    Stars = PeopleWords.Stars(ctx, skill, skill), Icon = HandIcon(ctx, h.Name),
                    Note = lapsed ? s.Get("people.unpaid") : (night ? Night(long.MaxValue) + " · " : resting != null ? resting + " · " : "")
                        + (targets.Count == 0 ? s.Get("people.handNoOrders") : s.Get("people.handOrders", "list", string.Join(", ", targets))),
                    NoteTone = lapsed ? Tone.Warn : Tone.Plain,
                };
                Citizen leaving = sim.State.Citizens?.OfHand(h.Id);
                if (leaving != null && Sim.Core.History.StoriesRules.Notice(sim, leaving.Id) != null) { line.Note = s.Get("people.leavingForStall"); line.NoteTone = Tone.Warn; } // spec 029 §3.6: a line, not a card
                line.Action = lapsed
                    ? ActionVm.Checked(ctx, "renew:" + h.Id, s.Get("action.renew"), ctx.Fmt.Coins(h.Wage), ActionKind.Primary, at => new RenewContract(at, hand.Id))
                    : ActionVm.Open("hand:" + h.Id, s.Get("action.see"), new SheetRequest("Hand", h.Id));
                vm.Lines.Add(line);
            }

            if (p.Hands.Count > 0) BenefitSheet.AddSection(ctx, vm, 0); // spec 028 §3.8: what your farm gives its hands
            if (p.Hands.Count > 0) WorkplaceSheet.AddSection(ctx, vm, 0); // spec 028 §3.9: the supervisor, accidents, quarrels and an association

            // Who's asking for work: chosen on the hiring board (spec 015 §7).
            if (p.Applicants.Count > 0)
                vm.Lines.Add(new LineVm(s.Get("people.applicants"), s.Plural("people.askingN", p.Applicants.Count), "applicant")
                    { Icon = "letter", Action = ActionVm.Open("board", s.Get("action.see"), new SheetRequest(HiringBoard.ListKind, 0)) });

            // Huts.
            if (huts > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("people.huts")));
                int number = 0;
                foreach (Building b in sim.State.Land.Buildings)
                {
                    if (!PeopleRules.IsHandHut(sim, b)) continue;
                    Hand who = p.Hands.Find(h => h.HutId == b.Id);
                    var line = new LineVm(s.Get("people.hutN", "n", ctx.Fmt.Integer(++number)),
                        who == null ? s.Get("people.hutEmpty") : s.Get("people.hutLives", "name", PeopleWords.Name(ctx, who.Name))) { Icon = "hand_hut" };
                    if (who == null) line.Note = s.Get("people.hutEmptyNote");
                    else line.Action = ActionVm.Open("hut:" + b.Id, s.Get("action.see"), new SheetRequest("Hand", who.Id));
                    vm.Lines.Add(line);
                }
                foreach (Construction c in p.Constructions)
                    vm.Lines.Add(new LineVm(s.Get("people.hutN", "n", ctx.Fmt.Integer(++number)), s.Get("people.hutBuilding"))
                        { Icon = "hand_hut_building", Note = s.Get("people.hutReadyNote", "time", ctx.Fmt.Duration(c.ReadyAt - ctx.Now)) });
            }
            return vm;
        }

        /// <summary>Hire labourers (ADR 0049 §3, ADR 0066): one row per how many, each with its cost and Care before and after.</summary>
        public static SheetVm Hire(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            PeopleState p = sim.State.People;
            PeopleDefs defs = sim.Config.Game.People;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "person_labourer_m", Title = s.Get("hire.title"), Subtitle = s.Get("hire.subtitle") };
            int free = PeopleRules.FreeNow(sim), working = 0;
            foreach (Neighbour n in p.Roster) if (n.Hired) working++;
            Season season = Calendar.SeasonAt(ctx.Now, sim.Clock);
            vm.Lines.Add(new LineVm(s.Get("people.freeToday"),
                s.Get("people.freeTodayValue", "n", ctx.Fmt.Integer(free), "season", s.Get("season." + season.ToString().ToLowerInvariant())), "free"));
            if (working > 0) vm.Lines.Add(new LineVm(s.Get("people.workingToday"), s.Get("people.workingTodayValue", "n", ctx.Fmt.Integer(working)), "free"));
            long until = PeopleRules.LabourUntil(sim);
            if (until == 0)
            {
                bool fodder = sim.State.Farm.Crops.Exists(c => c.State == CropState.Growing && sim.Config.Game.Farm.Crops[c.Def].Fodder);
                vm.Lines.Add(fodder ? new LineVm(s.Get("hire.fodderOnly"), s.Get("hire.fodderOnlyValue")) : new LineVm(s.Get("people.noCrops"), s.Get("people.noCropsValue")));
                return vm;
            }
            vm.Lines.Add(new LineVm(s.Get("hire.until"), ForecastView.AtTime(ctx, until), "hire", 1));
            if (free == 0) vm.Lines.Add(new LineVm(s.Get("hire.noneFree"), s.Get("hire.noneFreeValue")));
            string now = PeopleWords.CareWith(ctx, Fixed.Zero);
            int enough = PeopleWords.Enough(ctx); // how many give the fields all the care they can use
            if (enough == 0 && free > 0) vm.Lines.Insert(0, new LineVm(null, null) { Note = s.Get("hire.noneNeeded"), NoteTone = Tone.Good });
            List<int> counts = HireCounts(free, enough);
            foreach (int k in counts)
            {
                int count = k;
                var line = new LineVm(s.Plural("people.hireN", count),
                    s.Get("people.carePreview", "from", now, "to", PeopleWords.CareWith(ctx, defs.Pool.HoursPerDay.MulRatio(count, 1))), "hire", count)
                    { Icon = count % 2 == 1 ? "person_labourer_m" : "person_labourer_f" };
                if (count == enough) { line.Note = s.Get("hire.enough"); line.NoteTone = Tone.Good; }
                line.Action = ActionVm.Checked(ctx, "hire:" + count, s.Get("action.hire"), ctx.Fmt.Coins(PeopleRules.LabourCost(sim, count, until)), ActionKind.Primary,
                    at => new HireLabourers(at, count));
                vm.Lines.Add(line);
            }
            if (enough > 0 && counts.Contains(enough) && free > enough) vm.Lines.Add(new LineVm(s.Get("hire.moreAddNothing"), null));
            return vm;
        }

        private static readonly int[] HireSteps = { 1, 2, 3, 4, 5, 6, 8, 10, 15, 20 };

        /// <summary>
        /// The numbers offered (US-343, Preview 75): at most ten, up to 20, ending at the number that gives the fields full care; one when they need nobody
        /// (labourers also bring in ripe fields). Never more than are free.
        /// </summary>
        public static List<int> HireCounts(int free, int enough)
        {
            var counts = new List<int>();
            int last = System.Math.Min(free, System.Math.Max(1, enough));
            foreach (int k in HireSteps) if (k < last) counts.Add(k);
            if (last > 0 && last <= HireSteps[HireSteps.Length - 1]) counts.Add(last);
            return counts;
        }

        private static string HandIcon(ViewContext ctx, PersonName name) { return PeopleWords.Female(ctx, name) ? "person_hand_f" : "person_hand_m"; }

        private static ActionVm Picture(ActionVm a, string icon)
        {
            a.Icon = icon;
            return a;
        }
    }

    /// <summary>One hand (spec 006 §7, ADR 0039 §8): skill, work, traits, contract, orders; Renew or Let go.</summary>
    /// <summary>
    /// A worker's output and training (spec 015 §7) on the hand's card and a business's: output in words and stars with its Why?
    /// (skill, motivation, tiredness), or away on a course; Send on a course on the row.
    /// </summary>
    public static class StaffView
    {
        /// <summary>
        /// Time until someone away (a course, sick leave) is back: the sim brings them back at the first hourly pass at or after
        /// <paramref name="until"/>, so count to that hour, never below zero.
        /// </summary>
        public static long BackIn(ViewContext ctx, long until)
        {
            const long Hour = 3600;
            return System.Math.Max(0, (until + Hour - 1) / Hour * Hour - ctx.Now);
        }

        /// <summary>The output row for a farm hand (place 0) or a business's worker (place = the business's id).</summary>
        public static LineVm Output(ViewContext ctx, long place, IStaff w)
        {
            var s = ctx.Strings;
            string why = place == 0 ? "staffOutput" : "staffOutputAt";
            long whyId = place == 0 ? w.Id : place;
            LineVm line;
            if (w.CourseUntil != 0)
                line = new LineVm(s.Get("staff.output"), s.Get("staff.onCourse", "time", ctx.Fmt.Duration(StaffView.BackIn(ctx, w.CourseUntil))), why, whyId);
            else if (w.Hr.SickUntil != 0)
                line = new LineVm(s.Get("staff.output"), s.Get("staff.sick", "time", ctx.Fmt.Duration(StaffView.BackIn(ctx, w.Hr.SickUntil))), why, whyId);
            else
            {
                int band = Band(ctx, WorkRules.RelativeOutput(ctx.Sim, w));
                line = new LineVm(s.Get("staff.output"), s.Get("staff.output." + band), why, whyId) { Stars = new StarsVm(band + 1, 0) };
            }
            long id = w.Id;
            var work = ctx.Sim.Config.Game.People.Work;
            line.Action = ActionVm.Checked(ctx, "course", s.Get("staff.course"), s.Get("staff.courseDetail", "cost", ctx.Fmt.Coins(WorkRules.CourseCost(ctx.Sim)),
                "gain", ctx.Fmt.Integer(work.CourseGain), "days", s.Plural("why.days", work.CourseDays)), ActionKind.Secondary, at => new SendOnCourse(at, place, id));
            return line;
        }

        /// <summary>Employer reputation in words and its score: "Fair (52)" (spec 015 §3.8).</summary>
        public static string Reputation(ViewContext ctx)
        {
            int r = ctx.Sim.State.People.Reputation;
            var d = ctx.Sim.Config.Game.People.Reputation;
            return ctx.Strings.Get(r >= d.High ? "reputation.good" : r <= d.Low ? "reputation.poor" : "reputation.fair", "score", ctx.Fmt.Integer(r));
        }

        /// <summary>0 "Barely working" to 4 "Works very well": output against a typical worker's by ui.json's bands.</summary>
        public static int Band(ViewContext ctx, Fixed relative)
        {
            long pct = (relative * Fixed.FromInt(100)).RoundToLong();
            int i = 0;
            while (i < 4 && pct >= ctx.Ui.OutputBands[i]) i++;
            return i;
        }

        /// <summary>A hand's long days (spec 015 §3.4): their day and its overtime, with Start or Stop.</summary>
        public static LineVm LongDays(ViewContext ctx, Hand h)
        {
            var s = ctx.Strings;
            var p = ctx.Sim.Config.Game.People;
            long id = h.Id, pay = WorkRules.OvertimeDay(ctx.Sim, h);
            int normal = (int)p.Hand.HoursPerDay.RoundToLong();
            var line = new LineVm(s.Get("staff.longDays"), h.LongDays && WorkRules.Away(h) ? s.Get("staff.longDaysPaused")
                : h.LongDays ? s.Get("staff.longDaysOn", "hours", ctx.Fmt.Integer(normal + p.Work.LongDayHours), "amount", ctx.Fmt.Coins(pay))
                : s.Get("staff.longDaysOff", "hours", ctx.Fmt.Integer(normal)), "staffLongDays", h.Id);
            line.Action = h.LongDays
                ? ActionVm.Checked(ctx, "longDaysOff", s.Get("action.stop"), null, ActionKind.Secondary, at => new SetLongDays(at, id, false))
                : ActionVm.Checked(ctx, "longDaysOn", s.Get("action.start"), s.Get("staff.aDay", "amount", ctx.Fmt.Coins(pay)), ActionKind.Secondary, at => new SetLongDays(at, id, true));
            return line;
        }
    }

    public static class HandSheet
    {
        /// <summary>"41 of 100 · grows 3 a season · the next star at 50, in 3 seasons": where the skill is, how fast it grows, when a star comes.</summary>
        internal static string SkillGrowth(ViewContext ctx, Hand h)
        {
            Simulation sim = ctx.Sim;
            PeopleDefs p = sim.Config.Game.People;
            var s = ctx.Strings;
            int per = ctx.Ui.SkillStarPoints;
            long skill = h.Skill.RoundToLong();
            int solid = (int)System.Math.Min(5, (skill + per / 2) / per);
            Fixed gain = p.Hand.SkillGainPerSeason * p.Traits[h.Trait1].SkillGainFactor * p.Traits[h.Trait2].SkillGainFactor;
            string rate = gain == Fixed.FromInt((int)gain.RoundToLong()) ? ctx.Fmt.Integer(gain.RoundToLong()) : ctx.Fmt.Decimal1(gain);
            if (solid >= 5 || gain.Raw <= 0) return s.Get("hand.skillTop", "skill", ctx.Fmt.Integer(skill), "rate", rate);
            int next = (solid + 1) * per - per / 2;
            Fixed diff = Fixed.FromInt(next) - h.Skill;
            long seasons = diff.Raw <= 0 ? 1 : (diff.Raw + gain.Raw - 1) / gain.Raw;
            return s.Get("hand.skillGrowth", "skill", ctx.Fmt.Integer(skill), "rate", rate, "next", ctx.Fmt.Integer(next),
                "when", seasons <= 1 ? s.Get("hand.skillIn1") : s.Get("hand.skillInN", "n", ctx.Fmt.Integer(seasons)));
        }

        public static SheetVm Build(ViewContext ctx, long handId)
        {
            Simulation sim = ctx.Sim;
            Hand h = sim.State.People.Hand(handId);
            if (h == null) return new SheetVm { Icon = "people", Title = ctx.Reject(RejectReason.NoHand) };
            int skill = (int)h.Skill.RoundToLong();
            var vm = new SheetVm
            {
                Icon = PeopleWords.Female(ctx, h.Name) ? "person_hand_f" : "person_hand_m", Title = PeopleWords.Name(ctx, h.Name),
                Subtitle = ctx.Strings.Get("hand.subtitle", "time", ctx.Fmt.Duration(ctx.Now - h.HiredAt)),
            };
            vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.skill"), PeopleWords.Band(ctx, skill), "hand.skill", h.Id) { Stars = PeopleWords.Stars(ctx, skill, skill), Note = SkillGrowth(ctx, h) });
            vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.work"), PeopleWords.Work(ctx, h), "hand.hours", h.Id) { Note = PeopleWords.Resting(ctx) ?? ctx.Strings.Get("hand.workNote", "hours", ctx.Fmt.Decimal1(PeopleRules.FieldHoursOf(sim, h))) });
            if (Sim.Core.Equipment.EquipmentRules.On(sim))
                foreach (Sim.Core.Equipment.Machine m in sim.State.Equipment.Machines)
                {
                    if (m.Operator != Sim.Core.Equipment.OperatorKind.Hand || m.OperatorId != h.Id) continue;
                    Sim.Core.Definitions.MachineDef d = Sim.Core.Equipment.EquipmentRules.Defs(sim).Machines[m.Kind];
                    vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.machine"), ctx.Strings.Get("hand.machineValue", "machine", OperatorSheet.MachineName(ctx, d),
                            "hours", WhyView.Hours(ctx, Sim.Core.Equipment.OperatorRules.Hours(sim, m, Sim.Core.Equipment.EquipmentRules.Cover(sim)))), "operatorHours", m.Id)
                        { Action = ActionVm.Open("operator:" + m.Kind, ctx.Strings.Get("operator.change"), OperatorSheet.Request(m.Kind, "change")) });
                }
            if (h.Contract == ContractState.Active)
            {
                vm.Lines.Add(StaffView.Output(ctx, 0, h));
                vm.Lines.Add(StaffView.LongDays(ctx, h));
            }
            // Care is one pool for the whole farm: their hours join everyone's (owner finding, 2026-11-14).
            vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.care"), ctx.Rating(sim.State.Farm.CareRatio), "care") { Note = ctx.Strings.Get("hand.careNote") + " " + PeopleWords.CareNote(ctx) });
            // Where he lives and with whom (spec 014 §7): his hut alone, sending half his wage home, or his family's house.
            Citizen me = sim.State.Citizens?.OfHand(h.Id);
            Household home = me == null ? null : sim.State.Citizens.Household(me.HouseholdId);
            if (home != null)
                vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.home"), TownWords.Home(ctx, home.HomeId) + " · " + TownWords.LivesWith(ctx, home), "hand.home", h.Id)
                    { Opens = new SheetRequest(home.Members.Count == 1 ? "Citizen" : "Household", home.Members.Count == 1 ? me.Id : home.Id) });
            // The family house as part of the pay, once a house (spec 014 §3.6, ADR 0083 §2).
            Hand housed = home == null ? null : MigrationRules.HousedBy(sim, home);
            if (housed != null)
            {
                long rent = LeaseRules.MarketRentFor(sim, home);
                string value = housed != h ? ctx.Strings.Get("hand.housingOther", "name", PeopleWords.First(ctx, housed.Name))
                    : ctx.Strings.Get(h.HousingInKind > 0 ? "hand.housingInPay" : "hand.housingNext", "house", ctx.Fmt.Coins(h.HousingInKind > 0 ? h.HousingInKind : rent));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.housing"), value, "hand.wage", h.Id));
            }
            foreach (int t in new[] { h.Trait1, h.Trait2 })
                vm.Lines.Add(new LineVm(PeopleWords.Trait(ctx, t), ctx.Strings.Get(sim.Config.Game.People.Traits[t].NameKey + ".why")));
            if (h.Contract == ContractState.Active)
            {
                long left = Sim.Core.Finance.Accrual.RefundIfClosed(sim, h.PrepaymentId);
                var contract = new LineVm(ctx.Strings.Get("hand.contract"), ctx.Strings.Get("hand.contractPaid", "wage", ctx.Fmt.Coins(h.Wage)), "hand.wage", h.Id);
                if (HrRules.Leaves(sim, h)) { contract.Note = ctx.Strings.Get("staff.leaving"); contract.NoteTone = Tone.Warn; }
                vm.Lines.Add(contract);
                vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.prepaid"), ctx.Fmt.Coins(left), "hand.prepaid", h.Id));
            }
            else
            {
                long grace = sim.Config.Game.People.Hand.LapseGraceDays * ClockDef.SecondsPerDay - h.LapsedLiveSeconds;
                vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.contract"), ctx.Strings.Get("hand.contractUnpaid", "time", ctx.Fmt.Duration(grace), "wage", ctx.Fmt.Coins(h.Wage)), "hand.lapse", h.Id));
            }

            int max = sim.Config.Game.People.Hand.MaxOrders, count = sim.State.People.Orders.FindAll(x => x.HandId == h.Id).Count;
            vm.Lines.Add(LineVm.Header(ctx.Strings.Get("hand.ordersN", "n", ctx.Fmt.Integer(count), "max", ctx.Fmt.Integer(max))));
            bool any = false;
            foreach (StandingOrder o in sim.State.People.Orders)
            {
                if (o.HandId != h.Id) continue;
                any = true;
                StandingOrder order = o;
                PeopleWords.OrderWhy(o, sim, h.Id, out string whyKey, out long whyId);
                var line = new LineVm(PeopleWords.Target(ctx, o.Kind, o.Target), PeopleWords.OrderLines(ctx, o), whyKey, whyId);
                line.Action = ActionVm.Checked(ctx, "clear:" + o.Kind + ":" + o.Target, ctx.Strings.Get("action.remove"), null, ActionKind.Secondary,
                    at => new ClearStandingOrder(at, h.Id, order.Kind, order.Target));
                vm.Lines.Add(line);
            }
            if (!any) vm.Lines.Add(new LineVm(ctx.Strings.Get("hand.noOrders"), ctx.Strings.Get("hand.noOrdersHint")));
            if (h.Contract == ContractState.Active)
            {
                // The one way in from a hand: a list of fields (the map's field sheet still works too).
                var give = new LineVm(ctx.Strings.Get("hand.giveOrder"), ctx.Strings.Get("hand.giveOrderNote", "name", PeopleWords.First(ctx, h.Name)));
                bool room = count < max;
                give.Action = new ActionVm("giveOrder", ctx.Strings.Get("action.giveOrderHere"), room ? ctx.Strings.Get("hand.giveOrderLeft", "n", ctx.Fmt.Integer(max - count)) : null,
                    ActionKind.Primary, room, room ? null : ctx.Strings.Get("order.who.full", "max", ctx.Fmt.Integer(max)), null, new SheetRequest(OrderSheet.FieldsSheet, h.Id));
                vm.Lines.Add(give);
            }
            if (Sim.Core.Livestock.LivestockRules.Shed(sim) != null && sim.State.People.OrderFor(OrderTargetKind.Animals, 0) == null)
            {
                var shed = new LineVm(ctx.Strings.Get("order.shed"), ctx.Strings.Get("order.lookAfterOffer"));
                shed.Action = ActionVm.Checked(ctx, "animalsOrder", ctx.Strings.Get("action.giveOrder"), null, ActionKind.Secondary,
                    at => new SetStandingOrder(at, handId, OrderSpec.LookAfterAnimals(3)));
                vm.Lines.Add(shed);
            }

            if (h.Contract == ContractState.Lapsed)
                vm.Actions.Add(ActionVm.Checked(ctx, "renew", ctx.Strings.Get("action.renew"), ctx.Fmt.Coins(h.Wage), ActionKind.Primary, at => new RenewContract(at, handId)));
            long refund = h.PrepaymentId == 0 ? 0 : Sim.Core.Finance.Accrual.RefundIfClosed(sim, h.PrepaymentId);
            long severance = h.SeasonsWorked == 0 ? 0 : System.Math.Min(refund, Sim.Core.Finance.Money.MulRate(h.Wage, sim.Config.Game.People.Hand.SeveranceShare));
            ActionVm letGo = ActionVm.Checked(ctx, "letGo", ctx.Strings.Get("action.letGo"),
                ctx.Strings.Get("hand.letGoDetail", "refund", ctx.Fmt.Coins(refund - severance)), ActionKind.Danger, at => new DismissHand(at, handId));
            letGo.Confirm = new ConfirmVm(ctx.Strings.Get("hand.letGoQ", "name", PeopleWords.First(ctx, h.Name)), ctx.Strings.Get("action.letGo"),
                ctx.Strings.Get("hand.keep"), at => new Command[] { new DismissHand(at, handId) }, noSends: false) { YesIsDanger = true };
            vm.Actions.Add(letGo);
            return vm;
        }
    }

    /// <summary>
    /// Giving a hand an order from the map (ADR 0039 §8): a field's crop first, on the sow sheet (<see cref="Crops"/>, ADR 0059 §3),
    /// then how long, then how to sell. Arg carries the steps chosen so far: "radish+compost|once|26" (the crop, or "auto" for the
    /// hand's choice, then the fertiliser), or "+compost" while the fertiliser is chosen. Trees go straight to selling (Arg "tree").
    /// </summary>
    public static class OrderSheet
    {
        /// <summary>
        /// The hand an order is for travels at the front of Arg: "@12;radish+compost|once". Without it the field's own hand (or the only
        /// hand) takes it, so a single hand never meets the tag. Owner finding, 2026-11-14: with a second hand no order could reach them.
        /// </summary>
        public static string Tag(long handId, string arg)
        {
            return "@" + handId.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";" + (arg ?? "");
        }

        /// <summary>The steps of Arg without the hand's tag; <paramref name="hand"/> is 0 when there is none.</summary>
        public static string Untag(string arg, out long hand)
        {
            hand = 0;
            if (arg == null || arg.Length < 3 || arg[0] != '@') return arg;
            int end = arg.IndexOf(';');
            if (end < 2 || !long.TryParse(arg.Substring(1, end - 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out hand)) return arg;
            return arg.Substring(end + 1);
        }

        public static long HandIn(string arg) { Untag(arg, out long hand); return hand; }

        /// <summary>A tree's order carries "tree" in its steps; everything else is a field's.</summary>
        public static OrderTargetKind KindOf(string arg)
        {
            string steps = Untag(arg, out _);
            return steps != null && steps.StartsWith("tree", System.StringComparison.Ordinal) ? OrderTargetKind.Tree : OrderTargetKind.Field;
        }

        /// <summary>A request for the order steps, for this hand; the tag only when the target would not go to him anyway.</summary>
        private static SheetRequest Req(Simulation sim, Hand h, long target, string steps)
        {
            bool implied = ReferenceEquals(PeopleWords.OrderHand(sim, KindOf(steps), target), h);
            return new SheetRequest("Order", target, implied ? steps : Tag(h.Id, steps));
        }

        /// <summary>The crop step: a field order with no crop chosen yet (shown by <see cref="Crops"/>).</summary>
        public static bool IsCropStep(OrderTargetKind kind, string arg)
        {
            return kind == OrderTargetKind.Field && Head(Untag(arg, out _)).Split('+')[0].Length == 0;
        }

        private static string Head(string arg) { return string.IsNullOrEmpty(arg) ? "" : arg.Split('|')[0]; }

        /// <summary>The fertiliser in Arg's first step ("radish+compost"), "none" when there's none.</summary>
        private static string FertiliserOf(string arg)
        {
            string[] head = Head(arg).Split('+');
            return head.Length > 1 && head[1].Length > 0 ? head[1] : "none";
        }

        /// <summary>
        /// The crop step (ADR 0059 §3): the player's sow sheet for this field, with the fertiliser choice and every crop's figures,
        /// "Let him choose" (with his pick now) first, and Choose on each crop, in season or not (out of season he sows his best
        /// pick in between, ADR 0048).
        /// </summary>
        public static SowSheetVm Crops(ViewContext ctx, long target, string arg)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            var s = ctx.Strings;
            arg = Untag(arg, out long chosen);
            // A changed order starts from its own fertiliser until another is tapped.
            StandingOrder existing = sim.State.People?.OrderFor(OrderTargetKind.Field, target);
            string fert = existing != null && Head(arg).IndexOf('+') < 0 ? defs.Farm.Fertilisers[existing.Fertiliser].Id : FertiliserOf(arg);
            SowSheetVm vm = SowSheet.Build(ctx, (int)target, fert);
            Hand h = PeopleWords.OrderHand(sim, OrderTargetKind.Field, target, chosen);
            if (h == null)
            {
                vm.Title = s.Get("order.noHand");
                vm.Rows.Clear();
                vm.Fertilisers.Clear();
                return vm;
            }
            string name = PeopleWords.First(ctx, h.Name);
            vm.Title = s.Get("order.title", "name", name, "place", PeopleWords.Target(ctx, OrderTargetKind.Field, target));
            vm.FreeHoursText = null; // the hand's work, not the player's
            vm.FertiliserHeading = s.Get("order.fertiliserHeading", "name", name);
            if (existing != null) vm.Lines.Add(new LineVm(s.Get("order.current"), PeopleWords.Order(ctx, existing)));
            // The hand's choice (ADR 0048 §1): the in-season crop that pays best on this field with this fertiliser, every time he sows.
            int best = FarmRules.BestCrop(sim, sim.State.Land.Tiles[(int)target], defs.Farm.Fertilisers[defs.Farm.IndexOfFertiliser(fert)]);
            var choice = new LineVm(s.Get("order.handChooses", "name", name),
                best < 0 ? s.Get("order.handChoosesWhy") : s.Get("order.handChoosesNow", "crop", s.Get(defs.Farm.Crops[best].NameKey)));
            choice.Action = ActionVm.Open("crop:" + OrderSpec.HandChooses, s.Get("action.choose"), Req(sim, h, target, OrderSpec.HandChooses + "+" + fert));
            vm.Lines.Add(choice);
            // For your vegetable stall (spec 030 §3.6, US-269): a row for each open stall, with the vegetable he would sow for it now.
            foreach (Sim.Core.Business.Business stall in Sim.Core.Business.StallOrderRules.OpenStalls(sim))
            {
                int forStall = Sim.Core.Business.StallOrderRules.Pick(sim, (int)target, defs.Farm.IndexOfFertiliser(fert), stall, out bool needless);
                var row = new LineVm(PeopleWords.ForStall(ctx, stall),
                    needless ? s.Get("order.forStallNeedless", "name", name) : forStall < 0 ? s.Get("order.forStallNone", "name", name) : s.Get("order.forStallNow", "crop", s.Get(defs.Farm.Crops[forStall].NameKey)), "stallPick", stall.Id * 1000 + target);
                row.Action = ActionVm.Open("crop:" + OrderSpec.StallPrefix + stall.Id, s.Get("action.choose"), Req(sim, h, target, OrderSpec.StallPrefix + stall.Id + "+" + fert));
                vm.Lines.Add(row);
            }
            // Another season's crop, set now (ADR 0048: his best in-season pick till then), behind one row (spec 020 §3.6, G22).
            if (OtherSeasonCrops(ctx).Count > 0)
            {
                var other = new LineVm(s.Get("order.otherSeasons"), s.Get("order.otherSeasonsNote", "name", name));
                other.Action = ActionVm.Open("otherSeasons", s.Get("action.see"), new SheetRequest(OtherSheet, target, ReferenceEquals(PeopleWords.OrderHand(sim, OrderTargetKind.Field, target), h) ? "+" + fert : Tag(h.Id, "+" + fert)));
                vm.Lines.Add(other);
            }
            foreach (CropRowVm r in vm.Rows)
                r.Sow = ActionVm.Open("crop:" + r.CropId, s.Get("action.choose"), Req(sim, h, target, r.CropId + "+" + fert));
            vm.AllCrops = null; // the order's own Other seasons row instead
            if (existing != null)
            {
                long holder = existing.HandId;
                vm.Actions.Add(ActionVm.Checked(ctx, "clearOrder", s.Get("action.removeOrder"), null, ActionKind.Danger, at => new ClearStandingOrder(at, holder, OrderTargetKind.Field, target)));
            }
            return vm;
        }

        /// <summary>The sheet kind of a hand's Other seasons list.</summary>
        public const string OtherSheet = "OrderOther";

        /// <summary>
        /// Crops a hand can be ordered to keep that can't be sown this season (fodder only with cattle): soonest season first, then
        /// quickest, ties in content order.
        /// </summary>
        public static List<int> OtherSeasonCrops(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            FarmDefs farm = sim.Config.Game.Farm;
            int now = (int)Calendar.SeasonAt(ctx.Now, sim.Clock);
            var list = new List<int>();
            for (int i = 0; i < farm.Crops.Count; i++)
            {
                CropDef c = farm.Crops[i];
                if (c.SowSeasons[now] || !FarmRules.Opened(sim, c) || (c.Fodder && !Sim.Core.Livestock.LivestockRules.Unlocked(sim))) continue;
                list.Add(i);
            }
            int Wait(int i) { for (int k = 1; k < 4; k++) if (farm.Crops[i].SowSeasons[(now + k) % 4]) return k; return 4; }
            return System.Linq.Enumerable.ToList(System.Linq.Enumerable.ThenBy(System.Linq.Enumerable.OrderBy(list, Wait), i => farm.Crops[i].GrowthSeconds));
        }

        /// <summary>
        /// A hand's Other seasons list (spec 020 §3.6, G22): each crop with its seasons and growing time, and Choose, which goes on
        /// to the same order steps as a crop on the sow sheet. Arg: "+fertiliser".
        /// </summary>
        public static SheetVm Other(ViewContext ctx, long target, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "people" };
            arg = Untag(arg, out long chosen);
            Hand h = PeopleWords.OrderHand(sim, OrderTargetKind.Field, target, chosen);
            if (h == null)
            {
                vm.Title = s.Get("order.noHand");
                return vm;
            }
            string name = PeopleWords.First(ctx, h.Name), fert = FertiliserOf(arg);
            vm.Title = s.Get("order.otherTitle", "name", name);
            vm.Subtitle = s.Get("order.otherSubtitle", "name", name);
            FarmDefs farm = sim.Config.Game.Farm;
            foreach (int i in OtherSeasonCrops(ctx))
            {
                CropDef c = farm.Crops[i];
                var line = new LineVm(s.Get(c.NameKey), s.Get("order.otherLine", "seasons", FieldSheets.SeasonsText(ctx, c.SowSeasons), "time", ctx.Fmt.Duration(c.GrowthSeconds)),
                    CropCalendar.GrowsWhy, i) { Icon = c.Id };
                line.Action = ActionVm.Open("crop:" + c.Id, s.Get("action.choose"), Req(sim, h, target, c.Id + "+" + fert));
                vm.Lines.Add(line);
            }
            return vm;
        }

        public static SheetVm Build(ViewContext ctx, OrderTargetKind kind, long target, string arg)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            string tagged = arg;
            arg = Untag(arg, out long chosen);
            Hand h = PeopleWords.OrderHand(sim, kind, target, chosen);
            var vm = new SheetVm { Icon = "people" };
            if (h == null)
            {
                if (sim.State.People != null && sim.State.People.Hands.Count > 1) return Who(ctx, kind, target); // several hands: who first
                vm.Title = ctx.Strings.Get("order.noHand");
                return vm;
            }
            if (IsCropStep(kind, tagged)) throw new System.ArgumentException("a field's crop is chosen on OrderSheet.Crops");
            string name = PeopleWords.First(ctx, h.Name);
            vm.Title = ctx.Strings.Get("order.title", "name", name, "place", PeopleWords.Target(ctx, kind, target));
            StandingOrder existing = sim.State.People.OrderFor(kind, target);
            if (existing != null) vm.Subtitle = PeopleWords.Order(ctx, existing);

            // Arg: the steps chosen so far, "crop+fertiliser|once|26" (a tree: "tree|every|40"). Crop, then how long, then how to sell.
            string[] parts = arg.Split('|');
            string head = kind == OrderTargetKind.Field ? parts[0] : "tree";
            string crop = kind == OrderTargetKind.Field ? head.Split('+')[0] : null;
            string fert = FertiliserOf(arg);
            bool stall = crop != null && crop.StartsWith(OrderSpec.StallPrefix, System.StringComparison.Ordinal);
            bool auto = crop == OrderSpec.HandChooses || stall;
            Sim.Core.Business.Business forStall = stall && long.TryParse(crop.Substring(OrderSpec.StallPrefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long stallId)
                ? Sim.Core.Business.StallOrderRules.OpenStall(sim, sim.State.Businesses?.Find(stallId)) : null;
            if (crop != null) vm.Subtitle = (stall ? (forStall == null ? ctx.Strings.Get("order.forStall") : PeopleWords.ForStall(ctx, forStall))
                : auto ? ctx.Strings.Get("order.handChooses", "name", name)
                : ctx.Strings.Get("order.keep", "crop", ctx.Strings.Get(defs.Farm.Crops[defs.Farm.IndexOfCrop(crop)].NameKey))) + PeopleWords.With(ctx, fert);
            if (parts.Length < 2)
            {
                // How long: this season only (the order clears after its harvest) or every season (a standing order).
                foreach (string how in new[] { "once", "every" })
                {
                    var line = new LineVm(ctx.Strings.Get("order." + how), ctx.Strings.Get("order." + how + "Why"));
                    line.Action = ActionVm.Open("how:" + how, ctx.Strings.Get("action.choose"), Req(sim, h, target, head + "|" + how));
                    vm.Lines.Add(line);
                }
                AddClear(ctx, vm, h, existing, kind, target);
                return vm;
            }
            bool once = parts[1] == "once";
            Fixed? min = parts.Length > 2 ? Fixed.FromInt(int.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture)) : (Fixed?)null;
            vm.Subtitle = (vm.Subtitle == null ? "" : vm.Subtitle + " · ") + ctx.Strings.Get(once ? "order.once" : "order.every");

            // The minimum price is for the order's crop; the hand's choice changes with the season, so it has none.
            int good = kind == OrderTargetKind.Field ? auto ? -1 : defs.Farm.Crops[defs.Farm.IndexOfCrop(crop)].OutputGood
                : sim.State.Farm.TreeIn(target) == null ? -1 : defs.Farm.Trees[sim.State.Farm.TreeIn(target).Def].FruitGood;
            long today = good < 0 ? 1 : System.Math.Max(1, sim.State.Market.MarketPrice(good).FloorToLong()); // never above today's price, so the offer can sell
            long minimum = min.HasValue ? min.Value.RoundToLong() : today;
            OrderSpec Spec(SellRule rule, long m)
            {
                OrderSpec spec = crop != null ? OrderSpec.KeepCrop((int)target, crop, SeedSource.Certified, fert, rule, Fixed.FromInt((int)m)) : OrderSpec.PickTree(target, rule, Fixed.FromInt((int)m));
                return once ? spec.ThisSeasonOnly() : spec;
            }

            if (crop != null && !auto && defs.Farm.Crops[defs.Farm.IndexOfCrop(crop)].Fodder)
            {
                // Fodder is cut for the animals every morning, never sold (spec 012 §3.8b): one way to set it.
                var keep = new LineVm(ctx.Strings.Get("order.fodderKeep"), ctx.Strings.Get("order.fodderKeepWhy"));
                keep.Action = ActionVm.Checked(ctx, "set:store", ctx.Strings.Get("action.setOrder"), null, ActionKind.Primary, at => new SetStandingOrder(at, h.Id, Spec(SellRule.Store, 0)));
                vm.Lines.Add(keep);
                AddClear(ctx, vm, h, existing, kind, target);
                return vm;
            }
            if (stall)
            {
                // For your vegetable stall: kept in your store, which the stall takes from at 6:00 (spec 030 §3.6); never sold to the trader.
                var keepForStall = new LineVm(ctx.Strings.Get("order.sellStore"), ctx.Strings.Get("order.sellStallWhy"));
                keepForStall.Action = ActionVm.Checked(ctx, "set:store", ctx.Strings.Get("action.setOrder"), null, ActionKind.Primary, at => new SetStandingOrder(at, h.Id, Spec(SellRule.Store, 0)));
                vm.Lines.Add(keepForStall);
                AddClear(ctx, vm, h, existing, kind, target);
                return vm;
            }
            var store = new LineVm(ctx.Strings.Get("order.sellStore"), ctx.Strings.Get("order.sellStoreWhy"));
            store.Action = ActionVm.Checked(ctx, "set:store", ctx.Strings.Get("action.setOrder"), null, ActionKind.Primary, at => new SetStandingOrder(at, h.Id, Spec(SellRule.Store, 0)));
            vm.Lines.Add(store);
            if (!auto)
            {
                var offer = new LineVm(ctx.Strings.Get("order.sellOffer", "min", ctx.Fmt.Integer(minimum)),
                    ctx.Strings.Get("order.sellOfferWhy", "today", ctx.Fmt.Integer(today)), "minPrice");
                offer.Action = ActionVm.Checked(ctx, "set:offer", ctx.Strings.Get("action.setOrder"), null, ActionKind.Primary, at => new SetStandingOrder(at, h.Id, Spec(SellRule.Offer, minimum)));
                vm.Lines.Add(offer);
                string prefix = head + "|" + parts[1] + "|";
                var lower = new LineVm(ctx.Strings.Get("order.lower"), ctx.Strings.Get("order.minNow", "min", ctx.Fmt.Integer(minimum)));
                lower.Action = new ActionVm("min:down", "−", null, ActionKind.Open, minimum > 1, minimum > 1 ? null : ctx.Reject(RejectReason.InvalidArgument), null,
                    Req(sim, h, target, prefix + (minimum - 1)));
                vm.Lines.Add(lower);
                var raise = new LineVm(ctx.Strings.Get("order.raise"), ctx.Strings.Get("order.minNow", "min", ctx.Fmt.Integer(minimum)));
                raise.Action = ActionVm.Open("min:up", "+", Req(sim, h, target, prefix + (minimum + 1)));
                vm.Lines.Add(raise);
            }
            var trader = new LineVm(ctx.Strings.Get("order.sellTrader"), ctx.Strings.Get("order.sellTraderWhy"));
            trader.Action = ActionVm.Checked(ctx, "set:trader", ctx.Strings.Get("action.setOrder"), null, ActionKind.Primary, at => new SetStandingOrder(at, h.Id, Spec(SellRule.Trader, 0)));
            vm.Lines.Add(trader);
            AddClear(ctx, vm, h, existing, kind, target);
            return vm;
        }

        /// <summary>The sheet kind of "Who looks after it?" (Id the target; Arg "tree" for a tree).</summary>
        public const string WhoSheet = "OrderWho";

        /// <summary>The sheet kind of a hand's "Give an order: which field?" (Id the hand).</summary>
        public const string FieldsSheet = "OrderFields";

        private static string OrdersOf(ViewContext ctx, Hand h)
        {
            PeopleDefs defs = ctx.Sim.Config.Game.People;
            int n = ctx.Sim.State.People.Orders.FindAll(o => o.HandId == h.Id).Count;
            return ctx.Strings.Get("order.ordersOf", "n", ctx.Fmt.Integer(n), "max", ctx.Fmt.Integer(defs.Hand.MaxOrders));
        }

        /// <summary>
        /// With two or more hands, a field or tree with no order asks who looks after it: each hand with their stars, how many orders they
        /// have and how much they tend; one with all their orders is greyed with the reason. Choose goes on to the crop step for that hand.
        /// </summary>
        public static SheetVm Who(ViewContext ctx, OrderTargetKind kind, long target)
        {
            Simulation sim = ctx.Sim;
            PeopleState p = sim.State.People;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "people", Title = s.Get("order.who.title", "place", PeopleWords.Target(ctx, kind, target)), Subtitle = s.Get("order.who.subtitle") };
            StandingOrder existing = p.OrderFor(kind, target);
            int max = sim.Config.Game.People.Hand.MaxOrders;
            foreach (Hand h in p.Hands)
            {
                if (h.Contract != ContractState.Active) continue;
                Hand hand = h;
                int skill = (int)h.Skill.RoundToLong();
                bool holds = existing != null && existing.HandId == h.Id;
                bool full = !holds && p.Orders.FindAll(o => o.HandId == hand.Id).Count >= max;
                var line = new LineVm(PeopleWords.Name(ctx, h.Name), holds ? s.Get("order.who.now") : null)
                {
                    Stars = PeopleWords.Stars(ctx, skill, skill), Icon = PeopleWords.Female(ctx, h.Name) ? "person_hand_f" : "person_hand_m",
                    Note = PeopleWords.Band(ctx, skill) + " · " + OrdersOf(ctx, h) + " · " + PeopleWords.Work(ctx, h),
                };
                SheetRequest next = Req(sim, h, target, kind == OrderTargetKind.Tree ? "tree" : null);
                line.Action = full ? new ActionVm("who:" + h.Id, s.Get("action.choose"), null, ActionKind.Open, false, s.Get("order.who.full", "max", ctx.Fmt.Integer(max)), null, next)
                    : ActionVm.Open("who:" + h.Id, s.Get("action.choose"), next);
                vm.Lines.Add(line);
            }
            return vm;
        }

        /// <summary>
        /// A hand's "Give an order": the farm's fields nobody looks after first (Choose), then those another hand has (Give to, which
        /// moves the order). Fields the hand already has are on his own sheet. Choose and Give to go on to the crop step for him.
        /// </summary>
        public static SheetVm Fields(ViewContext ctx, long handId)
        {
            Simulation sim = ctx.Sim;
            PeopleState p = sim.State.People;
            var s = ctx.Strings;
            Hand h = p.Hand(handId);
            if (h == null) return new SheetVm { Icon = "people", Title = s.Get("order.noHand") };
            string name = PeopleWords.First(ctx, h.Name);
            int max = sim.Config.Game.People.Hand.MaxOrders, mine = p.Orders.FindAll(o => o.HandId == h.Id).Count, left = max - mine;
            var vm = new SheetVm
            {
                Icon = PeopleWords.Female(ctx, h.Name) ? "person_hand_f" : "person_hand_m", Title = s.Get("order.fields.title", "name", name),
                Subtitle = left > 0 ? s.Get("order.fields.subtitle", "n", ctx.Fmt.Integer(left)) : s.Get("order.who.full", "max", ctx.Fmt.Integer(max)),
            };
            string full = left > 0 ? null : s.Get("order.who.full", "max", ctx.Fmt.Integer(max));
            var free = new List<LineVm>();
            var others = new List<LineVm>();
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (!LandRules.Tillable(t.Terrain) || !sim.State.Land.Parcels[t.ParcelId].Owned) continue;
                StandingOrder o = p.OrderFor(OrderTargetKind.Field, t.Id);
                if (o != null && o.HandId == h.Id) continue;
                Crop crop = sim.State.Farm.CropOn(t.Id);
                string state = crop == null ? (sim.State.Orchards != null && sim.State.Orchards.Orchards.Exists(x => x.TileId == t.Id) ? s.Get("order.fields.orchard") : s.Get("order.fields.empty"))
                    : s.Get(crop.State == CropState.Ready ? "order.fields.ready" : "order.fields.growing", "crop", s.Get(sim.Config.Game.Farm.Crops[crop.Def].NameKey),
                        "time", crop.State == CropState.Ready ? "" : ctx.Fmt.Duration(crop.ReadyAt - ctx.Now));
                string icon = crop == null ? null : sim.Config.Game.Farm.Crops[crop.Def].Id;
                SheetRequest next = Req(sim, h, t.Id, null);
                if (o == null)
                {
                    var line = new LineVm(PeopleWords.Field(ctx, t.Id), state + " · " + s.Get("order.fields.nobody")) { Icon = icon };
                    line.Action = full != null ? new ActionVm("field:" + t.Id, s.Get("action.choose"), null, ActionKind.Open, false, full, null, next) : ActionVm.Open("field:" + t.Id, s.Get("action.choose"), next);
                    free.Add(line);
                }
                else
                {
                    Hand other = p.Hand(o.HandId);
                    string otherName = other == null ? "" : PeopleWords.First(ctx, other.Name);
                    var line = new LineVm(PeopleWords.Field(ctx, t.Id), otherName + ": " + PeopleWords.Order(ctx, o)) { Icon = icon };
                    string label = s.Get("order.fields.take", "name", name);
                    string detail = s.Get("order.fields.stops", "name", otherName);
                    line.Action = full != null ? new ActionVm("take:" + t.Id, label, detail, ActionKind.Open, false, full, null, next) : ActionVm.Open("take:" + t.Id, label, next, detail);
                    others.Add(line);
                }
            }
            vm.Lines.AddRange(free);
            if (others.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("order.fields.others")));
                vm.Lines.AddRange(others);
            }
            if (free.Count + others.Count == 0) vm.Lines.Add(new LineVm(s.Get("order.fields.none"), s.Get("order.fields.noneHint")));
            return vm;
        }

        private static void AddClear(ViewContext ctx, SheetVm vm, Hand h, StandingOrder existing, OrderTargetKind kind, long target)
        {
            if (existing == null) return;
            long holder = existing.HandId;
            vm.Actions.Add(ActionVm.Checked(ctx, "clearOrder", ctx.Strings.Get("action.removeOrder"), null, ActionKind.Danger, at => new ClearStandingOrder(at, holder, kind, target)));
        }
    }

    /// <summary>Where a hand's hut can go (ADR 0039 §2): each inherited farm acre, green or red with the reason.</summary>
    public sealed class HutPlaceVm
    {
        public int TileId { get; internal set; }
        public bool Allowed { get; internal set; }
        public string Reason { get; internal set; }
    }

    public static class HutPlacement
    {
        public static List<HutPlaceVm> Places(ViewContext ctx)
        {
            var list = new List<HutPlaceVm>();
            Simulation sim = ctx.Sim;
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (t.Terrain != Terrain.Quarters || !sim.State.Land.Parcels[t.ParcelId].Protected) continue;
                CommandResult r = sim.Preview(new BuildHandHut(ctx.Now, t.Id));
                list.Add(new HutPlaceVm { TileId = t.Id, Allowed = r.Accepted, Reason = r.Accepted ? null : ctx.Reject(r.Reason) });
            }
            return list;
        }

        /// <summary>Why a hut can't go on any tile (the ghost over a tile that isn't in <see cref="Places"/>).</summary>
        public static string ReasonFor(ViewContext ctx, int tileId)
        {
            CommandResult r = ctx.Sim.Preview(new BuildHandHut(ctx.Now, tileId));
            return r.Accepted ? null : ctx.Reject(r.Reason);
        }

        /// <summary>The Confirm card's button: build here, with the cost.</summary>
        public static ActionVm Confirm(ViewContext ctx, int tileId)
        {
            long cost = MarketRules.Indexed(ctx.Sim, ctx.Sim.Config.Game.Buildings[ctx.Sim.Config.Game.People.HandHut].Value);
            return ActionVm.Checked(ctx, "buildHere", ctx.Strings.Get("action.buildHere"), ctx.Fmt.Coins(cost), ActionKind.Primary, at => new BuildHandHut(at, tileId));
        }
    }

    /// <summary>The people part of While you were away (US-182, spec 006 AC-21): what each hand did, day labour, contracts.</summary>
    public sealed class AwayVm
    {
        public string Title { get; internal set; }
        public string Subtitle { get; internal set; }
        public List<LineVm> Lines { get; } = new List<LineVm>();

        /// <summary>Totals over the events, for tests and the card's footer: sales by the hands' orders and inputs they bought.</summary>
        public long OrderSales { get; internal set; }
        public long OrderInputs { get; internal set; }
        public long DayLabourPaid { get; internal set; }
    }

    public static class AwayView
    {
        /// <summary>Builds the card from an away advance's events (the sim's LastAwayReport), or null when no people events happened.</summary>
        public static AwayVm People(ViewContext ctx, IReadOnlyList<SimEvent> events)
        {
            Simulation sim = ctx.Sim;
            if (sim.State.People == null) return null;
            var vm = new AwayVm { Title = ctx.Strings.Get("away.title") };
            var hands = new List<long>();
            long away = 0;
            foreach (SimEvent e in events)
            {
                if (e is AwayAdvanceCompleted done) away = done.AppliedSeconds;
                if (e is OrderExecuted o && !hands.Contains(o.HandId)) hands.Add(o.HandId);
            }
            vm.Subtitle = ctx.Strings.Get("away.subtitle", "time", ctx.Fmt.Duration(away));
            foreach (long id in hands)
            {
                Hand h = sim.State.People.Hand(id);
                string name = h == null ? ctx.Strings.Get("away.formerHand") : PeopleWords.Name(ctx, h.Name);
                int sowings = 0, picks = 0;
                var fields = new HashSet<long>(); // a harvest taken in parts counts once
                long grams = 0, sales = 0, inputs = 0;
                foreach (SimEvent e in events)
                {
                    if (!(e is OrderExecuted o) || o.HandId != id) continue;
                    if (o.Action == OrderAction.Sowed) { sowings++; inputs -= o.Amount; }
                    else
                    {
                        if (o.Action == OrderAction.Picked) picks++; else fields.Add(o.Target);
                        grams += o.Quantity;
                        sales += o.Amount;
                    }
                }
                vm.OrderSales += sales;
                vm.OrderInputs += inputs;
                if (fields.Count + picks > 0)
                    vm.Lines.Add(new LineVm(name, ctx.Strings.Plural("away.collected", fields.Count + picks, "qty", ctx.Fmt.Kg(grams))));
                if (sales > 0) vm.Lines.Add(new LineVm(name, ctx.Strings.Get("away.sold", "amount", ctx.Fmt.Coins(sales))));
                if (sowings > 0) vm.Lines.Add(new LineVm(name, ctx.Strings.Plural("away.sowed", sowings, "cost", ctx.Fmt.Coins(inputs))));
            }
            List<StandingHarvest> standing = StandingHarvest.All(ctx);
            var waits = new List<string>();
            foreach (SimEvent e in events)
            {
                if (e is OrderWaiting w && !(w.Reason == OrderWait.StoreFull && standing.Exists(x => x.Tile == w.Target))) // a standing field says so already
                {
                    string text = ctx.Strings.Get("away.waiting", "place", PeopleWords.Target(ctx, w.Kind, w.Target), "reason", ctx.Strings.Get("order.wait." + w.Reason));
                    if (!waits.Contains(text)) waits.Add(text);
                }
                if (e is DayLabourPaid d) vm.DayLabourPaid += d.Amount;
                if (e is ContractRenewed r) vm.Lines.Add(new LineVm(HandName(ctx, r.HandId), ctx.Strings.Get("away.renewed", "amount", ctx.Fmt.Coins(r.Paid))));
                if (e is ContractLapsed l) vm.Lines.Add(new LineVm(HandName(ctx, l.HandId), ctx.Strings.Get("away.lapsed", "amount", ctx.Fmt.Coins(l.Needed))));
                if (e is HandLeft) vm.Lines.Add(new LineVm(ctx.Strings.Get("away.formerHand"), ctx.Strings.Get("away.left")));
                if (e is CourseFinished cf)
                    vm.Lines.Add(new LineVm(StaffName(ctx, cf.Place, cf.WorkerId), ctx.Strings.Get("away.course", "skill", PeopleWords.Band(ctx, (int)cf.Skill.RoundToLong()))));
                if (e is LongDaysStopped ls) vm.Lines.Add(new LineVm(StaffName(ctx, ls.Place, ls.WorkerId), ctx.Strings.Get("away.longDaysStopped")));
            }
            foreach (StandingHarvest st in standing)
                vm.Lines.Add(new LineVm(ctx.Strings.Get("away.standing"), ctx.Strings.Get("away.standingText", "qty", ctx.Fmt.Kg(st.Grams), "crop", st.Crop, "field", st.Field)));
            foreach (string w in waits) vm.Lines.Add(new LineVm(ctx.Strings.Get("away.order"), w));
            if (vm.DayLabourPaid > 0) vm.Lines.Add(new LineVm(ctx.Strings.Get("away.dayLabour"), ctx.Fmt.Coins(vm.DayLabourPaid)));
            if (vm.Lines.Count > ctx.Ui.AwayRowsMax) vm.Lines.RemoveRange(ctx.Ui.AwayRowsMax, vm.Lines.Count - ctx.Ui.AwayRowsMax);
            return vm.Lines.Count == 0 ? null : vm;
        }

        private static string StaffName(ViewContext ctx, long place, long id)
        {
            if (place == 0) return HandName(ctx, id);
            Worker w = ctx.Sim.State.People.StaffAt(place);
            return w == null || w.Id != id ? ctx.Strings.Get("away.formerWorker") : TownWords.Name(ctx, w.CitizenId, w.Name);
        }

        private static string HandName(ViewContext ctx, long handId)
        {
            Hand h = ctx.Sim.State.People.Hand(handId);
            return h == null ? ctx.Strings.Get("away.formerHand") : PeopleWords.Name(ctx, h.Name);
        }
    }
}
