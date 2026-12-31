using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>Zoning and builders as the player reads them (US-142, spec 024 §3.3, Preview 7).</summary>
    public static class ZoningViews
    {
        public const string WaitingWhy = "familiesWaiting";

        public const string UseWhy = "landUse";
        public const string SheetKind = "LandUse";

        private static string UseName(ViewContext ctx, Zone use) { return ctx.Strings.Get("use." + (int)use); }

        private static string IdOf(ViewContext ctx, int parcelId) { return ctx.Sim.Config.Game.Map.Parcels[parcelId].Id; }

        /// <summary>The Use row at the top of an empty field of yours (spec 036 §3.2): what it is, whether it is in the plan, and its buttons. Null before the Township and on the inherited land, which never changes use.</summary>
        public static LineVm UseRow(ViewContext ctx, int parcelId)
        {
            Simulation sim = ctx.Sim;
            Parcel p = sim.State.Land.Parcels[parcelId];
            if (!LandUseRules.On(sim) || p.Protected) return null;
            var s = ctx.Strings;
            string value = s.Get("use.value", "use", UseName(ctx, LandUseRules.UseOf(sim, parcelId)), "acres", s.Plural("land.acres", sim.Config.Game.Map.Parcels[parcelId].Tiles.Count),
                "plan", s.Get(p.InPlan ? "use.inPlan" : "use.outPlan"));
            return new LineVm(s.Get("use.row"), value, UseWhy, parcelId)
            {
                Action = new ActionVm("use", s.Get("action.useChange"), null, ActionKind.Secondary, true, null, null, new SheetRequest(SheetKind, parcelId)),
                Also = p.InPlan || LandUseRules.CanWiden(sim, parcelId) != RejectReason.None ? null : Widen(ctx, parcelId),
            };
        }

        private static ActionVm Widen(ViewContext ctx, int parcelId)
        {
            string id = IdOf(ctx, parcelId);
            return ActionVm.Checked(ctx, "widen", ctx.Strings.Get("action.widen"), null, ActionKind.Secondary, at => new WidenTownPlan(at, id));
        }

        /// <summary>The Town plan row of land that isn't yours, with Widen plan when it touches the plan (the chair may take it in); null otherwise.</summary>
        public static LineVm PlanRow(ViewContext ctx, int parcelId)
        {
            if (!LandUseRules.On(ctx.Sim) || LandUseRules.CanWiden(ctx.Sim, parcelId) != RejectReason.None) return null;
            return new LineVm(ctx.Strings.Get("plan.row"), ctx.Strings.Get("plan.outside"), UseWhy, parcelId) { Action = Widen(ctx, parcelId) };
        }

        /// <summary>Under an empty field of yours from the Township: its land value, and the families waiting on Homes land.</summary>
        public static void AddFieldRows(ViewContext ctx, SheetVm vm, int tileId)
        {
            Simulation sim = ctx.Sim;
            if (!ZoningRules.On(sim)) return;
            var s = ctx.Strings;
            Tile tile = sim.State.Land.Tiles[tileId];
            Parcel parcel = sim.State.Land.Parcels[tile.ParcelId];
            LineVm value = LandValueViews.AcreRow(ctx, tileId);
            if (value != null) vm.Lines.Add(value);
            if (parcel.Protected) return; // the inherited land is never sold, so never zoned
            Zone use = ZoningRules.ZoneOf(parcel);
            if (use == Zone.Residential)
            {
                vm.Lines.Add(new LineVm(s.Get("zone.housesNote"), null));
                vm.Lines.Add(new LineVm(s.Get("zone.waiting"), s.Get("zone.waitingValue", "n", ctx.Fmt.Integer(TownshipRules.State(sim).TurnedAway), "of", ctx.Fmt.Integer(ZoningRules.Need(sim, parcel.Id))), WaitingWhy, parcel.Id));
                vm.Lines.Add(new LineVm(s.Get("zone.hint"), null));
            }
        }

        /// <summary>"Ready to build?" (spec 036 §3.4): the road, water and power, each done or with its next step.</summary>
        public static void AddReadyRows(ViewContext ctx, SheetVm vm, int parcelId)
        {
            var s = ctx.Strings;
            PlotNeed missing = LandUseRules.Missing(ctx.Sim, parcelId, PlotNeed.Road | PlotNeed.Power | PlotNeed.Water);
            vm.Lines.Add(LineVm.Header(s.Get("plot.header")));
            foreach ((PlotNeed need, string key) in new[] { (PlotNeed.Road, "road"), (PlotNeed.Water, "water"), (PlotNeed.Power, "power") })
            {
                bool ok = (missing & need) == 0;
                var line = new LineVm(s.Get("plot." + key), s.Get("plot." + key + (ok ? "Ok" : "No")));
                if (ok) line.Badge = s.Get("progress.doneTag");
                else { line.Note = s.Get("plot." + key + "Step"); line.NoteTone = need == PlotNeed.Power ? Tone.Plain : Tone.Warn; }
                vm.Lines.Add(line);
            }
        }

        /// <summary>
        /// Change use (spec 036 §3.2, Preview 2): the fee, then a row for each use with its own button, greyed with what blocks it. No buttons at the
        /// bottom. A parcel in the plan with nothing built can also be taken out of it.
        /// </summary>
        public static SheetVm UseSheet(ViewContext ctx, int parcelId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Parcel p = sim.State.Land.Parcels[parcelId];
            string id = IdOf(ctx, parcelId);
            Zone now = LandUseRules.UseOf(sim, parcelId);
            var vm = new SheetVm { Icon = "land", Title = s.Get("use.title"), Subtitle = s.Get("use.subtitle", "acres", s.Plural("land.acres", sim.Config.Game.Map.Parcels[parcelId].Tiles.Count), "use", UseName(ctx, now)) };
            long fee = now == Zone.Agricultural ? ZoningRules.Fee(sim, parcelId, Zone.Residential) : 0;
            vm.Lines.Add(new LineVm(s.Get("use.fee"), fee > 0 ? ctx.Fmt.Coins(fee) : s.Get("use.free"), UseWhy, parcelId));
            foreach (Zone use in new[] { Zone.Residential, Zone.Commercial, Zone.Industrial, Zone.Agricultural })
            {
                if (use == Zone.Agricultural && now == Zone.Agricultural) continue;
                bool estate = use == Zone.Industrial && LandUseRules.EstateOnly(sim); // new industry goes on the estate only (ADR 0379)
                if (estate && use != now)
                {
                    vm.Lines.Add(new LineVm(UseName(ctx, use), s.Get("use.estate")) { Note = s.Get("use.estateStays"), Action = BusinessWhere.SeeEstate(ctx) });
                    continue;
                }
                var line = new LineVm(UseName(ctx, use), s.Get(estate ? "use.estateNow" : "use.note." + (int)use));
                if (use == now) line.Badge = s.Get("use.now");
                else
                {
                    Zone to = use;
                    ActionVm choose = ActionVm.Checked(ctx, "use:" + (int)use, s.Get("action.choose"), null, ActionKind.Primary,
                        at => to == Zone.Agricultural ? (Command)new UnzoneParcel(at, id) : new ZoneParcel(at, id, to));
                    line.Action = choose.Enabled ? choose : choose.As(choose.Label, Blocked(ctx, parcelId, use) ?? choose.DisabledReason);
                }
                vm.Lines.Add(line);
            }
            if (p.InPlan && LandUseRules.CanNarrow(sim, parcelId) == RejectReason.None)
                vm.Lines.Add(new LineVm(s.Get("plan.row"), s.Get("plan.takeOutNote")) { Action = ActionVm.Checked(ctx, "narrow", s.Get("action.narrow"), null, ActionKind.Secondary, at => new NarrowTownPlan(at, id)) });
            return vm;
        }

        /// <summary>What stops a use, in words that say what to do; null to keep the sim's own reason.</summary>
        private static string Blocked(ViewContext ctx, int parcelId, Zone use)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            switch (ZoningRules.CanZone(sim, parcelId, use))
            {
                case RejectReason.NotInPlan: return s.Get("use.blocked.plan");
                case RejectReason.BufferTouches:
                    int by = LandUseRules.BufferBlocker(sim, parcelId, use);
                    Sim.Core.Business.Business emitter = sim.State.Businesses?.On(by);
                    SmokeSource src = emitter == null ? null : KilnSheet.Source(sim, Sim.Core.Business.BusinessRules.TypeOf(sim, emitter));
                    return src == null ? s.Get("use.blocked.touches", "what", Touching(ctx, by)) : s.Get("use.blocked.touchesEmits", "what", Touching(ctx, by), "reach", ctx.Fmt.Integer(src.Reach)); // spec 042 §3.3: the reason it is a buffer
                default: return null;
            }
        }

        /// <summary>What stands on the acre that blocks a use: "The school", "Kamla's family's house", "Your brick kiln" (spec 036 §3.4).</summary>
        private static string Touching(ViewContext ctx, int tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (tile == sim.Config.Game.School?.Tile) return s.Get("use.touch.school");
            if (tile == sim.Config.Game.Township?.Clinic?.Tile) return s.Get("use.touch.clinic");
            if (LandUseRules.UseOf(sim, sim.State.Land.Tiles[tile].ParcelId) == Zone.Industrial)
            {
                Sim.Core.Business.Business mine = sim.State.Businesses?.On(tile);
                return mine == null ? s.Get("use.touch.industry") : s.Get("use.touch.business", "kind", BusinessWords.InSentence(ctx, Sim.Core.Business.BusinessRules.TypeOf(sim, mine)));
            }
            Building b = sim.State.Land.Buildings.Find(y => y.TileId == tile && HouseRules.IsHouse(sim, y));
            Household x = b == null ? null : sim.State.Citizens?.Households.Find(h => h.HomeId == b.Id);
            return x == null ? s.Get("use.touch.home") : s.Get("use.touch.family", "family", TownWords.Household(ctx, x));
        }

        /// <summary>The Builders section of the Town sheet, once there is something to say.</summary>
        public static void TownRows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!ZoningRules.On(sim)) return;
            TownshipState t = TownshipRules.State(sim);
            if (t.BuilderHomes == 0 && t.TurnedAway == 0) return;
            var s = ctx.Strings;
            int homes = 0, families = 0;
            foreach (Building b in sim.State.Land.Buildings) if (b.Builders) homes++;
            foreach (Household x in sim.State.Citizens.Households) if (HouseholdRules.InBuildersHome(sim, x)) families++;
            vm.Lines.Add(LineVm.Header(s.Get("builders.header")));
            vm.Lines.Add(new LineVm(s.Get("builders.homes"), ctx.Fmt.Integer(homes), WaitingWhy, -1) { Icon = "family_house" });
            UpgradeSheet.TownRows(ctx, vm);
            vm.Lines.Add(new LineVm(s.Get("builders.families"), ctx.Fmt.Integer(families), WaitingWhy, -1));
            vm.Lines.Add(new LineVm(s.Get("builders.familiesNote"), null));
            vm.Lines.Add(new LineVm(s.Get("builders.waiting"), ctx.Fmt.Integer(t.TurnedAway), WaitingWhy, -1));
        }

        /// <summary>A parcel builders bought: whose homes, and how many families live there.</summary>
        public static SheetVm BuildersAcre(ViewContext ctx, Tile tile, Parcel parcel)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ParcelDef def = sim.Config.Game.Map.Parcels[parcel.Id];
            int homes = 0, families = 0;
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (!b.Builders || sim.State.Land.Tiles[b.TileId].ParcelId != parcel.Id) continue;
                homes++;
                foreach (Household x in sim.State.Citizens.Households) if (x.HomeId == b.Id) families++;
            }
            var vm = new SheetVm { Icon = "family_house", Title = s.Get("builders.acreTitle"), Subtitle = s.Get("builders.acreSubtitle", "acres", s.Plural("land.acres", def.Tiles.Count)) };
            Sim.Core.Town.BuildProject making = sim.State.Township.Projects.Find(x => x.Owner == Sim.Core.Town.BuildProject.Builders && x.Parcel == parcel.Id); // spec 025 §3.2
            if (making != null)
                vm.Lines.Add(new LineVm(s.Get("build.buildersStatus"), making.Working ? s.Get("build.buildingLeft", "time", ctx.Fmt.Duration(making.ReadyAt - ctx.Now)) : s.Get("build.waitingFor", "good", BuildingSheet.Good(ctx, Sim.Core.Town.ConstructionRules.Missing(sim, making))), "build", making.Id * 100 + BuildingSheet.Status));
            vm.Lines.Add(new LineVm(s.Get("builders.acreHomes"), ctx.Fmt.Integer(homes), WaitingWhy, -1));
            vm.Lines.Add(new LineVm(s.Get("builders.acreFamilies"), ctx.Fmt.Integer(families), WaitingWhy, -1));
            vm.Lines.Add(new LineVm(s.Get("builders.familiesNote"), null));
            return vm;
        }

        /// <summary>The Why? of a parcel's use and the plan (id: the parcel).</summary>
        internal static WhyVm WhyUse(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int parcelId = (int)id;
            Zone use = LandUseRules.UseOf(sim, parcelId);
            var vm = new WhyVm { Title = s.Get("why.landUse.title"), Value = UseName(ctx, use) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.landUse.stands"), s.Get("why.landUse.stands." + (int)use)));
            vm.Rows.Add(new WhyRowVm(s.Get("plan.row"), s.Get(sim.State.Land.Parcels[parcelId].InPlan ? "why.landUse.inPlan" : "why.landUse.outPlan")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.landUse.fee"), s.Get("why.landUse.feeValue", "pct", Whole(ctx, sim.Config.Game.Town.FeeRate),
                "coins", ctx.Fmt.Coins(Money.MulRate(LandRules.ParcelPrice(sim, sim.State.Land.Parcels[parcelId]), sim.Config.Game.Town.FeeRate)))));
            vm.Footnote = s.Get("why.landUse.lesson");
            return vm;
        }

        private static string Whole(ViewContext ctx, Fixed share) { return ctx.Fmt.Integer((share * Fixed.FromInt(100)).RoundToLong()) + "%"; }

        /// <summary>The Why? of the families waiting for a home: where they come from, what a builder needs and who gets what (id: a parcel, or −1 for the town).</summary>
        internal static WhyVm Why(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ZoningDef d = ZoningRules.Def(sim);
            TownshipState t = TownshipRules.State(sim);
            var vm = new WhyVm { Title = s.Get("why.waiting.title"), Value = ctx.Fmt.Integer(t.TurnedAway) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.so"), ctx.Fmt.Integer(t.TurnedAway)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.each"), s.Plural("why.waiting.families", d.FamiliesPerAcre)));
            if (id >= 0)
            {
                int acres = ZoningRules.BuildTiles(sim, (int)id).Count;
                vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.parcel"), s.Get("why.waiting.parcelValue", "acres", s.Plural("land.acres", acres), "n", ctx.Fmt.Integer(acres * d.FamiliesPerAcre))));
                vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.road"), s.Get(ZoningRules.Serviced(sim, (int)id) ? "why.waiting.yes" : "why.waiting.no")));
                long price = LandRules.ParcelPrice(sim, sim.State.Land.Parcels[(int)id]);
                vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.fee"), s.Get("why.waiting.feeValue", "pct", Whole(ctx, d.PermitFee), "coins", ctx.Fmt.Coins(Money.MulRate(price, d.PermitFee)))));
            }
            else vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.fee"), s.Get("why.waiting.feeTown", "pct", Whole(ctx, d.PermitFee))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.pace"), s.Get("why.waiting.paceValue")));
            vm.Rows.Add(new WhyRowVm(s.Get("why.waiting.text"), null));
            vm.Footnote = s.Get("why.waiting.lesson");
            return vm;
        }
    }
}
