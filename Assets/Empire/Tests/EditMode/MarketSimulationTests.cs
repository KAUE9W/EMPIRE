using System;
using NUnit.Framework;
using Empire.Companies;
using Empire.AI;
using Empire.Core;
using Empire.Products;
using Empire.Economy;
using Empire.Sectors;

namespace Empire.Tests.EditMode
{
    public sealed class MarketSimulationTests
    {
        [Test]
        public void DefaultCompetitors_SeedOneActiveRivalPerSectorWithoutDuplicates()
        {
            var sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            var sim = new SimulationController(sectors, new DomainEventBus());
            var date = new DateTime(2027, 1, 1);
            var player = sim.CreatePlayerCompany(SectorId.Retail, "Test", "BR", "SP", date, Money.FromUnits(500000m));
            var rivals = new CompetitorAiSystem();
            rivals.EnsureDefaultCompetitors(sim, date);
            rivals.EnsureDefaultCompetitors(sim, date);

            Assert.AreEqual(sectors.All.Count + 1, sim.Companies.Count);
            Assert.IsTrue(player.IsPlayerControlled);
            Assert.AreEqual(0, sim.GetProductsForCompany(player.Id).Count);
            foreach (var module in sectors.All)
            {
                string sector = module.Descriptor.Id.ToString();
                var competitors = sim.Companies.FindAll(c => !c.IsPlayerControlled && c.SectorId == sector);
                Assert.AreEqual(1, competitors.Count, sector);
                var rival = competitors[0];
                var products = sim.GetProductsForCompany(rival.Id);
                Assert.AreEqual(1, products.Count, sector);
                Assert.AreEqual(ProductStatus.Launched, products[0].Status, sector);
                Assert.AreEqual(2, sim.CountEmployees(rival.Id), sector);
                Assert.AreEqual(1, sim.GetInvestmentsForCompany(rival.Id).Count, sector);
            }
        }

        [Test]
        public void LaunchedProduct_GeneratesRevenue_AndPostsToLedger()
        {
            SectorRegistry sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            DomainEventBus bus = new DomainEventBus();
            SimulationController sim = new SimulationController(sectors, bus, seed: 77);

            Company company = sim.CreatePlayerCompany(
                SectorId.ArtificialIntelligence,
                "Test AI",
                "Brasil",
                "SP",
                new DateTime(2026, 1, 1),
                Money.FromUnits(500_000m));

            ProductInstance product = sim.CreateProduct(company, "Model", "1.0");
            product.Status = ProductStatus.Launched;
            product.UnitPrice = Money.FromUnits(49m);
            product.QualityScore = 55f;
            product.MarketFitScore = 50f;

            Money cashBefore = company.Ledger.GetBalance("1000");

            sim.ProcessMonth(new DateTime(2026, 2, 1));

            Money cashAfter = company.Ledger.GetBalance("1000");
            Money revenueAccount = company.Ledger.GetBalance("4000");

            Assert.Greater(product.UnitsSoldLastMonth, 0, "Produto lançado deve vender unidades.");
            Assert.Greater(company.MonthlyRevenue.Cents, 0, "Receita mensal deve ser registrada.");
            Assert.Greater(revenueAccount.Cents, 0, "Conta de receita deve receber lançamento.");
            Assert.AreNotEqual(cashBefore.Cents, cashAfter.Cents, "Caixa deve mudar após mês com vendas/custos.");
            Assert.IsTrue(company.Ledger.IsBalanced(), "Ledger deve permanecer balanceado após vendas.");
        }

        [Test]
        public void MonthlyExpenses_IncludeDevelopmentAndProductCostsOnlyOnce()
        {
            var sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            var sim = new SimulationController(sectors, new DomainEventBus());
            var date = new DateTime(2027, 1, 1);
            var company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Test", "BR", "SP", date, Money.FromUnits(1000000m));
            var product = sim.CreateProduct(company, "Model", "1");
            sim.LaunchProduct(product, Money.FromUnits(60m));
            sim.QueueInvestment(company, product, "ai_coding", Money.FromUnits(80000m), 10);
            sim.IssueDepartmentOrder(company, "Project", "engineering", Money.FromUnits(20000m), 10);
            sim.ProcessDay(date);
            sim.ProcessMonth(date.AddMonths(1));

            var ledger = company.Ledger;
            Assert.AreEqual(Money.FromUnits(100000m).Cents, ledger.GetBalance("5400").Cents);
            var operations = ledger.GetBalance("5500");
            Assert.Greater(operations.Cents, Money.FromUnits(8000m).Cents);
            Assert.AreEqual((operations + ledger.GetBalance("5400")).Cents, company.MonthlyExpenses.Cents);

            sim.ProcessMonth(date.AddMonths(2));
            Assert.AreEqual((ledger.GetBalance("5500") - operations).Cents, company.MonthlyExpenses.Cents);
        }

        [Test]
        public void ExtremePrices_CannotGenerateUnlimitedRevenue()
        {
            var sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            var sim = new SimulationController(sectors, new DomainEventBus());
            var company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Test", "BR", "SP",
                new DateTime(2027, 1, 1), Money.FromUnits(500000m));
            var product = sim.CreateProduct(company, "Model", "1");
            sim.LaunchProduct(product, Money.FromUnits(60m));
            var normal = sim.Market.SimulateProductMonth(product, company);
            product.UnitPrice = Money.FromUnits(600m);
            var expensive = sim.Market.SimulateProductMonth(product, company);
            Assert.Less(expensive.Revenue.Cents, normal.Revenue.Cents);
            product.UnitPrice = Money.FromUnits(6000m);
            Assert.AreEqual(0, sim.Market.SimulateProductMonth(product, company).UnitsSold);
        }

        [TestCase("Semiconductor")]
        [TestCase("Semiconductors")]
        public void Semiconductor_UsesSectorEconomics(string sector)
        {
            Assert.AreEqual(2500f, MarketSimulator.GetReferencePrice(sector));
            Assert.AreEqual(400f, MarketSimulator.GetBaseMonthlyDemand(sector));
            Assert.AreEqual(1300f, MarketSimulator.GetOpsCostPerUnit(sector));
            Assert.AreEqual(150000m, MarketSimulator.GetMinMonthlyOps(sector));
        }

        [Test]
        public void UnlaunchedProduct_DoesNotSell()
        {
            SectorRegistry sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            DomainEventBus bus = new DomainEventBus();
            SimulationController sim = new SimulationController(sectors, bus, seed: 77);

            Company company = sim.CreatePlayerCompany(
                SectorId.Automotive,
                "Test Auto",
                "Brasil",
                "SP",
                new DateTime(2026, 1, 1),
                Money.FromUnits(500_000m));

            ProductInstance product = sim.CreateProduct(company, "Carro", "1.0");
            product.Status = ProductStatus.InDevelopment;
            product.UnitPrice = Money.FromUnits(90000m);

            sim.ProcessMonth(new DateTime(2026, 2, 1));

            Assert.AreEqual(0, product.UnitsSoldLastMonth);
            Assert.AreEqual(0L, company.MonthlyRevenue.Cents);
        }
    }
}
