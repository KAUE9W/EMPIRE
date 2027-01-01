using System;
using NUnit.Framework;
using Empire.Companies;
using Empire.Core;
using Empire.Finance;
using Empire.Products;
using Empire.Sectors;
using Empire.Sectors.ArtificialIntelligence;
using Empire.Sectors.Automotive;

namespace Empire.Tests.EditMode
{
    public class SimulationCoreTests
    {
        private static SectorRegistry BuildRegistry()
        {
            var reg = new SectorRegistry();
            reg.Register(new AiSectorModule());
            reg.Register(new AutomotiveSectorModule());
            return reg;
        }

        [Test]
        public void Insolvency_AllowsOnePeriodForRecovery_ThenClosesOnlyOnce()
        {
            var bus = new DomainEventBus();
            int closures = 0;
            bus.Subscribe<CompanyBankruptEvent>(e => closures++);
            var sim = new SimulationController(BuildRegistry(), bus);
            var date = new DateTime(2027,1,1);
            var c = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Teste", "BR", "SP", date, Money.FromUnits(100m));
            sim.ProcessMonth(date);
            Assert.AreEqual(CompanyStatus.Insolvent, c.Status);
            sim.ProcessMonth(date.AddMonths(1));
            Assert.AreEqual(CompanyStatus.Bankrupt, c.Status);
            int count = c.Ledger.Journal.Count;
            sim.ProcessMonth(date.AddMonths(2));
            Assert.AreEqual(count,c.Ledger.Journal.Count);
            Assert.AreEqual(1,closures);
        }

        [Test]
        public void Investment_ImprovesTargetAttribute_AndNotUnrelated()
        {
            var reg = BuildRegistry();
            ISectorModule ai = reg.Get(SectorId.ArtificialIntelligence);
            InvestmentDefinition def = null;
            foreach (InvestmentDefinition d in ai.Investments)
            {
                if (d.Id == "ai_coding") { def = d; break; }
            }
            Assert.NotNull(def);

            var product = new ProductInstance { CompanyId = CompanyId.New(), SectorId = "ArtificialIntelligence", Name = "M1", Version = "1.0" };
            foreach (ProductAttributeDefinition a in ai.ProductAttributes)
            {
                product.Attributes.Add(new ProductAttributeValue { AttributeId = a.Id, Value = a.DefaultValue, TargetValue = a.DefaultValue });
            }

            float beforeCoding = product.GetAttribute("coding").Value;
            float beforeMath = product.GetAttribute("math").Value;
            float beforeSpeed = product.GetAttribute("speed").Value;

            var order = new InvestmentOrder
            {
                CompanyId = product.CompanyId,
                InvestmentDefinitionId = def.Id,
                TargetProductId = product.Id.Value,
                Budget = def.MaxCost,
                DeadlineDays = def.MinDays,
                Status = InvestmentOrderStatus.InProgress
            };

            var rng = new Random(42);
            for (int i = 0; i < def.MinDays + 2; i++)
            {
                InvestmentEngine.ApplyProgress(order, def, product, 1.0f, 1.0f, rng);
            }

            Assert.AreEqual(InvestmentOrderStatus.Completed, order.Status);
            Assert.Greater(product.GetAttribute("coding").Value, beforeCoding, "coding deve melhorar");
            Assert.AreEqual(beforeMath, product.GetAttribute("math").Value, 0.001f, "math não deve mudar com investimento de coding");
            // speed is in ai_coding affected? check definition: ai_coding affects coding only
            Assert.AreEqual(beforeSpeed, product.GetAttribute("speed").Value, 0.001f, "speed não deve mudar com investimento de coding");
            Assert.Greater(product.QualityScore, 0f);
        }

        [Test]
        public void Investment_HasDiminishingReturns()
        {
            var reg = BuildRegistry();
            ISectorModule ai = reg.Get(SectorId.ArtificialIntelligence);
            InvestmentDefinition def = null;
            foreach (InvestmentDefinition d in ai.Investments)
            {
                if (d.Id == "ai_math") { def = d; break; }
            }
            Assert.NotNull(def);

            var low = new ProductInstance { CompanyId = CompanyId.New(), SectorId = "ArtificialIntelligence", Name = "Low", Version = "1.0" };
            var high = new ProductInstance { CompanyId = CompanyId.New(), SectorId = "ArtificialIntelligence", Name = "High", Version = "1.0" };
            low.Attributes.Add(new ProductAttributeValue { AttributeId = "math", Value = 30f });
            high.Attributes.Add(new ProductAttributeValue { AttributeId = "math", Value = 90f });

            var lowOrder = new InvestmentOrder { CompanyId = low.CompanyId, InvestmentDefinitionId = def.Id, TargetProductId = low.Id.Value, Budget = def.MaxCost, DeadlineDays = def.MinDays, Status = InvestmentOrderStatus.InProgress };
            var highOrder = new InvestmentOrder { CompanyId = high.CompanyId, InvestmentDefinitionId = def.Id, TargetProductId = high.Id.Value, Budget = def.MaxCost, DeadlineDays = def.MinDays, Status = InvestmentOrderStatus.InProgress };

            var rngA = new Random(7);
            var rngB = new Random(7);
            for (int i = 0; i < def.MinDays + 2; i++)
            {
                InvestmentEngine.ApplyProgress(lowOrder, def, low, 1.0f, 1.0f, rngA);
                InvestmentEngine.ApplyProgress(highOrder, def, high, 1.0f, 1.0f, rngB);
            }

            float lowGain = low.GetAttribute("math").Value - 30f;
            float highGain = high.GetAttribute("math").Value - 90f;
            Assert.Greater(lowGain, highGain, "ganho em atributo baixo deve ser maior que em atributo alto");
        }

        [Test]
        public void BankruptcySystem_HealthyCompany_StaysActive()
        {
            var company = new Company { Name = "Ok", SectorId = "ArtificialIntelligence" };
            company.Ledger.SeedDefaultChartOfAccounts();
            company.Ledger.Post(new DateTime(2027, 1, 1), "Capital", "CAP",
                new LedgerEntryLine("1000", Money.FromUnits(500000m), Money.Zero),
                new LedgerEntryLine("3000", Money.Zero, Money.FromUnits(500000m)));
            company.MonthlyRevenue = Money.FromUnits(100000m);
            company.MonthlyExpenses = Money.FromUnits(40000m);
            company.EmployeeMorale = 80f;
            company.Reputation = 60f;

            BankruptcySystem.Evaluate(company, new DateTime(2027, 2, 1));

            Assert.AreEqual(CompanyStatus.Active, company.Status);
            Assert.Less(company.Risk.BankruptcyRisk, 35f);
            Assert.Greater(company.Risk.MonthsOfRunway, 6);
        }

        [Test]
        public void BankruptcySystem_NoCashAndHeavyDebt_BecomesHighRiskOrBankrupt()
        {
            var company = new Company { Name = "Bad", SectorId = "ArtificialIntelligence" };
            company.Ledger.SeedDefaultChartOfAccounts();
            // Sem caixa, dívida alta (passivo > ativo)
            company.Ledger.Post(new DateTime(2027, 1, 1), "Empréstimo", "LOAN",
                new LedgerEntryLine("1000", Money.FromUnits(1000m), Money.Zero),
                new LedgerEntryLine("2100", Money.Zero, Money.FromUnits(1000m)));
            company.Ledger.Post(new DateTime(2027, 1, 2), "Perda operacional", "LOSS",
                new LedgerEntryLine("5100", Money.FromUnits(1000m), Money.Zero),
                new LedgerEntryLine("1000", Money.Zero, Money.FromUnits(1000m)));

            company.MonthlyRevenue = Money.Zero;
            company.MonthlyExpenses = Money.FromUnits(50000m);
            company.EmployeeMorale = 20f;
            company.Reputation = 10f;

            BankruptcySystem.Evaluate(company, new DateTime(2027, 2, 1));

            Assert.GreaterOrEqual(company.Risk.BankruptcyRisk, 75f);
            Assert.That(company.Status == CompanyStatus.Insolvent || company.Status == CompanyStatus.Bankrupt);
            Assert.IsNotEmpty(company.Risk.ActiveAlerts);
        }

        [Test]
        public void SimulationController_ProcessDay_ChargesCashAndProgressesInvestment()
        {
            var reg = BuildRegistry();
            var bus = new DomainEventBus();
            var sim = new SimulationController(reg, bus, seed: 99);

            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(1000000m));
            ProductInstance product = sim.CreateProduct(company, "Astra LLM", "1.0");
            float codingBefore = product.GetAttribute("coding").Value;

            Money cashBefore = company.Ledger.GetBalance("1000");
            InvestmentOrder order = sim.QueueInvestment(company, product, "ai_coding", Money.FromUnits(80000m), 30);

            sim.ProcessDay(new DateTime(2027, 1, 2));

            Money cashAfter = company.Ledger.GetBalance("1000");
            Assert.Less(cashAfter.Cents, cashBefore.Cents, "caixa deve cair ao investir");
            Assert.Greater(order.Progress, 0f, "progresso deve avançar");
            Assert.AreEqual(InvestmentOrderStatus.InProgress, order.Status);
            // após 1 dia, coding pode ainda não ter mudado (finaliza só no fim) — progresso sim.
            Assert.AreEqual(codingBefore, product.GetAttribute("coding").Value, 0.001f, "atributo só muda na finalização");
        }

        [Test]
        public void SimulationController_CompletesInvestment_ChangesProductAttribute()
        {
            var reg = BuildRegistry();
            var bus = new DomainEventBus();
            bool completedEvent = false;
            bus.Subscribe<ProjectCompletedEvent>(e => completedEvent = e.Success);

            var sim = new SimulationController(reg, bus, seed: 7);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(1000000m));
            ProductInstance product = sim.CreateProduct(company, "Astra LLM", "1.0");
            float codingBefore = product.GetAttribute("coding").Value;

            InvestmentOrder order = sim.QueueInvestment(company, product, "ai_coding", Money.FromUnits(80000m), 10);

            for (int day = 1; day <= 12; day++)
            {
                sim.ProcessDay(new DateTime(2027, 1, day));
            }

            Assert.AreEqual(InvestmentOrderStatus.Completed, order.Status);
            Assert.Greater(product.GetAttribute("coding").Value, codingBefore);
            Assert.IsTrue(completedEvent, "evento de projeto concluído deve disparar");
            Assert.IsTrue(company.Ledger.IsBalanced());
        }

        [Test]
        public void SimulationController_MonthlyOpex_NoCash_CreatesPayables()
        {
            var reg = BuildRegistry();
            var bus = new DomainEventBus();
            var sim = new SimulationController(reg, bus, seed: 1);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Broke", "BR", "SP", new DateTime(2027, 1, 1), Money.Zero);
            // sem capital inicial

            sim.ProcessMonth(new DateTime(2027, 2, 1));

            Assert.Greater(company.Ledger.GetBalance("2000").Cents + company.Ledger.GetBalance("2300").Cents, 0, "deve gerar contas a pagar");
            Assert.IsTrue(company.Ledger.IsBalanced(), "ledger deve permanecer balanceado mesmo sem caixa");
            Assert.Greater(company.TotalDebt.Cents, 0);
        }
    }
}
