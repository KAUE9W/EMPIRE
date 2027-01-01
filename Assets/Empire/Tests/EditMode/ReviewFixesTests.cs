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

        [Test]
        public void SameSectorProducts_ShareDemand_InsteadOfMultiplyingMarket()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 40);
            var date = new DateTime(2027, 1, 1);
            Company solo = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Solo", "BR", "SP", date, Money.FromUnits(500000m));
            for (int i = 0; i < 4; i++) sim.HireEmployee(solo, "ai_ml_engineer", "ai_research", null, Empire.Employees.SeniorityLevel.Pleno);
            ProductInstance pSolo = sim.CreateAndLaunchProduct(solo, "ModelSolo", "1.0", Money.FromUnits(60m), date);
            sim.ProcessMonth(date.AddMonths(1));
            int soloUnits = pSolo.UnitsSoldLastMonth;

            var sim2 = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 40);
            Company c1 = sim2.CreatePlayerCompany(SectorId.ArtificialIntelligence, "C1", "BR", "SP", date, Money.FromUnits(500000m));
            Company c2 = sim2.CreateCompetitorCompany(SectorId.ArtificialIntelligence, "C2", "BR", "SP", date, Money.FromUnits(500000m));
            Company c3 = sim2.CreateCompetitorCompany(SectorId.ArtificialIntelligence, "C3", "BR", "SP", date, Money.FromUnits(500000m));
            for (int i = 0; i < 4; i++)
            {
                sim2.HireEmployee(c1, "ai_ml_engineer", "ai_research", null, Empire.Employees.SeniorityLevel.Pleno);
                sim2.HireEmployee(c2, "ai_ml_engineer", "ai_research", null, Empire.Employees.SeniorityLevel.Pleno);
                sim2.HireEmployee(c3, "ai_ml_engineer", "ai_research", null, Empire.Employees.SeniorityLevel.Pleno);
            }
            ProductInstance p1 = sim2.CreateAndLaunchProduct(c1, "M1", "1.0", Money.FromUnits(60m), date);
            ProductInstance p2 = sim2.CreateAndLaunchProduct(c2, "M2", "1.0", Money.FromUnits(60m), date);
            ProductInstance p3 = sim2.CreateAndLaunchProduct(c3, "M3", "1.0", Money.FromUnits(60m), date);
            sim2.ProcessMonth(date.AddMonths(1));
            int totalThree = p1.UnitsSoldLastMonth + p2.UnitsSoldLastMonth + p3.UnitsSoldLastMonth;

            Assert.Less(p1.UnitsSoldLastMonth, soloUnits, "Concorrentes devem reduzir a fatia individual.");
            Assert.Less(totalThree, soloUnits * 2, "Três produtos não devem triplicar o mercado.");
        }

        [Test]
        public void HiringAnyEmployee_AlwaysImprovesDepartmentEffectiveness()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 41);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));

            float empty = sim.Hr.TeamEffectiveness(company, sim.Employees, "ai_research");
            sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "Estag", Empire.Employees.SeniorityLevel.Estagiario);
            float oneIntern = sim.Hr.TeamEffectiveness(company, sim.Employees, "ai_research");
            Assert.Greater(oneIntern, empty);

            sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "Senior", Empire.Employees.SeniorityLevel.Senior);
            float internPlusSenior = sim.Hr.TeamEffectiveness(company, sim.Employees, "ai_research");
            Assert.Greater(internPlusSenior, oneIntern);

            sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "Estag2", Empire.Employees.SeniorityLevel.Estagiario);
            float addedInternToSenior = sim.Hr.TeamEffectiveness(company, sim.Employees, "ai_research");
            Assert.Greater(addedInternToSenior, internPlusSenior);
        }

        [Test]
        public void ZeroEmployeeAi_HasLimitedCapacity()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 42);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "SoloAI", "BR", "SP", new DateTime(2027, 1, 1), Money.FromUnits(500000m));
            ProductInstance p = sim.CreateAndLaunchProduct(company, "Model", "1.0", Money.FromUnits(49m), new DateTime(2027, 1, 1));
            var res = sim.Market.SimulateProductMonth(p, company);
            Assert.Less(res.UnitsSold, 1000, "Empresa sem equipe não deve ter capacidade de milhares de clientes.");
        }

        [Test]
        public void DepartmentOrder_AppliesQualityEffectOnCompletion()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 43);
            var date = new DateTime(2027, 1, 1);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "Astra", "BR", "SP", date, Money.FromUnits(1000000m));
            ProductInstance p = sim.CreateProduct(company, "Model", "1.0", date);
            sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "Dev", Empire.Employees.SeniorityLevel.Senior);

            float repBefore = company.Reputation;
            float qualBefore = p.QualityScore;
            ProjectWorkItem project = sim.IssueDepartmentOrder(company, "Pesquisa aplicada", "ai_research", Money.FromUnits(30000m), 5, "COO");
            for (int d = 0; d < 10; d++) sim.ProcessDay(date.AddDays(d));

            Assert.AreEqual(ProjectStatus.Completed, project.Status);
            Assert.Greater(company.Reputation, repBefore);
            Assert.Greater(p.QualityScore, qualBefore);
            Assert.IsFalse(company.ActiveProjectIds.Contains(project.Id.Value));
        }

        [Test]
        public void Payables_AreSettledWhenCashIsAvailable()
        {
            var sim = new SimulationController(BuildRegistry(), new DomainEventBus(), seed: 44);
            var date = new DateTime(2027, 1, 1);
            Company company = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "DebtCo", "BR", "SP", date, Money.Zero);
            sim.HireEmployee(company, "ai_ml_engineer", "ai_research", "Dev", Empire.Employees.SeniorityLevel.Junior);

            // Mês sem caixa gera passivos 2000 e 2300.
            sim.ProcessMonth(date.AddMonths(1));
            Assert.Greater(company.Ledger.GetBalance("2000").Cents, 0);
            Assert.Greater(company.Ledger.GetBalance("2300").Cents, 0);

            // Injeta caixa suficiente e processa novo mês: passivos devem ser quitados.
            company.Ledger.Post(date.AddMonths(1).AddDays(5), "Aporte", "CAP-FIX",
                new LedgerEntryLine("1000", Money.FromUnits(500000m), Money.Zero, "Caixa"),
                new LedgerEntryLine("3000", Money.Zero, Money.FromUnits(500000m), "Capital"));
            company.CashOnHand = company.Ledger.GetBalance("1000");

            sim.ProcessMonth(date.AddMonths(2));
            Assert.AreEqual(0L, company.Ledger.GetBalance("2000").Cents);
            Assert.AreEqual(0L, company.Ledger.GetBalance("2300").Cents);
            Assert.IsTrue(company.Ledger.IsBalanced());
        }

        [Test]
        public void AiProduct_ComputesBenchmarks_AndGameTracksWishlistAndReviewBomb()
        {
            var reg = new SectorRegistry();
            reg.RegisterDefaults();
            var sim = new SimulationController(reg, new DomainEventBus(), seed: 45);
            var date = new DateTime(2027, 1, 1);

            Company aiCo = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "DeepAI", "BR", "SP", date, Money.FromUnits(1000000m));
            ProductInstance aiProd = sim.CreateProduct(aiCo, "DeepModel", "1.0", date);
            Assert.NotNull(aiProd.Ai);
            Assert.Greater(aiProd.Ai.Mmlu, 0f);
            Assert.Greater(aiProd.Ai.LatencyMs, 0f);
            Assert.Greater(aiProd.Ai.CostPer1MTokens, 0f);

            Company gdCo = sim.CreatePlayerCompany(SectorId.GameDevelopment, "Indies", "BR", "SP", date, Money.FromUnits(1000000m));
            var design = new GameProject { Genre = 0, Platform = 0, Scope = 0 };
            ProductInstance gameProd = sim.StartGame(gdCo, "Epic Quest", design, date);
            design.Advance(gameProd, 30f, 1f, 0f);
            Assert.Greater(design.Wishlist, 0);
            design.Bugs = 25;
            design.Review(gameProd, gdCo);
            Assert.AreEqual(1, design.ReviewBombs);
            Assert.IsNotEmpty(design.Sentiment);
        }

        [Test]
        public void AllRemainingSectors_InitializeAndEvaluateRealisticProfiles()
        {
            var reg = new SectorRegistry();
            reg.RegisterDefaults();
            var sim = new SimulationController(reg, new DomainEventBus(), seed: 46);
            var date = new DateTime(2027, 1, 1);

            var sectors = new[]
            {
                SectorId.Automotive,
                SectorId.Smartphone,
                SectorId.Semiconductor,
                SectorId.Banking,
                SectorId.Retail
            };
            foreach (var sid in sectors)
            {
                Company c = sim.CreatePlayerCompany(sid, sid + " Co", "BR", "SP", date, Money.FromUnits(5000000m));
                ProductInstance p = sim.CreateProduct(c, sid + " Flagship", "1.0", date);
                Assert.NotNull(p.SectorProfile, sid.ToString());
                Assert.Greater(p.SectorProfile.OpsCostMultiplier(), 0f, sid.ToString());
                Assert.Greater(p.SectorProfile.DemandMultiplier(), 0f, sid.ToString());
                Assert.IsNotEmpty(p.SectorProfile.SummaryLine(), sid.ToString());
                Assert.IsNotEmpty(p.SectorProfile.IncidentAlert(p.Name), sid.ToString());
            }
        }

        [Test]
        public void ResearchSystem_CompletesAndAppliesPermanentBonusToExistingAndNewProducts()
        {
            var reg = new SectorRegistry();
            reg.RegisterDefaults();
            var sim = new SimulationController(reg, new DomainEventBus(), seed: 47);
            var date = new DateTime(2027, 1, 1);

            Company gd = sim.CreatePlayerCompany(SectorId.GameDevelopment, "TechStudio", "BR", "SP", date, Money.FromUnits(500000m));
            ProductInstance existing = sim.CreateProduct(gd, "Game 1", "1.0", date);
            float gfxBefore = existing.GetAttribute("graphics").Value;

            Assert.IsTrue(sim.Research.StartResearch(gd, "gd_r_gfx"));
            for (int d = 0; d < 25; d++) sim.ProcessDay(date.AddDays(d));

            Assert.AreEqual(Empire.Research.ResearchStatus.Completed, sim.Research.GetState(gd.Id, "gd_r_gfx").Status);
            Assert.Greater(existing.GetAttribute("graphics").Value, gfxBefore);

            ProductInstance future = sim.CreateProduct(gd, "Game 2", "1.0", date.AddDays(30));
            Assert.Greater(future.GetAttribute("graphics").Value, gfxBefore);
        }

        [Test]
        public void StockMarket_PlayerIpo_ListsCompany_Generates12MHistory_AndAllowsTrading()
        {
            var reg = new SectorRegistry();
            reg.RegisterDefaults();
            var sim = new SimulationController(reg, new DomainEventBus(), seed: 48);
            var date = new DateTime(2027, 1, 1);

            Company pc = sim.CreatePlayerCompany(SectorId.ArtificialIntelligence, "NovaTech", "BR", "SP", date, Money.FromUnits(1000000m));
            pc.Reputation = 20f;
            Assert.IsFalse(StockMarket.CanIpo(pc));

            pc.Reputation = 40f;
            Assert.IsTrue(StockMarket.CanIpo(pc));
            long cashBefore = pc.CashOnHand.Cents;
            string msg = StockMarket.LaunchIpo(pc, date);
            Assert.IsTrue(StockMarket.IsPublic(pc), msg);
            Assert.Greater(pc.CashOnHand.Cents, cashBefore);
            Assert.AreEqual(12, StockMarket.GetHistory12M(pc).Length);

            var career = new CareerState { CompanyId = pc.Id.Value, PersonalCashCents = 50000000L };
            StockMarket.Trade(career, pc, 10);
            Assert.AreEqual(10, StockMarket.Owned(career, pc));
        }

        [Test]
        public void AllOrigins_GameDev_CanResearchTwo_LaunchGame_AndProfit()
        {
            var reg = new SectorRegistry();
            reg.RegisterDefaults();
            decimal[] originFactors = { 1m, .8m, .9m, 2m, 1.4m, 4m };
            string[] originNames = { "Empreendedor", "Trabalhador", "Endividado", "Herdeiro", "Investidor", "Milionário" };
            decimal[] diffFactors = { 1.5m, 1m, .8m, .6m };
            string[] diffNames = { "Fácil", "Normal", "Difícil", "Realista" };

            for (int d = 0; d < diffFactors.Length; d++)
            {
                for (int o = 0; o < originFactors.Length; o++)
                {
                    var sim = new SimulationController(reg, new DomainEventBus(), seed: 100 + o);
                    var date = new DateTime(2027, 1, 1);
                    decimal total = Math.Max(100000m, 500000m * originFactors[o] * diffFactors[d]);
                    decimal companyCash = total * 0.80m;

                    Company gd = sim.CreatePlayerCompany(SectorId.GameDevelopment, originNames[o] + " Studio", "BR", "SP", date, Money.FromUnits(companyCash));
                    sim.HireEmployee(gd, "gd_game_designer", "rnd", "Designer", Empire.Employees.SeniorityLevel.Junior);
                    sim.HireEmployee(gd, "gd_programmer", "engineering", "Dev", Empire.Employees.SeniorityLevel.Junior);

                    Assert.IsTrue(sim.Research.StartResearch(gd, "gd_r_gfx"), $"{originNames[o]}/{diffNames[d]} start gfx");
                    Assert.IsTrue(sim.Research.StartResearch(gd, "gd_r_ai"), $"{originNames[o]}/{diffNames[d]} start ai");

                    var design = new GameProject { Genre = 0, Platform = 0, Scope = 0, Model = 0 };
                    ProductInstance game = sim.StartGame(gd, "First Hit", design, date);

                    DateTime cur = date;
                    bool launched = false;
                    for (int day = 0; day < 180; day++)
                    {
                        cur = date.AddDays(day);
                        sim.ProcessDay(cur);
                        if (cur.Day == 1 && day > 0) sim.ProcessMonth(cur);
                        if (!launched && game.Status == ProductStatus.InDevelopment && design.Progress >= 100f)
                        {
                            sim.LaunchProduct(game, Money.FromUnits(79m), cur);
                            launched = true;
                        }
                        if (gd.Status == CompanyStatus.Bankrupt) break;
                    }

                    var r1 = sim.Research.GetState(gd.Id, "gd_r_gfx")?.Status;
                    var r2 = sim.Research.GetState(gd.Id, "gd_r_ai")?.Status;
                    Money profit = gd.MonthlyProfit();
                    string line = $"[{diffNames[d]} | {originNames[o]}] start={companyCash:N0} cash={gd.CashOnHand.ToUnits():N0} status={gd.Status} r1={r1} r2={r2} launched={launched} units={game.UnitsSoldTotal} rev={gd.MonthlyRevenue.ToUnits():N0} exp={gd.MonthlyExpenses.ToUnits():N0} profit={profit.ToUnits():N0}";
                    Assert.AreNotEqual(CompanyStatus.Bankrupt, gd.Status, "FALENCIA: " + line);
                    Assert.AreEqual(Empire.Research.ResearchStatus.Completed, r1, "R1: " + line);
                    Assert.AreEqual(Empire.Research.ResearchStatus.Completed, r2, "R2: " + line);
                    Assert.IsTrue(launched, "LAUNCH: " + line);
                    Assert.Greater(game.UnitsSoldTotal, 0, "UNITS: " + line);
                    UnityEngine.Debug.Log("BALANCE_OK " + line);
                }
            }
        }
    }
}
