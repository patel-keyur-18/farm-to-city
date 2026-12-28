using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>
    /// The hiring board (spec 015 §7), in the Store's layout: a list of open jobs and a page for each (ADR 0317: a farm hand, and each business's worker), the
    /// post, and who's asking, each with Talk, a reference and an offer. Opened as the "Word" sheet with the place's id.
    /// </summary>
    public static class HiringBoard
    {
        /// <summary>The job's name: "Farm hand", "Miller".</summary>
        public static string Role(ViewContext ctx, long place)
        {
            if (place == HiringRules.ManagerPlace) return ctx.Strings.Get("board.manager");
            if (place == HiringRules.HoldingPlace) return ctx.Strings.Get("board.generalManager");
            if (place == HiringRules.SupervisorPlace) return ctx.Strings.Get("board.supervisor");
            if (Sim.Core.Equipment.OperatorRules.IsPlace(place))
                return ctx.Strings.Get("board.operator." + ctx.Sim.Config.Game.Equipment.Machines[Sim.Core.Equipment.OperatorRules.KindOf(place)].Id);
            if (place < 0) return ctx.Strings.Get("board.masons");
            if (place == 0) return ctx.Strings.Get("board.hand");
            Business b = ctx.Sim.State.Businesses.Find(place);
            string role = ctx.Strings.Get("business.role." + BusinessRules.TypeOf(ctx.Sim, b).Worker);
            return char.ToUpperInvariant(role[0]) + role.Substring(1);
        }

        /// <summary>The places with a job: your fields, then each business not closed, in id order.</summary>
        public static List<long> Places(Simulation sim)
        {
            var list = new List<long> { 0 };
            if (Sim.Core.Equipment.EquipmentRules.On(sim) && sim.State.People != null) // a ploughman or a driver (spec 044 §3.2): a machine of yours with no hired one
                foreach (Sim.Core.Equipment.Machine m in sim.State.Equipment.Machines)
                    if (sim.Config.Game.Equipment.Machines[m.Kind].NeedsOperator && Sim.Core.Equipment.OperatorRules.Of(sim, m) != Sim.Core.Equipment.OperatorKind.Hired)
                        list.Add(Sim.Core.Equipment.OperatorRules.Place(m.Kind));
            if (sim.State.Businesses == null) { if (Sim.Core.Town.ConstructionRules.On(sim)) list.Add(-1); return list; }
            foreach (Business b in sim.State.Businesses.Businesses) if (b.Status != BusinessStatus.Closed) list.Add(b.Id);
            if (ManagerRules.On(sim) && sim.State.Businesses.Businesses.Exists(b => b.Status != BusinessStatus.Closed)) list.Add(HiringRules.ManagerPlace); // spec 028 §3.2: one post for the town's managers
            if (HoldingRules.On(sim) && sim.State.Businesses.Businesses.Exists(b => b.Status != BusinessStatus.Closed)) list.Add(HiringRules.HoldingPlace); // spec 043 §3.6
            if (WorkplaceRules.On(sim)) list.Add(HiringRules.SupervisorPlace); // spec 028 §3.9: the farm's supervisor
            if (Sim.Core.Town.ConstructionRules.On(sim)) list.Add(-1); // the town's masons (spec 025 §3.2)
            return list;
        }

        /// <summary>The board itself: the list of open jobs (ADR 0317, Preview 61). <see cref="Build"/> is one job's page.</summary>
        public const string ListKind = "OpenJobs";

        /// <summary>Whether a place still takes a hire: nobody hired there (you may run it), and not a company whose drivers come by themselves (spec 039 G10).</summary>
        private static bool Vacant(Simulation sim, long place)
        {
            if (place == 0 || place == -1) return true; // a farm hand; the town's masons, to look at
            if (HiringRules.BusinessPlace(sim, place) != RejectReason.None) return false;
            return place < 0 || Sim.Core.Equipment.OperatorRules.IsPlace(place) || sim.State.Businesses.Find(place) == null || !BusinessRules.TypeOf(sim, sim.State.Businesses.Find(place)).Headless;
        }

        /// <summary>Open jobs by what they need of you: people already asking, places shut until you hire, and the hires you could make besides. Filled jobs are on each business's own card.</summary>
        public static SheetVm OpenJobs(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "letter", Title = s.Get("board.title"), Subtitle = s.Get("board.listSubtitle") };
            var asking = new List<LineVm>();
            var shut = new List<LineVm>();
            var besides = new List<LineVm>();
            foreach (long place in Places(sim))
            {
                if (!Vacant(sim, place)) continue;
                Business b = place > 0 && !Sim.Core.Equipment.OperatorRules.IsPlace(place) ? sim.State.Businesses?.Find(place) : null;
                bool closed = b != null && b.Worker == WorkerKind.None;
                LineVm row = JobRow(ctx, place, b);
                int n = sim.State.People.ApplicantsFor(place).Count;
                string scholar = ScholarSheet.WaitingFor(ctx, place);
                JobPost post = sim.State.People.PostAt(place);
                string label = s.Get("business.workerHire");
                if (n > 0 || scholar != null)
                {
                    row.Note = n > 0 ? s.Plural("board.asking", n) : scholar;
                    label = s.Get("action.choose");
                }
                else if (post != null)
                {
                    row.Note = s.Get("people.postActive", "time", ctx.Fmt.Duration(post.ExpiresAt - ctx.Now));
                    label = s.Get("action.see");
                }
                else if (place == -1) label = s.Get("action.see");
                if (n > 0 || scholar != null || post != null) row.NoteTone = Tone.Good;
                row.Action = ActionVm.Open("job:" + place, label, new SheetRequest("Word", place));
                (n > 0 || scholar != null ? asking : closed ? shut : besides).Add(row);
            }
            if (asking.Count + shut.Count == 0) vm.Lines.Add(new LineVm(s.Get("board.allFilled"), null));
            Section(vm, s.Get("board.hdrAsking"), asking);
            Section(vm, s.Get("board.hdrShut"), shut);
            Section(vm, s.Get("board.hdrBesides"), besides);
            return vm;
        }

        private static void Section(SheetVm vm, string header, List<LineVm> rows)
        {
            if (rows.Count == 0) return;
            vm.Lines.Add(LineVm.Header(header));
            vm.Lines.AddRange(rows);
        }

        /// <summary>"Tutor · Tuition centre", what it usually pays and, for a hire you don't need, what it would do for you.</summary>
        private static LineVm JobRow(ViewContext ctx, long place, Business b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (place == -1)
                return new LineVm(s.Get("board.masons"), s.Get("board.masonsN", "n", ctx.Fmt.Integer(Sim.Core.Town.ConstructionRules.AllMasons(sim).Count), "free", ctx.Fmt.Integer(Sim.Core.Town.ConstructionRules.FreeMasons(sim).Count)), BuildingSheet.Why, BuildingSheet.MasonsTown) { Icon = "person_labourer_m" };
            if (place == HiringRules.ManagerPlace)
                return new LineVm(Role(ctx, place), s.Get("board.managerPay", "pct", ctx.Fmt.Percent(sim.Config.Game.Managers.WageOfRole)), "managerWage", 0) { Icon = "person_hand_m", Note = s.Get("board.managerDoes") };
            if (place == HiringRules.HoldingPlace)
                return new LineVm(Role(ctx, place), s.Get("hold.usual", "wage", ctx.Fmt.Coins(HoldingRules.Asked(sim, Fixed.FromInt(50))), "pct", ctx.Fmt.Percent(sim.Config.Game.Managers.Holding.ProfitShare)), "holdingWage", 0) { Icon = "person_hand_f", Note = s.Get("board.generalDoes") };
            string pay = s.Get("board.usual", "wage", ctx.Fmt.Coins(HiringRules.AskedWage(sim, place, Fixed.FromInt(50), false)));
            if (place == HiringRules.SupervisorPlace) return new LineVm(Role(ctx, place), pay, "supervisor", 0) { Icon = "person_hand_m", Note = s.Get("board.supervisorDoes") };
            if (place == 0) return new LineVm(Role(ctx, place), pay, "jobUsual", 0) { Icon = "person_hand_m", Note = s.Get("board.handDoes") };
            if (b != null)
                return new LineVm(JobAt(ctx, b), pay, "jobUsual", place)
                    { Icon = BusinessRules.TypeOf(sim, b).Id, Note = b.Worker == WorkerKind.Founder ? s.Get("board.youRunItShort") : null };
            Sim.Core.Definitions.MachineDef m = sim.Config.Game.Equipment.Machines[Sim.Core.Equipment.OperatorRules.KindOf(place)];
            bool idle = Sim.Core.Equipment.OperatorRules.Of(sim, Sim.Core.Equipment.EquipmentRules.OfKind(sim, Sim.Core.Equipment.OperatorRules.KindOf(place))) == Sim.Core.Equipment.OperatorKind.None;
            return new LineVm(s.Get("board.jobAt", "role", Role(ctx, place), "place", s.Get(m.NameKey)), pay, "jobUsual", place)
                { Icon = m.Id, Note = s.Get(idle ? "board.machineIdle" : "board.machineWorked"), NoteTone = idle ? Tone.Warn : Tone.Plain };
        }

        /// <summary>"Tutor · Tuition centre"; with a branch of the same kind open, "Tea maker · Tea stall 2".</summary>
        private static string JobAt(ViewContext ctx, Business b)
        {
            List<Business> same = ctx.Sim.State.Businesses.Businesses.FindAll(x => x.Type == b.Type && x.Status != BusinessStatus.Closed);
            string name = BusinessWords.Name(ctx, BusinessRules.TypeOf(ctx.Sim, b));
            return ctx.Strings.Get("board.jobAt", "role", Role(ctx, b.Id), "place", same.Count > 1 ? name + " " + ctx.Fmt.Integer(same.IndexOf(b) + 1) : name);
        }

        /// <summary>One job's page: what it is and pays, the post, and who is asking. A place that is gone shows the list.</summary>
        public static SheetVm Build(ViewContext ctx, long place, string arg = null)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!Places(sim).Contains(place)) return OpenJobs(ctx);
            Business at = place > 0 && !Sim.Core.Equipment.OperatorRules.IsPlace(place) ? sim.State.Businesses?.Find(place) : null;
            var vm = new SheetVm
            {
                Icon = "letter", Title = s.Get("board.title"),
                Subtitle = at == null ? Role(ctx, place) : JobAt(ctx, at),
            };
            if (place == HiringRules.ManagerPlace) ManagerSheet.AddJob(ctx, vm);
            else if (place == HiringRules.HoldingPlace) HoldingSheet.AddJob(ctx, vm);
            else if (place == HiringRules.SupervisorPlace) { WorkplaceSheet.AddJob(ctx, vm); WorkplaceSheet.AddGreyPost(ctx, vm); }
            else if (Sim.Core.Equipment.OperatorRules.IsPlace(place))
                vm.Lines.Add(new LineVm(Role(ctx, place), s.Get("board.usual", "wage", ctx.Fmt.Coins(HiringRules.AskedWage(sim, place, Fixed.FromInt(50), false))), "jobUsual", place)
                    { Icon = "person_hand_m", Note = s.Get("board.operatorWhere." + sim.Config.Game.Equipment.Machines[Sim.Core.Equipment.OperatorRules.KindOf(place)].Id) });
            else if (place < 0) { BuildingSheet.MasonList(ctx, vm); return vm; }
            else AddJob(ctx, vm, place);
            AddPost(ctx, vm, place);
            AddApplicants(ctx, vm, place, arg);
            return vm;
        }

        /// <summary>What the job is and its usual wage; who has it now.</summary>
        private static void AddJob(ViewContext ctx, SheetVm vm, long place)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long usual = HiringRules.AskedWage(sim, place, Fixed.FromInt(50), false);
            string where = place == 0 ? s.Get("board.handWhere") : s.Get(BusinessWords.Key(ctx, "board.businessWhere", BusinessRules.TypeOf(sim, sim.State.Businesses.Find(place))), "business", BusinessWords.Name(ctx, BusinessRules.TypeOf(sim, sim.State.Businesses.Find(place))).ToLowerInvariant());
            vm.Lines.Add(new LineVm(Role(ctx, place), s.Get("board.usual", "wage", ctx.Fmt.Coins(usual)), "jobUsual", place)
                { Icon = place == 0 ? "person_hand_m" : BusinessRules.TypeOf(sim, sim.State.Businesses.Find(place)).Id, Note = where });
            if (place == 0) return;
            Business b = sim.State.Businesses.Find(place);
            Worker w = sim.State.People.StaffAt(place);
            if (w != null)
                vm.Lines.Add(new LineVm(s.Get("board.worksHere"), TownWords.Name(ctx, w.CitizenId, w.Name) + " · " + PeopleWords.Band(ctx, (int)w.Skill.RoundToLong()), "businessWorker", place)
                    {
                        Icon = PeopleWords.Female(ctx, w.Name) ? "person_hand_f" : "person_hand_m", Stars = PeopleWords.Stars(ctx, (int)w.Skill.RoundToLong(), (int)w.Skill.RoundToLong()),
                        Note = s.Get("board.letGoOnCard"), Action = ActionVm.Open("business:" + place, s.Get("action.see"), new SheetRequest("Business", place)),
                    });
            else if (b.Worker == WorkerKind.Founder)
                vm.Lines.Add(new LineVm(s.Get("board.worksHere"), s.Get("business.workerYou"), "businessWorker", place) { Icon = "person_founder", Note = s.Get("board.youRunIt") });
        }

        private static void AddPost(ViewContext ctx, SheetVm vm, long place)
        {
            Simulation sim = ctx.Sim;
            PeopleState p = sim.State.People;
            var s = ctx.Strings;
            if (place != 0 && HiringRules.BusinessPlace(sim, place) != RejectReason.None) return;
            ScholarSheet.Waiting(ctx, vm, place, p.ApplicantsFor(place)); // first: no word is needed, and it costs nothing
            JobPost post = p.PostAt(place);
            if (post != null)
            {
                vm.Lines.Add(new LineVm(s.Get(post.AboveMarket ? "people.postAbove" : "people.postMarket"),
                    s.Get("people.postActive", "time", ctx.Fmt.Duration(post.ExpiresAt - ctx.Now)), "post") { Icon = "letter" });
                return;
            }
            long cost = MarketRules.Indexed(sim, sim.Config.Game.People.JobPost.Cost);
            foreach (bool above in new[] { false, true })
            {
                bool am = above;
                long at = place;
                bool sup = place == HiringRules.SupervisorPlace; // a supervisor comes from outside the town: no one of yours applies
                var line = new LineVm(s.Get(am ? "people.postAbove" : "people.postMarket"), s.Get(sup ? (am ? "supervisor.postAboveWhy" : "supervisor.postMarketWhy") : am ? "board.postAboveWhy" : place == 0 ? "people.postMarketWhy" : "board.postMarketWhy"), "post")
                    { Icon = am ? "person_hand_f" : "person_hand_m" };
                line.Action = ActionVm.Checked(ctx, (am ? "postAbove:" : "postMarket:") + place, s.Get("action.post"), ctx.Fmt.Coins(cost), ActionKind.Secondary, t => new PostJob(t, at, am));
                vm.Lines.Add(line);
            }
        }

        private static void AddApplicants(ViewContext ctx, SheetVm vm, long place, string arg)
        {
            Simulation sim = ctx.Sim;
            PeopleState p = sim.State.People;
            var s = ctx.Strings;
            if (place != 0 && HiringRules.BusinessPlace(sim, place) != RejectReason.None) return;
            vm.Lines.Add(LineVm.Header(s.Get("people.applicants")));
            List<Applicant> list = p.ApplicantsFor(place);
            list.Sort((x, y) => x.CitizenId != 0 == (y.CitizenId != 0) ? x.Id.CompareTo(y.Id) : x.CitizenId != 0 ? -1 : 1); // your townspeople first
            if (list.Count == 0)
            {
                long next = place == 0 ? p.NextApplicantAt : p.PostAt(place)?.NextApplicantAt ?? 0;
                string when = next > ctx.Now ? s.Get("people.nextIn", "time", ctx.Fmt.Duration(next - ctx.Now))
                    : place == 0 && PeopleRules.EmptyHut(sim) == null ? s.Get("board.handNeedsHome") : s.Get(p.PostAt(place) != null ? "people.nextSoon" : "board.postFirst");
                vm.Lines.Add(new LineVm(s.Get("people.nobody"), when));
            }
            foreach (Applicant a in list)
            {
                Applicant ap = a;
                PeopleRules.SkillRange(sim, a, out int lo, out int hi);
                string traits = PeopleWords.Trait(ctx, a.Trait1) + " · " + (a.SecondTraitKnown ? PeopleWords.Trait(ctx, a.Trait2) : "?");
                bool boss = place == HiringRules.ManagerPlace, general = place == HiringRules.HoldingPlace;
                if (boss || general) traits = ManagerWords.Style(ctx, ManagerRules.StyleOf(sim, a)) + " · " + traits;
                var line = new LineVm(PeopleWords.Name(ctx, a.Name), PeopleWords.Range(ctx, lo, hi) + " · " + traits, boss ? "managerApplicant" : general ? "holdingApplicant" : "applicant", a.Id)
                    { Stars = PeopleWords.Stars(ctx, lo, hi), Icon = PeopleWords.Female(ctx, a.Name) ? "person_hand_f" : "person_hand_m", Note = From(ctx, a) };
                if (general) line.Note = HoldingSheet.ApplicantSaves(ctx, lo, hi) + ". " + line.Note;
                if (a.CitizenId != 0 && Sim.Core.Town.ScholarshipRules.CanTake(sim, sim.State.Citizens.Citizen(a.CitizenId), place)) // spec 043 §3.7: your scholar, and what they ask
                {
                    long wage = HiringRules.OfferWage(sim, a, OfferLevel.Asked);
                    line.Note = Sim.Core.Town.ScholarshipRules.Of(sim, a.CitizenId) is Sim.Core.Town.Scholarship yours ? s.Get("scholar.board." + (int)yours.Subject, "wage", ctx.Fmt.Coins(wage))
                        : CollegeSheet.BoardNote(ctx, sim.State.Citizens.Citizen(a.CitizenId), wage); // a graduate of the college (spec 049 §3.2)
                }
                if (a.Countered)
                {
                    line.Note = boss || general ? s.Get("board.counteredManager") : s.Get("board.countered", "wage", ctx.Fmt.Coins(HiringRules.OfferWage(sim, a, OfferLevel.Asked)));
                    line.NoteTone = Tone.Warn;
                }
                line.Action = general ? ActionVm.Open("offer:" + a.Id, s.Get("board.offer"), new SheetRequest(HoldingSheet.OfferKind, a.Id))
                    : boss ? ActionVm.Open("offer:" + a.Id, s.Get("board.offer"), new SheetRequest(ManagerSheet.OfferKind, a.Id, arg)) // the business whose page led here, chosen already
                    : ActionVm.Open("offer:" + a.Id, s.Get("board.offer"), new SheetRequest("JobOffer", a.Id, place.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                vm.Lines.Add(line);
                if (!a.SecondTraitKnown)
                {
                    var talk = new LineVm(s.Get("people.talkTo", "name", PeopleWords.First(ctx, a.Name)), s.Get("people.talkWhy"));
                    talk.Action = ActionVm.Checked(ctx, "interview:" + a.Id, s.Get("action.interview"), null, ActionKind.Secondary, t => new Interview(t, ap.Id));
                    vm.Lines.Add(talk);
                }
                if (a.SkillKnown) continue;
                if (a.ReferenceAt == 0)
                {
                    var check = new LineVm(s.Get("board.reference", "name", PeopleWords.First(ctx, a.Name)), s.Get("board.referenceWhy"), "jobReference", a.Id);
                    check.Action = ActionVm.Checked(ctx, "reference:" + a.Id, s.Get("board.ask"),
                        ctx.Fmt.Coins(MarketRules.Indexed(sim, sim.Config.Game.People.Hiring.ReferenceCost)), ActionKind.Secondary, t => new CheckReference(t, ap.Id));
                    vm.Lines.Add(check);
                }
                else if (!a.ReferenceDone)
                    vm.Lines.Add(new LineVm(s.Get("board.referenceOut"), s.Get("board.referenceBack", "time", ctx.Fmt.Duration(a.ReferenceAt - ctx.Now)), "jobReference", a.Id));
                else
                    vm.Lines.Add(new LineVm(s.Get("board.referenceSays"), s.Get(HiringRules.LeftOnGoodTerms(sim, a) ? "board.goodTerms" : "board.letGo"), "jobReference", a.Id)
                        { NoteTone = HiringRules.LeftOnGoodTerms(sim, a) ? Tone.Plain : Tone.Warn });
            }
        }

        /// <summary>"From your town", "Would live in your hut", "Comes daily from a neighbouring village", or a regular's.</summary>
        private static string From(ViewContext ctx, Applicant a)
        {
            var s = ctx.Strings;
            if (a.CitizenId != 0) return s.Get("board.fromTown");
            if (a.FromRosterId != 0) return s.Get("board.regular");
            return s.Get(a.Place == 0 ? "board.liveInHut" : "board.commutes");
        }

        /// <summary>The offer (spec 015 §3.3): at the asked wage, 10% less or 10% more, each with how likely it's taken and what's paid now.</summary>
        public static SheetVm Offer(ViewContext ctx, long applicantId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Applicant a = sim.State.People.Applicant(applicantId);
            if (a == null) return new SheetVm { Icon = "letter", Title = s.Get("reject.UnknownApplicant") };
            return Offer(ctx, a, (t, l) => new OfferContract(t, applicantId, l));
        }

        /// <summary>Offering work as a hand from a townsperson's card (ADR 0083 §3): the board's offer, no post, sent as <see cref="OfferTownsperson"/>.</summary>
        public static SheetVm TownOffer(ViewContext ctx, long citizenId)
        {
            Simulation sim = ctx.Sim;
            Citizen c = sim.State.Citizens?.Citizen(citizenId);
            if (c == null || !HouseholdRules.WorksOutside(sim, c)) return new SheetVm { Icon = "letter", Title = ctx.Reject(RejectReason.NotAWorker) };
            Applicant a = sim.State.People.Applicants.Find(x => x.CitizenId == c.Id && x.Place == 0) ?? HiringRules.TownApplicant(sim, c, 0);
            return Offer(ctx, a, (t, l) => new OfferTownsperson(t, citizenId, l));
        }

        private static SheetVm Offer(ViewContext ctx, Applicant a, System.Func<long, OfferLevel, Command> send)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string house = Housing(ctx, a);
            var vm = new SheetVm
            {
                Icon = PeopleWords.Female(ctx, a.Name) ? "person_hand_f" : "person_hand_m", Title = s.Get("board.offerTitle", "name", PeopleWords.First(ctx, a.Name)),
                Subtitle = s.Get("board.offerSubtitle", "role", Role(ctx, a.Place).ToLowerInvariant()),
            };
            if (a.Countered)
                vm.Lines.Add(new LineVm(s.Get("board.counterLine"), ctx.Fmt.Coins(HiringRules.OfferWage(sim, a, OfferLevel.Asked)), "jobWage", a.Id) { Note = s.Get("board.counterNote"), NoteTone = Tone.Warn });
            bool business = a.Place > 0; // a ploughman or driver is paid from your cash, like a hand
            foreach (OfferLevel level in new[] { OfferLevel.Asked, OfferLevel.Low, OfferLevel.High })
            {
                OfferLevel l = level;
                long wage = HiringRules.OfferWage(sim, a, level);
                string at = level == OfferLevel.Asked ? "board.atAsked" : level == OfferLevel.Low ? "board.atLow" : "board.atHigh";
                string note = level == OfferLevel.Asked ? "board.noteAsked" : level == OfferLevel.Low ? "board.noteLow" : "board.noteHigh";
                var line = new LineVm(s.Get(at, "wage", ctx.Fmt.Coins(wage)), Chance(ctx, HiringRules.AcceptChance(sim, a, level)), "jobWage", a.Id) { Note = s.Get(note) };
                if (house != null) line.Note += ". " + (house.Length == 0 ? HouseInPay(ctx, wage) : house);
                long now = PayNow(sim, a.Place, wage);
                line.Action = ActionVm.Checked(ctx, "offer" + level + ":" + a.Id, s.Get("action.offer"),
                    s.Get(business ? "board.nowBusiness" : "board.now", "now", ctx.Fmt.Coins(now)), level == OfferLevel.Asked ? ActionKind.Primary : ActionKind.Secondary,
                    t => send(t, l));
                vm.Lines.Add(line);
            }
            return vm;
        }

        /// <summary>
        /// What an accepted offer takes now: the rest of the season's wage and, for a machine's operator, the diesel their naming buys.
        /// Worked out here, not previewed: a preview would roll the applicant's answer and give it away.
        /// </summary>
        internal static long PayNow(Simulation sim, long place, long wage)
        {
            long now = PeopleRules.RestOfSeason(sim, wage);
            if (Sim.Core.Equipment.OperatorRules.IsPlace(place))
                now += Sim.Core.Equipment.OperatorRules.DieselDue(sim, Sim.Core.Equipment.EquipmentRules.OfKind(sim, Sim.Core.Equipment.OperatorRules.KindOf(place)));
            return now;
        }

        /// <summary>
        /// The house as part of a townsperson's pay (spec 014 §3.6, ADR 0083): null when it doesn't apply (a migrant, a business job, not
        /// in a family house); empty when the house would be part of this hand's pay (see <see cref="HouseInPay"/>); else the sentence
        /// that it's already in another hand's pay.
        /// </summary>
        private static string Housing(ViewContext ctx, Applicant a)
        {
            Simulation sim = ctx.Sim;
            if (a.Place != 0 || a.CitizenId == 0) return null;
            Household x = sim.State.Citizens.Household(sim.State.Citizens.Citizen(a.CitizenId).HouseholdId);
            if (x == null || !HouseholdRules.InFamilyHouse(sim, x)) return null;
            Hand other = MigrationRules.HousedBy(sim, x);
            return other == null ? "" : ctx.Strings.Get("board.houseInOthersPay", "name", PeopleWords.First(ctx, other.Name));
        }

        /// <summary>"From next season: 24,000 cash + the house (6,000)".</summary>
        private static string HouseInPay(ViewContext ctx, long wage)
        {
            long house = LeaseRules.TypicalRent(ctx.Sim);
            return ctx.Strings.Get("board.houseInPay", "cash", ctx.Fmt.Coins(System.Math.Max(0, wage - house)), "house", ctx.Fmt.Coins(house));
        }

        /// <summary>A chance in words, never a number (ADR 0039 §7): certain, very likely, likely, maybe.</summary>
        private static string Chance(ViewContext ctx, Fixed p)
        {
            string key = p >= Fixed.One ? "board.sure" : p >= Fixed.Parse("0.9") ? "board.veryLikely" : p >= Fixed.Parse("0.75") ? "board.likely" : "board.maybe";
            return ctx.Strings.Get(key);
        }
    }
}
