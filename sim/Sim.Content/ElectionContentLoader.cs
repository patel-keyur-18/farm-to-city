using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary><c>elections.json</c> (spec 041 §4). Content without it has no elections.</summary>
        public static ElectionDef LoadElections(string json)
        {
            const string root = "elections";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "firstAfterSeasons", "everySeasons", "swing", "winAt", "neutralAt", "supportiveAt", "voteUntilHour", "history", "card", "moods");
            string cp = Join(root, "card"), mp = Join(root, "moods");
            JObject c = Object(Required(o, root, "card"), cp), m = Object(Required(o, root, "moods"), mp);
            OnlyFields(c, cp, "jobsGood", "jobsBad", "jobsPoints", "taxPoints", "taxBonusPoints", "deptsPoints", "deptsBadCloses", "scandalPoints");
            OnlyFields(m, mp, "slots", "grant");
            var slots = new System.Collections.Generic.List<int>();
            System.Collections.Generic.List<JToken> a = Array(Required(m, mp, "slots"), Join(mp, "slots"));
            if (a.Count != 3) throw new ContentException(Join(mp, "slots"), "three slots: hostile, neutral, supportive");
            foreach (JToken t in a) slots.Add((int)Number(t, Join(mp, "slots")).RoundToLong());
            var d = new ElectionDef
            {
                FirstAfterSeasons = BoundedInt(o, root, "firstAfterSeasons", 0, 100), EverySeasons = BoundedInt(o, root, "everySeasons", 1, 400),
                Swing = BoundedInt(o, root, "swing", 0, 50), WinAt = BoundedInt(o, root, "winAt", 1, 100), NeutralAt = BoundedInt(o, root, "neutralAt", 1, 100), SupportiveAt = BoundedInt(o, root, "supportiveAt", 1, 100),
                VoteUntilHour = BoundedInt(o, root, "voteUntilHour", 0, 24), History = BoundedInt(o, root, "history", 1, 12),
                JobsGood = BoundedInt(c, cp, "jobsGood", 0, 100), JobsBad = BoundedInt(c, cp, "jobsBad", 0, 100), JobsPoints = BoundedInt(c, cp, "jobsPoints", 0, 50),
                TaxPoints = BoundedInt(c, cp, "taxPoints", 0, 50), TaxBonusPoints = BoundedInt(c, cp, "taxBonusPoints", 0, 50), DeptsPoints = BoundedInt(c, cp, "deptsPoints", 0, 50),
                DeptsBadCloses = BoundedInt(c, cp, "deptsBadCloses", 1, 12), ScandalPoints = BoundedInt(c, cp, "scandalPoints", 0, 50),
                Slots = slots.AsReadOnly(), Grant = Money(Required(m, mp, "grant"), Join(mp, "grant")),
            };
            if (!(d.WinAt <= d.NeutralAt && d.NeutralAt <= d.SupportiveAt)) throw new ContentException(root, "winAt, neutralAt and supportiveAt must rise");
            if (d.JobsBad > d.JobsGood) throw new ContentException(Join(cp, "jobsBad"), "jobsBad may not be over jobsGood");
            return d;
        }
    }
}
