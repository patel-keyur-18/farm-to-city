using Newtonsoft.Json.Linq;
using Sim.Core.Definitions;
using static Sim.Content.JsonFields;

namespace Sim.Content
{
    public static partial class ContentLoader
    {
        private static TownDefs LoadTown(string json, MapDef map, TreasuryDef treasury)
        {
            const string root = "town";
            JObject o = Object(Parse(json, root), root);
            OnlyFields(o, root, "landUse", "homes", "estate", "secondary", "gate", "police", "fire", "crimeSize");
            const string lp = root + ".landUse", ep = root + ".estate", hp = root + ".homes";
            JObject h = Object(Required(o, root, "homes"), hp);
            OnlyFields(h, hp, "flatBaseRent", "firstFloorPremium", "terraceBelonging", "moveOutBelonging", "buildersUpgradesPerClose", "puccaValue", "oneFamilyHappiness");
            JObject l = Object(Required(o, root, "landUse"), lp);
            OnlyFields(l, lp, "feeRate", "inPlanValue");
            JObject e = Object(Required(o, root, "estate"), ep);
            OnlyFields(e, ep, "leaseYield");
            const string sp = root + ".secondary";
            JObject sc = Object(Required(o, root, "secondary"), sp);
            OnlyFields(sc, sp, "place", "work", "cost", "share", "buildHours", "upkeep", "reach", "capacity", "pupilsPerTeacher", "minTeachers", "years", "ageMin", "ageMax", "outsideBoost", "landValue");
            string work = String(Required(sc, sp, "work"), Join(sp, "work"));
            long cost = Money(Required(sc, sp, "cost"), Join(sp, "cost"));
            Sim.Core.Maths.Fixed share = Bounded(sc, sp, "share", "0.05", "1");
            if (treasury != null)
            {
                TownWorkDef found = null;
                foreach (TownWorkDef w in treasury.Works) if (w.Id == work) found = w;
                if (found == null) throw new ContentException(Join(sp, "work"), "unknown treasury work '" + work + "'");
                if (found.Cost != Sim.Core.Finance.Money.MulRate(cost, share)) throw new ContentException(Join(sp, "share"), "cost times share must equal the work's price (" + found.Cost + ")");
            }
            int ageMin = BoundedInt(sc, sp, "ageMin", 10, 17), ageMax = BoundedInt(sc, sp, "ageMax", 11, 17);
            if (ageMax < ageMin) throw new ContentException(Join(sp, "ageMax"), "must not be under ageMin");
            var secondary = new SecondaryDef
            {
                Tile = map == null ? 0 : PlotTile(sc, sp, "spare_plot", map), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(sc, sp, "buildHours", 1, 24 * 30), Upkeep = Money(Required(sc, sp, "upkeep"), Join(sp, "upkeep")),
                Reach = BoundedInt(sc, sp, "reach", 100, 10000), Capacity = BoundedInt(sc, sp, "capacity", 1, 1000),
                PupilsPerTeacher = BoundedInt(sc, sp, "pupilsPerTeacher", 1, 100), MinTeachers = BoundedInt(sc, sp, "minTeachers", 1, 10),
                Years = BoundedInt(sc, sp, "years", 1, 8), AgeMin = ageMin, AgeMax = ageMax,
                OutsideBoost = Bounded(sc, sp, "outsideBoost", "0", "1"), LandValue = Bounded(sc, sp, "landValue", "0", "0.3"),
            };
            var stations = new[] { Station(o, root, "police", treasury, map), Station(o, root, "fire", treasury, map) };
            const string xp = root + ".crimeSize";
            JObject x = Object(Required(o, root, "crimeSize"), xp);
            OnlyFields(x, xp, "above", "perResidents", "max");
            const string gp = root + ".gate";
            JObject gj = Object(Required(o, root, "gate"), gp);
            OnlyFields(gj, gp, "population", "jobs", "surplusCloses");
            return new TownDefs
            {
                Secondary = secondary,
                Stations = stations,
                CrimeSizeAbove = BoundedInt(x, xp, "above", 0, 100000), CrimeSizePer = BoundedInt(x, xp, "perResidents", 1, 1000), CrimeSizeMax = BoundedInt(x, xp, "max", 0, 100),
                Gate = new TownGateDef { Population = BoundedInt(gj, gp, "population", 50, 5000), Jobs = BoundedInt(gj, gp, "jobs", 1, 200), SurplusCloses = BoundedInt(gj, gp, "surplusCloses", 1, 8) },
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

        private static StationDef Station(JObject o, string root, string kind, TreasuryDef treasury, MapDef map)
        {
            string p = root + "." + kind;
            bool police = kind == "police";
            JObject s = Object(Required(o, root, kind), p);
            OnlyFields(s, p, police ? new[] { "place", "work", "cost", "share", "buildHours", "upkeep", "staff", "reach", "capacity", "gain" }
                : new[] { "place", "work", "cost", "share", "buildHours", "upkeep", "staff", "reach", "damageShare" });
            string work = String(Required(s, p, "work"), Join(p, "work"));
            long cost = Money(Required(s, p, "cost"), Join(p, "cost"));
            Sim.Core.Maths.Fixed share = Bounded(s, p, "share", "0.05", "1");
            if (treasury != null)
            {
                TownWorkDef found = null;
                foreach (TownWorkDef w in treasury.Works) if (w.Id == work) found = w;
                if (found == null) throw new ContentException(Join(p, "work"), "unknown treasury work '" + work + "'");
                if (found.Cost != Sim.Core.Finance.Money.MulRate(cost, share)) throw new ContentException(Join(p, "share"), "cost times share must equal the work's price (" + found.Cost + ")");
            }
            return new StationDef
            {
                Tile = map == null ? 0 : PlotTile(s, p, kind + "_plot", map), Work = work, Cost = cost, Share = share,
                BuildHours = BoundedInt(s, p, "buildHours", 1, 24 * 30), Upkeep = Money(Required(s, p, "upkeep"), Join(p, "upkeep")),
                Staff = BoundedInt(s, p, "staff", 1, 50), Reach = BoundedInt(s, p, "reach", 100, 10000),
                Capacity = police ? BoundedInt(s, p, "capacity", 1, 100000) : 0,
                Gain = police ? Bounded(s, p, "gain", "0", "1") : Sim.Core.Maths.Fixed.Zero,
                DamageShare = police ? Sim.Core.Maths.Fixed.Zero : Bounded(s, p, "damageShare", "0", "1"),
            };
        }
    }
}
