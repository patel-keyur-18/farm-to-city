using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Scheduling;
using Sim.Core.Time;

namespace Sim.Core.Land
{
    /// <summary>Land and soil (spec 002): the new-game layout, hourly moisture and daily fallow recovery.</summary>
    internal sealed class LandSystem : ISimSystem
    {
        public SystemOrder Order { get { return SystemOrder.Agriculture; } }

        /// <summary>Lays out the map, the inherited parcel, its buildings and their tree slots.</summary>
        public static void Initialise(Simulation sim)
        {
            GameDefs defs = sim.Config.Game;
            LandState land = sim.State.Land;
            long t = sim.State.Clock.SimTime;

            for (int i = 0; i < defs.Map.Tiles.Count; i++)
            {
                land.Tiles.Add(NewTile(defs.Map, i));
            }
            for (int p = 0; p < defs.Map.Parcels.Count; p++)
            {
                land.Parcels.Add(new Parcel { Id = p });
                foreach (int tileId in defs.Map.Parcels[p].Tiles) land.Tiles[tileId].ParcelId = p;
            }

            foreach (int p in defs.Start.InheritedParcels)
            {
                Parcel home = land.Parcels[p];
                home.Protected = true;
                home.CostBasis = LandRules.ParcelPrice(sim, home);
                Acquire(sim, home, t);
            }

            foreach (StartBuilding b in defs.Start.Buildings)
            {
                land.Buildings.Add(new Building { Id = land.NextBuildingId++, Def = b.Building, TileId = b.Tile, Cost = Market.MarketRules.Indexed(sim, defs.Buildings[b.Building].Value) });
                for (int k = 0; k < defs.Buildings[b.Building].YardTreeSlots; k++) AddSlot(land, SlotKind.Yard, b.Tile);
            }
            land.HourWeather = sim.State.Weather.WeatherOf(Calendar.SpellAt(t, sim.Clock));
        }

        /// <summary>Marks a parcel owned and creates the field-edge slots of its farm tiles, in tile id order.</summary>
        /// <summary>A tile as the map starts it (the caller sets its parcel).</summary>
        internal static Tile NewTile(MapDef map, int i)
        {
            TileDef d = map.Tiles[i];
            return new Tile
            {
                Id = i, Terrain = d.Terrain, Soil = d.Soil, Drainage = d.Drainage, Fertility = d.Fertility, Moisture = d.Moisture,
                VacantSince = 0, // the land lay fallow before the game began
            };
        }

        internal static void Acquire(Simulation sim, Parcel parcel, long t)
        {
            GameDefs defs = sim.Config.Game;
            LandState land = sim.State.Land;
            parcel.Owned = true;
            parcel.AcquiredAt = t;
            foreach (Tile tile in land.Tiles)
            {
                if (tile.ParcelId != parcel.Id || !LandRules.Tillable(tile.Terrain)) continue;
                for (int k = 0; k < defs.Land.FieldEdgeSlotsPerAcre; k++) AddSlot(land, SlotKind.FieldEdge, tile.Id);
            }
        }

        public const string SlowSaleJob = "land.slowSale";

        /// <summary>
        /// Completes a sale of a parcel at <paramref name="price"/>: the cash, the land off the books at cost with the gain or loss, its irrigation and
        /// orchards at book value, any bank loan it secures repaid first (spec 002 §3.5, ADR 0038). The caller has checked every refusal.
        /// </summary>
        internal static void Sell(Simulation sim, Parcel parcel, long price)
        {
            GameDefs defs = sim.Config.Game;
            string parcelId = defs.Map.Parcels[parcel.Id].Id;
            long t = sim.State.Clock.SimTime;
            long required = Finance.CreditSystem.RequiredOnSale(sim, parcel.Id);
            long basis = parcel.CostBasis;
            long gain = price - basis;
            sim.State.Ledger.Post(t, sim.Period, "ledger.sellParcel", "parcel:" + parcelId,
                new Finance.Posting(Finance.Account.Cash, price),
                new Finance.Posting(Finance.Account.Land, -basis),
                gain >= 0 ? new Finance.Posting(Finance.Account.GainOnAssetSales, -gain) : new Finance.Posting(Finance.Account.LossOnAssetSales, -gain));
            price += IrrigationRules.Release(sim, parcel.Id, sim.Period, "ledger.irrigationSold"); // channels, drip, a borewell: with the land at book value
            Farm.FarmSystem.Accrue(sim);
            price += Farm.OrchardRules.Release(sim, parcel.Id, sim.Period, "ledger.orchardSold"); // and its orchards (ADR 0090)
            Farm.FarmSystem.Refresh(sim);
            Release(sim, parcel);
            if (required > 0) Finance.CreditSystem.RepaySecured(sim, required);
            sim.Emit(new ParcelSold(t, parcelId, price, basis));
        }

        /// <summary>The refusals a sale shares, quick or slow (spec 002 §3.5, spec 024 §3.4).</summary>
        internal static Commands.RejectReason CanSell(Simulation sim, Parcel parcel)
        {
            if (!parcel.Owned) return Commands.RejectReason.NotOwned;
            if (parcel.Protected) return Commands.RejectReason.Protected;
            if (parcel.Leased) return Commands.RejectReason.Leased; // end the lease first (spec 024 §3.6)
            if (InUse(sim, parcel.Id)) return Commands.RejectReason.ParcelInUse;
            if (WouldStrand(sim, parcel.Id)) return Commands.RejectReason.WouldStrandLand;
            return Commands.RejectReason.None;
        }

        /// <summary>The price a slow sale asks today: 100% of the parcel's land value.</summary>
        public static long SlowPrice(Simulation sim, Parcel parcel) { return ParcelPrice(sim, parcel); }

        private static long ParcelPrice(Simulation sim, Parcel parcel) { return LandRules.ParcelPrice(sim, parcel); }

        /// <summary>Lists a parcel for a slow sale (spec 024 §3.4).</summary>
        internal static Commands.RejectReason List(Simulation sim, string parcelId)
        {
            if (sim.Config.Game == null) return Commands.RejectReason.UnknownParcel;
            int id = sim.Config.Game.Map.IndexOfParcel(parcelId);
            if (id < 0) return Commands.RejectReason.UnknownParcel;
            if (!Town.LandValueRules.On(sim)) return Commands.RejectReason.NoTownship;
            Parcel parcel = sim.State.Land.Parcels[id];
            if (parcel.Listed) return Commands.RejectReason.Listed;
            Commands.RejectReason r = CanSell(sim, parcel);
            if (r != Commands.RejectReason.None) return r;
            if (Town.LandLeaseRules.HasOrder(sim, id)) return Commands.RejectReason.ParcelInUse; // a hand's order is never taken off silently (ADR 0039)
            long price = SlowPrice(sim, parcel);
            if (price < Finance.CreditSystem.RequiredOnSale(sim, id)) return Commands.RejectReason.LoanSecured;
            long t = sim.State.Clock.SimTime;
            parcel.SlowSalePrice = price;
            parcel.SlowSaleEnds = t + sim.Config.Game.Township.LandValue.SlowSaleSeconds;
            parcel.SlowSaleJobId = sim.ScheduleJob(SlowSaleJob, id, parcel.SlowSaleEnds).Id;
            sim.Emit(new ParcelListed(t, parcelId, price, parcel.SlowSaleEnds));
            return Commands.RejectReason.None;
        }

        /// <summary>Takes a parcel off the market (spec 024 §3.4).</summary>
        internal static Commands.RejectReason Unlist(Simulation sim, string parcelId)
        {
            if (sim.Config.Game == null) return Commands.RejectReason.UnknownParcel;
            int id = sim.Config.Game.Map.IndexOfParcel(parcelId);
            if (id < 0) return Commands.RejectReason.UnknownParcel;
            Parcel parcel = sim.State.Land.Parcels[id];
            if (!parcel.Listed) return Commands.RejectReason.NotListed;
            sim.CancelJob(parcel.SlowSaleJobId);
            parcel.SlowSaleEnds = 0; parcel.SlowSalePrice = 0; parcel.SlowSaleJobId = 0;
            sim.Emit(new SaleCancelled(sim.State.Clock.SimTime, parcelId));
            return Commands.RejectReason.None;
        }

        /// <summary>A slow sale's days are up: the acre sells at the price fixed at listing, unless something changed that the sale can't survive.</summary>
        internal sealed class SlowSaleDue : IJobHandler
        {
            public string JobType { get { return SlowSaleJob; } }
            public SystemOrder System { get { return SystemOrder.Agriculture; } }

            public void OnDue(Simulation sim, Job job)
            {
                Parcel parcel = sim.State.Land.Parcels[(int)job.TargetId];
                string parcelId = sim.Config.Game.Map.Parcels[parcel.Id].Id;
                long price = parcel.SlowSalePrice;
                parcel.SlowSaleEnds = 0; parcel.SlowSalePrice = 0; parcel.SlowSaleJobId = 0;
                sim.CompleteJob(job);
                Commands.RejectReason r = CanSell(sim, parcel);
                if (r == Commands.RejectReason.None && price < Finance.CreditSystem.RequiredOnSale(sim, parcel.Id)) r = Commands.RejectReason.LoanSecured;
                if (r != Commands.RejectReason.None) { sim.Emit(new SaleFailed(sim.State.Clock.SimTime, parcelId, r.ToString())); return; }
                Sell(sim, parcel, price);
            }
        }

        /// <summary>Marks a parcel unowned and removes its slots (they are empty: spec 002 §3.5).</summary>
        internal static void Release(Simulation sim, Parcel parcel)
        {
            LandState land = sim.State.Land;
            parcel.Owned = false;
            parcel.Lease = 0; // a seized acre's lease goes with it
            parcel.Zone = 0; // and its zone: whoever buys it next decides again (spec 024 §3.3)
            if (parcel.SlowSaleJobId != 0) sim.CancelJob(parcel.SlowSaleJobId); // and a slow sale that was waiting
            parcel.SlowSaleEnds = 0; parcel.SlowSalePrice = 0; parcel.SlowSaleJobId = 0;
            parcel.CostBasis = 0;
            parcel.AcquiredAt = 0;
            land.Slots.RemoveAll(slot => land.Tiles[slot.TileId].ParcelId == parcel.Id);
        }

        /// <summary>Owned land of your farm's holding. An estate plot is the district's, away from the farm: it is never stranded and opens no land beside it (spec 036 §3.5).</summary>
        private static bool Holding(Simulation sim, int parcelId)
        {
            return sim.State.Land.Parcels[parcelId].Owned && !sim.Config.Game.Map.Parcels[parcelId].Estate;
        }

        /// <summary>True if a tile of the parcel shares an edge with an owned tile.</summary>
        internal static bool IsAdjacentToOwned(Simulation sim, int parcelId)
        {
            LandState land = sim.State.Land;
            foreach (int tile in sim.Config.Game.Map.Parcels[parcelId].Tiles)
                foreach (int n in Neighbours(sim.Config.Game.Map, tile))
                    if (Holding(sim, land.Tiles[n].ParcelId)) return true;
            return false;
        }

        /// <summary>A tile whose only buildings are houses sold to families (spec 038 §3.5): theirs, not yours, so they do not keep the parcel from being sold, leased or seized.</summary>
        internal static bool SoldOnly(Simulation sim, int tileId)
        {
            bool any = false;
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (b.TileId != tileId) continue;
                if (!b.Builders) return false;
                any = true;
            }
            return any && !sim.State.Citizens.Constructions.Exists(c => c.TileId == tileId);
        }

        /// <summary>A crop on any tile, a tree in any slot, or a building on the parcel (not irrigation, which is sold with it).</summary>
        internal static bool InUse(Simulation sim, int parcelId)
        {
            LandState land = sim.State.Land;
            foreach (Tile t in land.Tiles)
                if (t.ParcelId == parcelId && t.Occupied && !SoldOnly(sim, t.Id)) return true;
            foreach (TreeSlot slot in land.Slots)
                if (slot.TreeId != 0 && land.Tiles[slot.TileId].ParcelId == parcelId) return true;
            foreach (Building b in land.Buildings)
                if (b.TileId >= 0 && !b.Builders && land.Tiles[b.TileId].ParcelId == parcelId && !IrrigationRules.IsIrrigation(sim, b)) return true; // the godown in town has no tile (ADR 0087); channels, drip and a borewell go with the land
            return false;
        }

        /// <summary>
        /// True if, without this parcel, some other owned tile would no longer connect to the inherited land
        /// through owned tiles (a flood fill over edges).
        /// </summary>
        internal static bool WouldStrand(Simulation sim, int parcelId)
        {
            GameDefs defs = sim.Config.Game;
            LandState land = sim.State.Land;
            var reached = new bool[land.Tiles.Count];
            var queue = new System.Collections.Generic.Queue<int>();
            foreach (int p in defs.Start.InheritedParcels)
                foreach (int t in defs.Map.Parcels[p].Tiles) { reached[t] = true; queue.Enqueue(t); }
            while (queue.Count > 0)
                foreach (int n in Neighbours(defs.Map, queue.Dequeue()))
                {
                    int p = land.Tiles[n].ParcelId;
                    if (reached[n] || p == parcelId || !Holding(sim, p)) continue;
                    reached[n] = true;
                    queue.Enqueue(n);
                }
            foreach (Tile t in land.Tiles)
                if (t.ParcelId != parcelId && Holding(sim, t.ParcelId) && !reached[t.Id]) return true;
            return false;
        }

        /// <summary>The 4 edge neighbours of a tile that are on the map, in a fixed order.</summary>
        internal static System.Collections.Generic.IEnumerable<int> Neighbours(MapDef map, int tile)
        {
            int x = map.X(tile), y = map.Y(tile), n;
            if ((n = map.TileAt(x, y - 1)) >= 0) yield return n;
            if ((n = map.TileAt(x - 1, y)) >= 0) yield return n;
            if ((n = map.TileAt(x + 1, y)) >= 0) yield return n;
            if ((n = map.TileAt(x, y + 1)) >= 0) yield return n;
        }

        private static void AddSlot(LandState land, SlotKind kind, int tileId)
        {
            land.Slots.Add(new TreeSlot { Id = land.NextSlotId++, Kind = kind, TileId = tileId });
        }

        public void OnPass(Simulation sim, ItemClass pass)
        {
            LandState land = sim.State.Land;
            long t = sim.State.Clock.SimTime;
            switch (pass)
            {
                case ItemClass.Hourly:
                    Fixed[] floors = IrrigationRules.Floors(sim); // once an hour: the pumped, canal and drip floors (spec 013 §3.1)
                    bool[] locked = LandRules.LockedParcels(sim);
                    Fixed[] drying = DryingFactors(sim); // once an hour, not once a tile: what is growing on each acre
                    foreach (Tile tile in land.Tiles) if (locked == null || !locked[tile.ParcelId]) UpdateMoisture(sim, tile, land.HourWeather, floors[tile.Id], drying);
                    land.HourWeather = sim.State.Weather.WeatherOf(Calendar.SpellAt(t, sim.Clock));
                    break;
                case ItemClass.Daily:
                    bool[] lockedDaily = LandRules.LockedParcels(sim);
                    foreach (Tile tile in land.Tiles) if (lockedDaily == null || !lockedDaily[tile.ParcelId]) RecoverFallow(sim, tile, t);
                    break;
                case ItemClass.Seasonal:
                    foreach (Tile tile in land.Tiles)
                    {
                        Fixed change = Fixed.Zero;
                        foreach (Fixed f in tile.Changes) change += f;
                        if ((change < Fixed.Zero || tile.DrySeconds > 0) && LandRules.Tillable(tile.Terrain) && land.Parcels[tile.ParcelId].Owned)
                            sim.Emit(new FieldSeasonClosed(t, tile.Id, change, tile.Fertility, tile.DrySeconds / 3600));
                        System.Array.Clear(tile.Changes, 0, Tile.ReasonCount);
                        tile.DrySeconds = 0;
                    }
                    break;
            }
        }

        internal static bool IsWellTile(GameDefs defs, int tileId)
        {
            foreach (int t in defs.Land.WellTiles)
                if (t == tileId) return true;
            return false;
        }

        internal static void UpdateMoisture(Simulation sim, Tile tile, int weather)
        {
            UpdateMoisture(sim, tile, weather, IrrigationRules.Floors(sim)[tile.Id]);
        }

        /// <summary>
        /// One hour of moisture change on a tile under the given weather (spec 002 §3.2). Irrigation holds the tile at its floor with
        /// no labour (spec 013 §3.1); then the well keeps the well acres above its own, lower floor with the founder's buckets.
        /// </summary>
        internal static void UpdateMoisture(Simulation sim, Tile tile, int weather, Fixed irrigated, Fixed[] drying = null)
        {
            GameDefs defs = sim.Config.Game;
            SoilDef soil = defs.Soils[tile.Soil];
            DrainageDef drainage = defs.Drainages[tile.Drainage];
            Fixed d = defs.Land.MoistureByWeather[weather];
            Fixed m = tile.Moisture;
            if (d > Fixed.Zero) m += d * soil.GainFactor;
            else if (d < Fixed.Zero) m += d * soil.LossFactor * (drying != null ? drying[tile.Id] : DryingFactor(sim, tile.Id)) * DrySoilFactor(defs.Land, m);
            m = Clamp(m);
            if (m > drainage.DrainAbove) m -= (m - drainage.DrainAbove) * drainage.DrainRatePerHour;
            if (m < irrigated) m = irrigated;
            // The well acres only (ADR 0032); the lift is the founder's bucket-carrying, charged by spec 003.
            tile.WellLift = Fixed.Zero;
            if (m < defs.Land.WellMoistureFloor && IsWellTile(defs, tile.Id))
            {
                tile.WellLift = defs.Land.WellMoistureFloor - m;
                m = defs.Land.WellMoistureFloor;
            }
            tile.Moisture = m;
        }

        /// <summary>
        /// How much of the weather's drying dry soil still loses (spec 002 §3.2, ADR 0085): 1 at or above
        /// <see cref="LandDef.DryingSlowsBelow"/>, else m ÷ dryingSlowsBelow, so a field at 25 dries half as fast and one at 10 a fifth
        /// (real evaporation falls with the water left in the soil). 1 when the rule is off (0).
        /// </summary>
        public static Fixed DrySoilFactor(LandDef land, Fixed m)
        {
            Fixed below = land.DryingSlowsBelow;
            if (below <= Fixed.Zero || m >= below) return Fixed.One;
            return m <= Fixed.Zero ? Fixed.Zero : m / below;
        }

        /// <summary>The drying factor of every acre at once (<see cref="DryingFactor"/> for each tile in one pass over the crops), or null when nothing is growing (then every acre is 1).</summary>
        private static Fixed[] DryingFactors(Simulation sim)
        {
            if (sim.State.Farm == null) return null;
            Fixed[] factors = null;
            bool[] set = null;
            foreach (Farm.Crop c in sim.State.Farm.Crops)
            {
                if (c.State != Farm.CropState.Growing) continue;
                if (factors == null)
                {
                    factors = new Fixed[sim.State.Land.Tiles.Count];
                    for (int i = 0; i < factors.Length; i++) factors[i] = Fixed.One;
                    set = new bool[factors.Length];
                }
                if (set[c.TileId]) continue; // the first crop on a tile counts, as in DryingFactor
                set[c.TileId] = true;
                factors[c.TileId] = sim.Config.Game.Farm.Fertilisers[c.Fertiliser].DryingFactor;
            }
            return factors;
        }

        /// <summary>The drying factor of the fertiliser under a crop growing on the tile, else 1 (ADR 0051: compost holds water).</summary>
        public static Fixed DryingFactor(Simulation sim, int tileId)
        {
            if (sim.State.Farm == null) return Fixed.One;
            foreach (Farm.Crop c in sim.State.Farm.Crops)
                if (c.TileId == tileId && c.State == Farm.CropState.Growing) return sim.Config.Game.Farm.Fertilisers[c.Fertiliser].DryingFactor;
            return Fixed.One;
        }

        /// <summary>
        /// An owned farm tile with no crop for the whole previous day gains fallowRecoveryPerSeason ÷ daysPerSeason,
        /// up to its soil's cap (spec 002 §3.3). Unowned land is neighbours' farms and keeps its fertility (ADR 0030).
        /// </summary>
        private static void RecoverFallow(Simulation sim, Tile tile, long t)
        {
            if (!LandRules.Tillable(tile.Terrain) || tile.Occupied || tile.VacantSince > t - ClockDef.SecondsPerDay) return;
            if (!sim.State.Land.Parcels[tile.ParcelId].Owned || sim.State.Land.Parcels[tile.ParcelId].Leased) return; // a tenant neither wears the soil out nor builds it up (spec 024 §3.6)
            GameDefs defs = sim.Config.Game;
            Fixed cap = defs.Soils[tile.Soil].FallowCap;
            if (tile.Fertility >= cap) return;
            Fixed gain = defs.Land.FallowRecoveryPerSeason / Fixed.FromInt(sim.Clock.DaysPerSeason);
            Fixed next = tile.Fertility + gain;
            Apply(tile, (next > cap ? cap : next) - tile.Fertility, FertilityReason.Fallow);
        }

        /// <summary>Adds <paramref name="delta"/> to a tile's fertility, clamped to [0, 100], and records the applied change.</summary>
        internal static void AdjustFertility(Simulation sim, int tileId, Fixed delta, FertilityReason reason)
        {
            Tile tile = sim.State.Land.Tiles[tileId];
            Apply(tile, Clamp(tile.Fertility + delta) - tile.Fertility, reason);
        }

        /// <summary>Spec 003 marks a tile occupied when sown and vacant when harvested or cleared.</summary>
        internal static void SetOccupied(Simulation sim, int tileId, bool occupied)
        {
            Tile tile = sim.State.Land.Tiles[tileId];
            if (occupied) tile.VacantSince = -1;
            else if (tile.Occupied) tile.VacantSince = sim.State.Clock.SimTime;
        }

        /// <summary>Spec 003 puts a tree in a slot (a sapling), or empties it with treeId 0.</summary>
        internal static void SetTree(Simulation sim, long slotId, long treeId)
        {
            TreeSlot slot = Slot(sim, slotId);
            slot.TreeId = treeId;
            slot.TreeMature = false;
            slot.Shade = Fixed.Zero;
        }

        /// <summary>Spec 003 marks the slot's tree mature with its shade; from then on it shades a field-edge tile.</summary>
        internal static void SetTreeMature(Simulation sim, long slotId, Fixed shade)
        {
            TreeSlot slot = Slot(sim, slotId);
            if (slot.TreeId == 0) throw new System.InvalidOperationException("Slot " + slotId + " is empty.");
            slot.TreeMature = true;
            slot.Shade = shade;
        }

        private static TreeSlot Slot(Simulation sim, long slotId)
        {
            TreeSlot slot = sim.State.Land.Slots.Find(x => x.Id == slotId);
            if (slot == null) throw new System.ArgumentException("No slot " + slotId + ".", nameof(slotId));
            return slot;
        }

        private static void Apply(Tile tile, Fixed applied, FertilityReason reason)
        {
            tile.Fertility += applied;
            tile.Changes[(int)reason] += applied;
        }

        private static readonly Fixed Hundred = Fixed.FromInt(100);

        private static Fixed Clamp(Fixed v) { return v < Fixed.Zero ? Fixed.Zero : v > Hundred ? Hundred : v; }


    }
}
