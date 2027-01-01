using System;
using System.IO;
using NUnit.Framework;
using Empire.Companies;
using Empire.Core;
using Empire.Persistence;
using Empire.Products;
using Empire.Sectors;

namespace Empire.Tests.EditMode
{
    public sealed class SaveLoadTests
    {
        [Test]
        public void MonthAndDayEvents_SeeNewCalendarBeforeAutosave()
        {
            var clock = new SimulationClock(2026,12,30,23);
            DateTime month = default, day = default;
            clock.MonthTick += (m,y) => month = clock.CurrentDate;
            clock.DayTick += d => day = clock.CurrentDate;
            clock.AdvanceHours(1);
            Assert.AreEqual(new DateTime(2027,1,1),month);
            Assert.AreEqual(month,day);
        }

        [TestCase(SimulationSpeed.Fast5)]
        [TestCase(SimulationSpeed.Fast10)]
        [TestCase(SimulationSpeed.Paused)]
        public void SaveRoundTrip_PreservesSpeedAndSimulationCalendar(SimulationSpeed speed)
        {
            var sim = new SimulationController(new SectorRegistry(), new DomainEventBus());
            var clock = new SimulationClock(2027, 2, 28, 23);
            clock.AdvanceDays(2);
            clock.SetSpeed(speed);
            var dto = SaveService.BuildSave(sim, clock, new CareerState());
            var restored = new SimulationClock();
            SaveService.ApplyToSimulation(SaveService.Deserialize(SaveService.Serialize(dto)), sim, restored);
            Assert.AreEqual(speed, restored.Speed);
            Assert.AreEqual(30, restored.DayOfMonth);
            Assert.AreEqual(2, restored.TotalDaysElapsed);
            restored.AdvanceHours(1);
            Assert.AreEqual(new DateTime(2027, 3, 1), restored.CurrentDate);
        }

        [Test]
        public void DiskSave_RecoversPreviousSlotAfterCorruptionOrLoss()
        {
            string slot = "test_" + Guid.NewGuid().ToString("N");
            string path = SaveService.SlotPath(slot);
            var sim = new SimulationController(new SectorRegistry(), new DomainEventBus());
            var clock = new SimulationClock();
            try
            {
                SaveService.WriteToDisk(SaveService.BuildSave(sim, clock, new CareerState { PlayerName = "A" }), slot);
                SaveService.WriteToDisk(SaveService.BuildSave(sim, clock, new CareerState { PlayerName = "B" }), slot);
                Assert.AreEqual("B", SaveService.ReadFromDisk(slot, out bool recovered).Career.PlayerName);
                Assert.IsFalse(recovered);
                File.WriteAllText(path, "{}");
                Assert.AreEqual("A", SaveService.ReadFromDisk(slot, out recovered).Career.PlayerName);
                Assert.IsTrue(recovered);
                File.Delete(path);
                Assert.AreEqual("A", SaveService.ReadFromDisk(slot, out recovered).Career.PlayerName);
                Assert.IsTrue(recovered);
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
                File.Delete(path + ".tmp");
            }
        }

        [Test]
        public void SaveRoundTrip_RestoresCompanyProductInvestmentAndClock()
        {
            SectorRegistry sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            DomainEventBus bus = new DomainEventBus();
            SimulationController sim = new SimulationController(sectors, bus, 77);
            SimulationClock clock = new SimulationClock(2026, 1, 1, 8);

            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra Intelligence", "Brasil", "Sao Paulo", clock.CurrentDate, Money.FromUnits(1_000_000m));
            ProductInstance product = sim.CreateProduct(company, "Astra LLM", "1.0");
            sim.LaunchProduct(product, Money.FromUnits(49m));
            sim.QueueInvestment(company, product, "ai_coding", Money.FromUnits(120_000m), 30);

            // simulate some progress
            clock.AdvanceDays(10);
            for (int i = 0; i < 10; i++) sim.ProcessDay(clock.CurrentDate);
            sim.ProcessMonth(clock.CurrentDate);

            long cashBefore = company.CashOnHand.Cents;
            float codingBefore = product.GetAttribute("coding").Value;
            int journalCount = company.Ledger.Journal.Count;
            float progressBefore = sim.Investments[0].Progress;

            SaveGameDto dto = SaveService.BuildSave(sim, clock, new CareerState { PlayerName = "Tester" });
            string json = SaveService.Serialize(dto);

            // mutate original state to prove load restores
            company.CashOnHand = Money.FromUnits(1m);
            product.SetAttribute("coding", 0f);
            sim.Investments[0].Progress = 0f;
            clock.AdvanceDays(50);

            SaveGameDto loaded = SaveService.Deserialize(json);
            SaveService.ApplyToSimulation(loaded, sim, clock);

            Assert.AreEqual(1, sim.Companies.Count);
            Assert.AreEqual(1, sim.Products.Count);
            Assert.AreEqual(1, sim.Investments.Count);

            Company restoredCompany = sim.Companies[0];
            ProductInstance restoredProduct = sim.Products[0];
            InvestmentOrder restoredInv = sim.Investments[0];

            Assert.AreEqual("Astra Intelligence", restoredCompany.Name);
            Assert.AreEqual(cashBefore, restoredCompany.CashOnHand.Cents);
            Assert.AreEqual(company.Risk.LastEvaluatedAt, restoredCompany.Risk.LastEvaluatedAt);
            Assert.AreEqual(journalCount, restoredCompany.Ledger.Journal.Count);
            Assert.IsTrue(restoredCompany.Ledger.IsBalanced());

            Assert.AreEqual(codingBefore, restoredProduct.GetAttribute("coding").Value, 0.001f);
            Assert.AreEqual(progressBefore, restoredInv.Progress, 0.001f);
            Assert.AreEqual("ai_coding", restoredInv.InvestmentDefinitionId);

            Assert.AreEqual(2026, clock.CurrentDate.Year);
            Assert.AreEqual(1, clock.CurrentDate.Month);
            Assert.AreEqual(11, clock.CurrentDate.Day); // started 1st + 10 days advanced
        }

        [Test]
        public void SaveChecksum_DetectsTampering()
        {
            SectorRegistry sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            DomainEventBus bus = new DomainEventBus();
            SimulationController sim = new SimulationController(sectors, bus, 1);
            SimulationClock clock = new SimulationClock(2026, 1, 1, 8);
            sim.CreatePlayerCompany(SectorId.Automotive, "MotorCo", "Brasil", "SP", clock.CurrentDate, Money.FromUnits(500000m));

            SaveGameDto dto = SaveService.BuildSave(sim, clock, new CareerState());
            string json = SaveService.Serialize(dto);
            // tamper: change a cash value but keep checksum
            string tampered = json.Replace("\"CashCents\": 50000000", "\"CashCents\": 99999999");

            bool threw = false;
            try
            {
                SaveService.Deserialize(tampered);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }

            Assert.IsTrue(threw, "Checksum deve detectar adulteracao do save.");
        }
    }
}
