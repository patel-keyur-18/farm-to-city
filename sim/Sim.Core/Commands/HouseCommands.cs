using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.People;

namespace Sim.Core.Commands
{
    /// <summary>
    /// Builds a family house (spec 014 §3.4, §3.13): paid upfront and capitalised, ready in <c>buildHours</c>. The acre stops being
    /// farmed while a house stands or is being built (a hand's order on it ends).
    /// </summary>
    public sealed class BuildFamilyHouse : TimedCommand
    {
        public int TileId { get; }

        /// <summary>A home loan from the bank toward it (spec 014 §3.4, ADR 0071), or null to pay in cash.</summary>
        public Financing Financing { get; }

        /// <summary>Pucca built new, from the Township, and how it will be let (spec 037 §3.4); a kutcha house is one family's.</summary>
        public bool Pucca { get; }
        public HouseLayout Layout { get; }

        public BuildFamilyHouse(long at, int tileId, Financing financing = null, bool pucca = false, HouseLayout layout = HouseLayout.Flats) : base(at)
        {
            TileId = tileId;
            Financing = financing;
            Pucca = pucca;
            Layout = pucca ? layout : HouseLayout.OneFamily;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            return Layout == HouseLayout.BigBuilding ? CommandResult.Reject(RejectReason.NotOffered) : Run(sim, TileId, Financing, Pucca, Layout, false); // a big building has its own command
        }

        /// <summary>Whether a build can be paid: a home loan of no more than it costs (the bank counts it at houseLtv, as the dairy loan counts an animal), the rest in cash.</summary>
        internal static RejectReason Finance(Simulation sim, Financing financing, long cost, out int lender)
        {
            lender = -1;
            if (financing != null)
            {
                if (financing.Amount > cost) return RejectReason.InvalidAmount;
                RejectReason r = CreditRules.Check(sim, financing.LenderId, financing.Amount, financing.TermSeasons, 0, out lender, 0, cost);
                if (r != RejectReason.None) return r;
            }
            return sim.State.Ledger.CanAfford(cost - (financing?.Amount ?? 0)) ? RejectReason.None : RejectReason.InsufficientFunds;
        }

        /// <summary>The build itself; <paramref name="forSale"/> (spec 038 §3.5) makes it a house built to sell: the same cost and the same work, kept for a waiting family at the close.</summary>
        internal static CommandResult Run(Simulation sim, int TileId, Financing Financing, bool Pucca, HouseLayout Layout, bool forSale)
        {
            bool shopHouse = Pucca && Layout == HouseLayout.ShopHouse;
            RejectReason place = HouseRules.Place(sim, TileId, shopHouse);
            if (place != RejectReason.None) return CommandResult.Reject(place);
            if (shopHouse && !Town.ShopHouseRules.RoadFront(sim, TileId)) return CommandResult.Reject(RejectReason.NotRoadFront);
            Definitions.BuildingDef def = sim.Config.Game.Buildings[sim.Config.Game.Population.House];
            if (Pucca)
            {
                Town.UpgradeWhy why = Town.UpgradeRules.CanBuildNew(sim, TileId);
                if (why == Town.UpgradeWhy.Closed) return CommandResult.Reject(RejectReason.NoTownship);
                if (why != Town.UpgradeWhy.Offered) return CommandResult.Reject(RejectReason.NotOffered);
            }
            bool made = Town.ConstructionRules.On(sim); // from the Township a house takes materials and masons (spec 025 §3.2)
            string kind = Layout == HouseLayout.BigBuilding ? Definitions.UpgradeDef.Big : Pucca ? Definitions.UpgradeDef.New : "family_house";
            Town.BuildQuote quote = made ? Town.ConstructionRules.Quote(sim, kind, Town.BuildProject.Yours, 1) : null;
            long cost = made ? quote.Total : MarketRules.Indexed(sim, def.Value);
            RejectReason pay = Finance(sim, Financing, cost, out int lender);
            if (pay != RejectReason.None) return CommandResult.Reject(pay);
            if (Financing != null) CreditSystem.Create(sim, lender, Financing.Amount, Financing.TermSeasons);

            long t = sim.State.Clock.SimTime;
            CitizensState s = sim.State.Citizens;
            var c = new Construction { Id = s.NextConstructionId++, TileId = TileId, Cost = cost, ReadyAt = made ? 0 : t + def.BuildHours * 3600L, Pucca = Pucca, Layout = Layout };
            sim.State.Ledger.Post(t, sim.Period, "ledger.buildHouse", "house:" + c.Id, new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));
            s.Constructions.Add(c);
            if (!made) c.JobId = sim.ScheduleJob(HouseRules.Job, c.Id, c.ReadyAt).Id;
            if (sim.State.Land.Tiles[TileId].Terrain == Definitions.Terrain.Farm)
            {
                LandSystem.SetOccupied(sim, TileId, true);
                sim.State.People.Orders.RemoveAll(o => o.Kind == OrderTargetKind.Field && o.Target == TileId);
            }
            sim.Emit(new FamilyHouseStarted(t, c.Id, TileId, cost, c.ReadyAt));
            if (made) { Town.BuildProject built = Town.ConstructionRules.Start(sim, kind, Town.BuildProject.Yours, TileId, 1, -1, quote, cost, c.Id, Layout); built.ForSale = forSale; }
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// Builds a house to sell (spec 038 §3.5, US-305): your construction firm builds a family house on a residential acre of yours (never the inherited land); at a close, before the builders
    /// act, a family waiting for a home buys it with its half acre. Paid in cash, as any build; it waits, your money tied in it, until a family comes or you <see cref="LetToSell"/> let it.
    /// </summary>
    public sealed class BuildToSell : TimedCommand
    {
        public int TileId { get; }
        public bool Pucca { get; }

        public BuildToSell(long at, int tileId, bool pucca = false) : base(at) { TileId = tileId; Pucca = pucca; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = Town.BuildToSellRules.Check(sim, TileId);
            if (r != RejectReason.None) return CommandResult.Reject(r);
            return BuildFamilyHouse.Run(sim, TileId, null, Pucca, HouseLayout.OneFamily, true);
        }
    }

    /// <summary>Lets a house built to sell instead (spec 038 §3.5): it is your rental from now on, a house like any other of yours.</summary>
    public sealed class LetToSell : TimedCommand
    {
        public long BuildingId { get; }

        public LetToSell(long at, long buildingId) : base(at) { BuildingId = buildingId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Building b = sim.State.Land?.FindBuilding(BuildingId);
            if (b == null || !b.ForSale) return CommandResult.Reject(RejectReason.UnknownBuilding);
            b.ForSale = false;
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// Makes a kutcha family house pucca (spec 024 §3.7, US-152): paid in full at the start (materials and masons, as a new house is), the family
    /// stays, and the house is pucca when the build is done. Rejected when it is not offered.
    /// </summary>
    public sealed class UpgradeHouse : TimedCommand
    {
        public long BuildingId { get; }

        /// <summary>How the pucca house will be let (spec 037 §3.1): four flats unless one family is asked for.</summary>
        public HouseLayout Layout { get; }

        public UpgradeHouse(long at, long buildingId, HouseLayout layout = HouseLayout.Flats) : base(at) { BuildingId = buildingId; Layout = layout; }

        protected override CommandResult ApplyAt(Simulation sim) { return Town.UpgradeRules.Order(sim, BuildingId, Layout); }
    }

    /// <summary>
    /// Puts one big building of 16 flats on an acre (spec 047 §3.3, ADR 0349) in place of its two houses, its one house, or on it empty: paid in full at the
    /// start, or partly by a home loan. The families there move out while it goes up.
    /// </summary>
    public sealed class PutUpBigBuilding : TimedCommand
    {
        public int TileId { get; }
        public Financing Financing { get; }

        public PutUpBigBuilding(long at, int tileId, Financing financing = null) : base(at) { TileId = tileId; Financing = financing; }

        protected override CommandResult ApplyAt(Simulation sim) { return Town.BigBuildingRules.Order(sim, TileId, Financing); }
    }

    /// <summary>A hand's answer to a free family house (spec 014 §3.13): yes brings his family, not now lets strangers come.</summary>
    public sealed class AnswerFamilyRequest : TimedCommand
    {
        public long HandId { get; }
        public bool Yes { get; }

        public AnswerFamilyRequest(long at, long handId, bool yes) : base(at)
        {
            HandId = handId;
            Yes = yes;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return MigrationRules.Answer(sim, HandId, Yes); }
    }

    /// <summary>
    /// The answer to a lease's renewal (US-240, spec 014 §3.14): asked in the lease's last season, applied at the close that ends it.
    /// With no answer the market rise applies.
    /// </summary>
    public sealed class RenewLease : TimedCommand
    {
        public long HouseholdId { get; }
        public LeaseChoice Choice { get; }

        public RenewLease(long at, long householdId, LeaseChoice choice) : base(at)
        {
            HouseholdId = householdId;
            Choice = choice;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return LeaseRules.Answer(sim, HouseholdId, Choice); }
    }

    /// <summary>Divides a one-family pucca house into four flats, or joins flats into one house (spec 037 §3.3): a small build.</summary>
    public sealed class SetHouseLayout : TimedCommand
    {
        public long BuildingId { get; }
        public HouseLayout Layout { get; }

        public SetHouseLayout(long at, long buildingId, HouseLayout layout) : base(at)
        {
            BuildingId = buildingId;
            Layout = layout;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return Town.FlatRules.SetLayout(sim, BuildingId, Layout); }
    }
}
