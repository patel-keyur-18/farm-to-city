using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        private static readonly string[] TitleReads = { "cloth", "crops", "learning", "environment", "trade" };

        /// <summary><c>titles.json</c> (spec 053 §4): the City's titles, their goals and what each gives.</summary>
        public static TitleDefs LoadTitles(string json)
        {
            const string root = "titles";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "titles");
            var titles = new List<TitleDef>();
            List<JToken> list = NonEmptyArray(o, root, "titles");
            for (int i = 0; i < list.Count; i++)
            {
                string p = Index(root + ".titles", i), g = p + ".gives";
                JObject t = Object(list[i], p), gives = Object(Required(t, p, "gives"), g);
                OnlyFields(t, p, "id", "read", "goal", "readers", "gives");
                OnlyFields(gives, g, "clothPrice", "cropPrice", "contractPrice", "happiness", "pull", "sickness", "guests");
                int read = System.Array.IndexOf(TitleReads, String(Required(t, p, "read"), p + ".read"));
                if (read < 0) throw new ContentException(p + ".read", "cloth, crops, learning, environment or trade");
                Sim.Core.Maths.Fixed Share(string field) { return gives[field] == null ? Sim.Core.Maths.Fixed.Zero : Bounded(gives, g, field, "0", "0.5"); }
                var d = new TitleDef
                {
                    Id = UniqueId(t, p, titles.ConvertAll(x => x.Id)), Read = (TitleRead)read, Goal = BoundedInt(t, p, "goal", 1, 1_000_000_000),
                    ClothPrice = Share("clothPrice"), CropPrice = Share("cropPrice"), ContractPrice = Share("contractPrice"), Pull = Share("pull"), Sickness = Share("sickness"), Guests = Share("guests"),
                    Happiness = gives["happiness"] == null ? 0 : BoundedInt(gives, g, "happiness", 0, 10),
                };
                if (d.Read == TitleRead.Crops || d.Read == TitleRead.Trade) d.Goal *= Sim.Core.Finance.Money.Coin;
                if (d.Read == TitleRead.Learning) d.Readers = Bounded(t, p, "readers", "0.01", "1");
                else if (t["readers"] != null) throw new ContentException(p + ".readers", "only for a title read from learning");
                titles.Add(d);
            }
            return new TitleDefs { Titles = titles.AsReadOnly() };
        }
    }
}
