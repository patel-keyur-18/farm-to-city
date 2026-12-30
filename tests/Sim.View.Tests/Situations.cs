using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>
    /// Seeded Phase 1 situations for the views' sweeping tests (spec 008 AC-1, AC-15): a new game, a growing farm with people and
    /// trees, the same farm ready to harvest with goods on offer, and a later game with loans and a closed season.
    /// </summary>
    public static class Situations
    {
        private const long Hour = 3600, Day = 86400;

        public static Simulation Rich(ulong seed = 42)
        {
            return ViewKit.NewGame(seed: seed, edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
        }

        internal static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        internal static long T(Simulation sim) { return sim.State.Clock.SimTime; }

        /// <summary>Potato on the well acres, a garden bed, a mango, a hut and a hand with an order.</summary>
        public static Simulation Growing()
        {
            Simulation sim = Rich();
            Ok(sim, new Sow(T(sim), 86, "potato", SeedSource.Certified, "compost"));
            Ok(sim, new Sow(T(sim), 102, "radish", SeedSource.Certified, "none"));
            GardenBed bed = sim.State.Farm.Beds[0];
            Ok(sim, new SowGarden(T(sim), bed.Id, "garden_spinach"));
            TreeSlot slot = sim.State.Land.Slots.First(s => s.Kind == SlotKind.Yard && s.TreeId == 0);
            Ok(sim, new PlantTree(T(sim), slot.Id, "mango"));
            Ok(sim, new BuildHandHut(T(sim), 119));
            for (int i = 0; i < 24 * 10 && sim.State.People.Hands.Count == 0; i++)
            {
                sim.AdvanceTo(T(sim) + Hour);
                if (sim.State.People.Applicants.Count > 0) Ok(sim, new OfferContract(T(sim), sim.State.People.Applicants[0].Id));
            }
            Assert.That(sim.State.People.Hands.Count, Is.EqualTo(1));
            Ok(sim, new SetLabourSplit(T(sim), 25));
            sim.AdvanceTo(T(sim) + 2 * Hour);
            return sim;
        }

        /// <summary>The growing farm a day and a half later: ready crops and goods on offer.</summary>
        public static Simulation Ready()
        {
            Simulation sim = Growing();
            sim.AdvanceTo(T(sim) + 30 * Hour);
            foreach (Crop c in sim.State.Farm.Crops.Where(c => c.State == CropState.Ready && c.TileId == 102).ToList())
                Ok(sim, new Harvest(T(sim), c.TileId));
            int radish = sim.Config.Game.Market.Goods.ToList().FindIndex(g => g.Id == "radish");
            if (sim.State.Market.InStore(radish) > 0) Ok(sim, new Offer(T(sim), "radish", sim.State.Market.InStore(radish) / 2));
            return sim;
        }

        /// <summary>A moneylender loan and a closed season (a report), with the events of the last away advance.</summary>
        public static Simulation Later(out IReadOnlyList<SimEvent> away)
        {
            Simulation sim = Ready();
            Ok(sim, new TakeLoan(T(sim), "moneylender", 20_000 * 100, 4));
            sim.DrainEvents();
            long next = (T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(next + 2 * Hour, AdvanceMode.Away);
            away = sim.DrainEvents();
            Assert.That(sim.State.Finance.Reports.Count, Is.GreaterThan(0));
            return sim;
        }

        /// <summary>
        /// The Hamlet with a family house (spec 014 §7): the hand alone in his hut, and Manoj's family of five in the house (his mother,
        /// his wife from another village, a son and a daughter) with his late father kept in the tree.
        /// </summary>
        public static Simulation Town()
        {
            Simulation sim = Ready();
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "hamlet") sim.State.Era.Current = i;
            Ok(sim, new BuildFamilyHouse(T(sim), HouseTile(sim)));
            sim.AdvanceTo(T(sim) + 48 * Hour);
            Building house = sim.State.Land.Buildings.Single(b => HouseRules.IsHouse(sim, b));
            CitizensState town = sim.State.Citizens;
            var x = new Household { Id = town.NextHouseholdId++, HomeId = house.Id };
            Citizen Add(string name, int age, long father = 0, long mother = 0)
            {
                int n = sim.Config.Game.People.Names.ToList().FindIndex(d => d.Id == name);
                var c = new Citizen { Id = town.NextCitizenId++, Name = new PersonName(n, sim.Config.Game.People.FamilyNames.ToList().FindIndex(f => f.Id == "negi")), Female = sim.Config.Game.People.Names[n].Female, BornSeason = CitizenRules.BornFor(sim, age),
                    HouseholdId = x.Id, Health = Fixed.One, Father = father, Mother = mother, Skill = Fixed.FromInt(40), Village = 1 };
                town.Citizens.Add(c);
                return c;
            }
            Citizen grandfather = Add("mohan", 74), grandmother = Add("kamala", 66);
            sim.State.Citizens.Depart(grandfather, CitizenGone.Died);
            grandfather.GoneAt = T(sim);
            grandfather.Spouse = grandmother.Id;
            grandmother.Spouse = grandfather.Id;
            Citizen manoj = Add("manoj", 38, grandfather.Id, grandmother.Id), sita = Add("usha", 35);
            manoj.Spouse = sita.Id;
            sita.Spouse = manoj.Id;
            Citizen ravi = Add("ravi", 12, manoj.Id, sita.Id), asha = Add("asha", 9, manoj.Id, sita.Id);
            foreach (Citizen c in new[] { manoj, sita, ravi, asha, grandmother }) x.Members.Add(c.Id);
            town.Households.Add(x);
            HouseholdRules.SetBudget(sim, x);
            return sim;
        }

        /// <summary>The Town with the founder married (spec 035): his wife, a son at school age, a grown son working outside with his wife, a daughter on the fields.</summary>
        public static Simulation Married()
        {
            Simulation sim = Town();
            Ok(sim, new SetCashForTest(T(sim), 2_00_000_00));
            Ok(sim, new Marry(T(sim), "Sita"));
            CitizensState town = sim.State.Citizens;
            Citizen Kin(bool female, int age, string name, long father)
            {
                var c = new Citizen { Id = town.NextCitizenId++, Female = female, BornSeason = CitizenRules.BornFor(sim, age), Health = Fixed.One, Father = father,
                    Mother = father == Citizen.FounderId ? FamilyRules.Wife(sim).Id : 0, HouseholdId = town.Family.Id, Village = father == Citizen.FounderId ? -1 : 2, GivenName = name, Skill = Fixed.FromInt(30) };
                town.Citizens.Add(c);
                PopulationRules.InsertMember(town.Family, c.Id);
                return c;
            }
            Citizen arjun = Kin(false, 24, "Arjun", Citizen.FounderId), meena = Kin(true, 21, null, 0);
            meena.Name = new PersonName(sim.Config.Game.People.Names.ToList().FindIndex(n => n.Female), PersonName.Founders);
            arjun.Spouse = meena.Id;
            meena.Spouse = arjun.Id;
            Kin(true, 19, "Asha", Citizen.FounderId);
            Kin(false, 8, "Kiran", Citizen.FounderId);
            Ok(sim, new SetFamilyWork(T(sim), arjun.Id, FamilyWork.Outside));
            sim.AdvanceTo(T(sim) + Day);
            return sim;
        }

        /// <summary>
        /// The ready farm as a Village with irrigation (spec 013 §3.1): the pump on the well's acres and one more, channels on 85 and 101,
        /// a borewell on 100, drip on a well acre, and a season closed so the running costs are paid.
        /// </summary>
        public static Simulation Irrigated()
        {
            Simulation sim = Ready();
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "village") sim.State.Era.Current = i;
            Ok(sim, new SetCashForTest(T(sim), 5_00_000_00));
            Ok(sim, new InstallPump(T(sim)));
            Ok(sim, new SetPumpAcres(T(sim), new[] { 86, 102, 84 }));
            Ok(sim, new BuildChannel(T(sim), 85));
            Ok(sim, new BuildChannel(T(sim), 101));
            Ok(sim, new DrillBorewell(T(sim), 100));
            Ok(sim, new LayDrip(T(sim), 86));
            sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + Hour);
            return sim;
        }

        /// <summary>The Village with both sheds, the ox plough and a tractor bought (maintenance skipped), past a close (spec 013 §3.2).</summary>
        public static Simulation Equipped()
        {
            Simulation sim = Ready();
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "village") sim.State.Era.Current = i;
            Ok(sim, new SetCashForTest(T(sim), 20_00_000_00));
            Ok(sim, new BuildShed(T(sim)));
            sim.AdvanceTo(T(sim) + 25 * Hour);
            int field = System.Linq.Enumerable.First(System.Linq.Enumerable.Range(0, sim.State.Land.Tiles.Count),
                t => Sim.Core.Livestock.LivestockRules.PlaceSecond(sim, t) == RejectReason.None);
            Ok(sim, new BuildShed(T(sim), field));
            sim.AdvanceTo(T(sim) + 25 * Hour);
            Ok(sim, new BuyMachine(T(sim), "ox_plough"));
            Ok(sim, new BuyMachine(T(sim), "tractor"));
            sim.State.Equipment.Machines[0].GraceUntil = long.MaxValue; // the plough as an older town's, unnamed (spec 044 §3.8)
            Ok(sim, new SetMachineOperator(T(sim), sim.State.Equipment.Machines[1].Id, Sim.Core.Equipment.OperatorKind.Founder)); // you drive the tractor
            Ok(sim, new SetMaintenance(T(sim), sim.State.Equipment.Machines[1].Id, false));
            sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + Hour);
            return sim;
        }

        /// <summary>
        /// The sprint-23 farm: the Equipped farm with its tractor let out to neighbours, heifers kept, a silage pit and a chaff cutter, and the
        /// pump with its solar panel (US-254 to US-257), so the Why? sweep reaches their sheets.
        /// </summary>
        public static Simulation Promises()
        {
            Simulation sim = Equipped();
            Ok(sim, new SetCashForTest(T(sim), 20_00_000_00));
            Ok(sim, new SetKeepHeifers(T(sim), true));
            Ok(sim, new BuildSilagePit(T(sim)));
            Ok(sim, new BuyChaffCutter(T(sim)));
            Ok(sim, new SetHireOut(T(sim), Sim.Core.Equipment.EquipmentRules.OfKind(sim, sim.Config.Game.Equipment.IndexOf("tractor")).Id, true));
            Ok(sim, new InstallPump(T(sim)));
            Ok(sim, new FitSolarPanel(T(sim), 1));
            sim.AdvanceTo(T(sim) + 2 * 86_400);
            sim.DrainEvents();
            return sim;
        }

        /// <summary>Your cash set to <paramref name="amount"/> (1/100 coin) with a balanced test entry.</summary>
        public static void SetCash(Simulation sim, long amount) { sim.Execute(new SetCashForTest(T(sim), amount)); }

        /// <summary>Sets cash with a balanced test entry against opening equity.</summary>
        private sealed class SetCashForTest : TimedCommand
        {
            private readonly long _amount;
            public SetCashForTest(long at, long amount) : base(at) { _amount = amount; }
            protected override CommandResult ApplyAt(Simulation sim)
            {
                long d = _amount - sim.State.Ledger.Cash;
                sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.opening", "test",
                    new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, d), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.OpeningEquity, -d));
                return CommandResult.Ok;
            }
        }

        /// <summary>An owned farm acre with nothing growing, for a family house.</summary>
        public static int HouseTile(Simulation sim)
        {
            return sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm && sim.State.Land.Parcels[t.ParcelId].Owned && sim.State.Farm.CropOn(t.Id) == null).Id;
        }

        /// <summary>The town with a flour mill founded on an empty acre (hired worker), built, and a working day gone by (spec 016).</summary>
        public static Simulation Mill()
        {
            Simulation sim = Town();
            int tile = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "flour_mill", tile, 150_000_00, false));
            Hire(sim);
            sim.AdvanceTo((T(sim) / 86_400 + 2) * 86_400 + 12 * 3600);
            return sim;
        }

        /// <summary>
        /// The newest business's worker from the board (spec 015): word sent, the most skilled townsperson hired at what they ask; with
        /// nobody in town, a commuter at skill 50 (as spec 016's stopgap took them).
        /// </summary>
        internal static void Hire(Simulation sim) { Hire(sim, sim.State.Businesses.Businesses.Last().Id); }

        internal static void Hire(Simulation sim, long id)
        {
            var b = sim.State.Businesses.Find(id);
            Ok(sim, new PostJob(T(sim), b.Id, false));
            Applicant a = sim.State.People.ApplicantsFor(b.Id).FirstOrDefault(x => x.CitizenId != 0);
            if (a != null)
            {
                Ok(sim, new OfferContract(T(sim), a.Id));
                return;
            }
            int steady = sim.Config.Game.People.IndexOfTrait("steady");
            var commuter = new Applicant { Id = sim.State.People.NextApplicantId++, Skill = 50, Trait1 = steady, Trait2 = steady, Place = b.Id };
            HiringRules.HireWorker(sim, commuter, HiringRules.OfferWage(sim, commuter, OfferLevel.Asked), 0);
        }

        /// <summary>
        /// The hiring board busy (spec 015 §7): the mill's worker let go and word sent for another (townspeople asking, then a migrant
        /// a reference was asked about), and word out for a farm hand.
        /// </summary>
        public static Simulation Board()
        {
            Simulation sim = Mill();
            var mill = sim.State.Businesses.Businesses[0];
            Ok(sim, new LetWorkerGo(T(sim), mill.Id));
            Ok(sim, new PostJob(T(sim), mill.Id, true));
            sim.AdvanceTo(T(sim) + 20 * Hour);
            Applicant migrant = sim.State.People.ApplicantsFor(mill.Id).FirstOrDefault(x => x.CitizenId == 0);
            if (migrant != null) Ok(sim, new CheckReference(T(sim), migrant.Id));
            sim.Execute(new PostJob(T(sim), 0, false));
            return sim;
        }

        /// <summary>The Township with a brick kiln founded on a free acre, a hand hired and built (US-243), the clock at the first moment it is open.</summary>
        public static Simulation Kiln()
        {
            Simulation sim = Township();
            SetCash(sim, 2_000_000 * 100);
            int tile = -1;
            foreach (Tile t in sim.State.Land.Tiles) if (tile < 0 && BusinessRules.Place(sim, t.Id) == RejectReason.None && HouseRules.HousesOn(sim, t.Id) == 0) tile = t.Id;
            Ok(sim, new FoundBusiness(T(sim), "brick_kiln", tile, 400_000 * 100, false));
            Hire(sim);
            var b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            return sim;
        }

        /// <summary>The Village with the mill and a bakery beside it (hired baker), built, a morning round gone by (spec 016 §3.9c).</summary>
        public static Simulation Bakery()
        {
            Simulation sim = Mill();
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "village") sim.State.Era.Current = i;
            int tile = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "bakery", tile, 200_000_00, false));
            Hire(sim);
            sim.AdvanceTo((T(sim) / 86_400 + 3) * 86_400 + 12 * 3600);
            return sim;
        }

        /// <summary>The bakery's town with a cattle shed (a buffalo and a cow) and a dairy, a morning round gone by (spec 016 §3.9b).</summary>
        public static Simulation Dairy()
        {
            Simulation sim = Bakery();
            Ok(sim, new BuildShed(T(sim)));
            sim.AdvanceTo(T(sim) + 25 * Hour);
            Ok(sim, new BuyAnimal(T(sim), "buffalo"));
            Ok(sim, new BuyAnimal(T(sim), "cow"));
            int tile = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "dairy", tile, 300_000_00, false));
            Hire(sim);
            sim.AdvanceTo((T(sim) / 86_400 + 3) * 86_400 + 12 * 3600);
            return sim;
        }

        /// <summary>
        /// The dairy's town with three shops (spec 017): a tea stall and a vegetable stall on the square's pitches, a sweet shop on an
        /// acre, all hired, a day of customers gone by.
        /// </summary>
        public static Simulation Shops()
        {
            Simulation sim = Dairy();
            sim.State.Market.Stock[sim.Config.Game.Market.IndexOf("potato")] += 500_000;
            Ok(sim, new FoundBusiness(T(sim), "tea_stall", 0, 100_000_00, false, null, 0));
            Hire(sim);
            Ok(sim, new FoundBusiness(T(sim), "veg_stall", 0, 100_000_00, false, null, 1));
            Hire(sim);
            int tile = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "sweet_shop", tile, 200_000_00, false));
            Hire(sim);
            sim.AdvanceTo((T(sim) / 86_400 + 3) * 86_400 + 12 * 3600);
            return sim;
        }

        /// <summary>A Township (spec 021): the treasury open, a family in town, a school open, a season closed and a gift given.</summary>
        public static Simulation Township()
        {
            Simulation sim = Town();
            var eras = sim.Config.Game.Onboarding.Eras;
            sim.State.Era.Current = eras.ToList().FindIndex(e => e.Id == "village");
            Assert.That(Sim.Core.Progress.EraRules.Unlock(sim), Is.True);
            Ok(sim, new GiveToTreasury(T(sim), 5_000 * 100));
            long next = (T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(next + 2 * Hour);
            sim.DrainEvents();
            Assert.That(sim.State.Treasury.Reports.Count, Is.GreaterThan(0));
            return sim;
        }

        /// <summary>A Township with a kirana on a pitch, marketing and khata on, and two households at its door owing it something, after a season closed (spec 028 §3.10, US-260).</summary>
        public static Simulation Kirana()
        {
            Simulation sim = Township();
            SetCash(sim, 3_000_000_00);
            Ok(sim, new FoundBusiness(T(sim), "kirana", 0, 200_000_00, false, null, 0));
            Hire(sim);
            Sim.Core.Business.Business shop = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(shop.ReadyAt + 60);
            foreach (long income in new[] { 8_000L, 15_000L })
            {
                var house = new Sim.Core.Land.Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = sim.Config.Game.Shops.SquareTile };
                sim.State.Land.Buildings.Add(house);
                var cs = sim.State.Citizens;
                var family = new Sim.Core.People.Household { Id = cs.NextHouseholdId++, HomeId = house.Id, Savings = 5_000 * 100, Income = income * 100 };
                foreach (int age in new[] { 32, 30, 6 })
                {
                    var c = new Sim.Core.People.Citizen { Id = cs.NextCitizenId++, Name = new Sim.Core.People.PersonName(0), BornSeason = Sim.Core.People.CitizenRules.BornFor(sim, age), HouseholdId = family.Id, Health = Sim.Core.Maths.Fixed.One };
                    cs.Citizens.Add(c);
                    family.Members.Add(c.Id);
                }
                cs.Households.Add(family);
            }
            Ok(sim, new SetKhata(T(sim), shop.Id, true));
            Ok(sim, new SetMarketing(T(sim), shop.Id, 2_000 * 100));
            sim.AdvanceTo((T(sim) / 86_400 + 1) * 86_400 + 18 * 3600); // a day of trade: the households take goods on credit
            Assert.That(shop.Credit.Count, Is.GreaterThan(0), "households on credit");
            long next = (T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(next + 2 * Hour); // a close: its books, the late part, the honest lines
            sim.AdvanceTo(T(sim) + 18 * 3600); // and a day more of credit under the new season
            sim.DrainEvents();
            // More accounts than its books list, so the "Showing 8 of n" line is there to be read (Phase 3 Editor check, F1).
            Sim.Core.Business.KhataAccount one = shop.Credit.First();
            while (shop.Credit.Count <= GrowthSheet.Listed) shop.Credit.Add(new Sim.Core.Business.KhataAccount { Household = one.Household, Balance = one.Balance });
            return sim;
        }

        /// <summary>A Township with a flour mill and a bakery trading on terms (spec 028 §3.1, US-123): invoices standing between them and to the village shops, one gone overdue.</summary>
        public static Simulation Invoicing()
        {
            Simulation sim = Township();
            SetCash(sim, 3_000_000_00);
            int tile = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "flour_mill", tile, 300_000_00, false));
            Hire(sim);
            int tile2 = sim.State.Land.Tiles.First(t => t.Id != tile && Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "bakery", tile2, 300_000_00, false));
            Hire(sim);
            sim.State.Market.Stock[sim.Config.Game.Market.IndexOf("wheat")] += 20_000_000;
            sim.AdvanceTo((T(sim) / 86_400 + 3) * 86_400 + 14 * 3600);
            var open = sim.State.Township.Invoices.Open;
            Assert.That(open.Count, Is.GreaterThan(0));
            open.First(i => i.Buyer != 0).Stage = Sim.Core.Business.InvoiceStage.Overdue; // the bakery's atta, long unpaid
            return sim;
        }

        /// <summary>The first applicant for the manager's post: a townsperson at once, else the first migrant to come.</summary>
        internal static Applicant ManagerApplicant(Simulation sim)
        {
            for (int i = 0; i < 24 * 10 && sim.State.People.ApplicantsFor(HiringRules.ManagerPlace).Count == 0; i++) sim.AdvanceTo(T(sim) + Hour);
            Assert.That(sim.State.People.ApplicantsFor(HiringRules.ManagerPlace), Is.Not.Empty, "nobody applied for the manager's post");
            return sim.State.People.ApplicantsFor(HiringRules.ManagerPlace).First();
        }

        /// <summary>A Township with a bakery run by a manager (spec 028 §3.2, US-124): hired, a season closed with a report, and a mill beside it that has none.</summary>
        public static Simulation Managed()
        {
            Simulation sim = Township();
            SetCash(sim, 3_000_000_00);
            int tile = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "bakery", tile, 300_000_00, false));
            Hire(sim);
            long bakery = sim.State.Businesses.Businesses.Last().Id;
            int tile2 = sim.State.Land.Tiles.First(t => t.Id != tile && Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "flour_mill", tile2, 300_000_00, false));
            Hire(sim);
            Ok(sim, new PostJob(T(sim), HiringRules.ManagerPlace, false));
            Applicant a = ManagerApplicant(sim);
            Ok(sim, new LetWorkerGo(T(sim), bakery)); // he works it himself
            Ok(sim, new HireManager(T(sim), a.Id, bakery, OfferLevel.High));
            sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 2 * Hour);
            Assert.That(sim.State.People.Workers.Any(w => w.IsManager && w.Mgr.ReportPeriod != 0), Is.True, "he reported at the close");
            return sim;
        }

        /// <summary>A Township whose bakery has an investor (a share he can buy back) and whose mill has offers waiting: an investor's, a partner's and a rival's (spec 028 §3.4, US-247).</summary>
        public static Simulation Owned()
        {
            Simulation sim = Managed();
            // US-244: a tuition centre with pupils, a family of yours (two children, three seasons sat) beside the old village's.
            int tile3 = sim.State.Land.Tiles.First(t => Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None).Id;
            Ok(sim, new FoundBusiness(T(sim), "tuition", tile3, 300_000_00, false));
            Hire(sim);
            Sim.Core.Business.Business centre = sim.State.Businesses.Businesses.Last();
            Ok(sim, new FoundBusiness(T(sim), "restaurant", 0, 300_000_00, false, null, 0)); // US-246: a restaurant on a pitch in the square, built beside the centre
            Hire(sim);
            Sim.Core.Business.Business diner = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(System.Math.Max(centre.ReadyAt, diner.ReadyAt) + 60);
            Sim.Core.People.CitizensState cs = sim.State.Citizens;
            var family = new Sim.Core.People.Household { Id = cs.NextHouseholdId++, HomeId = 0, Savings = 500_000 * 100, Schooling = 4 * 800 * 100 };
            foreach (int age in new[] { 35, 33, 9, 12 })
            {
                var c = new Sim.Core.People.Citizen { Id = cs.NextCitizenId++, Name = new Sim.Core.People.PersonName(0), BornSeason = Sim.Core.People.CitizenRules.BornFor(sim, age), HouseholdId = family.Id, Health = Sim.Core.Maths.Fixed.One, TuitionSeasons = age < 18 ? 3 : 0 };
                cs.Citizens.Add(c);
                family.Members.Add(c.Id);
            }
            cs.Households.Add(family);
            centre.Stars = Sim.Core.Maths.Fixed.FromInt(4);
            Sim.Core.Business.TuitionRules.Enrol(sim, centre);
            centre.TuitionFees = 2_400 * 100;
            Ok(sim, new BuyMachine(T(sim), "tempo")); // US-245: a tempo in the shed
            foreach (Sim.Core.People.Household h in sim.State.Citizens.Households) { h.Income = 40_000 * 100; h.Leisure = 5_700 * 100; } // the households' leisure to eat out on
            sim.AdvanceTo(T(sim) / 86_400 * 86_400 + 15 * 3600); // lunch is served
            Assert.That(diner.SeasonServed, Is.GreaterThan(0), "the restaurant served diners at lunch");

            Sim.Core.Business.Business bakery = sim.State.Businesses.Businesses.First(b => Sim.Core.Business.BusinessRules.TypeOf(sim, b).Id == "bakery");
            Sim.Core.Business.Business mill = sim.State.Businesses.Businesses.First(b => Sim.Core.Business.BusinessRules.TypeOf(sim, b).Id == "flour_mill");
            Sim.Core.Business.ExitState x = sim.State.Township.Exit;
            Sim.Core.Business.DealOffer Add(Sim.Core.Business.DealKind kind, Sim.Core.Business.Business b, int pct, long coins, long who)
            {
                var o = new Sim.Core.Business.DealOffer { Id = x.NextOfferId++, Kind = kind, BusinessId = b.Id, Who = who, Share = Sim.Core.Maths.Fixed.FromRatio(pct, 100), Cash = coins * 100, RaisedAt = T(sim), ExpiresAt = T(sim) + 48 * 3600 };
                x.Offers.Add(o);
                return o;
            }
            Ok(sim, new AcceptDeal(T(sim), Add(Sim.Core.Business.DealKind.Investor, bakery, 15, 43_500, 0).Id));
            bakery.Stakes[0].Period -= 5; // five seasons ago: it can be bought back
            bakery.Stakes[0].Paid = 2_130 * 100;
            foreach (Sim.Core.People.Household h in sim.State.Citizens.Households) h.Savings = 500_000 * 100;
            Add(Sim.Core.Business.DealKind.Investor, mill, 20, 71_550, 2);
            Add(Sim.Core.Business.DealKind.Partner, mill, 20, 28_800, sim.State.Citizens.Households[0].Id);
            Add(Sim.Core.Business.DealKind.BuyOut, bakery, 104, 341_000, 1);
            // US-258: benefits on the bakery and the farm, the grid on, the bakery on a night shift and the mill offered one.
            Ok(sim, new SetBenefit(T(sim), bakery.Id, Sim.Core.People.Benefit.Meal, true));
            Ok(sim, new SetBenefit(T(sim), bakery.Id, Sim.Core.People.Benefit.Leave, true));
            sim.State.Township.UtilitiesBuilt |= 1 << Sim.Core.Definitions.UtilityDef.Grid;
            bakery.ShortDays = 0b11;
            mill.ShortDays = 0b111;
            bakery.ShortDays = 0b111;
            Ok(sim, new SetNightShift(T(sim), bakery.Id, true));
            return sim;
        }

        /// <summary>The Township with its works built and land in use: the clinic and quarters, the civic works, and three bought parcels leased, zoned and listed (spec 023, 024).</summary>
        /// <summary>The built Township with a card waiting for every kind of event, and some answered (US-154).</summary>
        public static Simulation Events()
        {
            Simulation sim = TownshipBuilt();
            Sim.Core.Town.EventsState st = Sim.Core.Town.EventRules.State(sim);
            Sim.Core.Definitions.EventsDef defs = sim.Config.Game.Events;
            long hh = sim.State.Citizens.Households[0].Id, hh2 = sim.State.Citizens.Households.Count > 1 ? sim.State.Citizens.Households[1].Id : hh;
            st.Waiting.Clear();
            for (int i = 0; i < defs.Events.Count; i++)
            {
                if (defs.Events[i].Disaster && i != defs.IndexOf("fire")) continue;
                Sim.Core.Town.EventRules.Raise(sim, st, i, defs.Events[i].Id == "wedding" || defs.Events[i].Id == "dispute" ? hh : 0, hh2, 0, sim.State.Clock.SimTime, defs.Events[i].Major);
            }
            st.History.Add(new Sim.Core.Town.EventRecord(defs.IndexOf("heatwave"), 1, false, sim.State.Clock.SimTime - 3 * Day, -24_000, 0));
            st.History.Add(new Sim.Core.Town.EventRecord(defs.IndexOf("fuel_spike"), 0, true, sim.State.Clock.SimTime - 9 * Day, 0, 0));
            return sim;
        }

        /// <summary>The Township with a hill parcel (rh6) bought beside the acres you own, an apple orchard bearing on one acre and a guava orchard on the other (US-147, Preview 15).</summary>
        public static Simulation Hills()
        {
            Simulation sim = TownshipBuilt();
            MapDef map = sim.Config.Game.Map;
            int parcel = map.IndexOfParcel("rh8");
            foreach (int t in map.Parcels[parcel].Tiles) // the acres beside it become yours, as a run of purchases would
                foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int n = map.TileAt(map.X(t) + dx, map.Y(t) + dy);
                    if (n >= 0 && map.Parcels[sim.State.Land.Tiles[n].ParcelId].Opens != "hills") sim.State.Land.Parcels[sim.State.Land.Tiles[n].ParcelId].Owned = true;
                }
            Ok(sim, new BuyParcel(T(sim), "rh8"));
            Ok(sim, new PlantOrchard(T(sim), map.Parcels[parcel].Tiles[0], "apple"));
            Ok(sim, new PlantOrchard(T(sim), map.Parcels[parcel].Tiles[1], "guava"));
            return sim;
        }

        /// <summary>The Township with crop insurance on, the property and a tea stall's policies covering, and the last claims (spec 027 §7): every insurance sheet and Why? in one place.</summary>
        public static Simulation Insured()
        {
            Simulation sim = TownshipBuilt();
            Sim.Core.Town.InsuranceState st = Sim.Core.Town.InsuranceRules.State(sim);
            string tea = Sim.Core.Business.BusinessRules.Defs(sim).Types.First(t => t.Kind == Sim.Core.Definitions.ShopKind.Chai).Id;
            Ok(sim, new FoundBusiness(T(sim), tea, 0, 60_000 * 100, true, null, 0));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            b.Status = Sim.Core.Business.BusinessStatus.Open;
            b.ReadyAt = T(sim);
            Ok(sim, new Sim.Core.Commands.SetCropInsurance(T(sim), true));
            st.Property.On = true;
            st.Property.PaidSeason = sim.Period;
            Sim.Core.Town.Policy bp = st.BusinessPolicyOrNew(b.Id);
            bp.On = true;
            bp.PaidSeason = sim.Period;
            int fire = sim.Config.Game.Events.IndexOf("fire") + 1, hail = sim.Config.Game.Events.IndexOf("hailstorm") + 1, strike = sim.Config.Game.Events.IndexOf("supplier_strike") + 1;
            long house = sim.State.Land.Buildings.First(x => x.Owner == 0 && x.TileId >= 0 && x.Cost > 0).Id;
            int wheat = sim.Config.Game.Farm.IndexOfCrop("wheat");
            st.Claims.Add(new Sim.Core.Town.Claim(Sim.Core.Town.Claim.CropPolicy, hail, wheat, 4_896_00, T(sim) - 3 * Day, 0, 28_800_00, 63));
            st.Claims.Add(new Sim.Core.Town.Claim(Sim.Core.Town.Claim.PropertyPolicy, fire, house, 12_600_00, T(sim) - 2 * Day, 0, 14_000_00, 90));
            st.Claims.Add(new Sim.Core.Town.Claim(Sim.Core.Town.Claim.BusinessPolicy, fire, b.Id, 16_100_00, T(sim) - Day, 2, 14_000_00, 90));
            st.Claims.Add(new Sim.Core.Town.Claim(Sim.Core.Town.Claim.BusinessPolicy, strike, b.Id, 6_000_00, T(sim) - Day / 2, 3, 35_000_00, 80));
            return sim;
        }

        /// <summary>The Township with the trader's offers (wheat, maize), a contract running (rice, 300 of 800 kg in, the price risen), one waiting and one settled (spec 027 §7): every contract sheet and Why? in one place.</summary>
        public static Simulation Contracted()
        {
            Simulation sim = TownshipBuilt();
            Sim.Core.Town.ContractsState st = Sim.Core.Town.ContractRules.State(sim);
            int next = (int)((sim.Period + 1) % 4);
            Sim.Core.Town.Contract Make(string good, long kg, long delivery)
            {
                int g = sim.Config.Game.Market.IndexOf(good);
                Sim.Core.Maths.Fixed expected = Sim.Core.Town.ContractRules.Expected(sim, g, (int)(delivery % 4));
                return new Sim.Core.Town.Contract { Id = st.NextId++, Good = good, Quantity = kg * 1000, Expected = expected, Price = Sim.Core.Town.ContractRules.OfferPrice(sim, expected), Delivery = delivery };
            }
            Sim.Core.Town.ContractsState.Add(st.HarvestLast, "wheat", 1_000_000);
            Sim.Core.Town.ContractsState.Add(st.HarvestLast, "maize", 800_000);
            st.Offers.Add(Make("wheat", 400, sim.Period + 1));
            st.Offers.Add(Make("maize", 300, sim.Period + 1));
            Sim.Core.Town.Contract run = Make("rice", 800, sim.Period);
            run.Filled = 300_000;
            run.Gain = -1_200_00;
            run.Samples = 3;
            run.FloorSum = (run.Price + Sim.Core.Maths.Fixed.FromInt(2)) * Sim.Core.Maths.Fixed.FromInt(3);
            st.Open.Add(run);
            st.Open.Add(Make("potato", 500, sim.Period + 1));
            st.History.Add(new Sim.Core.Town.ContractRecord("wheat", 400_000, 400_000, run.Price, sim.Period - 1, 0, 1_800_00));
            st.History.Add(new Sim.Core.Town.ContractRecord("mustard", 300_000, 100_000, run.Price, sim.Period - 2, 2_400_00, -1_000_00));
            return sim;
        }

        /// <summary>
        /// The secondary school open on its plot with three teenagers at it (spec 036 §3.6, US-313): one aged to finish, one too old, one in the old
        /// village's count; the treasury paid its share.
        /// </summary>
        public static Simulation Secondary()
        {
            Simulation sim = Township();
            Ok(sim, new SetCashForTest(T(sim), 600_000_000_00));
            Ok(sim, new GiveToTreasury(T(sim), 2_000_000 * 100));
            Sim.Core.People.Household x = sim.State.Citizens.Households[0];
            foreach (int age in new[] { 13, 15, 17 })
            {
                var c = new Sim.Core.People.Citizen { Id = sim.State.Citizens.NextCitizenId++, Name = new Sim.Core.People.PersonName(0), BornSeason = Sim.Core.People.CitizenRules.BornFor(sim, age), HouseholdId = x.Id, Health = Sim.Core.Maths.Fixed.One, Education = 1 };
                sim.State.Citizens.Citizens.Add(c);
                x.Members.Add(c.Id);
            }
            Ok(sim, new CommissionWorks(T(sim), "secondary_school"));
            sim.AdvanceTo(T(sim) + 4 * 24 * Hour);
            sim.DrainEvents();
            Assert.That(Sim.Core.Town.SecondarySchoolRules.IsOpen(sim), Is.True);
            return sim;
        }

        public static Simulation TownshipBuilt()
        {
            Simulation sim = Township();
            Ok(sim, new SetCashForTest(T(sim), 600_000_000_00));
            Ok(sim, new GiveToTreasury(T(sim), 5_000_000 * 100));
            typeof(Sim.Core.Town.RoadState).GetProperty("Status").GetSetMethod(true).Invoke(sim.State.Township.Road, new object[] { Sim.Core.Town.RoadStatus.Built }); // the petition needs households a Situation doesn't have
            Ok(sim, new BuildClinic(T(sim)));
            Ok(sim, new BuildDoctorQuarters(T(sim)));
            sim.AdvanceTo(T(sim) + 72 * Hour);
            for (int civic = 0; civic < 3; civic++) sim.Execute(new CommissionWorks(T(sim), Sim.Core.Town.CivicRules.Def(sim, civic).Work));
            sim.AdvanceTo(T(sim) + 72 * Hour);
            var bought = new List<string>();
            for (int pass = 0; pass < 3 && bought.Count < 3; pass++) // each purchase can make the next acre adjacent
                foreach (ParcelDef p in sim.Config.Game.Map.Parcels)
                {
                    int id = sim.Config.Game.Map.IndexOfParcel(p.Id);
                    if (bought.Count == 3 || !p.ForSale || sim.State.Land.Parcels[id].Owned || !Sim.Core.Town.ZoningRules.Serviced(sim, id) || !LandSystem.IsAdjacentToOwned(sim, id)) continue;
                    if (sim.Execute(new BuyParcel(T(sim), p.Id)).Accepted) bought.Add(p.Id);
                }
            Assert.That(bought.Count, Is.EqualTo(3));
            Ok(sim, new LeaseOutLand(T(sim), bought[0]));
            Ok(sim, new ZoneParcel(T(sim), bought[1]));
            Ok(sim, new ListParcel(T(sim), bought[2]));
            sim.AdvanceTo(T(sim) + 3 * Day);
            sim.DrainEvents();
            Assert.That(sim.State.Land.Parcels[sim.Config.Game.Map.IndexOfParcel(bought[0])].Leased, Is.True);
            return sim;
        }

        /// <summary>
        /// A Town with its industrial estate open (spec 036 §3.5), land uses on: plot 1 bought with a brick kiln on it, plot 2 leased and empty,
        /// plot 3 bought and empty, the rest free.
        /// </summary>
        public static Simulation Estate()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 5_000_000_00);
            Ok(sim, new BuyEstatePlot(T(sim), "est1"));
            Ok(sim, new FoundBusiness(T(sim), "brick_kiln", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("est1")].Tiles[0], 400_000_00, false));
            Ok(sim, new LeaseEstatePlot(T(sim), "est2"));
            Ok(sim, new BuyEstatePlot(T(sim), "est3"));
            return sim;
        }

        /// <summary>A Town with a small rice and oil mill on an estate plot, a head miller hired, and a few days milled (spec 038, US-304).</summary>
        public static Simulation RiceMill()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 5_000_000_00);
            Ok(sim, new BuyEstatePlot(T(sim), "est1"));
            Ok(sim, new FoundBusiness(T(sim), "rice_oil_mill", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("est1")].Tiles[0], 3_000_000_00, false));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            Hire(sim);
            for (int day = 0; day < 5; day++) // a calm week: no strike or fire from the town's events decides what the tests read
            {
                sim.AdvanceTo(b.ReadyAt + (day + 1) * 86_400);
                sim.State.Township.Events.Effects.Clear();
            }
            return sim;
        }

        /// <summary>A Town with a small construction firm on an estate plot, a foreman hired, parcel e1 bought and zoned, and a house built to sell on it (spec 038, US-305).</summary>
        public static Simulation Firm()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 5_000_000_00);
            Ok(sim, new BuyEstatePlot(T(sim), "est1"));
            Ok(sim, new FoundBusiness(T(sim), "construction_firm", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("est1")].Tiles[0], 3_000_000_00, false));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            Hire(sim);
            sim.AdvanceTo(b.ReadyAt + 3600);
            Ok(sim, new BuyParcel(T(sim), "e1"));
            int tile = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("e1")].Tiles[0];
            Ok(sim, new ZoneParcel(T(sim), "e1"));
            return sim;
        }

        /// <summary>
        /// Sprint 45's Town (spec 041 §3.8, §3.9, US-167): the firm open, the town's cash in the treasury, a conflict score of 55 with one scandal this term unseen and an inquiry's held grant,
        /// and a poll's count waiting.
        /// </summary>
        public static Simulation Tenders()
        {
            Simulation sim = Firm();
            sim.State.Treasury.Ledger.Post(T(sim), sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 2_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -2_000_000_00));
            sim.AdvanceTo(T(sim) + 3600);
            Sim.Core.Town.PoliticsState p = sim.State.Township.Politics;
            void Set(string name, object value) { typeof(Sim.Core.Town.PoliticsState).GetProperty(name).GetSetMethod(true).Invoke(p, new[] { value }); }
            Set("Conflict", 72); Set("TermScandals", 1); Set("ScandalUnseen", true); Set("ScandalScore", 72); Set("ScandalInquiry", true); Set("HoldNextGrant", true);
            Sim.Core.Town.TownLifeRules.State(sim).Read = true;
            Sim.Core.Town.TownLifeRules.State(sim).Approval = Fixed.FromInt(55);
            sim.DrainEvents();
            return sim;
        }

        /// <summary>
        /// Sprint 45's hostile council (spec 041 §3.10, US-311): the tenders' Town with the Monsoon revision open, approval 55, and an ignored petition standing as a protest.
        /// </summary>
        public static Simulation Council()
        {
            Simulation sim = Tenders();
            Sim.Core.Town.PoliticsState p = sim.State.Township.Politics;
            typeof(Sim.Core.Town.PoliticsState).GetProperty("Mood").GetSetMethod(true).Invoke(p, new object[] { Sim.Core.Definitions.CouncilMood.Hostile });
            sim.State.Treasury.Window = Sim.Core.Town.BudgetWindow.Revise;
            sim.State.Treasury.WindowSeen = false;
            for (int i = 0; i < 8; i++) // families with no community hall to go to: the protest's people
            {
                var house = new Sim.Core.Land.Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = sim.Config.Game.Shops.SquareTile };
                sim.State.Land.Buildings.Add(house);
                var cs = sim.State.Citizens;
                var family = new Sim.Core.People.Household { Id = cs.NextHouseholdId++, HomeId = house.Id, Savings = 5_000 * 100, Income = 8_000 * 100 };
                foreach (int age in new[] { 32, 30, 6 })
                {
                    var c = new Sim.Core.People.Citizen { Id = cs.NextCitizenId++, Name = new Sim.Core.People.PersonName(0), BornSeason = Sim.Core.People.CitizenRules.BornFor(sim, age), HouseholdId = family.Id, Health = Sim.Core.Maths.Fixed.One };
                    cs.Citizens.Add(c);
                    family.Members.Add(c.Id);
                }
                cs.Households.Add(family);
            }
            Sim.Core.Town.TownLifeState life = Sim.Core.Town.TownLifeRules.State(sim);
            life.Petitions.Add(new Sim.Core.Town.TownPetition { Id = 77, Topic = Sim.Core.Definitions.PetitionDef.Hall, Side = 1, Households = 5, RaisedClose = 0, Status = Sim.Core.Town.PetitionStatus.Open, Protest = true, ProtestClose = life.Closes });
            sim.DrainEvents();
            return sim;
        }

        /// <summary>The Town with the grid built and a small food plant open, a head hired and two days settled (spec 042, US-162).</summary>
        public static Simulation Plant()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 5_000_000_00);
            var ts = sim.State.Township;
            typeof(Sim.Core.Town.TownshipState).GetProperty("UtilitiesBuilt").GetSetMethod(true).Invoke(ts, new object[] { ts.UtilitiesBuilt | (1 << Sim.Core.Definitions.UtilityDef.Grid) });
            Ok(sim, new BuyEstatePlot(T(sim), "est1"));
            Ok(sim, new FoundBusiness(T(sim), "food_plant", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("est1")].Tiles[0], 4_000_000_00, false));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            Hire(sim);
            sim.AdvanceTo(b.ReadyAt + 3600);
            for (int day = 0; day < 10 && b.Plant.Last.OwnTotal + b.Plant.Last.BoughtTotal == 0; day++) sim.AdvanceTo((T(sim) / 86_400 + 1) * 86_400 + 19 * 3600 + 60); // a day the town's events shut it settles nothing
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A City with the grid and the solar park working and a textile mill open on a two-acre plot, a head hired and a day settled (spec 050, US-353).</summary>
        public static Simulation Textile(int size = 0)
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 30_000_000_00);
            var ts = sim.State.Township;
            typeof(Sim.Core.Town.TownshipState).GetProperty("UtilitiesBuilt").GetSetMethod(true).Invoke(ts, new object[] { ts.UtilitiesBuilt | (1 << Sim.Core.Definitions.UtilityDef.Grid) });
            ts.Solar.Status = Sim.Core.Town.DistrictBuildStatus.Open;
            sim.State.Treasury.Condition[5] = Sim.Core.Maths.Fixed.One;
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "city");
            Ok(sim, new BuyEstatePlot(T(sim), "est1"));
            Ok(sim, new FoundBusiness(T(sim), "textile_mill", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("est1")].Tiles[0], 12_000_000_00, false, size: size));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            Hire(sim);
            sim.AdvanceTo(b.ReadyAt + 3600);
            for (int day = 0; day < 10 && b.Plant.Last.OwnTotal + b.Plant.Last.BoughtTotal == 0; day++) sim.AdvanceTo((T(sim) / 86_400 + 1) * 86_400 + 19 * 3600 + 60);
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A City with a mall open on the town's plot, nobody in it yet and eight names asking (spec 051, US-354).</summary>
        public static Simulation NewMall()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 30_000_000_00);
            Ok(sim, new FoundBusiness(T(sim), "veg_stall", 0, 200_000_00, false, null, Sim.Core.Business.ShopRules.FreePitch(sim)));
            Hire(sim);
            var ts = sim.State.Township;
            typeof(Sim.Core.Town.TownshipState).GetProperty("UtilitiesBuilt").GetSetMethod(true).Invoke(ts, new object[] { ts.UtilitiesBuilt | (1 << Sim.Core.Definitions.UtilityDef.Grid) | (1 << Sim.Core.Definitions.UtilityDef.Tower) });
            ts.Solar.Status = Sim.Core.Town.DistrictBuildStatus.Open;
            sim.State.Treasury.Condition[5] = Sim.Core.Maths.Fixed.One;
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "city");
            Sim.Core.Tests.BigTown.Fill(sim, 1200);
            Ok(sim, new FoundBusiness(T(sim), "mall", -1, 2_500_000_00, false));
            sim.AdvanceTo(sim.State.Businesses.Businesses.Last().ReadyAt + 2 * 3600);
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A City with a large textile mill and an export house open on the town's plot, its first season done, and with a contract for 28,000 m of cloth a day and a half into the next (spec 052 §3.1, US-356).</summary>
        public static Simulation ExportHouse(bool contract = true)
        {
            Simulation sim = Textile(2);
            SetCash(sim, 30_000_000_00);
            Ok(sim, new FoundBusiness(T(sim), "export_house", -1, 1_500_000_00, false));
            var b = sim.State.Businesses.Businesses.Last();
            Hire(sim, b.Id);
            sim.AdvanceTo(b.ReadyAt + 3600);
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((T(sim) / season + 1) * season + 3600);
            sim.State.Township.Events.Waiting.Clear();
            sim.State.Township.Events.Effects.Clear();
            int cloth = sim.Config.Game.Market.IndexOf("cloth");
            Sim.Core.Business.ExportRules.MadeOf(sim, cloth).Last = 112_000;
            Sim.Core.Business.ExportRules.State(sim).Offers.Clear();
            if (contract) Sim.Core.Business.ExportRules.State(sim).Contracts.Add(new Sim.Core.Business.SeasonContract { Good = "cloth", Amount = 28_000, From = sim.Period, Prices = Enumerable.Range(0, 4).Select(k => Sim.Core.Business.ExportRules.Price(sim, cloth, k, 0)).ToArray() });
            sim.AdvanceTo(T(sim) + 37 * 3600);
            sim.State.Township.Events.Waiting.Clear();
            sim.State.Township.Events.Effects.Clear();
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A City of 1,200 with its six roads paved, the village lane busy and money in the treasury (spec 053 §3.5, US-328).</summary>
        public static Simulation Traffic()
        {
            Simulation sim = NewMall();
            sim.State.Township.LanesBuilt = -1;
            sim.State.Township.Politics.NextPoll = long.MaxValue / 2;
            sim.State.Treasury.Ledger.Post(T(sim), sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 2_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -2_000_000_00));
            Sim.Core.Town.RoadWayRules.Mend(sim);
            for (int i = 0; i < Sim.Core.Town.RoadWayRules.Count(sim); i++) if (!Sim.Core.Town.RoadWayRules.Paved(sim, i)) Sim.Core.Town.RoadWayRules.SetPaved(sim, i, false);
            Sim.Core.Town.RoadWayRules.Of(sim, 1).Traffic = Sim.Core.Town.TrafficRules.Busy;
            var far = new Sim.Core.Land.Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = Sim.Core.Town.RoadWayRules.Def(sim).Roads[5].Tiles[2], Owner = 1 };
            sim.State.Land.Buildings.Add(far);
            foreach (var x in sim.State.Citizens.Households) if (Sim.Core.Town.TrafficRules.People(sim)[1] > 450) x.HomeId = far.Id; // the big town's homes nearly all stand by the lane
            sim.DrainEvents();
            return sim;
        }

        /// <summary>
        /// The share market some days on (spec 053, US-357): shares of four companies at the preview's prices, a loan, a flood that moved the lorries today. With
        /// <paramref name="bad"/>, the cement company is in trouble and the computers have failed.
        /// </summary>
        public static Simulation Shares(bool bad = false)
        {
            Simulation sim = NewMall();
            SetCash(sim, 5_000_000_00);
            sim.State.Township.Politics.NextPoll = long.MaxValue / 2;
            sim.State.Township.Events.StartedAt = T(sim) + 40 * 86400;
            foreach (var (id, n) in new[] { ("salt", 1_900L), ("foods", 800L), ("cement", 500L), ("computers", 700L) }) Ok(sim, new BuyShares(T(sim), id, n));
            long season = sim.Clock.SecondsPerSeason;
            sim.State.Township.Events.Waiting.Clear();
            sim.AdvanceTo((T(sim) / season + 1) * season + 45 * 3600);
            foreach (Sim.Core.Finance.CompanyState c in sim.State.Finance.Shares.Companies)
            {
                long p = c.Id == "salt" ? 10_420 : c.Id == "power" ? 9_860 : c.Id == "foods" ? 11_235 : c.Id == "lorries" ? 9_140 : c.Id == "cement" ? 12_140 : 13_175;
                c.Price = Fixed.FromRatio(p, 100);
                c.Past.Clear();
                c.Past.AddRange(new[] { 9_910L, 10_090, 9_870, 9_980, 10_190, c.Id == "lorries" ? 9_980 : p - 42, p });
            }
            Sim.Core.Finance.CompanyState lorries = Sim.Core.Finance.ShareRules.Of(sim, "lorries");
            lorries.News = "flood"; lorries.NewsDay = sim.State.Finance.Shares.Day; lorries.NewsMove = -798;
            SetCash(sim, 700_000_00);
            Sim.Core.Finance.CreditSystem.Create(sim, 0, 112_000_00, 4);
            if (bad)
            {
                Sim.Core.Finance.CompanyState cement = Sim.Core.Finance.ShareRules.Of(sim, "cement"), computers = Sim.Core.Finance.ShareRules.Of(sim, "computers");
                cement.Before = cement.Price; cement.Price = Fixed.FromRatio(6_070, 100); cement.Past[cement.Past.Count - 1] = 6_070; cement.Status = Sim.Core.Finance.CompanyStatus.Trouble;
                cement.News = Sim.Core.Finance.ShareRules.Warned; cement.NewsDay = sim.State.Finance.Shares.Day; cement.NewsMove = -6_070;
                computers.Before = computers.Price; computers.Status = Sim.Core.Finance.CompanyStatus.Gone; computers.LostShares = computers.Shares; computers.LostPaid = 9_222_50; computers.Shares = computers.Held = computers.Paid = 0;
            }
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A City a year old in its Autumn (spec 053 §3.4, US-165): the year's cloth and contracts as on the preview, and its title (or none, or two to choose from).</summary>
        public static Simulation Titled(string held = null, bool choose = false)
        {
            Simulation sim = NewMall();
            sim.State.Era.UnlockedAt = T(sim) - 9 * sim.Clock.SecondsPerSeason;
            Sim.Core.Town.TitleState t = Sim.Core.Town.TitleRules.State(sim);
            t.NewYear();
            t.Cloth = 142_000;
            t.Crops = 310_000_00;
            t.Trade = 4_120_000_00;
            t.Environment = Fixed.FromInt(134);
            t.Closes = 2;
            t.Held = held;
            if (choose)
            {
                t.Choice.Add(new Sim.Core.Town.TitleEarned { Id = "green", Got = 85, Percent = 106 });
                t.Choice.Add(new Sim.Core.Town.TitleEarned { Id = "learning", Got = 306, Percent = 102 });
            }
            sim.DrainEvents();
            return sim;
        }

        /// <summary>The same export house a season later (spec 052, US-168): a full season behind it with one city, a short one with another, an offer waiting, a contract signed and one behind.</summary>
        public static Simulation Trade()
        {
            Simulation sim = ExportHouse();
            var ex = Sim.Core.Business.ExportRules.State(sim);
            Ok(sim, new PutCash(T(sim), Sim.Core.Business.ExportRules.Of(sim).Id, 2_000_000_00));
            int rice = sim.Config.Game.Market.IndexOf("rice_milled"), oil = sim.Config.Game.Market.IndexOf("mustard_oil"), chips = sim.Config.Game.Market.IndexOf("chips");
            Sim.Core.Definitions.CityDef Hill = Sim.Core.Business.ExportRules.Def(sim).For(rice);
            Sim.Core.Maths.Fixed[] Prices(int good) { return Enumerable.Range(0, 4).Select(k => Sim.Core.Business.ExportRules.Price(sim, good, k, 0)).ToArray(); }
            ex.SetTrust(Hill.Id, 6);
            ex.Contracts[0].Delivered = 28_000;
            ex.Contracts.Add(new Sim.Core.Business.SeasonContract { Good = "rice_milled", Amount = 35_100_000, Delivered = 30_000_000, From = sim.Period - 1, Prices = Prices(rice) });
            sim.State.Township.Events.Effects.Clear();
            sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 3600);
            foreach (var m in new[] { (chips, 24_000_000L), (oil, 25_200_000L) }) { Sim.Core.Business.ExportRules.Made(sim, m.Item1, 1); Sim.Core.Business.ExportRules.MadeOf(sim, m.Item1).Last = m.Item2; }
            ex.Offers.Clear();
            ex.Offers.Add(new Sim.Core.Business.TradeOffer { Good = "chips", Amount = 6_000_000, Prices = Prices(chips) });
            ex.Contracts.Add(new Sim.Core.Business.SeasonContract { Good = "mustard_oil", Amount = 6_300_000, From = sim.Period + 1, Prices = Prices(oil) });
            sim.State.Township.Events.Waiting.Clear();
            sim.State.Township.Events.Effects.Clear();
            sim.AdvanceTo(T(sim) + 2 * 86_400 + 10 * 3600);
            sim.State.Township.Events.Waiting.Clear();
            sim.State.Township.Events.Effects.Clear();
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A City with four graduates and an IT firm of 20 desks open on the town's plot, five of its desks on projects, a day and a half into a season (spec 051 §3.5, US-355).</summary>
        public static Simulation ItFirm(int graduates = 4)
        {
            Simulation sim = NewMall();
            foreach (var c in Sim.Core.Business.CrewRules.Candidates(sim, 403, false).Where(x => Sim.Core.People.CitizenRules.Age(sim, x) < 40).Take(graduates)) c.Education = Sim.Core.Town.CollegeRules.Level;
            SetCash(sim, 30_000_000_00);
            Ok(sim, new FoundBusiness(T(sim), "it_firm", -1, 4_500_000_00, false, size: 1));
            var b = sim.State.Businesses.Businesses.Last();
            Hire(sim, b.Id);
            Ok(sim, new SetDesks(T(sim), b.Id, 5));
            sim.AdvanceTo(b.ReadyAt + 3600);
            sim.State.Township.Events.Waiting.Clear();
            long season = sim.Clock.SecondsPerSeason;
            sim.AdvanceTo((T(sim) / season + 1) * season + 38 * 3600);
            b.It.RolledSeason = sim.Period;
            b.It.Left = false;
            sim.State.Township.Events.Waiting.Clear();
            sim.DrainEvents();
            return sim;
        }

        /// <summary>That mall after two seasons with nine shops in: one of them can't carry its rent, and every lease is in its last season.</summary>
        public static Simulation Mall()
        {
            Simulation sim = NewMall();
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            foreach (Sim.Core.Business.MallName n in b.Mall.Asking.ToList()) if (n.Trade != "food_court") Ok(sim, new LetUnit(T(sim), b.Id, n.Id));
            sim.AdvanceTo(T(sim) + 25 * 3600);
            Sim.Core.Business.MallTenant bad = b.Mall.Tenants.First(x => x.Trade == "shoes");
            bad.Minimum *= 3;
            for (int i = 0; i < 4; i++)
            {
                ts(sim);
                sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 60);
            }
            sim.AdvanceTo(T(sim) + 12 * 3600);
            sim.DrainEvents();
            return sim;
            void ts(Simulation x) { x.State.Township.Events.Waiting.Clear(); x.State.Township.Solar.Status = Sim.Core.Town.DistrictBuildStatus.Open; x.State.Treasury.Condition[5] = Sim.Core.Maths.Fixed.One; }
        }

        /// <summary>A Town with a hardware store that has been open a day (spec 038 §3.6).</summary>
        public static Simulation Hardware()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 5_000_000_00);
            int tile = -1;
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Parcel p = sim.State.Land.Parcels[t.ParcelId];
                if (!p.Owned || t.Terrain != Sim.Core.Definitions.Terrain.Farm || sim.State.Farm.CropOn(t.Id) != null) continue;
                p.InPlan = true;
                p.Zone = (int)Sim.Core.Town.Zone.Commercial;
                if (Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None) { tile = t.Id; break; }
            }
            Ok(sim, new FoundBusiness(T(sim), "hardware_store", tile, 500_000_00, false));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            Hire(sim);
            sim.AdvanceTo(b.ReadyAt + 3600);
            sim.AdvanceTo((T(sim) / 86_400 + 1) * 86_400 + 19 * 3600);
            sim.DrainEvents();
            return sim;
        }

        /// <summary>A Town with the embankment open, a family on the low ground, a flood warned and a recession running (spec 043 §3.3).</summary>
        public static Simulation Flood()
        {
            Simulation sim = Hardware();
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 1_000_000_00L), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -1_000_000_00L));
            Ok(sim, new CommissionWorks(T(sim), "embankment"));
            sim.AdvanceTo(T(sim) + 4 * 86_400 + 3600);
            sim.State.Township.Events.Effects.Clear();
            Sim.Core.Town.EventsState s = Sim.Core.Town.EventRules.State(sim);
            Sim.Core.Town.EventRules.Raise(sim, s, sim.Config.Game.Events.IndexOf("flood"), 0, 0, 0, T(sim), true);
            Sim.Core.Town.EventRules.Raise(sim, s, sim.Config.Game.Events.IndexOf("recession"), 0, 0, 0, T(sim), true);
            Sim.Core.Town.EventRules.StartRecession(sim, s, T(sim));
            return sim;
        }

        /// <summary>A dairy farm of one shed of cows with its herdsman, after a morning's milking (US-320).</summary>
        public static Simulation DairyFarm()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 50_000_000_00L);
            int tile = -1;
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Parcel p = sim.State.Land.Parcels[t.ParcelId];
                if (p.Owned && t.Terrain == Sim.Core.Definitions.Terrain.Farm && sim.State.Farm.CropOn(t.Id) == null && Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None) { tile = t.Id; break; }
            }
            int cow = sim.Config.Game.Livestock.Animals.ToList().FindIndex(a => a.Id == "cow");
            Ok(sim, new FoundBusiness(T(sim), "dairy_farm", tile, 4_000_000_00L, false, animal: cow));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            int steady = sim.Config.Game.People.IndexOfTrait("steady");
            var head = new Sim.Core.People.Applicant { Id = sim.State.People.NextApplicantId++, Skill = 50, Trait1 = steady, Trait2 = steady, Place = b.Id };
            Sim.Core.People.HiringRules.HireWorker(sim, head, Sim.Core.People.HiringRules.OfferWage(sim, head, Sim.Core.People.OfferLevel.Asked), 0);
            sim.AdvanceTo(b.ReadyAt + 2 * 86_400);
            return sim;
        }

        /// <summary>A private clinic with its doctor, open a day, beside the public one (US-317).</summary>
        public static Simulation PrivateClinic()
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 50_000_000_00L);
            var clinic = Sim.Core.Town.ClinicRules.State(sim);
            typeof(Sim.Core.Town.ClinicState).GetProperty("Status").GetSetMethod(true).Invoke(clinic, new object[] { Sim.Core.Town.ClinicStatus.Open });
            typeof(Sim.Core.Town.ClinicState).GetProperty("Doctor").GetSetMethod(true).Invoke(clinic, new object[] { Sim.Core.Town.DoctorStatus.InPost });
            int tile = -1;
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Parcel p = sim.State.Land.Parcels[t.ParcelId];
                if (!p.Owned || t.Terrain != Sim.Core.Definitions.Terrain.Farm || sim.State.Farm.CropOn(t.Id) != null) continue;
                p.InPlan = true;
                p.Zone = (int)Sim.Core.Town.Zone.Commercial;
                if (Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None) { tile = t.Id; break; }
            }
            Ok(sim, new FoundBusiness(T(sim), "private_clinic", tile, 1_000_000_00L, false));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            int steady = sim.Config.Game.People.IndexOfTrait("steady");
            var doctor = new Sim.Core.People.Applicant { Id = sim.State.People.NextApplicantId++, Skill = 50, Trait1 = steady, Trait2 = steady, Place = b.Id };
            Sim.Core.People.HiringRules.HireWorker(sim, doctor, Sim.Core.People.HiringRules.OfferWage(sim, doctor, Sim.Core.People.OfferLevel.Asked), 0);
            sim.AdvanceTo(b.ReadyAt + 86_400);
            return sim;
        }

        /// <summary>A Town with its main road paved, and a hotel with its head after a night's checkout (US-319).</summary>
        public static Simulation Hotel(bool paved = true)
        {
            Simulation sim = ViewKit.NewGame(landUses: true, options: new SimOptions { DevCommandsEnabled = true });
            for (int i = 0; i < 4; i++) Ok(sim, new DebugNextEra());
            SetCash(sim, 50_000_000_00L);
            Sim.Core.Town.RoadWayRules.Mend(sim);
            if (paved)
            {
                var main = Sim.Core.Town.RoadWayRules.Of(sim, Sim.Core.Town.TravellerRules.MainRoad(sim));
                typeof(Sim.Core.Town.RoadWayState).GetProperty("Status").GetSetMethod(true).Invoke(main, new object[] { Sim.Core.Town.WayStatus.Paved });
                typeof(Sim.Core.Town.RoadWayState).GetProperty("Condition").GetSetMethod(true).Invoke(main, new object[] { (int)Sim.Core.Definitions.RoadCondition.Paved });
            }
            int tile = -1;
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Parcel p = sim.State.Land.Parcels[t.ParcelId];
                if (!p.Owned || t.Terrain != Sim.Core.Definitions.Terrain.Farm || sim.State.Farm.CropOn(t.Id) != null) continue;
                p.InPlan = true;
                p.Zone = (int)Sim.Core.Town.Zone.Commercial;
                if (Sim.Core.Business.BusinessRules.Place(sim, t.Id) == RejectReason.None) { tile = t.Id; break; }
            }
            Ok(sim, new FoundBusiness(T(sim), "hotel", tile, 4_000_000_00L, false));
            Sim.Core.Business.Business b = sim.State.Businesses.Businesses.Last();
            int steady = sim.Config.Game.People.IndexOfTrait("steady");
            var head = new Sim.Core.People.Applicant { Id = sim.State.People.NextApplicantId++, Skill = 50, Trait1 = steady, Trait2 = steady, Place = b.Id };
            Sim.Core.People.HiringRules.HireWorker(sim, head, Sim.Core.People.HiringRules.OfferWage(sim, head, Sim.Core.People.OfferLevel.Asked), 0);
            while (sim.State.Clock.SimTime < b.ReadyAt + 86_400) { sim.State.Township.Events.Effects.Clear(); sim.AdvanceTo(System.Math.Min(b.ReadyAt + 86_400, sim.State.Clock.SimTime + 3600)); }
            while (sim.State.Clock.SimTime % 86_400 / 3600 != 13) { sim.State.Township.Events.Effects.Clear(); sim.AdvanceTo(sim.State.Clock.SimTime + 3600); }
            return sim;
        }

        /// <summary>A Township with a tailor on Pitch I and a carpenter on Pitch II (spec 043 §3.8), both hired, after a season closed: some
        /// families have ordered their furniture, some are still saving.</summary>
        public static Simulation Bazaar()
        {
            Simulation sim = Kirana(); // its two households at the door
            SetCash(sim, 3_000_000_00);
            Ok(sim, new FoundBusiness(T(sim), "tailor", 0, 200_000_00, false, null, 1));
            Hire(sim);
            Ok(sim, new FoundBusiness(T(sim), "carpenter", 0, 200_000_00, false, null, 2));
            Hire(sim);
            sim.AdvanceTo(sim.State.Businesses.Businesses.Last().ReadyAt + 60);
            var families = sim.State.Citizens.Households;
            foreach (var f in families) f.WantsFurniture = true;
            families[0].Savings = 1_000_000 * 100; // orders at the close
            families[families.Count - 1].Savings = 0;
            families[families.Count - 1].Income = 0;
            long next = (T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(next + 2 * Hour);
            sim.AdvanceTo((T(sim) / 86_400 + 1) * 86_400 + 18 * 3600); // a day of trade
            sim.DrainEvents();
            return sim;
        }

        public static IEnumerable<Simulation> All()
        {
            yield return Bazaar();
            yield return Hotel();
            yield return Hotel(paved: false);
            yield return PrivateClinic();
            yield return DairyFarm();
            yield return Flood();
            yield return Hardware();
            yield return Firm();
            yield return Plant();
            yield return Textile();
            yield return Mall();
            yield return ItFirm();
            yield return ExportHouse();
            yield return ExportHouse(false);
            yield return Trade();
            yield return Traffic();
            yield return Shares();
            yield return Shares(true);
            yield return Titled();
            yield return Titled("farms");
            yield return Titled("learning", true);
            yield return Tenders();
            yield return Council();
            yield return RiceMill();
            yield return Estate();
            yield return Rich();
            yield return Growing();
            yield return Ready();
            yield return Later(out _);
            yield return Town();
            yield return Married();
            yield return Mill();
            yield return Bakery();
            yield return Dairy();
            yield return Shops();
            yield return Board();
            yield return Irrigated();
            yield return Equipped();
            yield return Township();
            yield return Invoicing();
            yield return Kirana();
            yield return Managed();
            yield return Owned();
            yield return TownshipBuilt();
            yield return Secondary();
            yield return Kiln();
            yield return Promises();
            yield return Events();
            yield return Insured();
            yield return Contracted();
            yield return Commerce();
            yield return Bonds();
            yield return Elections();
            yield return Conducted();
            yield return Opposed();
        }

        /// <summary>Sprint 44's lots (spec 040 §3.7, US-163): a Town whose junction was issued as a bond with 4 of your lots in it, still in its first season.</summary>
        public static Simulation Bonds()
        {
            Simulation sim = Estate();
            sim.State.Township.Road.Status = Sim.Core.Town.RoadStatus.Built;
            Sim.Core.Town.RoadWayRules.Mend(sim);
            SetCash(sim, 20_000_000_00);
            sim.State.Treasury.Ledger.Post(T(sim), sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 2_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -2_000_000_00));
            sim.State.Treasury.Reports.Clear();
            for (int i = 0; i < 4; i++)
                sim.State.Treasury.Reports.Add(new Sim.Core.Town.TreasuryReport
                {
                    Period = i, Balances = new List<KeyValuePair<Sim.Core.Finance.Account, long>> { new KeyValuePair<Sim.Core.Finance.Account, long>(Sim.Core.Finance.Account.GrantUntied, -300_000_00) },
                    Rows = Enumerable.Range(0, Sim.Core.Town.TreasuryState.Departments).Select(d => new Sim.Core.Town.DepartmentRow()).ToList(),
                });
            sim.State.Treasury.RatingPoints = 6;
            Ok(sim, new CommissionWorks(T(sim), "highway_junction", 0, Sim.Core.Town.HighwayRules.Cost(sim), true, 24, 4));
            sim.State.Township.Events.Effects.Clear();
            sim.AdvanceTo(T(sim) + 86_400);
            return sim;
        }

        /// <summary>Sprint 44's first election (spec 041, US-164): a hostile council with three policies running, and the first poll held and waiting to be seen.</summary>
        public static Simulation Elections()
        {
            Simulation sim = Estate();
            sim.State.Township.Road.Status = Sim.Core.Town.RoadStatus.Built;
            Sim.Core.Town.RoadWayRules.Mend(sim);
            SetCash(sim, 20_000_000_00);
            sim.State.Treasury.Ledger.Post(T(sim), sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 2_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -2_000_000_00));
            sim.AdvanceTo(T(sim) + 3600);
            foreach (var p in new[] { Sim.Core.Town.PolicyId.Subsidy, Sim.Core.Town.PolicyId.Grant, Sim.Core.Town.PolicyId.MinWage })
            {
                Ok(sim, new EnactPolicy(T(sim), p));
                sim.AdvanceTo(T(sim) + 3600);
            }
            sim.AdvanceTo(sim.State.Township.Politics.NextPoll);
            sim.State.Township.Politics.Mood = Sim.Core.Definitions.CouncilMood.Hostile; // after the poll: the close would have ended the newest policy at once
            return sim;
        }

        /// <summary>Sprint 44's lost poll (spec 041 §3.5 to §3.7, US-310): the first count lost and seen, so the tax-cutter holds the chair; your name as an employer is 62, and his last two shares were 43 and 41.</summary>
        public static Simulation Opposed()
        {
            Simulation sim = Elections();
            Sim.Core.Town.PoliticsState p = sim.State.Township.Politics;
            p.Pending.Share = 42;
            p.Pending.Result = Sim.Core.Town.PollResult.Lost;
            p.Pending.Rival = 0;
            Ok(sim, new SeeCount(T(sim)));
            sim.State.People.Reputation = 62;
            p.Shares.Clear();
            p.Shares.Add(43);
            p.Shares.Add(41);
            return sim;
        }

        /// <summary>Poll day in a Town with a supportive council's grant and the main road paved: the code of conduct holds, and the junction's sheet has its ways to pay.</summary>
        public static Simulation Conducted()
        {
            Simulation sim = Estate();
            sim.State.Township.Road.Status = Sim.Core.Town.RoadStatus.Built;
            Sim.Core.Town.RoadWayRules.Mend(sim);
            SetCash(sim, 20_000_000_00);
            sim.State.Treasury.Ledger.Post(T(sim), sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 2_000_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -2_000_000_00));
            sim.State.Treasury.Reports.Clear();
            for (int i = 0; i < 4; i++)
                sim.State.Treasury.Reports.Add(new Sim.Core.Town.TreasuryReport
                {
                    Period = i, Balances = new List<KeyValuePair<Sim.Core.Finance.Account, long>> { new KeyValuePair<Sim.Core.Finance.Account, long>(Sim.Core.Finance.Account.GrantUntied, -300_000_00) },
                    Rows = Enumerable.Range(0, Sim.Core.Town.TreasuryState.Departments).Select(d => new Sim.Core.Town.DepartmentRow()).ToList(),
                });
            sim.State.Treasury.RatingPoints = 6;
            sim.AdvanceTo(T(sim) + 3600);
            sim.State.Township.Politics.Mood = Sim.Core.Definitions.CouncilMood.Supportive;
            sim.State.Township.Politics.GrantLeft = 150_000_00;
            sim.AdvanceTo(sim.State.Township.Politics.NextPoll - 86_400 + 3 * 3600);
            return sim;
        }

        /// <summary>Sprint 43's screens in one Town: a truck company, a bus, a tea stall, a town loan and a market fee in force.</summary>
        public static Simulation Commerce()
        {
            Simulation sim = Estate();
            sim.State.Township.LanesBuilt = -1;
            SetCash(sim, 20_000_000_00);
            Ok(sim, new BuyParcel(T(sim), "e1"));
            Ok(sim, new ZoneParcel(T(sim), "e1", Sim.Core.Town.Zone.Commercial));
            Ok(sim, new FoundBusiness(T(sim), "truck_company", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("est3")].Tiles[0], 3_000_000_00, false));
            Ok(sim, new FoundBusiness(T(sim), "bus_company", sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("e1")].Tiles[0], 3_000_000_00, false));
            Ok(sim, new FoundBusiness(T(sim), "tea_stall", 0, 200_000_00, false, null, 0));
            Hire(sim);
            sim.AdvanceTo(T(sim) + 4 * 4 * 86_400); // four closed seasons: the books a rating is read from
            sim.State.Treasury.Reports.Clear(); // a grown town's income: the debug town's is too small for any loan
            for (int i = 0; i < 4; i++)
                sim.State.Treasury.Reports.Add(new Sim.Core.Town.TreasuryReport
                {
                    Period = i, Balances = new List<KeyValuePair<Sim.Core.Finance.Account, long>> { new KeyValuePair<Sim.Core.Finance.Account, long>(Sim.Core.Finance.Account.GrantUntied, -300_000_00) },
                    Rows = Enumerable.Range(0, Sim.Core.Town.TreasuryState.Departments).Select(d => new Sim.Core.Town.DepartmentRow()).ToList(),
                });
            Ok(sim, new CommissionWorks(T(sim), Sim.Core.Town.UtilityRules.Def(sim, Sim.Core.Definitions.UtilityDef.Tower).Work, borrow: 100_000_00, seasons: 16));
            Ok(sim, new SetTaxRate(T(sim), Sim.Core.Town.TaxKind.Market, Sim.Core.Maths.Fixed.Parse("0.02")));
            sim.State.Township.Events.Effects.Clear();
            sim.AdvanceTo((T(sim) / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 2 * 86_400);
            return sim;
        }
    }
}

namespace Sim.View.Tests
{
    using System.Collections.Generic;
    using System.Linq;
    using Sim.Core;
    using Sim.Core.Definitions;
    using Sim.Core.Land;
    using Sim.View.Views;

    /// <summary>The Sprint 7 panels (ADR 0043) for the sweeping tests; each new sheet joins here.</summary>
    public static class Panels
    {
        private static KeyValuePair<string, SheetVm> N(string name, SheetVm s) { return new KeyValuePair<string, SheetVm>(name, s); }

        public static IEnumerable<KeyValuePair<string, SheetVm>> All(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            yield return N("menu", MenuSheet.Build(ctx));
            yield return N("lands", LandsSheet.Build(ctx));
            if (Sim.Core.Town.LandValueRules.On(sim))
                foreach (Parcel p in sim.State.Land.Parcels.Where(p => p.Owned && !p.Protected))
                    yield return N("sell land " + p.Id, SellLandSheet.Build(ctx, sim.Config.Game.Map.Parcels[p.Id].Tiles[0])); // spec 024 AC-11: every land-value number has a Why?
            if (Sim.Core.Market.ColdStoreRules.On(sim)) yield return N("cold store", ColdStoreSheet.Build(ctx)); // US-242: every number has a Why?
            if (Sim.Core.Town.ConstructionRules.On(sim)) yield return N("building", BuildingSheet.Build(ctx)); // US-145: every number has a Why?
            if (sim.State.Equipment != null)
            {
                yield return N("equipment", EquipmentSheet.Build(ctx));
                for (int m = 0; m < sim.Config.Game.Equipment.Machines.Count; m++) yield return N("machine loan " + m, MachineLoanSheet.Build(ctx, m));
            }
            if (sim.State.Livestock != null && Sim.Core.Livestock.LivestockRules.Shed(sim) != null) yield return N("shed", ShedSheet.Build(ctx)); // US-254, US-255
            if (Sim.Core.Town.TownLifeRules.On(sim)) yield return N("town life", TreasurySheet.Build(ctx, TreasurySheet.LifeTab)); // US-151: every town-life number has a Why?
            if (Sim.Core.Town.FestivalRules.On(sim)) { yield return N("festival", FestivalSheet.Build(ctx, null)); yield return N("festival you", FestivalSheet.Build(ctx, "1:1:2")); } // US-149: every festival number has a Why?
            if (Sim.Core.Town.EventRules.On(sim)) // US-154: every card's numbers have a Why?
            {
                foreach (Sim.Core.Town.PendingEvent p in Sim.Core.Town.EventRules.State(sim).Waiting) yield return N("event " + sim.Config.Game.Events.Events[p.Def].Id, EventSheet.Card(ctx, p.Id));
                yield return N("events", EventSheet.List(ctx));
            }
            yield return N("money", MoneySheet.Build(ctx));
            yield return N("money wealth", MoneySheet.Build(ctx, MoneySheet.Wealth));
            yield return N("money last", MoneySheet.Build(ctx, MoneySheet.LastSeason));
            foreach (var r in sim.State.Finance.Reports)
                foreach (string tab in new[] { StatementSheet.ProfitTab, StatementSheet.CashTab, StatementSheet.BalanceTab })
                    yield return N("report " + r.Period + " " + tab, ReportSheet.Build(ctx, r.Period, tab));
            yield return N("books", BooksSheet.Build(ctx));
            foreach (var r in sim.State.Finance.Reports.Where(x => YearSheet.EndsYear(x.Period))) yield return N("year " + r.Period, YearSheet.Build(ctx, r.Period));
            for (int i = 0; i < sim.Config.Game.Credit.Lenders.Count; i++)
            {
                SheetVm amounts = BorrowSheet.Build(ctx, i, null);
                yield return N("borrow " + i, amounts);
                foreach (LineVm l in amounts.Lines) yield return N("borrow " + i + " " + l.Label, BorrowSheet.Build(ctx, i, l.Action.Opens.Value.Arg));
            }
            foreach (var loan in sim.State.Credit.Loans) if (loan.IsOpen) yield return N("repay " + loan.Id, Repay.Build(ctx, loan.Id));
            Tile unowned = sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm && !sim.State.Land.Parcels[t.ParcelId].Owned);
            yield return N("land loan", LandLoanSheet.Build(ctx, unowned.Id));
            yield return N("founder", FounderSheet.Build(ctx));
            yield return N("progress", ProgressSheet.Build(ctx));
            yield return N("letter", Letter.List(ctx));
            for (int g = 0; g < sim.Config.Game.Market.Goods.Count; g++)
            {
                if (sim.State.Market.InStore(g) == 0) continue;
                yield return N("good " + g, GoodSheet.Build(ctx, g));
                SheetVm offer = GoodSheet.Offer(ctx, g, null);
                yield return N("offer " + g, offer);
                foreach (LineVm l in offer.Lines) yield return N("offer " + g + " " + l.Label, GoodSheet.Offer(ctx, g, l.Action.Opens.Value.Arg));
            }
            SheetVm inputs = BuyInputsSheet.Build(ctx);
            yield return N("inputs", inputs);
            foreach (LineVm l in inputs.Lines) yield return N("input " + l.Label, BuyInputsSheet.One(ctx, (int)l.Action.Opens.Value.Id));
            SheetVm mandi = MandiSheet.Build(ctx, null);
            yield return N("mandi", mandi);
            foreach (LineVm l in mandi.Lines.Where(x => x.Amount != null))
                yield return N("mandi with " + l.Label, MandiSheet.Build(ctx, l.Amount.Then(l.Amount.Max).Arg));
            ActionVm fill = mandi.Lines.Select(x => x.Action).FirstOrDefault(x => x != null && x.Id == "replace:fill");
            if (fill != null && fill.Opens.HasValue) yield return N("mandi filled", MandiSheet.Build(ctx, fill.Opens.Value.Arg));
        }
    }
}
