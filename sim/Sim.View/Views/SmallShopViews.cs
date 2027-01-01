using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// A place a shop could stand, with what a day and an average season would bring there (ADR 0387, Preview 101): a pitch in the square, an acre of yours or a shop-house.
    /// For a shop you already have, at its own stars and with its own workers.
    /// </summary>
    public sealed class ShopSite
    {
        public const string Why = "shopSite";
        private const int OnPitch = 0, OnAcre = 1, InHouse = 2;

        public int Type { get; private set; }
        public int Pitch { get; private set; } = -1;
        public int Tile { get; private set; }
        public long House { get; private set; }

        /// <summary>The shop that would move, or null for a new one.</summary>
        public Business Moving { get; private set; }
        public bool Self { get; private set; }
        public long Borrow { get; private set; }

        /// <summary>What it would sell a day, in its own unit (pupils for a tuition centre), and the season.</summary>
        public long Day { get; private set; }
        public BusinessRules.Projection Season { get; private set; }

        private BusinessTypeDef _t;

        public static ShopSite At(ViewContext ctx, int type, int pitch, int tile, long house = 0, Business moving = null, bool self = false, long borrow = 0)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            var site = new ShopSite { Type = type, Pitch = pitch, Tile = house > 0 ? sim.State.Land.FindBuilding(house).TileId : ShopRules.SiteTile(sim, pitch, tile), House = house, Moving = moving, Self = moving != null ? moving.Worker == WorkerKind.Founder : self, Borrow = borrow, _t = t };
            if (t.IsTuition)
            {
                site.Season = BusinessRules.Projected(sim, t, site.Self, 0, t.Fee, borrow, null, -1, tile);
                site.Day = site.Season.OwnGrams;
                return site;
            }
            foreach (long n in ShopRules.PlanDay(sim, t, site.Tile, moving)) site.Day += n;
            site.Season = ShopRules.Projected(sim, t, site.Self, borrow, house > 0 ? ShopRules.ShopHousePitch : pitch, site.Tile, moving);
            return site;
        }

        /// <summary>Where a shop of yours stands now.</summary>
        public static ShopSite Of(ViewContext ctx, Business b) { return At(ctx, b.Type, b.Pitch, b.TileId, b.House, b); }

        // Everything the *Why?* needs to work it out again: the type, what stands there, the place, who runs it and the shop that moves.
        public long Id { get { return ((((Moving?.Id ?? 0) * 2 + (Self ? 1 : 0)) * 3 + (House > 0 ? InHouse : Pitch >= 0 ? OnPitch : OnAcre)) * 10_000_000L + (House > 0 ? House : Pitch >= 0 ? Pitch : Tile)) * 1000 + Type; } }

        private static ShopSite Read(ViewContext ctx, long id)
        {
            long place = id / 1000 % 10_000_000, rest = id / 1000 / 10_000_000;
            int cls = (int)(rest % 3);
            Business moving = rest / 6 > 0 ? ctx.Sim.State.Businesses.Find(rest / 6) : null;
            return At(ctx, (int)(id % 1000), cls == OnPitch ? (int)place : -1, cls == OnAcre ? (int)place : -1, cls == InHouse ? place : 0, moving, rest / 3 % 2 == 1);
        }

        /// <summary>"41 pieces a day · +28,866 coins a season".</summary>
        public string Value(ViewContext ctx)
        {
            return ctx.Strings.Get("site.value", "day", _t.IsTuition ? ctx.Strings.Plural("site.pupils", Day) : ctx.Strings.Get("site.aDay", "n", ShopWords.Amount(ctx, _t.Kind, Day)), "season", Signed(ctx, Season.Profit));
        }

        internal static string Signed(ViewContext ctx, long coins) { return (coins > 0 ? "+" : "") + ctx.Fmt.Coins(coins); }

        private static int Metres(Simulation sim, int tile) { return ShopRules.Between(sim, ShopRules.TownCentre(sim), tile); }

        /// <summary>"On a road, 600 m from the middle of your homes."</summary>
        public string Near(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (Pitch >= 0) return s.Get("site.pitch", "rent", ctx.Fmt.Coins(MarketRules.Indexed(sim, ShopRules.Defs(sim).PitchRent)));
            if (_t.IsTuition && TuitionRules.Near(sim, _t.Tuition, Tile) > Fixed.Zero) return s.Get("site.tuitionNear", "m", ctx.Fmt.Integer(Metres(sim, Tile)));
            return s.Get(!_t.IsTuition && ShopRules.FrontAt(sim, Tile) > Fixed.Zero ? "site.onRoad" : _t.IsTuition ? "site.tuitionFar" : "site.offRoad", "m", ctx.Fmt.Integer(Metres(sim, Tile)));
        }

        /// <summary>The small shop that stands alone on an acre, or null.</summary>
        internal static Business Alone(Simulation sim, int tile)
        {
            List<Business> there = sim.State.Businesses.AllOn(tile);
            return there.Count == 1 && ShopRules.Small(BusinessRules.TypeOf(sim, there[0])) ? there[0] : null;
        }

        /// <summary>The free side of an acre beside the small shop there, or −1 on an empty one.</summary>
        public static int SideBeside(Simulation sim, int tile) { Business there = Alone(sim, tile); return there == null ? -1 : 1 - there.Spot; }

        /// <summary>"Beside your kirana", "Your field by the village lane" or "Field 12".</summary>
        public string Name(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (House > 0) return TownWords.Home(ctx, House);
            if (Pitch >= 0) return ShopWords.Pitch(ctx, Pitch);
            Business beside = Alone(sim, Tile);
            if (beside != null && beside != Moving) return s.Get("site.beside", "name", BusinessWords.InSentence(ctx, BusinessRules.TypeOf(sim, beside)));
            string field = PeopleWords.Field(ctx, Tile);
            MapDef map = sim.Config.Game.Map;
            foreach (int near in new[] { map.TileAt(map.X(Tile), map.Y(Tile) + 1), map.TileAt(map.X(Tile) + 1, map.Y(Tile)), map.TileAt(map.X(Tile), map.Y(Tile) - 1), map.TileAt(map.X(Tile) - 1, map.Y(Tile)) })
                if (near >= 0 && RoadWayRules.OfTile(sim, near) >= 0) return s.Get("site.byRoad", "field", field, "road", WatchPostSheet.RoadIn(ctx, near));
            return field;
        }

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ShopSite site = Read(ctx, id);
            BusinessTypeDef t = site._t;
            BusinessRules.Projection p = site.Season;
            var vm = new WhyVm { Title = s.Get("why.site.title", "name", site.Name(ctx)), Value = s.Get("why.aSeason", "amount", Signed(ctx, p.Profit)) };
            void Row(string key, string value, params string[] args) { vm.Rows.Add(new WhyRowVm(s.Get(key, args), value)); }
            Fixed[] shares = ShopRules.ExpectedShares(sim, t.Kind, site.Tile, site.Moving);
            long town = 0, village = 0;
            foreach (int g in ShopRules.KindGoods(sim, t.Kind))
            {
                if ((t.Kind == ShopKind.Veg || t.Kind == ShopKind.Grocery) && !t.Sells(g) || t.Kind == ShopKind.Sweets && !t.Makes(g)) continue;
                town += shares[0].MulRatio(ShopRules.DemandPerDay(sim, t.Kind, g, ShopGroup.Town), 1).FloorToLong();
                village += shares[1].MulRatio(ShopRules.DemandPerDay(sim, t.Kind, g, ShopGroup.Village), 1).FloorToLong();
            }
            Row("why.site.town", ShopWords.Amount(ctx, t.Kind, town), "pct", ctx.Fmt.Percent(shares[0]), "m", ctx.Fmt.Integer(ShopRules.Metres(sim, ShopGroup.Town, site.Tile)));
            Row("why.site.village", ShopWords.Amount(ctx, t.Kind, village), "pct", ctx.Fmt.Percent(shares[1]), "m", ctx.Fmt.Integer(ShopRules.Metres(sim, ShopGroup.Village, site.Tile)));
            if (town + village > site.Day) Row(site.Moving != null && HelperRules.Count(site.Moving) > 0 ? "why.site.team" : "why.site.single", ShopWords.Amount(ctx, t.Kind, site.Day));
            Row("why.site.sales", Signed(ctx, p.Sales), "days", ctx.Fmt.Integer(sim.Clock.DaysPerSeason));
            void Cost(string key, long amount) { if (amount > 0) Row(key, Signed(ctx, -amount)); }
            Cost("why.site.goods", p.Wheat);
            Cost("why.site.fuel", p.Power);
            Cost("why.site.wage", p.Wage);
            Cost("why.site.rent", p.Rent);
            Cost("why.site.wear", p.Repairs + p.Depreciation);
            vm.Footnote = s.Get(site.Pitch >= 0 ? "why.site.lessonPitch" : ShopRules.FrontAt(sim, site.Tile) > Fixed.Zero ? "why.site.lessonRoad" : "why.site.lesson");
            return vm;
        }

        // ---- your own acres ----

        /// <summary>The acres of yours it may stand on, each with a small shop alone first asked for, then the empty ones; by what share of the customers would come.</summary>
        internal static void Acres(ViewContext ctx, int type, Business moving, out List<int> beside, out List<int> empty)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            int good = ShopRules.KindGoods(sim, t.Kind)[0];
            long town = ShopRules.DemandPerDay(sim, t.Kind, good, ShopGroup.Town), village = ShopRules.DemandPerDay(sim, t.Kind, good, ShopGroup.Village);
            var score = new Dictionary<int, Fixed>();
            beside = new List<int>();
            empty = new List<int>();
            foreach (HutPlaceVm place in BusinessPlacement.Places(ctx, type, moving))
            {
                if (!place.Allowed) continue;
                Fixed[] shares = ShopRules.ExpectedShares(sim, t.Kind, place.TileId, moving);
                score[place.TileId] = shares[0] * Fixed.FromInt((int)town) + shares[1] * Fixed.FromInt((int)village);
                (Alone(sim, place.TileId) != null ? beside : empty).Add(place.TileId);
            }
            System.Comparison<int> better = (a, b) => score[b] != score[a] ? score[b].CompareTo(score[a]) : a.CompareTo(b);
            beside.Sort(better);
            empty.Sort(better);
        }

        /// <summary>The acres its page lists: the best empty one and the best three beside a shop.</summary>
        internal static List<ShopSite> Best(ViewContext ctx, int type, Business moving, bool self, long borrow, out bool more)
        {
            Acres(ctx, type, moving, out List<int> beside, out List<int> empty);
            var list = new List<ShopSite>();
            if (empty.Count > 0) list.Add(At(ctx, type, -1, empty[0], 0, moving, self, borrow));
            for (int i = 0; i < beside.Count && i < 3; i++) list.Add(At(ctx, type, -1, beside[i], 0, moving, self, borrow));
            more = empty.Count + beside.Count > list.Count;
            list.Sort((a, b) => b.Season.Profit != a.Season.Profit ? b.Season.Profit.CompareTo(a.Season.Profit) : a.Tile.CompareTo(b.Tile));
            return list;
        }

        /// <summary>An acre's row: what it brings, how near, and what else fits.</summary>
        internal LineVm Row(ViewContext ctx, ActionVm action, string tag)
        {
            var s = ctx.Strings;
            Business beside = Pitch < 0 && House == 0 ? Alone(ctx.Sim, Tile) : null;
            string note = Near(ctx);
            if (Pitch < 0 && House == 0 && beside == null && ShopRules.Small(_t)) note += " " + s.Get("site.twoFit");
            return new LineVm(Name(ctx), Value(ctx), Why, Id)
                { Icon = House > 0 ? "family_house" : Pitch >= 0 ? "pitch" : beside != null ? BusinessRules.TypeOf(ctx.Sim, beside).Id : "field", Note = note, Tag = tag, Action = action };
        }

        /// <summary>A kind you already have: the two share their customers, and these figures count that; or null.</summary>
        internal static LineVm Shares(ViewContext ctx, BusinessTypeDef t, Business moving = null)
        {
            foreach (Business b in ctx.Sim.State.Businesses.Businesses)
                if (b != moving && b.Status != BusinessStatus.Closed && BusinessRules.TypeOf(ctx.Sim, b) == t)
                    return new LineVm(ctx.Strings.Get("site.shares", "name", BusinessWords.InSentence(ctx, t)), null) { Banner = true, NoteTone = Tone.Warn };
            return null;
        }

        internal static ActionVm OnMap(ViewContext ctx, int type, string arg)
        {
            return new ActionVm("acre", ctx.Strings.Get("shopPlace.chooseAcre"), null, ActionKind.Secondary, true, null, null, new SheetRequest("BusinessPlacement", type, arg));
        }
    }

    /// <summary>An acre of yours with a small shop on it, or two (Preview 101): each with <i>See</i>, and the free place beside a shop that stands alone.</summary>
    public static class ShopAcreSheet
    {
        public const string AddKind = "ShopAcreAdd";

        /// <summary>Whether a tap on the acre opens this page: small shops of yours stand on it.</summary>
        public static bool Is(Simulation sim, int tile)
        {
            List<Business> there = sim.State.Businesses?.AllOn(tile);
            return there != null && there.Count > 0 && there.TrueForAll(b => ShopRules.Small(BusinessRules.TypeOf(sim, b)));
        }

        public static SheetVm Build(ViewContext ctx, int tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            List<Business> there = sim.State.Businesses.AllOn(tile);
            there.Sort((a, b) => a.Spot.CompareTo(b.Spot));
            BusinessTypeDef first = BusinessRules.TypeOf(sim, there[0]);
            var vm = new SheetVm { Icon = first.Id, Title = s.Get("shopAcre.title"), Subtitle = s.Get("shopAcre.subtitle", "field", PeopleWords.Field(ctx, tile)) };
            foreach (Business b in there)
            {
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                vm.Lines.Add(new LineVm(s.Get("shopAcre.yours", "name", BusinessWords.InSentence(ctx, t)), BusinessSheet.StatusText(ctx, b) + " · " + ShopWords.Stars(ctx, b.Stars), "businessHours", b.Id)
                    { Icon = t.Id, Action = new ActionVm("business:" + b.Id, s.Get("action.see"), null, ActionKind.Secondary, true, null, null, new SheetRequest("Business", b.Id)) });
            }
            if (there.Count > 1) return vm;
            var names = new List<string>();
            string refused = null;
            List<int> kinds = Kinds(sim);
            foreach (int i in kinds)
            {
                if (i != there[0].Type) names.Add(BusinessWords.InSentence(ctx, BusinessRules.Defs(sim).Types[i]));
                refused = BusinessPlacement.ReasonFor(ctx, tile, i);
            }
            if (names.Count == 0) return vm;
            string list = string.Join(", ", names);
            vm.Lines.Add(new LineVm(s.Get("shopAcre.free"), s.Get("shopAcre.freeValue"))
            {
                Icon = "pitch", Note = s.Get("shopAcre.freeNote", "kinds", char.ToUpperInvariant(list[0]) + list.Substring(1), "name", BusinessWords.InSentence(ctx, first)),
                Action = new ActionVm("addShop", s.Get("shopAcre.add"), null, ActionKind.Primary, refused == null, refused, null, new SheetRequest(AddKind, tile)),
            });
            return vm;
        }

        private static List<int> Kinds(Simulation sim)
        {
            var list = new List<int>();
            IReadOnlyList<BusinessTypeDef> types = BusinessRules.Defs(sim).Types;
            for (int i = 0; i < types.Count; i++) if (ShopRules.Small(types[i]) && BusinessRules.Unlocked(sim, types[i])) list.Add(i);
            return list;
        }

        /// <summary>Which small shop to add beside the one there: what each would bring on this acre, its plan next.</summary>
        public static SheetVm Add(ViewContext ctx, int tile)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "pitch", Title = s.Get("shopAcre.addTitle"), Subtitle = s.Get("shopAcre.addSubtitle", "field", PeopleWords.Field(ctx, tile)) };
            var sites = Kinds(sim).ConvertAll(i => ShopSite.At(ctx, i, -1, tile));
            sites.Sort((a, b) => b.Season.Profit != a.Season.Profit ? b.Season.Profit.CompareTo(a.Season.Profit) : a.Type.CompareTo(b.Type));
            foreach (ShopSite site in sites)
            {
                BusinessTypeDef t = BusinessRules.Defs(sim).Types[site.Type];
                string refused = BusinessPlacement.ReasonFor(ctx, tile, site.Type) ?? ExitSheet.Again(ctx, t);
                vm.Lines.Add(new LineVm(BusinessWords.Name(ctx, t), site.Value(ctx), ShopSite.Why, site.Id)
                {
                    Icon = t.Id, Note = ShopSite.Shares(ctx, t)?.Label,
                    Action = ActionVm.Open("plan:" + t.Id, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", site.Type, BusinessWords.PlanArg(false, false, 0, -1, BusinessWords.AcreSite + tile))).As(s.Get("mill.planIt"), refused),
                });
            }
            return vm;
        }
    }

    /// <summary>
    /// The workers of a small shop or a restaurant (ADR 0387, Preview 101): how many there are, what they serve against what is wanted, what one more would leave, and those beside
    /// the first.
    /// </summary>
    public static class TeamView
    {
        public const string More = "teamMore", Others = "teamOthers";

        private static string Key(BusinessTypeDef t, string key) { return t.IsMeals ? key + ".cook" : key; }

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            if (!HelperRules.Can(sim, t) || b.Status != BusinessStatus.Open) return;
            if (b.Worker != WorkerKind.None) vm.Lines.Add(Row(ctx, b, t));
            if (HelperRules.Count(b) > 0) vm.Lines.Add(OthersRow(ctx, b, t));
        }

        private static LineVm Row(ViewContext ctx, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int team = HelperRules.Team(b), most = HelperRules.MostTeam(sim);
            long wanted = HelperRules.Wanted(sim, b), serves = HelperRules.Serves(sim, b, team), id = b.Id;
            bool enough = serves >= wanted, pays = false;
            string wantedText = ShopWords.Amount(ctx, t.Kind, wanted);
            var line = new LineVm(s.Get(Key(t, "team.title")), s.Get("team.value", "n", ctx.Fmt.Integer(team), "max", ctx.Fmt.Integer(most), "serves", ShopWords.Amount(ctx, t.Kind, serves)), More, b.Id)
                { Icon = "population" };
            if (enough) line.Note = s.Get(Key(t, team == 1 ? "team.enoughOne" : "team.enough"), "wanted", wantedText);
            else if (team >= most) line.Note = s.Get("team.most", "wanted", wantedText);
            else
            {
                long left = HelperRules.OneMore(sim, b, out _, out _, out _);
                line.Note = s.Get(Key(t, left > 0 ? "team.more" : "team.loses"), "wanted", wantedText, "nth", s.Get("number.nth." + (team + 1)), "amount", ctx.Fmt.Coins(System.Math.Abs(left)));
                pays = left > 0;
                if (!pays) line.NoteTone = Tone.Warn;
            }
            ActionVm hire = ActionVm.Checked(ctx, "hireHelper", s.Get(Key(t, "team.hire")), null, pays ? ActionKind.Primary : ActionKind.Secondary, at => new HireHelper(at, id)); // green only when they would pay
            line.Action = enough ? hire.As(hire.Label, s.Get("team.enoughNow." + team)) : hire;
            return line;
        }

        private static LineVm OthersRow(ViewContext ctx, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            HelpersState h = b.Helpers;
            int leaving = h.Leaving, count = h.Count, town = h.Members.Count;
            var line = new LineVm(s.Get(Key(t, count == 1 ? "team.otherOne" : "team.others"), "count", s.Get("number.cap." + count)), s.Get("team.cost", "amount", ctx.Fmt.Coins(count * HelperRules.Wage(sim, t))), Others, b.Id)
                { Icon = "person_hand_f" };
            string from = s.Get(town == count ? "team.fromTown" : town == 0 ? "team.fromAway" : "team.fromBoth", "town", ctx.Fmt.Integer(town), "away", ctx.Fmt.Integer(count - town));
            if (leaving > 0) { line.Note = s.Get(leaving == 1 ? "team.leavingOne" : "team.leaving", "n", s.Get("number.cap." + leaving)); line.NoteTone = Tone.Warn; }
            else line.Note = h.New > 0 ? from + " " + s.Get(h.New == count ? "team.allNew" : h.New == 1 ? "team.oneNew" : "team.someNew", "n", s.Get("number.cap." + h.New)) : from;
            ActionVm go = ActionVm.Checked(ctx, "letHelperGo", s.Get(leaving > 0 ? "team.letAnother" : "team.letOne"), null, ActionKind.Secondary, at => new LetHelpersGo(at, id, leaving + 1));
            ActionVm keep = ActionVm.Checked(ctx, "keepHelpers", s.Get(leaving == 1 ? "team.keepOne" : "team.keep"), null, ActionKind.Secondary, at => new LetHelpersGo(at, id, 0));
            line.Action = leaving >= count ? keep : go;
            if (leaving > 0 && leaving < count) line.Also = keep;
            return line;
        }

        /// <summary>"one more cook would serve them": what to say of customers who left because nobody had time for them, or null when one more can't be hired.</summary>
        internal static string Missed(ViewContext ctx, Business b, BusinessTypeDef t, string missed)
        {
            if (HelperRules.Count(b) > HelperRules.AtWork(b)) return ctx.Strings.Get("shop.missedNew", "n", missed); // hired after it opened
            return HelperRules.Can(ctx.Sim, t) && HelperRules.CanHire(ctx.Sim, b) == RejectReason.None && HelperRules.Serves(ctx.Sim, b, HelperRules.Team(b)) < HelperRules.Wanted(ctx.Sim, b)
                ? ctx.Strings.Get(Key(t, "shop.missedTeam"), "n", missed) : null;
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, HireHelper c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(c.BusinessId);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            int team = HelperRules.Team(b);
            void Row(string key, string value, bool total = false, params string[] args) { vm.Rows.Add(new ConfirmRowVm(s.Get(key, args), value, total)); }
            vm.Title = s.Get(Key(t, "team.cardTitle"), "nth", s.Get("number.nth." + (team + 1)));
            vm.Subtitle = s.Get("shopAcre.yours", "name", BusinessWords.InSentence(ctx, t));
            vm.Tight = true;
            long wage = PeopleRules.RestOfSeason(sim, HelperRules.Wage(sim, t)), place = HelperRules.PlaceCost(sim, t), cost = wage + place;
            Row("team.cardServes", s.Get("team.cardServesValue", "now", ShopWords.Amount(ctx, t.Kind, HelperRules.Serves(sim, b, team)), "then", ShopWords.Amount(ctx, t.Kind, HelperRules.Serves(sim, b, team + 1)), "count", s.Get("number." + (team + 1))));
            Row("team.cardWage", ctx.Fmt.Coins(wage));
            if (place > 0) Row(Key(t, "team.cardPlace"), ctx.Fmt.Coins(place));
            long own = System.Math.Min(cost, System.Math.Max(0, b.Ledger.Cash));
            if (own > 0 && own < cost) Row("team.cardOwn", ctx.Fmt.Coins(own));
            Row(own >= cost ? "team.cardAllOwn" : "confirm.payNow", ctx.Fmt.Coins(own >= cost ? cost : cost - own), true);
        }

        internal static string CardNote(ViewContext ctx, HireHelper c)
        {
            Business b = ctx.Sim.State.Businesses.Find(c.BusinessId);
            return ctx.Strings.Get(MarketRules.HourOfDay(ctx.Sim) >= b.OpenHour ? "team.cardTomorrow" : "team.cardToday", "hour", b.OpenHour + ":00", "wage", ctx.Fmt.Coins(HelperRules.Wage(ctx.Sim, BusinessRules.TypeOf(ctx.Sim, b))));
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyMore(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(id);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            int team = HelperRules.Team(b), days = sim.Clock.DaysPerSeason;
            long wanted = HelperRules.Wanted(sim, b), serves = HelperRules.Serves(sim, b, team);
            string Amount(long n) { return ShopWords.Amount(ctx, t.Kind, n); }
            if (serves >= wanted || team >= HelperRules.MostTeam(sim))
            {
                var all = new WhyVm { Title = s.Get(Key(t, "team.title")), Value = s.Get("team.ofMost", "n", ctx.Fmt.Integer(team), "max", ctx.Fmt.Integer(HelperRules.MostTeam(sim))) };
                all.Rows.Add(new WhyRowVm(s.Get("why.team.wanted"), Amount(wanted)));
                all.Rows.Add(new WhyRowVm(s.Get("why.team.serves"), Amount(serves)));
                all.Rows.Add(new WhyRowVm(s.Get(serves >= wanted ? "why.team.enough" : "why.team.most"), null));
                all.Footnote = s.Get(Key(t, "why.team.lesson"));
                return all;
            }
            long left = HelperRules.OneMore(sim, b, out long sales, out long goods, out long wage), more = System.Math.Min(wanted, HelperRules.Serves(sim, b, team + 1)) - serves;
            var vm = new WhyVm { Title = s.Get(Key(t, "why.team.title"), "nth", s.Get("number.nth." + (team + 1))), Value = s.Get("why.aSeason", "amount", ShopSite.Signed(ctx, left)) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.team.wanted"), Amount(wanted)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.team.sales", "n", Amount(more), "days", ctx.Fmt.Integer(days)), ShopSite.Signed(ctx, sales)));
            vm.Rows.Add(new WhyRowVm(s.Get(Key(t, "why.team.goods")), ShopSite.Signed(ctx, -goods)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.team.wage"), ShopSite.Signed(ctx, -wage)));
            vm.Footnote = s.Get("why.team.counts");
            return vm;
        }

        internal static WhyVm WhyOthers(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(id);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long wage = HelperRules.Wage(sim, t);
            int count = HelperRules.Count(b);
            var vm = new WhyVm { Title = s.Get("why.teamOthers.title"), Value = s.Get("why.aSeason", "amount", ctx.Fmt.Coins(count * wage)) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.teamOthers.wage", "n", ctx.Fmt.Integer(count)), ctx.Fmt.Coins(wage)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.teamOthers.ahead"), null));
            vm.Rows.Add(new WhyRowVm(s.Get("why.teamOthers.from"), null));
            vm.Rows.Add(new WhyRowVm(s.Get(ManagerRules.Of(sim, b.Id) != null ? "why.teamOthers.manager" : "why.teamOthers.go"), null));
            return vm;
        }
    }
}
