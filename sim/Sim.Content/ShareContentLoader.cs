using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary><c>shares.json</c> (spec 053 §4): the companies of the share market. An event named as news must be one of the town's.</summary>
        public static ShareDefs LoadShares(string json, EventsDef events)
        {
            const string root = "shares";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "start", "fee", "limit", "steps", "history", "trouble", "companies");
            JObject t = Object(Required(o, root, "trouble"), root + ".trouble");
            OnlyFields(t, root + ".trouble", "chance", "halves", "fails", "recovers", "pays");
            var steps = new List<long>();
            foreach (JToken s in NonEmptyArray(o, root, "steps"))
            {
                long step = Money(s, root + ".steps");
                if (step <= (steps.Count == 0 ? 0 : steps[steps.Count - 1])) throw new ContentException(root + ".steps", "amounts above 0, each larger than the one before");
                steps.Add(step);
            }
            var companies = new List<CompanyDef>();
            var names = new List<string>();
            List<JToken> list = NonEmptyArray(o, root, "companies");
            for (int i = 0; i < list.Count; i++)
            {
                string p = Index(root + ".companies", i);
                JObject c = Object(list[i], p);
                OnlyFields(c, p, "id", "names", "risk", "growth", "dividend", "most", "year", "news", "canFail");
                var own = new List<string>();
                foreach (JToken n in NonEmptyArray(c, p, "names"))
                {
                    string name = String(n, p + ".names");
                    if (names.Contains(name)) throw new ContentException(p + ".names", "'" + name + "' is used twice");
                    names.Add(name);
                    own.Add(name);
                }
                var news = new List<ShareNews>();
                if (!(Required(c, p, "news") is JArray told)) throw new ContentException(p + ".news", "a list");
                foreach (JToken n in told)
                {
                    JObject x = Object(n, p + ".news");
                    OnlyFields(x, p + ".news", "event", "change");
                    string id = String(Required(x, p + ".news", "event"), p + ".news.event");
                    if (events == null || events.IndexOf(id) < 0) throw new ContentException(p + ".news", "'" + id + "' is not one of the town's events");
                    news.Add(new ShareNews { EventId = id, Change = Bounded(x, p + ".news", "change", "-0.5", "0.5") });
                }
                var year = new List<long>();
                foreach (JToken y in NonEmptyArray(c, p, "year")) year.Add(Money(y, p + ".year"));
                if (year.Count != 3 || year[0] > year[1] || year[1] > year[2]) throw new ContentException(p + ".year", "three amounts: a bad year, a usual one, a good one");
                string risk = String(Required(c, p, "risk"), p + ".risk");
                if (risk != "safe" && risk != "middle" && risk != "risky") throw new ContentException(p + ".risk", "safe, middle or risky");
                bool fails = Bool(Required(c, p, "canFail"), p + ".canFail");
                if (fails && own.Count < 2) throw new ContentException(p + ".names", "a company that can fail needs a name to spare");
                companies.Add(new CompanyDef
                {
                    Id = UniqueId(c, p, companies.ConvertAll(x => x.Id)), Names = own.AsReadOnly(), Risk = risk == "safe" ? ShareRisk.Safe : risk == "middle" ? ShareRisk.Middle : ShareRisk.Risky,
                    Growth = Bounded(c, p, "growth", "0", "0.2"), Dividend = Bounded(c, p, "dividend", "0", "0.2"), Most = Bounded(c, p, "most", "0", "0.49"), Year = year.AsReadOnly(), News = news.AsReadOnly(), CanFail = fails,
                });
            }
            string h = root + ".trouble";
            return new ShareDefs
            {
                Start = Money(Required(o, root, "start"), root + ".start"), Fee = Bounded(o, root, "fee", "0", "0.2"), Limit = Money(Required(o, root, "limit"), root + ".limit"), Steps = steps.AsReadOnly(),
                History = BoundedInt(o, root, "history", 2, 64), Trouble = Bounded(t, h, "chance", "0", "1"), Halves = Bounded(t, h, "halves", "0", "1"), Fails = Bounded(t, h, "fails", "0", "1"),
                Recovers = Bounded(t, h, "recovers", "0", "1"), Pays = Bounded(t, h, "pays", "0", "1"), Companies = companies.AsReadOnly(),
            };
        }
    }
}
