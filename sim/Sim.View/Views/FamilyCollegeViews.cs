using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Your own child at the college (spec 049 §3.5, US-351, Preview 83): the choice on their card, the subject, the cards before you pay or give a post, the row on the hiring board and a daughter's match.
    /// </summary>
    public static class FamilyCollegeSheet
    {
        public const string Kind = "FamilyStudy", CollegeWhy = "familyCollege", SubjectWhy = "familySubject", PostWhy = "familyPost";

        private static readonly ScholarSubject[] Subjects = { ScholarSubject.Teacher, ScholarSubject.Engineer, ScholarSubject.Doctor };

        private static string G(Citizen c) { return c.Female ? "her" : "his"; }

        private static string Coins(ViewContext ctx, long n) { return ctx.Fmt.Coins(n); }

        private static string First(ViewContext ctx, Citizen c) { return TownWords.First(ctx, c); }

        /// <summary>"Doctor at your private clinic".</summary>
        internal static string PostName(ViewContext ctx, ScholarSubject s) { return ctx.Strings.Get("family.post." + (int)s); }

        /// <summary>The post they hold now, as words, or null.</summary>
        internal static string PostNow(ViewContext ctx, Citizen c)
        {
            return FamilyCollegeRules.PostOf(ctx.Sim, c) != null && ScholarshipRules.Trade(ctx.Sim, c.Id) is ScholarSubject s ? PostName(ctx, s) : null;
        }

        /// <summary>What a post pays: from the business into your wallet, and the district's part for a teacher.</summary>
        private static string Pays(ViewContext ctx, Citizen c, Business b)
        {
            long wage = FamilyCollegeRules.Wage(ctx.Sim, b, c), more = FamilyCollegeRules.TopUp(ctx.Sim, c, wage);
            string business = BusinessWords.InSentence(ctx, BusinessRules.TypeOf(ctx.Sim, b));
            return more > 0 ? ctx.Strings.Get("family.postPaysMore", "wage", Coins(ctx, wage), "business", business, "more", Coins(ctx, more)) : ctx.Strings.Get("family.postPays", "wage", Coins(ctx, wage), "business", business);
        }

        /// <summary>The study's own row in place of the choices: which season, what the next close takes, and the way home.</summary>
        internal static void Studying(ViewContext ctx, SheetVm vm, Citizen c)
        {
            var s = ctx.Strings;
            long id = c.Id;
            int years = CollegeRules.Def(ctx.Sim).Years;
            vm.Lines.Add(new LineVm(s.Get("family.studying." + (int)c.Subject), s.Get(c.CollegeLeft > 1 ? "family.studyingValue" : "family.studyingLast", "n", ctx.Fmt.Integer(CollegeSheet.SeasonOf(ctx.Sim, c)), "of", ctx.Fmt.Integer(years),
                "fee", Coins(ctx, FamilyCollegeRules.Fee(ctx.Sim))), CollegeWhy, id)
                { Action = ActionVm.Checked(ctx, "leaveCollege", s.Get("family.bringHome." + G(c)), null, ActionKind.Secondary, at => new LeaveCollege(at, id)) });
        }

        /// <summary>After the two everyday choices: the college for a child of the age, or a graduate's posts in your businesses.</summary>
        internal static void Choices(ViewContext ctx, SheetVm vm, Citizen c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!CollegeRules.On(sim) || !FamilyCollegeRules.Mine(sim, c)) return;
            long id = c.Id;
            if (ScholarshipRules.Trade(sim, id) is ScholarSubject trade)
            {
                List<Business> posts = FamilyCollegeRules.Posts(sim, c);
                foreach (Business b in posts)
                {
                    long place = b.Id;
                    bool now = FamilyCollegeRules.PostOf(sim, c) == b;
                    vm.Lines.Add(new LineVm(PostName(ctx, trade), Pays(ctx, c, b), PostWhy, id)
                    {
                        Action = now ? FounderSheet.Chosen(ctx, "post:" + place) : ActionVm.Checked(ctx, "post:" + place, s.Get("action.choose"), null, ActionKind.Primary, at => new GiveFamilyPost(at, id, place)),
                        Note = now && sim.State.People.WorkerAt(place)?.Wage == 0 ? s.Get("family.postUnpaid") : null,
                    });
                }
                if (posts.Count == 0) vm.Lines.Add(new LineVm(PostName(ctx, trade), s.Get("scholar.need." + (int)trade)));
                return;
            }
            RejectReason why = FamilyCollegeRules.CanSend(sim, c);
            if (why == RejectReason.NoCollege || why == RejectReason.NotCollegeAge) return;
            ActionVm go = ActionVm.Open("college", s.Get("action.choose"), new SheetRequest(Kind, id));
            if (why == RejectReason.NeedsSecondary || why == RejectReason.CollegeUnpaid) go = go.As(s.Get("action.choose"), s.Get(why == RejectReason.NeedsSecondary ? "family.needsSecondary." + G(c) : "reject.CollegeUnpaid"));
            vm.Lines.Add(new LineVm(s.Get("college.title"), s.Get("family.collegeValue." + G(c), "n", ctx.Fmt.Integer(CollegeRules.Def(sim).Years), "fee", Coins(ctx, FamilyCollegeRules.Fee(sim))), CollegeWhy, id) { Action = go });
        }

        /// <summary>"What should Arjun study?": each subject, the post it leads to and what that pays; null once they can't be sent.</summary>
        public static SheetVm Build(ViewContext ctx, long citizenId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Citizen c = sim.State.Citizens?.Citizen(citizenId);
            RejectReason why = FamilyCollegeRules.CanSend(sim, c);
            if (why != RejectReason.None && why != RejectReason.InsufficientFunds) return null;
            long fee = FamilyCollegeRules.Fee(sim);
            ScholarshipDef d = ScholarshipRules.Def(sim);
            var vm = new SheetVm { Icon = TownWords.Portrait(ctx, c), Title = s.Get("scholar.studyTitle", "name", First(ctx, c)), Subtitle = s.Get("family.studySubtitle." + G(c), "fee", Coins(ctx, fee), "n", ctx.Fmt.Integer(CollegeRules.Def(sim).Years)) };
            foreach (ScholarSubject subject in Subjects)
            {
                ScholarSubject sub = subject;
                long wage = UsualWage(sim, sub);
                string note = s.Get("family.becomes." + (int)sub, "wage", Coins(ctx, wage), "gain", ctx.Fmt.Integer(d.TuitionGain), "usual", ctx.Fmt.Integer(Gain(sim)), "work", ctx.Fmt.Percent(d.MasonDaysBoost),
                    "more", Coins(ctx, Math.Max(0, MarketRules.Indexed(sim, d.TeacherFamilyPay) - wage)));
                if (ScholarshipRules.PostBusiness(sim, sub) == null) note += " " + s.Get("family.noBusiness." + (int)sub);
                vm.Lines.Add(new LineVm(s.Get("scholar.subject." + (int)sub), null, SubjectWhy, (int)sub)
                {
                    Icon = sub == ScholarSubject.Teacher ? "school" : sub == ScholarSubject.Engineer ? "construction_firm" : "health", Note = note,
                    Action = ActionVm.Checked(ctx, "send" + (int)sub, s.Get("family.send"), s.Get("scholar.now", "cost", Coins(ctx, fee)), ActionKind.Primary, at => new SendToCollege(at, citizenId, sub)),
                });
            }
            long outside = HouseholdRules.OutsideSeasonPay(sim);
            vm.Lines.Add(new LineVm(s.Get("family.noPost." + G(c), "then", Coins(ctx, SchoolRules.WithPremium(sim, CollegeRules.Level, outside)), "now", Coins(ctx, SchoolRules.WithPremium(sim, c, outside))), null));
            return vm;
        }

        private static BusinessTypeDef TypeFor(Simulation sim, ScholarSubject sub)
        {
            foreach (BusinessTypeDef t in sim.Config.Game.Businesses.Types) if (ScholarshipRules.Fits(sim, t, sub)) return t;
            return null;
        }

        /// <summary>The post's usual wage for the trade, whether you have the business or not; <see cref="Market"/> is its first-year figure.</summary>
        internal static long UsualWage(Simulation sim, ScholarSubject sub) { return FamilyCollegeRules.UsualWage(sim, Market(sim, sub), sub); }

        internal static long Market(Simulation sim, ScholarSubject sub) { return TypeFor(sim, sub).Wage; }

        /// <summary>The points a season a tuition centre gives without a trained teacher.</summary>
        internal static int Gain(Simulation sim) { return TypeFor(sim, ScholarSubject.Teacher).Tuition.GainPerSeason; }

        // ---- the hiring board ----

        /// <summary>A graduate of yours who could take this very post: the first rows of its board.</summary>
        internal static void Waiting(ViewContext ctx, SheetVm vm, long place)
        {
            Simulation sim = ctx.Sim;
            if (place <= 0 || !FamilyRules.On(sim) || !CollegeRules.On(sim)) return;
            foreach (Citizen c in FamilyRules.Members(sim))
            {
                Business b = FamilyCollegeRules.Posts(sim, c).Find(x => x.Id == place);
                if (b == null || FamilyCollegeRules.PostOf(sim, c) == b) continue;
                long id = c.Id;
                vm.Lines.Add(new LineVm(ctx.Strings.Get("family.canTake", "name", First(ctx, c), "relation", FamilyCard.Relation(ctx, c).ToLowerInvariant()), null, PostWhy, id)
                {
                    Icon = TownWords.Portrait(ctx, c), Note = Pays(ctx, c, b), Action = ActionVm.Checked(ctx, "post:" + id, ctx.Strings.Get("family.givePost"), null, ActionKind.Primary, at => new GiveFamilyPost(at, id, place)),
                });
            }
        }

        /// <summary>The words a daughter's match card adds: the post she would leave; empty for anybody without one.</summary>
        internal static string LeavesPost(ViewContext ctx, Citizen c)
        {
            if (!c.Female || PostNow(ctx, c) == null) return "";
            long back = FamilyCollegeRules.DaysNotWorked(ctx.Sim, c);
            return ctx.Strings.Get("family.leavesPost." + (int)c.Subject) + " " + (back > 0 ? ctx.Strings.Get("family.goesBack", "amount", Coins(ctx, back)) + " " : "");
        }

        /// <summary>A child finished (the subject), or came home unpaid (null): the message and the away card's line; null once they are gone.</summary>
        public static string News(ViewContext ctx, long citizenId, ScholarSubject? done)
        {
            Citizen c = ctx.Sim.State.Citizens?.Citizen(citizenId);
            if (c == null) return null;
            if (done == null) return ctx.Strings.Get("away.childHome", "name", First(ctx, c));
            return ctx.Strings.Get(done == ScholarSubject.Engineer ? "away.childGraduate.2" : "away.childGraduate", "name", First(ctx, c), "subject", CollegeSheet.Trade(ctx, done.Value).ToLowerInvariant());
        }

        // ---- the confirm cards ----

        internal static void SendCard(ViewContext ctx, ConfirmCardVm vm, SendToCollege c)
        {
            var s = ctx.Strings;
            Citizen who = ctx.Sim.State.Citizens.Citizen(c.CitizenId);
            long fee = FamilyCollegeRules.Fee(ctx.Sim), cash = ctx.Sim.State.Ledger.Cash;
            vm.Title = s.Get("family.sendTitle", "name", First(ctx, who));
            vm.Subtitle = s.Get("family.sendSub." + (int)c.Subject);
            vm.Rows.Add(new ConfirmRowVm(s.Get("build.cardNowYours"), Coins(ctx, cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("family.firstFee"), "− " + Coins(ctx, fee)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("build.cardAfterYours"), Coins(ctx, cash - fee), true));
        }

        internal static string SendWarning(ViewContext ctx, SendToCollege c)
        {
            return ctx.Strings.Get("family.sendWarn." + G(ctx.Sim.State.Citizens.Citizen(c.CitizenId)), "n", ctx.Fmt.Integer(CollegeRules.Def(ctx.Sim).Years - 1), "fee", Coins(ctx, FamilyCollegeRules.Fee(ctx.Sim)));
        }

        internal static void LeaveCard(ViewContext ctx, ConfirmCardVm vm, LeaveCollege c)
        {
            var s = ctx.Strings;
            Citizen who = ctx.Sim.State.Citizens.Citizen(c.CitizenId);
            vm.Title = s.Get("family.leaveTitle", "name", First(ctx, who));
            vm.Subtitle = s.Get("family.studying." + (int)who.Subject);
            vm.Rows.Add(new ConfirmRowVm(s.Get("family.seasonsLost"), ctx.Fmt.Integer(CollegeSheet.SeasonOf(ctx.Sim, who) - 1)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("family.feesSaved"), Coins(ctx, (who.CollegeLeft - 1) * FamilyCollegeRules.Fee(ctx.Sim)), true));
        }

        internal static void PostCard(ViewContext ctx, ConfirmCardVm vm, GiveFamilyPost c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Citizen who = sim.State.Citizens.Citizen(c.CitizenId);
            Business b = sim.State.Businesses.Find(c.BusinessId);
            string business = BusinessWords.InSentence(ctx, BusinessRules.TypeOf(sim, b));
            vm.Title = s.Get("family.postTitle." + (int)who.Subject, "name", First(ctx, who));
            vm.Subtitle = s.Get("family.postSub", "business", business);
            Worker old = sim.State.People.StaffAt(b.Id);
            if (old != null) vm.Rows.Add(new ConfirmRowVm(s.Get("family.postHolder", "name", TownWords.Name(ctx, old.CitizenId, old.Name)), s.Get("family.postSeverance", "amount", Coins(ctx, FamilyCollegeRules.Severance(sim, b)), "business", business)));
            else if (b.Worker == WorkerKind.Founder) vm.Rows.Add(new ConfirmRowVm(s.Get("scholar.youRun"), s.Get("scholar.youStop")));
            vm.Rows.Add(new ConfirmRowVm(s.Get("family.postWage", "name", First(ctx, who)), s.Get("family.postInto", "wage", Coins(ctx, FamilyCollegeRules.Wage(sim, b, who) + FamilyCollegeRules.TopUp(sim, who, FamilyCollegeRules.Wage(sim, b, who))))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("scholar.effectRow." + (int)who.Subject), ScholarSheet.Effect(ctx, who.Subject, b), true));
        }
    }

    public static partial class WhyView
    {
        /// <summary>The college for a child of yours: the fee, the seasons, and what it leads to.</summary>
        private static WhyVm FamilyCollege(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            long fee = FamilyCollegeRules.Fee(sim);
            CollegeDef d = CollegeRules.Def(sim);
            WhyVm vm = New(ctx, "why.familyCollege.title", Money(ctx, fee));
            Row(vm, ctx, "why.familyCollege.base", Money(ctx, d.FamilyFee));
            Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
            Row(vm, ctx, "why.familyCollege.all", Money(ctx, fee * d.Years), "n", ctx.Fmt.Integer(d.Years));
            Text(vm, ctx, "why.familyCollege.text", "from", ctx.Fmt.Integer(d.AgeMin), "to", ctx.Fmt.Integer(d.FamilyAgeMax));
            return vm;
        }

        private static WhyVm FamilySubject(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var sub = (ScholarSubject)id;
            WhyVm vm = New(ctx, "why.familySubject.title." + id, Money(ctx, FamilyCollegeSheet.UsualWage(sim, sub)));
            Row(vm, ctx, "why.familyPost.usual", Money(ctx, FamilyCollegeSheet.Market(sim, sub)));
            Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
            if (sub == ScholarSubject.Engineer) Row(vm, ctx, "why.scholarPost.boost", "+" + Pct(ctx, ScholarshipRules.Def(sim).EngineerWageBoost));
            MinWage(vm, ctx, FamilyCollegeSheet.Market(sim, sub), FamilyCollegeSheet.UsualWage(sim, sub));
            Text(vm, ctx, "why.familySubject.text." + id, "gain", ctx.Fmt.Integer(ScholarshipRules.Def(sim).TuitionGain), "usual", ctx.Fmt.Integer(FamilyCollegeSheet.Gain(sim)), "work", Pct(ctx, ScholarshipRules.Def(sim).MasonDaysBoost), "pct", Pct(ctx, ScholarshipRules.Def(sim).DoctorShareBoost));
            Text(vm, ctx, "why.familyPost.text");
            return vm;
        }

        /// <summary>A post's wage for your child: the usual one, the business pays it and you receive it.</summary>
        private static WhyVm FamilyPost(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Citizen c = sim.State.Citizens.Citizen(id);
            List<Business> posts = FamilyCollegeRules.Posts(sim, c);
            if (posts.Count == 0) return New(ctx, "why.familyPost.title", "");
            long wage = FamilyCollegeRules.Wage(sim, posts[0], c), more = FamilyCollegeRules.TopUp(sim, c, wage);
            WhyVm vm = New(ctx, "why.familyPost.title", Money(ctx, wage + more));
            Row(vm, ctx, "why.familyPost.usual", Money(ctx, HiringRules.MarketWage(sim, posts[0].Id)));
            Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
            if (c.Subject == ScholarSubject.Engineer) Row(vm, ctx, "why.scholarPost.boost", "+" + Pct(ctx, ScholarshipRules.Def(sim).EngineerWageBoost));
            MinWage(vm, ctx, HiringRules.MarketWage(sim, posts[0].Id), wage);
            if (more > 0) Row(vm, ctx, "why.familyPost.district", "+" + Money(ctx, more));
            Text(vm, ctx, "why.familyPost.text");
            Text(vm, ctx, "why.familyPost.back");
            return vm;
        }
    }
}
