using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary><c>managers.json</c> (spec 028 §3.2 and §4): the wage, the mis-set days by stars and the styles.</summary>
        public static ManagersDef LoadManagers(string json)
        {
            const string root = "managers";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "wageOfRole", "wageProfitShare", "starPoints", "missDay", "missOutput", "profitGoalRise", "growthGoalRise", "missedMood", "priceSpan", "keepDays", "keepsBelow", "holding", "styles");
            var def = new ManagersDef
            {
                WageOfRole = Number(Required(o, root, "wageOfRole"), Join(root, "wageOfRole")),
                WageProfitShare = Number(Required(o, root, "wageProfitShare"), Join(root, "wageProfitShare")),
                StarPoints = Int(Required(o, root, "starPoints"), Join(root, "starPoints")),
                MissOutput = Number(Required(o, root, "missOutput"), Join(root, "missOutput")),
                ProfitGoalRise = Number(Required(o, root, "profitGoalRise"), Join(root, "profitGoalRise")),
                GrowthGoalRise = Number(Required(o, root, "growthGoalRise"), Join(root, "growthGoalRise")),
                MissedMood = Number(Required(o, root, "missedMood"), Join(root, "missedMood")),
                PriceSpan = Number(Required(o, root, "priceSpan"), Join(root, "priceSpan")),
                KeepDays = Int(Required(o, root, "keepDays"), Join(root, "keepDays")),
                KeepsBelow = Number(Required(o, root, "keepsBelow"), Join(root, "keepsBelow")),
            };
            Range(def.PriceSpan, Fixed.Zero, Fixed.FromRatio(1, 4), Join(root, "priceSpan"));
            Range(def.KeepDays, 1, 7, Join(root, "keepDays"));
            Range(def.KeepsBelow, Fixed.Zero, Fixed.One, Join(root, "keepsBelow"));
            Range(def.WageOfRole, Fixed.Zero, Fixed.FromInt(2), Join(root, "wageOfRole"));
            Range(def.WageProfitShare, Fixed.Zero, Fixed.One, Join(root, "wageProfitShare"));
            Range(def.StarPoints, 10, 50, Join(root, "starPoints"));
            Range(def.MissOutput, Fixed.Zero, Fixed.One, Join(root, "missOutput"));
            Range(def.ProfitGoalRise, Fixed.One, Fixed.FromInt(2), Join(root, "profitGoalRise"));
            Range(def.GrowthGoalRise, Fixed.One, Fixed.FromInt(2), Join(root, "growthGoalRise"));
            Range(def.MissedMood, -Fixed.One, Fixed.Zero, Join(root, "missedMood"));
            var miss = new List<Fixed>();
            var marr = Array(Required(o, root, "missDay"), Join(root, "missDay"));
            if (marr.Count != 5) throw new ContentException(Join(root, "missDay"), "five values, one for each of 1 to 5 stars");
            for (int i = 0; i < 5; i++)
            {
                Fixed f = Number(marr[i], Index(Join(root, "missDay"), i));
                Range(f, Fixed.Zero, Fixed.One, Index(Join(root, "missDay"), i));
                if (i > 0 && f > miss[i - 1]) throw new ContentException(Index(Join(root, "missDay"), i), "more stars never mis-set more days");
                miss.Add(f);
            }
            def.MissDay = miss;
            var styles = new List<ManagerStyleDef>();
            var sarr = Array(Required(o, root, "styles"), Join(root, "styles"));
            if (sarr.Count == 0) throw new ContentException(Join(root, "styles"), "at least one style");
            for (int i = 0; i < sarr.Count; i++)
            {
                string at = Index(Join(root, "styles"), i);
                JObject s = Object(sarr[i], at);
                OnlyFields(s, at, "id", "nameKey", "priceFactor", "quality");
                var style = new ManagerStyleDef
                {
                    Id = String(Required(s, at, "id"), Join(at, "id")), NameKey = String(Required(s, at, "nameKey"), Join(at, "nameKey")),
                    PriceFactor = Number(Required(s, at, "priceFactor"), Join(at, "priceFactor")), Quality = Int(Required(s, at, "quality"), Join(at, "quality")),
                };
                Range(style.PriceFactor, Fixed.FromRatio(1, 2), Fixed.FromInt(2), Join(at, "priceFactor"));
                Range(style.Quality, 1, 2, Join(at, "quality"));
                foreach (ManagerStyleDef x in styles) if (x.Id == style.Id) throw new ContentException(Join(at, "id"), "'" + style.Id + "' is listed twice");
                styles.Add(style);
            }
            def.Styles = styles;
            if (o["holding"] != null) def.Holding = LoadHolding(o["holding"], Join(root, "holding"));
            return def;
        }

        private static HoldingDef LoadHolding(JToken token, string path)
        {
            JObject h = Object(token, path);
            OnlyFields(h, path, "span", "minimum", "effect", "baseWage", "profitShare", "discount");
            var def = new HoldingDef
            {
                Span = Int(Required(h, path, "span"), Join(path, "span")), Minimum = Int(Required(h, path, "minimum"), Join(path, "minimum")),
                BaseWage = Money(Required(h, path, "baseWage"), Join(path, "baseWage")),
                ProfitShare = Number(Required(h, path, "profitShare"), Join(path, "profitShare")),
            };
            Range(def.Span, 2, 8, Join(path, "span"));
            Range(def.Minimum, 1, def.Span, Join(path, "minimum"));
            Range(def.ProfitShare, Fixed.Zero, Fixed.One, Join(path, "profitShare"));
            def.Effect = Shares(h, path, "effect", def.Span);
            def.Discount = Shares(h, path, "discount", 5);
            return def;
        }

        private static List<Fixed> Shares(JObject o, string path, string field, int count)
        {
            var list = new List<Fixed>();
            var a = Array(Required(o, path, field), Join(path, field));
            if (a.Count != count) throw new ContentException(Join(path, field), count + " values");
            for (int i = 0; i < count; i++)
            {
                Fixed f = Number(a[i], Index(Join(path, field), i));
                Range(f, Fixed.Zero, Fixed.One, Index(Join(path, field), i));
                list.Add(f);
            }
            return list;
        }
    }
}
