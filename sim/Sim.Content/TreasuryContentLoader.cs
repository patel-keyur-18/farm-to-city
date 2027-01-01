using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary>The seven departments in the order they are paid (spec 021 §3.4; spec 022 §3.5's seventh, Policies).</summary>
        internal static readonly string[] CivicIds = { "watchman", "hall", "playground" };
        internal static readonly string[] UtilityIds = { "tower", "generator", "grid", "drains", "collection", "treatment", "sewage", "recycling" };
        private static readonly string[] DepartmentIds = { "office", "health", "education", "roads", "safety", "utilities", "policies" };

        private static readonly Account[] DepartmentAccounts =
            { Account.DeptOffice, Account.DeptHealth, Account.DeptEducation, Account.DeptRoads, Account.DeptSafety, Account.DeptUtilities, Account.DeptPolicies };

        /// <summary>
        /// <c>treasury.json</c> (spec 021 §4, ADR 0108): the grants, the clerk's and doctor's pay, the departments' lines, the condition and the
        /// budget's bounds. The departments are fixed (their order is the order they are paid), so the file names only the lines.
        /// </summary>
        public static TreasuryDef LoadTreasury(string json, OnboardingDefs onboarding)
        {
            const string root = "treasury";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "era", "startUpGrant", "grantUntied", "grantTied", "clerkWage", "doctorAllowance", "conditionStep", "officeBase", "officeWeight",
                "healthLeaveBelow", "educationMinCondition", "budgetMaxOfNeeds", "giftMinimum", "retainSeasons", "repairs", "taxes", "policies", "lines", "works", "borrowing");
            string eraId = String(Required(o, root, "era"), Join(root, "era"));
            int era = onboarding.Eras.Count;
            for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == eraId) era = i;
            if (era == onboarding.Eras.Count) throw new ContentException(Join(root, "era"), "unknown era '" + eraId + "'");
            if (era == 0) throw new ContentException(Join(root, "era"), "the treasury opens in a later era than the start");

            long Coins(string name) { return Money(Required(o, root, name), Join(root, name)); }
            long startUp = Coins("startUpGrant"), untied = Coins("grantUntied"), tied = Coins("grantTied"), clerk = Coins("clerkWage"), doctor = Coins("doctorAllowance");
            Fixed step = Bounded(o, root, "conditionStep", "0", "1");
            Fixed officeBase = Bounded(o, root, "officeBase", "0", "1"), officeWeight = Bounded(o, root, "officeWeight", "0", "1");
            if (officeBase + officeWeight != Fixed.One) throw new ContentException(Join(root, "officeWeight"), "officeBase and officeWeight must add up to 1");
            Fixed leave = Bounded(o, root, "healthLeaveBelow", "0", "1"), minEdu = Bounded(o, root, "educationMinCondition", "0", "1");
            Fixed maxBudget = Bounded(o, root, "budgetMaxOfNeeds", "1", "2");
            long gift = Coins("giftMinimum");
            if (gift < 1) throw new ContentException(Join(root, "giftMinimum"), "must be at least 1 coin hundredth");
            int retain = BoundedInt(o, root, "retainSeasons", 4, 16);

            TaxDef taxes = LoadTaxes(Object(Required(o, root, "taxes"), Join(root, "taxes")), Join(root, "taxes"), onboarding);

            PolicyDefs policies = LoadPolicies(Object(Required(o, root, "policies"), Join(root, "policies")), Join(root, "policies"));

            var departments = new List<DepartmentDef>();
            for (int i = 0; i < DepartmentIds.Length; i++) departments.Add(new DepartmentDef(DepartmentIds[i], DepartmentAccounts[i]));

            var lines = new List<LineDef>();
            var ids = new List<string>();
            List<JToken> ls = NonEmptyArray(o, root, "lines");
            for (int i = 0; i < ls.Count; i++)
            {
                string p = Index(Join(root, "lines"), i);
                JObject l = Object(ls[i], p);
                OnlyFields(l, p, "id", "department", "kind", "amount", "perHome", "requires", "civic", "utility", "road");
                string id = UniqueId(l, p, ids);
                ids.Add(id);
                string dep = String(Required(l, p, "department"), Join(p, "department"));
                int d = System.Array.IndexOf(DepartmentIds, dep);
                if (d < 0) throw new ContentException(Join(p, "department"), "unknown department '" + dep + "'");
                string kind = String(Required(l, p, "kind"), Join(p, "kind"));
                if (kind != "wage" && kind != "upkeep") throw new ContentException(Join(p, "kind"), "must be wage or upkeep");
                LineAmount source;
                long amount = 0;
                JToken a = Required(l, p, "amount");
                if (a.Type == JTokenType.String)
                {
                    string name = a.Value<string>();
                    if (name == "clerkWage") source = LineAmount.ClerkWage;
                    else if (name == "doctorAllowance") source = LineAmount.DoctorAllowance;
                    else if (name == "schoolUpkeep") source = LineAmount.SchoolUpkeep;
                    else if (name == "roadUpkeep") source = LineAmount.RoadUpkeep;
                    else if (name == "roadRenewal") source = LineAmount.RoadRenewal;
                    else throw new ContentException(Join(p, "amount"), "unknown amount '" + name + "'");
                }
                else
                {
                    source = l["perHome"] != null && Bool(l["perHome"], Join(p, "perHome")) ? LineAmount.PerHome : LineAmount.Fixed;
                    amount = Money(a, Join(p, "amount"));
                    if (amount <= 0) throw new ContentException(Join(p, "amount"), "must be above 0");
                }
                string req = String(Required(l, p, "requires"), Join(p, "requires"));
                LineRequires requires;
                if (req == "treasury") requires = LineRequires.Treasury;
                else if (req == "school") requires = LineRequires.School;
                else if (req == "clinic") requires = LineRequires.Clinic;
                else if (req == "clinicOpen") requires = LineRequires.ClinicOpen;
                else if (req == "road") requires = LineRequires.Road;
                else if (req == "civic") requires = LineRequires.CivicBuilt;
                else if (req == "civicStaffed") requires = LineRequires.CivicStaffed;
                else if (req == "utility") requires = LineRequires.UtilityBuilt;
                else if (req == "roadPaved") requires = LineRequires.RoadPaved;
                else if (req == "roadRenewal") requires = LineRequires.RoadRenewal;
                else if (req == "secondary") requires = LineRequires.Secondary;
                else if (req == "police") requires = LineRequires.Police;
                else if (req == "fire") requires = LineRequires.Fire;
                else if (req == "embankment") requires = LineRequires.Embankment;
                else if (req == "solarPark") requires = LineRequires.SolarPark;
                else if (req == "college") requires = LineRequires.College;
                else if (req == "hospital") requires = LineRequires.Hospital;
                else if (req == "trafficPolice") requires = LineRequires.TrafficPolice;
                else throw new ContentException(Join(p, "requires"), "must be treasury, school, clinic, clinicOpen, road, civic, civicStaffed, utility, roadPaved, roadRenewal, secondary, police or fire");
                int civic = -1;
                if (requires == LineRequires.CivicBuilt || requires == LineRequires.CivicStaffed)
                {
                    string cid = String(Required(l, p, "civic"), Join(p, "civic"));
                    civic = System.Array.IndexOf(CivicIds, cid);
                    if (civic < 0) throw new ContentException(Join(p, "civic"), "must be watchman, hall or playground");
                }
                else if (l["civic"] != null) throw new ContentException(Join(p, "civic"), "only civic lines name a civic building");
                int utility = -1;
                if (requires == LineRequires.UtilityBuilt)
                {
                    utility = System.Array.IndexOf(UtilityIds, String(Required(l, p, "utility"), Join(p, "utility")));
                    if (utility < 0) throw new ContentException(Join(p, "utility"), "must be tower, generator, grid, drains, collection, treatment or sewage");
                }
                else if (l["utility"] != null) throw new ContentException(Join(p, "utility"), "only utility lines name a utility");
                string roadId = null;
                bool roadLine = requires == LineRequires.RoadPaved || requires == LineRequires.RoadRenewal || source == LineAmount.RoadUpkeep || source == LineAmount.RoadRenewal;
                if (roadLine) roadId = String(Required(l, p, "road"), Join(p, "road"));
                else if (l["road"] != null) throw new ContentException(Join(p, "road"), "only road lines name a road");
                lines.Add(new LineDef(id, d, kind == "wage", source, amount, requires, -1, civic, utility, roadId));
            }

            for (int i = 0; i < PolicyIds.Length; i++) // each policy's cost is a line in its department (spec 022 §3.5)
                lines.Add(new LineDef("policy:" + PolicyIds[i], policies.Department[i], false, LineAmount.Policy, 0, LineRequires.Policy, i));

            var works = new List<TownWorkDef>();
            var workIds = new List<string>();
            if (o["works"] != null)
            {
                List<JToken> ws = Array(o["works"], Join(root, "works"));
                for (int i = 0; i < ws.Count; i++)
                {
                    string p = Index(Join(root, "works"), i);
                    JObject w = Object(ws[i], p);
                    OnlyFields(w, p, "id", "cost", "lifeSeasons");
                    string id = UniqueId(w, p, workIds);
                    workIds.Add(id);
                    long cost = Money(Required(w, p, "cost"), Join(p, "cost"));
                    if (cost <= 0) throw new ContentException(Join(p, "cost"), "must be above 0");
                    works.Add(new TownWorkDef(id, cost, BoundedInt(w, p, "lifeSeasons", 1, 400)));
                }
            }
            var def = new TreasuryDef(era, startUp, untied, tied, clerk, doctor, departments.AsReadOnly(), lines.AsReadOnly(), works.AsReadOnly(), step, officeBase, officeWeight, leave, minEdu, maxBudget, gift, retain, taxes, policies);
            if (o["borrowing"] != null) def.Borrowing = LoadBorrowing(Object(o["borrowing"], Join(root, "borrowing")), Join(root, "borrowing"), onboarding);
            if (o["repairs"] != null)
            {
                string rp = Join(root, "repairs");
                JObject r = Object(o["repairs"], rp);
                OnlyFields(r, rp, "seasons", "share", "hours", "worn", "wornOut");
                def.Repairs = new RepairsDef { Seasons = BoundedInt(r, rp, "seasons", 4, 80), Share = Bounded(r, rp, "share", "0", "0.5"), Hours = BoundedInt(r, rp, "hours", 1, 96), Worn = Bounded(r, rp, "worn", "0", "1"), WornOut = Bounded(r, rp, "wornOut", "0", "1") };
                if (def.Repairs.WornOut > def.Repairs.Worn) throw new ContentException(Join(rp, "wornOut"), "not above worn");
            }
            return def;
        }

        private static BorrowingDef LoadBorrowing(JObject t, string p, OnboardingDefs onboarding)
        {
            OnlyFields(t, p, "era", "loanMinWork", "bondMinWork", "lot", "lotMaxShare", "lotSale", "grantWaitSeasons", "loanSeasons", "bondSeasons", "burdenLimit", "advanceCloses", "grades", "parts");
            string eraId = String(Required(t, p, "era"), Join(p, "era"));
            int era = -1;
            for (int i = 0; i < onboarding.Eras.Count; i++) if (onboarding.Eras[i].Id == eraId) era = i;
            if (era < 0) throw new ContentException(Join(p, "era"), "unknown era '" + eraId + "'");
            Fixed[] Two(JObject o, string q, string name)
            {
                List<JToken> a = Array(Required(o, q, name), Join(q, name));
                if (a.Count != 2) throw new ContentException(Join(q, name), "two boundaries");
                var v = new[] { Number(a[0], Join(q, name)), Number(a[1], Join(q, name)) };
                if (v[1] <= v[0]) throw new ContentException(Join(q, name), "ascending");
                return v;
            }
            Fixed[] loan = Two(t, p, "loanSeasons"), bond = Two(t, p, "bondSeasons");
            var grades = new List<CreditGradeDef>();
            var ids = new List<string>();
            List<JToken> gs = Array(Required(t, p, "grades"), Join(p, "grades"));
            for (int i = 0; i < gs.Count; i++)
            {
                string q = Index(Join(p, "grades"), i);
                JObject g = Object(gs[i], q);
                OnlyFields(g, q, "id", "points", "loanRate", "bondRate");
                string id = UniqueId(g, q, ids);
                ids.Add(id);
                grades.Add(new CreditGradeDef
                {
                    Id = id, Points = BoundedInt(g, q, "points", 0, 8), LoanRate = Bounded(g, q, "loanRate", "0", "1"),
                    BondRate = g["bondRate"] != null ? Bounded(g, q, "bondRate", "0", "1") : Fixed.FromInt(-1),
                });
            }
            for (int i = 1; i < grades.Count; i++) if (grades[i].Points >= grades[i - 1].Points) throw new ContentException(Join(p, "grades"), "best first");
            if (grades.Count == 0 || grades[grades.Count - 1].Points != 0) throw new ContentException(Join(p, "grades"), "the last grade starts at 0 points");
            JObject parts = Object(Required(t, p, "parts"), Join(p, "parts"));
            string pp = Join(p, "parts");
            OnlyFields(parts, pp, "ownIncome", "surplusCloses", "cashSeasons", "burden");
            return new BorrowingDef
            {
                Era = era, LoanMinWork = Money(Required(t, p, "loanMinWork"), Join(p, "loanMinWork")), BondMinWork = Money(Required(t, p, "bondMinWork"), Join(p, "bondMinWork")),
                Lot = Money(Required(t, p, "lot"), Join(p, "lot")), LotMaxShare = Bounded(t, p, "lotMaxShare", "0", "1"), LotSale = Bounded(t, p, "lotSale", "0", "1"),
                GrantWaitSeasons = BoundedInt(t, p, "grantWaitSeasons", 1, 100), AdvanceCloses = BoundedInt(t, p, "advanceCloses", 0, 40),
                LoanMinSeasons = (int)loan[0].RoundToLong(), LoanMaxSeasons = (int)loan[1].RoundToLong(), BondMinSeasons = (int)bond[0].RoundToLong(), BondMaxSeasons = (int)bond[1].RoundToLong(),
                BurdenLimit = Bounded(t, p, "burdenLimit", "0", "1"), Grades = grades.AsReadOnly(),
                OwnIncome = Two(parts, pp, "ownIncome"), SurplusCloses = Two(parts, pp, "surplusCloses"), CashSeasons = Two(parts, pp, "cashSeasons"), Burden = Two(parts, pp, "burden"),
            };
        }

        private static readonly string[] PolicyIds = { "meals", "subsidy", "grant", "minWage", "rentControl", "pollutionLimits", "tourism" };

        private static PolicyDefs LoadPolicies(JObject t, string p)
        {
            OnlyFields(t, p, "maxActive", "reenactAfterSeasons", "meals", "subsidy", "grant", "minWage", "rentControl", "pollutionLimits", "tourism");
            var lag = new int[PolicyIds.Length];
            var dept = new int[PolicyIds.Length];
            var blocks = new JObject[PolicyIds.Length];
            for (int i = 0; i < PolicyIds.Length; i++)
            {
                string q = Join(p, PolicyIds[i]);
                blocks[i] = Object(Required(t, p, PolicyIds[i]), q);
                lag[i] = BoundedInt(blocks[i], q, "lag", 0, 4);
                string dep = String(Required(blocks[i], q, "department"), Join(q, "department"));
                dept[i] = System.Array.IndexOf(DepartmentIds, dep);
                if (dept[i] < 0) throw new ContentException(Join(q, "department"), "unknown department '" + dep + "'");
            }
            string m = Join(p, "meals"), s = Join(p, "subsidy"), g = Join(p, "grant"), w = Join(p, "minWage"), r = Join(p, "rentControl"), pl = Join(p, "pollutionLimits"), tm = Join(p, "tourism");
            OnlyFields(blocks[0], m, "lag", "department", "perPupil", "share", "health");
            OnlyFields(blocks[1], s, "lag", "department", "perAcre", "supply", "hangover", "hangoverSeasons");
            OnlyFields(blocks[2], g, "lag", "department", "amount", "wasted", "newcomerChance");
            OnlyFields(blocks[3], w, "lag", "department", "above", "newcomerChance", "inspector");
            OnlyFields(blocks[4], r, "lag", "department", "cap", "officer");
            OnlyFields(blocks[5], pl, "lag", "department", "cut", "compliance", "inspector");
            OnlyFields(blocks[6], tm, "lag", "department", "cost", "travellers", "crowding");
            long Coins(JObject b, string q, string name) { long v = Money(Required(b, q, name), Join(q, name)); if (v <= 0) throw new ContentException(Join(q, name), "must be above 0"); return v; }
            return new PolicyDefs(BoundedInt(t, p, "maxActive", 1, 5), BoundedInt(t, p, "reenactAfterSeasons", 0, 8), lag, dept,
                Coins(blocks[0], m, "perPupil"), Bounded(blocks[0], m, "share", "0", "1"), Bounded(blocks[0], m, "health", "0", "1"),
                Coins(blocks[1], s, "perAcre"), Bounded(blocks[1], s, "supply", "1", "2"), Bounded(blocks[1], s, "hangover", "0.5", "1"), BoundedInt(blocks[1], s, "hangoverSeasons", 0, 8),
                Coins(blocks[2], g, "amount"), Bounded(blocks[2], g, "wasted", "0", "1"), Bounded(blocks[2], g, "newcomerChance", "1", "3"),
                Bounded(blocks[3], w, "above", "0", "1"), Bounded(blocks[3], w, "newcomerChance", "0", "1"), Coins(blocks[3], w, "inspector"),
                Bounded(blocks[4], r, "cap", "0", "0.1"), Coins(blocks[4], r, "officer"),
                Bounded(blocks[5], pl, "cut", "0", "1"), Bounded(blocks[5], pl, "compliance", "0", "0.5"), Coins(blocks[5], pl, "inspector"),
                Coins(blocks[6], tm, "cost"), Bounded(blocks[6], tm, "travellers", "0", "3"), BoundedInt(blocks[6], tm, "crowding", 0, 20));
        }

        private static TaxDef LoadTaxes(JObject t, string p, OnboardingDefs onboarding)
        {
            OnlyFields(t, p, "house", "business", "market", "ceilings", "referenceProfit"); // your home is assessed at its step's value (buildings.founderHome, US-290)
            JObject h = Object(Required(t, p, "house"), Join(p, "house"));
            OnlyFields(h, Join(p, "house"), "rate", "maxShareOfRent");
            JObject b = Object(Required(t, p, "business"), Join(p, "business"));
            OnlyFields(b, Join(p, "business"), "rate");
            string mp = Join(p, "market"), cp = Join(p, "ceilings");
            JObject m = Object(Required(t, p, "market"), mp);
            OnlyFields(m, mp, "era", "rate");
            string marketEra = String(Required(m, mp, "era"), Join(mp, "era"));
            int era = 0;
            while (era < onboarding.Eras.Count && onboarding.Eras[era].Id != marketEra) era++;
            if (era == onboarding.Eras.Count) throw new ContentException(Join(mp, "era"), "unknown era '" + marketEra + "'");
            JObject c = Object(Required(t, p, "ceilings"), cp);
            string[] moods = { "hostile", "neutral", "supportive" };
            OnlyFields(c, cp, moods);
            var ceilings = new Fixed[moods.Length][];
            for (int i = 0; i < moods.Length; i++)
            {
                string ip = Join(cp, moods[i]);
                JObject x = Object(Required(c, cp, moods[i]), ip);
                OnlyFields(x, ip, "house", "business", "market");
                ceilings[i] = new[] { Bounded(x, ip, "house", "0", "0.1"), Bounded(x, ip, "business", "0", "0.5"), Bounded(x, ip, "market", "0", "0.1") };
            }
            Fixed hRate = Bounded(h, Join(p, "house"), "rate", "0", "0.1"), bRate = Bounded(b, Join(p, "business"), "rate", "0", "0.5"), mRate = Bounded(m, mp, "rate", "0", "0.1");
            if (hRate > ceilings[1][0]) throw new ContentException(Join(Join(p, "house"), "rate"), "the default rate is above the neutral ceiling");
            if (bRate > ceilings[1][1]) throw new ContentException(Join(Join(p, "business"), "rate"), "the default rate is above the neutral ceiling");
            if (mRate > ceilings[1][2]) throw new ContentException(Join(mp, "rate"), "the default rate is above the neutral ceiling");
            JObject rp = Object(Required(t, p, "referenceProfit"), Join(p, "referenceProfit"));
            var profits = new SortedDictionary<string, long>(System.StringComparer.Ordinal);
            foreach (JProperty prop in rp.Properties()) profits[prop.Name] = Money(prop.Value, Join(Join(p, "referenceProfit"), prop.Name));
            if (!profits.ContainsKey("newcomer")) throw new ContentException(Join(p, "referenceProfit"), "needs a newcomer's reference profit");
            return new TaxDef(hRate, Bounded(h, Join(p, "house"), "maxShareOfRent", "0", "0.5"), bRate, mRate, era, ceilings, profits);
        }
    }
}
