using System;
using NUnit.Framework;
using Empire.Companies;
using Empire.Core;
using Empire.Finance;
using Empire.Products;
using Empire.Sectors;
using Empire.Sectors.ArtificialIntelligence;
using Empire.Sectors.Automotive;
using Empire.Employees;
using Empire.Persistence;

namespace Empire.Tests.EditMode
{
    public class HrAndOrdersTests
    {
        private static SectorRegistry BuildRegistry()
        {
            var reg = new SectorRegistry();
            reg.Register(new AiSectorModule());
            reg.Register(new AutomotiveSectorModule());
            return reg;
        }

        [Test]
        public void HireAndFire_UpdatesCompanyAndSimulation()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 10);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));

            Employee e = sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "Lina Costa", SeniorityLevel.Senior);

            Assert.AreEqual(1, sim.CountEmployees(company.Id));
            Assert.AreEqual(1, company.EmployeeIds.Count);
            Assert.IsTrue(e.IsEmployed);
            Assert.Greater(e.Salary.Cents, 0);
            Assert.AreEqual("ai_research", e.DepartmentId);

            bool fired = sim.FireEmployee(company, e.Id.Value);
            Assert.IsTrue(fired);
            Assert.IsFalse(e.IsEmployed);
            Assert.AreEqual(0, sim.CountEmployees(company.Id));
            Assert.AreEqual(0, company.EmployeeIds.Count);
        }

        [Test]
        public void MonthlyPayroll_UsesRealEmployees_NotFallback()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 11);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));

            // Sem equipe, apenas custos fixos.
            sim.ProcessMonth(new DateTime(2027, 2, 1));
            Money fixedExpenses = company.MonthlyExpenses;
            Assert.AreEqual(Money.FromUnits(8000m).Cents, fixedExpenses.Cents);

            // A folha soma os contratos ativos.
            var sim2 = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 12);
            Company company2 = sim2.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra2", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));
            Employee e1 = sim2.HireEmployee(company2, "ai_ml_engineer", "ai_research", "A", SeniorityLevel.Senior);
            Employee e2 = sim2.HireEmployee(company2, "ai_software_engineer", "ai_platform", "B", SeniorityLevel.Pleno);
            Money expectedPayroll = Money.FromCents(e1.Salary.Cents + e2.Salary.Cents);

            sim2.ProcessMonth(new DateTime(2027, 2, 1));

            Assert.AreEqual((expectedPayroll + Money.FromUnits(8000m)).Cents, company2.MonthlyExpenses.Cents);
            Assert.Greater(company2.MonthlyExpenses.Cents, fixedExpenses.Cents);
        }

        [Test]
        public void TeamEffectiveness_IncreasesWithStaff()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 13);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));

            float noStaff = sim.Hr.TeamEffectiveness(company, sim.Employees, "ai_research");
            sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "A", SeniorityLevel.Senior);
            sim.HireEmployee(company, "ai_data_scientist", "ai_research", "B", SeniorityLevel.Pleno);
            float withStaff = sim.Hr.TeamEffectiveness(company, sim.Employees, "ai_research");

            Assert.Greater(withStaff, noStaff);
        }

        [Test]
        public void IssueDepartmentOrder_CreatesProject_AndAdvancesWithTeam()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 14);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));
            sim.HireEmployee(company, "ai_software_engineer", "operations", "Ops", SeniorityLevel.Senior);

            ProjectWorkItem project = sim.IssueDepartmentOrder(company, "Melhorar suporte", "operations", Money.FromUnits(10000m), 10, "COO");

            Assert.AreEqual(ProjectStatus.InProgress, project.Status);
            Assert.AreEqual("operations", project.DepartmentId);
            Assert.IsTrue(company.ActiveProjectIds.Contains(project.Id.Value));

            for (int i = 0; i < 12; i++) sim.ProcessDay(new DateTime(2027, 1, 1 + i));

            Assert.Greater(project.Progress, 0f);
            Assert.That(project.Status == ProjectStatus.Completed || project.Status == ProjectStatus.InProgress || project.Status == ProjectStatus.Failed);
            if (project.Status == ProjectStatus.Completed)
                Assert.Greater(project.Quality, 0f);
        }

        [Test]
        public void IssueOrder_SetsTargetAndDepartment()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 15);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));
            ProductInstance product = sim.CreateProduct(company, "Astra LLM", "1.0");
            float before = product.GetAttribute("coding").Value;

            InvestmentOrder order = sim.IssueOrder(company, product, "coding", 10f, Money.FromUnits(50000m), 15, "CEO");

            Assert.AreEqual("rnd", order.DepartmentId);
            Assert.AreEqual("CEO", order.RequestedBy);
            Assert.Greater(product.GetAttribute("coding").TargetValue, before);
        }

        [Test]
        public void SaveLoad_PreservesEmployees()
        {
            var reg = BuildRegistry();
            var sim = new SimulationController(reg, new DomainEventBus(), seed: 16);
            var clock = new SimulationClock(2027, 3, 5, 9);
            clock.SetSpeed(SimulationSpeed.Normal);

            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));
            Employee e = sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "Lina Costa", SeniorityLevel.Senior);
            sim.CreateProduct(company, "Astra LLM", "1.0");

            SaveGameDto dto = SaveService.BuildSave(sim, clock, new CareerState { PlayerName = "P", CompanyId = company.Id.Value, Difficulty = "Normal" });
            string json = SaveService.Serialize(dto);
            SaveGameDto loaded = SaveService.Deserialize(json);

            var sim2 = new SimulationController(reg, new DomainEventBus(), seed: 99);
            var clock2 = new SimulationClock(2026, 1, 1, 8);
            SaveService.ApplyToSimulation(loaded, sim2, clock2);

            Assert.AreEqual(1, sim2.Employees.Count);
            Assert.AreEqual(1, sim2.Companies.Count);
            Assert.AreEqual(e.Name, sim2.Employees[0].Name);
            Assert.AreEqual(e.RoleId, sim2.Employees[0].RoleId);
            Assert.AreEqual(e.DepartmentId, sim2.Employees[0].DepartmentId);
            Assert.AreEqual(e.Salary.Cents, sim2.Employees[0].Salary.Cents);
            Assert.IsTrue(sim2.Employees[0].IsEmployed);
            Assert.AreEqual(company.Id.Value, sim2.Employees[0].CompanyId.Value);
            Assert.Contains(sim2.Employees[0].Id.Value, sim2.Companies[0].EmployeeIds);
        }
    }
}
