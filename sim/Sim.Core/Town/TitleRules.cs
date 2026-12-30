using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;

namespace Sim.Core.Town
{
    /// <summary>
    /// The City's title (spec 053 §3.4, US-165): once the City has stood a whole game year, Winter's close reads the year against five goals. One reached gives its title, several
    /// are yours to choose from until the next close, none leaves the City without. A title gives one small thing for the year. Read just the same under a rival chair.
    /// </summary>
    public static class TitleRules
    {
        public static TitleDefs Defs(Simulation sim) { return sim.Config.Game?.Titles; }

        public static bool On(Simulation sim) { return Defs(sim) != null && sim.State.Township != null && TownshipRules.CityReached(sim); }

        public static TitleState State(Simulation sim) { return sim.State.Township?.Titles; }

        /// <summary>The title the City holds, or null.</summary>
        public static TitleDef Held(Simulation sim) { string id = State(sim)?.Held; return id == null ? null : Defs(sim)?.Of(id); }

        // ---- when ----

        private static long Year(Simulation sim) { return sim.Clock.SecondsPerSeason * ClockDef.SeasonsPerYear; }

        /// <summary>The next end of a Winter that reads a whole year of the City: the title is given then, and one held lasts until then.</summary>
        public static long NextReading(Simulation sim)
        {
            long year = Year(sim), at = (sim.State.Clock.SimTime / year + 1) * year;
            while (at - sim.State.Era.UnlockedAt < year) at += year;
            return at;
        }

        /// <summary>The year now running counts for a title: a City younger than a year at Winter's end begins to count when next Spring does.</summary>
        public static bool Counting(Simulation sim) { return NextReading(sim) - sim.State.Clock.SimTime <= Year(sim); }

        // ---- the year so far ----

        /// <summary>Less than any figure shows: 94 of 100 is 94%, whatever a division's last digit.</summary>
        private static readonly Fixed Tiny = Fixed.FromRatio(1, 100_000);

        /// <summary>One title's year: what is there, what is needed (each in the goal's own unit), and how far that is; Learning also by its readers.</summary>
        public struct Reading
        {
            public long Got, Goal;

            /// <summary>Got ÷ goal; for Learning the lower of its two parts.</summary>
            public Fixed Points;

            /// <summary>Learning's two parts: graduates ÷ goal, and readers ÷ the share needed; and the readers in per cent.</summary>
            public Fixed Graduates, Reads;
            public int Readers;

            /// <summary>Whole per cent, never more than it is.</summary>
            public int Percent { get { return (int)(Points.MulRatio(100, 1) + Tiny).FloorToLong(); } }
            public bool Reached { get { return Percent >= 100; } }
        }

        private static long FirstYear(Simulation sim, long amount, Fixed index) { return Hub.InTodaysCoins(amount, index, sim.Config.Game.Market.Economy.StartIndex); }

        /// <summary>The year so far, the season now running counted too.</summary>
        public static Reading Read(Simulation sim, TitleDef d)
        {
            TitleState s = State(sim);
            var r = new Reading { Goal = d.Goal };
            switch (d.Read)
            {
                case TitleRead.Cloth: r.Got = s.Cloth; break;
                case TitleRead.Crops:
                    r.Got = s.Crops + FirstYear(sim, -sim.State.Ledger.Balance(Account.CropSales) - sim.State.Ledger.Balance(Account.FruitSales), sim.State.Market.PriceIndex);
                    break;
                case TitleRead.Environment:
                    Fixed mean = s.Closes == 0 ? Score(sim) : s.Environment.MulRatio(1, s.Closes);
                    r.Points = mean.MulRatio(1, d.Goal);
                    r.Got = (mean + Tiny).FloorToLong();
                    return r;
                case TitleRead.Trade: r.Got = s.Trade; break;
                case TitleRead.Learning:
                    foreach (Citizen c in sim.State.Citizens.Citizens) if (c.Living && ScholarshipRules.Trade(sim, c.Id) != null) r.Got++;
                    SchoolRules.Literacy(sim, out int literate, out int counted);
                    r.Readers = counted == 0 ? 0 : literate * 100 / counted;
                    r.Graduates = Fixed.FromRatio(r.Got, d.Goal);
                    r.Reads = counted == 0 ? Fixed.Zero : Fixed.FromRatio(literate, counted) / d.Readers;
                    r.Points = r.Graduates < r.Reads ? r.Graduates : r.Reads;
                    return r;
            }
            r.Points = Fixed.FromRatio(System.Math.Max(0, r.Got), d.Goal);
            return r;
        }

        // The environment score as last read (spec 026 §3.4).
        private static Fixed Score(Simulation sim) { return TownLifeRules.Known(sim) ? TownLifeRules.State(sim).Reputation[TownLifeDef.Scores - 1] : Fixed.Zero; }

        /// <summary>Your mill has made cloth (<see cref="Business.ExportRules.Made"/>).</summary>
        internal static void Made(Simulation sim, string good, long quantity) { if (good == "cloth" && On(sim)) State(sim).Cloth += quantity; }

        /// <summary>Another city has paid on a contract.</summary>
        internal static void Paid(Simulation sim, long amount) { if (On(sim)) State(sim).Trade += FirstYear(sim, amount, sim.State.Market.PriceIndex); }

        // ---- the close ----

        /// <summary>
        /// After the town is read (system Treasury): a choice left unanswered is made, the closed season joins the year, and at the end of a Winter that ends a whole year of the City
        /// the title is given, or waits for your choice.
        /// </summary>
        internal static void AtClose(Simulation sim)
        {
            if (!On(sim)) return;
            TitleState s = State(sim);
            if (s.Choice.Count > 0) Give(sim, s.Choice[0].Id, s.Choice[0].Got);
            long now = sim.State.Clock.SimTime, closing = sim.Period - 1;
            SeasonReport report = sim.State.Finance.Reports.FindLast(r => r.Period == closing);
            if (report != null)
            {
                long sold = 0;
                foreach (KeyValuePair<Account, long> kv in report.ByAccount) if (kv.Key == Account.CropSales || kv.Key == Account.FruitSales) sold += kv.Value;
                s.Crops += FirstYear(sim, sold, Hub.IndexAtClose(sim, closing));
            }
            s.Environment += Score(sim);
            s.Closes++;
            if (now % Year(sim) != 0) return;
            if (now - sim.State.Era.UnlockedAt >= Year(sim)) Decide(sim, s);
            s.NewYear();
        }

        private static void Decide(Simulation sim, TitleState s)
        {
            var reached = new List<(string id, Fixed points, int order, Reading read)>();
            TitleDef nearest = null;
            Reading best = default(Reading);
            IReadOnlyList<TitleDef> all = Defs(sim).Titles;
            for (int i = 0; i < all.Count; i++)
            {
                Reading r = Read(sim, all[i]);
                if (r.Reached) reached.Add((all[i].Id, r.Points, i, r));
                if (nearest == null || r.Points > best.Points) { nearest = all[i]; best = r; }
            }
            s.ReadDay = sim.State.Clock.SimTime / ClockDef.SecondsPerDay;
            s.Nearest = null;
            string held = s.Held;
            if (reached.Count == 1) { Give(sim, reached[0].id, reached[0].read.Got); return; }
            if (reached.Count > 1)
            {
                // The first is the one taken if you don't choose: the title held, else the most points, then the table's order.
                reached.Sort((a, b) => a.id == held ? -1 : b.id == held ? 1 : a.points != b.points ? b.points.CompareTo(a.points) : a.order.CompareTo(b.order));
                s.Choice = reached.ConvertAll(x => new TitleEarned { Id = x.id, Got = x.read.Got, Percent = x.read.Percent });
                if (reached[0].id != held) s.Held = null; // not reached again: it ends with its year
                sim.Emit(new TitleToChoose(sim.State.Clock.SimTime, reached.Count));
                return;
            }
            s.Held = null;
            s.Nearest = nearest.Id;
            s.NearestPercent = best.Percent;
            sim.Emit(new TitleLost(sim.State.Clock.SimTime, held, nearest.Id, best.Percent));
        }

        private static void Give(Simulation sim, string id, long got)
        {
            TitleState s = State(sim);
            bool again = s.Held == id;
            s.Held = id;
            s.Choice.Clear();
            sim.Emit(new TitleGiven(sim.State.Clock.SimTime, id, again, got));
        }

        internal static RejectReason Choose(Simulation sim, string id)
        {
            TitleEarned t = On(sim) ? State(sim).Choice.Find(x => x.Id == id) : null;
            if (t == null) return RejectReason.TitleNotEarned;
            Give(sim, id, t.Got);
            return RejectReason.None;
        }

        // ---- what a title gives ----

        /// <summary>A price with a title's share more on it; unchanged without one.</summary>
        private static Fixed More(Fixed value, Fixed share) { return share == Fixed.Zero ? value : value * (Fixed.One + share); }

        /// <summary>What the trader pays for a good of your fields and trees.</summary>
        internal static Fixed TraderPays(Simulation sim, int good, Fixed price)
        {
            TitleDef t = Held(sim);
            if (t == null || t.CropPrice == Fixed.Zero) return price;
            SalesKind kind = sim.Config.Game.Market.Goods[good].Sales;
            return kind == SalesKind.Crop || kind == SalesKind.Fruit ? More(price, t.CropPrice) : price;
        }

        /// <summary>What the wholesaler pays for your cloth.</summary>
        internal static Fixed ClothSells(Simulation sim, int good, Fixed price)
        {
            TitleDef t = Held(sim);
            return t == null || sim.Config.Game.Market.Goods[good].Id != "cloth" ? price : More(price, t.ClothPrice);
        }

        /// <summary>A contract's price if you sign it now.</summary>
        internal static Fixed ContractPays(Simulation sim, Fixed price) { TitleDef t = Held(sim); return t == null ? price : More(price, t.ContractPrice); }

        /// <summary>Points of happiness for every family.</summary>
        public static int Happiness(Simulation sim) { return Held(sim)?.Happiness ?? 0; }

        internal static Fixed Pull(Simulation sim, Fixed pull) { TitleDef t = Held(sim); return t == null ? pull : More(pull, t.Pull); }

        internal static Fixed Sick(Simulation sim, Fixed chance) { TitleDef t = Held(sim); return t == null || t.Sickness == Fixed.Zero ? chance : chance * (Fixed.One - t.Sickness); }

        internal static Fixed Guests(Simulation sim, Fixed share) { TitleDef t = Held(sim); return t == null ? share : More(share, t.Guests); }
    }
}
