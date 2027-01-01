using System;
using NUnit.Framework;
using Empire.Companies;
using Empire.Core;
using Empire.Finance;
using Empire.Products;
using Empire.Sectors;
using Empire.Sectors.ArtificialIntelligence;
using Empire.Sectors.Automotive;
using Empire.Persistence;

namespace Empire.Tests.EditMode
{
    public class ReviewFixesTests
    {
        private static SectorRegistry BuildRegistry()
        {
            var reg = new SectorRegistry();
            reg.Register(new AiSectorModule());
            reg.Register(new AutomotiveSectorModule());
            return reg;
        }

        [Test]
        public void SaveLoad_PreservesProjects_AndRestoresPlayerCompany()
        {
            var reg = BuildRegistry();
            var sim = new SimulationController(reg, new DomainEventBus(), seed: 30);
            var clock = new SimulationClock(2027, 3, 5, 9);

            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));
            ProjectWorkItem project = sim.IssueDepartmentOrder(company, "Projeto Ops", "operations", Money.FromUnits(10000m), 10, "COO");
            sim.ProcessDay(new DateTime(2027, 1, 2));

            SaveGameDto dto = SaveService.BuildSave(sim, clock, new CareerState { PlayerName = "P", CompanyId = company.Id.Value, Difficulty = "Normal" });
            SaveGameDto loaded = SaveService.Deserialize(SaveService.Serialize(dto));

            var sim2 = new SimulationController(reg, new DomainEventBus(), seed: 99);
            var clock2 = new SimulationClock(2026, 1, 1, 8);
            SaveService.ApplyToSimulation(loaded, sim2, clock2);

            Assert.AreEqual(1, sim2.Projects.Count);
            Assert.AreEqual(project.Name, sim2.Projects[0].Name);
            Assert.AreEqual(project.DepartmentId, sim2.Projects[0].DepartmentId);
            Assert.AreEqual(company.Id.Value, sim2.Projects[0].CompanyId.Value);
            Assert.Greater(sim2.Projects[0].Progress, 0f);

            // Resolve company by Career.CompanyId (same logic as bootstrap)
            Company restored = sim2.FindCompany(new CompanyId(loaded.Career.CompanyId));
            Assert.NotNull(restored);
            Assert.AreEqual("Astra", restored.Name);
        }

        [Test]
        public void UnfundedInvestment_DoesNotProgress()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 31);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "BrokeCo", "BR", "SP", new DateTime(2027, 1, 1), Money.Zero);
            ProductInstance product = sim.CreateProduct(company, "P", "1.0");
            InvestmentOrder order = sim.QueueInvestment(company, product, "ai_coding", Money.FromUnits(80000m), 30);

            sim.ProcessDay(new DateTime(2027, 1, 2));

            Assert.AreEqual(0f, order.Progress, 0.001f);
            Assert.AreEqual(0, order.ElapsedDays);
            Assert.AreEqual(InvestmentOrderStatus.InProgress, order.Status);
        }

        [Test]
        public void CompletedInvestment_RemovedFromActiveProjectIds()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 32);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(1000000m));
            ProductInstance product = sim.CreateProduct(company, "P", "1.0");
            InvestmentOrder order = sim.QueueInvestment(company, product, "ai_coding", Money.FromUnits(80000m), 10);

            for (int day = 1; day <= 12; day++) sim.ProcessDay(new DateTime(2027, 1, day));

            Assert.AreEqual(InvestmentOrderStatus.Completed, order.Status);
            Assert.IsFalse(company.ActiveProjectIds.Contains(order.Id));
        }
    }
}
