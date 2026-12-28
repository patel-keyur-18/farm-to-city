using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.Town
{
    /// <summary>
    /// Smoke and noise (spec 025 §3.3, §3.4; spec 042 §3.3, US-312): a building that pollutes takes land value from the acres within its reach and health
    /// from the homes there (smoke), and land value and a little happiness (noise). One rule for every source: the kiln, the generator, the food plant, the
    /// rice and oil mill, the truck depot and the construction yard. An effect is full within a third of the reach, 60% to two thirds and 30% to the edge; an
    /// acre never loses more than the cap in all; the pollution limits halve every source's smoke and noise.
    /// </summary>
    public static class SmokeRules
    {
        public static SmokeDef Def(Simulation sim) { return sim.Config.Game?.Township?.Smoke; }

        /// <summary>One smoking building: its tile and what it does.</summary>
        public readonly struct Source
        {
            public int Tile { get; }
            public SmokeSource Def { get; }
            /// <summary>The business's id, or -1 for the generator.</summary>
            public long BusinessId { get; }
            public Source(int tile, SmokeSource def, long businessId) { Tile = tile; Def = def; BusinessId = businessId; }
        }

        /// <summary>
        /// The polluting buildings now, in a fixed order: your open kilns by id, the generator, then your other open businesses that pollute by id (the
        /// plant, the rice and oil mill, the truck depot, the construction yard). A source pollutes while it stands open (spec 042 §3.3, G15).
        /// </summary>
        public static List<Source> Sources(Simulation sim)
        {
            var list = new List<Source>();
            SmokeDef d = Def(sim);
            if (d == null) return list;
            SmokeSource kiln = d.Source("kiln");
            if (kiln != null) foreach (Business.Business b in KilnRules.Open(sim)) list.Add(new Source(b.TileId, kiln, b.Id));
            SmokeSource generator = d.Source("generator");
            if (generator != null && UtilityRules.Defs(sim) != null && UtilityRules.Active(sim, UtilityDef.Generator)) list.Add(new Source(UtilityRules.Def(sim, UtilityDef.Generator).Tile, generator, -1)); // until the grid replaces it
            if (sim.State.Businesses != null)
                foreach (Business.Business b in sim.State.Businesses.Businesses)
                {
                    if (b.Status != Business.BusinessStatus.Open || b.TileId < 0) continue;
                    Definitions.BusinessTypeDef t = Business.BusinessRules.TypeOf(sim, b);
                    SmokeSource src = t.IsKiln ? null : d.Source(t.Id);
                    if (src != null) list.Add(new Source(b.TileId, src, b.Id));
                }
            return list;
        }

        /// <summary>The share of an effect an acre feels from a source: 1 within a third of its reach, 0.6 to two thirds, 0.3 to the edge, 0 beyond (spec 042 §3.3).</summary>
        public static Fixed Band(Simulation sim, Source s, int tileId)
        {
            int m = CoverageRules.Metres(sim, tileId, s.Tile);
            if (m > s.Def.Reach) return Fixed.Zero;
            Fixed[] bands = Def(sim).Bands;
            return m * 3 <= s.Def.Reach ? bands[0] : m * 3 <= s.Def.Reach * 2 ? bands[1] : bands[2];
        }

        /// <summary>Every source's smoke and noise are cut to this share while the pollution limits work (1 otherwise), spec 042 §3.4.</summary>
        public static Fixed Cut(Simulation sim)
        {
            return PolicyRules.Effective(sim, PolicyId.Pollution) ? PolicyRules.Def(sim).PollutionCut : Fixed.One;
        }

        private static Fixed Capped(Fixed total, Fixed cap) { return total > cap ? cap : total; }

        /// <summary>The sources whose reach takes in a tile.</summary>
        public static List<Source> Reaching(Simulation sim, int tileId)
        {
            var list = new List<Source>();
            foreach (Source s in Sources(sim)) if (CoverageRules.Within(sim, tileId, s.Tile, s.Def.Reach)) list.Add(s);
            return list;
        }

        /// <summary>The acres a source on <paramref name="tileId"/> would reach (itself included), in tile order: the placement ghost's footprint.</summary>
        public static List<int> Footprint(Simulation sim, int tileId, SmokeSource source)
        {
            var list = new List<int>();
            foreach (Tile t in sim.State.Land.Tiles)
                if (t.Terrain != Terrain.River && CoverageRules.Within(sim, t.Id, tileId, source.Reach)) list.Add(t.Id);
            return list;
        }

        /// <summary>Of a footprint: the acres that are yours, and the homes (houses standing, yours and the builders') in it, for the confirm card.</summary>
        public static void Touches(Simulation sim, List<int> footprint, out int yours, out int homes)
        {
            yours = 0;
            homes = 0;
            foreach (int t in footprint)
            {
                if (sim.State.Land.Parcels[sim.State.Land.Tiles[t].ParcelId].Owned) yours++;
                foreach (Building b in sim.State.Land.Buildings)
                    if (b.TileId == t && HouseRules.IsHouse(sim, b)) homes++;
            }
        }

        /// <summary>The land value smoke takes from an acre (positive): each source's by its band and the limits' cut, held to the cap; and how many sources reach it.</summary>
        public static Fixed LandValue(Simulation sim, int tileId, out int count) { return LandValueWith(sim, tileId, Cut(sim), out count); }

        /// <summary>The same with a cut given (1 = no limits): what the limits would save is the difference.</summary>
        public static Fixed LandValueWith(Simulation sim, int tileId, Fixed cut, out int count)
        {
            Fixed total = Fixed.Zero;
            List<Source> hit = Reaching(sim, tileId);
            count = hit.Count;
            foreach (Source s in hit) total += s.Def.LandValue * Band(sim, s, tileId) * cut;
            return Capped(total, Def(sim)?.LandValueCap ?? Fixed.Zero);
        }

        /// <summary>The land value noise takes from an acre (positive), the same way with its own cap, and how many sources reach it.</summary>
        public static Fixed NoiseLandValue(Simulation sim, int tileId, out int count) { return NoiseLandValueWith(sim, tileId, Cut(sim), out count); }

        public static Fixed NoiseLandValueWith(Simulation sim, int tileId, Fixed cut, out int count)
        {
            Fixed total = Fixed.Zero;
            List<Source> hit = Reaching(sim, tileId);
            count = hit.Count;
            foreach (Source s in hit) total += s.Def.NoiseLandValue * Band(sim, s, tileId) * cut;
            return Capped(total, Def(sim)?.NoiseLandValueCap ?? Fixed.Zero);
        }

        /// <summary>The health smoke takes from the people of a home each season, as a share.</summary>
        public static Fixed Health(Simulation sim, Household x) { return HealthWith(sim, x, Cut(sim)); }

        public static Fixed HealthWith(Simulation sim, Household x, Fixed cut)
        {
            int tile = HomeTile(sim, x);
            if (tile < 0) return Fixed.Zero;
            Fixed total = Fixed.Zero;
            foreach (Source s in Reaching(sim, tile)) total += s.Def.Health * Band(sim, s, tile) * cut;
            return Capped(total, Def(sim)?.HealthCap ?? Fixed.Zero); // like land value: the generator and one kiln, never more
        }

        /// <summary>The happiness points noise takes from a household (never health), held to the cap.</summary>
        public static Fixed Happiness(Simulation sim, Household x)
        {
            int tile = HomeTile(sim, x);
            if (tile < 0) return Fixed.Zero;
            Fixed total = Fixed.Zero, cut = Cut(sim);
            foreach (Source s in Reaching(sim, tile)) total += s.Def.NoiseHappiness * Band(sim, s, tile) * cut;
            return Capped(total, Def(sim)?.HappinessCap ?? Fixed.Zero);
        }

        private static int HomeTile(Simulation sim, Household x)
        {
            Building home = sim.State.Land.FindBuilding(x.HomeId);
            return home == null ? -1 : home.TileId;
        }

        /// <summary>A mill with its own cleaning plant meets the limits already: no compliance (spec 050 §3.6).</summary>
        private static bool Cleans(Business.Business b) { return b.Plant != null && b.Plant.CleaningPlant; }

        /// <summary>
        /// The compliance a polluting business of yours pays at the close under the limits (spec 042 §3.4, G16): the share of its season's sales, or 0
        /// when the limits don't work, it isn't a source, or it sold nothing.
        /// </summary>
        public static long Compliance(Simulation sim, Business.Business b)
        {
            if (!PolicyRules.Effective(sim, PolicyId.Pollution) || Cleans(b)) return 0;
            Definitions.BusinessTypeDef t = Business.BusinessRules.TypeOf(sim, b);
            if (Def(sim)?.Source(t.IsKiln ? "kiln" : t.Id) == null) return 0;
            long sales = -(b.Ledger.Balance(Account.Sales) + b.Ledger.Balance(Account.ServiceIncome));
            return sales <= 0 ? 0 : Money.MulRate(sales, PolicyRules.Def(sim).PollutionCompliance);
        }

        /// <summary>What a source's compliance would be at the close from last season's sales (or this season's so far, with none closed): the policy's sheet's estimate.</summary>
        public static long ComplianceEstimate(Simulation sim, Business.Business b)
        {
            Definitions.BusinessTypeDef t = Business.BusinessRules.TypeOf(sim, b);
            if (b.Status != Business.BusinessStatus.Open || Cleans(b) || Def(sim)?.Source(t.IsKiln ? "kiln" : t.Id) == null) return 0;
            long sales = b.Reports.Count > 0
                ? -(b.Reports[b.Reports.Count - 1].Balance(Account.Sales) + b.Reports[b.Reports.Count - 1].Balance(Account.ServiceIncome))
                : -(b.Ledger.Balance(Account.Sales) + b.Ledger.Balance(Account.ServiceIncome));
            return sales <= 0 ? 0 : Money.MulRate(sales, PolicyRules.Def(sim).PollutionCompliance);
        }

        /// <summary>What the limits keep and cost, worked out from the sources standing now (spec 042 §3.4, G18).</summary>
        public sealed class LimitsEffect
        {
            public int Sources, YourAcres, Homes;
            /// <summary>The value kept on the acres you own near a source (1/100 coin), and the health the homes keep a season on average (a share).</summary>
            public long LandKept;
            public Fixed HealthKept;
            public long Inspector, ComplianceTotal;
            public List<KeyValuePair<Business.Business, long>> Compliance = new List<KeyValuePair<Business.Business, long>>();
        }

        public static LimitsEffect Limits(Simulation sim)
        {
            var e = new LimitsEffect { Sources = Sources(sim).Count, Inspector = Market.MarketRules.Indexed(sim, PolicyRules.Def(sim).PollutionInspector) };
            Fixed cut = PolicyRules.Def(sim).PollutionCut, now = Cut(sim);
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (t.ParcelId < 0 || !sim.State.Land.Parcels[t.ParcelId].Owned || Reaching(sim, t.Id).Count == 0) continue;
                Fixed Loss(Fixed c) { return LandValueWith(sim, t.Id, c, out _) + NoiseLandValueWith(sim, t.Id, c, out _); }
                Fixed lv = LandValueRules.Of(sim, t.Id), nowLoss = Loss(now);
                e.YourAcres++;
                e.LandKept += LandRules.PriceAt(sim, t, lv + nowLoss - Loss(cut)) - LandRules.PriceAt(sim, t, lv + nowLoss - Loss(Fixed.One));
            }
            Fixed kept = Fixed.Zero;
            foreach (Household x in sim.State.Citizens.Households)
            {
                Fixed full = HealthWith(sim, x, Fixed.One);
                if (full == Fixed.Zero) continue;
                e.Homes++;
                kept += full - HealthWith(sim, x, cut);
            }
            if (e.Homes > 0) e.HealthKept = kept / Fixed.FromInt(e.Homes);
            if (sim.State.Businesses != null)
                foreach (Business.Business b in sim.State.Businesses.Businesses)
                {
                    Definitions.BusinessTypeDef bt = Business.BusinessRules.TypeOf(sim, b);
                    if (b.Status != Business.BusinessStatus.Open || Def(sim)?.Source(bt.IsKiln ? "kiln" : bt.Id) == null) continue; // yours and polluting, even with nothing sold yet
                    long c = ComplianceEstimate(sim, b);
                    e.Compliance.Add(new KeyValuePair<Business.Business, long>(b, c));
                    e.ComplianceTotal += c;
                }
            return e;
        }

        /// <summary>
        /// How hard an acre is hit, 0 to 5 (spec 042 §3.3's five steps): the worse of the smoke's land value against its cap and the noise's against its own.
        /// Every step is a fifth of the cap; 0 is clean.
        /// </summary>
        public static int Step(Simulation sim, int tileId)
        {
            SmokeDef d = Def(sim);
            if (d == null) return 0;
            Fixed smoke = LandValue(sim, tileId, out _) / d.LandValueCap, noise = NoiseLandValue(sim, tileId, out _) / d.NoiseLandValueCap;
            Fixed worst = smoke > noise ? smoke : noise;
            if (worst <= Fixed.Zero) return 0;
            for (int k = 1; k < 5; k++) if (worst <= Fixed.FromRatio(k, 5)) return k;
            return 5;
        }
    }
}
