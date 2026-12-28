using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>What holds the town's growth back now, in the order it is asked (spec 047 §3.2).</summary>
    public enum GrowthState
    {
        HomesEmpty = 0,
        Building = 1,
        NoPlot = 2,
        SeasonEnd = 3,
        TooFew = 4,
        Housed = 5,
    }

    /// <summary>The four things growth needs, as they stand: families, homes, materials, plots.</summary>
    public sealed class GrowthReading
    {
        public GrowthState State { get; internal set; }

        /// <summary>Homes nobody lives in (one kept for a hand's family left out), families that found none, homes on the way.</summary>
        public int Empty { get; internal set; }
        public int Waiting { get; internal set; }
        public int Homes { get; internal set; }

        /// <summary>The good the first held build waits for (0 bricks, 1 cement, 2 timber, 3 steel), or −1.</summary>
        public int Good { get; internal set; } = -1;

        /// <summary>Plots a builder could take, those in the plan that lack a road or water, and the fewest waiting families a plot needs.</summary>
        public int Plots { get; internal set; }
        public int Unserved { get; internal set; }
        public int PlotNeeds { get; internal set; }

        /// <summary>A builder's house could be raised to flats.</summary>
        public bool CanRaise { get; internal set; }
    }

    /// <summary>The Town page's first row from the Township (US-344, Preview 73): what holds growth back now, and what to do; its Why? shows all four things growth needs.</summary>
    public static class GrowthLine
    {
        public const string Why = "growth";

        public static GrowthReading Read(Simulation sim)
        {
            var r = new GrowthReading { Waiting = TownshipRules.State(sim).TurnedAway };
            CitizensState town = sim.State.Citizens;
            HashSet<long> taken = FlatRules.AllTaken(sim);
            foreach (Building b in sim.State.Land.Buildings)
                if (HouseRules.IsHouse(sim, b) && !b.ForSale && UpgradeRules.Underway(sim, b.Id) == null) r.Empty += FlatRules.Empty(b, taken);
            if (town.OfferHandId != 0 && r.Empty > 0) r.Empty--;
            foreach (BuildProject p in sim.State.Township.Projects) r.Homes += HomesOf(sim, p);
            foreach (BuildProject p in ConstructionRules.Queue(sim))
                if (r.Good < 0 && HomesOf(sim, p) > 0) r.Good = ConstructionRules.Missing(sim, p);
            foreach (int id in ZoningRules.Candidates(sim))
            {
                int need = ZoningRules.Need(sim, id);
                if (r.Plots++ == 0 || need < r.PlotNeeds) r.PlotNeeds = need;
            }
            for (int i = 0; i < sim.State.Land.Parcels.Count; i++)
            {
                Parcel p = sim.State.Land.Parcels[i];
                if (p.BuilderOwned || p.Protected || LandRules.Locked(sim, i) || LandUseRules.On(sim) && !p.InPlan || p.Owned && p.Zone != (int)Zone.Residential || !p.Owned && !sim.Config.Game.Map.Parcels[i].ForSale) continue;
                if (ZoningRules.BuildTiles(sim, i).Count > 0 && !ZoningRules.Serviced(sim, i)) r.Unserved++;
            }
            if (r.Waiting > 0)
                foreach (Building b in sim.State.Land.Buildings)
                    if (UpgradeRules.BuildersMayRaise(sim, b)) { r.CanRaise = true; break; }
            if (r.Waiting > 0 && !r.CanRaise) r.CanRaise = BigBuildingRules.BuildersCould(sim); // two houses of flats into one building (spec 047 §3.4)

            r.State = r.Empty > 0 ? GrowthState.HomesEmpty : r.Waiting == 0 ? GrowthState.Housed : r.Homes > 0 ? GrowthState.Building
                : r.Plots == 0 && !r.CanRaise ? GrowthState.NoPlot : r.CanRaise || r.Waiting >= r.PlotNeeds ? GrowthState.SeasonEnd : GrowthState.TooFew;
            return r;
        }

        /// <summary>The homes a build adds: a new house's, or what an upgrade adds to the one that stands; 0 for a public work.</summary>
        private static int HomesOf(Simulation sim, BuildProject p)
        {
            if (p.Kind == UpgradeDef.Big)
            {
                int added = BigBuildingRules.Flats;
                foreach (Building b in BigBuildingRules.Standing(sim, p.Tile)) added -= FlatRules.Homes(b);
                return added;
            }
            int homes = p.Layout == HouseLayout.Flats ? 4 : p.Layout == HouseLayout.ShopHouse ? 2 : 1;
            if (p.Kind == "family_house") return p.Units;
            if (p.Kind == "pucca_new") return homes * p.Units;
            return p.Upgrade ? homes - 1 : 0;
        }

        /// <summary>Hours between two families on average, as the clock gives them: a family comes on a full hour, and the next wait starts an hour later.</summary>
        public static long HoursBetween(Simulation sim, bool withPull = true)
        {
            long secs = GrowthRules.Wait(sim, sim.Config.Game.Population.FamilyEveryHours * 3600L);
            if (withPull) secs = (Fixed.FromInt(secs) * Fixed.FromInt(100) / TownLifeRules.Pull(sim)).FloorToLong();
            return (secs + 3599) / 3600 + 1;
        }

        /// <summary>Before the Town a home offered to a hand holds back every family till he answers or the offer lapses: the hours left of it (0 when none is open, or from the Town).</summary>
        private static long OfferHours(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            CitizensState town = sim.State.Citizens;
            if (town.OfferHandId == 0 || GrowthRules.On(sim)) return 0;
            long left = town.OfferAt + sim.Config.Game.Population.FamilyEveryHours * 3600L - ctx.Now;
            return left > 0 ? (left + 3599) / 3600 : 0;
        }

        public static LineVm Row(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            if (!ZoningRules.On(sim) || sim.State.Citizens == null) return null;
            var s = ctx.Strings;
            GrowthReading r = Read(sim);
            string title, text;
            bool warn = false;
            SheetRequest? see = null;
            switch (r.State)
            {
                case GrowthState.HomesEmpty:
                    title = s.Plural("growth.empty", r.Empty);
                    if (GrowthRules.Full(sim)) { text = s.Get("growth.full"); break; }
                    long at = sim.State.Citizens.NextFamilyAt, hours = at > ctx.Now ? (at - ctx.Now + 3599) / 3600 : HoursBetween(sim) + OfferHours(ctx);
                    string next = s.Plural("growth.next", (int)hours);
                    Fixed pull = TownLifeRules.Pull(sim);
                    if (pull < Fixed.FromInt(100))
                    {
                        // Fewer families come: for the council's sake or the town's name, whichever keeps more away (spec 026 §3.7).
                        TownLifeState life = TownLifeRules.State(sim);
                        Fixed mean = TownLifeRules.Mean(life);
                        text = (life.Approval <= mean ? s.Get("growth.fewerApproval", "n", ctx.Fmt.Integer(life.Approval.RoundToLong())) : s.Get("growth.fewerName", "n", ctx.Fmt.Integer(mean.RoundToLong()))) + " " + next;
                        warn = true;
                        see = new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.LifeTab);
                    }
                    else text = next;
                    break;
                case GrowthState.Building:
                    title = s.Plural("growth.waiting", r.Waiting);
                    text = s.Plural("growth.building", r.Homes);
                    if (r.Good >= 0) text += " " + s.Get(r.Good == 0 ? "growth.nextBricks" : "growth.nextGood", "good", BuildingSheet.Good(ctx, r.Good), "time", ForecastView.AtTime(ctx, ctx.Now + ConstructionRules.SecondsToRestock(sim)));
                    see = new SheetRequest(BuildingSheet.Kind, 0);
                    break;
                case GrowthState.NoPlot:
                    title = s.Plural("growth.waiting", r.Waiting);
                    text = s.Get("growth.noPlot");
                    warn = true;
                    see = new SheetRequest("Overlay", (long)OverlayKind.LandUse);
                    break;
                case GrowthState.SeasonEnd:
                    title = s.Plural("growth.waiting", r.Waiting);
                    text = s.Get("growth.seasonEnd");
                    break;
                case GrowthState.TooFew:
                    title = s.Plural("growth.waiting", r.Waiting);
                    text = s.Get("growth.tooFew", "n", ctx.Fmt.Integer(r.PlotNeeds));
                    break;
                default:
                    title = s.Get("growth.housed");
                    text = s.Get(GrowthRules.Full(sim) ? "growth.full" : GrowthRules.Room(sim) < Fixed.One ? "growth.nearlyFull" : "growth.onTheirWay");
                    break;
            }
            var line = new LineVm(title, warn ? null : text, Why) { Icon = "family_house" };
            if (warn) { line.Note = text; line.NoteTone = Tone.Warn; }
            if (see.HasValue) line.Action = ActionVm.Open("growth", s.Get("action.see"), see.Value);
            return line;
        }

        /// <summary>All four things growth needs, with today's numbers.</summary>
        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            GrowthReading r = Read(sim);
            bool town = GrowthRules.On(sim);
            var vm = new WhyVm { Title = s.Get("why.growth.title") };
            void Row(string label, string value) { vm.Rows.Add(new WhyRowVm(label, value)); }
            Row(s.Get("why.growth.family"), GrowthRules.Full(sim) ? s.Get("why.growth.nobody") : s.Plural("why.growth.hours", (int)HoursBetween(sim)));
            int people = GrowthRules.People(sim);
            if (town && people > 0)
                Row(s.Get("why.growth.size", "people", ctx.Fmt.Integer(people), "from", ctx.Fmt.Integer(GrowthRules.Def(sim).From), "hours", ctx.Fmt.Integer(sim.Config.Game.Population.FamilyEveryHours + 1)), null);
            else Row(s.Get("why.growth.sizeLater"), null);
            Fixed pull = TownLifeRules.Pull(sim);
            if (pull != Fixed.FromInt(100)) Row(s.Get("why.growth.pull"), ctx.Fmt.Integer(pull.RoundToLong()) + "%");
            Row(s.Get("why.growth.materials"), GrowthRules.Factor(sim) == Fixed.One ? s.Get("why.growth.materialsSame") : s.Get("why.growth.materialsValue", "n", ctx.Fmt.Decimal1(GrowthRules.Factor(sim))));
            for (int g = 0; g < ConstructionRules.Goods; g++)
                if (ConstructionRules.Left(sim, g) <= 0)
                    Row(s.Get("why.growth.usedUp", "good", BuildingSheet.GoodName(ctx, g), "time", ForecastView.AtTime(ctx, ctx.Now + ConstructionRules.SecondsToRestock(sim))), null);
            Row(s.Get("why.growth.homes"), ctx.Fmt.Integer(r.Homes));
            Row(s.Get("why.growth.plots"), ctx.Fmt.Integer(r.Plots));
            if (r.Unserved > 0) Row(s.Get("why.growth.unserved"), ctx.Fmt.Integer(r.Unserved));
            Row(s.Get("why.growth.text"), null);
            return vm;
        }
    }
}
