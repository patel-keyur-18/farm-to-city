using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Scholarships (spec 043 §3.7, ADR 0296, Preview 54): the card at a close, the subjects, *Your students* in the secondary school's sheet,
    /// the card when a graduate comes back, and the confirm cards.
    /// </summary>
    public static class ScholarSheet
    {
        public const string Kind = "Scholarships", SubjectKind = "Study", BackKind = "ScholarBack";
        /// <summary>"Meena, your scholar, is waiting for this job" for the list of open jobs, or null.</summary>
        internal static string WaitingFor(ViewContext ctx, long place)
        {
            var vm = new SheetVm();
            Waiting(ctx, vm, place, new Applicant[0]);
            return vm.Lines.Count == 0 ? null : vm.Lines[0].Label;
        }

        /// <summary>A returned scholar waiting for this very post, shown on the hiring board though no word was sent (Sprint 51, B8); once word is out they are among the applicants.</summary>
        public static void Waiting(ViewContext ctx, SheetVm vm, long place, System.Collections.Generic.IReadOnlyList<Applicant> applicants)
        {
            Simulation sim = ctx.Sim;
            FamilyCollegeSheet.Waiting(ctx, vm, place); // your own child first (spec 049 §3.5)
            if (place == 0 || sim.State.Citizens == null) return;
            foreach (var x in sim.State.Citizens.Scholars)
            {
                Citizen c = x.StudyLeft > 0 ? null : sim.State.Citizens.Citizen(x.CitizenId);
                if (c == null || c.Job != CitizenJob.None || ScholarshipRules.PostBusiness(sim, x.Subject)?.Id != place) continue;
                bool listed = false;
                foreach (Applicant a in applicants) listed |= a.CitizenId == x.CitizenId;
                if (!listed)
                    vm.Lines.Add(new LineVm(ctx.Strings.Get("scholar.waiting", "name", TownWords.Name(ctx, c)), null, Why, x.CitizenId)
                        { Icon = c.Female ? "person_hand_f" : "person_hand_m", Action = ActionVm.Open("give:" + x.CitizenId, ctx.Strings.Get("scholar.giveShort"), new SheetRequest(BackKind, x.CitizenId)) });
            }
        }

        public const string Why = "scholar", MarksWhy = "scholarMarks", SubjectWhy = "scholarSubject", PostWhy = "scholarPost";

        private static ScholarshipDef Def(ViewContext ctx) { return ScholarshipRules.Def(ctx.Sim); }

        private static Citizen Person(ViewContext ctx, long id) { return ctx.Sim.State.Citizens?.Citizen(id); }

        private static string Subject(ViewContext ctx, ScholarSubject s) { return ctx.Strings.Get("scholar.subject." + (int)s); }

        private static int Seasons(ViewContext ctx, ScholarSubject s) { return Def(ctx).Seasons[(int)s]; }

        private static ActionVm Close(ViewContext ctx, string label) { return new ActionVm(AlmanacSheet.CloseId, label, null, ActionKind.Secondary, true, null, null); }

        /// <summary>The graduates on this close's card, or null when there are none.</summary>
        public static SheetVm Offer(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var offers = ScholarshipRules.Offers(sim); // one hired since the card was drawn is off it
            if (offers.Count == 0) return null;
            var vm = new SheetVm { Icon = "school", Title = s.Plural("scholar.offerTitle", offers.Count), Subtitle = s.Get("scholar.offerSubtitle") };
            foreach (long id in offers)
            {
                Citizen c = Person(ctx, id);
                if (c == null) continue;
                vm.Lines.Add(new LineVm(TownWords.NameAge(ctx, c), null, MarksWhy, id)
                {
                    Icon = TownWords.Portrait(ctx, c),
                    Note = s.Get("scholar.marks", "marks", ctx.Fmt.Integer(c.Crafting.RoundToLong()), "family", TownWords.HouseholdMid(ctx, sim.State.Citizens.Household(c.HouseholdId))),
                    Action = ActionVm.Open("study:" + id, s.Get("scholar.choose"), new SheetRequest(SubjectKind, id)),
                });
            }
            vm.Actions.Add(Close(ctx, s.Get("scholar.notNow")));
            return vm;
        }

        /// <summary>What one graduate could study, or null when they are no longer on the card.</summary>
        public static SheetVm Subjects(ViewContext ctx, long citizenId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Citizen c = Person(ctx, citizenId);
            if (c == null || !ScholarshipRules.Offers(sim).Contains(citizenId)) return null;
            long cost = ScholarshipRules.Cost(sim);
            var vm = new SheetVm { Icon = TownWords.Portrait(ctx, c), Title = s.Get("scholar.studyTitle", "name", TownWords.First(ctx, c)), Subtitle = s.Get("scholar.studySubtitle", "cost", ctx.Fmt.Coins(cost)) };
            foreach (ScholarSubject subject in new[] { ScholarSubject.Teacher, ScholarSubject.Nurse, ScholarSubject.Engineer, ScholarSubject.Doctor })
            {
                ScholarSubject sub = subject;
                int n = Seasons(ctx, sub);
                string note = s.Get("scholar.studyLine", "n", ctx.Fmt.Integer(n), "total", ctx.Fmt.Coins(cost * n)) + " " + Becomes(ctx, sub);
                if (sub == ScholarSubject.Nurse && ClinicRules.On(sim))
                    note += " " + s.Get("scholar.nurseFull", "served", ctx.Fmt.Integer(ClinicRules.Served(sim)), "cap", ctx.Fmt.Integer(ClinicRules.Capacity(sim)));
                ActionVm go = ActionVm.Checked(ctx, "sponsor" + (int)sub + ":" + citizenId, s.Get("scholar.sponsor"), s.Get("scholar.now", "cost", ctx.Fmt.Coins(cost)), ActionKind.Primary,
                    at => new SponsorStudent(at, citizenId, sub));
                if (ScholarshipRules.CanSubject(sim, sub) != RejectReason.None)
                    go = go.As(s.Get("scholar.sponsor"), s.Get(sub != ScholarSubject.Nurse && ScholarshipRules.PostBusiness(sim, sub) != null ? "scholar.taken" : "scholar.need." + (int)sub));
                vm.Lines.Add(new LineVm(Subject(ctx, sub), null, SubjectWhy, (int)sub) { Icon = Picture(sub), Note = note, Action = go });
            }
            return vm;
        }

        private static string Picture(ScholarSubject sub)
        {
            return sub == ScholarSubject.Teacher ? "school" : sub == ScholarSubject.Engineer ? "construction_firm" : "health";
        }

        private static string Becomes(ViewContext ctx, ScholarSubject sub)
        {
            ScholarshipDef d = Def(ctx);
            var s = ctx.Strings;
            switch (sub)
            {
                case ScholarSubject.Teacher: return s.Get("scholar.becomes.0", "gain", ctx.Fmt.Integer(d.TuitionGain), "pay", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(ctx.Sim, d.TeacherFamilyPay)));
                case ScholarSubject.Nurse: return s.Get("scholar.becomes.1", "n", ctx.Fmt.Integer(d.NurseCapacity), "pay", ctx.Fmt.Coins(ScholarshipRules.NurseWage(ctx.Sim)));
                case ScholarSubject.Engineer: return s.Get("scholar.becomes.2", "work", ctx.Fmt.Percent(d.MasonDaysBoost), "wage", ctx.Fmt.Percent(d.EngineerWageBoost));
                default: return s.Get("scholar.becomes.3", "pct", ctx.Fmt.Percent(d.DoctorShareBoost));
            }
        }

        // ---- your students (the secondary school's sheet) ----

        public static void AddStudents(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!ScholarshipRules.On(sim)) return;
            var s = ctx.Strings;
            var students = sim.State.Citizens.Scholars;
            int offers = ScholarshipRules.Offers(sim).Count;
            if (students.Count == 0 && offers == 0) return;
            vm.Lines.Add(LineVm.Header(s.Get("scholar.students")));
            if (offers > 0)
                vm.Lines.Add(new LineVm(s.Plural("scholar.offerTitle", offers), null, Why, 0)
                    { Icon = "school", Action = ActionVm.Open("scholarCard", s.Get("scholar.choose"), new SheetRequest(Kind, 0)) });
            foreach (Scholarship x in students)
            {
                Citizen c = Person(ctx, x.CitizenId);
                if (c == null) continue;
                long id = x.CitizenId;
                string name = TownWords.Name(ctx, c);
                var see = ActionVm.Open("see:" + id, s.Get("action.see"), new SheetRequest("Citizen", id));
                LineVm line;
                if (x.StudyLeft > 0)
                {
                    line = new LineVm(s.Get("scholar.rowStudying", "name", name, "subject", Subject(ctx, x.Subject)), null, Why, id)
                    {
                        Note = x.StudyLeft > 1 ? s.Plural("scholar.left", x.StudyLeft, "cost", ctx.Fmt.Coins(ScholarshipRules.Cost(sim))) : s.Get("scholar.lastSeason"),
                        Action = ActionVm.Checked(ctx, "stopScholar:" + id, s.Get("scholar.stop"), null, ActionKind.Danger, at => new StopScholarship(at, id)),
                    };
                }
                else if (x.Subject == ScholarSubject.Nurse || ScholarshipRules.InPost(sim, x))
                {
                    line = new LineVm(s.Get("scholar.rowWorking." + (int)x.Subject, "name", name), null, Why, id)
                        { Note = x.BondLeft > 0 ? s.Plural("scholar.bondLeft", x.BondLeft) : s.Get("scholar.served"), Action = see };
                }
                else
                {
                    bool has = ScholarshipRules.PostBusiness(sim, x.Subject) != null && c.Job == CitizenJob.None; // one working elsewhere is asked nothing
                    line = new LineVm(s.Get("scholar.rowBack", "name", name, "subject", Subject(ctx, x.Subject)), null, Why, id)
                    {
                        Note = x.BondLeft > 0 ? s.Plural("scholar.waitWarn", System.Math.Max(1, Def(ctx).UnfilledCloses - x.Unfilled), "job", s.Get("scholar.job." + (int)x.Subject)) : s.Get("scholar.served"),
                        NoteTone = x.BondLeft > 0 ? Tone.Warn : Tone.Plain,
                        Action = has ? ActionVm.Open("give:" + id, s.Get("scholar.giveShort"), new SheetRequest(BackKind, id)) : see,
                    };
                }
                line.Icon = TownWords.Portrait(ctx, c);
                line.Opens = new SheetRequest("Citizen", id); // tap the row for their card, as a pupil's
                vm.Lines.Add(line);
            }
        }

        // ---- back from study ----

        /// <summary>The card when a graduate is back and their post is not theirs yet, or null.</summary>
        public static SheetVm Back(ViewContext ctx, long citizenId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Scholarship x = ScholarshipRules.Of(sim, citizenId);
            Citizen c = Person(ctx, citizenId);
            if (x == null || c == null || c.Job != CitizenJob.None || x.StudyLeft > 0 || x.Subject == ScholarSubject.Nurse || ScholarshipRules.InPost(sim, x)) return null;
            ScholarshipDef d = Def(ctx);
            var vm = new SheetVm
            {
                Icon = TownWords.Portrait(ctx, c), Title = s.Get("scholar.backTitle." + (int)x.Subject, "name", TownWords.Name(ctx, c)),
                Subtitle = s.Get("scholar.backSubtitle", "n", ctx.Fmt.Integer(Seasons(ctx, x.Subject))),
            };
            Sim.Core.Business.Business b = ScholarshipRules.PostBusiness(sim, x.Subject);
            var notNow = x.Answered ? Close(ctx, s.Get("scholar.notNow"))
                : ActionVm.Checked(ctx, "scholarLater:" + citizenId, s.Get("scholar.notNow"), null, ActionKind.Secondary, at => new AnswerScholarPost(at, citizenId, false));
            if (b == null)
            {
                vm.Lines.Add(new LineVm(s.Get("scholar.need." + (int)x.Subject), null, SubjectWhy, (int)x.Subject) { NoteTone = Tone.Warn });
                vm.Actions.Add(notNow);
                return vm;
            }
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            Applicant a = HiringRules.TownApplicant(sim, c, b.Id);
            long wage = HiringRules.OfferWage(sim, a, OfferLevel.Asked);
            vm.Lines.Add(new LineVm(s.Get("scholar.jobRow"), s.Get("scholar.jobTitle." + (int)x.Subject), PostWhy, citizenId));
            vm.Lines.Add(new LineVm(s.Get("scholar.wageRow"), ctx.Fmt.Coins(wage), PostWhy, citizenId));
            vm.Lines.Add(new LineVm(s.Get("scholar.effectRow." + (int)x.Subject), Effect(ctx, x.Subject, b), PostWhy, citizenId));
            Worker old = sim.State.People.ManagerAt(b.Id) ?? sim.State.People.WorkerAt(b.Id);
            long severance = 0;
            if (old != null)
            {
                vm.Lines.Add(new LineVm(s.Get(old.IsManager ? "scholar.holderManager" : "scholar.holder", "name", TownWords.Name(ctx, old.CitizenId, old.Name)), s.Get("scholar.letGo")));
                if (old.SeasonsWorked > 0) severance = Money.MulRate(old.Wage, sim.Config.Game.People.Hand.SeveranceShare);
                if (severance > 0) vm.Lines.Add(new LineVm(s.Get("scholar.severance", "business", BusinessWords.InSentence(ctx, t)), ctx.Fmt.Coins(severance)));
            }
            else if (b.Worker == WorkerKind.Founder) vm.Lines.Add(new LineVm(s.Get("scholar.youRun"), s.Get("scholar.youStop")));
            long need = PeopleRules.RestOfSeason(sim, wage) + severance, has = BusinessBooks.CanSpend(sim, b);
            if (has < need)
                vm.Lines.Add(new LineVm(s.Get("scholar.short", "amount", ctx.Fmt.Coins(need - has), "business", BusinessWords.InSentence(ctx, t)), null) { NoteTone = Tone.Warn });
            vm.Actions.Add(notNow);
            vm.Actions.Add(ActionVm.Checked(ctx, "scholarGive:" + citizenId, s.Get("scholar.give"), null, ActionKind.Primary, at => new AnswerScholarPost(at, citizenId, true)));
            return vm;
        }

        internal static string Effect(ViewContext ctx, ScholarSubject sub, Sim.Core.Business.Business b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            ScholarshipDef d = Def(ctx);
            switch (sub)
            {
                case ScholarSubject.Teacher:
                    return s.Get("scholar.effect.0", "from", ctx.Fmt.Integer(TuitionRules.Def(sim, b).GainPerSeason), "to", ctx.Fmt.Integer(d.TuitionGain));
                case ScholarSubject.Engineer:
                    long days = BusinessRules.TypeOf(sim, b).Crew.Sizes[b.Crewed.Size].Capacity;
                    return s.Get("scholar.effect.2", "from", ctx.Fmt.Integer(days), "to", ctx.Fmt.Integer(days + Money.MulRate(days, d.MasonDaysBoost)));
                default:
                    Fixed share = PrivateClinicRules.Def(sim, b).Share;
                    return s.Get("scholar.effect.3", "from", ctx.Fmt.Percent(share), "to", ctx.Fmt.Percent(share + d.DoctorShareBoost));
            }
        }

        // ---- the confirm cards ----

        internal static string CardSubject(ViewContext ctx, long citizenId, ScholarSubject? sub)
        {
            Citizen c = Person(ctx, citizenId);
            if (c == null) return null;
            ScholarSubject subject = sub ?? ScholarshipRules.Of(ctx.Sim, citizenId)?.Subject ?? ScholarSubject.Teacher;
            return ctx.Strings.Get("scholar.cardSubject", "name", TownWords.Name(ctx, c), "subject", Subject(ctx, subject));
        }

        internal static void SponsorCard(ViewContext ctx, ConfirmCardVm vm, SponsorStudent c)
        {
            var s = ctx.Strings;
            int more = Seasons(ctx, c.Subject) - 1;
            vm.Rows.Add(new ConfirmRowVm(s.Plural("scholar.cardPay", more), ctx.Fmt.Coins(ScholarshipRules.Cost(ctx.Sim))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("scholar.cardBond"), s.Plural("scholar.seasons", Def(ctx).BondSeasons)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(ctx.Sim.State.Ledger.Cash - ScholarshipRules.Cost(ctx.Sim)), true));
        }

        internal static void StopCard(ViewContext ctx, ConfirmCardVm vm, long citizenId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Scholarship x = ScholarshipRules.Of(sim, citizenId);
            long paid = 0;
            foreach (JournalEntry e in sim.State.Ledger.Entries)
                if (e.DescriptionKey == "ledger.scholarship" && e.Reference == "citizen:" + citizenId)
                    foreach (Posting p in e.Postings) if (p.Account == Account.GiftsToVillage) paid += p.Amount;
            vm.Rows.Add(new ConfirmRowVm(s.Get("scholar.cardPaid"), ctx.Fmt.Coins(paid)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("scholar.cardSaved"), ctx.Fmt.Coins((x.StudyLeft - 1) * ScholarshipRules.Cost(sim)), true));
        }
    }

    public static partial class WhyView
    {
        private static WhyVm ScholarWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ScholarshipDef d = ScholarshipRules.Def(sim);
            Scholarship x = ScholarshipRules.Of(sim, id);
            Citizen c = sim.State.Citizens.Citizen(id);
            WhyVm vm = New(ctx, "why.scholar.title", x == null || c == null ? "" : TownWords.Name(ctx, c));
            if (x != null)
            {
                Row(vm, ctx, "why.scholar.cost", Money(ctx, ScholarshipRules.Cost(sim)));
                if (x.StudyLeft > 0) Row(vm, ctx, "why.scholar.left", ctx.Fmt.Integer(x.StudyLeft));
                else Row(vm, ctx, "why.scholar.bond", ctx.Fmt.Integer(x.BondLeft));
            }
            Text(vm, ctx, "why.scholar.text", "bond", ctx.Fmt.Integer(d.BondSeasons), "wait", ctx.Fmt.Integer(d.UnfilledCloses));
            return vm;
        }

        private static WhyVm ScholarMarks(ViewContext ctx, long id)
        {
            Citizen c = ctx.Sim.State.Citizens.Citizen(id);
            WhyVm vm = New(ctx, "why.scholarMarks.title", c == null ? "" : ctx.Fmt.Integer(c.Crafting.RoundToLong()));
            Text(vm, ctx, "why.scholarMarks.text", "skill", ctx.Fmt.Integer(ScholarshipRules.Def(ctx.Sim).TrainedSkill));
            return vm;
        }

        /// <summary>The job a graduate is back for: the wage they ask, from their skill, and what they change there.</summary>
        private static WhyVm ScholarPost(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ScholarshipDef d = ScholarshipRules.Def(sim);
            Scholarship x = ScholarshipRules.Of(sim, id);
            Citizen c = sim.State.Citizens.Citizen(id);
            Sim.Core.Business.Business b = x == null ? null : ScholarshipRules.PostBusiness(sim, x.Subject);
            if (c == null || b == null) return New(ctx, "why.scholar.title", "");
            WhyVm vm = New(ctx, "why.scholarPost.title", Money(ctx, HiringRules.OfferWage(sim, HiringRules.TownApplicant(sim, c, b.Id), OfferLevel.Asked)), "name", TownWords.Name(ctx, c));
            Row(vm, ctx, "why.scholarPost.skill", ctx.Fmt.Integer(HiringRules.SkillFor(sim, c, b.Id)));
            if (x.Subject == ScholarSubject.Engineer) Row(vm, ctx, "why.scholarPost.boost", "+" + Pct(ctx, d.EngineerWageBoost));
            Text(vm, ctx, "why.scholarPost.wage");
            Text(vm, ctx, "why.scholarPost.effect." + (int)x.Subject, "pay", ctx.Fmt.Coins(Sim.Core.Market.MarketRules.Indexed(sim, d.TeacherFamilyPay))); // only the teacher's line names it
            Text(vm, ctx, "why.scholar.text", "bond", ctx.Fmt.Integer(d.BondSeasons), "wait", ctx.Fmt.Integer(d.UnfilledCloses));
            return vm;
        }

        private static WhyVm ScholarSubjectWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ScholarshipDef d = ScholarshipRules.Def(sim);
            var subject = (ScholarSubject)id;
            WhyVm vm = New(ctx, "why.scholarSubject.title." + id, Money(ctx, ScholarshipRules.Cost(sim) * d.Seasons[(int)id]));
            Row(vm, ctx, "why.scholarSubject.season", Money(ctx, ScholarshipRules.Cost(sim)));
            Row(vm, ctx, "why.scholarSubject.seasons", ctx.Fmt.Integer(d.Seasons[(int)id]));
            Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
            switch (subject)
            {
                case ScholarSubject.Teacher: Text(vm, ctx, "why.scholarSubject.text.0", "gain", ctx.Fmt.Integer(d.TuitionGain), "pay", Money(ctx, Sim.Core.Market.MarketRules.Indexed(sim, d.TeacherFamilyPay))); break;
                case ScholarSubject.Nurse: Text(vm, ctx, "why.scholarSubject.text.1", "n", ctx.Fmt.Integer(d.NurseCapacity), "wage", Money(ctx, ScholarshipRules.NurseWage(sim))); break;
                case ScholarSubject.Engineer: Text(vm, ctx, "why.scholarSubject.text.2", "work", Pct(ctx, d.MasonDaysBoost), "wage", Pct(ctx, d.EngineerWageBoost)); break;
                default: Text(vm, ctx, "why.scholarSubject.text.3", "pct", Pct(ctx, d.DoctorShareBoost)); break;
            }
            Text(vm, ctx, "why.scholar.text", "bond", ctx.Fmt.Integer(d.BondSeasons), "wait", ctx.Fmt.Integer(d.UnfilledCloses));
            return vm;
        }
    }
}
