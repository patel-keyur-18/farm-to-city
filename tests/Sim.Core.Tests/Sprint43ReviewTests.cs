using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>What Sprint 43's independent review found, each held by a test.</summary>
    public class Sprint43ReviewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }

        // Your truck's small loads of a day share a trip; only what overflows one takes another.
        [Test]
        public void SmallLoadsShareATrip()
        {
            Simulation sim = Uses.Town();
            Business.Business truck = TruckKit.Open(sim);
            TruckKit.FreshSeason(sim);
            sim.AdvanceTo(Now(sim) / 86_400 * 86_400 + 86_400 + 10 * 3600);
            var hirer = new Business.Business { Id = truck.Id + 1 };
            Assert.That(TruckRules.Quote(sim, hirer, 500_000, 1_000, out int legs), Is.GreaterThan(0));
            Assert.That(legs, Is.EqualTo(1));
            TruckRules.Take(sim, legs, 500_000, 0);
            TruckRules.Quote(sim, hirer, 500_000, 1_000, out legs);
            Assert.That(legs, Is.Zero, "the lorry has room");
            TruckRules.Take(sim, legs, 500_000, 0);
            TruckRules.Quote(sim, hirer, 4_000_000, 1_000, out legs);
            Assert.That(legs, Is.EqualTo(1), "5 t in all: a second trip");
            Assert.That(truck.Trucks.LegsToday, Is.EqualTo(1));
        }

        // Spec 039 §5: the bus is not sent down a road that was never built.
        [Test]
        public void NoBusDownAnUnbuiltRoad()
        {
            Simulation sim = Uses.Town();
            Business.Business b = BusKit.Open(sim);
            sim.State.Township.LanesBuilt = 0;
            int west = BusKit.Road(sim, "west_road");
            Assert.That(sim.Execute(new SetBusRoads(Now(sim), 1 << west)).Reason, Is.EqualTo(RejectReason.RoadNotBuilt));
            Assert.That(BusRules.Has(BusRules.DefaultRoads(sim, 2), west), Is.False);
            sim.State.Township.LanesBuilt = -1;
            Ok(sim, new SetBusRoads(Now(sim), 1 << west));
            Assert.That(b.Bus.Roads, Is.EqualTo(1 << west));
        }

        // Spec 028 §3.10: your kirana takes your flour mill's atta before buying it in.
        [Test]
        public void KiranaTakesTheMillsAtta()
        {
            Simulation sim = InvoiceTests.Township();
            Business.Business kirana = KiranaTests.Open(sim);
            Ok(sim, new FoundBusiness(Now(sim), "flour_mill", HomeTile, 200_000 * Coin, false));
            Business.Business mill = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(mill.ReadyAt + 60);
            int atta = Good(sim, "atta");
            mill.Stock[atta] = 100_000;
            mill.StockCost[atta] = 1_000;
            Assert.That(ShopRules.FromYours(sim, kirana, atta, 10_000, new long[sim.Config.Game.Market.Goods.Count]), Is.EqualTo(10_000));
            Assert.That(mill.Stock[atta], Is.EqualTo(90_000));
        }

        // The household eats no grain promised under a forward contract: with all of it promised, the store loses only what spoils.
        [Test]
        public void KitchenLeavesContractedGrain()
        {
            long eating = WheatLeft(true), not = WheatLeft(false);
            Assert.That(eating, Is.EqualTo(not));
        }

        private static long WheatLeft(bool eat)
        {
            Simulation sim = Uses.Town();
            int wheat = Good(sim, "wheat");
            var goods = sim.Config.Game.Market.Goods;
            for (int i = 0; i < goods.Count; i++) if (goods[i].Edible) sim.State.Market.Stock[i] = 0;
            sim.State.Market.Stock[wheat] = 20_000;
            sim.State.Township.Contracts.Open.Add(new Contract { Id = 999, Good = "wheat", Delivery = sim.Period + 2, Quantity = 20_000 });
            Ok(sim, new SetEatFromStore(Now(sim), eat));
            sim.AdvanceTo(Now(sim) + 2 * 86_400);
            return sim.State.Market.Stock[wheat];
        }

        // ADR 0244 (owner): an ignored supplier strike hires a mill's second supplier; any other business still pays the extra.
        [Test]
        public void IgnoredStrikeAtAMill()
        {
            Simulation sim = Uses.Town();
            Business.Business mill = RiceMill.Open(sim);
            PendingEvent p = EventEngineTests.Force(sim, "supplier_strike", mill.Id);
            EventDef ev = sim.Config.Game.Events.Events[p.Def];
            Assert.That(ev.Choices[EventRules.DefaultOf(sim, p)].Id, Is.EqualTo("second"));
            long cash = mill.Ledger.Cash;
            sim.AdvanceTo(p.ExpiresAt + 2 * 86_400);
            Assert.That(sim.State.Township.Events.Waiting.Exists(x => x.Id == p.Id), Is.False, "it took its default");
            Assert.That(EventRules.CostFactor(sim, EventEffect.Inputs, mill.Id), Is.EqualTo(Fixed.One), "no extra price");
            Simulation other = Uses.Town();
            Business.Business stall = ShopTests.Shop(other, "tea_stall");
            PendingEvent q = EventEngineTests.Force(other, "supplier_strike", stall.Id);
            Assert.That(EventRules.DefaultOf(other, q), Is.Zero, "pay the extra, as before");
        }

        // ADR 0244 (owner): benefits are charged for everyone you pay, a crew included.
        [Test]
        public void BenefitsCoverTheCrew()
        {
            Simulation sim = Uses.Town();
            Business.Business mill = RiceMill.Open(sim);
            int crew = mill.Crewed.Members.Count, workers = BenefitRules.Staff(sim, mill.Id).Count;
            Assert.That(crew, Is.GreaterThan(1));
            Assert.That(BenefitRules.Headcount(sim, mill.Id), Is.EqualTo(crew + workers));
            long cash = mill.Ledger.Cash + mill.Ledger.Balance(Account.Overdraft);
            Ok(sim, new SetBenefit(Now(sim), mill.Id, Benefit.Meal, true));
            long paid = cash - (mill.Ledger.Cash + mill.Ledger.Balance(Account.Overdraft));
            Assert.That(paid, Is.EqualTo(PeopleRules.RestOfSeason(sim, BenefitRules.Cost(sim, Benefit.Meal)) * (crew + workers)));
        }

        // A hand who lapses takes their unanswered cards with them: nothing is left asking for "a former worker".
        [Test]
        public void NoCardForALapsedHand()
        {
            Simulation sim = null;
            for (ulong seed = 1; seed < 100 && (sim == null || sim.State.People.Hands.Count == 0); seed++) sim = SaveTests.Town(seed, 2);
            Hand h = sim.State.People.Hands.First(x => x.Contract == ContractState.Active);
            sim.State.People.HrEvents.Add(new HrEvent { Id = 999, Kind = HrEventKind.RaiseRequest, Place = 0, WorkerId = h.Id, At = Now(sim), Amount = 100 });
            for (int season = 0; season < 3 && h.Contract == ContractState.Active; season++)
            {
                sim.State.Ledger.Post(Now(sim), sim.Period, "x", "x", new Posting(Account.Buildings, sim.State.Ledger.Cash), new Posting(Account.Cash, -sim.State.Ledger.Cash));
                sim.AdvanceTo((Now(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 3600);
            }
            Assert.That(h.Contract, Is.Not.EqualTo(ContractState.Active), "they could not be paid");
            Assert.That(sim.State.People.HrEvents.Any(e => e.WorkerId == h.Id && e.Place == 0), Is.False);
        }
    }
}
