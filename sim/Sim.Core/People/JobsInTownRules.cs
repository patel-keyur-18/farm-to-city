namespace Sim.Core.People
{
    /// <summary>The count behind <em>Jobs in town</em> (spec 036 §3.7), by kind, for the Town sheet's *Why?* and the election's report card.</summary>
    public struct JobsCount
    {
        /// <summary>Your resident hands.</summary>
        public int Hands;

        /// <summary>Workers and managers in a business in the town.</summary>
        public int Business;

        /// <summary>The founder's family on your fields.</summary>
        public int Fields;

        /// <summary>The district's doctor, when he lives in town.</summary>
        public int Doctor;

        /// <summary>The district's nurses you trained (spec 043 §3.7).</summary>
        public int Nurses;

        /// <summary>The jobs of the shops you let: in shop-houses (spec 037 §3.5) and in the mall (spec 051 §3.1).</summary>
        public int Shops;

        /// <summary>Adults of working age, less the family members set to stay at home.</summary>
        public int Force;

        public int Jobs { get { return Hands + Business + Fields + Doctor + Nurses + Shops; } }

        /// <summary>Whole per cent, rounded down; 100 when nobody is of working age.</summary>
        public int Percent { get { return Force <= 0 ? 100 : (int)((long)Jobs * 100 / Force); } }
    }

    /// <summary>
    /// <em>Jobs in town</em> (spec 036 §3.7, built with US-164, spec 041 G13): town jobs ÷ the labour force. Every citizen household and the founder's family are counted; the old village is not (it farms its own
    /// fields). Outside work and day labour are not town jobs; the council's and the district's posts are held by the old village's people, so they are shown but not counted.
    /// </summary>
    public static class JobsInTownRules
    {
        public static JobsCount Count(Simulation sim)
        {
            var c = new JobsCount();
            CitizensState s = sim.State.Citizens;
            if (s == null) return c;
            long doctor = 0;
            Citizen d = Sim.Core.Town.ClinicRules.On(sim) ? Sim.Core.Town.ClinicRules.Doctor(sim) : null;
            if (d != null) doctor = d.Id;
            foreach (Household x in s.Households) Add(sim, x, doctor, ref c);
            if (s.Family != null) Add(sim, s.Family, doctor, ref c);
            c.Shops = Sim.Core.Town.ShopHouseRules.Jobs(sim) + Sim.Core.Business.MallRules.Jobs(sim);
            return c;
        }

        private static void Add(Simulation sim, Household x, long doctor, ref JobsCount c)
        {
            foreach (long id in x.Members)
            {
                Citizen m = sim.State.Citizens.Citizen(id);
                if (m == null) continue; // a member who has gone
                if (HouseholdRules.IsChild(sim, m) || HouseholdRules.IsElder(sim, m) || SchoolRules.IsPupil(sim, m)) continue;
                bool inFamily = sim.State.Citizens.InFamily(m);
                if (inFamily && m.FamilyWork == FamilyWork.Home) continue; // at home: not in the labour force
                if (Sim.Core.Town.ScholarshipRules.Studying(sim, m)) continue; // away: not a resident
                if (Sim.Core.Town.CollegeRules.Studying(m)) continue; // at the college (spec 049 §3.2)
                c.Force++;
                if (Sim.Core.Town.ScholarshipRules.IsNurse(sim, m)) c.Nurses++;
                else if (m.Job == CitizenJob.Hand) c.Hands++;
                else if (m.Job == CitizenJob.Business || m.Job == CitizenJob.Machine) c.Business++;
                else if (inFamily && m.FamilyWork == FamilyWork.Fields) c.Fields++;
                else if (m.Id == doctor) c.Doctor++;
            }
        }
    }
}
