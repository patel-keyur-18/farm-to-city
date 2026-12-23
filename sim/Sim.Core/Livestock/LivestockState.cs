using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Livestock
{
    public enum AnimalStage
    {
        Milking = 0,
        Dry = 1,

        /// <summary>A kept heifer growing into a cow (spec 025 §3.8, ADR 0135): no milk, a place, a share of the ration.</summary>
        Heifer = 2,
    }

    /// <summary>A buffalo or a cow in the shed (spec 012 §4).</summary>
    public sealed class Animal
    {
        public long Id { get; internal set; }

        /// <summary>Index into <c>LivestockDefs.Animals</c>.</summary>
        public int Kind { get; internal set; }
        public string Name { get; internal set; }
        public long BoughtAt { get; internal set; }

        /// <summary>Money: what she cost (her book value, 1750).</summary>
        public long Cost { get; internal set; }

        public AnimalStage Stage { get; internal set; }

        /// <summary>Game days (6:00 passes) since she calved, or since she went dry.</summary>
        public int StageDay { get; internal set; }

        public Fixed Health { get; internal set; } = Fixed.One;

        /// <summary>This morning's fed score (§3.7), which sets the milk of the day ahead.</summary>
        public Fixed FedScore { get; internal set; } = Fixed.One;

        /// <summary>Hungry mornings in a row.</summary>
        public int HungryDays { get; internal set; }

        /// <summary>The season (ledger period) she was last vaccinated in.</summary>
        public long VaccinatedPeriod { get; internal set; }

        /// <summary>Days of illness left: no milk while above 0 (§3.10).</summary>
        public int SickDays { get; internal set; }

        /// <summary>The bank loan secured on her, or 0 (§3.12).</summary>
        public long LoanId { get; internal set; }

        /// <summary>Sim time of her last milking (the last 6:00, or when she was bought).</summary>
        public long Since { get; internal set; }

        /// <summary>Money she has earned: milk and calves (for her payback, §7).</summary>
        public long Earned { get; internal set; }

        /// <summary>Millilitres at her last milking.</summary>
        public long LastMilkMl { get; internal set; }

        /// <summary>Her shed: 0 the cattle acre's, 1 the second shed (ADR 0088). Save schema 14; older saves have one shed.</summary>
        public int Shed { get; internal set; }

        /// <summary>The mother's name, for a kept heifer's row ("Gauri's heifer"); null for the rest. Save schema 21.</summary>
        public string MotherName { get; internal set; }

        internal Animal Clone() { return (Animal)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Id);
            h.WriteRef(ContentTable.Animal, Kind);
            h.WriteString(Name);
            h.WriteLong(BoughtAt);
            h.WriteLong(Cost);
            h.WriteInt((int)Stage);
            h.WriteInt(StageDay);
            h.WriteFixed(Health);
            h.WriteFixed(FedScore);
            h.WriteInt(HungryDays);
            h.WriteLong(VaccinatedPeriod);
            h.WriteInt(SickDays);
            h.WriteLong(LoanId);
            h.WriteLong(Since);
            h.WriteLong(Earned);
            h.WriteLong(LastMilkMl);
            if (!(h is SaveWriter w && w.Schema < 14)) h.WriteInt(Shed);
            if (h.Hashing ? MotherName != null : !(h is SaveWriter hw && hw.Schema < MapMigration.RingSchema)) h.WriteString(MotherName ?? ""); // schema 21; hashed once a heifer is kept
        }

        internal static Animal ReadFrom(SaveReader r)
        {
            var a = new Animal
            {
                Id = r.ReadLong(), Kind = r.ReadRef(ContentTable.Animal), Name = r.ReadString(), BoughtAt = r.ReadLong(), Cost = r.ReadLong(),
                Stage = (AnimalStage)r.ReadInt(), StageDay = r.ReadInt(), Health = r.ReadFixed(), FedScore = r.ReadFixed(), HungryDays = r.ReadInt(),
                VaccinatedPeriod = r.ReadLong(), SickDays = r.ReadInt(), LoanId = r.ReadLong(), Since = r.ReadLong(), Earned = r.ReadLong(),
                LastMilkMl = r.ReadLong(),
            };
            if (r.Schema >= 14) a.Shed = r.ReadInt();
            if (r.Schema >= MapMigration.RingSchema) { string m = r.ReadString(); a.MotherName = m.Length == 0 ? null : m; }
            if (a.Shed < 0 || a.Shed > 1) throw new SaveContentException("an animal in shed " + a.Shed);
            return a;
        }
    }

    /// <summary>The morning's feeding, for the shed sheet and the away card (§3.7). Grams and money.</summary>
    public sealed class FeedingReport
    {
        public long GreenNeed { get; internal set; }
        public long GreenCommons { get; internal set; }
        public long GreenOwn { get; internal set; }
        public long GreenBought { get; internal set; }
        public long GreenBoughtAmount { get; internal set; }
        public long GreenSold { get; internal set; }
        public long GreenSoldAmount { get; internal set; }
        public long StrawNeed { get; internal set; }
        public long StrawGiven { get; internal set; }
        public long FeedNeed { get; internal set; }
        public long FeedGiven { get; internal set; }

        /// <summary>The silage pit's morning (US-255, ADR 0136): grams of silage fed, the spare cut put in the pit (after the loss) and the grams lost making it. Save schema 21.</summary>
        public long SilageFed { get; internal set; }
        public long SilagePut { get; internal set; }
        public long SilageLost { get; internal set; }

        internal FeedingReport Clone() { return (FeedingReport)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            foreach (long v in new[] { GreenNeed, GreenCommons, GreenOwn, GreenBought, GreenBoughtAmount, GreenSold, GreenSoldAmount, StrawNeed, StrawGiven, FeedNeed, FeedGiven })
                h.WriteLong(v);
            if (h.Hashing ? SilageFed != 0 || SilagePut != 0 || SilageLost != 0 : !(h is SaveWriter w && w.Schema < MapMigration.RingSchema))
            {
                h.WriteLong(SilageFed);
                h.WriteLong(SilagePut);
                h.WriteLong(SilageLost);
            }
        }

        internal static FeedingReport ReadFrom(SaveReader r)
        {
            var f = new FeedingReport
            {
                GreenNeed = r.ReadLong(), GreenCommons = r.ReadLong(), GreenOwn = r.ReadLong(), GreenBought = r.ReadLong(), GreenBoughtAmount = r.ReadLong(),
                GreenSold = r.ReadLong(), GreenSoldAmount = r.ReadLong(), StrawNeed = r.ReadLong(), StrawGiven = r.ReadLong(), FeedNeed = r.ReadLong(),
                FeedGiven = r.ReadLong(),
            };
            if (r.Schema >= MapMigration.RingSchema) { f.SilageFed = r.ReadLong(); f.SilagePut = r.ReadLong(); f.SilageLost = r.ReadLong(); }
            return f;
        }
    }

    /// <summary>Cattle (spec 012): the animals, the shed's construction, and the morning's results.</summary>
    public sealed class LivestockState
    {
        /// <summary>In id order.</summary>
        public List<Animal> Animals { get; internal set; } = new List<Animal>();
        public long NextAnimalId { get; internal set; } = 1;

        /// <summary>When the shed under construction is ready, or 0 when none is being built.</summary>
        public long ShedReadyAt { get; internal set; }
        public long ShedCost { get; internal set; }

        /// <summary>Where the shed being built stands: −1 the cattle acre, else the field of the second shed (ADR 0088; save schema 14).</summary>
        public int ShedTile { get; internal set; } = -1;

        /// <summary>Buy the green fodder shortfall from neighbours (§3.7; on by default).</summary>
        public bool BuyGreenFodder { get; internal set; } = true;

        /// <summary>Keep heifer calves instead of selling every calf at the fair (spec 025 §3.8, ADR 0135; off by default). Save schema 21.</summary>
        public bool KeepHeifers { get; internal set; }

        /// <summary>The silage pit is built, and the grams of silage in it (US-255, ADR 0136). Save schema 21.</summary>
        public bool SilagePit { get; internal set; }
        public long SilageGrams { get; internal set; }

        /// <summary>The chaff cutter is bought (US-255): the herd's green fodder and straw need falls by its saving. Save schema 21.</summary>
        public bool ChaffCutter { get; internal set; }

        internal void SetSilageForTest(long grams) { SilageGrams = grams; } // for the tests: a nearly full pit

        /// <summary>A low warning was given for straw or feed and the place hasn't been refilled above it since (§3.7).</summary>
        public bool StrawLow { get; internal set; }
        public bool FeedLow { get; internal set; }

        /// <summary>The Care ratio accrued since the last milking (§3.9): Σ ratio × seconds, and the seconds.</summary>
        public Fixed CareSum { get; internal set; }
        public long CareSeconds { get; internal set; }

        /// <summary>Money of milk the household kept since the last daily pass: part of its food allowance (§3.5).</summary>
        public long HomeMilkCredit { get; internal set; }

        /// <summary>The last milking: millilitres in all, what the co-op paid, and what the household kept.</summary>
        public long LastMilkMl { get; internal set; }
        public long LastMilkAmount { get; internal set; }
        public long LastHomeMl { get; internal set; }

        public FeedingReport LastFeeding { get; internal set; } = new FeedingReport();

        internal LivestockState Clone()
        {
            var c = (LivestockState)MemberwiseClone();
            c.Animals = Animals.ConvertAll(a => a.Clone());
            c.LastFeeding = LastFeeding.Clone();
            return c;
        }

        // The milk round (spec 037 §3.6, schema 39): the switch and this morning's round.
        public bool MilkRound { get; internal set; }
        public long RoundMl { get; internal set; }
        public long RoundAmount { get; internal set; }

        /// <summary>What the round brought over the co-op's price.</summary>
        public long RoundExtra { get; internal set; }

        public int RoundHouseholds { get; internal set; }
        public Maths.Fixed RoundHours { get; internal set; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Animals.Count);
            foreach (Animal a in Animals) a.WriteTo(h);
            h.WriteLong(NextAnimalId);
            h.WriteLong(ShedReadyAt);
            h.WriteLong(ShedCost);
            h.WriteBool(BuyGreenFodder);
            h.WriteBool(StrawLow);
            h.WriteBool(FeedLow);
            h.WriteFixed(CareSum);
            h.WriteLong(CareSeconds);
            h.WriteLong(HomeMilkCredit);
            h.WriteLong(LastMilkMl);
            h.WriteLong(LastMilkAmount);
            h.WriteLong(LastHomeMl);
            LastFeeding.WriteTo(h);
            if (!(h is SaveWriter w && w.Schema < 14)) h.WriteInt(ShedTile);
            if (h.Hashing ? KeepHeifers : !(h is SaveWriter kw && kw.Schema < MapMigration.RingSchema)) h.WriteBool(KeepHeifers);
            if (h.Hashing ? SilagePit || ChaffCutter : !(h is SaveWriter sw && sw.Schema < MapMigration.RingSchema)) // schema 21; hashed once either is built
            {
                h.WriteBool(SilagePit);
                h.WriteLong(SilageGrams);
                h.WriteBool(ChaffCutter);
            }
            bool round = MilkRound || RoundMl != 0 || RoundHouseholds != 0; // schema 39; hashed once the round is used
            if (h.Hashing ? round : !(h is SaveWriter mr && mr.Schema < Saves.SaveCodec.FarmlandSchema))
            {
                h.WriteBool(MilkRound);
                h.WriteLong(RoundMl);
                h.WriteLong(RoundAmount);
                h.WriteLong(RoundExtra);
                h.WriteInt(RoundHouseholds);
                h.WriteFixed(RoundHours);
            }
        }

        internal static LivestockState ReadFrom(SaveReader r)
        {
            var s = new LivestockState();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Animals.Add(Animal.ReadFrom(r));
            s.NextAnimalId = r.ReadLong();
            s.ShedReadyAt = r.ReadLong();
            s.ShedCost = r.ReadLong();
            s.BuyGreenFodder = r.ReadBool();
            s.StrawLow = r.ReadBool();
            s.FeedLow = r.ReadBool();
            s.CareSum = r.ReadFixed();
            s.CareSeconds = r.ReadLong();
            s.HomeMilkCredit = r.ReadLong();
            s.LastMilkMl = r.ReadLong();
            s.LastMilkAmount = r.ReadLong();
            s.LastHomeMl = r.ReadLong();
            s.LastFeeding = FeedingReport.ReadFrom(r);
            if (r.Schema >= 14) s.ShedTile = r.ReadInt();
            if (r.Schema >= MapMigration.RingSchema) { s.KeepHeifers = r.ReadBool(); s.SilagePit = r.ReadBool(); s.SilageGrams = r.ReadLong(); s.ChaffCutter = r.ReadBool(); }
            if (r.Schema >= Saves.SaveCodec.FarmlandSchema) { s.MilkRound = r.ReadBool(); s.RoundMl = r.ReadLong(); s.RoundAmount = r.ReadLong(); s.RoundExtra = r.ReadLong(); s.RoundHouseholds = r.ReadInt(); s.RoundHours = r.ReadFixed(); }
            if (s.SilageGrams < 0) throw new SaveContentException("negative silage");
            if (s.ShedTile < -1) throw new SaveContentException("a shed on tile " + s.ShedTile);
            return s;
        }
    }
}
