using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Scheduling;

namespace Sim.Core.People
{
    /// <summary>Why a household left the town (spec 014 §3.10, §3.13).</summary>
    public enum LeaveReason
    {
        LandTaken = 0,
        Unhappy = 1,
        RentBehind = 2,

        /// <summary>An elder living alone, behind on rent, gone to live with family (§3.13).</summary>
        ToFamily = 3,
    }

    /// <summary>The family house (spec 014 §3.4, §3.13): where it may stand, building it, rent, and the land being taken.</summary>
    public static class HouseRules
    {
        public const string Job = "house.build";

        public static bool IsHouse(Simulation sim, Building b) { return sim.Config.Game.Population != null && b.Def == sim.Config.Game.Population.House; }

        /// <summary>Family houses on a tile, standing or being built; one big building, standing or going up, fills the acre (spec 047 §3.3).</summary>
        public static int HousesOn(Simulation sim, int tileId)
        {
            int n = 0;
            if (sim.State.Citizens == null) return 0;
            foreach (Building b in sim.State.Land.Buildings) if (IsHouse(sim, b) && b.TileId == tileId) n += b.Layout == HouseLayout.BigBuilding ? sim.Config.Game.Population.HousesPerAcre : 1;
            foreach (Construction c in sim.State.Citizens.Constructions) if (c.TileId == tileId) n += c.Layout == HouseLayout.BigBuilding ? sim.Config.Game.Population.HousesPerAcre : 1;
            return n > 0 && Town.BigBuildingRules.Underway(sim, tileId) != null ? sim.Config.Game.Population.HousesPerAcre : n;
        }

        /// <summary>The era from which houses may be built (§3.13): the Hamlet.</summary>
        public static bool Unlocked(Simulation sim)
        {
            var onboarding = sim.Config.Game.Onboarding;
            if (sim.State.Era == null || onboarding == null) return true;
            for (int i = 0; i < onboarding.Eras.Count; i++)
                if (onboarding.Eras[i].Id == sim.Config.Game.Population.HouseUnlockEra) return sim.State.Era.Current >= i;
            return false;
        }

        /// <summary>
        /// Whether a family house may go on this tile (§3.4, §3.13): from the Hamlet, on an owned farm acre with nothing growing and fewer
        /// than <c>perAcre</c> houses, or on a free place in the labour quarters.
        /// </summary>
        public static RejectReason Place(Simulation sim, int tileId, bool shopHouse = false)
        {
            RejectReason r = Ground(sim, tileId, shopHouse);
            if (r != RejectReason.None) return r;
            if (sim.State.Land.Tiles[tileId].Terrain == Terrain.Quarters)
                return PeopleRules.HutsOn(sim, tileId) + HousesOn(sim, tileId) >= sim.Config.Game.People.HutPlacesPerAcre ? RejectReason.NoRoom : RejectReason.None;
            return HousesOn(sim, tileId) >= sim.Config.Game.Population.HousesPerAcre ? RejectReason.NoRoom : RejectReason.None;
        }

        /// <summary>Whether homes may stand on this land at all, whatever stands there now.</summary>
        internal static RejectReason Ground(Simulation sim, int tileId, bool shopHouse)
        {
            if (sim.State.Citizens == null || tileId < 0 || tileId >= sim.State.Land.Tiles.Count) return RejectReason.UnknownTile;
            if (!Unlocked(sim)) return RejectReason.EraLocked;
            Tile tile = sim.State.Land.Tiles[tileId];
            if (!sim.State.Land.Parcels[tile.ParcelId].Owned) return RejectReason.NotOwned;
            if (sim.State.Land.Parcels[tile.ParcelId].Locked) return sim.State.Land.Parcels[tile.ParcelId].LockReason; // a listed acre is locked (spec 024 §3.4)
            if (tile.Terrain == Terrain.Quarters) return RejectReason.None;
            if (tile.Terrain != Terrain.Farm) return RejectReason.TerrainNotAllowed;
            if (sim.State.Farm.CropOn(tileId) != null || Business.BusinessRules.On(sim, tileId) != null || Livestock.LivestockRules.SecondShedTile(sim) == tileId
                || Farm.OrchardRules.Of(sim, tileId) != null)
                return RejectReason.TileOccupied;
            if (Town.LandUseRules.On(sim))
            {
                int zone = sim.State.Land.Parcels[tile.ParcelId].Zone;
                if (zone != (int)Town.Zone.Residential && !(shopHouse && zone == (int)Town.Zone.Commercial)) return RejectReason.WrongUse; // homes go on residential land, a shop-house on commercial too (spec 036 §3.2, 037 §3.5)
                if (Town.LandUseRules.TouchesIndustry(sim, tileId)) return RejectReason.BufferTouches;
            }
            return RejectReason.None;
        }

        /// <summary>The building is finished (§3.4).</summary>
        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                CitizensState s = sim.State.Citizens;
                Construction c = s.Constructions.Find(x => x.Id == job.TargetId);
                LandState land = sim.State.Land;
                var b = new Building { Id = land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = c.TileId, Cost = c.Cost };
                land.Buildings.Add(b);
                s.Constructions.Remove(c);
                sim.CompleteJob(job);
                sim.Emit(new FamilyHouseBuilt(sim.State.Clock.SimTime, b.Id, c.TileId));
            }
        }

        /// <summary>
        /// Rent at the close (§3.4), for the season that ended: a household in a family house with nobody working as your hand pays
        /// <c>rentPerSeason</c> × index from what its budget set aside, then from savings; short of both it falls a season behind.
        /// </summary>
        internal static void CollectRent(Simulation sim, Household x)
        {
            Town.FlatRules.Charge(sim, x); // a family still away: what this season did not give it (spec 037 §3.3)
            long cut = x.RentCut;
            x.RentCut = 0;
            long rent = System.Math.Max(0, x.Rent - cut);
            if (rent <= 0) return;
            long t = sim.State.Clock.SimTime;
            long setAside = System.Math.Max(0, System.Math.Min(rent, x.Income - x.Food - x.Clothing - x.HealthCare - x.Schooling - Business.BazaarRules.GoodsBudget(sim, x.Income)));
            long fromSavings = rent - setAside;
            if (fromSavings > x.Savings)
            {
                x.RentBehind++;
                if (!HouseholdRules.InBuildersHome(sim, x)) sim.Emit(new RentMissed(t, x.Id, rent, x.RentBehind)); // a builder's tenant is the builder's worry, not your alert
                return;
            }
            x.Savings -= fromSavings;
            x.RentBehind = 0;
            if (HouseholdRules.InBuildersHome(sim, x)) return; // paid to the builder: you receive nothing (spec 024 §3.3)
            sim.State.Ledger.Post(t, sim.Period, "ledger.rent", "household:" + x.Id, new Posting(Account.Cash, rent), new Posting(Account.RentReceived, -rent));
            sim.Emit(new RentPaid(t, x.Id, rent));
        }

        /// <summary>
        /// Foreclosure takes bought land (spec 005; §3.13): a family house on it goes with the land at its book value (one being built at
        /// its cost) toward the debt, and the household living there leaves. Returns the value raised.
        /// </summary>
        internal static long Seize(Simulation sim, int parcelId, long period)
        {
            if (sim.State.Citizens == null) return 0;
            LandState land = sim.State.Land;
            long t = sim.State.Clock.SimTime, raised = 0;
            foreach (Building b in land.Buildings.ToArray())
            {
                if (!IsHouse(sim, b) || land.Tiles[b.TileId].ParcelId != parcelId) continue;
                long book = b.Cost - b.Depreciated;
                sim.State.Ledger.Post(t, period, "ledger.houseSeized", "building:" + b.Id, new Posting(Account.Cash, book),
                    new Posting(Account.AccumulatedDepreciation, b.Depreciated), new Posting(Account.Buildings, -b.Cost));
                raised += book;
                foreach (Household x in sim.State.Citizens.Households.ToArray())
                {
                    if (x.HomeId == b.Id) Evict(sim, x, LeaveReason.LandTaken);
                    else if (x.AwayHomeId == b.Id) { x.AwayHomeId = 0; x.AwayFlat = 0; } // a lodger goes on to relatives
                }
                Town.UpgradeRules.Cancel(sim, b.Id);
                land.Buildings.Remove(b);
                LandSystem.SetOccupied(sim, b.TileId, false);
            }
            foreach (Construction c in sim.State.Citizens.Constructions.ToArray())
            {
                if (land.Tiles[c.TileId].ParcelId != parcelId) continue;
                sim.State.Ledger.Post(t, period, "ledger.houseSeized", "construction:" + c.Id, new Posting(Account.Cash, c.Cost), new Posting(Account.Buildings, -c.Cost));
                raised += c.Cost;
                if (Town.ConstructionRules.On(sim) && sim.State.Township.Projects.Exists(x => x.House == c.Id && !x.Upgrade)) Town.ConstructionRules.Cancel(sim, c.Id);
                else sim.CompleteJob(sim.State.Jobs.Find(c.JobId));
                sim.State.Citizens.Constructions.Remove(c);
                LandSystem.SetOccupied(sim, c.TileId, false);
            }
            return raised;
        }

        /// <summary>A household leaves (§3.10): a hand among them ends his contract (no severance; the season's unused wages come back).</summary>
        internal static void Evict(Simulation sim, Household x, LeaveReason reason)
        {
            int people = x.Members.Count;
            PersonName name = sim.State.Citizens.Citizen(x.Members[0]).Name; // a hand alone in his hut is gone once he leaves
            foreach (long id in new List<long>(x.Members))
            {
                Citizen c = sim.State.Citizens.Citizen(id);
                if (c.Job != CitizenJob.Hand) continue;
                Hand h = sim.State.People.Hand(c.HandId);
                if (h == null) continue;
                if (h.PrepaymentId != 0 && sim.State.Finance.FindPrepayment(h.PrepaymentId) != null) Accrual.Close(sim, h.PrepaymentId);
                PeopleSystem.Leave(sim, h);
                sim.Emit(new HandLeft(sim.State.Clock.SimTime, h.Id));
            }
            sim.Emit(new HouseholdLeft(sim.State.Clock.SimTime, x.Id, people, reason, name));
            if (sim.State.Citizens.Households.Contains(x)) CitizenRules.Leave(sim, x);
        }
    }
}
