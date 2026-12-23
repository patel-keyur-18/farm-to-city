using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Livestock;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.Core.Commands
{
    /// <summary>
    /// Builds the cattle shed (spec 012 §3.3): from the Hamlet, on the cattle acre; then a second on an empty field you own
    /// (<see cref="TileId"/>, ADR 0088), which stops being farmed. Capitalised to 1600, ready in its build hours.
    /// </summary>
    public sealed class BuildShed : TimedCommand
    {
        /// <summary>The second shed's field, or −1 for the shed on the cattle acre.</summary>
        public int TileId { get; }

        public BuildShed(long at, int tileId = -1) : base(at) { TileId = tileId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            LivestockState s = sim.State.Livestock;
            if (s == null) return CommandResult.Reject(RejectReason.UnknownTile);
            if (!LivestockRules.Unlocked(sim)) return CommandResult.Reject(RejectReason.EraLocked);
            if (TileId < 0 && (s.ShedReadyAt > 0 || LivestockRules.Shed(sim) != null)) return CommandResult.Reject(RejectReason.AlreadyBuilt);
            if (TileId >= 0)
            {
                RejectReason place = LivestockRules.PlaceSecond(sim, TileId);
                if (place != RejectReason.None) return CommandResult.Reject(place);
            }
            BuildingDef def = sim.Config.Game.Buildings[LivestockRules.Defs(sim).Shed];
            long cost = MarketRules.Indexed(sim, def.Value);
            if (!sim.State.Ledger.CanAfford(cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);

            long t = sim.State.Clock.SimTime;
            s.ShedCost = cost;
            s.ShedTile = TileId;
            s.ShedReadyAt = t + def.BuildHours * 3600L;
            sim.State.Ledger.Post(t, sim.Period, "ledger.buildShed", "shed", new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));
            sim.ScheduleJob(LivestockSystem.ShedJob, 0, s.ShedReadyAt);
            if (TileId >= 0)
            {
                Land.LandSystem.SetOccupied(sim, TileId, true); // a cattle acre now, never farmed (ADR 0088)
                sim.State.People.Orders.RemoveAll(o => o.Kind == People.OrderTargetKind.Field && o.Target == TileId);
            }
            sim.Emit(new ShedStarted(t, cost, s.ShedReadyAt));
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// Buys a buffalo or a cow at the village cattle fair (spec 012 §3.4): price × PriceIndex, capitalised to 1750. She walks into a
    /// free stall just calved, vaccinated for this season, healthy and fed for today. A bank loan can fund her (§3.12, US-202).
    /// </summary>
    public sealed class BuyAnimal : TimedCommand
    {
        public string KindId { get; }
        public Financing Financing { get; }

        public BuyAnimal(long at, string kindId, Financing financing = null) : base(at)
        {
            KindId = kindId;
            Financing = financing;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            LivestockState s = sim.State.Livestock;
            if (s == null) return CommandResult.Reject(RejectReason.UnknownAnimal);
            int kind = LivestockRules.Defs(sim).IndexOfAnimal(KindId);
            if (kind < 0) return CommandResult.Reject(RejectReason.UnknownAnimal);
            if (LivestockRules.Defs(sim).Animals[kind].Draught) return CommandResult.Reject(RejectReason.PartOfMachine); // bullocks come with the ox plough
            if (LivestockRules.Shed(sim) == null) return CommandResult.Reject(RejectReason.NoShed);
            int shed = LivestockRules.PlaceFor(sim);
            if (shed < 0) return CommandResult.Reject(RejectReason.ShedFull);
            long cost = MarketRules.Indexed(sim, LivestockRules.Defs(sim).Animals[kind].Price);
            int lender = -1;
            long loan = 0;
            if (Financing != null)
            {
                // The dairy loan (§3.12): no more than her price; the bank counts her at livestockLtv (as a land loan counts its parcel, ADR 0028).
                if (Financing.Amount > cost) return CommandResult.Reject(RejectReason.InvalidAmount);
                RejectReason r = CreditRules.Check(sim, Financing.LenderId, Financing.Amount, Financing.TermSeasons, 0, out lender, cost);
                if (r != RejectReason.None) return CommandResult.Reject(r);
                loan = Financing.Amount;
            }
            if (!sim.State.Ledger.CanAfford(cost - loan)) return CommandResult.Reject(RejectReason.InsufficientFunds);

            long t = sim.State.Clock.SimTime;
            long loanId = Financing == null ? 0 : CreditSystem.Create(sim, lender, loan, Financing.TermSeasons).Id;
            FarmSystem.Accrue(sim); // her labour joins the Care demand from now (§3.9)
            var a = new Animal
            {
                Id = s.NextAnimalId++, Kind = kind, Name = PickName(sim, s.NextAnimalId - 1, kind), BoughtAt = t, Cost = cost, Stage = AnimalStage.Milking,
                VaccinatedPeriod = sim.Period, Since = t, LoanId = loanId, Shed = shed,
            };
            sim.State.Ledger.Post(t, sim.Period, "ledger.buyAnimal", "animal:" + a.Id, new Posting(Account.Livestock, cost), new Posting(Account.Cash, -cost));
            s.Animals.Add(a);
            FarmSystem.Refresh(sim);
            sim.Emit(new AnimalBought(t, a.Id, KindId, a.Name, cost));
            LivestockSystem.LowCheck(sim); // a first animal never arrives to an empty feed room unnoticed (§3.7)
            return CommandResult.Ok;
        }

        /// <summary>A seeded name (stream Livestock, counter = animal id), the next one along if it's already in the shed; a bullock from its own list.</summary>
        internal static string PickName(Simulation sim, long id, int kind)
        {
            IReadOnlyList<string> names = LivestockRules.Defs(sim).Animals[kind].Names ?? LivestockRules.Defs(sim).Livestock.Names;
            int i = (int)Rng.Below(Rng.Next(sim.State.Seed, RngStream.Livestock, 0, (ulong)id), (ulong)names.Count);
            for (int k = 0; k < names.Count; k++)
            {
                string n = names[(i + k) % names.Count];
                if (!sim.State.Livestock.Animals.Exists(a => a.Name == n)) return n;
            }
            return names[i];
        }
    }

    /// <summary>
    /// Sells an animal at the fair (spec 012 §3.4): price × index × sellShare × health; Dr Cash, Cr 1750 at cost, the difference to
    /// 4800 or 5600. Her milk since the morning goes to the co-op first.
    /// </summary>
    public sealed class SellAnimal : TimedCommand
    {
        public long AnimalId { get; }

        public SellAnimal(long at, long animalId) : base(at) { AnimalId = animalId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Animal a = LivestockRules.Find(sim, AnimalId);
            if (a == null) return CommandResult.Reject(RejectReason.UnknownAnimal);
            if (LivestockRules.Defs(sim).Animals[a.Kind].Draught) return CommandResult.Reject(RejectReason.PartOfMachine); // sold with the plough
            long t = sim.State.Clock.SimTime;
            long proceeds = LivestockRules.SellPrice(sim, a);
            // Selling collateral repays the bank first (ADR 0038): what the rest of the herd and the land can't support.
            long required = CreditSystem.RequiredOnSale(sim, -1, a.Id);
            if (proceeds < required) return CommandResult.Reject(RejectReason.LoanSecured);
            LivestockSystem.Collect(sim, new List<Animal> { a }, false);
            var postings = new List<Posting> { new Posting(Account.Cash, proceeds), new Posting(Account.Livestock, -a.Cost) };
            long diff = proceeds - a.Cost;
            if (diff > 0) postings.Add(new Posting(Account.GainOnAssetSales, -diff));
            if (diff < 0) postings.Add(new Posting(Account.LossOnAssetSales, -diff));
            sim.State.Ledger.Post(t, sim.Period, "ledger.sellAnimal", "animal:" + a.Id, postings.ToArray());
            if (required > 0) CreditSystem.RepaySecured(sim, required);
            FarmSystem.Accrue(sim);
            sim.State.Livestock.Animals.Remove(a);
            FarmSystem.Refresh(sim);
            sim.Emit(new AnimalSold(t, a.Id, a.Name, proceeds));
            return CommandResult.Ok;
        }
    }
}

namespace Sim.Core.Commands
{
    /// <summary>Builds the silage pit beside the shed (US-255, ADR 0136): once, the first shed standing; paid at once, capitalised to Buildings.</summary>
    public sealed class BuildSilagePit : TimedCommand
    {
        public BuildSilagePit(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            LivestockState s = sim.State.Livestock;
            if (s == null || LivestockRules.Shed(sim) == null) return CommandResult.Reject(RejectReason.NoShed);
            if (s.SilagePit) return CommandResult.Reject(RejectReason.AlreadyBuilt);
            long cost = MarketRules.Indexed(sim, LivestockRules.Defs(sim).Livestock.SilagePitCost);
            if (!sim.State.Ledger.CanAfford(cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            long t = sim.State.Clock.SimTime;
            sim.State.Ledger.Post(t, sim.Period, "ledger.silagePit", "shed", new Posting(Account.Buildings, cost), new Posting(Account.Cash, -cost));
            s.SilagePit = true;
            sim.Emit(new SilagePitBuilt(t, cost));
            return CommandResult.Ok;
        }
    }

    /// <summary>Buys the chaff cutter (US-255, ADR 0136): once, the first shed standing; paid at once, capitalised to Equipment.</summary>
    public sealed class BuyChaffCutter : TimedCommand
    {
        public BuyChaffCutter(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            LivestockState s = sim.State.Livestock;
            if (s == null || LivestockRules.Shed(sim) == null) return CommandResult.Reject(RejectReason.NoShed);
            if (s.ChaffCutter) return CommandResult.Reject(RejectReason.AlreadyBuilt);
            long cost = MarketRules.Indexed(sim, LivestockRules.Defs(sim).Livestock.ChaffCutterCost);
            if (!sim.State.Ledger.CanAfford(cost)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            long t = sim.State.Clock.SimTime;
            sim.State.Ledger.Post(t, sim.Period, "ledger.chaffCutter", "shed", new Posting(Account.Equipment, cost), new Posting(Account.Cash, -cost));
            s.ChaffCutter = true;
            sim.Emit(new ChaffCutterBought(t, cost));
            return CommandResult.Ok;
        }
    }

    /// <summary>Keep heifer calves instead of selling every calf at the fair, or not (spec 025 §3.8, ADR 0135; off by default).</summary>
    public sealed class SetKeepHeifers : TimedCommand
    {
        public bool On { get; }

        public SetKeepHeifers(long at, bool on) : base(at) { On = on; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.State.Livestock == null || LivestockRules.Shed(sim) == null) return CommandResult.Reject(RejectReason.NoShed);
            sim.State.Livestock.KeepHeifers = On;
            return CommandResult.Ok;
        }
    }

    /// <summary>Sell loose milk door to door each morning, or not (spec 037 §3.6; off by default).</summary>
    public sealed class SetMilkRound : TimedCommand
    {
        public bool On { get; }

        public SetMilkRound(long at, bool on) : base(at) { On = on; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.State.Livestock == null || LivestockRules.Shed(sim) == null) return CommandResult.Reject(RejectReason.NoShed);
            sim.State.Livestock.MilkRound = On;
            if (!On)
            {
                sim.State.Livestock.RoundHours = Maths.Fixed.Zero; // nobody walks it from now
                Farm.FarmSystem.Refresh(sim);
            }
            return CommandResult.Ok;
        }
    }

    /// <summary>Buy the green fodder shortfall from neighbours every morning, or not (spec 012 §3.7; on by default).</summary>
    public sealed class SetBuyGreenFodder : TimedCommand
    {
        public bool On { get; }

        public SetBuyGreenFodder(long at, bool on) : base(at) { On = on; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (sim.State.Livestock == null) return CommandResult.Reject(RejectReason.NoShed);
            sim.State.Livestock.BuyGreenFodder = On;
            return CommandResult.Ok;
        }
    }
}
