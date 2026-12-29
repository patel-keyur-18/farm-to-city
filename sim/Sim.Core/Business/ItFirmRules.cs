using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The IT firm (spec 051 §3.5, US-355): 10, 20 or 40 desks on the town's two acres between the college and the hospital. The town's graduates take desks by themselves,
    /// people from other cities the empty ones at a higher wage; all are paid a season ahead. Clients pay at the season's end: a steady desk always, a project desk more
    /// unless its client walks away, one roll a season for all of them, never while you are away.
    /// </summary>
    public static class ItFirmRules
    {
        private const long Hour = 3600;

        public static ItFirmDef Def(Simulation sim, Business b) { return BusinessRules.TypeOf(sim, b).It; }

        /// <summary>Your IT firm, open, or null.</summary>
        public static Business Of(Simulation sim) { return sim.State.Businesses?.Businesses.Find(b => b.It != null && b.Status == BusinessStatus.Open); }

        public static int Desks(Simulation sim, Business b) { return (int)CrewRules.SizeOf(sim, b).Capacity; }

        /// <summary>Everyone at a desk now.</summary>
        public static int People(Business b) { return b.Crewed.Members.Count + b.It.Outsiders; }

        /// <summary>The desks of these people that do projects.</summary>
        public static int OnProjects(Business b, int projects) { return System.Math.Min(projects, People(b)); }

        public static long OwnWage(Simulation sim, BusinessTypeDef t) { return CrewRules.PostWage(sim, t); }

        public static long OutsiderWage(Simulation sim, BusinessTypeDef t) { return MarketRules.Indexed(sim, t.It.OutsiderWage); }

        /// <summary>The grid and the solar park both work.</summary>
        public static bool Powered(Simulation sim) { return PlantRules.Powered(sim) && SolarRules.Working(sim); }

        // ---- the desks ----

        /// <summary>A graduate of any subject: from the town's college, or back from a scholarship.</summary>
        public static bool IsGraduate(Simulation sim, Citizen c) { return ScholarshipRules.Trade(sim, c.Id) != null; }

        /// <summary>It still has a desk for a graduate, empty now or an outsider's at the next close: another crew leaves them to it.</summary>
        internal static bool Wants(Simulation sim)
        {
            Business b = Of(sim);
            return b != null && b.Crewed.Members.Count < Desks(sim, b);
        }

        /// <summary>The town's graduates who would take a desk now, nearest home first.</summary>
        public static List<Citizen> Looking(Simulation sim, int tile) { return sim.State.Citizens == null ? new List<Citizen>() : CrewRules.Candidates(sim, tile, true); }

        /// <summary>At the close: graduates take desks, outsiders the empty ones while the switch is on, and everyone is paid for the season; unpaid, they all go.</summary>
        internal static void Renew(Simulation sim, Business b)
        {
            b.It.Outsiders = 0;
            var changed = new List<Citizen>();
            CrewRules.Drop(sim, b, changed);
            long wage = Seat(sim, b, true, changed);
            if (CrewRules.Pay(sim, b, wage)) { Settled(sim, b, changed); return; }
            CrewRules.Release(sim, b);
            sim.Emit(new WagesMissed(sim.State.Clock.SimTime, b.Id, wage));
        }

        /// <summary>At 6:00, when it opens and when it grows: a graduate takes an empty desk, paid for the days left. Outsiders come at a close, and with new desks.</summary>
        internal static void Fill(Simulation sim, Business b, bool outsiders)
        {
            bool unpaid = !CrewRules.Paid(sim, b);
            var changed = new List<Citizen>();
            if (unpaid) { CrewRules.Release(sim, b); outsiders = true; }
            else CrewRules.Drop(sim, b, changed);
            var seated = new List<long>(b.Crewed.Members);
            int others = b.It.Outsiders;
            long wage = PeopleRules.RestOfSeason(sim, Seat(sim, b, outsiders, changed));
            if (wage == 0 && !unpaid || CrewRules.Pay(sim, b, wage)) { Settled(sim, b, changed); return; }
            // Not enough for the newcomers: those who sat here stay, nobody new comes.
            foreach (long id in b.Crewed.Members.ToArray()) if (!seated.Contains(id)) CrewRules.Unseat(sim, b, id);
            b.It.Outsiders = others;
            foreach (Citizen c in changed) CrewRules.Budget(sim, c); // an elder who retired
        }

        private static void Settled(Simulation sim, Business b, List<Citizen> changed)
        {
            foreach (Citizen c in changed) CrewRules.Budget(sim, c);
            if (changed.Count > 0) sim.Emit(new CrewChanged(sim.State.Clock.SimTime, b.Id, CrewRules.Posts(sim, b), b.Crewed.Members.Count));
        }

        // Seats graduates, then outsiders if they are brought; returns a season's wage of those newly seated (at a close, of everyone).
        private static long Seat(Simulation sim, Business b, bool outsiders, List<Citizen> changed)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            int desks = Desks(sim, b), own = b.Crewed.PaidPeriod >= sim.Period ? b.Crewed.Members.Count : 0, others = b.It.Outsiders;
            foreach (Citizen c in Looking(sim, b.TileId))
            {
                if (People(b) >= desks) break;
                CrewRules.Seat(sim, b, c, changed);
            }
            if (outsiders && b.It.Bring) b.It.Outsiders = System.Math.Max(b.It.Outsiders, desks - b.Crewed.Members.Count);
            return (b.Crewed.Members.Count - own) * OwnWage(sim, t) + (b.It.Outsiders - others) * OutsiderWage(sim, t);
        }

        // ---- the season's work ----

        /// <summary>One hour: the season's roll if it is still to be made, then its opening hours at work.</summary>
        internal static void Work(Simulation sim, Business b, BusinessTypeDef t, int hour)
        {
            Roll(sim, b);
            if (hour < t.OpenHour || hour >= t.CloseHour) return;
            ItFirmState s = b.It;
            s.PlotHours++;
            if (!Powered(sim))
            {
                if (!s.Idle) sim.Emit(new PlantIdle(sim.State.Clock.SimTime, b.Id));
                s.Idle = true;
                return;
            }
            s.Idle = false;
            // Its clients are elsewhere and pay by the season: the town's day off costs nothing. An event or an absent head does.
            Worker head = BusinessRules.HiredWorker(sim, b);
            bool rest = FestivalRules.ClosedForFestival(sim, t, sim.State.Clock.SimTime - Hour);
            if (!BusinessRules.OpenAt(sim, b, hour) && !(rest && b.Worker != WorkerKind.None && !EventRules.Shut(sim, b) && (head == null || !WorkRules.Away(head)))) return;
            b.OpenToday = true;
            int people = People(b), projects = OnProjects(b, s.Projects);
            Fixed output = Output(sim, b);
            s.SteadyHours += output * Fixed.FromInt(people - projects);
            s.ProjectHours += output * Fixed.FromInt(projects);
            s.PowerHours += people;
        }

        /// <summary>What a desk makes of its pay: the head's output (yours as rated), less on a day his manager mis-set.</summary>
        public static Fixed Output(Simulation sim, Business b)
        {
            Worker head = BusinessRules.HiredWorker(sim, b);
            Fixed f = head == null ? Fixed.One : WorkRules.RelativeOutput(sim, head);
            return ManagerRules.MisSet(sim, b) ? f * ManagerRules.Defs(sim).MissOutput : f;
        }

        /// <summary>The chance that a client walks away this season.</summary>
        public static Fixed Chance(Simulation sim, ItFirmDef d) { return EventRules.RecessionOn(sim) ? d.RecessionChance : d.LeaveChance; }

        /// <summary>The season's one roll, in the first hour of it that you are there.</summary>
        private static void Roll(Simulation sim, Business b)
        {
            ItFirmState s = b.It;
            long season = (sim.State.Clock.SimTime - 1) / sim.Clock.SecondsPerSeason; // the hour that has just ended: at midnight the old season is not settled yet
            if (sim.State.Clock.IsAway || s.RolledSeason >= season) return;
            s.RolledSeason = season;
            int desks = OnProjects(b, s.Projects);
            if (desks == 0 || !Rng.Chance(Rng.Next(sim.State.Seed, RngStream.ItFirm, (ulong)season, 1), Chance(sim, Def(sim, b)))) return;
            s.Left = true;
            sim.Emit(new ClientLeft(sim.State.Clock.SimTime, b.Id, desks));
        }

        /// <summary>Back from an away advance: the roll that waited for you.</summary>
        internal static void OnReturn(Simulation sim)
        {
            Business b = Of(sim);
            if (b != null) Roll(sim, b);
        }

        private static long SeasonHours(Simulation sim, BusinessTypeDef t) { return (long)(t.CloseHour - t.OpenHour) * sim.Clock.DaysPerSeason; }

        /// <summary>The season just gone is paid and its costs met; then the desks do what you set them to.</summary>
        internal static void AtClose(Simulation sim, Business b, long closing)
        {
            Settle(sim, b, closing);
            b.It.Projects = b.It.NextProjects;
            b.It.Left = false;
        }

        /// <summary>What the clients owe for the work so far, then the power and the town's land: at each close, and when the firm is closed or sold partway.</summary>
        internal static void Settle(Simulation sim, Business b, long period)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            ItFirmState s = b.It;
            long hours = SeasonHours(sim, t), now = sim.State.Clock.SimTime;
            Take(sim, b, period, "ledger.itSteady", Money.MulRate(MarketRules.Indexed(sim, t.It.SteadyPay), s.SteadyHours.MulRatio(1, hours)));
            if (!s.Left) Take(sim, b, period, "ledger.itProjects", Money.MulRate(MarketRules.Indexed(sim, t.It.ProjectPay), s.ProjectHours.MulRatio(1, hours)));
            Pay(sim, b, period, Account.Power, "ledger.power", Money.MulRate(MarketRules.Indexed(sim, t.It.PowerPerDesk), Fixed.FromRatio(s.PowerHours, hours) * SolarRules.Rate(sim) * BusinessRules.CostFactor(sim, b)));
            TreasuryRules.CreditPitchRent(sim, b.Id, Pay(sim, b, period, Account.Rent, "ledger.itPlot", Money.MulRate(MarketRules.Indexed(sim, t.It.PlotRent), Fixed.FromRatio(System.Math.Min(s.PlotHours, hours), hours))), period); // the town's land, the town's money
            s.SteadyHours = s.ProjectHours = Fixed.Zero;
            s.PowerHours = s.PlotHours = 0;
        }

        private static void Take(Simulation sim, Business b, long period, string key, long amount)
        {
            amount = BusinessRules.SalePrice(sim, b, amount);
            if (amount > 0) b.Ledger.Post(sim.State.Clock.SimTime, period, key, "business:" + b.Id, new Posting(Account.Cash, amount), new Posting(Account.Sales, -amount));
        }

        private static long Pay(Simulation sim, Business b, long period, Account account, string key, long amount)
        {
            BusinessBooks.Draw(sim, b, amount, period);
            amount = System.Math.Min(amount, b.Ledger.Cash);
            if (amount <= 0) return 0;
            b.Ledger.Post(sim.State.Clock.SimTime, period, key, "business:" + b.Id, new Posting(account, amount), new Posting(Account.Cash, -amount));
            return amount;
        }

        // ---- your two settings ----

        internal static RejectReason SetDesks(Simulation sim, long businessId, int projects)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.It == null) return RejectReason.UnknownBusiness;
            if (b.Status == BusinessStatus.Closed) return RejectReason.BusinessClosed;
            if (projects < 0 || projects > Desks(sim, b)) return RejectReason.InvalidArgument;
            b.It.NextProjects = projects;
            if (b.Status == BusinessStatus.Building) b.It.Projects = projects; // nothing has begun yet
            return RejectReason.None;
        }

        internal static RejectReason SetOutsiders(Simulation sim, long businessId, bool on)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.It == null) return RejectReason.UnknownBusiness;
            if (b.Status == BusinessStatus.Closed) return RejectReason.BusinessClosed;
            b.It.Bring = on;
            return RejectReason.None;
        }

        // ---- looking ahead ----

        /// <summary>A season of its work and costs, before tax.</summary>
        public struct Ahead
        {
            /// <summary>What the clients pay for steady desks and for project desks.</summary>
            public long Steady, Projects;

            /// <summary>Your graduates' pay, the outsiders', the head's, the power, the plot, repairs and wear.</summary>
            public long Own, Others, Head, Power, Plot, Repairs, Wear;

            public long Pays { get { return Steady + Projects; } }
            public long Costs { get { return Own + Others + Head + Power + Plot + Repairs + Wear; } }
            public long Left { get { return Pays - Costs; } }
        }

        /// <summary>A whole season with these people, this many desks on projects and this output from the head; with <paramref name="lost"/>, the client has walked away.</summary>
        public static Ahead Season(Simulation sim, BusinessTypeDef t, int size, int own, int others, int projects, long head, Fixed output, bool lost)
        {
            CrewSize s = t.Crew.Sizes[size];
            int people = own + others, on = System.Math.Min(projects, people);
            return new Ahead
            {
                Steady = Money.MulRate((people - on) * MarketRules.Indexed(sim, t.It.SteadyPay), output), Projects = lost ? 0 : Money.MulRate(on * MarketRules.Indexed(sim, t.It.ProjectPay), output),
                Own = own * OwnWage(sim, t), Others = others * OutsiderWage(sim, t), Head = head, Power = Money.MulRate(people * MarketRules.Indexed(sim, t.It.PowerPerDesk), SolarRules.Rate(sim)),
                Plot = MarketRules.Indexed(sim, t.It.PlotRent), Repairs = Money.MulRate(BusinessRules.Cost(sim, t, -1, size), t.RepairsShare),
                Wear = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons,
            };
        }

        /// <summary>The next season as it is set now: the graduates who are here and looking, outsiders if they are brought.</summary>
        public static Ahead Next(Simulation sim, Business b, int projects, bool lost)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            int desks = Desks(sim, b), own = System.Math.Min(desks, b.Crewed.Members.Count + Looking(sim, b.TileId).Count);
            return Season(sim, t, b.Crewed.Size, own, b.It.Bring ? desks - own : 0, projects, HeadWage(sim, b), Output(sim, b), lost);
        }

        /// <summary>What whoever runs it costs a season: the hired head's wage, a manager's, or nothing when you do.</summary>
        public static long HeadWage(Simulation sim, Business b)
        {
            Worker w = BusinessRules.HiredWorker(sim, b);
            return w != null ? w.Wage : b.Worker == WorkerKind.Founder ? 0 : BusinessRules.Wage(sim, BusinessRules.TypeOf(sim, b));
        }

        /// <summary>
        /// This season as its books will show it, before tax: the work done and still to come, the pay already out (all of it in <see cref="Ahead.Own"/>), power and the plot
        /// for its hours, repairs and wear. With <paramref name="stayed"/>, as if no client had walked away.
        /// </summary>
        public static Ahead ThisSeason(Simulation sim, Business b, bool stayed = false)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long hours = SeasonHours(sim, t), left = HoursLeft(sim, t);
            int people = BusinessRules.Staffed(sim, b) && Powered(sim) ? People(b) : 0, on = people == 0 ? 0 : OnProjects(b, b.It.Projects);
            Fixed output = Output(sim, b), steady = b.It.SteadyHours + output * Fixed.FromInt((people - on) * left), projects = b.It.ProjectHours + output * Fixed.FromInt(on * left);
            Fixed power = Fixed.FromRatio(b.It.PowerHours + people * left, hours), plot = Fixed.FromRatio(System.Math.Min(hours, b.It.PlotHours + left), hours);
            return new Ahead
            {
                Steady = BusinessRules.SalePrice(sim, b, Money.MulRate(MarketRules.Indexed(sim, t.It.SteadyPay), steady.MulRatio(1, hours))),
                Projects = b.It.Left && !stayed ? 0 : BusinessRules.SalePrice(sim, b, Money.MulRate(MarketRules.Indexed(sim, t.It.ProjectPay), projects.MulRatio(1, hours))),
                Own = b.Ledger.Balance(Account.HiredLabour), Power = Money.MulRate(MarketRules.Indexed(sim, t.It.PowerPerDesk), power * SolarRules.Rate(sim) * BusinessRules.CostFactor(sim, b)),
                Plot = Money.MulRate(MarketRules.Indexed(sim, t.It.PlotRent), plot), Repairs = Money.MulRate(BusinessRules.Cost(sim, t, -1, b.Crewed.Size), t.RepairsShare),
                Wear = b.Ledger.Balance(Account.Buildings) / t.BuildingLifeSeasons + b.Ledger.Balance(Account.Equipment) / t.EquipmentLifeSeasons,
            };
        }

        // The opening hours still to come this season, the one running with them.
        private static long HoursLeft(Simulation sim, BusinessTypeDef t)
        {
            long n = 0, end = (sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason;
            for (long h = sim.State.Clock.SimTime / Hour * Hour; h < end; h += Hour)
            {
                int hour = (int)(h / Hour % 24);
                if (hour >= t.OpenHour && hour < t.CloseHour) n++;
            }
            return n;
        }

        /// <summary>The plan (§3.5): every desk on steady work, the graduates looking for work today at theirs and people from other cities at the rest; or with <paramref name="own"/> graduates.</summary>
        public static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int size, int own = -1)
        {
            int desks = (int)t.Crew.Sizes[size].Capacity;
            if (own < 0)
            {
                IReadOnlyList<int> plot = LandUseRules.TownPlot(sim, t);
                own = plot.Count == 0 ? 0 : Looking(sim, plot[0]).Count + (Of(sim)?.Crewed.Members.Count ?? 0);
            }
            own = System.Math.Min(own, desks);
            Ahead a = Season(sim, t, size, own, desks - own, 0, runYourself ? 0 : BusinessRules.Wage(sim, t), Fixed.One, false);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long cost = BusinessRules.Cost(sim, t, -1, size), wage = a.Own + a.Others + a.Head;
            return new BusinessRules.Projection
            {
                OwnGrams = own, AreaGrams = desks - own, Sales = a.Pays, Power = a.Power, Repairs = a.Repairs, Depreciation = a.Wear, Wage = wage, Rent = a.Plot, Interest = interest, Loan = loan,
                Revenue = a.Pays, Costs = a.Costs + interest, Profit = a.Left - interest, Cost = cost, CashNeeded = cost + wage,
            };
        }
    }
}
