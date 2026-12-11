using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        private static TownDefs LoadTown(string json)
        {
            const string root = "town";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "landUse", "estate");
            const string lp = root + ".landUse", ep = root + ".estate";
            JObject l = Object(Required(o, root, "landUse"), lp);
            OnlyFields(l, lp, "feeRate", "inPlanValue");
            JObject e = Object(Required(o, root, "estate"), ep);
            OnlyFields(e, ep, "leaseYield");
            return new TownDefs
            {
                FeeRate = Bounded(l, lp, "feeRate", "0", "0.25"),
                InPlanValue = Bounded(l, lp, "inPlanValue", "0", "0.30"),
                LeaseYield = Bounded(e, ep, "leaseYield", "0.01", "0.05"),
            };
        }
    }
}
