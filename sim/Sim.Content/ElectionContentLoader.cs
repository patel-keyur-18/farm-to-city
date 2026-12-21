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
            OnlyFields(o, root, "firstAfterSeasons", "everySeasons", "swing", "winAt", "neutralAt", "supportiveAt", "voteUntilHour", "history", "card", "moods", "plan", "planEverySeasons", "borrowShare", "motion", "returnReputationDivisor", "tender", "conflict", "protest", "rivals");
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
            string tp = Join(root, "tender"), kp = Join(root, "conflict");
            JObject tj = Object(Required(o, root, "tender"), tp), kj = Object(Required(o, root, "conflict"), kp);
            OnlyFields(tj, tp, "bids", "outsideLow", "outsideHigh", "outsideStep");
            OnlyFields(kj, kp, "shareHigh", "shareMid", "pointsHigh", "pointsMid", "widen", "tenderWin", "fade", "threshold", "cap", "approval", "inquiryAbove");
            var bids = new System.Collections.Generic.List<int>();
            foreach (JToken t in Array(Required(tj, tp, "bids"), Join(tp, "bids"))) bids.Add((int)Number(t, Join(tp, "bids")).RoundToLong());
            if (bids.Count == 0) throw new ContentException(Join(tp, "bids"), "at least one bid");
            foreach (int b in bids) if (b < 1 || b >= 100) throw new ContentException(Join(tp, "bids"), "a bid is a per cent of the estimate under 100");
            d.TenderBids = bids.AsReadOnly();
            d.OutsideLow = BoundedInt(tj, tp, "outsideLow", 1, 200); d.OutsideHigh = BoundedInt(tj, tp, "outsideHigh", 1, 300); d.OutsideStep = BoundedInt(tj, tp, "outsideStep", 1, 100);
            if (d.OutsideLow > d.OutsideHigh) throw new ContentException(tp, "outsideLow may not be over outsideHigh");
            d.ShareHigh = BoundedInt(kj, kp, "shareHigh", 1, 100); d.ShareMid = BoundedInt(kj, kp, "shareMid", 1, 100);
            d.PointsHigh = BoundedInt(kj, kp, "pointsHigh", 0, 100); d.PointsMid = BoundedInt(kj, kp, "pointsMid", 0, 100);
            d.WidenPoints = BoundedInt(kj, kp, "widen", 0, 100); d.TenderWinPoints = BoundedInt(kj, kp, "tenderWin", 0, 100);
            d.Fade = BoundedInt(kj, kp, "fade", 0, 100); d.Threshold = BoundedInt(kj, kp, "threshold", 0, 100); d.Cap = BoundedInt(kj, kp, "cap", 1, 100);
            d.ScandalApproval = BoundedInt(kj, kp, "approval", 0, 50); d.InquiryAbove = BoundedInt(kj, kp, "inquiryAbove", 0, 100);
            if (d.ShareMid > d.ShareHigh) throw new ContentException(kp, "shareMid may not be over shareHigh");
            string pp = Join(root, "protest");
            JObject pj = Object(Required(o, root, "protest"), pp);
            OnlyFields(pj, pp, "happiness", "closes");
            d.ProtestHappiness = BoundedInt(pj, pp, "happiness", 0, 20); d.ProtestCloses = BoundedInt(pj, pp, "closes", 1, 12);
            string mo = Join(root, "motion");
            JObject mj = Object(Required(o, root, "motion"), mo);
            OnlyFields(mj, mo, "afterSeasons", "under", "closes", "reputation");
            d.MotionAfterSeasons = BoundedInt(mj, mo, "afterSeasons", 0, 400); d.MotionUnder = BoundedInt(mj, mo, "under", 0, 100);
            d.MotionCloses = BoundedInt(mj, mo, "closes", 1, 12); d.MotionReputation = BoundedInt(mj, mo, "reputation", 0, 100);
            d.PlanEverySeasons = BoundedInt(o, root, "planEverySeasons", 1, 400);
            d.ReturnReputationDivisor = BoundedInt(o, root, "returnReputationDivisor", 1, 100);
            d.BorrowShare = Number(Required(o, root, "borrowShare"), Join(root, "borrowShare"));
            if (d.BorrowShare < Sim.Core.Maths.Fixed.Zero || d.BorrowShare > Sim.Core.Maths.Fixed.One) throw new ContentException(Join(root, "borrowShare"), "a share from 0 to 1");
            var plan = new System.Collections.Generic.List<string>();
            foreach (JToken t in Array(Required(o, root, "plan"), Join(root, "plan"))) plan.Add(String(t, Join(root, "plan")));
            d.Plan = plan.AsReadOnly();
            var rivals = new System.Collections.Generic.List<RivalChairDef>();
            foreach (JToken t in Array(Required(o, root, "rivals"), Join(root, "rivals"))) rivals.Add(LoadRival(t, Join(root, "rivals")));
            if (rivals.Count != 3) throw new ContentException(Join(root, "rivals"), "three rivals: tax-cutter, builder, populist");
            d.Rivals = rivals.AsReadOnly();
            if (!(d.WinAt <= d.NeutralAt && d.NeutralAt <= d.SupportiveAt)) throw new ContentException(root, "winAt, neutralAt and supportiveAt must rise");
            if (d.JobsBad > d.JobsGood) throw new ContentException(Join(cp, "jobsBad"), "jobsBad may not be over jobsGood");
            return d;
        }

        private static readonly string[] PolicyNames = { "meals", "subsidy", "grant", "minWage", "rentControl" };

        private static RivalChairDef LoadRival(JToken t, string path)
        {
            JObject o = Object(t, path);
            OnlyFields(o, path, "id", "name", "portrait", "house", "business", "fee", "endPolicies", "addPolicies", "borrows", "reserveSeasons", "festivals");
            var r = new RivalChairDef { Id = String(Required(o, path, "id"), Join(path, "id")), Name = String(Required(o, path, "name"), Join(path, "name")), Portrait = String(Required(o, path, "portrait"), Join(path, "portrait")) };
            r.HasRates = o["house"] != null;
            if (r.HasRates != (o["business"] != null) || r.HasRates != (o["fee"] != null)) throw new ContentException(path, "house, business and fee come together");
            if (r.HasRates) { r.House = Number(o["house"], Join(path, "house")); r.Business = Number(o["business"], Join(path, "business")); r.Fee = Number(o["fee"], Join(path, "fee")); }
            r.EndPolicies = Policies(o, path, "endPolicies"); r.AddPolicies = Policies(o, path, "addPolicies");
            r.Borrows = Required(o, path, "borrows").Type == JTokenType.Boolean ? o["borrows"].Value<bool>() : throw new ContentException(Join(path, "borrows"), "true or false");
            r.Festivals = Required(o, path, "festivals").Type == JTokenType.Boolean ? o["festivals"].Value<bool>() : throw new ContentException(Join(path, "festivals"), "true or false");
            r.ReserveSeasons = BoundedInt(o, path, "reserveSeasons", 0, 8);
            return r;
        }

        private static System.Collections.Generic.IReadOnlyList<int> Policies(JObject o, string path, string name)
        {
            var list = new System.Collections.Generic.List<int>();
            foreach (JToken t in Array(Required(o, path, name), Join(path, name)))
            {
                int i = System.Array.IndexOf(PolicyNames, String(t, Join(path, name)));
                if (i < 0) throw new ContentException(Join(path, name), "a policy: " + string.Join(", ", PolicyNames));
                list.Add(i);
            }
            return list.AsReadOnly();
        }
    }
}
