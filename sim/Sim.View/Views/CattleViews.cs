using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Livestock;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.View.Views
{
    /// <summary>
    /// The cattle acre's sheet (spec 012 §7, ADR 0064): before the Hamlet, when it opens; then Build the shed; while it's built,
    /// when it's ready; then the shed sheet: milk today, a row per animal (her card behind it), buy buttons, every feed with its
    /// stock and Fill, the green split and buying from neighbours, the compost pit and the work. A Why? on every number.
    /// </summary>
    public static class ShedSheet
    {
        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LivestockState st = sim.State.Livestock;
            LivestockDefs defs = LivestockRules.Defs(sim);
            if (st == null || defs == null || !LivestockRules.Unlocked(sim))
            {
                var locked = new SheetVm { Icon = "hut", Title = s.Get("cattleAcre.title"), Subtitle = s.Get("cattleAcre.locked") };
                if (defs != null) locked.Lines.Add(CompostRow(ctx, defs));
                return locked;
            }
            BuildingDef shedDef = sim.Config.Game.Buildings[defs.Shed];
            if (LivestockRules.Shed(sim) == null)
            {
                var plan = new SheetVm { Icon = "cattle_shed", Title = s.Get("cattleAcre.title") };
                if (st.ShedReadyAt > 0)
                {
                    plan.Subtitle = s.Get("shed.building");
                    plan.Lines.Add(new LineVm(s.Get("shed.readyIn"), ctx.Fmt.Duration(System.Math.Max(0, st.ShedReadyAt - ctx.Now)), "shedCost", 0));
                    plan.Lines.Add(CompostRow(ctx, defs));
                    return plan;
                }
                plan.Subtitle = s.Get("cattleAcre.open");
                long cost = MarketRules.Indexed(sim, shedDef.Value);
                plan.Lines.Add(new LineVm(s.Get("shed.cost"), ctx.Fmt.Coins(cost), "shedCost", 0));
                plan.Lines.Add(new LineVm(s.Get("shed.room"), s.Plural("shed.roomValue", shedDef.Animals), "shedCost", 1));
                plan.Lines.Add(new LineVm(s.Get("shed.stores"), s.Get("shed.storesValue", "feed", ctx.Fmt.Kg(shedDef.FeedRoomKg * 1000), "straw", ctx.Fmt.Kg(shedDef.StrawStackKg * 1000)), "shedCost", 1));
                plan.Lines.Add(new LineVm(s.Get("shed.time"), ctx.Fmt.Duration(shedDef.BuildHours * 3600L), "shedCost", 0));
                plan.Lines.Add(CompostRow(ctx, defs));
                plan.Actions.Add(ActionVm.Checked(ctx, "buildShed", s.Get("shed.build"), ctx.Fmt.Coins(cost), ActionKind.Primary, at => new BuildShed(at)));
                return plan;
            }

            int stalls = LivestockRules.Stalls(sim);
            var vm = new SheetVm { Icon = "cattle_shed", Title = s.Get(stalls > shedDef.Animals ? "shed.titleTwo" : "shed.title"), Subtitle = s.Get("shed.stalls", "n", ctx.Fmt.Integer(st.Animals.Count), "of", ctx.Fmt.Integer(stalls)) };
            Sim.Core.Business.Business dairy = ctx.Sim.State.Businesses?.Businesses.Find(x => x.Status == Sim.Core.Business.BusinessStatus.Open
                && Sim.Core.Business.BusinessRules.TypeOf(ctx.Sim, x).TakesMilk);
            var milk = new LineVm(s.Get("shed.milkToday"), st.LastMilkMl > 0
                ? s.Get(dairy == null ? "shed.milkTodayValue" : "shed.milkTodayValueDairy", "milk", ctx.Fmt.Litres(st.LastMilkMl), "amount", ctx.Fmt.Coins(st.LastMilkAmount))
                : s.Get("dairy.nothingYet"), st.LastMilkMl > 0 ? "milkToday" : null, 0);
            if (dairy != null) milk.Note = s.Get("shed.toYourDairy", "milk", ctx.Fmt.Litres(Sim.Core.Business.BusinessRules.MilkADay(ctx.Sim, dairy))); // spec 016 §3.9b
            vm.Lines.Add(milk);
            LineVm round = MilkRoundRow(ctx, defs);
            if (round != null) vm.Lines.Add(round);

            // The animals by shed once there are two (ADR 0088).
            bool two = LivestockRules.SecondShed(sim) != null;
            for (int shed = 0; shed < (two ? 2 : 1); shed++)
            {
                vm.Lines.Add(LineVm.Header(!two ? s.Get("shed.animals") : s.Get(shed == 0 ? "shed.first" : "shed.second", "n", ctx.Fmt.Integer(LivestockRules.InShed(sim, shed)),
                    "of", ctx.Fmt.Integer(LivestockRules.Stalls(sim, shed)))));
                foreach (Animal a in st.Animals) if (!two || a.Shed == shed) vm.Lines.Add(AnimalRow(ctx, a));
            }
            if (st.Animals.Count == 0) vm.Lines.Add(new LineVm(s.Get("shed.noAnimals"), null));
            var buy = new List<ActionVm>();
            for (int k = 0; k < defs.Animals.Count; k++)
            {
                AnimalDef d = defs.Animals[k];
                if (d.Draught) continue; // bullocks come with the ox plough (Equipment)
                ActionVm b = ActionVm.Open("buyAnimal:" + d.Id, s.Get("shed.buy", "animal", s.Get(d.NameKey).ToLowerInvariant()), new SheetRequest("BuyAnimal", k),
                    LivestockRules.PlaceFor(sim) < 0 ? s.Get("reject.ShedFull") : ctx.Fmt.Coins(MarketRules.Indexed(sim, d.Price)));
                b.Icon = "animal_" + d.Id;
                buy.Add(b);
            }
            vm.Lines.Add(new LineVm(null, null) { Buttons = buy });
            CalvesRows(ctx, vm, defs);

            vm.Lines.Add(LineVm.Header(s.Get("shed.feed")));
            vm.Lines.Add(GreenRow(ctx));
            vm.Lines.Add(PlaceRow(ctx, defs.Straw, "shed.straw", Store.CapacityGrams(sim, GoodPlace.StrawStack), st.StrawLow));
            vm.Lines.Add(PlaceRow(ctx, defs.Feed, "shed.feedRoom", Store.CapacityGrams(sim, GoodPlace.FeedRoom), st.FeedLow));
            FeedStoresRows(ctx, vm, defs);
            vm.Lines.Add(CompostRow(ctx, defs));
            vm.Lines.Add(new LineVm(s.Get("shed.work"), s.Get("shed.workValue", "hours", ctx.Fmt.Decimal1(LivestockRules.LabourDemand(sim))), "animalWork", 0));
            vm.Lines.Add(LookAfter(ctx));
            SecondShedRows(ctx, vm, shedDef);
            return vm;
        }

        /// <summary>
        /// A second shed (ADR 0088): its price and what it adds, and Build a second shed (a field chosen on lit acres); while it's built,
        /// when it's ready.
        /// </summary>
        private static void SecondShedRows(ViewContext ctx, SheetVm vm, BuildingDef shedDef)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (LivestockRules.SecondShed(sim) != null) return;
            vm.Lines.Add(LineVm.Header(s.Get("shed.secondTitle")));
            LivestockState st = sim.State.Livestock;
            if (st.ShedReadyAt > 0)
            {
                vm.Lines.Add(new LineVm(s.Get("shed.secondBuilding"), ctx.Fmt.Duration(System.Math.Max(0, st.ShedReadyAt - ctx.Now)), "shedCost", 0) { Icon = "cattle_shed_building" });
                return;
            }
            long cost = MarketRules.Indexed(sim, shedDef.Value);
            vm.Lines.Add(new LineVm(s.Get("shed.secondWhat"), s.Get("shed.secondValue", "n", ctx.Fmt.Integer(shedDef.Animals), "feed", ctx.Fmt.Kg(shedDef.FeedRoomKg * 1000),
                "straw", ctx.Fmt.Kg(shedDef.StrawStackKg * 1000)), "shedCost", 1));
            bool any = ShedPlacement.Places(ctx).Exists(p => p.Allowed);
            string reason = !any ? s.Get("shed.secondNoField") : !sim.State.Ledger.CanAfford(cost) ? ctx.Reject(RejectReason.InsufficientFunds) : null;
            // On its own row, not the sheet's bar: the first shed's animals come first (ADR 0088).
            vm.Lines.Add(new LineVm(s.Get("shed.secondWhere"), null)
            {
                Note = s.Get("shed.secondNote"),
                Action = new ActionVm("secondShed", s.Get("shed.secondBuild"), ctx.Fmt.Coins(cost), ActionKind.Secondary, reason == null, reason, null, new SheetRequest("ShedPlacement", 0)),
            });
        }

        /// <summary>The compost pit in the acre's far corner, the farm's from the start (§3.3).</summary>
        private static LineVm CompostRow(ViewContext ctx, LivestockDefs defs)
        {
            Simulation sim = ctx.Sim;
            return new LineVm(ctx.Strings.Get("shed.compost"), ctx.Strings.Get("shed.ofValue", "have", ctx.Fmt.Kg(sim.State.Market.Stock[defs.Compost]),
                "cap", ctx.Fmt.Kg(Store.CapacityGrams(sim, GoodPlace.CompostPit))), "feedStock", defs.Compost) { Icon = "compost" };
        }

        /// <summary>Her row: name, what she's doing and her milk this morning, her health under it; the row opens her card.</summary>
        private static LineVm AnimalRow(ViewContext ctx, Animal a)
        {
            var s = ctx.Strings;
            bool heifer = a.Stage == AnimalStage.Heifer;
            var line = new LineVm(heifer && a.MotherName != null ? s.Get("animal.heiferName", "mother", a.MotherName, "name", a.Name) : a.Name, Stage(ctx, a), heifer ? "heiferGrowing" : "animalMilk", a.Id)
            {
                Icon = "animal_" + LivestockRules.Defs(ctx.Sim).Animals[a.Kind].Id, Opens = new SheetRequest("Animal", a.Id),
            };
            string health = s.Get("animal.health", "pct", ctx.Fmt.Percent(a.Health));
            if (heifer) health = s.Get("animal.worth", "amount", ctx.Fmt.Coins(LivestockRules.HeiferValue(ctx.Sim, a))) + " · " + health;
            line.Note = a.SickDays > 0 ? health + " · " + s.Get("animal.sick")
                : a.FedScore < LivestockRules.Defs(ctx.Sim).Livestock.HungryBelow ? health + " · " + s.Get("animal.hungry") : health;
            line.NoteTone = a.SickDays > 0 || a.Health < Fixed.Parse("0.9") || a.FedScore < LivestockRules.Defs(ctx.Sim).Livestock.HungryBelow ? Tone.Warn : Tone.Good;
            return line;
        }

        /// <summary>"In milk, day 4 of 13 · 219.5 L this morning" or "Dry, a calf in 2 days".</summary>
        internal static string Stage(ViewContext ctx, Animal a)
        {
            AnimalDef d = LivestockRules.Defs(ctx.Sim).Animals[a.Kind];
            if (d.Draught) return ctx.Strings.Get("animal.draught");
            if (a.Stage == AnimalStage.Heifer) return ctx.Strings.Plural("animal.heifer", SeasonsLeft(ctx.Sim, a));
            if (a.Stage == AnimalStage.Dry) return ctx.Strings.Plural("animal.dry", System.Math.Max(1, d.DryDays - a.StageDay));
            string day = ctx.Strings.Get("animal.inMilk", "day", ctx.Fmt.Integer(a.StageDay + 1), "of", ctx.Fmt.Integer(d.MilkDays));
            return a.LastMilkMl > 0 ? day + " · " + ctx.Strings.Get("animal.milkToday", "milk", ctx.Fmt.Litres(a.LastMilkMl)) : day;
        }

        /// <summary>Whole seasons a heifer still has to grow, rounded up (at least 1 until grown).</summary>
        internal static int SeasonsLeft(Simulation sim, Animal a)
        {
            int perSeason = (int)(sim.Clock.SecondsPerSeason / Sim.Core.Definitions.ClockDef.SecondsPerDay);
            return (LivestockRules.GrowDaysLeft(sim, a) + perSeason - 1) / perSeason;
        }

        /// <summary>The Feed stores block (US-255, ADR 0136): the silage pit, the chaff cutter, and the shed limit in words.</summary>
        private static void FeedStoresRows(ViewContext ctx, SheetVm vm, LivestockDefs defs)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LivestockState st = sim.State.Livestock;
            LivestockDef ld = defs.Livestock;
            vm.Lines.Add(LineVm.Header(s.Get("shed.stores.title")));
            long pitCost = MarketRules.Indexed(sim, ld.SilagePitCost);
            var pit = new LineVm(s.Get("shed.silage"), !st.SilagePit ? s.Get("shed.silageNone")
                : st.SilageGrams == 0 ? s.Get("shed.silageEmptyValue", "cap", ctx.Fmt.Kg(ld.SilagePitKg * 1000L))
                : s.Get("shed.silageValue", "have", ctx.Fmt.Kg(st.SilageGrams), "cap", ctx.Fmt.Kg(ld.SilagePitKg * 1000L), "days", SilageLasts(ctx)), "silagePit", 0) { Icon = "silage_pit", Note = s.Get(st.SilagePit ? "shed.silageNote" : "shed.silageNoteNew", "t", ctx.Fmt.Integer(ld.SilagePitKg / 1000), "loss", ctx.Fmt.Percent(ld.SilageLossShare), "gain", ctx.Fmt.Decimal2(SilageGainPerKg(ctx))) };
            if (!st.SilagePit) pit.Action = ActionVm.Checked(ctx, "buildSilage", s.Get("shed.silageBuild"), ctx.Fmt.Coins(pitCost), ActionKind.Primary, at => new BuildSilagePit(at));
            vm.Lines.Add(pit);
            long cutCost = MarketRules.Indexed(sim, ld.ChaffCutterCost);
            long perDay = LivestockRules.ChaffSavingPerDay(sim), perSeason = perDay * (sim.Clock.SecondsPerSeason / Sim.Core.Definitions.ClockDef.SecondsPerDay);
            string note = st.Animals.Count == 0 ? s.Get("shed.chaffNoHerd")
                : st.ChaffCutter ? s.Get("shed.chaffNote", "day", ctx.Fmt.Coins(perDay), "season", ctx.Fmt.Coins(perSeason))
                : perSeason <= 0 ? s.Get("shed.chaffNoHerd")
                : s.Get("shed.chaffNoteNew", "pct", ctx.Fmt.Percent(ld.ChaffCutterSaving), "n", ctx.Fmt.Integer(st.Animals.Count), "day", ctx.Fmt.Coins(perDay), "season", ctx.Fmt.Coins(perSeason),
                    "pay", s.Plural("why.seasons", (cutCost + perSeason - 1) / perSeason));
            var cut = new LineVm(s.Get("shed.chaff"), s.Get(st.ChaffCutter ? "shed.chaffOn" : "shed.chaffNone", "pct", ctx.Fmt.Percent(ld.ChaffCutterSaving)), "chaffCutter", 0) { Icon = "chaff_cutter", Note = note };
            if (!st.ChaffCutter) cut.Action = ActionVm.Checked(ctx, "buyChaff", s.Get("shed.chaffBuy"), ctx.Fmt.Coins(cutCost), ActionKind.Primary, at => new BuyChaffCutter(at));
            vm.Lines.Add(cut);
            int sheds = LivestockRules.SecondShed(sim) != null ? 2 : 1;
            vm.Lines.Add(new LineVm(s.Get("shed.shedsRow"), s.Get("shed.shedsValue", "n", ctx.Fmt.Integer(sheds)), "shedLimit", 0) { Note = s.Get("shed.shedsNote") });
        }

        /// <summary>What a kg put in the pit gains over selling it standing: what it saves when eaten (kept share × the fodder price) less the standing price.</summary>
        internal static Fixed SilageGainPerKgFixed(Simulation sim)
        {
            LivestockDef ld = LivestockRules.Defs(sim).Livestock;
            return ((Fixed.One - ld.SilageLossShare) * ld.GreenFodderBuyPrice - ld.GreenFodderSellPrice) * sim.State.Market.PriceIndex;
        }

        private static Fixed SilageGainPerKg(ViewContext ctx) { return SilageGainPerKgFixed(ctx.Sim); }

        /// <summary>"lasts 6 days" if your fields gave nothing, or "nothing yet" for an empty pit.</summary>
        private static string SilageLasts(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            long days = LivestockRules.SilageDays(sim);
            return days == long.MaxValue ? ctx.Strings.Get("shed.silageNoHerd") : ctx.Strings.Plural("why.days", days);
        }

        // The milk round (spec 037 §3.6, Preview 50): off, waiting for the morning, or what this morning's sold; only once your town has homes.
        private static LineVm MilkRoundRow(ViewContext ctx, LivestockDefs defs)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LivestockState st = sim.State.Livestock;
            if (defs.Livestock.MilkRoundHouseholdsPerHour <= 0 || sim.State.Citizens == null || sim.State.Citizens.Households.Count == 0) return null;
            bool on = st.MilkRound, sold = on && st.RoundMl > 0;
            string factor = ctx.Fmt.Decimal1(defs.Livestock.MilkRoundPriceFactor), per = ctx.Fmt.Integer(defs.Livestock.MilkRoundHouseholdsPerHour);
            var line = new LineVm(s.Get(sold ? "shed.roundToday" : "shed.round"),
                sold ? s.Get("shed.roundValue", "milk", ctx.Fmt.Litres(st.RoundMl), "amount", ctx.Fmt.Coins(st.RoundAmount)) : s.Get(on ? "shed.roundOn" : "shed.roundOff"), "milkRound", 0)
            {
                Note = sold ? s.Get("shed.roundNote", "homes", ctx.Fmt.Integer(st.RoundHouseholds), "work", s.Plural("shed.roundHours", st.RoundHours.RoundToLong()))
                    : s.Get(on ? "shed.roundOnNote" : "shed.roundOffNote", "factor", factor, "homes", per),
            };
            line.Action = ActionVm.Checked(ctx, "milkRound", s.Get(on ? "shed.roundStop" : "shed.roundStart"), null, ActionKind.Secondary, at => new SetMilkRound(at, !on));
            return line;
        }

        /// <summary>The Calves block (ADR 0135): the switch, and what raising a heifer costs against buying one.</summary>
        private static void CalvesRows(ViewContext ctx, SheetVm vm, LivestockDefs defs)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            bool keep = sim.State.Livestock.KeepHeifers;
            vm.Lines.Add(LineVm.Header(s.Get("shed.calves")));
            int lo = int.MaxValue, hi = 0;
            foreach (AnimalDef d in defs.Animals) if (!d.Draught) { lo = System.Math.Min(lo, d.GrowSeasons); hi = System.Math.Max(hi, d.GrowSeasons); }
            var sw = new LineVm(s.Get("shed.heifers"), s.Get(keep ? "shed.heifersKept" : "shed.heifersSold"), "heiferKeep", 0)
            {
                Note = s.Get(keep ? "shed.heifersKeptNote" : "shed.heifersSoldNote", "from", ctx.Fmt.Integer(lo), "to", ctx.Fmt.Integer(hi), "pct", ctx.Fmt.Percent(defs.Livestock.HeiferRationShare)),
            };
            sw.Action = ActionVm.Checked(ctx, "keepHeifers", s.Get(keep ? "shed.sellCalves" : "shed.keepCalves"), null, ActionKind.Secondary, at => new SetKeepHeifers(at, !keep));
            vm.Lines.Add(sw);
            for (int k = 0; k < defs.Animals.Count; k++)
            {
                AnimalDef d = defs.Animals[k];
                if (d.Draught) continue;
                Economics.Raising(sim, k, out long bought, out long home);
                vm.Lines.Add(new LineVm(s.Get("shed.raising", "animal", s.Get(d.NameKey).ToLowerInvariant()), s.Get("shed.raisingValue", "home", ctx.Fmt.Coins(home), "bought", ctx.Fmt.Coins(bought)), "heiferRaise", k)
                {
                    Note = s.Get("shed.raisingNote", "animal", s.Get(d.NameKey).ToLowerInvariant(), "price", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.Price)), "n", ctx.Fmt.Integer(d.GrowSeasons)),
                });
            }
        }

        /// <summary>The green fodder this morning: the need, and where it came from; buying from neighbours on or off on the row.</summary>
        private static LineVm GreenRow(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LivestockState st = sim.State.Livestock;
            FeedingReport f = st.LastFeeding;
            long needNow = 0;
            foreach (Animal a in st.Animals) needNow += LivestockSystem.NeedOf(sim, a).Green;
            // A first animal hasn't had a morning here yet: what she'll need from 6:00.
            string value = f.GreenNeed == 0 ? needNow > 0 ? s.Get("shed.greenFrom", "need", ctx.Fmt.Kg(needNow)) : s.Get("shed.greenNone")
                : f.SilageFed > 0 ? s.Get("shed.greenValueSilage", "need", ctx.Fmt.Kg(f.GreenNeed), "commons", ctx.Fmt.Kg(f.GreenCommons), "own", ctx.Fmt.Kg(f.GreenOwn), "silage", ctx.Fmt.Kg(f.SilageFed), "bought", ctx.Fmt.Kg(f.GreenBought))
                : s.Get("shed.greenValue", "need", ctx.Fmt.Kg(f.GreenNeed), "commons", ctx.Fmt.Kg(f.GreenCommons), "own", ctx.Fmt.Kg(f.GreenOwn), "bought", ctx.Fmt.Kg(f.GreenBought));
            if (f.SilagePut > 0) value += " · " + s.Get("shed.greenSpare", "put", ctx.Fmt.Kg(f.SilagePut), "lost", ctx.Fmt.Kg(f.SilageLost));
            bool on = st.BuyGreenFodder;
            var line = new LineVm(s.Get("shed.green"), value, "greenFodder", 0) { Icon = "green_fodder" };
            line.Note = s.Get(on ? "shed.buyingOn" : "shed.buyingOff");
            line.NoteTone = on ? Tone.Plain : Tone.Warn;
            line.Action = ActionVm.Checked(ctx, "buyGreen", s.Get(on ? "shed.stopBuying" : "shed.startBuying"), null, ActionKind.Secondary, at => new SetBuyGreenFodder(at, !on));
            return line;
        }

        /// <summary>The straw stack or the feed room: how much of its room, how many days at today's need, Fill.</summary>
        private static LineVm PlaceRow(ViewContext ctx, int good, string key, long capacity, bool low)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long have = sim.State.Market.Stock[good];
            long days = LivestockRules.DaysLeft(sim, good);
            string value = s.Get("shed.ofValue", "have", ctx.Fmt.Kg(have), "cap", ctx.Fmt.Kg(capacity));
            if (days != long.MaxValue) value += " · " + s.Plural("why.days", days);
            var line = new LineVm(s.Get(key), value, "feedStock", good) { Icon = sim.Config.Game.Market.Goods[good].Id };
            if (low) { line.Note = s.Get("shed.low"); line.NoteTone = Tone.Warn; }
            line.Action = ActionVm.Open("fill:" + good, s.Get("shed.fill"), new SheetRequest("BuyInput", good));
            return line;
        }

        /// <summary>Who keeps the straw and feed stocked: a hand's animals order, or "You", with the way to give the order.</summary>
        private static LineVm LookAfter(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var people = sim.State.People;
            Sim.Core.People.StandingOrder o = people?.OrderFor(Sim.Core.People.OrderTargetKind.Animals, 0);
            if (o != null)
                return new LineVm(s.Get("shed.keeper"), s.Get("shed.keeperHand", "name", PeopleWords.Name(ctx, people.Hand(o.HandId).Name), "days", s.Plural("why.days", o.Days)), "animalWork", 1);
            var line = new LineVm(s.Get("shed.keeper"), s.Get("shed.keeperYou"));
            Sim.Core.People.Hand h = people == null ? null : people.Hands.Find(x => x.Contract == Sim.Core.People.ContractState.Active);
            if (h != null)
            {
                long id = h.Id;
                line.Action = ActionVm.Checked(ctx, "animalsOrder", s.Get("shed.giveOrder", "name", PeopleWords.First(ctx, h.Name)), null, ActionKind.Secondary,
                    at => new SetStandingOrder(at, id, OrderSpec.LookAfterAnimals(3)));
            }
            return line;
        }
    }

    /// <summary>
    /// The buy card for an animal (spec 012 §7): her price, milk, fat and price a litre, ration and its cost bought or home-grown,
    /// labour, payback; the straw and feed in the shed with Fill; Buy, or Buy with a dairy loan.
    /// </summary>
    public static class AnimalBuySheet
    {
        public static SheetVm Build(ViewContext ctx, int kind)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LivestockDefs defs = LivestockRules.Defs(sim);
            AnimalDef d = defs.Animals[kind];
            string name = s.Get(d.NameKey);
            long price = MarketRules.Indexed(sim, d.Price);
            Economics e = Economics.Of(sim, kind);
            var vm = new SheetVm { Icon = "animal_" + d.Id, Title = s.Get("buyAnimal.title", "animal", name.ToLowerInvariant()), Subtitle = s.Get("buyAnimal.subtitle") };
            long id = kind * 10;
            vm.Lines.Add(new LineVm(s.Get("buyAnimal.price"), ctx.Fmt.Coins(price), "animalBuy", id));
            vm.Lines.Add(new LineVm(s.Get("buyAnimal.milk"), s.Get("buyAnimal.milkValue", "milk", ctx.Fmt.Litres(e.MilkMlInMilk)), "animalBuy", id + 1));
            vm.Lines.Add(new LineVm(s.Get("buyAnimal.fat"), s.Get("dairy.priceValue", "fat", ctx.Fmt.Decimal1(d.FatPercent),
                "amount", ctx.Fmt.Paise((LivestockRules.MilkPrice(sim, kind) * Fixed.FromInt(100)).RoundToLong())), "milkPrice", kind));
            vm.Lines.Add(new LineVm(s.Get("buyAnimal.ration"), s.Get("buyAnimal.rationValue", "green", ctx.Fmt.Kg(e.Green), "straw", ctx.Fmt.Kg(e.Straw), "feed", ctx.Fmt.Kg(e.Feed)), "animalBuy", id + 2));
            vm.Lines.Add(new LineVm(s.Get("buyAnimal.feedCost"), s.Get("buyAnimal.feedCostValue", "bought", ctx.Fmt.Coins(e.FeedBought), "home", ctx.Fmt.Coins(e.FeedHome)), "animalBuy", id + 3));
            vm.Lines.Add(new LineVm(s.Get("buyAnimal.labour"), s.Get("why.hoursADay", "n", ctx.Fmt.Decimal1(d.LabourHoursPerDay)), "animalBuy", id + 4));
            vm.Lines.Add(new LineVm(s.Get("buyAnimal.payback"), Payback(ctx, price, e), "animalBuy", id + 5));
            vm.Lines.Add(LineVm.Header(s.Get("buyAnimal.inShed")));
            foreach (int good in new[] { defs.Straw, defs.Feed })
            {
                long have = sim.State.Market.Stock[good];
                vm.Lines.Add(new LineVm(s.Get(good == defs.Straw ? "shed.straw" : "shed.feedRoom"),
                    s.Get("shed.ofValue", "have", ctx.Fmt.Kg(have), "cap", ctx.Fmt.Kg(Store.CapacityGrams(sim, good == defs.Straw ? GoodPlace.StrawStack : GoodPlace.FeedRoom))), "feedStock", good)
                {
                    Icon = sim.Config.Game.Market.Goods[good].Id,
                    Action = ActionVm.Open("fill:" + good, s.Get("shed.fill"), new SheetRequest("BuyInput", good)),
                });
            }
            string kindId = d.Id;
            vm.Actions.Add(ActionVm.Checked(ctx, "buy", s.Get("buyAnimal.buy"), ctx.Fmt.Coins(price), ActionKind.Primary, at => new BuyAnimal(at, kindId)));
            int bank = LandLoanSheet.Bank(sim);
            if (bank >= 0)
            {
                long loan = Loan(sim, bank, price);
                bool can = loan >= sim.Config.Game.Credit.Lenders[bank].MinAmount && LivestockRules.Shed(sim) != null
                    && sim.State.Livestock.Animals.Count < LivestockRules.Stalls(sim);
                vm.Actions.Add(new ActionVm("buyLoan", s.Get("buyAnimal.loan"), can ? s.Get("land.buyLoanDetail", "down", ctx.Fmt.Coins(price - loan)) : null,
                    ActionKind.Open, can, can ? null : s.Get("buyAnimal.noLoan"), null, new SheetRequest("AnimalLoan", kind)));
            }
            return vm;
        }

        /// <summary>"About 40 days with bought feed · 25 days on your own fodder" (whole game days, over a full cycle with her dry days).</summary>
        private static string Payback(ViewContext ctx, long price, Economics e)
        {
            long bought = e.MilkValue - e.FeedBought, home = e.MilkValue - e.FeedHome;
            if (home <= 0) return ctx.Strings.Get("buyAnimal.never");
            string h = ctx.Strings.Plural("why.days", (price + home - 1) / home);
            if (bought <= 0) return ctx.Strings.Get("buyAnimal.paybackHomeOnly", "home", h);
            return ctx.Strings.Get("buyAnimal.paybackValue", "bought", ctx.Strings.Plural("why.days", (price + bought - 1) / bought), "home", h);
        }

        /// <summary>The most the bank lends towards her (its limit with her as collateral at livestockLtv), in whole thousands, at most her price.</summary>
        internal static long Loan(Simulation sim, int bank, long price)
        {
            long limit = CreditRules.Limit(sim, bank, 0, price).Limit;
            return System.Math.Min(price, limit) / (1000 * Money.Coin) * (1000 * Money.Coin);
        }
    }

    /// <summary>
    /// One animal's money over a full cycle, a game day on average (her dry days included): milk at the co-op's price, feed bought
    /// (green from neighbours, straw and feed at today's input prices) or home-grown (green and straw your own: only the feed bought).
    /// </summary>
    public readonly struct Economics
    {
        public long MilkMlInMilk { get; }
        public long Green { get; }
        public long Straw { get; }
        public long Feed { get; }
        public long MilkValue { get; }
        public long FeedBought { get; }
        public long FeedHome { get; }

        private Economics(long milkInMilk, long green, long straw, long feed, long milkValue, long bought, long home)
        {
            MilkMlInMilk = milkInMilk;
            Green = green;
            Straw = straw;
            Feed = feed;
            MilkValue = milkValue;
            FeedBought = bought;
            FeedHome = home;
        }

        public static Economics Of(Simulation sim, int kind)
        {
            LivestockDefs defs = LivestockRules.Defs(sim);
            AnimalDef d = defs.Animals[kind];
            int milkDays = d.MilkDays, cycle = d.MilkDays + d.DryDays;
            Fixed milkL = LivestockRules.PerGameDay(sim, d.MilkPerDay); // the lactation's mean (§3.2)
            long milkMl = (milkL * Fixed.FromInt(1000)).RoundToLong();
            long green = Grams(LivestockRules.PerGameDay(sim, d.Green)), straw = Grams(LivestockRules.PerGameDay(sim, d.Straw));
            long feed = Grams(LivestockRules.PerGameDay(sim, d.Feed));
            long feedAvg = Grams(LivestockRules.PerGameDay(sim, d.Feed * (Fixed.FromInt(milkDays) + d.DryFeedFactor * Fixed.FromInt(d.DryDays)) / Fixed.FromInt(cycle)));
            long milkValue = Money.Value(milkMl * milkDays / cycle, LivestockRules.MilkPrice(sim, kind), 1000);
            long greenCost = Money.Value(green, defs.Livestock.GreenFodderBuyPrice * sim.State.Market.PriceIndex, 1000);
            long strawCost = Money.Value(straw, MarketRules.InputPrice(sim, defs.Straw), sim.Config.Game.Market.Goods[defs.Straw].UnitSize);
            long feedCost = Money.Value(feedAvg, MarketRules.InputPrice(sim, defs.Feed), sim.Config.Game.Market.Goods[defs.Feed].UnitSize);
            return new Economics(milkMl, green, straw, feed, milkValue, greenCost + strawCost + feedCost, feedCost);
        }

        /// <summary>
        /// What raising a heifer to her first calving eats, at today's prices (ADR 0135): <paramref name="bought"/> all three feeds bought,
        /// <paramref name="home"/> only the cattle feed (green and straw your own).
        /// </summary>
        public static void Raising(Simulation sim, int kind, out long bought, out long home)
        {
            LivestockDefs defs = LivestockRules.Defs(sim);
            AnimalDef d = defs.Animals[kind];
            Fixed share = defs.Livestock.HeiferRationShare;
            long days = LivestockRules.GrowDays(sim, d);
            long green = Grams(LivestockRules.PerGameDay(sim, d.Green) * share), straw = Grams(LivestockRules.PerGameDay(sim, d.Straw) * share), feed = Grams(LivestockRules.PerGameDay(sim, d.Feed) * share);
            long greenCost = Money.Value(green, defs.Livestock.GreenFodderBuyPrice * sim.State.Market.PriceIndex, 1000);
            long strawCost = Money.Value(straw, MarketRules.InputPrice(sim, defs.Straw), sim.Config.Game.Market.Goods[defs.Straw].UnitSize);
            long feedCost = Money.Value(feed, MarketRules.InputPrice(sim, defs.Feed), sim.Config.Game.Market.Goods[defs.Feed].UnitSize);
            home = feedCost * days;
            bought = (greenCost + strawCost + feedCost) * days;
        }

        private static long Grams(Fixed kg) { return (kg * Fixed.FromInt(1000)).RoundToLong(); }
    }

    /// <summary>Buying an animal with a dairy loan (spec 012 §3.12, as the land loan, ADR 0028): one row per term.</summary>
    public static class AnimalLoanSheet
    {
        public static SheetVm Build(ViewContext ctx, int kind)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            AnimalDef d = LivestockRules.Defs(sim).Animals[kind];
            long price = MarketRules.Indexed(sim, d.Price);
            int bank = LandLoanSheet.Bank(sim);
            LenderDef l = sim.Config.Game.Credit.Lenders[bank];
            long loan = AnimalBuySheet.Loan(sim, bank, price);
            var vm = new SheetVm
            {
                Icon = "animal_" + d.Id, Title = s.Get("animalLoan.title"),
                Subtitle = s.Get("landLoan.subtitle", "price", ctx.Fmt.Coins(price), "loan", ctx.Fmt.Coins(loan), "down", ctx.Fmt.Coins(price - loan)),
            };
            string kindId = d.Id;
            foreach (int term in BorrowSheet.Terms(l))
            {
                int tm = term;
                LoanPlanVm plan = BorrowSheet.Plan(sim, bank, loan, term);
                vm.Lines.Add(new LineVm(s.Plural("borrow.over", term), s.Get("borrow.termValue", "first", ctx.Fmt.Coins(plan.Payments[0]),
                    "last", ctx.Fmt.Coins(plan.Payments[plan.Payments.Count - 1]), "interest", ctx.Fmt.Coins(plan.TotalInterest)), "borrow", bank * 1000 + term)
                {
                    Action = ActionVm.Checked(ctx, "buyLoan:" + term, s.Get("buyAnimal.buy"), ctx.Fmt.Coins(price - loan), ActionKind.Primary,
                        at => new BuyAnimal(at, kindId, new Financing(l.Id, loan, tm))),
                });
            }
            return vm;
        }
    }

    /// <summary>One animal's card (spec 012 §7): her milk, fed score, health, vaccination, cost, earnings, sell price, and Sell at the fair.</summary>
    public static class AnimalSheet
    {
        public static SheetVm Build(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Animal a = LivestockRules.Find(sim, id);
            if (a == null) return new SheetVm { Icon = "hut", Title = s.Get("reject.UnknownAnimal") };
            AnimalDef d = LivestockRules.Defs(sim).Animals[a.Kind];
            var vm = new SheetVm { Icon = "animal_" + d.Id, Title = a.Name, Subtitle = s.Get(d.NameKey) + " · " + ShedSheet.Stage(ctx, a) };
            if (a.Stage == AnimalStage.Heifer) return Heifer(ctx, vm, a, d);
            vm.Lines.Add(new LineVm(s.Get("animal.milk"), a.Stage == AnimalStage.Dry ? s.Get("animal.milkDry") : ctx.Fmt.Litres(a.LastMilkMl), "animalMilk", a.Id));
            vm.Lines.Add(new LineVm(s.Get("animal.fed"), ctx.Fmt.Percent(a.FedScore), "animalFed", a.Id));
            vm.Lines.Add(new LineVm(s.Get("animal.healthRow"), ctx.Fmt.Percent(a.Health), "animalHealth", a.Id));
            vm.Lines.Add(new LineVm(s.Get("animal.vaccinated"), s.Get(a.VaccinatedPeriod == sim.Period ? "animal.vaccinatedYes" : "animal.vaccinatedNo")));
            vm.Lines.Add(new LineVm(s.Get("animal.cost"), ctx.Fmt.Coins(a.Cost), "animalMoney", a.Id));
            vm.Lines.Add(new LineVm(s.Get("animal.earned"), ctx.Fmt.Coins(a.Earned), "animalMoney", a.Id));
            long sell = LivestockRules.SellPrice(sim, a);
            vm.Lines.Add(new LineVm(s.Get("animal.sellsFor"), ctx.Fmt.Coins(sell), "animalSell", a.Id));
            ActionVm sellAction = ActionVm.Checked(ctx, "sellAnimal", s.Get("animal.sell"), ctx.Fmt.Coins(sell), ActionKind.Danger, at => new SellAnimal(at, id));
            sellAction.Confirm = new ConfirmVm(s.Get("animal.sellQ", "name", a.Name, "amount", ctx.Fmt.Coins(sell)), s.Get("animal.sell"), s.Get("animal.keep"),
                at => new Command[] { new SellAnimal(at, id) }, noSends: false) { YesIsDanger = true };
            vm.Actions.Add(sellAction);
            return vm;
        }

        /// <summary>A kept heifer's card (ADR 0135): growing, fed, health, her worth now and when grown, and the fair.</summary>
        private static SheetVm Heifer(ViewContext ctx, SheetVm vm, Animal a, AnimalDef d)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LivestockDef ld = LivestockRules.Defs(sim).Livestock;
            long id = a.Id;
            int perSeason = (int)(sim.Clock.SecondsPerSeason / Sim.Core.Definitions.ClockDef.SecondsPerDay);
            bool waiting = a.FedScore < ld.HungryBelow;
            var growing = new LineVm(s.Get("animal.growing"), waiting ? s.Get("animal.growingWaiting") : s.Get("animal.growingValue", "n", ctx.Fmt.Integer(a.StageDay / perSeason + 1), "of", ctx.Fmt.Integer(d.GrowSeasons),
                "left", s.Plural("why.seasons", ShedSheet.SeasonsLeft(sim, a))), "heiferGrowing", id)
            {
                Note = waiting ? s.Get("animal.growingWaitingNote", "fed", ctx.Fmt.Percent(a.FedScore), "need", ctx.Fmt.Percent(ld.HungryBelow)) : s.Get("animal.growingNote"),
                NoteTone = waiting ? Tone.Warn : Tone.Plain,
            };
            vm.Lines.Add(growing);
            var n = LivestockSystem.NeedOf(sim, a);
            vm.Lines.Add(new LineVm(s.Get("animal.fed"), ctx.Fmt.Percent(a.FedScore), "animalFed", id) { Note = s.Get("animal.heiferEats", "green", ctx.Fmt.Kg(n.Green), "straw", ctx.Fmt.Kg(n.Straw), "feed", ctx.Fmt.Kg(n.Feed)) });
            vm.Lines.Add(new LineVm(s.Get("animal.healthRow"), ctx.Fmt.Percent(a.Health), "animalHealth", id));
            vm.Lines.Add(new LineVm(s.Get("animal.vaccinated"), s.Get(a.VaccinatedPeriod == sim.Period ? "animal.vaccinatedYes" : "animal.vaccinatedNo")));
            vm.Lines.Add(new LineVm(s.Get("animal.worthNow"), ctx.Fmt.Coins(LivestockRules.HeiferValue(sim, a)), "heiferWorth", id)
            { Note = s.Get("animal.worthNote", "grown", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.Price))) });
            long sell = LivestockRules.SellPrice(sim, a);
            vm.Lines.Add(new LineVm(s.Get("animal.sellsFor"), ctx.Fmt.Coins(sell), "animalSell", id) { Note = s.Get("animal.sellsForHeiferNote") });
            ActionVm sellAction = ActionVm.Checked(ctx, "sellAnimal", s.Get("animal.sell"), ctx.Fmt.Coins(sell), ActionKind.Danger, at => new SellAnimal(at, id));
            sellAction.Confirm = new ConfirmVm(s.Get("animal.sellQ", "name", a.Name, "amount", ctx.Fmt.Coins(sell)), s.Get("animal.sell"), s.Get("animal.keep"),
                at => new Command[] { new SellAnimal(at, id) }, noSends: false) { YesIsDanger = true };
            vm.Actions.Add(sellAction);
            return vm;
        }
    }
}

namespace Sim.View.Views
{
    /// <summary>Green fodder on screen (spec 012 §3.8b): a field's cut a day, the sow sheet's fodder card, the fodder field's rows.</summary>
    public static class FodderView
    {
        /// <summary>
        /// About how much a fodder field cuts a game day now, grams: the season's yield an acre over the season's days × the soil, the
        /// water and weather now, Care (capped at 1) and the fertiliser.
        /// </summary>
        public static long CutPerDay(Simulation sim, Sim.Core.Farm.Crop c)
        {
            CropDef def = sim.Config.Game.Farm.Crops[c.Def];
            Fixed care = sim.State.Farm.CareRatio > Fixed.One ? Fixed.One : sim.State.Farm.CareRatio;
            Fixed kg = def.SeasonYieldPerAcre.MulRatio(ClockDef.SecondsPerDay, sim.Clock.SecondsPerSeason) * c.SoilFactor * c.WaterRate * c.WeatherRate * care
                * sim.Config.Game.Farm.Fertilisers[c.Fertiliser].YieldFactor;
            return (kg * Fixed.FromInt(1000)).RoundToLong();
        }

        /// <summary>The same for a field not sown yet (the sow sheet): its soil, the crop's water factor at today's moisture, fertiliser.</summary>
        public static long CutPerDay(Simulation sim, Sim.Core.Land.Tile tile, CropDef def, FertiliserDef fert)
        {
            Fixed kg = def.SeasonYieldPerAcre.MulRatio(ClockDef.SecondsPerDay, sim.Clock.SecondsPerSeason) * Sim.Core.Land.LandRules.SoilFactor(sim, tile)
                * Sim.Core.Farm.FarmRules.WaterFactor(sim.Config.Game.Farm.Farm, def, tile.Moisture) * fert.YieldFactor;
            return (kg * Fixed.FromInt(1000)).RoundToLong();
        }

        /// <summary>
        /// The sow sheet's fodder card (spec 012 §3.8b): its cut a day and how many buffalo that feeds; what it saves your animals in
        /// bought fodder a day, or with no animals what neighbours pay for it standing.
        /// </summary>
        internal static void Card(ViewContext ctx, CropRowVm row, Sim.Core.Land.Tile tile, CropDef c, FertiliserDef fert)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            LivestockDefs defs = LivestockRules.Defs(sim);
            LivestockDef l = defs.Livestock;
            long cut = CutPerDay(sim, tile, c, fert);
            long buffalo = (LivestockRules.PerGameDay(sim, defs.Animals[0].Green) * Fixed.FromInt(1000)).RoundToLong();
            Fixed index = sim.State.Market.PriceIndex;
            row.HarvestGrams = cut;
            row.HarvestText = s.Get("fodder.cut", "kg", ctx.Fmt.Kg(cut));
            row.GetText = s.Get("fodder.feeds", "n", ctx.Fmt.Integer(buffalo <= 0 ? 0 : cut / buffalo));
            LivestockState st = sim.State.Livestock;
            long need = 0;
            foreach (Animal a in st.Animals) need += Sim.Core.Livestock.LivestockSystem.NeedOf(sim, a).Green;
            Season season = Calendar.SeasonAt(ctx.Now, sim.Clock);
            need -= l.CommonsShare[(int)season].MulRatio(need, 1).RoundToLong();
            long used = System.Math.Min(cut, need);
            long saves = Money.Value(used, l.GreenFodderBuyPrice * index, 1000) + Money.Value(cut - used, l.GreenFodderSellPrice * index, 1000);
            row.Get = saves;
            row.Profit = saves;
            row.ProfitText = st.Animals.Count == 0 ? s.Get("fodder.sellsStanding", "amount", ctx.Fmt.Coins(saves))
                : s.Plural("fodder.saves", st.Animals.Count, "amount", ctx.Fmt.Coins(saves));
            row.TimeText = s.Get("fodder.cutIn", "seasons", FieldSheets.SeasonsText(ctx, c.CutSeasons));
            // No hourly figure: its worth is the fodder it saves each day, not a harvest (spec 020 §3.6).
            row.PerHour = 0;
            row.PerHourText = null;
            row.PerHourWhyKey = null;
        }
    }
}

namespace Sim.View.Views
{
    /// <summary>Where the second shed can go (ADR 0088): every field you own, lit where it may, the reason in words where not.</summary>
    public static class ShedPlacement
    {
        public static List<HutPlaceVm> Places(ViewContext ctx)
        {
            var list = new List<HutPlaceVm>();
            Simulation sim = ctx.Sim;
            foreach (Sim.Core.Land.Tile t in sim.State.Land.Tiles)
            {
                if (t.Terrain != Terrain.Farm || !sim.State.Land.Parcels[t.ParcelId].Owned) continue;
                RejectReason r = LivestockRules.PlaceSecond(sim, t.Id);
                list.Add(new HutPlaceVm { TileId = t.Id, Allowed = r == RejectReason.None, Reason = r == RejectReason.None ? null : Reason(ctx, t.Id, r) });
            }
            return list;
        }

        public static string ReasonFor(ViewContext ctx, int tileId)
        {
            RejectReason r = LivestockRules.PlaceSecond(ctx.Sim, tileId);
            return r == RejectReason.None ? null : Reason(ctx, tileId, r);
        }

        /// <summary>"Something is growing here", "A family house stands here", "A business stands here", "Water channels or drip run here".</summary>
        private static string Reason(ViewContext ctx, int tileId, RejectReason r)
        {
            Simulation sim = ctx.Sim;
            if (r != RejectReason.TileOccupied) return ctx.Reject(r);
            if (Sim.Core.People.HouseRules.HousesOn(sim, tileId) > 0) return ctx.Strings.Get("business.placeHouse");
            if (Sim.Core.Business.BusinessRules.On(sim, tileId) != null) return ctx.Strings.Get("business.placeTaken");
            if (sim.State.Farm.CropOn(tileId) != null) return ctx.Strings.Get("house.growing");
            return ctx.Strings.Get("shed.placeWater");
        }

        public static ActionVm Confirm(ViewContext ctx, int tileId)
        {
            long cost = MarketRules.Indexed(ctx.Sim, ctx.Sim.Config.Game.Buildings[LivestockRules.Defs(ctx.Sim).Shed].Value);
            return ActionVm.Checked(ctx, "buildHere", ctx.Strings.Get("action.buildHere"), ctx.Fmt.Coins(cost), ActionKind.Primary, at => new BuildShed(at, tileId));
        }
    }
}
