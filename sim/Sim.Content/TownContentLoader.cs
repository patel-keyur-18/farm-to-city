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
            OnlyFields(o, root, "landUse", "homes", "estate");
            const string lp = root + ".landUse", ep = root + ".estate", hp = root + ".homes";
            JObject h = Object(Required(o, root, "homes"), hp);
            OnlyFields(h, hp, "flatBaseRent", "firstFloorPremium", "terraceBelonging", "moveOutBelonging", "buildersUpgradesPerClose", "puccaValue", "oneFamilyHappiness");
            JObject l = Object(Required(o, root, "landUse"), lp);
            OnlyFields(l, lp, "feeRate", "inPlanValue");
            JObject e = Object(Required(o, root, "estate"), ep);
            OnlyFields(e, ep, "leaseYield");
            return new TownDefs
            {
                FeeRate = Bounded(l, lp, "feeRate", "0", "0.25"),
                InPlanValue = Bounded(l, lp, "inPlanValue", "0", "0.30"),
                LeaseYield = Bounded(e, ep, "leaseYield", "0.01", "0.05"),
                Homes = new HomesDef
                {
                    FlatBaseRent = Money(Required(h, hp, "flatBaseRent"), Join(hp, "flatBaseRent")),
                    FirstFloorPremium = Bounded(h, hp, "firstFloorPremium", "0", "0.20"),
                    TerraceBelonging = Bounded(h, hp, "terraceBelonging", "0", "0.10"),
                    MoveOutBelonging = Bounded(h, hp, "moveOutBelonging", "0", "0.25"),
                    BuildersUpgradesPerClose = BoundedInt(h, hp, "buildersUpgradesPerClose", 1, 4),
                    PuccaValue = Money(Required(h, hp, "puccaValue"), Join(hp, "puccaValue")),
                    OneFamilyHappiness = BoundedInt(h, hp, "oneFamilyHappiness", 0, 5),
                },
            };
        }
    }
}
