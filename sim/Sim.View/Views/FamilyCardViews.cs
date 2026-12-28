using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>
    /// A family member's card (spec 035 §7, Preview 48 pictures 4 and 5): the citizen card with who they are to you, your home, their work
    /// choice and you at the head of their family; and a grown child's match.
    /// </summary>
    public static class FamilyCard
    {
        /// <summary>"Your wife", "Your son", "Your daughter", "Your son's wife", "Your grandson", "Your grandson's wife".</summary>
        public static string Relation(ViewContext ctx, Citizen c)
        {
            string key = c.Ageless ? "wife" : c.Father == Citizen.FounderId ? (c.Female ? "daughter" : "son")
                : Bride(c) ? (GrandsonsBride(ctx, c) ? "grandsonsWife" : "sonsWife") : c.Female ? "granddaughter" : "grandson";
            return ctx.Strings.Get("family.rel." + key);
        }

        /// <summary>The founder to this member: "Husband", "Father", "Father-in-law", "Grandfather" or "Grandfather-in-law".</summary>
        public static string FounderIs(ViewContext ctx, Citizen c)
        {
            string key = c.Ageless ? "husband" : c.Father == Citizen.FounderId ? "father"
                : Bride(c) ? (GrandsonsBride(ctx, c) ? "grandfatherInLaw" : "fatherInLaw") : "grandfather";
            return ctx.Strings.Get("family.founderIs." + key);
        }

        /// <summary>A bride who married in: no parents in the household's tree.</summary>
        private static bool Bride(Citizen c) { return c.Father == 0 && c.Mother == 0; }

        /// <summary>Her husband is a grandson (his father is not the founder).</summary>
        private static bool GrandsonsBride(ViewContext ctx, Citizen c)
        {
            Citizen husband = c.Spouse == 0 ? null : ctx.Sim.State.Citizens.Citizen(c.Spouse);
            return husband != null && husband.Father != Citizen.FounderId;
        }

        /// <summary>The card's subtitle: "Your son · works on your fields".</summary>
        public static string Subtitle(ViewContext ctx, Citizen c)
        {
            Simulation sim = ctx.Sim;
            string post = FamilyCollegeSheet.PostNow(ctx, c);
            if (post != null) return ctx.Strings.Get("family.subtitle", "relation", Relation(ctx, c), "doing", char.ToLowerInvariant(post[0]) + post.Substring(1)); // spec 049 §3.5
            string doing = Sim.Core.Town.CollegeRules.Studying(c) ? "college" : HouseholdRules.IsChild(sim, c) ? (CitizenSheet.SchoolingKey(sim, c) == "pupil" ? "school" : "child")
                : !c.Ageless && HouseholdRules.IsElder(sim, c) ? "elder" : c.FamilyWork == FamilyWork.Fields ? "fields" : c.FamilyWork == FamilyWork.Outside ? "outside" : "home";
            return ctx.Strings.Get("family.subtitle", "relation", Relation(ctx, c), "doing", ctx.Strings.Get("family.sub." + doing));
        }

        /// <summary>The Home row's value: "Your home · lives with you and 2 others".</summary>
        public static string LivesWith(ViewContext ctx)
        {
            return ctx.Strings.Plural("family.livesWith", FamilyRules.Members(ctx.Sim).Count - 1);
        }

        /// <summary>A day's outside pay for this member (the town's, literate +10%).</summary>
        public static long OutsidePay(ViewContext ctx, Citizen c) { return SchoolRules.WithPremium(ctx.Sim, c, HouseholdRules.OutsideDayPay(ctx.Sim)); }

        /// <summary>
        /// His or her work (§3.3, §3.6): the wife <b>Our fields</b> or <b>At home</b>, a grown member <b>Our fields</b> or <b>Work outside</b>; the
        /// chosen one marked, the other a tap away. None for a child or an elder.
        /// </summary>
        public static void Work(ViewContext ctx, SheetVm vm, Citizen c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!c.Living || (!c.Ageless && (HouseholdRules.IsChild(sim, c) || HouseholdRules.IsElder(sim, c)))) return;
            Sim.Core.Definitions.FamilyDefs d = FamilyRules.Defs(sim);
            string g = c.Female ? "her" : "his";
            vm.Lines.Add(LineVm.Header(s.Get("family.workHeader." + g)));
            if (Sim.Core.Town.CollegeRules.Studying(c)) { FamilyCollegeSheet.Studying(ctx, vm, c); return; } // spec 049 §3.5: nothing else to choose
            string fields = c.Ageless ? s.Get("family.fieldsWife", "hours", FamilyView.Hours(ctx, FamilyRules.Nursing(sim, c) ? d.NursingHours : d.WifeHours))
                : s.Get("family.fieldsValue." + g, "hours", FamilyView.Hours(ctx, d.GrownHours));
            LineVm onFields = Choice(ctx, c, FamilyWork.Fields, s.Get("family.fields"), fields, "familyFields");
            long back = Sim.Core.Town.FamilyCollegeRules.DaysNotWorked(sim, c); // in a post of yours: what other work gives back (spec 049 §3.5)
            string goesBack = back > 0 ? s.Get("family.goesBack", "amount", ctx.Fmt.Coins(back)) : null;
            onFields.Note = goesBack ?? FieldsFull(ctx, c);
            vm.Lines.Add(onFields);
            if (c.Ageless) vm.Lines.Add(Choice(ctx, c, FamilyWork.Home, s.Get("family.home"), s.Get("family.homeValue"), null));
            else vm.Lines.Add(Choice(ctx, c, FamilyWork.Outside, s.Get("family.outside"), s.Get("family.outsideValue", "pay", ctx.Fmt.Amount(OutsidePay(ctx, c))), "familyOutside", goesBack));
            FamilyCollegeSheet.Choices(ctx, vm, c); // the college, or a graduate's post in your business
        }

        /// <summary>
        /// "Your fields have all the hands they need now, so his hours add little": Care is met without this member (ADR 0220). Care beyond the
        /// need adds at most a tenth, so a member there earns the family little; null when the fields need them.
        /// </summary>
        public static string FieldsFull(ViewContext ctx, Citizen c)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.Maths.Fixed others = Sim.Core.People.PeopleRules.CareSupply(sim) - FamilyRules.MemberHours(sim, c) * Sim.Core.Farm.FounderRules.Nutrition(sim);
            if (others < Sim.Core.Farm.FarmRules.LabourDemand(sim)) return null;
            return ctx.Strings.Get(c.Ageless ? "family.fieldsFull.wife" : c.Female ? "family.fieldsFull.her" : "family.fieldsFull.his");
        }

        private static LineVm Choice(ViewContext ctx, Citizen c, FamilyWork work, string label, string value, string why, string note = null)
        {
            long id = c.Id;
            return new LineVm(label, value, why, c.Id)
            {
                Note = note,
                Action = c.FamilyWork == work && !FamilyRules.Elsewhere(c) ? FounderSheet.Chosen(ctx, "work:" + (int)work)
                    : ActionVm.Checked(ctx, "work:" + (int)work, ctx.Strings.Get("action.choose"), null, ActionKind.Primary, at => new SetFamilyWork(at, id, work)),
            };
        }

        /// <summary>You at the head of the member's family (Preview 48 picture 5): "Sanjay (you) · Father", no age (you are ageless).</summary>
        public static LineVm Founder(ViewContext ctx, Citizen c)
        {
            return new LineVm(ctx.Strings.Get("family.you", "name", ctx.Sim.State.Farm.Founder.Name ?? ""), FounderIs(ctx, c)) { Icon = "portrait_founder" };
        }

        /// <summary>The away card's line for a match: "Arjun has a match from Rampur".</summary>
        public static string MatchNews(ViewContext ctx, Sim.Core.Events.MatchOffered e)
        {
            Citizen c = ctx.Sim.State.Citizens.Citizen(e.CitizenId);
            return ctx.Strings.Get("family.matchNews", "name", c == null ? "" : TownWords.First(ctx, c), "village", VillageName(ctx, e.Village));
        }

        /// <summary>A grown child's wedding (§3.6), by the name you gave: "Arjun brought his bride home from Rampur", "Asha married into a family in Rampur".</summary>
        public static string WeddingNews(ViewContext ctx, long citizenId, int village, PersonName drawnName)
        {
            Citizen c = ctx.Sim.State.Citizens?.Citizen(citizenId);
            string name = c != null ? TownWords.First(ctx, c) : PeopleWords.First(ctx, drawnName);
            return ctx.Strings.Get(c != null && c.Female ? "chronicle.familyWedding.her" : "chronicle.familyWedding.his", "name", name, "village", VillageName(ctx, village));
        }

        /// <summary>A family member's portrait, else a townsperson's of their sex.</summary>
        public static string Portrait(ViewContext ctx, long citizenId, bool female)
        {
            Citizen c = ctx.Sim.State.Citizens?.Citizen(citizenId);
            return c != null ? TownWords.Portrait(ctx, c) : female ? "portrait_town_f" : "portrait_town_m";
        }

        public static string VillageName(ViewContext ctx, int village) { return ctx.Strings.Get("village." + ctx.Sim.Config.Game.Population.Villages[village]); }
    }
}
