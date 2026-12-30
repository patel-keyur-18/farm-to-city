using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using Tools.Balancer;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-358 T4 (ADR 0341): Phase 4B's commands at one instant never raise your net worth, in real Cities with prices rising as in the game.</summary>
    public partial class GateTests
    {
        /// <summary>Phase 4B's commands that touch money or what earns it.</summary>
        private static readonly string[] City4b =
        {
            "BuyShares", "SellShares", "SignContract", "RefuseOffer", "EndContract", "ChooseTitle", "LetUnit", "AnswerLease", "SetDesks", "SetOutsiders", "WidenRoad", "BuildCleaningPlant",
            "SendToCollege", "LeaveCollege", "GiveFamilyPost", "PutUpBigBuilding", "RepairBuilding",
        };

        private static Command City4bCommand(Simulation sim, long t, ulong r, int which)
        {
            int Pick(int k, int n) { return n <= 0 ? 0 : (int)Rng.Below(Rng.Next(r, (RngStream)(1040 + k), 0, 0), (ulong)n); }
            T Any<T>(IReadOnlyList<T> list, int k, T none) { return list == null || list.Count == 0 ? none : list[Pick(k, list.Count)]; }
            List<Business.Business> open = sim.State.Businesses.Businesses.Where(b => b.Status == BusinessStatus.Open).ToList();
            Business.Business b0 = Any(open, 1, null), mall = MallRules.Of(sim), it = ItFirmRules.Of(sim), cloth = open.Find(b => BusinessRules.TypeOf(sim, b).Id == "textile_mill");
            CompanyState company = Any(sim.State.Finance.Shares?.Companies, 2, null);
            TradeState trade = ExportRules.State(sim);
            List<Citizen> family = FamilyRules.Members(sim).ToList();
            long id = b0?.Id ?? 1, n = Pick(3, 4000) + 1;
            bool on = Pick(4, 2) == 0;
            switch (City4b[which])
            {
                case "BuyShares": return new BuyShares(t, company?.Id ?? "salt", n);
                case "SellShares": return new SellShares(t, company?.Id ?? "salt", company == null ? 1 : Math.Min(n, Math.Max(1, company.Shares)));
                case "SignContract": return new SignContract(t, Any(trade?.Offers, 5, null)?.Good ?? "cloth");
                case "RefuseOffer": return new RefuseOffer(t, Any(trade?.Offers, 5, null)?.Good ?? "cloth");
                case "EndContract": return new EndContract(t, Any(trade?.Contracts, 5, null)?.Good ?? "cloth");
                case "ChooseTitle": return new ChooseTitle(t, Any(TitleRules.State(sim).Choice, 6, null)?.Id ?? "green");
                case "LetUnit": return new LetUnit(t, mall?.Id ?? id, Any(mall?.Mall.Asking, 7, null)?.Id ?? 1);
                case "AnswerLease": return new AnswerLease(t, mall?.Id ?? id, Any(mall?.Mall.Tenants.Where(x => MallRules.LastSeason(sim, x)).ToList(), 8, null)?.Id ?? 1, on);
                case "SetDesks": return new SetDesks(t, it?.Id ?? id, Pick(9, 21));
                case "SetOutsiders": return new SetOutsiders(t, it?.Id ?? id, on);
                case "WidenRoad": return new WidenRoad(t, Pick(10, 6), on, on ? 0 : n * 10_000);
                case "BuildCleaningPlant": return new BuildCleaningPlant(t, cloth?.Id ?? id);
                case "SendToCollege": return new SendToCollege(t, Any(family, 11, null)?.Id ?? 1, AnyOf<ScholarSubject>(Pick(12, 9)));
                case "LeaveCollege": return new LeaveCollege(t, Any(family, 11, null)?.Id ?? 1);
                case "GiveFamilyPost": return on ? new SetFamilyWork(t, Any(family, 11, null)?.Id ?? 1, FamilyWork.Outside) : (Command)new GiveFamilyPost(t, Any(family, 11, null)?.Id ?? 1, id); // given, given up and given again
                case "PutUpBigBuilding":
                {
                    var homes = sim.State.Land.Buildings.Where(x => !x.Builders && x.TileId >= 0).Select(x => x.TileId).ToList();
                    return new PutUpBigBuilding(t, homes.Count == 0 ? 0 : homes[Pick(13, homes.Count)]);
                }
                default: return new RepairBuilding(t, Pick(14, RepairRules.Count), on);
            }
        }

        /// <summary>A City whose owner has all of it (a mill, a mall, an IT firm, an export house with its offers, shares), some seasons on; and Cities with what he doesn't come by.</summary>
        private static Simulation[] City4bTowns(int towns)
        {
            var all = new Simulation[towns];
            Runs.Each(towns, i =>
            {
                var bot = new CityOwnerBot { Way = CityWay.All };
                Simulation sim = Economy.Begin(LiveTownship(), bot, (ulong)(i + 1));
                Economy.Play(sim, bot, 140 * sim.Clock.SecondsPerSeason, null, TownshipRules.CityReached);
                Economy.Play(sim, bot, (sim.Period + 5 + i % 4) * sim.Clock.SecondsPerSeason, null);
                sim.AdvanceTo(sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason * sim.Clock.SecondsPerSeason + sim.Clock.SecondsPerSeason + 600); // just past the close: the cities' offers and the shops that ask are unanswered
                all[i] = sim;
            });
            Simulation home = FamilyCollegeTests.Town(out Citizen child); // a grown child to send to college
            CashTo(home, 5_000_000 * Money.Coin);
            Simulation post = FamilyCollegeTests.Town(out Citizen graduate); // and one who has finished, for a post in your clinic
            graduate.Education = CollegeRules.Level;
            graduate.Subject = ScholarSubject.Doctor;
            CashTo(post, 5_000_000 * Money.Coin);
            PrivateClinicKit.Open(post);
            Simulation tall = BigBuildingTests.Town(out _);
            CashTo(tall, 5_000_000 * Money.Coin);
            Simulation titles = TitleKit.Winter();
            TitleKit.State(titles).Cloth = 450_000;
            TitleKit.Clean(titles);
            ShareKit.Close(titles); // two titles to choose from
            ExportKit.Open(titles);
            Simulation mall = MallKit.City(); // a mall with units to let and names on its list
            Business.Business b = MallKit.Open(mall);
            foreach (var trade in MallRules.Def(mall, b).Trades) MallKit.Ask(mall, b, trade.Id);
            return all.Concat(new[] { home, post, tall, titles, mall }).ToArray();
        }

        // Towns built at the same time each keep their old village (it went missing from one now and then while the switch was shared).
        [Test]
        public void TownsBuiltTogether_KeepTheirOldVillage()
        {
            var households = new int[64];
            Runs.Each(households.Length, i => households[i] = (i % 2 == 0 ? LiveTownship() : Live()).Game.Township.Cohort.Households);
            Assert.That(households.Where((n, i) => i % 2 == 0), Is.All.EqualTo(30));
            Assert.That(households.Where((n, i) => i % 2 == 1), Is.All.Zero);
        }

        [Test, Category("Balance")]
        public void City4bZeroTime()
        {
            string env = Environment.GetEnvironmentVariable("FTC_SEEDS");
            int towns = env == null ? 2 : Math.Max(2, int.Parse(env) / 8);
            Simulation[] all = City4bTowns(towns);
            var failures = new ConcurrentBag<string>();
            var tally = new ConcurrentDictionary<string, int>();
            Runs.Each(all.Length, i =>
            {
                Simulation sim = all[i];
                long t = sim.State.Clock.SimTime;
                ulong seed = (ulong)(i + 1);
                for (int q = 0; q < 20; q++)
                {
                    // Every title in turn: what it adds to a price is never something to buy and sell round.
                    if (i < towns) TitleRules.State(sim).Held = q % 6 == 5 ? null : TitleRules.Defs(sim).Titles[q % 6].Id;
                    long before = Reporting.NetWorth(sim).Total, ordinary = 0, last = sim.State.Businesses.Businesses.Select(b => b.Id).DefaultIfEmpty().Max();
                    var ran = new List<string>();
                    int accepted = 0;
                    for (int c = 0; c < 600; c++)
                    {
                        ulong r = Rng.Next(seed, (RngStream)977, (ulong)q, (ulong)c);
                        // The first sequence walks all of them; then ten of them alone, then ten mixed with what they could loop with: 4A's commands, founding, selling and closing, the store and the trader.
                        Command cmd = q == 0 ? City4bCommand(sim, t, r, c % City4b.Length) : q < 10 || r % 2 == 0 ? City4bCommand(sim, t, r / 2, (int)(r / 2 % (ulong)City4b.Length))
                            : r % 8 == 1 ? Town4aVariant(sim, t, r / 8) : r % 8 == 3 ? Town4aCommand(sim, t, r / 8) : r % 8 == 5 ? TownshipCommand(sim, t, r / 8) : Trading(sim, t, r / 8);
                        long was = Reporting.NetWorth(sim).Total;
                        if (!sim.Execute(cmd).Accepted) continue;
                        accepted++;
                        long by = Reporting.NetWorth(sim).Total - was;
                        ordinary += Ordinary(cmd, by, last);
                        ran.Add(cmd.GetType().Name + " " + by);
// 4B's own commands never gain by themselves either, so none is hidden by what the others cost. (An older one may: your firm wins a tendered job, a closing sells the shelf's goods at the trader's price, cash
                        // comes back out of a business in debt, which net worth counts as nothing.)
                        if (by > Money.Coin && City4b.Contains(cmd.GetType().Name)) failures.Add("town " + seed + " sequence " + q + ": " + cmd.GetType().Name + " alone +" + by);
                        tally.AddOrUpdate(cmd.GetType().Name, 1, (k, v) => v + 1);
                    }
                    long gain = Reporting.NetWorth(sim).Total - before - ordinary;
                    if (gain > accepted) failures.Add("town " + seed + " sequence " + q + ": net worth +" + gain + " with " + accepted + " accepted: " + string.Join(", ", ran.Where(x => !x.EndsWith(" 0") && !x.Contains(" -")).Take(12)));
                }
                Assert.That(sim.State.Ledger.Reconcile(), Is.Null, "town " + seed);
                foreach (Business.Business b in sim.State.Businesses.Businesses) Assert.That(b.Ledger.Reconcile(), Is.Null, "town " + seed + " business " + b.Id);
                Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null, "town " + seed + " treasury");
            });
            TestContext.Out.WriteLine("ZEROTIME4B " + all.Length + " towns; accepted: " + string.Join(", ", tally.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + " " + k.Value)));
            string[] unreached = City4b.Where(n => !tally.ContainsKey(n)).ToArray();
            TestContext.Out.WriteLine("ZEROTIME4B not reached: " + string.Join(", ", unreached));
            Assert.That(failures.OrderBy(f => f, StringComparer.Ordinal).ToList(), Is.Empty);
            Assert.That(unreached, Is.Empty, "a command dropped out of the check");
        }

        // The store, the trader and a business's money: what a title's better price could be looped with.
        private static Command Trading(Simulation sim, long t, ulong r)
        {
            int Pick(int k, int n) { return n <= 0 ? 0 : (int)Rng.Below(Rng.Next(r, (RngStream)(1060 + k), 0, 0), (ulong)n); }
            var goods = sim.Config.Game.Market.Goods;
            string good = goods[Pick(1, goods.Count)].Id;
            long grams = (Pick(2, 200) + 1) * 1000L, id = sim.State.Businesses.Businesses.Count == 0 ? 1 : sim.State.Businesses.Businesses[Pick(3, sim.State.Businesses.Businesses.Count)].Id, money = (Pick(4, 100) + 1) * 1000 * Money.Coin;
            switch (Pick(0, 5))
            {
                case 0: return new Buy(t, good, grams);
                case 1: return new SellToTrader(t, good, grams);
                case 2: return new PutCash(t, id, money);
                case 3: return new TakeCash(t, id, money);
                default: return new CloseBusiness(t, id);
            }
        }
    }
}
