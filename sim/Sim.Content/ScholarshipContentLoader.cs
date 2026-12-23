using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary><c>scholarships.json</c> (spec 043 §3.7).</summary>
        public static ScholarshipDef LoadScholarships(string json)
        {
            const string root = "scholarships";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "cost", "offers", "age", "bondSeasons", "unfilledCloses", "trainedSkill", "teacher", "nurse", "engineer", "doctor");
            var seasons = new int[4];
            string[] ids = { "teacher", "nurse", "engineer", "doctor" };
            var subject = new JObject[4];
            for (int i = 0; i < 4; i++)
            {
                subject[i] = Object(Required(o, root, ids[i]), Join(root, ids[i]));
                seasons[i] = Int(Required(subject[i], Join(root, ids[i]), "seasons"), Join(Join(root, ids[i]), "seasons"));
                Range(seasons[i], 1, 16, Join(Join(root, ids[i]), "seasons"));
            }
            string t = Join(root, "teacher"), n = Join(root, "nurse"), e = Join(root, "engineer"), d = Join(root, "doctor");
            OnlyFields(subject[0], t, "seasons", "tuitionGain", "familyPay");
            OnlyFields(subject[1], n, "seasons", "capacity", "wage");
            OnlyFields(subject[2], e, "seasons", "wageBoost", "masonDaysBoost");
            OnlyFields(subject[3], d, "seasons", "shareBoost");
            var def = new ScholarshipDef
            {
                Cost = Money(Required(o, root, "cost"), Join(root, "cost")),
                Offers = Int(Required(o, root, "offers"), Join(root, "offers")),
                Age = Int(Required(o, root, "age"), Join(root, "age")),
                BondSeasons = Int(Required(o, root, "bondSeasons"), Join(root, "bondSeasons")),
                UnfilledCloses = Int(Required(o, root, "unfilledCloses"), Join(root, "unfilledCloses")),
                TrainedSkill = Int(Required(o, root, "trainedSkill"), Join(root, "trainedSkill")),
                Seasons = seasons,
                TuitionGain = Int(Required(subject[0], t, "tuitionGain"), Join(t, "tuitionGain")),
                TeacherFamilyPay = Money(Required(subject[0], t, "familyPay"), Join(t, "familyPay")),
                NurseCapacity = Int(Required(subject[1], n, "capacity"), Join(n, "capacity")),
                NurseWage = Money(Required(subject[1], n, "wage"), Join(n, "wage")),
                EngineerWageBoost = Number(Required(subject[2], e, "wageBoost"), Join(e, "wageBoost")),
                MasonDaysBoost = Number(Required(subject[2], e, "masonDaysBoost"), Join(e, "masonDaysBoost")),
                DoctorShareBoost = Number(Required(subject[3], d, "shareBoost"), Join(d, "shareBoost")),
            };
            Range(def.Offers, 1, 4, Join(root, "offers"));
            Range(def.Age, 16, 25, Join(root, "age"));
            Range(def.BondSeasons, 1, 32, Join(root, "bondSeasons"));
            Range(def.UnfilledCloses, 1, 8, Join(root, "unfilledCloses"));
            Range(def.TrainedSkill, 0, 100, Join(root, "trainedSkill"));
            Range(def.TuitionGain, 1, 10, Join(t, "tuitionGain"));
            Range(def.NurseCapacity, 0, 1000, Join(n, "capacity"));
            Range(def.EngineerWageBoost, Fixed.Zero, Fixed.One, Join(e, "wageBoost"));
            Range(def.MasonDaysBoost, Fixed.Zero, Fixed.One, Join(e, "masonDaysBoost"));
            Range(def.DoctorShareBoost, Fixed.Zero, Fixed.FromRatio(1, 2), Join(d, "shareBoost"));
            return def;
        }
    }
}
