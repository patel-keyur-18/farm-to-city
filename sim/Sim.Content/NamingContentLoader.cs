using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        /// <summary>Loads <c>naming.json</c> and checks the bounds in spec 034 §4: every suggestion must itself be a valid name.</summary>
        public static NamingDefs LoadNaming(string json)
        {
            const string root = "naming";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "minLength", "maxLength", "founderRenameCost", "townRenameCost", "townSuggestions");
            int min = Int(Required(o, root, "minLength"), Join(root, "minLength"));
            Range(min, 1, 24, Join(root, "minLength"));
            int max = Int(Required(o, root, "maxLength"), Join(root, "maxLength"));
            Range(max, min, 24, Join(root, "maxLength"));
            long founder = Money(Required(o, root, "founderRenameCost"), Join(root, "founderRenameCost"));
            long town = Money(Required(o, root, "townRenameCost"), Join(root, "townRenameCost"));
            var towns = new List<string>();
            string sp = Join(root, "townSuggestions");
            foreach (JToken t in Array(Required(o, root, "townSuggestions"), sp))
            {
                string name = String(t, sp);
                if (NamingRules.Tidy(name) != name || NamingRules.Check(min, max, name) != NameProblem.None) throw new ContentException(sp, "'" + name + "' is not a valid name");
                if (towns.Contains(name)) throw new ContentException(sp, "'" + name + "' twice");
                towns.Add(name);
            }
            if (towns.Count < 10) throw new ContentException(sp, "at least 10 names");
            return new NamingDefs(min, max, founder, town, towns.AsReadOnly());
        }
    }
}
