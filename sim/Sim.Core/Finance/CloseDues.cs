using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Business;
using Sim.Core.Equipment;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.People;

namespace Sim.Core.Finance
{
    public enum DueKind { Loan, Living, Hand, Warehouse, Water, School, Machine, HouseTax, ColdStore, Insurance, Contract, GeneralManager, Scholarship,
        Operator,

        /// <summary>Your children's next season at the college (spec 049 §3.5).</summary>
        College,
    }

    /// <summary>One charge the next season close takes from the founder's cash (ADR 0101 §1).</summary>
    public sealed class CloseDue
    {
        /// <summary>Stable id: <c>loan:7</c>, <c>living</c>, <c>hand:3</c>, <c>warehouse</c>, <c>water:pump</c>, <c>school</c>, <c>machine:2:lease</c>.</summary>
        public string Key { get; internal set; }
        public DueKind Kind { get; internal set; }

        /// <summary>The loan, hand or machine it is for; 0 otherwise.</summary>
        public long Id { get; internal set; }

        /// <summary>The cash the close takes, at today's prices.</summary>
        public long Amount { get; internal set; }

        /// <summary>A loan's interest and principal; a hand's wage before the house and an advance (<see cref="Housing"/>, <see cref="Advance"/>).</summary>
        public long Interest { get; internal set; }
        public long Principal { get; internal set; }
        public long Wage { get; internal set; }
        public long Housing { get; internal set; }
        public long Advance { get; internal set; }

        /// <summary>The machine's kind (its definition id), or the water source (<c>pump</c>, <c>borewell</c>, <c>canal</c>, <c>drip</c>).</summary>
        public string What { get; internal set; }
    }

    /// <summary>What the next close takes from one business's own cash (its loan's payment, its worker's wage, its pitch's rent), beside what it can spend (ADR 0101 §1).</summary>
    public sealed class BusinessDue
    {
        public long BusinessId { get; internal set; }
        public long Loan { get; internal set; }
        public long Wage { get; internal set; }
        public long Rent { get; internal set; }
        public long Insurance { get; internal set; }

        /// <summary>The season's light after 20:00 (spec 049 §3.10), and under the pollution limits its compliance, by last season's sales (spec 042 §3.4).</summary>
        public long Light { get; internal set; }
        public long Compliance { get; internal set; }
        public long Total { get { return Loan + Wage + Rent + Insurance + Light + Compliance; } }

        /// <summary>Its cash plus what's left of its overdraft.</summary>
        public long CanSpend { get; internal set; }
        public bool Covered { get { return CanSpend >= Total; } }
        public long Short { get { return Covered ? 0 : Total - CanSpend; } }
    }

    /// <summary>
    /// Everything the next season close takes from the founder's own cash, in the order the close takes it (ADR 0101 §1): loans, living, hands'
    /// renewals, warehouse space, water, the school, machines. Priced as the close prices it: at the prices of the season the close opens
    /// (prices rise at the close, and the rise is known from the seed). A view of state: it changes nothing. A business's own charges are on its own books and aren't here.
    /// </summary>
    public static class CloseDues
    {
        /// <param name="atClose">True inside the season close itself (the savings cover, ADR 0101 §2): the new season has begun and interest is accrued, so the loans and the godown's tenant are read as the close reads them.</param>
        public static List<CloseDue> Next(Simulation sim, bool atClose = false)
        {
            if (atClose || sim.State.Market == null || sim.Config.Game?.Market == null) return Priced(sim, atClose);
            // Before the close: price everything at the index the close will have (its rise is known from the seed), so what is shown is what
            // is taken (ADR 0101 §1). The index is put back at once; nothing else changes.
            MarketState m = sim.State.Market;
            Maths.Fixed today = m.PriceIndex;
            m.PriceIndex = today * (Maths.Fixed.One + MarketSystem.Inflation(sim, sim.Period + 1));
            try { return Priced(sim, false); }
            finally { m.PriceIndex = today; }
        }

        private static List<CloseDue> Priced(Simulation sim, bool atClose)
        {
            var list = new List<CloseDue>();
            if (sim.State.Credit != null)
                foreach (Loan loan in sim.State.Credit.Loans)
                {
                    if (!loan.IsOpen || loan.BusinessId != 0) continue; // a business pays its own loan (spec 016 §3.8)
                    long total = CreditRules.NextPayment(sim, loan, out long interest, out long principal, atClose);
                    if (total == 0) continue;
                    list.Add(new CloseDue { Key = "loan:" + loan.Id, Kind = DueKind.Loan, Id = loan.Id, Amount = total, Interest = interest, Principal = principal });
                }
            if (sim.State.Farm != null)
            {
                Farm.FounderState founder = sim.State.Farm.Founder;
                int plan = founder.AutoSubsistence ? founder.PreviousPlan : founder.DietPlan;
                long living = People.FamilyRules.LivingCost(sim, plan); // the family counted (spec 035 §3.4)
                if (living > 0) list.Add(new CloseDue { Key = "living", Kind = DueKind.Living, Amount = living });
            }
            if (sim.State.People != null)
                foreach (Worker w in sim.State.People.Workers) // a ploughman or driver (spec 044 §3.5)
                    if (Equipment.OperatorRules.IsPlace(w.Place) && !HrRules.Leaves(sim, w))
                        list.Add(new CloseDue
                        {
                            Key = "operator:" + w.Id, Kind = DueKind.Operator, Id = w.Id, What = sim.Config.Game.Equipment.Machines[Equipment.OperatorRules.KindOf(w.Place)].Id,
                            Amount = System.Math.Max(0, Town.PolicyRules.WageFloor(sim, w.Wage, HiringRules.MarketWage(sim, w.Place)) - w.Hr.Advance),
                        });
            if (sim.State.People != null)
                foreach (Hand h in sim.State.People.Hands)
                {
                    if (h.Contract == ContractState.Lapsed || HrRules.Leaves(sim, h) || CitizenRules.Retiring(sim, h)) continue; // not renewed at the close
                    long wage = PeopleSystem.RenewalWage(sim, h, out long housing);
                    list.Add(new CloseDue
                    {
                        Key = "hand:" + h.Id, Kind = DueKind.Hand, Id = h.Id, Amount = System.Math.Max(0, wage - h.Hr.Advance),
                        Wage = wage + housing, Housing = housing, Advance = h.Hr.Advance,
                    });
                }
            Business.Holding boss = Business.HoldingRules.Of(sim);
            if (boss != null) list.Add(new CloseDue { Key = "generalManager", Kind = DueKind.GeneralManager, Amount = System.Math.Max(boss.Wage, Business.HoldingRules.Asked(sim, boss.Skill)) });
            long rent = GodownRules.NextCloseRent(sim, atClose);
            if (rent > 0) list.Add(new CloseDue { Key = "warehouse", Kind = DueKind.Warehouse, Amount = rent });
            long cold = ColdStoreRules.NextCloseRent(sim);
            if (cold > 0) list.Add(new CloseDue { Key = "coldStore", Kind = DueKind.ColdStore, Amount = cold });
            if (IrrigationRules.On(sim))
            {
                Water(list, "pump", IrrigationRules.PumpPower(sim, 1));
                Water(list, "borewell", IrrigationRules.PumpPower(sim, 2));
                Water(list, "canal", IrrigationRules.CanalFee(sim));
                Water(list, "drip", IrrigationRules.DripPower(sim) + IrrigationRules.DripUpkeep(sim));
            }
            if (SchoolRules.IsOpen(sim) && SchoolRules.Upkeep(sim) > 0 && !Town.TreasuryRules.IsOpen(sim)) list.Add(new CloseDue { Key = "school", Kind = DueKind.School, Amount = SchoolRules.Upkeep(sim) });
            if (sim.State.Citizens != null && Town.ScholarshipRules.Def(sim) != null)
                foreach (Town.Scholarship x in sim.State.Citizens.Scholars) // the season that begins is paid at the close, but for those who come home then
                    if (x.StudyLeft > 1 && sim.State.Citizens.Citizen(x.CitizenId)?.Living == true)
                        list.Add(new CloseDue { Key = "scholar:" + x.CitizenId, Kind = DueKind.Scholarship, Id = x.CitizenId, Amount = Town.ScholarshipRules.Cost(sim) });
            long college = Town.FamilyCollegeRules.NextFees(sim); // your children's next season at the college (spec 049 §3.5)
            if (college > 0) list.Add(new CloseDue { Key = "college", Kind = DueKind.College, Amount = college });
            long houseTax = Town.TaxRules.NextHouseDue(sim, out int houses);
            if (houseTax > 0) list.Add(new CloseDue { Key = "houseTax", Kind = DueKind.HouseTax, Id = houses, Amount = houseTax });
            if (EquipmentRules.On(sim))
            {
                foreach (Machine m in sim.State.Equipment.Machines)
                {
                    MachineDef d = EquipmentRules.Defs(sim).Machines[m.Kind];
                    long diesel = EquipmentRules.Diesel(sim, d, EquipmentRules.Acres(sim, m.Kind));
                    if (m.Operator == OperatorKind.None && m.GraceUntil != 0 && m.GraceUntil <= Market.GodownRules.SeasonEnd(sim)) diesel = 0; // the grace ends at that close
                    if (m.Leased)
                    {
                        long lease = EquipmentRules.Lease(sim, d) + diesel; // the close takes both or hands the machine back
                        if (lease > 0) list.Add(MachineDue(m, d, "lease", lease));
                        continue;
                    }
                    long upkeep = m.Maintain ? EquipmentRules.Maintenance(sim, m) : 0;
                    if (upkeep > 0) list.Add(MachineDue(m, d, "upkeep", upkeep));
                    if (diesel > 0) list.Add(MachineDue(m, d, "diesel", diesel));
                }
            }
            long contract = atClose ? 0 : Town.ContractRules.Due(sim); // a shortfall as it stands, and what was carried
            if (contract > 0) list.Add(new CloseDue { Key = "contract", Kind = DueKind.Contract, Amount = contract });
            long insurance = Town.InsuranceRules.NextProperty(sim);
            if (insurance > 0) list.Add(new CloseDue { Key = "insurance", Kind = DueKind.Insurance, Amount = insurance }); // last: a premium that cash cannot pay ends the policy, never a debt
            return list;
        }

        /// <summary>Each business's own charges at the next close: they come from its own cash, not the founder's, so they stand beside the founder's total, never in it.</summary>
        public static List<BusinessDue> Businesses(Simulation sim)
        {
            var list = new List<BusinessDue>();
            if (sim.State.Businesses == null) return list;
            foreach (Business.Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status != BusinessStatus.Open && b.Status != BusinessStatus.Building) continue;
                var due = new BusinessDue { BusinessId = b.Id, CanSpend = BusinessBooks.CanSpend(sim, b) };
                Loan loan = b.LoanId == 0 || sim.State.Credit == null ? null : sim.State.Credit.Find(b.LoanId);
                if (loan != null && loan.IsOpen) due.Loan = CreditRules.NextPayment(sim, loan, out _, out _);
                Worker w = sim.State.People?.WorkerAt(b.Id);
                if (b.Status == BusinessStatus.Open && w != null && !HrRules.Leaves(sim, w)) due.Wage = Town.FamilyCollegeRules.IsFamily(sim, w) ? Town.FamilyCollegeRules.Wage(sim, b, sim.State.Citizens.Citizen(w.CitizenId)) : System.Math.Max(0, Town.PolicyRules.WageFloor(sim, w.Wage, People.HiringRules.MarketWage(sim, b.Id)) - w.Hr.Advance);
                Worker boss = b.Status == BusinessStatus.Open ? sim.State.People?.ManagerAt(b.Id) : null; // his base wage too (the share of the profit comes out of the season's profit, not as a due)
                if (boss != null && !HrRules.Leaves(sim, boss)) due.Wage += System.Math.Max(0, Town.PolicyRules.WageFloor(sim, boss.Wage, Business.ManagerRules.MarketWage(sim, b.Id)) - boss.Hr.Advance);
                if (b.Status == BusinessStatus.Open) due.Wage += Business.HelperRules.NextWages(sim, b); // its helpers' season (ADR 0387)
                if (b.Pitch >= 0 && sim.Config.Game.Shops != null) due.Rent = MarketRules.Indexed(sim, sim.Config.Game.Shops.PitchRent);
                due.Insurance = Town.InsuranceRules.NextBusiness(sim, b);
                if (b.Status == BusinessStatus.Open)
                {
                    due.Light = System.Math.Max(b.LightDue, BusinessRules.Staffed(sim, b) ? LightRules.Season(sim, b) : 0);
                    if (Town.PolicyRules.Effective(sim, Town.PolicyId.Pollution)) due.Compliance = Town.SmokeRules.ComplianceEstimate(sim, b);
                }
                if (due.Total > 0) list.Add(due);
            }
            return list;
        }

        private static void Water(List<CloseDue> list, string source, long cost)
        {
            if (cost > 0) list.Add(new CloseDue { Key = "water:" + source, Kind = DueKind.Water, What = source, Amount = cost });
        }

        private static CloseDue MachineDue(Machine m, MachineDef d, string part, long cost)
        {
            return new CloseDue { Key = "machine:" + m.Id + ":" + part, Kind = DueKind.Machine, Id = m.Id, What = d.Id, Amount = cost };
        }
    }
}
