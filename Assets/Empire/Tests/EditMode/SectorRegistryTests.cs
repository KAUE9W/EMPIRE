using System;
using NUnit.Framework;
using Empire.Companies;
using Empire.Core;
using Empire.Products;
using Empire.Sectors;

namespace Empire.Tests.EditMode
{
    public class SectorRegistryTests
    {
        [Test]
        public void Development_RequiresSuccessfulInvestmentBeforeRelease()
        {
            var registry = new SectorRegistry();
            registry.RegisterDefaults();
            var sim = new SimulationController(registry, new DomainEventBus(), seed: 42);
            var today = new DateTime(2027,1,1);
            var company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Aurora", "Brasil", "Recife", today, Money.FromUnits(5000000m));
            var product = sim.CreateProduct(company, "Luz", "1");
            var def = registry.Get(SectorId.ArtificialIntelligence).Investments[0];
            var order = sim.QueueInvestment(company, product, def.Id, def.MinCost, def.MinDays);
            Assert.IsFalse(sim.CanRelease(product));
            for (int d=0;d<def.MinDays;d++) sim.ProcessDay(today.AddDays(d));
            Assert.AreEqual(InvestmentOrderStatus.Completed, order.Status);
            Assert.IsTrue(sim.CanRelease(product));
            sim.LaunchProduct(product, Money.FromUnits(49m), today.AddDays(def.MinDays));
            Assert.IsFalse(sim.CanRelease(product));
            Assert.AreEqual(today.AddDays(def.MinDays).Date, DateTime.Parse(product.LaunchedAtIso, null, System.Globalization.DateTimeStyles.RoundtripKind).Date);
        }

        [Test]
        public void FoundingBudget_RespectsSectorFloorAndDifficulty()
        {
            var registry = new SectorRegistry();
            registry.RegisterDefaults();
            foreach (SectorId id in Enum.GetValues(typeof(SectorId)))
            {
                var sector = registry.Get(id).Descriptor;
                var normal = Empire.World.GameBootstrap.StartingFunds(sector, 1, 0);
                Assert.GreaterOrEqual(normal, sector.SuggestedMinCapital.ToUnits());
                Assert.Greater(Empire.World.GameBootstrap.StartingFunds(sector, 0, 0), normal);
                Assert.Greater(Empire.World.GameBootstrap.StartingFunds(sector, 1, 5), normal);
            }
        }
        [Test]
        public void RegisterDefaults_RegistersAllSevenSectors()
        {
            var reg = new SectorRegistry();
            reg.RegisterDefaults();

            foreach (SectorId id in (SectorId[])Enum.GetValues(typeof(SectorId)))
            {
                Assert.IsTrue(reg.TryGet(id, out ISectorModule module), $"Setor não registrado: {id}");
                Assert.NotNull(module);
                Assert.AreEqual(id, module.Descriptor.Id);
                Assert.IsNotEmpty(module.Descriptor.Name);
                Assert.IsNotNull(module.Investments);
                Assert.IsNotNull(module.Roles);
                Assert.IsNotNull(module.ProductAttributes);
                Assert.Greater(module.Investments.Count, 0, $"{id} sem investimentos");
                Assert.Greater(module.Roles.Count, 0, $"{id} sem cargos");
                Assert.Greater(module.ProductAttributes.Count, 0, $"{id} sem atributos");
            }
        }

        [Test]
        public void EachSector_CanCreateCompanyProductAndIssueInvestment()
        {
            var reg = new SectorRegistry();
            reg.RegisterDefaults();
            var sim = new SimulationController(reg, new DomainEventBus(), seed: 77);
            DateTime now = new DateTime(2027, 1, 1);

            foreach (SectorId id in (SectorId[])Enum.GetValues(typeof(SectorId)))
            {
                Company company = sim.CreatePlayerCompany(id, "Co " + id, "BR", "SP", now, Money.FromUnits(5000000m));
                Assert.NotNull(company);
                Assert.AreEqual(id.ToString(), company.SectorId);
                Assert.Greater(company.CashOnHand.Cents, 0);

                ProductInstance product = sim.CreateProduct(company, "Produto " + id, "1.0");
                Assert.NotNull(product);
                Assert.AreEqual(company.Id, product.CompanyId);
                Assert.Greater(product.Attributes.Count, 0, $"{id} produto sem atributos");

                ISectorModule module = reg.Get(id);
                string attrId = module.Investments[0].AffectedAttributes[0];
                InvestmentOrder order = sim.IssueOrder(company, product, attrId, 5f, Money.FromUnits(20000m), 10, "test");
                Assert.NotNull(order);
                Assert.AreEqual(InvestmentOrderStatus.InProgress, order.Status);
                Assert.AreEqual(product.Id.Value, order.TargetProductId);
            }
        }
    }
}

