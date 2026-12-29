using Sim.Core.Business;
using Sim.Core.Definitions;

using System.Collections.Generic;

namespace Sim.Core.Commands
{
    /// <summary>
    /// Founds a business on an acre you own (spec 016 §3.3): the capital moves from your cash into its books, it buys its building and
    /// equipment, and it opens when built (24 h for the mill), run by you or by a worker you hire on the board (spec 015).
    /// </summary>
    public sealed class FoundBusiness : TimedCommand
    {
        public string TypeId { get; }
        public int TileId { get; }
        public long Capital { get; }
        public bool RunYourself { get; }

        /// <summary>A business loan from the co-op bank (spec 016 §3.8), or null.</summary>
        public Financing Financing { get; }

        /// <summary>A shop's pitch in the village square (spec 017 §3.4, 0-based; <see cref="TileId"/> unused), or −1 for your acre.</summary>
        public int Pitch { get; }

        /// <summary>A crewed business's size (spec 038 §3.3): 0 small, 1 medium, 2 large.</summary>
        public int Size { get; }

        /// <summary>A dairy farm's animal for the sheds it starts with (spec 043 §3.5): a livestock kind, or −1.</summary>
        public int Animal { get; }

        /// <summary>A shop-house of yours to open in (spec 037 §3.5), or 0.</summary>
        public long House { get; }

        public FoundBusiness(long at, string typeId, int tileId, long capital, bool runYourself, Financing financing = null, int pitch = -1, int size = 0, int animal = -1, long house = 0) : base(at)
        {
            House = house;
            Animal = animal;
            Size = size;
            TypeId = typeId;
            TileId = tileId;
            Capital = capital;
            RunYourself = runYourself;
            Financing = financing;
            Pitch = pitch;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return BusinessRules.Found(sim, TypeId, TileId, Capital, RunYourself, Financing, Pitch, Size, Animal, House); }
    }

    /// <summary>A shop's price as a share of the reference (spec 017 §3.1): one of the presets (the reference, 10% below, 10% or 20% above).</summary>
    public sealed class SetShop : TimedCommand
    {
        public long BusinessId { get; }
        public Maths.Fixed PriceFactor { get; }

        /// <summary>1 standard, 2 good (§3.5, US-121).</summary>
        public int Quality { get; }

        public SetShop(long at, long businessId, Maths.Fixed priceFactor, int quality = 1) : base(at)
        {
            BusinessId = businessId;
            PriceFactor = priceFactor;
            Quality = quality;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            BusinessTypeDef t = b == null ? null : BusinessRules.TypeOf(sim, b);
            if (t == null || !t.IsShop && !t.IsHardware) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.BusinessClosed);
            bool preset = false;
            foreach (Maths.Fixed f in t.IsHardware ? t.Hardware.Presets : sim.Config.Game.Shops.PricePresets) if (f == PriceFactor) preset = true;
            if (!preset || Quality < 1 || Quality > (t.IsHardware || Business.BazaarRules.Is(t.Kind) ? 1 : 2)) return CommandResult.Reject(RejectReason.InvalidArgument);
            ShopRules.SetLook(sim, b, PriceFactor, Quality);
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// What a stall puts out a day of a good (spec 017 §5): each morning at 6:00 it takes up to that much, produce from your store, your
    /// products from your businesses; the tea stall's snacks the same way.
    /// </summary>
    public sealed class SetStallGoods : TimedCommand
    {
        public long BusinessId { get; }
        public string Good { get; }
        public long GramsPerDay { get; }

        public SetStallGoods(long at, long businessId, string good, long gramsPerDay) : base(at)
        {
            BusinessId = businessId;
            Good = good;
            GramsPerDay = gramsPerDay;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || !ShopRules.Stocked(BusinessRules.TypeOf(sim, b))) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.BusinessClosed);
            int g = sim.Config.Game.Market.IndexOf(Good);
            if (g < 0) return CommandResult.Reject(RejectReason.UnknownGood);
            if (!BusinessRules.TypeOf(sim, b).Sells(g)) return CommandResult.Reject(RejectReason.NotProduce);
            if (GramsPerDay < 0 || GramsPerDay > 100_000_000) return CommandResult.Reject(RejectReason.InvalidArgument);
            b.PutOut[g] = GramsPerDay;
            return CommandResult.Ok;
        }
    }

    /// <summary>A business's settings (spec 016 §3.4, §3.5): open hours, the fee, your own input a day, buying at the market.</summary>
    public sealed class SetBusiness : TimedCommand
    {
        public long BusinessId { get; }
        public int OpenHour { get; }
        public int CloseHour { get; }
        public Maths.Fixed Fee { get; }
        public long OwnPerDay { get; }
        public bool BuyFromMarket { get; }

        public SetBusiness(long at, long businessId, int openHour, int closeHour, Maths.Fixed fee, long ownPerDay, bool buyFromMarket) : base(at)
        {
            BusinessId = businessId;
            OpenHour = openHour;
            CloseHour = closeHour;
            Fee = fee;
            OwnPerDay = ownPerDay;
            BuyFromMarket = buyFromMarket;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.BusinessClosed);
            var t = BusinessRules.TypeOf(sim, b);
            if (t.IsHotel || t.IsClinic || t.IsMall || t.IsIt || t.IsExport) return CommandResult.Reject(RejectReason.InvalidArgument); // their days are fixed and their fee is a preset (SetFeePreset)
            if (OpenHour < 0 || CloseHour > 24 || OpenHour >= CloseHour || Fee < Maths.Fixed.Zero || Fee > Maths.Fixed.FromInt(100) || OwnPerDay < 0
                || CloseHour - OpenHour > t.CloseHour - t.OpenHour + sim.Config.Game.People.Work.LongDayHours) // a long day at most (spec 015 §3.4)
                return CommandResult.Reject(RejectReason.InvalidArgument);
            b.OpenHour = OpenHour;
            b.CloseHour = CloseHour;
            b.Fee = Fee;
            b.OwnPerDay = OwnPerDay;
            b.BuyFromMarket = BuyFromMarket;
            return CommandResult.Ok;
        }
    }

    /// <summary>Makes a crewed business larger (spec 038 §3.3): you put in the difference, it is built and the posts come; it runs meanwhile.</summary>
    public sealed class EnlargeBusiness : TimedCommand
    {
        public long BusinessId { get; }
        public int Size { get; }

        /// <summary>A dairy farm's animal for the new sheds (spec 043 §3.5), or −1.</summary>
        public int Animal { get; }

        public EnlargeBusiness(long at, long businessId, int size, int animal = -1) : base(at)
        {
            Animal = animal;
            BusinessId = businessId;
            Size = size;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return BusinessRules.Enlarge(sim, BusinessId, Size, Animal); }
    }

    /// <summary>Your truck company's rate for town hauls (spec 039 §3.5, G12): one of the four presets, from today's legs on; the town offers fewer legs at a dearer rate.</summary>
    public sealed class SetTruckRate : TimedCommand
    {
        public int Rate { get; }

        public SetTruckRate(long at, int rate) : base(at) { Rate = rate; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = Business.TruckRules.Of(sim);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (Rate < 0 || Rate >= Business.TruckRules.Def(sim).Rates.Count) return CommandResult.Reject(RejectReason.InvalidArgument);
            b.Trucks.Rate = Rate;
            return CommandResult.Ok;
        }
    }

    /// <summary>Your bus company's fare (spec 039 §3.6): one of the presets, from today's riders on.</summary>
    public sealed class SetBusFare : TimedCommand
    {
        public int Fare { get; }

        public SetBusFare(long at, int fare) : base(at) { Fare = fare; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = Business.BusRules.Of(sim);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (Fare < 0 || Fare >= Business.BusRules.Def(sim).Fares.Count) return CommandResult.Reject(RejectReason.InvalidArgument);
            b.Bus.Fare = Fare;
            return CommandResult.Ok;
        }
    }

    /// <summary>The roads your buses serve (spec 039 §3.6, G13): a bit each, at least one, no more than the fleet's trips cover.</summary>
    public sealed class SetBusRoads : TimedCommand
    {
        public int Roads { get; }

        public SetBusRoads(long at, int roads) : base(at) { Roads = roads; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = Business.BusRules.Of(sim);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            int n = Business.BusRules.Ticked(Roads);
            if (Roads < 0 || Roads >= 1 << Town.RoadWayRules.Count(sim) || n == 0 || n > Business.BusRules.MaxRoads(sim, Business.BusRules.Buses(sim, b))) return CommandResult.Reject(RejectReason.InvalidArgument);
            for (int i = 0; i < Town.RoadWayRules.Count(sim); i++)
                if (Business.BusRules.Has(Roads, i) && !Business.BusRules.Laid(sim, i)) return CommandResult.Reject(RejectReason.RoadNotBuilt);
            b.Bus.Roads = Roads;
            return CommandResult.Ok;
        }
    }

    /// <summary>The rice and oil mill's split from tomorrow (spec 038 §3.3): the share of the day on paddy.</summary>
    public sealed class SetMillShare : TimedCommand
    {
        public long BusinessId { get; }
        public int Share { get; }

        public SetMillShare(long at, long businessId, int share) : base(at)
        {
            BusinessId = businessId;
            Share = share;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || !BusinessRules.TypeOf(sim, b).IsMillTrade) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (Share < 0 || Share > 100 || Share % 25 != 0) return CommandResult.Reject(RejectReason.InvalidArgument);
            b.Crewed.Share = Share;
            return CommandResult.Ok;
        }
    }

    /// <summary>Buy only while it pays (spec 038 §3.3), the mill's switch.</summary>
    public sealed class SetBuyOnlyIfPays : TimedCommand
    {
        public long BusinessId { get; }
        public bool On { get; }

        public SetBuyOnlyIfPays(long at, long businessId, bool on) : base(at)
        {
            BusinessId = businessId;
            On = on;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || !BusinessRules.TypeOf(sim, b).IsMillTrade) return CommandResult.Reject(RejectReason.UnknownBusiness);
            b.Crewed.BuyOnlyIfPays = On;
            return CommandResult.Ok;
        }
    }

    /// <summary>Your mustard a day for the rice and oil mill (spec 038 G13); your paddy is <see cref="SetBusiness.OwnPerDay"/>.</summary>
    public sealed class SetMustardGrain : TimedCommand
    {
        public long BusinessId { get; }
        public long GramsPerDay { get; }

        public SetMustardGrain(long at, long businessId, long gramsPerDay) : base(at)
        {
            BusinessId = businessId;
            GramsPerDay = gramsPerDay;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || !BusinessRules.TypeOf(sim, b).IsMillTrade) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (GramsPerDay < 0) return CommandResult.Reject(RejectReason.InvalidArgument);
            b.Crewed.OwnSecondPerDay = GramsPerDay;
            return CommandResult.Ok;
        }
    }

    /// <summary>Switches one of the food plant's lines on or off (spec 042 §5); it counts from the next settlement.</summary>
    public sealed class SetPlantLine : TimedCommand
    {
        public long BusinessId { get; }
        public int Line { get; }
        public bool On { get; }

        public SetPlantLine(long at, long businessId, int line, bool on) : base(at) { BusinessId = businessId; Line = line; On = on; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = PlantRules.SetLine(sim, BusinessId, Line, On);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Your own input a day for one of the food plant's lines, grams (millilitres of milk); it counts from the next settlement.</summary>
    public sealed class SetPlantOwn : TimedCommand
    {
        public long BusinessId { get; }
        public int Line { get; }
        public long GramsPerDay { get; }

        public SetPlantOwn(long at, long businessId, int line, long gramsPerDay) : base(at) { BusinessId = businessId; Line = line; GramsPerDay = gramsPerDay; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = PlantRules.SetOwn(sim, BusinessId, Line, GramsPerDay);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>The textile mill's own cleaning plant, from the mill's cash (spec 050 §3.6, §5).</summary>
    public sealed class BuildCleaningPlant : TimedCommand
    {
        public long BusinessId { get; }

        public BuildCleaningPlant(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = PlantRules.BuildCleaning(sim, BusinessId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Lets the mall's empty units to a shopkeeper on its list (spec 051 §3.2): they open in 24 hours.</summary>
    public sealed class LetUnit : TimedCommand
    {
        public long BusinessId { get; }
        public long NameId { get; }

        public LetUnit(long at, long businessId, long nameId) : base(at) { BusinessId = businessId; NameId = nameId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = MallRules.LetTo(sim, BusinessId, NameId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Renews a mall tenant's lease in its last season, or lets them go when it ends (spec 051 §3.2); unanswered it renews.</summary>
    public sealed class AnswerLease : TimedCommand
    {
        public long BusinessId { get; }
        public long TenantId { get; }
        public bool Renew { get; }

        public AnswerLease(long at, long businessId, long tenantId, bool renew) : base(at) { BusinessId = businessId; TenantId = tenantId; Renew = renew; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = MallRules.Answer(sim, BusinessId, TenantId, Renew);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>How many of the IT firm's desks do projects from the next close (spec 051 §3.5); the rest do steady work.</summary>
    public sealed class SetDesks : TimedCommand
    {
        public long BusinessId { get; }
        public int Projects { get; }

        public SetDesks(long at, long businessId, int projects) : base(at) { BusinessId = businessId; Projects = projects; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = ItFirmRules.SetDesks(sim, BusinessId, Projects);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Signs a city's offer for a good (spec 052 §3.3): the same amount each season for a year, from the next close.</summary>
    public sealed class SignContract : TimedCommand
    {
        public string GoodId { get; }

        public SignContract(long at, string goodId) : base(at) { GoodId = goodId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = ExportRules.Sign(sim, GoodId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Says no to a city's offer (spec 052 §3.3): it costs nothing.</summary>
    public sealed class RefuseOffer : TimedCommand
    {
        public string GoodId { get; }

        public RefuseOffer(long at, string goodId) : base(at) { GoodId = goodId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = ExportRules.Refuse(sim, GoodId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Ends a season contract early (spec 052 §3.7): what is still to be sent this season is bought elsewhere at your cost, and the city trusts you less.</summary>
    public sealed class EndContract : TimedCommand
    {
        public string GoodId { get; }

        public EndContract(long at, string goodId) : base(at) { GoodId = goodId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = ExportRules.End(sim, GoodId);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>Whether people from other cities fill the IT firm's empty desks, from the next close (spec 051 §3.5).</summary>
    public sealed class SetOutsiders : TimedCommand
    {
        public long BusinessId { get; }
        public bool On { get; }

        public SetOutsiders(long at, long businessId, bool on) : base(at) { BusinessId = businessId; On = on; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = ItFirmRules.SetOutsiders(sim, BusinessId, On);
            return r == RejectReason.None ? CommandResult.Ok : CommandResult.Reject(r);
        }
    }

    /// <summary>The day's mix (spec 016 §3.9c): grams a day to make of one of a bakery's or dairy's products.</summary>
    public sealed class SetMix : TimedCommand
    {
        public long BusinessId { get; }
        public string Good { get; }
        public long GramsPerDay { get; }

        public SetMix(long at, long businessId, string good, long gramsPerDay) : base(at)
        {
            BusinessId = businessId;
            Good = good;
            GramsPerDay = gramsPerDay;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.BusinessClosed);
            int g = sim.Config.Game.Market.IndexOf(Good);
            if (g < 0 || !Business.BusinessRules.TypeOf(sim, b).Makes(g) || GramsPerDay < 0 || GramsPerDay > 100_000_000)
                return CommandResult.Reject(RejectReason.InvalidArgument);
            b.Mix[g] = GramsPerDay;
            return CommandResult.Ok;
        }
    }

    /// <summary>Puts more of your cash into a business (spec 016 §3.2): the same entries as founding.</summary>
    public sealed class PutCash : TimedCommand
    {
        public long BusinessId { get; }
        public long Amount { get; }

        public PutCash(long at, long businessId, long amount) : base(at)
        {
            BusinessId = businessId;
            Amount = amount;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return BusinessBooks.PutCash(sim, BusinessId, Amount); }
    }

    /// <summary>Takes cash out of a business (drawings, spec 016 §3.2): your capital back first, the rest your income.</summary>
    public sealed class TakeCash : TimedCommand
    {
        public long BusinessId { get; }
        public long Amount { get; }

        public TakeCash(long at, long businessId, long amount) : base(at)
        {
            BusinessId = businessId;
            Amount = amount;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return BusinessBooks.TakeCash(sim, BusinessId, Amount); }
    }

    /// <summary>Closes a business (spec 016 §3.10): everything sold, its debts repaid, what it still owes your loan, the rest to you.</summary>
    public sealed class CloseBusiness : TimedCommand
    {
        public long BusinessId { get; }

        public CloseBusiness(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.BusinessClosed);
            BusinessBooks.CloseDown(sim, b);
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// Lets a business's worker go (spec 015 §3.9): they keep the season's pay; after their first season, severance of 10% of the
    /// wage from the business's cash. When you run it yourself, you stop. Either way it waits for a hire, or for you.
    /// </summary>
    public sealed class LetWorkerGo : TimedCommand
    {
        public long BusinessId { get; }

        public LetWorkerGo(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Worker == WorkerKind.None) return CommandResult.Reject(RejectReason.NoWorker);
            if (sim.State.People?.ManagerAt(b.Id) != null) return CommandResult.Reject(RejectReason.HasManager); // he works it: let him go instead
            if (!Town.FamilyCollegeRules.CanGiveBack(sim, sim.State.People?.WorkerAt(b.Id))) return CommandResult.Reject(RejectReason.InsufficientFunds); // your own child: the days not worked go back first
            BusinessRules.LetWorkerGo(sim, b);
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// A town saved before the one-business rule runs two or more businesses itself (spec 030 §3.1, §7.3): you keep running this one and
    /// every other you run goes to nobody, waiting for a hire. Rejected unless this is one you run and you run at least two.
    /// </summary>
    public sealed class KeepRunningYourself : TimedCommand
    {
        public long BusinessId { get; }

        public KeepRunningYourself(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.UnknownBusiness);
            List<Business.Business> run = BusinessRules.RunByYou(sim);
            if (run.Count < 2 || b.Worker != WorkerKind.Founder) return CommandResult.Reject(RejectReason.InvalidArgument);
            Farm.FarmSystem.Accrue(sim);
            var stopped = new List<long>();
            foreach (Business.Business other in run)
            {
                if (other == b) continue;
                other.Worker = WorkerKind.None; // it waits for a hire, as when a worker is let go; its cash and stock stay
                stopped.Add(other.Id);
            }
            Farm.FarmSystem.Refresh(sim); // your hours come off the one you keep
            sim.Emit(new Events.RunYourselfChosen(sim.State.Clock.SimTime, b.Id, stopped.ToArray()));
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// Automatic or Manual supply (spec 030 §3.5, US-268): Automatic takes all it needs from you first, as always; Manual caps each good a day. Switching to Manual
    /// starts every good at "all it needs". Not for the mill, dairy and tea stall: their own amount a day is their cap.
    /// </summary>
    public sealed class SetSupplyMode : TimedCommand
    {
        public long BusinessId { get; }
        public bool Manual { get; }

        public SetSupplyMode(long at, long businessId, bool manual) : base(at) { BusinessId = businessId; Manual = manual; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.BusinessClosed);
            if (!SupplyRules.HasMode(sim, BusinessRules.TypeOf(sim, b))) return CommandResult.Reject(RejectReason.InvalidArgument);
            SupplyRules.Touch(sim, b);
            if (Manual && !b.SupplyManual)
                for (int g = 0; g < b.CapGrams.Length; g++) { b.CapGrams[g] = 0; b.CapShare[g] = 100; } // every good starts at "all it needs"
            b.SupplyManual = Manual;
            b.SupplyUsed = true;
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// A Manual business's cap for a good a day (spec 030 §3.5): <see cref="Grams"/> above 0 (one of the content's steps), else <see cref="Share"/> of its day's amount
    /// (0, 25, 50 or 100 percent; a restaurant has no day's amount, so 0 or 100 only).
    /// </summary>
    public sealed class SetSupplyCap : TimedCommand
    {
        public long BusinessId { get; }
        public string Good { get; }
        public int Share { get; }
        public long Grams { get; }

        public SetSupplyCap(long at, long businessId, string good, int share, long grams) : base(at)
        {
            BusinessId = businessId;
            Good = good;
            Share = share;
            Grams = grams;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.BusinessClosed);
            Definitions.BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (!SupplyRules.HasMode(sim, t) || !b.SupplyManual) return CommandResult.Reject(RejectReason.InvalidArgument);
            int g = sim.Config.Game.Market.IndexOf(Good);
            if (g < 0) return CommandResult.Reject(RejectReason.UnknownGood);
            if (!SupplyRules.CappedInputs(sim, t).Contains(g)) return CommandResult.Reject(RejectReason.InvalidArgument);
            if (Grams < 0 || (Grams > 0 && !BusinessRules.Defs(sim).SupplySteps.Contains(Grams))) return CommandResult.Reject(RejectReason.InvalidArgument);
            bool share = Share == 0 || Share == 25 || Share == 50 || Share == 100;
            if (!share || (t.IsMeals && Share != 0 && Share != 100)) return CommandResult.Reject(RejectReason.InvalidArgument);
            SupplyRules.Touch(sim, b);
            b.CapGrams[g] = Grams;
            b.CapShare[g] = Grams > 0 ? 100 : Share;
            b.SupplyUsed = true;
            return CommandResult.Ok;
        }
    }

    /// <summary>You run a business with nobody hired yourself (spec 016 §3.6): no wage, its hours come off your farm work.</summary>
    public sealed class RunBusinessYourself : TimedCommand
    {
        public long BusinessId { get; }

        public RunBusinessYourself(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (b.Worker != WorkerKind.None) return CommandResult.Reject(RejectReason.AlreadyStaffed);
            if (BusinessRules.TypeOf(sim, b).IsClinic) return CommandResult.Reject(RejectReason.InvalidArgument); // a doctor runs a clinic
            if (sim.State.People?.ManagerAt(b.Id) != null) return CommandResult.Reject(RejectReason.HasManager); // his to run: let him go first
            if (BusinessRules.RunByYouNow(sim) != null) return CommandResult.Reject(RejectReason.AlreadyRunOne); // your day has room for one (spec 030 §3.1)
            Farm.FarmSystem.Accrue(sim);
            b.Worker = WorkerKind.Founder;
            Farm.FarmSystem.Refresh(sim);
            return CommandResult.Ok;
        }
    }

    /// <summary>
    /// The payment term a seller offers one buyer (spec 028 §3.1): a business of yours (<see cref="BuyerId"/>) or a village shop (<see cref="BuyerRival"/>, its content id,
    /// with <see cref="BuyerId"/> 0). The term is one of <c>invoices.json</c>'s ids; it applies to sales from then on.
    /// </summary>
    public sealed class SetTerms : TimedCommand
    {
        public long SellerId { get; }
        public long BuyerId { get; }
        public string BuyerRival { get; }
        public string Term { get; }

        public SetTerms(long at, long sellerId, long buyerId, string buyerRival, string term) : base(at)
        {
            SellerId = sellerId;
            BuyerId = buyerId;
            BuyerRival = buyerRival ?? "";
            Term = term;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return InvoiceRules.SetTerms(sim, SellerId, BuyerId, BuyerRival, Term); }
    }
    /// <summary>
    /// Offers the manager's post to an applicant of the board's manager post, to run one of your businesses (spec 028 §3.2): the asked wage,
    /// 10% less or 10% more, the base wage for the rest of the season prepaid from the business's cash. One manager a business.
    /// </summary>
    public sealed class HireManager : TimedCommand
    {
        public long ApplicantId { get; }
        public long BusinessId { get; }
        public People.OfferLevel Level { get; }

        public HireManager(long at, long applicantId, long businessId, People.OfferLevel level = People.OfferLevel.Asked) : base(at)
        {
            ApplicantId = applicantId;
            BusinessId = businessId;
            Level = level;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (!ManagerRules.On(sim)) return CommandResult.Reject(RejectReason.NoTownship);
            People.Applicant a = sim.State.People.Applicant(ApplicantId);
            if (a == null || a.Place != People.HiringRules.ManagerPlace) return CommandResult.Reject(RejectReason.UnknownApplicant);
            Business.Business b = sim.State.Businesses.Find(BusinessId);
            if (b == null || b.Status == BusinessStatus.Closed) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (sim.State.People.ManagerAt(b.Id) != null) return CommandResult.Reject(RejectReason.HasManager);
            if (Business.BusinessRules.TypeOf(sim, b).IsClinic) return CommandResult.Reject(RejectReason.InvalidArgument); // a manager works it himself: a clinic needs a doctor
            if (b.Worker == WorkerKind.Citizen || b.Worker == WorkerKind.Neighbour) return CommandResult.Reject(RejectReason.AlreadyStaffed); // he works it himself: let your worker go first
            long wage = People.HiringRules.OfferWage(sim, a, Level, b.Id);
            if (BusinessBooks.CanSpend(sim, b) < People.PeopleRules.RestOfSeason(sim, wage)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            if (a.CitizenId != 0 && !People.HouseholdRules.WorksOutside(sim, sim.State.Citizens.Citizen(a.CitizenId))) return CommandResult.Reject(RejectReason.UnknownApplicant);
            People.HiringRules.Offer(sim, a, Level, wage, false, b);
            return CommandResult.Ok;
        }
    }

    /// <summary>Offers the general manager's post to an applicant (spec 043 §3.6): the asked wage, 10% less or 10% more, the rest of the season paid from your cash.</summary>
    public sealed class HireGeneralManager : TimedCommand
    {
        public long ApplicantId { get; }
        public People.OfferLevel Level { get; }

        public HireGeneralManager(long at, long applicantId, People.OfferLevel level = People.OfferLevel.Asked) : base(at)
        {
            ApplicantId = applicantId;
            Level = level;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            if (!HoldingRules.On(sim)) return CommandResult.Reject(RejectReason.EraLocked);
            People.Applicant a = sim.State.People.Applicant(ApplicantId);
            if (a == null || a.Place != People.HiringRules.HoldingPlace) return CommandResult.Reject(RejectReason.UnknownApplicant);
            if (HoldingRules.Of(sim) != null) return CommandResult.Reject(RejectReason.HasGeneralManager);
            long wage = People.HiringRules.OfferWage(sim, a, Level);
            if (!sim.State.Ledger.CanAfford(People.PeopleRules.RestOfSeason(sim, wage))) return CommandResult.Reject(RejectReason.InsufficientFunds);
            if (a.CitizenId != 0 && !People.HouseholdRules.WorksOutside(sim, sim.State.Citizens.Citizen(a.CitizenId))) return CommandResult.Reject(RejectReason.UnknownApplicant);
            People.HiringRules.Offer(sim, a, Level, wage);
            return CommandResult.Ok;
        }
    }

    /// <summary>Lets your general manager go; the group is broken up.</summary>
    public sealed class DismissGeneralManager : TimedCommand
    {
        public DismissGeneralManager(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim) { return HoldingRules.Dismiss(sim); }
    }

    /// <summary>Puts a business in your general manager's group (spec 043 §3.6): two to four, with their own workers.</summary>
    public sealed class JoinHolding : TimedCommand
    {
        public long BusinessId { get; }

        public JoinHolding(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim) { return HoldingRules.Join(sim, BusinessId); }
    }

    /// <summary>Takes a business out of the group.</summary>
    public sealed class LeaveHolding : TimedCommand
    {
        public long BusinessId { get; }

        public LeaveHolding(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim) { return HoldingRules.Leave(sim, BusinessId); }
    }

    /// <summary>What you judge your general manager's businesses on at each close: each one's profit, or its sales.</summary>
    public sealed class SetHoldingTarget : TimedCommand
    {
        public People.ManagerTarget Target { get; }

        public SetHoldingTarget(long at, People.ManagerTarget target) : base(at) { Target = target; }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Holding h = HoldingRules.Of(sim);
            if (h == null) return CommandResult.Reject(RejectReason.NoGeneralManager);
            h.Target = Target;
            return CommandResult.Ok;
        }
    }

    /// <summary>Lets a business's manager go (spec 028 §3.2): he keeps the season's pay; after his first season, severance of 10% of his wage; you can run it yourself or hire another.</summary>
    public sealed class DismissManager : TimedCommand
    {
        public long BusinessId { get; }

        public DismissManager(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim) { return ManagerRules.Dismiss(sim, BusinessId); }
    }

    /// <summary>What you judge a manager on at each close (spec 028 §3.2): the season's profit, or its sales.</summary>
    public sealed class SetManagerTarget : TimedCommand
    {
        public long BusinessId { get; }
        public People.ManagerTarget Target { get; }

        public SetManagerTarget(long at, long businessId, People.ManagerTarget target) : base(at)
        {
            BusinessId = businessId;
            Target = target;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return ManagerRules.SetTarget(sim, BusinessId, Target); }
    }
    /// <summary>
    /// Lists a business for sale (spec 028 §3.3): a buyer completes in 3 to 6 days at 90 to 105% of its worth then, never under what it holds; rushed, in a day at 85%.
    /// It runs until the day it closes.
    /// </summary>
    public sealed class ListBusiness : TimedCommand
    {
        public long BusinessId { get; }
        public bool Rushed { get; }

        public ListBusiness(long at, long businessId, bool rushed) : base(at)
        {
            BusinessId = businessId;
            Rushed = rushed;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return ExitRules.List(sim, BusinessId, Rushed); }
    }

    /// <summary>Takes a business off the market before a buyer completes (spec 028 §3.3).</summary>
    public sealed class CancelBusinessSale : TimedCommand
    {
        public long BusinessId { get; }

        public CancelBusinessSale(long at, long businessId) : base(at) { BusinessId = businessId; }

        protected override CommandResult ApplyAt(Simulation sim) { return ExitRules.Cancel(sim, BusinessId); }
    }

    /// <summary>Takes an investor's cash or a partner's savings into a business for a share of it (spec 028 §3.4).</summary>
    public sealed class AcceptDeal : TimedCommand
    {
        public long OfferId { get; }

        public AcceptDeal(long at, long offerId) : base(at) { OfferId = offerId; }

        protected override CommandResult ApplyAt(Simulation sim) { return OwnerRules.Accept(sim, OfferId); }
    }

    /// <summary>Says no to an offer: it costs nothing and may come again (spec 028 §3.4).</summary>
    public sealed class DeclineDeal : TimedCommand
    {
        public long OfferId { get; }

        public DeclineDeal(long at, long offerId) : base(at) { OfferId = offerId; }

        protected override CommandResult ApplyAt(Simulation sim) { return OwnerRules.Decline(sim, OfferId); }
    }

    /// <summary>Sells the business today to the rival who offered for it (spec 028 §3.4): the outside shares are paid first, as in any sale (§3.3).</summary>
    public sealed class AcceptBuyOut : TimedCommand
    {
        public long OfferId { get; }

        public AcceptBuyOut(long at, long offerId) : base(at) { OfferId = offerId; }

        protected override CommandResult ApplyAt(Simulation sim) { return OwnerRules.AcceptBuyOut(sim, OfferId); }
    }

    /// <summary>Buys an outside owner's share back at the business's worth × the share (spec 028 §3.4): an investor's after four seasons, a partner's any time.</summary>
    public sealed class BuyBackShare : TimedCommand
    {
        public long BusinessId { get; }
        public StakeKind Kind { get; }

        public BuyBackShare(long at, long businessId, StakeKind kind) : base(at)
        {
            BusinessId = businessId;
            Kind = kind;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return OwnerRules.BuyBack(sim, BusinessId, Kind); }
    }

    /// <summary>Gives (or stops giving) one benefit to all of an employer's workers (spec 028 §3.8): a business's id, or 0 for your farm's hands.</summary>
    public sealed class SetBenefit : TimedCommand
    {
        public long Employer { get; }
        public People.Benefit Benefit { get; }
        public bool On { get; }

        public SetBenefit(long at, long employer, People.Benefit benefit, bool on) : base(at)
        {
            Employer = employer;
            Benefit = benefit;
            On = on;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return People.BenefitRules.Set(sim, Employer, Benefit, On); }
    }

    /// <summary>Starts or stops a business's night shift (spec 028 §3.8).</summary>
    public sealed class SetNightShift : TimedCommand
    {
        public long BusinessId { get; }
        public bool On { get; }

        public SetNightShift(long at, long businessId, bool on) : base(at)
        {
            BusinessId = businessId;
            On = on;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return On ? NightRules.Start(sim, BusinessId) : NightRules.Stop(sim, BusinessId); }
    }

    /// <summary>
    /// The private clinic's fee a visit or the hotel's rate a night (spec 043 §3.2, §3.4), one of its presets. A clinic's applies from tomorrow (today's
    /// patients pay the fee they came for); a hotel's from the next checkout.
    /// </summary>
    public sealed class SetFeePreset : TimedCommand
    {
        public long BusinessId { get; }
        public int Preset { get; }

        public SetFeePreset(long at, long businessId, int preset) : base(at)
        {
            BusinessId = businessId;
            Preset = preset;
        }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            Business.Business b = sim.State.Businesses?.Find(BusinessId);
            if (b == null || b.Status == Business.BusinessStatus.Closed) return CommandResult.Reject(RejectReason.UnknownBusiness);
            Definitions.BusinessTypeDef t = Business.BusinessRules.TypeOf(sim, b);
            int count = t.IsClinic ? t.Clinic.Fees.Count : t.IsHotel ? t.Hotel.Rates.Count : 0;
            if (count == 0) return CommandResult.Reject(RejectReason.UnknownBusiness);
            if (Preset < 0 || Preset >= count) return CommandResult.Reject(RejectReason.InvalidArgument);
            bool before = sim.State.Clock.SimTime % 86_400 / 3600 < b.CloseHour; // today's takings are still to come
            if (t.IsClinic && before) b.NextFee = Preset == Business.PrivateClinicRules.Preset(b) ? 0 : Preset + 1;
            else
            {
                b.Fee = Maths.Fixed.FromInt(Preset);
                b.NextFee = 0;
            }
            return CommandResult.Ok;
        }
    }

    /// <summary>Sets a tuition centre's fee preset for the next enrolment (spec 028 §3.5): the pupils already in keep the fee they came at.</summary>
    public sealed class SetTuitionFee : TimedCommand
    {
        public long BusinessId { get; }
        public int Preset { get; }

        public SetTuitionFee(long at, long businessId, int preset) : base(at)
        {
            BusinessId = businessId;
            Preset = preset;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return TuitionRules.SetFee(sim, BusinessId, Preset); }
    }

    /// <summary>Switches one of a restaurant's dishes on or off (spec 028 §3.7): a dish off hands its diners to the rest, and the last cannot be switched off.</summary>
    public sealed class SetDish : TimedCommand
    {
        public long BusinessId { get; }
        public int Dish { get; }
        public bool On { get; }

        public SetDish(long at, long businessId, int dish, bool on) : base(at)
        {
            BusinessId = businessId;
            Dish = dish;
            On = on;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return MealsRules.SetDish(sim, BusinessId, Dish, On); }
    }

    /// <summary>A shop's marketing budget for each season (spec 028 §3.10): one of the content's budgets; it is paid at the close and adds to the score while it is spent.</summary>
    public sealed class SetMarketing : TimedCommand
    {
        public long BusinessId { get; }
        public long Budget { get; }

        public SetMarketing(long at, long businessId, long budget) : base(at)
        {
            BusinessId = businessId;
            Budget = budget;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return KhataRules.SetMarketing(sim, BusinessId, Budget); }
    }

    /// <summary>Switches khata on a kirana, vegetable stall or tea stall on or off (spec 028 §3.10); off, nothing new is sold on credit but what is owed is still collected.</summary>
    public sealed class SetKhata : TimedCommand
    {
        public long BusinessId { get; }
        public bool On { get; }

        public SetKhata(long at, long businessId, bool on) : base(at)
        {
            BusinessId = businessId;
            On = on;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return KhataRules.SetKhata(sim, BusinessId, On); }
    }

    /// <summary>What a household may owe a shop on khata (spec 028 §3.10): one of the content's limits.</summary>
    public sealed class SetKhataLimit : TimedCommand
    {
        public long BusinessId { get; }
        public long Limit { get; }

        public SetKhataLimit(long at, long businessId, long limit) : base(at)
        {
            BusinessId = businessId;
            Limit = limit;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return KhataRules.SetLimit(sim, BusinessId, Limit); }
    }

    /// <summary>Stops one household's khata at a shop, or allows it again (spec 028 §3.10, Preview 21).</summary>
    public sealed class CutOffHousehold : TimedCommand
    {
        public long BusinessId { get; }
        public long HouseholdId { get; }

        /// <summary>True cuts it off; false allows it again.</summary>
        public bool Cut { get; }

        public CutOffHousehold(long at, long businessId, long householdId, bool cut = true) : base(at)
        {
            BusinessId = businessId;
            HouseholdId = householdId;
            Cut = cut;
        }

        protected override CommandResult ApplyAt(Simulation sim) { return KhataRules.CutOff(sim, BusinessId, HouseholdId, Cut); }
    }
}
