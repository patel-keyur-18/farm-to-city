using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.Core.Progress;
using Sim.Core.Saves;
using Sim.Core.Town;

namespace Tools.Balancer
{
    /// <summary>
    /// The Phase 2 playtest town (US-237, ADR 0101 §8): <see cref="VillageBot"/> (credit, homes first) plays a new game to the close after its
    /// third household, and the town is written as a save the owner imports on the phone. Stamped with the wall time it is written, from
    /// the build's commit, so importing it straight away loses minutes.
    /// </summary>
    public static class Playtest
    {
        public const int ThirdHousehold = 3;

        /// <summary>
        /// Writes the playtest town. <c>stage</c> "hamlet" stops at the close after the third household (the Phase 2 town); "village" stops at the close after the Village unlock, so the playtest
        /// reaches the Township and lives in it (US-249, ADR 0169); "town" runs <see cref="TownBot"/> to about day 228, short of the Town (US-332);
        /// "city" runs <see cref="CityOwnerBot"/>, who owns every kind of City business, to the close after its 2,400th resident, about the largest City, for the phone's frame time and memory (Sprint 54, US-359);
        /// "citysoon" plays the same founder, who looks after his shops and crews to the end, twice: once to learn the day of its City, then again to the close about two weeks before it (US-359, ADR 0341).
        /// </summary>
        public static int Save(SimConfig config, ulong seed, string path, string commit, string stage = "hamlet")
        {
            int villageEra = EraIndex(config, "village");
            long soon = stage == "citysoon" ? CityTime(config, seed) - TwoWeeks : 0;
            if (soon < 0) { Console.Error.WriteLine("The bot never reached its City."); return 1; }
            Simulation sim = Simulation.NewGame(config, new NewGame(seed, Now(), 8 * 3600));
            if (sim.State.Guidance != null) sim.Execute(new SkipFirstSession(sim.State.Clock.SimTime));
            bool town = stage == "town", city = stage == "city" || soon > 0;
            VillageBot bot = city ? new CityOwnerBot { Way = soon > 0 ? CityWay.None : CityWay.Mill | CityWay.Export | CityWay.It | CityWay.Mall | CityWay.Shares } : town ? new TownBot(false) : new VillageBot(false, "HMS");
            bot.Start(sim);
            int reportsAtThird = -1;
            long end = (city ? 200 : town ? 70 : stage == "village" ? 80 : 40) * sim.Clock.SecondsPerSeason;
            for (long t = sim.State.Clock.SimTime + 600; t < end; t += 3600)
            {
                sim.AdvanceTo(t);
                bot.Play(sim, t);
                sim.DrainEvents();
                // The Town playtest (US-332, ADR 0309): saved about three weeks before the bot's Town (its median is day 245), so the owner plays into it and its first poll.
                if (reportsAtThird < 0 && (soon > 0 ? t >= soon - sim.Clock.SecondsPerSeason : city ? TreasuryRules.IsOpen(sim) && TreasuryRules.Residents(sim) >= 2400 : town ? t >= 224 * 86_400L : stage == "village" ? sim.State.Era.Current >= villageEra : EraRules.Households(sim) >= ThirdHousehold)) reportsAtThird = sim.State.Finance.Reports.Count;
                if (reportsAtThird >= 0 && sim.State.Finance.Reports.Count > reportsAtThird) break;
            }
            if (reportsAtThird < 0 || sim.State.Finance.Reports.Count <= reportsAtThird) { Console.Error.WriteLine("The bot never reached its " + (city ? "2,400th resident" : town ? "day 224" : stage == "village" ? "Village unlock" : "third household") + " and the close after it."); return 1; }

            // The bot played on its own clock: the town's time of day is made the machine's, so the game's clock matches the phone's when it is imported (the farm idles up to a day).
            long forward = Sim.Core.Time.ClockAlign.Forward(sim.State.Clock.SimTime, (long)DateTime.Now.TimeOfDay.TotalSeconds);
            if (forward > 0) sim.AdvanceTo(sim.State.Clock.SimTime + forward);
            sim.DrainEvents();
            long now = Now();
            sim.State.Clock.Reanchor(now); // the town is as it was at this moment: nothing has passed since
            byte[] bytes = SaveCodec.Write(sim.State, config, now);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllBytes(path, bytes);
            Describe(sim, seed, path, bytes.Length, commit);
            return 0;
        }

        private const long TwoWeeks = 14 * 86_400L;

        /// <summary>When the City bot's town of this seed becomes a City, or -1.</summary>
        private static long CityTime(SimConfig config, ulong seed)
        {
            int cityEra = EraIndex(config, "city");
            Simulation sim = Simulation.NewGame(config, new NewGame(seed, 0, 8 * 3600));
            if (sim.State.Guidance != null) sim.Execute(new SkipFirstSession(sim.State.Clock.SimTime));
            var bot = new CityOwnerBot();
            bot.Start(sim);
            for (long t = sim.State.Clock.SimTime + 600; t < 200 * sim.Clock.SecondsPerSeason; t += 3600)
            {
                sim.AdvanceTo(t);
                bot.Play(sim, t);
                sim.DrainEvents();
                if (sim.State.Era.Current >= cityEra) return t;
            }
            return -1;
        }

        private static int EraIndex(SimConfig config, string id)
        {
            var eras = config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == id) return i;
            throw new InvalidOperationException("no era " + id);
        }

        private static long Now() { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }

        private static string Is(bool met) { return met ? "done" : "to do"; }

        private static string Coins(long money) { return (money / 100).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-IN")); }

        /// <summary>The town's state for the owner, before the file goes to the phone (US-237.T2).</summary>
        public static void Describe(Simulation sim, ulong seed, string path, int bytes, string commit)
        {
            var d = sim.Config.Game;
            var s = sim.State;
            long day = s.Clock.SimTime / 86400;
            Console.WriteLine("The playtest town, seed " + seed + ", from commit " + commit + ", " + bytes / 1024 + " KB: " + path);
            Console.WriteLine("  Game day " + day + " (" + (sim.Period / 4) + " years, season " + (sim.Period % 4) + " of the year), " + s.Finance.Reports.Count + " seasons closed. Era: " + d.Onboarding.Eras[s.Era.Current].Id + ".");
            NetWorthSnapshot worth = Reporting.NetWorth(sim);
            Console.WriteLine("  Cash " + Coins(s.Ledger.Cash) + " · savings " + Coins(worth.Deposit) + " · net worth " + Coins(worth.Total) + " · owed " + Coins(Hub.Owed(worth)) + " (debt to assets " + Hub.DebtPercent(worth) + "%).");
            if (s.Credit != null)
            {
                foreach (Loan l in s.Credit.Loans.Where(x => x.IsOpen))
                    Console.WriteLine("    Loan: " + d.Credit.Lenders[l.Lender].Id + (l.BusinessId != 0 ? " (a business's)" : "") + ", owes " + Coins(CreditRules.OwedNow(sim, l)) + ", " + l.Remaining + " seasons left, next payment " + Coins(CreditRules.NextPayment(sim, l, out _, out _)));
                Console.WriteLine("    Credit score " + s.Credit.Score);
            }
            Console.WriteLine("  People: " + (s.People == null ? 0 : s.People.Hands.Count) + " hand(s), " + (s.People == null ? 0 : s.People.Workers.Count) + " worker(s), reputation " + (s.People == null ? 0 : s.People.Reputation) + "; "
                + (s.Citizens == null ? 0 : s.Citizens.Households.Count) + " household(s) in your houses (the Village needs " + Town.Households + "), "
                + (s.Citizens == null ? 0 : s.Citizens.Constructions.Count) + " house(s) being built.");
            var crops = s.Farm.Crops.GroupBy(c => d.Farm.Crops[c.Def].Id).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key + " ×" + g.Count());
            Console.WriteLine("  Fields: " + s.Farm.Crops.Count + " sown (" + string.Join(", ", crops) + "); " + s.Land.Parcels.Count(p => p.Owned) + " parcels owned; " + s.Farm.Trees.Count + " trees.");
            Console.WriteLine("  Cattle: " + (s.Livestock == null ? 0 : s.Livestock.Animals.Count) + " animal(s). Businesses: " + (s.Businesses == null ? 0 : s.Businesses.Businesses.Count) + ". The school: " + (SchoolRules.IsOpen(sim) ? "open" : "not open") + ".");
            Console.WriteLine("  The Village's three: households " + EraRules.Households(sim) + " of " + Town.Households + ", a business's profitable seasons " + EraRules.BusinessSeasons(sim) + " of 2, the school " + (SchoolRules.IsOpen(sim) ? "open" : "not open") + ".");
            if (CityGateRules.On(sim) && TownGateRules.Met(sim))
                Console.WriteLine("  The City's four: residents " + TreasuryRules.Residents(sim) + " of " + CityGateRules.Need(sim) + ", college " + Is(CityGateRules.IsMet(sim, CityGateRules.College)) + ", hospital " + Is(CityGateRules.IsMet(sim, CityGateRules.Hospital))
                    + ", solar park " + Is(CityGateRules.IsMet(sim, CityGateRules.Solar)) + ". Your businesses: " + (s.Businesses == null || s.Businesses.Businesses.Count == 0 ? "none" : string.Join(", ", s.Businesses.Businesses.Select(b => d.Businesses.Types[b.Type].Id))) + ".");
            var milestones = MilestoneRules.State(sim)?.Reached.Select(m => m.Id + "@" + m.Period) ?? Enumerable.Empty<string>();
            if (TownGateRules.On(sim))
                Console.WriteLine("  The Town's four: residents " + TownGateRules.Residents(sim) + " of 350, jobs held by your people " + TownGateRules.JobsNow(sim) + " of 35, secondary school " + (SecondarySchoolRules.IsOpen(sim) ? "open" : "not open")
                    + ", seasons in surplus " + TownGateRules.State(sim).SurplusRun + " of 2; treasury " + Coins(sim.State.Treasury.Cash) + "; " + (sim.State.Credit?.Foreclosures ?? 0) + " foreclosure(s).");
            Console.WriteLine("  Milestones reached: " + (milestones.Any() ? string.Join(", ", milestones) : "none") + ".");
        }
    }
}
