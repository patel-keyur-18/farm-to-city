using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Livestock;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.View.Views
{
    /// <summary>
    /// The sheet a tap opens (spec 008 §3.5): a field, unowned land or the yard. Buttons carry the command they send and, when
    /// the sim would refuse it, the reason as a sentence.
    /// </summary>
    public static class FieldSheets
    {
        public static SheetVm ForTile(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            Tile tile = sim.State.Land.Tiles[tileId];
            Parcel parcel = sim.State.Land.Parcels[tile.ParcelId];
            string soil = ctx.Strings.Get(defs.Soils[tile.Soil].NameKey);
            switch (tile.Terrain)
            {
                case Terrain.Village: // your mall on the town's plot opens itself (spec 051 §3.1); from the City the empty plot opens its plan
                    if (Sim.Core.Business.BusinessRules.On(sim, tileId) is Sim.Core.Business.Business mall) return BusinessSheet.Build(ctx, mall.Id);
                    return MallSheets.OfPlot(ctx, tileId) ?? ItSheets.OfPlot(ctx, tileId) ?? ExportSheets.OfPlot(ctx, tileId) ?? Place(ctx, tile);
                case Terrain.Bank when Sim.Core.Town.FloodRules.On(sim) && Sim.Core.Town.TownshipRules.TownReached(sim) && tile.Id == Sim.Core.Town.FloodRules.Embankment(sim).Tile: return Place(ctx, tile); // the embankment's plot (spec 043 §3.3)
                case Terrain.Road when WatchPost(ctx, tile) is SheetVm post: return post;
                case Terrain.Lane when WatchPost(ctx, tile) is SheetVm post: return post;
                case Terrain.Road: case Terrain.Commons: case Terrain.Bank: case Terrain.River: case Terrain.Scrub: case Terrain.Lane: case Terrain.Highway: case Terrain.Forest: return VillageLand(ctx, tile);
                case Terrain.Estate: // your business on a plot opens itself; else the estate's list once the district opens it (spec 036 §3.5)
                    if (Sim.Core.Business.BusinessRules.On(sim, tileId) is Sim.Core.Business.Business works) return BusinessSheet.Build(ctx, works.Id);
                    return Sim.Core.Town.LandUseRules.On(sim) && !LandRules.Locked(sim, tile.ParcelId) ? EstateViews.Build(ctx, tile.ParcelId) : VillageLand(ctx, tile);
            }
            if (LandRules.Locked(sim, tile.ParcelId)) return ClosedLand(ctx, tile); // the ring and the hills (spec 025 §3.4)
            if (parcel.BuilderOwned) return ZoningViews.BuildersAcre(ctx, tile, parcel); // spec 024 §3.3
            if (!parcel.Owned) return defs.Map.Parcels[parcel.Id].ForSale ? Unowned(ctx, tile, parcel) : NotForSale(ctx, tile, parcel);
            if (tile.Terrain == Terrain.Yard) return Yard(ctx);
            if (tile.Terrain == Terrain.Quarters) return Quarters(ctx, tile);
            if (tile.Terrain == Terrain.Cattle || Sim.Core.Livestock.LivestockRules.SecondShedTile(sim) == tileId) return ShedSheet.Build(ctx); // the second cattle acre too (ADR 0088)
            if (Sim.Core.People.HouseRules.HousesOn(sim, tileId) > 0) return HomesteadSheet.Build(ctx, tile); // a homestead acre is never sown
            Sim.Core.Business.Business business = Sim.Core.Business.BusinessRules.On(sim, tileId);
            if (ShopAcreSheet.Is(sim, tileId)) return ShopAcreSheet.Build(ctx, tileId); // one small shop or two (ADR 0387)
            if (business != null) return BusinessSheet.Build(ctx, business.Id); // spec 016 §7

            var vm = new SheetVm { Icon = "field" };
            Crop crop = sim.State.Farm.CropOn(tileId);
            Orchard orchard = OrchardRules.Of(sim, tileId);
            bool hill = tile.Terrain == Terrain.Hill;
            vm.Title = hill ? ctx.Strings.Get("field.titleHill") : ctx.Strings.Get("field.title", "soil", soil);
            vm.Subtitle = ctx.Strings.Get(hill ? "field.hill" : parcel.Protected ? "field.inherited" : "field.bought");
            vm.Subtitle = PeopleWords.Field(ctx, tileId) + " · " + vm.Subtitle; // the name Orders, the bell and lists use for it
            vm.Lines.Add(new LineVm(ctx.Strings.Get("field.fertility"), ctx.Fmt.Decimal1(tile.Fertility) + " / 100", "fertility", tileId));
            vm.Lines.Add(new LineVm(ctx.Strings.Get("field.moisture"), ctx.Fmt.Integer(tile.Moisture.RoundToLong()) + " / 100", "moisture", tileId));
            vm.Lines.Add(new LineVm(ctx.Strings.Get("field.soilFactor"), ctx.Rating(LandRules.SoilFactor(sim, tile)), "soil", tileId)); // a word, not a factor (spec 008 §10)
            if (!parcel.Leased) // a leased acre is the tenant's: no water to install, no tools
            {
                if (tile.Terrain != Terrain.Hill) IrrigationViews.AddRows(ctx, vm, tileId); // the well's buckets, or the acre's water and what it can take (spec 013 §7); the hills are rain-fed (spec 025 §3.5)
                EquipmentSheet.AddRow(ctx, vm, tileId); // the machine working it today, or hand tools (spec 013 §3.2)
            }

            if (crop == null && orchard != null)
            {
                // An orchard (ADR 0090): a short crop between young rows only.
                OrchardSheet.AddRows(ctx, vm, orchard, null);
                AddPeopleRows(ctx, vm, Sim.Core.People.OrderTargetKind.Field, tileId);
                if (orchard.State == TreeState.Growing) vm.Actions.Add(ActionVm.Open("sow", ctx.Strings.Get("orchard.sowBetween"), new SheetRequest("Sow", tileId)));
                OrchardSheet.AddActions(ctx, vm, orchard);
                return vm;
            }
            if (crop == null && parcel.Leased)
            {
                // Leased out (spec 024 §3.6): the tenant has it; no sowing, building or zoning, only the rent and the way to end the lease.
                vm.Subtitle = ctx.Strings.Get(Sim.Core.Town.LandLeaseRules.StatusOf(parcel) == Sim.Core.Land.LeaseStatus.Starting ? "lease.subLocked" : "lease.subLeased", "what", vm.Subtitle);
                LineVm value = LandValueViews.AcreRow(ctx, tileId);
                if (value != null) vm.Lines.Add(value);
                LandLeaseViews.AddFieldRows(ctx, vm, tileId);
                LandLeaseViews.AddActions(ctx, vm, tileId);
                return vm;
            }
            if (crop == null)
            {
                // Land matters are rows with their own button, on top; the bottom keeps one line of farm work (ADR 0233).
                var land = new System.Collections.Generic.List<LineVm>();
                if (!hill) // nothing but crops and orchards may ever stand on a hill (ADR 0152)
                    foreach (LineVm row in new[] { ZoningViews.UseRow(ctx, parcel.Id), LandLeaseViews.Row(ctx, tileId), HomesteadSheet.Row(ctx, tileId) })
                        if (row != null) land.Add(row);
                if (Sim.Core.Town.LandUseRules.On(sim) && Sim.Core.Town.LandUseRules.UseOf(sim, parcel.Id) == Sim.Core.Town.Zone.Industrial)
                {
                    var ready = new SheetVm(); // an industrial plot: what it still lacks, up where it is seen
                    if (Sim.Core.Town.LandUseRules.EstateOnly(sim)) // empty industrial land from before the Town: nothing new may open on it (ADR 0379)
                        ready.Lines.Add(new LineVm(ctx.Strings.Get("use.noNew"), ctx.Strings.Get("use.estate")) { Note = ctx.Strings.Get(Sim.Core.Town.LandUseRules.StandsOfAnotherUse(sim, parcel.Id, Sim.Core.Town.Zone.Commercial) ? "use.noNewShared" : "use.noNewNote"), Action = BusinessWhere.SeeEstate(ctx) });
                    else ZoningViews.AddReadyRows(ctx, ready, parcel.Id);
                    land.InsertRange(1, ready.Lines);
                }
                vm.Lines.InsertRange(0, land);
                ZoningViews.AddFieldRows(ctx, vm, tileId); // land value, families waiting, a ready plot, from the Township
                AddPeopleRows(ctx, vm, Sim.Core.People.OrderTargetKind.Field, tileId);
                vm.Actions.Add(ActionVm.Open("sow", ctx.Strings.Get("action.sow"), new SheetRequest("Sow", tileId)));
                if (OrchardRules.On(sim)) vm.Actions.Add(OrchardSheet.PlantAction(ctx, tileId)); // from the Hamlet (ADR 0090 §2)
                return vm;
            }

            CropDef def = defs.Farm.Crops[crop.Def];
            string cropName = ctx.Strings.Get(def.NameKey);
            long grace = defs.Farm.Farm.ReadyGraceSeconds;
            vm.Icon = def.Id;
            if (def.Fodder)
            {
                // Cut every morning for your animals (spec 012 §3.8b, §7): no harvest, no pests, no ready marker; Clear ends it.
                FeedingReport fed = sim.State.Livestock.LastFeeding;
                vm.Title = ctx.Strings.Get("fodder.title", "crop", cropName);
                vm.Lines.Add(new LineVm(ctx.Strings.Get("fodder.cutRow"), ctx.Strings.Get("fodder.cut", "kg", ctx.Fmt.Kg(FodderView.CutPerDay(sim, crop))), "fodderCut", tileId));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("fodder.morning"), ctx.Strings.Get("fodder.morningValue", "eaten", ctx.Fmt.Kg(fed.GreenOwn), "sold", ctx.Fmt.Kg(fed.GreenSold)), "fodderCut", tileId));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("fodder.till"), ctx.Strings.Get("season." + Calendar.SeasonAt(crop.ReadyAt - 1, sim.Clock).ToString().ToLowerInvariant())));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.care"), ctx.Rating(sim.State.Farm.CareRatio), "care", tileId));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.water"), ctx.Rating(crop.WaterRate), "water", tileId));
                LineVm stand = LandValueViews.AcreRow(ctx, tileId);
                if (stand != null) vm.Lines.Add(stand);
                AddPeopleRows(ctx, vm, Sim.Core.People.OrderTargetKind.Field, tileId);
                vm.Actions.Add(ActionVm.Open("shed", ctx.Strings.Get("fodder.toShed"), new SheetRequest("Tile", LivestockRules.Defs(sim).Livestock.ShedTile)));
                vm.Actions.Add(ActionVm.Checked(ctx, "clear", ctx.Strings.Get("action.clear"), null, ActionKind.Danger, at => new ClearField(at, tileId)));
                return vm;
            }
            if (crop.State == CropState.Growing)
            {
                vm.Title = ctx.Strings.Get("field.growing", "crop", cropName);
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.timeLeft"), ctx.Fmt.Duration(System.Math.Max(0, crop.ReadyAt - ctx.Now)), "timeLeft", tileId));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.care"), ctx.Rating(sim.State.Farm.CareRatio), "care", tileId));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.water"), ctx.Rating(crop.WaterRate), "water", tileId));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.weather"), ctx.Rating(crop.WeatherRate), "weather", tileId));
                if (crop.Outbreak != Outbreak.None)
                    vm.Lines.Add(new LineVm(ctx.Strings.Get("field.pests"), ctx.Strings.Get(crop.Spray == SprayState.None ? "field.pestsFound" : "field.pestsSprayed")));
                else if (crop.Spray != SprayState.None) vm.Lines.Add(new LineVm(ctx.Strings.Get("field.pests"), ctx.Strings.Get("field.pestsSprayed")));
                vm.Actions.Add(ActionVm.Checked(ctx, "spray", ctx.Strings.Get("action.spray"), null, ActionKind.Primary, at => new Spray(at, tileId)));
            }
            else
            {
                long left = crop.ReadyAt + grace - ctx.Now;
                vm.Title = ctx.Strings.Get("field.ready", "crop", cropName);
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.yield"), ctx.Fmt.Kg(crop.HarvestGrams), "yield", tileId));
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.waits"),
                    left > 0 ? ctx.Strings.Get("field.spoilsIn", "time", ctx.Fmt.Duration(left)) : ctx.Strings.Get("field.spoiling"), "spoils", tileId));
                // Harvest takes what fits the store and leaves the rest standing (ADR 0105); with all of it fitting it is the plain harvest.
                long all = crop.HarvestGrams, part = System.Math.Min(all, Store.Fits(ctx.Sim, ctx.Sim.Config.Game.Farm.Crops[crop.Def].OutputGood));
                if (crop.TakenGrams > 0)
                    vm.Lines.Add(new LineVm(ctx.Strings.Get("field.taken"), ctx.Fmt.Kg(crop.TakenGrams), "yield", tileId));
                ActionVm store = ActionVm.Checked(ctx, "harvest", ctx.Strings.Get("action.harvest"),
                    part < all ? ctx.Strings.Get("field.harvestPart", "part", ctx.Fmt.Kg(part), "all", ctx.Fmt.Kg(all)) : ctx.Fmt.Kg(all), ActionKind.Primary,
                    at => new Harvest(at, tileId, Overflow.StorePart));
                vm.Actions.Add(store);
                if (part < all)
                    vm.Actions.Add(ActionVm.Checked(ctx, "harvestSell", ctx.Strings.Get("action.harvestSell"), null, ActionKind.Secondary,
                        at => new Harvest(at, tileId, Overflow.SellRestToTrader)));
            }
            LineVm worth = LandValueViews.AcreRow(ctx, tileId); // a cropped field too, so its Why? is always reachable (US-325)
            if (worth != null) vm.Lines.Add(worth);
            if (orchard != null) OrchardSheet.AddRows(ctx, vm, orchard, vm.Title); // the crop between the rows under the orchard's title
            AddPeopleRows(ctx, vm, Sim.Core.People.OrderTargetKind.Field, tileId);
            if (orchard != null) OrchardSheet.AddActions(ctx, vm, orchard);
            vm.Actions.Add(ActionVm.Checked(ctx, "clear", ctx.Strings.Get(orchard != null ? "orchard.clearCrop" : "action.clear"), null, ActionKind.Danger, at => new ClearField(at, tileId)));
            return vm;
        }

        private static SheetVm Unowned(ViewContext ctx, Tile tile, Parcel parcel)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            ParcelDef def = defs.Map.Parcels[parcel.Id];
            long price = LandRules.ParcelPrice(sim, parcel);
            long resale = Money.RoundToCoin(Money.MulRate(price, defs.Land.QuickSaleFactor));
            var vm = new SheetVm { Icon = "land", Title = ctx.Strings.Get(tile.Terrain == Terrain.Hill ? "land.titleHill" : "land.title"), Subtitle = ctx.Strings.Plural("land.acres", def.Tiles.Count) + (tile.Terrain == Terrain.Hill ? " · " + PeopleWords.Mid(ctx.Strings.Get("field.hill")) : "") };
            vm.Lines.Add(new LineVm(ctx.Strings.Get("land.price"), ctx.Fmt.Coins(price), "landPrice", tile.Id));
            LineVm value = LandValueViews.AcreRow(ctx, tile.Id); // from the Township (spec 024 §3.1)
            if (value != null) vm.Lines.Add(value);
            vm.Lines.Add(new LineVm(ctx.Strings.Get("land.cash"), ctx.Fmt.Coins(sim.State.Ledger.Cash), "cash"));
            vm.Lines.Add(new LineVm(ctx.Strings.Get("land.resale"), ctx.Fmt.Coins(resale), "resale", tile.Id));
            LineVm plan = ZoningViews.PlanRow(ctx, parcel.Id);
            if (plan != null) vm.Lines.Add(plan);
            vm.Actions.Add(ActionVm.Checked(ctx, "buy", ctx.Strings.Get("action.buy"), ctx.Fmt.Coins(price), ActionKind.Primary, at => new BuyParcel(at, def.Id)));
            // With a bank loan secured by the land it buys (ADR 0028, ADR 0043 §5).
            int bank = sim.State.Credit == null ? -1 : LandLoanSheet.Bank(sim);
            if (bank >= 0)
            {
                long loan = LandLoanSheet.Loan(sim, bank, price);
                // The land itself must be buyable (next to yours, …); only the cash is what the loan solves.
                RejectReason why = sim.Preview(new BuyParcel(ctx.Now, def.Id)).Reason;
                bool landOk = why == RejectReason.None || why == RejectReason.InsufficientFunds;
                bool can = landOk && loan >= defs.Credit.Lenders[bank].MinAmount;
                string reason = !landOk ? ctx.Reject(why) : can ? null : ctx.Strings.Get("land.noBankLoan");
                vm.Actions.Add(new ActionVm("buyLoan", ctx.Strings.Get("land.buyLoan"), can ? ctx.Strings.Get("land.buyLoanDetail", "down", ctx.Fmt.Coins(price - loan)) : null,
                    ActionKind.Open, can, reason, null, new SheetRequest("LandLoan", tile.Id)));
            }
            return vm;
        }

        /// <summary>A place in the village centre (spec 010 §3.3): what it is, and the chemist's and the dealer's own actions.</summary>
        private static SheetVm Place(ViewContext ctx, Tile tile)
        {
            Simulation sim = ctx.Sim;
            string kind = "house";
            string id = kind;
            foreach (PlaceDef p in sim.Config.Game.Map.Places) if (p.Tile == tile.Id) { kind = p.Kind; id = p.Id; }
            // Each old house's screen shows its own house (spec 032 §3.12).
            var vm = new SheetVm { Icon = "place_" + (kind == "old_house" ? id : kind), Title = ctx.Strings.Get("place." + kind), Subtitle = ctx.Strings.Get("place." + kind + ".line") };
            if (kind == "chemist")
                vm.Actions.Add(ActionVm.Checked(ctx, "medicine", ctx.Strings.Get("place.chemist.buy"),
                    ctx.Fmt.Coins(MarketRules.Indexed(sim, sim.Config.Game.Farm.Founder.MedicineCost)), ActionKind.Primary, at => new BuyMedicine(at)));
            if (kind == "dealer") vm.Actions.Add(ActionVm.Open("buyInputs", ctx.Strings.Get("place.dealer.buy"), new SheetRequest("BuyInputs", 0)));
            if (kind == "dairy") Dairy(ctx, vm);
            if (kind == "school_plot") SchoolSheet.Fill(ctx, vm); // spec 018 §7
            if (kind == "spare_plot") SecondarySheet.Fill(ctx, vm); // spec 036 §3.6, US-313
            if (StationSheet.OfPlot(kind) >= 0) StationSheet.Fill(ctx, vm, StationSheet.OfPlot(kind)); // spec 043 §3.1, US-314
            if (kind == "embankment_plot") EmbankmentSheet.Fill(ctx, vm); // spec 043 §3.3, US-318
            if (kind == "solar_plot") SolarSheet.Fill(ctx, vm); // spec 049 §3.4, US-350
            if (kind == "college_plot") CollegeSheet.Fill(ctx, vm); // spec 049 §3.2, US-348
            if (kind == "hospital_plot") HospitalSheet.Fill(ctx, vm); // spec 049 §3.3, US-349
            if (kind == "council_hall") { Mayor.HallRow(ctx, vm); RoadSheet.Fill(ctx, vm); RoadWayViews.HallSection(ctx, vm); HighwaySheet.HallSection(ctx, vm); RivalSheet.HallSection(ctx, vm); } // spec 023 §3.3, spec 039
            if (kind == MallSheets.Place) MallSheets.FillPlot(ctx, vm); // spec 051 §3.1, US-354
            if (kind == ItSheets.Place) ItSheets.FillPlot(ctx, vm); // spec 051 §3.5, US-355
            if (kind == ExportSheets.Place) ExportSheets.FillPlot(ctx, vm); // spec 052 §3.1, US-356
            if (kind == "clinic_plot") ClinicSheet.Fill(ctx, vm); // spec 023 §3.1, US-148
            if (kind == "quarters_plot") ClinicSheet.FillQuarters(ctx, vm);
            if (Sim.Core.Town.UtilityRules.OfPlot(sim, kind) >= 0) UtilitySheet.Fill(ctx, vm, Sim.Core.Town.UtilityRules.OfPlot(sim, kind)); // spec 025 §3.1, US-144
            if (CivicSheet.OfPlot(kind) >= 0) CivicSheet.Fill(ctx, vm, CivicSheet.OfPlot(kind)); // spec 023 §3.7, US-148 part 2
            RepairViews.Add(ctx, vm, kind); // spec 046 §7: the building's condition and its big repair
            if (kind == "college_plot") CollegeSheet.AddRoll(ctx, vm, tile.Id); // who is studying, below its condition and repair
            EnlargeSheet.Add(ctx, vm, kind); // spec 047 §3.5: how full it is, first
            if (sim.Config.Game.Shops != null && tile.Id == sim.Config.Game.Shops.SquareTile) { SquareView.AddPitches(ctx, vm); FestivalSheet.Section(ctx, vm, Sim.Core.Definitions.FestivalDef.Square); } // the square's pitches (spec 017 §3.4) and its festival (spec 026 §3.1)
            return vm;
        }

        /// <summary>
        /// The dairy co-op (ADR 0061, US-206), laid out like the Orders and Store sheets (owner's US-206 review): a row per milk with
        /// its picture, its price a litre by fat and, under it, your animals giving it (or when cattle come); what it collected from
        /// you this morning; and a picture button to your cattle yard.
        /// </summary>
        private static void Dairy(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var str = ctx.Strings;
            LivestockDefs defs = sim.Config.Game.Livestock;
            if (defs == null) return;
            Sim.Core.Livestock.LivestockState s = sim.State.Livestock;
            bool open = Sim.Core.Livestock.LivestockRules.Unlocked(sim);
            vm.Icon = "milk"; // the co-op's milk can fills the header's picture like the Store's sack
            for (int k = 0; k < defs.Animals.Count; k++)
            {
                AnimalDef a = defs.Animals[k];
                if (a.Draught) continue; // the co-op buys milk: bullocks give none
                long perLitre = (Sim.Core.Livestock.LivestockRules.MilkPrice(sim, k) * Sim.Core.Maths.Fixed.FromInt(100)).RoundToLong();
                int owned = 0, milking = 0;
                foreach (Sim.Core.Livestock.Animal x in s.Animals)
                {
                    if (x.Kind != k) continue;
                    owned++;
                    if (x.Stage == Sim.Core.Livestock.AnimalStage.Milking) milking++;
                }
                var line = new LineVm(str.Get("dairy.milk", "animal", str.Get(a.NameKey)),
                    str.Get("dairy.priceValue", "fat", ctx.Fmt.Decimal1(a.FatPercent), "amount", ctx.Fmt.Paise(perLitre)), "milkPrice", k) { Icon = "animal_" + a.Id };
                line.Note = !open ? str.Get("dairy.locked") : owned == 0 ? str.Get("dairy.noneYet") : str.Get("dairy.yours", "n", ctx.Fmt.Integer(owned), "milking", ctx.Fmt.Integer(milking));
                line.NoteTone = open && milking > 0 ? Tone.Good : Tone.Plain;
                vm.Lines.Add(line);
            }
            if (open)
                vm.Lines.Add(new LineVm(str.Get("dairy.today"), s.LastMilkMl > 0
                    ? str.Get("dairy.collected", "milk", ctx.Fmt.Litres(s.LastMilkMl - s.LastHomeMl), "amount", ctx.Fmt.Coins(s.LastMilkAmount))
                    : str.Get("dairy.nothingYet"), s.LastMilkMl > 0 ? "milkToday" : null, 0));
            int acre = -1;
            for (int i = 0; i < sim.State.Land.Tiles.Count && acre < 0; i++) if (sim.State.Land.Tiles[i].Terrain == Terrain.Cattle) acre = i;
            if (acre < 0) return;
            string detail = !open ? str.Get("dairy.yardLocked")
                : s.Animals.Count > 0 ? str.Plural("dairy.yardAnimals", s.Animals.Count)
                : Sim.Core.Livestock.LivestockRules.Shed(sim) != null ? str.Get("dairy.yardBuy") : str.Get("dairy.yardBuild");
            ActionVm yard = ActionVm.Open("cattleYard", str.Get("dairy.yourYard"), new SheetRequest("Tile", acre), detail);
            yard.Icon = "animal_buffalo";
            vm.Lines.Add(new LineVm(null, null) { Buttons = new System.Collections.Generic.List<ActionVm> { yard } });
        }

        /// <summary>A watchman's post beside this road acre (ADR 0380), its page with a way to the road's own; null with none.</summary>
        private static SheetVm WatchPost(ViewContext ctx, Tile tile)
        {
            if (!Sim.Core.Town.CivicRules.On(ctx.Sim)) return null;
            int i = Sim.Core.Town.WatchPostRules.At(ctx.Sim, tile.Id);
            if (i < 0) return null;
            var vm = new SheetVm();
            CivicSheet.Fill(ctx, vm, i);
            vm.Title = WatchPostSheet.Name(ctx, i);
            vm.Lines.Add(new LineVm(ctx.Strings.Get("watch.road"), WatchPostSheet.RoadName(ctx, tile.Id)) { Action = ActionVm.Open("road", ctx.Strings.Get("action.see"), new SheetRequest("Tile", tile.Id, WatchPostSheet.RoadArg)) });
            return vm;
        }

        /// <summary>The road's own page on an acre with a watchman's post beside it.</summary>
        public static SheetVm Road(ViewContext ctx, int tileId) { return VillageLand(ctx, ctx.Sim.State.Land.Tiles[tileId]); }

        /// <summary>The village's own land (spec 010): a road acre, the commons, the river bank. Never for sale, never priced.</summary>
        private static SheetVm VillageLand(ViewContext ctx, Tile tile)
        {
            string key = tile.Terrain == Terrain.Road ? "road" : tile.Terrain == Terrain.Commons ? "commons" : tile.Terrain == Terrain.River ? "river" : tile.Terrain == Terrain.Scrub ? "scrub"
                : tile.Terrain == Terrain.Lane ? (Sim.Core.Town.LaneRules.Built(ctx.Sim, tile.Id) ? "laneBuilt" : "lane") : tile.Terrain == Terrain.Highway ? "highway" : tile.Terrain == Terrain.Forest ? "forest" : tile.Terrain == Terrain.Estate ? "estate" : "bank";
            var vm = new SheetVm { Icon = key == "forest" ? "scrub" : key == "estate" ? "plot_sign" : key == "highway" ? "road" : key, Title = ctx.Strings.Get("village." + key), Subtitle = ctx.Strings.Get("village." + key + ".line") };
            if (key == "lane") LaneSheet.Fill(ctx, vm, tile.Id);
            RoadWayViews.Fill(ctx, vm, tile.Id); // one of the six roads: its name, condition and petition (spec 039), after a lane's own part
            HighwaySheet.MainRoadRow(ctx, vm, tile.Id); // the junction's terminal stands on the main road's last acre (spec 040 §3.5)
            HighwaySheet.Fill(ctx, vm, tile.Id); // the highway acre of the junction is its sheet (spec 040 §3.5)
            return vm;
        }

        /// <summary>Land that is closed (spec 025 §3.4): the ring until the Township, the hills until they open. No price, no buy.</summary>
        private static SheetVm ClosedLand(ViewContext ctx, Tile tile)
        {
            bool hills = ctx.Sim.Config.Game.Map.Parcels[tile.ParcelId].Opens == "hills";
            return new SheetVm { Icon = "field", Title = ctx.Strings.Get(hills ? "closed.hills" : "closed.ring"), Subtitle = ctx.Strings.Get(hills ? "closed.hills.line" : "closed.ring.line") };
        }

        /// <summary>A neighbour's farm not for sale yet (spec 010 §3.7): whose it is, its size and soil, and no price.</summary>
        private static SheetVm NotForSale(ViewContext ctx, Tile tile, Parcel parcel)
        {
            GameDefs defs = ctx.Sim.Config.Game;
            ParcelDef def = defs.Map.Parcels[parcel.Id];
            string name = def.OwnerKey != null ? ctx.Strings.Get(def.OwnerKey) : ctx.Strings.Get("land.neighbour");
            // The size goes in the subtitle: a number on a row would need a Why? (ADR 0043), and there's nothing to explain.
            var vm = new SheetVm { Icon = "field", Title = ctx.Strings.Get("land.ownerFarm", "name", name),
                Subtitle = ctx.Strings.Get("land.notForSale") + " · " + ctx.Strings.Plural("land.acres", def.Tiles.Count) };
            vm.Lines.Add(new LineVm(ctx.Strings.Get("land.soil"), ctx.Strings.Get(defs.Soils[tile.Soil].NameKey)));
            LineVm plan = ZoningViews.PlanRow(ctx, parcel.Id);
            if (plan != null) vm.Lines.Add(plan);
            return vm;
        }

        private static SheetVm Yard(ViewContext ctx)
        {
            var vm = new SheetVm { Icon = HomeView.Picture(ctx.Sim), Title = ctx.Strings.Get("yard.title"), Subtitle = ctx.Strings.Get("yard.subtitle") }; // your home as it stands (US-290)
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;

            long used = Store.UsedGrams(sim), capacity = Store.CapacityGrams(sim);
            var store = new LineVm(s.Get("yard.store"), s.Get("store.fill", "used", ctx.Fmt.Kg(used), "capacity", ctx.Fmt.Kg(capacity)), "store")
                { Icon = "hut", Action = ActionVm.Open("store", s.Get("action.open"), new SheetRequest("Store", 0)) };
            if (used >= capacity) { store.Note = s.Get("yard.storeFull"); store.NoteTone = Tone.Warn; }
            vm.Lines.Add(store);

            int pumped = IrrigationRules.Running(sim, 1) ? sim.State.Irrigation.PumpAcres.Count : 0;
            int well = pumped > 0 ? sim.State.Irrigation.PumpAcres[0] : sim.Config.Game.Land.WellTiles[0];
            vm.Lines.Add(new LineVm(s.Get("yard.well"), Watered(ctx), "yardWell")
                { Icon = "well", Action = ActionVm.Open("well", s.Get("yard.seeField"), new SheetRequest("ShowTile", well)) });

            foreach (GardenBed bed in sim.State.Farm.Beds) vm.Lines.Add(BedRow(ctx, bed));
            return vm;
        }

        /// <summary>"Waters 2 fields by bucket", or "Its pump waters 4 fields" while the pump runs.</summary>
        internal static string Watered(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (IrrigationRules.Running(sim, 1) && sim.State.Irrigation.PumpAcres.Count > 0) return ctx.Strings.Plural("yard.wellPump", sim.State.Irrigation.PumpAcres.Count);
            int n = 0;
            foreach (int t in sim.Config.Game.Land.WellTiles)
                if (sim.State.Land.Parcels[sim.State.Land.Tiles[t].ParcelId].Owned && !IrrigationRules.Pumped(sim, t)) n++;
            return ctx.Strings.Plural("yard.wellBucket", n);
        }

        /// <summary>One bed on the yard's sheet: what it is doing and the one thing to do there (a ready bed is picked at once).</summary>
        private static LineVm BedRow(ViewContext ctx, GardenBed bed)
        {
            var s = ctx.Strings;
            var open = new SheetRequest("Bed", bed.Id);
            string id = "bed:" + bed.Id, label = s.Get("yard.bed", "n", bed.Id.ToString());
            if (bed.State == BedState.Empty)
            {
                bool rested = bed.RemainingGrams <= 0;
                return new LineVm(label, s.Get(rested ? "yard.bedRested" : "yard.bedEmpty"), "gardenSeason", bed.Id)
                    { Icon = "bed_empty", Action = ActionVm.Open(id, s.Get(rested ? "action.see" : "action.sow"), open) };
            }
            GardenCropDef crop = ctx.Sim.Config.Game.Farm.GardenCrops[bed.Crop];
            string name = s.Get(crop.NameKey), picture = ctx.Sim.Config.Game.Market.Goods[crop.Good].Id;
            if (bed.State == BedState.Growing)
                return new LineVm(label, s.Get("yard.bedGrowing", "crop", name, "time", ctx.Fmt.Duration(System.Math.Max(0, bed.ReadyAt - ctx.Now))), "gardenSeason", bed.Id)
                    { Icon = picture, Action = ActionVm.Open(id, s.Get("action.see"), open) };
            long bedId = bed.Id, grams = System.Math.Min(crop.HarvestGrams, bed.RemainingGrams);
            return new LineVm(label, s.Get("yard.bedReady", "crop", name), "gardenSeason", bed.Id)
            {
                Icon = picture,
                Action = ActionVm.Checked(ctx, id, s.Get("yard.pick", "kg", ctx.Fmt.Kg(grams)), null, ActionKind.Primary, at => new PickGarden(at, bedId, Overflow.StoreOnly)),
            };
        }

        /// <summary>The kitchen-garden bed sheet (spec 003 §3.13).</summary>
        public static SheetVm ForBed(ViewContext ctx, long bedId)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            GardenBed bed = sim.State.Farm.Beds.Find(b => b.Id == bedId);
            var vm = new SheetVm { Icon = "garden", Title = ctx.Strings.Get("garden.title", "n", bedId.ToString()) };
            long season = defs.Farm.Farm.GardenSeasonOutputGrams;
            vm.Lines.Add(new LineVm(ctx.Strings.Get("garden.season"),
                ctx.Strings.Get("garden.seasonValue", "picked", ctx.Fmt.Kg(season - bed.RemainingGrams), "total", ctx.Fmt.Kg(season)), "gardenSeason", bedId));
            if (bed.State == BedState.Empty)
            {
                vm.Subtitle = ctx.Strings.Get(bed.RemainingGrams <= 0 ? "garden.rested" : "garden.empty");
                // One row per crop with its own Sow button (owner feedback, device run 2: the full-height sheet reads as a list).
                foreach (GardenCropDef crop in defs.Farm.GardenCrops)
                {
                    GardenCropDef c = crop;
                    var line = new LineVm(ctx.Strings.Get(c.NameKey), ctx.Strings.Get("garden.readyIn", "time", ctx.Fmt.Duration(c.GrowthMinutes * 60L)), "gardenCrop", IndexOf(defs.Farm.GardenCrops, c))
                    { Icon = ctx.Sim.Config.Game.Market.Goods[c.Good].Id };
                    line.Action = ActionVm.Checked(ctx, "sow:" + c.Id, ctx.Strings.Get("action.sow"), null, ActionKind.Primary, at => new SowGarden(at, bedId, c.Id));
                    vm.Lines.Add(line);
                }
                return vm;
            }
            GardenCropDef growing = defs.Farm.GardenCrops[bed.Crop];
            string cropName = ctx.Strings.Get(growing.NameKey);
            vm.Icon = growing.Id;
            if (bed.State == BedState.Growing)
            {
                vm.Subtitle = ctx.Strings.Get("garden.growing", "crop", cropName);
                vm.Lines.Add(new LineVm(ctx.Strings.Get("field.timeLeft"), ctx.Fmt.Duration(System.Math.Max(0, bed.ReadyAt - ctx.Now)), "bedTime", bedId));
                return vm;
            }
            vm.Subtitle = ctx.Strings.Get("garden.ready", "crop", cropName);
            long grams = System.Math.Min(growing.HarvestGrams, bed.RemainingGrams);
            vm.Actions.Add(ActionVm.Checked(ctx, "pick", ctx.Strings.Get("action.pick"), ctx.Fmt.Kg(grams), ActionKind.Primary, at => new PickGarden(at, bedId, Overflow.StoreOnly)));
            return vm;
        }

        /// <summary>The tree sheet for a slot (spec 003 §3.12): plant a sapling, or pick and remove.</summary>
        public static SheetVm ForSlot(ViewContext ctx, long slotId)
        {
            Simulation sim = ctx.Sim;
            GameDefs defs = sim.Config.Game;
            TreeSlot slot = sim.State.Land.Slots.Find(s => s.Id == slotId);
            Tree tree = sim.State.Farm.TreeIn(slotId);
            var vm = new SheetVm { Icon = "tree", Title = ctx.Strings.Get(slot.Kind == SlotKind.Yard ? "slot.yard" : "slot.edge") };
            if (tree == null)
            {
                vm.Subtitle = ctx.Strings.Get("slot.empty");
                if (slot.Kind == SlotKind.FieldEdge) vm.Lines.Add(new LineVm(ctx.Strings.Get("slot.shade"), ctx.Strings.Get("slot.shadeNote")));
                // One row per tree: when it fruits and how long it grows, with its own Plant button and price.
                foreach (TreeDef def in defs.Farm.Trees)
                {
                    if (def.HillOnly) continue; // an apple needs a whole hill acre (the orchard sheet), not a yard or field-edge slot
                    TreeDef d = def;
                    long cost = MarketRules.Value(sim, d.SaplingGood, 1, MarketRules.InputPrice(sim, d.SaplingGood));
                    var line = new LineVm(ctx.Strings.Get(d.NameKey),
                        ctx.Strings.Get("slot.treeInfo", "seasons", SeasonsText(ctx, d.FruitingSeasons), "time", ctx.Fmt.Duration(d.GrowthSeconds)), "sapling", IndexOf(defs.Farm.Trees, d))
                    { Icon = defs.Market.Goods[d.FruitGood].Id };
                    line.Action = ActionVm.Checked(ctx, "plant:" + d.Id, ctx.Strings.Get("action.plant"), ctx.Fmt.Coins(cost), ActionKind.Primary,
                        at => new PlantTree(at, slotId, d.Id));
                    vm.Lines.Add(line);
                }
                return vm;
            }

            TreeDef treeDef = defs.Farm.Trees[tree.Def];
            vm.Icon = treeDef.Id;
            vm.Title = ctx.Strings.Get(treeDef.NameKey);
            if (tree.State == TreeState.Growing)
            {
                vm.Subtitle = ctx.Strings.Get("tree.growing");
                vm.Lines.Add(new LineVm(ctx.Strings.Get("tree.matures"), ctx.Fmt.Duration(System.Math.Max(0, tree.PlantedAt + treeDef.GrowthSeconds - ctx.Now)), "treeMatures", slotId));
            }
            else
            {
                vm.Subtitle = ctx.Strings.Get(tree.RipeGrams > 0 ? "tree.ripe" : "tree.mature");
                vm.Lines.Add(new LineVm(ctx.Strings.Get("tree.fruits"), SeasonsText(ctx, treeDef.FruitingSeasons)));
            }
            AddPeopleRows(ctx, vm, Sim.Core.People.OrderTargetKind.Tree, slotId);
            vm.Lines.Add(new LineVm(ctx.Strings.Get("tree.cost"), ctx.Fmt.Coins(tree.Cost), "payback", slotId));
            vm.Lines.Add(new LineVm(ctx.Strings.Get("tree.returns"), ctx.Fmt.Coins(tree.Returns), "payback", slotId));
            TreePayback pay = TreeRules.Payback(sim, tree);
            string payback = pay.PaidBack ? ctx.Strings.Get("tree.paidBack", "season", SeasonName(ctx, pay.Season.Value))
                : pay.Season.HasValue ? ctx.Strings.Get("tree.paysBack", "season", SeasonName(ctx, pay.Season.Value)) : ctx.Strings.Get("tree.neverPaysBack");
            vm.Lines.Add(new LineVm(ctx.Strings.Get("tree.payback"), payback, "payback", slotId));
            if (tree.RipeGrams > 0)
                vm.Actions.Add(ActionVm.Checked(ctx, "pickFruit", ctx.Strings.Get("action.pick"), ctx.Fmt.Kg(tree.RipeGrams), ActionKind.Primary,
                    at => new PickFruit(at, slotId, Overflow.StoreOnly)));
            vm.Actions.Add(ActionVm.Checked(ctx, "removeTree", ctx.Strings.Get("action.removeTree"), null, ActionKind.Danger, at => new RemoveTree(at, slotId)));
            return vm;
        }

        /// <summary>The labour quarters (ADR 0040): its hut places, who lives in each, and the button to build one.</summary>
        private static SheetVm Quarters(ViewContext ctx, Tile tile)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.People.PeopleState p = sim.State.People;
            int places = sim.Config.Game.People == null ? 0 : sim.Config.Game.People.HutPlacesPerAcre;
            var vm = new SheetVm { Icon = "hand_hut", Title = ctx.Strings.Get("quarters.title"), Subtitle = ctx.Strings.Get("quarters.subtitle", "n", ctx.Fmt.Integer(places)) };
            if (p == null) return vm;
            int n = 0;
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (!Sim.Core.People.PeopleRules.IsHandHut(sim, b) || b.TileId != tile.Id) continue;
                Sim.Core.People.Hand who = p.Hands.Find(h => h.HutId == b.Id);
                var line = new LineVm(ctx.Strings.Get("quarters.place", "n", ctx.Fmt.Integer(++n)),
                    who == null ? ctx.Strings.Get("people.hutEmpty") : ctx.Strings.Get("people.hutLives", "name", PeopleWords.Name(ctx, who.Name)));
                if (who != null) line.Action = ActionVm.Open("hand:" + who.Id, ctx.Strings.Get("action.see"), new SheetRequest("Hand", who.Id));
                vm.Lines.Add(line);
            }
            foreach (Sim.Core.People.Construction c in p.Constructions)
                if (c.TileId == tile.Id)
                    vm.Lines.Add(new LineVm(ctx.Strings.Get("quarters.place", "n", ctx.Fmt.Integer(++n)), ctx.Strings.Get("people.hutReadyIn", "time", ctx.Fmt.Duration(c.ReadyAt - ctx.Now)), "hut"));
            if (sim.State.Citizens != null)
            {
                HomesteadSheet.AddHouses(ctx, vm, tile.Id); // houses share the quarters' places (spec 014 §3.4)
                n += Sim.Core.People.HouseRules.HousesOn(sim, tile.Id);
            }
            while (n < places) vm.Lines.Add(new LineVm(ctx.Strings.Get("quarters.place", "n", ctx.Fmt.Integer(++n)), ctx.Strings.Get("quarters.free")));
            vm.Actions.Add(ActionVm.Open("buildHut", ctx.Strings.Get("people.buildHut"), new SheetRequest("HutPlacement", 0)));
            return vm;
        }

        /// <summary>On a field or tree: "Ramesh's orders" with the order or a button to give one (ADR 0039 §8).</summary>
        private static void AddPeopleRows(ViewContext ctx, SheetVm vm, Sim.Core.People.OrderTargetKind kind, long target)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.People.PeopleState p = sim.State.People;
            if (p == null) return;
            Sim.Core.People.Hand hand = PeopleWords.OrderHand(sim, kind, target);
            if (hand == null)
            {
                // Two or more hands and nobody has it yet: ask who (the order used to go to the first hand hired, always).
                if (p.Hands.Count < 2) return;
                var who = new LineVm(ctx.Strings.Get("field.handsOrders"), ctx.Strings.Get("field.noOrder"));
                who.Action = ActionVm.Open("order", ctx.Strings.Get("action.giveOrder"), new SheetRequest(OrderSheet.WhoSheet, target, kind == Sim.Core.People.OrderTargetKind.Tree ? "tree" : null));
                vm.Lines.Add(who);
                return;
            }
            Sim.Core.People.StandingOrder o = p.OrderFor(kind, target);
            string name = PeopleWords.Name(ctx, hand.Name);
            string whyKey = "order";
            long whyId = hand.Id;
            if (o != null) PeopleWords.OrderWhy(o, ctx.Sim, hand.Id, out whyKey, out whyId);
            var line = new LineVm(ctx.Strings.Get("field.handLooksAfter", "name", name),
                o == null ? ctx.Strings.Get("field.noOrder") : PeopleWords.OrderLines(ctx, o), whyKey, whyId);
            line.Action = ActionVm.Open("order", ctx.Strings.Get(o == null ? "action.giveOrder" : "action.changeOrder"),
                new SheetRequest("Order", target, kind == Sim.Core.People.OrderTargetKind.Tree ? "tree" : null));
            vm.Lines.Add(line);
        }

        internal static int IndexOf<T>(IReadOnlyList<T> list, T item) where T : class
        {
            for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], item)) return i;
            return -1;
        }

        internal static string SeasonName(ViewContext ctx, long period)
        {
            return ctx.Strings.Get("season." + ((Season)(int)(period % 4)).ToString().ToLowerInvariant());
        }

        /// <summary>"Winter", "Spring and Summer", "all seasons".</summary>
        internal static string SeasonsText(ViewContext ctx, IReadOnlyList<bool> seasons)
        {
            var names = new List<string>();
            for (int s = 0; s < 4; s++)
                if (seasons[s]) names.Add(ctx.Strings.Get("season." + ((Season)s).ToString().ToLowerInvariant()));
            if (names.Count == 4) return ctx.Strings.Get("seasons.all");
            string text = names[0];
            for (int i = 1; i < names.Count; i++)
                text = i == names.Count - 1 ? ctx.Strings.Get("seasons.list", "first", text, "second", names[i]) : text + ", " + names[i];
            return text;
        }
    }
}
