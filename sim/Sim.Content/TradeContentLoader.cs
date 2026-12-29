using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary><c>trade.json</c> (spec 052 §4): the three cities and the terms of a season contract.</summary>
        public static TradeDefs LoadTrade(string json, MarketDefs market)
        {
            const string root = "trade";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "freightShare", "share", "premium", "hurry", "trustUp", "trustDown", "endTrust", "offers", "minWorth", "seasons", "warnDays", "cities");
            Pair(o, root, "share", out Fixed shareLow, out Fixed shareHigh);
            Pair(o, root, "premium", out Fixed premiumLow, out Fixed premiumHigh);
            var cities = new List<CityDef>();
            var taken = new HashSet<int>();
            List<JToken> list = NonEmptyArray(o, root, "cities");
            for (int i = 0; i < list.Count; i++)
            {
                string p = Index(root + ".cities", i);
                JObject c = Object(list[i], p);
                OnlyFields(c, p, "id", "nameKey", "goods");
                var goods = new List<int>();
                foreach (JToken g in NonEmptyArray(c, p, "goods"))
                {
                    string id = String(g, p + ".goods");
                    int good = market.IndexOf(id);
                    if (good < 0 || market.Goods[good].Sales != SalesKind.Processed) throw new ContentException(p + ".goods", "'" + id + "' is not a processed good");
                    if (!taken.Add(good)) throw new ContentException(p + ".goods", "'" + id + "' is wanted by two cities");
                    goods.Add(good);
                }
                cities.Add(new CityDef { Id = UniqueId(c, p, cities.ConvertAll(x => x.Id)), NameKey = String(Required(c, p, "nameKey"), p + ".nameKey"), Goods = goods.AsReadOnly() });
            }
            return new TradeDefs
            {
                FreightShare = Bounded(o, root, "freightShare", "0", "1"), ShareLow = shareLow, ShareHigh = shareHigh, PremiumLow = premiumLow, PremiumHigh = premiumHigh, Hurry = Bounded(o, root, "hurry", "0", "1"),
                TrustUp = BoundedInt(o, root, "trustUp", 1, 100), TrustDown = BoundedInt(o, root, "trustDown", 1, 100), EndTrust = BoundedInt(o, root, "endTrust", 0, 100), Offers = BoundedInt(o, root, "offers", 1, 6),
                MinWorth = Money(Required(o, root, "minWorth"), root + ".minWorth"), Seasons = BoundedInt(o, root, "seasons", 1, 16), WarnDays = BoundedInt(o, root, "warnDays", 1, 3), Cities = cities.AsReadOnly(),
            };
        }

        private static void Pair(JObject o, string root, string name, out Fixed low, out Fixed high)
        {
            List<JToken> v = NonEmptyArray(o, root, name);
            if (v.Count != 2) throw new ContentException(root + "." + name, "two numbers: with no trust and with full trust");
            low = Bounded(new JObject { ["v"] = v[0] }, root + "." + name, "v", "0", "1");
            high = Bounded(new JObject { ["v"] = v[1] }, root + "." + name, "v", "0", "1");
            if (high < low) throw new ContentException(root + "." + name, "full trust never gives less");
        }
    }
}
