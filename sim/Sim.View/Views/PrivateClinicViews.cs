using System.Linq;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The private clinic's screens (spec 043 §3.2, Preview 48, US-317, ADR 0282): its market, the day's patients and fees, the three fees and the
    /// founding card. A row's <em>Why?</em> is the <see cref="Why"/> source: its id is the business (or type) × 100 plus the row.
    /// </summary>
    public static class PrivateClinicSheets
    {
        public const string Why = "privateClinic";

        public const int Needs = 1, People = 2, Fee = 3, Patients = 4, Fees = 5, Stars = 6, Public = 7, Nobody = 8, Hospital = 9;

        private static long PublicCapacity(Simulation sim) { return ClinicRules.PublicCapacity(sim); }

        /// <summary>The words for the public side: the clinic alone, or with the hospital.</summary>
        private static string Side(Simulation sim, string key) { return HospitalRules.Working(sim) ? key + "Both" : key; }

        /// <summary>What a hospital would leave it, before the town has one (spec 049 §3.3, Preview 81): in the plan and on its own page. Null once it is open, or while it isn't the Town's to build.</summary>
        internal static LineVm WithHospital(ViewContext ctx, ClinicBusinessDef d, int preset, Fixed stars, long id)
        {
            Simulation sim = ctx.Sim;
            if (!HospitalRules.On(sim) || HospitalRules.IsOpen(sim)) return null;
            long now = PrivateClinicRules.Visits(sim, d, preset, stars), then = PrivateClinicRules.Visits(sim, d, preset, stars, asWithHospital: true);
            return new LineVm(ctx.Strings.Get("privateClinic.hospital"), ctx.Strings.Get(then == now ? "privateClinic.hospitalSame" : "privateClinic.hospitalLess", "n", ctx.Fmt.Integer(then), "now", ctx.Fmt.Integer(now)), Why, id * 100 + Hospital)
                { Note = ctx.Strings.Get("privateClinic.hospitalNote") };
        }

        private static LineVm Row(ViewContext ctx, string key, string value, long id, int row) { return new LineVm(ctx.Strings.Get(key), value, Why, id * 100 + row); }

        /// <summary>Who would come and what each fee brings (Preview 48, screen 2); the cost and the plan's button follow.</summary>
        internal static void AddResearch(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ClinicBusinessDef d = t.Clinic;
            long served = ClinicRules.Served(sim), capacity = PublicCapacity(sim);
            var needs = Row(ctx, "privateClinic.needs", s.Get("privateClinic.needsValue"), type, Needs);
            needs.Icon = "field";
            vm.Lines.Add(needs);
            var people = Row(ctx, "privateClinic.people", ctx.Fmt.Integer(served), type, People);
            people.Icon = "population";
            people.Note = served > capacity ? s.Get(Side(sim, "privateClinic.full"), "capacity", ctx.Fmt.Integer(capacity), "n", ctx.Fmt.Integer(served - capacity)) : s.Get(Side(sim, "privateClinic.notFull"), "capacity", ctx.Fmt.Integer(capacity));
            vm.Lines.Add(people);
            vm.Lines.Add(new LineVm(s.Get("research.wage", "role", s.Get("business.role." + t.Worker)), s.Get("research.wageValue", "wage", ctx.Fmt.Coins(BusinessRules.Wage(sim, t))), "businessWage", type)
                { Icon = "person_hand_f", Note = s.Get("privateClinic.doctorNote") });
            vm.Lines.Add(LineVm.Header(s.Get("privateClinic.header")));
            Fixed stars = sim.Config.Game.Shops?.StartStars ?? Fixed.FromRatio(5, 2);
            for (int k = 0; k < d.Fees.Count; k++)
            {
                var row = new LineVm(ctx.Fmt.Coins(PrivateClinicRules.Fee(sim, d, k)), s.Get("privateClinic.visits", "n", ctx.Fmt.Integer(PrivateClinicRules.Visits(sim, d, k, stars))), Why, type * 100L + Fee) { Icon = "coin" };
                if (k == d.Usual) row.Note = s.Get("privateClinic.usual");
                vm.Lines.Add(row);
            }
        }

        // ---- the day ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            bool open = b.Status == BusinessStatus.Open, staffed = BusinessRules.Staffed(sim, b), working = PrivateClinicRules.Working(sim) == b;
            if (open && !staffed) // amber: a warn banner carries no note
                vm.Lines.Add(new LineVm(s.Get("privateClinic.nobody"), null, Why, b.Id * 100 + Nobody) { Banner = true, NoteTone = Tone.Warn,
                    Action = ActionVm.Open("hireHead", s.Get("business.workerHire"), new SheetRequest("Word", b.Id)) });
            if (b.Status == BusinessStatus.Building) return;
            vm.Lines.Add(LineVm.Header(s.Get("privateClinic.today")));
            var patients = Row(ctx, "privateClinic.patients", working ? s.Get("privateClinic.patientsValue", "n", ctx.Fmt.Integer(PrivateClinicRules.DayVisits(sim, b))) : ctx.Fmt.Integer(0), b.Id, Patients);
            patients.Icon = "population";
            vm.Lines.Add(patients);
            var fees = new LineVm(s.Get("privateClinic.fees", "hour", ctx.Fmt.Integer(b.CloseHour)), ctx.Fmt.Coins(working ? PrivateClinicRules.SeasonVisits(sim, b) * PrivateClinicRules.FeeNow(sim, b) / sim.Clock.DaysPerSeason : 0), Why, b.Id * 100 + Fees) { Icon = "coin" };
            vm.Lines.Add(fees);
            var stars = Row(ctx, "privateClinic.stars", ShopWords.Stars(ctx, b.Stars), b.Id, Stars);
            stars.Icon = "star";
            stars.Note = s.Get("privateClinic.starsNote");
            vm.Lines.Add(stars);
            if (!ClinicRules.On(sim)) return;
            long served = ClinicRules.Served(sim), capacity = PublicCapacity(sim), eased = PrivateClinicRules.Capacity(sim);
            var queue = Row(ctx, Side(sim, "privateClinic.public"), served <= capacity ? s.Get("privateClinic.publicFine") : served <= capacity + eased ? s.Get("privateClinic.publicEased") : s.Get("privateClinic.publicFull", "n", ctx.Fmt.Integer(served - capacity - eased)), b.Id, Public);
            queue.Icon = "clinic";
            if (working && served > capacity) queue.Note = s.Get("privateClinic.publicNote", "n", ctx.Fmt.Integer(eased));
            vm.Lines.Add(queue);
            if (WithHospital(ctx, t.Clinic, PrivateClinicRules.Preset(b), b.Stars, b.Id) is LineVm hospital) vm.Lines.Add(hospital);
        }

        // ---- the fee ----

        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ClinicBusinessDef d = t.Clinic;
            long id = b.Id;
            vm.Lines.Add(LineVm.Header(s.Get("privateClinic.settingsHeader")));
            for (int k = 0; k < d.Fees.Count; k++)
            {
                int preset = k;
                long visits = PrivateClinicRules.Visits(sim, d, k, b.Stars), fee = PrivateClinicRules.Fee(sim, d, k);
                var row = new LineVm(ctx.Fmt.Coins(fee), s.Get("privateClinic.seasonValue", "n", ctx.Fmt.Integer(visits), "amount", ctx.Fmt.Coins(visits * fee)), Why, id * 100 + Fee) { Icon = "coin" };
                if (PrivateClinicRules.ChosenPreset(b) == k) row.Note = s.Get("privateClinic.chosen");
                else row.Action = ActionVm.Checked(ctx, "fee:" + k, s.Get("privateClinic.choose"), null, ActionKind.Secondary, at => new SetFeePreset(at, id, preset));
                vm.Lines.Add(row);
            }
            vm.Lines.Add(new LineVm(s.Get("privateClinic.tomorrow"), null));
        }

        // ---- the card ----

        /// <summary>Founding's card: the building, the doctor's first season, your cash after, the public clinic's queue and the town's income.</summary>
        internal static void FoundCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, FoundBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long building = BusinessRules.Cost(sim, t);
            vm.Rows.Add(new ConfirmRowVm(s.Get("privateClinic.cardBuilding"), ctx.Fmt.Coins(building)));
            if (c.Capital > building) vm.Rows.Add(new ConfirmRowVm(s.Get("privateClinic.cardDoctor"), ctx.Fmt.Coins(c.Capital - building)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
            if (ClinicRules.On(sim))
            {
                long served = ClinicRules.Served(sim), capacity = PublicCapacity(sim);
                vm.Rows.Add(new ConfirmRowVm(s.Get("privateClinic.cardPublic"), served > capacity ? s.Get("privateClinic.publicFull", "n", ctx.Fmt.Integer(served - capacity)) : s.Get("privateClinic.publicFine")));
            }
            var families = sim.State.Citizens?.Households;
            long income = families != null && families.Count > 0 ? (long)families.Average(x => (double)x.Income) : CohortRules.Joined(sim) ? CohortRules.BudgetOf(sim).Income : 0;
            if (income > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("privateClinic.cardFamily"), s.Get("privateClinic.familyValue", "amount", ctx.Fmt.Coins(income))));
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            long param = id / 100;
            Business b = row >= Patients ? sim.State.Businesses?.Find(param) : null;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[BusinessRules.Defs(sim).IndexOfType("private_clinic")];
            ClinicBusinessDef d = t.Clinic;
            string value;
            switch (row)
            {
                case Needs: value = s.Get("privateClinic.needsValue"); break;
                case People: value = ctx.Fmt.Integer(ClinicRules.Served(sim)); break;
                case Fee: value = ctx.Fmt.Coins(PrivateClinicRules.Fee(sim, d, d.Usual)); break;
                case Patients: value = ctx.Fmt.Integer(PrivateClinicRules.Working(sim) == b ? PrivateClinicRules.DayVisits(sim, b) : 0); break;
                case Fees: value = ctx.Fmt.Coins(PrivateClinicRules.Working(sim) == b ? PrivateClinicRules.SeasonVisits(sim, b) * PrivateClinicRules.FeeNow(sim, b) / sim.Clock.DaysPerSeason : 0); break;
                case Stars: value = ShopWords.Stars(ctx, b.Stars); break;
                case Hospital: value = ""; break;
                case Public: value = ctx.Fmt.Integer(ClinicRules.Served(sim)); break;
                default: value = s.Get("privateClinic.nobodyShort"); break;
            }
            return WhyView.Words(ctx, "why.privateClinic.title." + row, value, "why.privateClinic." + row,
                "cheapStars", ShopWords.StarStep(ctx, d.FeeStars[0]), "dearStars", ShopWords.StarStep(ctx, d.FeeStars[d.FeeStars.Count - 1]),
                "public", ctx.Fmt.Integer(PublicCapacity(sim)), "own", ctx.Fmt.Integer(d.Capacity), "usual", ctx.Fmt.Coins(PrivateClinicRules.Fee(sim, d, d.Usual)));
        }
    }
}
