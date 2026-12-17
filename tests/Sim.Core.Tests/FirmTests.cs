using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A construction firm on an estate plot of a Town, built and run by a hired foreman (spec 038 §3.4).</summary>
    internal static class FirmKit
    {
        internal static Business.Business Open(Simulation sim, int size = 0, bool foreman = true)
        {
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "construction_firm", Uses.Tile(sim, "est1"), 3_000_000 * Coin, false, size: size));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (foreman) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }
    }

    /// <summary>The construction firm's pool and work (spec 038 §3.4, G14, G15, AC-9, AC-10).</summary>
    public class FirmTests
    {
        private static int FreeTile(Simulation sim)
        {
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (!sim.State.Land.Parcels[t.ParcelId].Owned || t.Terrain != Terrain.Farm || sim.State.Farm.CropOn(t.Id) != null) continue;
                Uses.Zoned(sim, t.Id, Zone.Residential);
                if (Sim.Core.People.HouseRules.Place(sim, t.Id) == RejectReason.None) return t.Id;
            }
            Assert.Fail("no tile for a house");
            return -1;
        }

        // AC-9: builders buy their acre and start building at the close, before the crew's new season is paid: the firm still serves them from the season that is closing, at 1,250 a mason-day.
        [Test]
        public void BuildersAtTheClose()
        {
            Simulation sim = Uses.Town(1);
            Business.Business b = FirmKit.Open(sim);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) - 1);
            typeof(TownshipState).GetProperty("TurnedAway").GetSetMethod(true).Invoke(sim.State.Township, new object[] { 6 });
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            BuildProject p = sim.State.Township.Projects.Single(x => x.Owner == BuildProject.Builders);
            Assert.That(p.ByFirm, Is.True, "the firm took the builders' homes");
            Assert.That(b.Firm.LastDays[FirmState.Builders], Is.EqualTo(p.Units * 20L), "drawn from the season that is closing (its pool, its books)");
            Assert.That(b.Firm.LastEarned[FirmState.Builders], Is.EqualTo(MarketRules.Indexed(sim, 1250 * Coin * p.Units * 20)));
        }

        // AC-9: the pool serves your builds at 800 a mason-day and the town's builders at 1,250, a build the firm takes goes at a third of the hours.
        [Test]
        public void Rates()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FirmKit.Open(sim);
            Assert.That(b.Firm.PoolLeft, Is.EqualTo(240), "a small firm's season of mason-days");
            BuildQuote own = ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1), theirs = ConstructionRules.Quote(sim, "family_house", BuildProject.Builders, 1);
            Assert.That((own.Firm, theirs.Firm), Is.EqualTo((true, true)));
            Assert.That(own.MasonPay, Is.EqualTo(MarketRules.Indexed(sim, 800 * Coin * 20)));
            Assert.That(theirs.MasonPay, Is.EqualTo(MarketRules.Indexed(sim, 1250 * Coin * 20)));
            Assert.That(own.Hours, Is.EqualTo(16), "48 hours of a mason's work, a third of them");
            Assert.That(own.Gang, Is.False);
        }

        // AC-9: with the pool short (G14) or empty the build is as today: townspeople masons or the district's gang, at their price and hours.
        [Test]
        public void ShortPoolFallsBack()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FirmKit.Open(sim);
            b.Firm.PoolLeft = 19;
            BuildQuote q = ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1);
            Assert.That(q.Firm, Is.False);
            Assert.That(q.FirmWhy, Is.EqualTo(FirmWhy.Short));
            Assert.That(q.FirmLeft, Is.EqualTo(19));
            Assert.That(q.Gang, Is.True);
            Assert.That(q.Hours, Is.EqualTo(72));
        }

        // The card's reasons (G16): no firm, one being built, a firm with nobody to run it.
        [Test]
        public void Reasons()
        {
            Simulation sim = Uses.Town();
            Assert.That(ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1).FirmWhy, Is.EqualTo(FirmWhy.NoFirm));
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "construction_firm", Uses.Tile(sim, "est1"), 3_000_000 * Coin, false));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1).FirmWhy, Is.EqualTo(FirmWhy.Closed), "being built");
            sim.AdvanceTo(b.ReadyAt + 60);
            Assert.That(ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1).FirmWhy, Is.EqualTo(FirmWhy.NoForeman));
            BusinessTests.Staff(sim, b);
            Assert.That(ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1).FirmWhy, Is.EqualTo(FirmWhy.Takes));
        }

        // AC-10: the council's works never pay your firm (before tenders), and never use its pool.
        [Test]
        public void NoCouncilWork()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FirmKit.Open(sim);
            foreach (BuildKindDef k in ConstructionRules.Def(sim).Kinds.Where(k => k.Work != null))
            {
                BuildQuote q = ConstructionRules.Quote(sim, k.Id, BuildProject.Town, 1);
                Assert.That((q.Firm, q.FirmWhy), Is.EqualTo((false, FirmWhy.NotForCouncil)), k.Id);
            }
            Assert.That(b.Firm.PoolLeft, Is.EqualTo(240));
        }

        // AC-9: starting your own build takes its mason-days from the pool and pays the firm; your net worth is unchanged by the payment (it is capital in your firm) and both ledgers reconcile.
        [Test]
        public void OwnBuildPaysTheFirm()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FirmKit.Open(sim);
            long cashBefore = b.Ledger.Cash;
            BuildQuote q = ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1);
            long worth = Reporting.NetWorth(sim).Total;
            int tile = FreeTile(sim);
            CommandResult r = sim.Execute(new BuildFamilyHouse(sim.State.Clock.SimTime, tile));
            Assert.That(r.Accepted, Is.True, r.Reason.ToString());
            Assert.That(b.Firm.PoolLeft, Is.EqualTo(220));
            Assert.That(b.Firm.Days[FirmState.Own], Is.EqualTo(20));
            Assert.That(b.Firm.Earned[FirmState.Own], Is.EqualTo(q.MasonPay));
            Assert.That(b.Ledger.Cash - cashBefore, Is.EqualTo(q.MasonPay - b.Haul.Paid), "the firm was paid, less the carrying of its tools and gang (spec 039 §3.4)");
            Assert.That(b.Haul.Paid, Is.GreaterThan(0));
            Assert.That(ConstructionRules.Projects(sim).Single().ByFirm, Is.True);
            Assert.That(ConstructionRules.Projects(sim).Single().Hours, Is.EqualTo(16));
            Assert.That(Reporting.NetWorth(sim).Total, Is.EqualTo(worth - b.Haul.Paid), "your worth is unchanged but for the carrying: the materials are the house's book value, the masons' part is your firm's cash (no loop, no loss)");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }

        // Save schema 32: the firm's pool and season and a build's ByFirm flag survive a save and a load exactly.
        [Test]
        public void SavesAndLoads()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FirmKit.Open(sim);
            Ok(sim, new BuildFamilyHouse(sim.State.Clock.SimTime, FreeTile(sim)));
            ulong hash = sim.State.ComputeHash();
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(hash));
            Business.Business loaded = r.State.Businesses.Find(b.Id);
            Assert.That((loaded.Firm.PoolLeft, loaded.Firm.Days[FirmState.Own]), Is.EqualTo((220L, 20L)));
            Assert.That(r.State.Township.Projects.Single().ByFirm, Is.True);
        }

        private static int MinSchema { get { return Sim.Content.ContentLoader.LoadSaves(TestContent.ReadContent("saves.json")).Save.MinSchema; } }

        // AC-9: at the close what is left of the pool goes to outside contracts at 850 a day, and the pool refills.
        [Test]
        public void CloseSellsTheRest()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FirmKit.Open(sim);
            b.Firm.PoolLeft = 200;
            long cash = b.Ledger.Cash;
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((sim.State.Clock.SimTime / season + 1) * season + 60);
            Assert.That(b.Firm.LastDays[FirmState.Outside], Is.EqualTo(200));
            Assert.That(b.Firm.LastEarned[FirmState.Outside], Is.EqualTo(MarketRules.Indexed(sim, 850 * Coin * 200)));
            Assert.That(b.Firm.PoolLeft, Is.EqualTo(240), "a new season's pool");
            Assert.That(b.Firm.Earned[FirmState.Outside], Is.Zero);
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }
    }
}
