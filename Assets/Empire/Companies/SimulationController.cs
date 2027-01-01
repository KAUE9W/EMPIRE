using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Products;
using Empire.Sectors;
using Empire.Finance;
using Empire.Economy;
using Empire.Employees;
using Empire.Research;

namespace Empire.Companies
{
    /// <summary>
    /// Controla o estado mutável da simulação (empresas/produtos/projetos/ordens/funcionários).
    /// Tickado pelo relógio (dia/mês).
    /// </summary>
    public sealed partial class SimulationController
    {
        public readonly List<Company> Companies = new List<Company>();
        public readonly List<ProductInstance> Products = new List<ProductInstance>();
        public readonly List<ProjectWorkItem> Projects = new List<ProjectWorkItem>();
        public readonly List<InvestmentOrder> Investments = new List<InvestmentOrder>();
        public readonly List<Employee> Employees = new List<Employee>();
        public readonly SectorRegistry Sectors;
        public readonly DomainEventBus EventBus;
        public readonly Random Rng;
        public readonly MarketSimulator Market;
        public readonly EmployeeService Hr;
        public readonly ResearchSystem Research = new ResearchSystem();

        public SimulationController(SectorRegistry sectors, DomainEventBus eventBus, int seed = 12345)
        {
            Sectors = sectors;
            EventBus = eventBus;
            Rng = new Random(seed);
            Market = new MarketSimulator(seed + 100);
            Hr = new EmployeeService(seed + 200);
        }

        public Company CreatePlayerCompany(SectorId sectorId, string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            ISectorModule module = Sectors.Get(sectorId);
            Company company = module.CreateStarterCompany(name, country, city, foundedDate, initialCapital);
            Companies.Add(company);
            return company;
        }

        public Company CreateCompetitorCompany(SectorId sectorId, string name, string country, string city, DateTime foundedDate, Money initialCapital)
        {
            ISectorModule module = Sectors.Get(sectorId);
            Company company = module.CreateStarterCompany(name, country, city, foundedDate, initialCapital);
            company.IsPlayerControlled = false;
            Companies.Add(company);
            return company;
        }

        public ProductInstance CreateProduct(Company company, string name, string version, DateTime? date = null)
        {
            ISectorModule module = Sectors.Get(Enum.Parse<SectorId>(company.SectorId));
            ProductInstance product = new ProductInstance
            {
                CompanyId = company.Id,
                SectorId = company.SectorId,
                Name = name,
                Version = version,
                Status = ProductStatus.InDevelopment,
                CreatedAt = date ?? DateTime.UtcNow
            };

            IReadOnlyList<ProductAttributeDefinition> attrs = module.ProductAttributes;
            for (int i = 0; i < attrs.Count; i++)
            {
                product.Attributes.Add(new ProductAttributeValue
                {
                    AttributeId = attrs[i].Id,
                    Value = attrs[i].DefaultValue,
                    TargetValue = attrs[i].DefaultValue
                });
            }

            product.QualityScore = InvestmentEngine.ComputeQualityScore(product);
            if (company.SectorId == "ArtificialIntelligence")
            {
                product.Ai = new AiProductProfile();
                product.Ai.Evaluate(product, company);
            }
            else if (company.SectorId != "GameDevelopment")
            {
                product.SectorProfile = new SectorProductProfile();
                product.SectorProfile.Evaluate(product, company);
            }
            Research.ApplyCompletedBonuses(company.Id, product);
            Products.Add(product);
            company.ProductIds.Add(product.Id.Value);
            return product;
        }

        public Employee HireEmployee(Company company, string roleId, string departmentId, string name, SeniorityLevel seniority)
        {
            Employee e = Hr.Hire(company, roleId, departmentId, name, seniority);
            Employees.Add(e);
            return e;
        }

        public bool FireEmployee(Company company, string employeeId)
        {
            for (int i = 0; i < Employees.Count; i++)
            {
                Employee e = Employees[i];
                if (e.Id.Value != employeeId || e.CompanyId != company.Id || !e.IsEmployed) continue;
                Hr.Fire(company, e);
                return true;
            }
            return false;
        }

        public int CountEmployees(CompanyId companyId, string departmentId = null, bool onlyEmployed = true)
        {
            int count = 0;
            for (int i = 0; i < Employees.Count; i++)
            {
                Employee e = Employees[i];
                if (e.CompanyId != companyId) continue;
                if (onlyEmployed && !e.IsEmployed) continue;
                if (!string.IsNullOrWhiteSpace(departmentId) && !string.Equals(e.DepartmentId, departmentId, StringComparison.OrdinalIgnoreCase)) continue;
                count++;
            }
            return count;
        }

        public List<Employee> GetEmployees(CompanyId companyId, bool onlyEmployed = true)
        {
            List<Employee> list = new List<Employee>();
            for (int i = 0; i < Employees.Count; i++)
            {
                Employee e = Employees[i];
                if (e.CompanyId != companyId) continue;
                if (onlyEmployed && !e.IsEmployed) continue;
                list.Add(e);
            }
            return list;
        }

        public ProjectWorkItem IssueDepartmentOrder(Company company, string title, string departmentId, Money budget, int deadlineDays, string requestedBy = "player")
        {
            ProjectWorkItem project = new ProjectWorkItem
            {
                CompanyId = company.Id,
                Name = string.IsNullOrWhiteSpace(requestedBy) ? title : $"{title} (por {requestedBy})",
                SectorId = company.SectorId,
                DepartmentId = string.IsNullOrWhiteSpace(departmentId) ? "operations" : departmentId,
                Status = ProjectStatus.InProgress,
                Budget = budget,
                DurationDays = Math.Max(1, deadlineDays)
            };
            Projects.Add(project);
            company.ActiveProjectIds.Add(project.Id.Value);
            if (budget.Cents > 0 && company.Ledger.GetBalance("1000") >= budget)
            {
                company.Ledger.Post(company.FoundedDate, $"Projeto: {project.Name}", $"PRJ-{project.Id.Value}",
                    new LedgerEntryLine("5400", budget, Money.Zero, project.Name),
                    new LedgerEntryLine("1000", Money.Zero, budget, "Caixa"));
                company.CashOnHand = company.Ledger.GetBalance("1000");
                project.Spent = budget;
            }
            return project;
        }

        public InvestmentOrder QueueInvestment(Company company, ProductInstance product, string investmentDefinitionId, Money budget, int deadlineDays)
        {
            InvestmentOrder order = new InvestmentOrder
            {
                CompanyId = company.Id,
                InvestmentDefinitionId = investmentDefinitionId,
                TargetProductId = product.Id.Value,
                DepartmentId = ResolveDepartment(company.SectorId, investmentDefinitionId),
                Budget = budget,
                DeadlineDays = Math.Max(1, deadlineDays),
                Status = InvestmentOrderStatus.InProgress,
                RequestedBy = "player"
            };

            if (budget.Cents > 0 && company.Ledger.GetBalance("1000") >= budget)
            {
                company.Ledger.Post(company.FoundedDate, $"Investimento: {investmentDefinitionId}", $"INV-{order.Id}",
                    new LedgerEntryLine("5400", budget, Money.Zero, investmentDefinitionId),
                    new LedgerEntryLine("1000", Money.Zero, budget, "Caixa"));
                company.CashOnHand = company.Ledger.GetBalance("1000");
                order.Notes = "PREPAID";
            }

            Investments.Add(order);
            company.ActiveProjectIds.Add(order.Id);
            return order;
        }

        public InvestmentOrder IssueOrder(Company company, ProductInstance product, string targetAttributeId, float targetDelta, Money budget, int deadlineDays, string requestedBy = "player")
        {
            string investmentId = FindBestInvestmentForAttribute(company.SectorId, targetAttributeId);
            if (investmentId == null)
                throw new InvalidOperationException($"Nenhum investimento encontrado para atributo '{targetAttributeId}' no setor {company.SectorId}.");

            InvestmentOrder order = QueueInvestment(company, product, investmentId, budget, deadlineDays);
            order.RequestedBy = string.IsNullOrWhiteSpace(requestedBy) ? "player" : requestedBy;
            order.Notes = $"Ordem: melhorar {targetAttributeId} em +{targetDelta:0.#}";

            ProductAttributeValue attr = product.GetAttribute(targetAttributeId);
            if (attr != null)
            {
                attr.TargetValue = Math.Min(100f, attr.Value + Math.Max(0f, targetDelta));
            }

            return order;
        }

        public bool CanRelease(ProductInstance product)
        {
            if (product?.Game != null) return product.Status == ProductStatus.InDevelopment && product.Game.Progress >= 65;
            return product != null && product.Status == ProductStatus.InDevelopment &&
                Investments.Exists(o => o.CompanyId == product.CompanyId && o.TargetProductId == product.Id.Value &&
                    o.Status == InvestmentOrderStatus.Completed);
        }

        public void LaunchProduct(ProductInstance product, Money unitPrice, DateTime? date = null)
        {
            if (product == null) return;
            if (product.Game != null)
            {
                if (!CanRelease(product)) throw new InvalidOperationException("Conclua a produção antes de lançar.");
                product.Game.Review(product,FindCompany(product.CompanyId));
                if(product.Game.Model==1) unitPrice=Money.Zero;
            }
            product.UnitPrice = unitPrice;
            product.Status = ProductStatus.Launched;
            var launchDate = DateTime.SpecifyKind(date ?? DateTime.UtcNow, DateTimeKind.Utc);
            product.LaunchedAtIso = launchDate.ToString("o");
            if (product.MonthlyOperatingCost.Cents <= 0)
            {
                product.MonthlyOperatingCost = Money.FromUnits(MarketSimulator.GetMinMonthlyOps(product.SectorId));
            }
            EventBus.Publish(new ProductLaunchedEvent
            {
                OccurredAt = new DateTimeOffset(launchDate),
                CompanyId = product.CompanyId,
                ProductId = product.Id,
                ProductName = product.Name,
                SectorId = product.SectorId
            });
        }

        public List<ProductInstance> GetProductsForCompany(CompanyId companyId)
        {
            var list = new List<ProductInstance>();
            for (int i = 0; i < Products.Count; i++)
            {
                if (Products[i].CompanyId == companyId) list.Add(Products[i]);
            }
            return list;
        }

        public List<Company> GetPlayerCompanies()
        {
            var list = new List<Company>();
            for (int i = 0; i < Companies.Count; i++)
            {
                if (Companies[i].IsPlayerControlled) list.Add(Companies[i]);
            }
            return list;
        }

        public ISectorModule GetSectorModule(string sectorId)
        {
            if (string.IsNullOrWhiteSpace(sectorId)) return null;
            if (!Enum.TryParse(sectorId, out SectorId sid)) return null;
            return Sectors.TryGet(sid, out ISectorModule module) ? module : null;
        }

        public IReadOnlyList<InvestmentDefinition> GetInvestmentsForSector(string sectorId)
        {
            ISectorModule module = GetSectorModule(sectorId);
            return module != null ? module.Investments : Array.Empty<InvestmentDefinition>();
        }

        public InvestmentOrder QueueInvestmentByDefinitionId(Company company, ProductInstance product, string investmentDefinitionId, Money? budget = null, int? deadlineDays = null)
        {
            if (company == null) throw new ArgumentNullException(nameof(company));
            if (product == null) throw new ArgumentNullException(nameof(product));
            InvestmentDefinition def = FindInvestmentDefinition(company.SectorId, investmentDefinitionId);
            if (def == null) throw new InvalidOperationException($"Investimento '{investmentDefinitionId}' nao existe no setor {company.SectorId}.");

            Money finalBudget = budget ?? SuggestBudget(def);
            int finalDays = deadlineDays ?? SuggestDeadline(def);
            InvestmentOrder order = QueueInvestment(company, product, def.Id, finalBudget, finalDays);
            ApplyInvestmentTargets(product, def);
            return order;
        }

        public ProductInstance CreateAndLaunchProduct(Company company, string name, string version, Money unitPrice, DateTime? date = null)
        {
            ProductInstance product = CreateProduct(company, name, version, date);
            LaunchProduct(product, unitPrice, date);
            return product;
        }

        public void SetProductPrice(ProductInstance product, Money unitPrice)
        {
            if (product == null) return;
            if (unitPrice.Cents < 1) unitPrice = Money.FromCents(1);
            product.UnitPrice = unitPrice;
        }

        public List<InvestmentOrder> GetInvestmentsForCompany(CompanyId companyId)
        {
            var list = new List<InvestmentOrder>();
            for (int i = 0; i < Investments.Count; i++)
            {
                if (Investments[i].CompanyId == companyId) list.Add(Investments[i]);
            }
            return list;
        }

        public List<ProjectWorkItem> GetProjectsForCompany(CompanyId companyId)
        {
            var list = new List<ProjectWorkItem>();
            for (int i = 0; i < Projects.Count; i++)
            {
                if (Projects[i].CompanyId == companyId) list.Add(Projects[i]);
            }
            return list;
        }

        public float GetAverageProductQuality(CompanyId companyId)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < Products.Count; i++)
            {
                ProductInstance p = Products[i];
                if (p.CompanyId != companyId) continue;
                sum += p.QualityScore;
                count++;
            }
            return count == 0 ? 0f : sum / count;
        }

        private static Money SuggestBudget(InvestmentDefinition def)
        {
            long min = def.MinCost.Cents;
            long max = def.MaxCost.Cents;
            long suggested = min + (long)((max - min) * 0.18);
            long cap = Money.FromUnits(500000m).Cents;
            if (suggested > cap) suggested = cap;
            if (suggested < min) suggested = min;
            return Money.FromCents(suggested);
        }

        private static int SuggestDeadline(InvestmentDefinition def)
        {
            int d = (def.MinDays + def.MaxDays) / 3;
            if (d < def.MinDays) d = def.MinDays;
            if (d > def.MaxDays) d = def.MaxDays;
            return Math.Max(5, d);
        }

        private static void ApplyInvestmentTargets(ProductInstance product, InvestmentDefinition inv)
        {
            if (product == null || inv?.AffectedAttributes == null) return;
            for (int i = 0; i < inv.AffectedAttributes.Length; i++)
            {
                ProductAttributeValue attr = product.GetAttribute(inv.AffectedAttributes[i]);
                if (attr == null) continue;
                float delta = 6f;
                if (inv.Risk >= 0.30f) delta = 8f;
                if (inv.Risk <= 0.10f) delta = 5f;
                attr.TargetValue = Math.Min(100f, Math.Max(attr.TargetValue, attr.Value + delta));
            }
        }

        public void ProcessDay(DateTime date)
        {
            AdvanceGames(date);
            for (int i = 0; i < Investments.Count; i++)
            {
                InvestmentOrder order = Investments[i];
                if (order.Status != InvestmentOrderStatus.InProgress) continue;

                Company company = FindCompany(order.CompanyId);
                ProductInstance product = FindProduct(order.TargetProductId);
                if (company == null || company.Status == CompanyStatus.Bankrupt || product == null)
                {
                    order.Status = InvestmentOrderStatus.Failed;
                    if (company != null) company.ActiveProjectIds.Remove(order.Id);
                    continue;
                }

                InvestmentDefinition def = FindInvestmentDefinition(company.SectorId, order.InvestmentDefinitionId);
                if (def == null)
                {
                    order.Status = InvestmentOrderStatus.Failed;
                    company.ActiveProjectIds.Remove(order.Id);
                    continue;
                }

                int days = Math.Max(1, order.DeadlineDays);
                long invBase = order.Budget.Cents / days;
                long invRem = order.Budget.Cents % days;
                Money dailyCost = Money.FromCents(order.ElapsedDays == days - 1 ? invBase + invRem : invBase);
                Money cash = company.Ledger.GetBalance("1000");
                float teamEffectiveness = Hr.TeamEffectiveness(company, Employees, def.DepartmentId);
                float infra = EstimateInfrastructure(company);

                if (order.Notes != "PREPAID")
                {
                    if (dailyCost.Cents > 0 && cash >= dailyCost)
                    {
                        company.Ledger.Post(date, $"Investimento: {def.Name}", $"INV-{order.Id}",
                            new LedgerEntryLine("5400", dailyCost, Money.Zero, def.Name),
                            new LedgerEntryLine("1000", Money.Zero, dailyCost, "Caixa"));
                        company.CashOnHand = company.Ledger.GetBalance("1000");
                    }
                    else
                    {
                        // Sem caixa: investimento trava (sem progresso) até haver liquidez.
                        AddAlertOnce(company, $"Sem caixa para investimento diário: {def.Name}.");
                        continue;
                    }
                }

                InvestmentEngine.ApplyProgress(order, def, product, teamEffectiveness, infra, Rng);

                if (order.Status == InvestmentOrderStatus.Completed || order.Status == InvestmentOrderStatus.Failed)
                {
                    company.ActiveProjectIds.Remove(order.Id);
                    EventBus.Publish(new ProjectCompletedEvent
                    {
                        OccurredAt = new DateTimeOffset(date),
                        CompanyId = company.Id,
                        ProjectId = new ProjectId(order.Id),
                        ProjectName = def.Name,
                        Success = order.Status == InvestmentOrderStatus.Completed
                    });
                }
            }

            for (int i = 0; i < Projects.Count; i++)
            {
                ProjectWorkItem project = Projects[i];
                if (project.Status != ProjectStatus.InProgress) continue;
                Company company = FindCompany(project.CompanyId);
                if (company == null || company.Status == CompanyStatus.Bankrupt || company.Status == CompanyStatus.Closed)
                {
                    project.Status = ProjectStatus.Failed;
                    company?.ActiveProjectIds.Remove(project.Id.Value);
                    continue;
                }

                float teamEffectiveness = Hr.TeamEffectiveness(company, Employees, project.DepartmentId);
                int pDays = Math.Max(1, project.DurationDays);
                long pBase = project.Budget.Cents / pDays;
                long pRem = project.Budget.Cents % pDays;
                Money dailyCost = project.DurationDays > 0
                    ? Money.FromCents(project.ElapsedDays == pDays - 1 ? pBase + pRem : pBase)
                    : Money.Zero;
                Money cash = company.Ledger.GetBalance("1000");
                if (project.Spent.Cents < project.Budget.Cents)
                {
                    if (dailyCost.Cents > 0 && cash >= dailyCost)
                    {
                        company.Ledger.Post(date, $"Projeto: {project.Name}", $"PRJ-{project.Id.Value}",
                            new LedgerEntryLine("5400", dailyCost, Money.Zero, project.Name),
                            new LedgerEntryLine("1000", Money.Zero, dailyCost, "Caixa"));
                        company.CashOnHand = company.Ledger.GetBalance("1000");
                    }
                    else if (dailyCost.Cents > 0)
                    {
                        AddAlertOnce(company, $"Sem caixa para projeto diário: {project.Name}.");
                        continue;
                    }
                }

                ProjectSimulator.AdvanceDay(project, teamEffectiveness, Rng, date);

                if (project.Status == ProjectStatus.Completed)
                {
                    ApplyCompletedDepartmentProject(company, project);
                }

                if (project.Status == ProjectStatus.Completed || project.Status == ProjectStatus.Failed)
                {
                    company.ActiveProjectIds.Remove(project.Id.Value);
                    EventBus.Publish(new ProjectCompletedEvent
                    {
                        OccurredAt = new DateTimeOffset(date),
                        CompanyId = company.Id,
                        ProjectId = project.Id,
                        ProjectName = project.Name,
                        Success = project.Status == ProjectStatus.Completed
                    });
                }
            }

            for (int i = 0; i < Companies.Count; i++)
            {
                Company company = Companies[i];
                if (company.Status == CompanyStatus.Bankrupt || company.Status == CompanyStatus.Closed) continue;
                var done = Research.AdvanceDay(company, date, Hr.TeamEffectiveness(company, Employees, "rnd"), Products);
                for (int r = 0; r < done.Count; r++)
                {
                    EventBus.Publish(new ProjectCompletedEvent
                    {
                        OccurredAt = new DateTimeOffset(date),
                        CompanyId = company.Id,
                        ProjectName = "Pesquisa concluída: " + done[r].Name,
                        Success = true
                    });
                }
            }
        }

        public void ProcessMonth(DateTime date)
        {
            for (int i = 0; i < Companies.Count; i++)
            {
                Companies[i].MonthlyRevenue = Money.Zero;
                Companies[i].MonthlyExpenses = Money.Zero;
            }

            // Mercado primeiro (gera receita/custo por produto).
            Market.ProcessMonth(date, Companies, Products, EventBus);

            for (int i = 0; i < Companies.Count; i++)
            {
                Company company = Companies[i];
                if (company.Status == CompanyStatus.Bankrupt || company.Status == CompanyStatus.Closed) continue;
                ApplyMonthlyOperatingCosts(company, date);
                SettlePayables(company, date);
                EvaluateSectorSpecialEvents(company, date);
                BankruptcySystem.Evaluate(company, date);
                StockMarket.RecordMonth(company);

                if (company.Status == CompanyStatus.Bankrupt)
                {
                    foreach (var employee in Employees)
                        if (employee.CompanyId == company.Id && employee.IsEmployed) Hr.Fire(company, employee);
                    foreach (var product in Products)
                        if (product.CompanyId == company.Id) product.Status = ProductStatus.Discontinued;
                    company.ActiveProjectIds.Clear();
                    EventBus.Publish(new CompanyBankruptEvent
                    {
                        OccurredAt = new DateTimeOffset(date),
                        CompanyId = company.Id,
                        CompanyName = company.Name,
                        Reason = company.Risk.ActiveAlerts.Count > 0 ? company.Risk.ActiveAlerts[0] : "Insolvência"
                    });
                }
            }
        }

        // OPEX-MONTH closes the period. The journal survives mid-month saves.
        public static Money ExpensesSinceLastClose(Ledger ledger)
        {
            Money total = Money.Zero;
            for (int i = ledger.Journal.Count - 1; i >= 0; i--)
            {
                JournalEntry entry = ledger.Journal[i];
                if (entry.Reference == "OPEX-MONTH") break;
                foreach (LedgerEntryLine line in entry.Lines)
                {
                    if (ledger.GetAccount(line.AccountCode).Type == AccountType.Expense)
                        total += line.Debit - line.Credit;
                }
            }
            return total;
        }

        private static Money GetFixedMonthlyOperations(string sectorId)
        {
            return sectorId switch
            {
                "Automotive" => Money.FromUnits(45000m),
                "Semiconductor" => Money.FromUnits(35000m),
                "Semiconductors" => Money.FromUnits(35000m),
                "Smartphone" => Money.FromUnits(20000m),
                "Banking" => Money.FromUnits(18000m),
                "Retail" => Money.FromUnits(12000m),
                _ => Money.FromUnits(8000m)
            };
        }

        private void SettlePayables(Company company, DateTime date)
        {
            Money cash = company.Ledger.GetBalance("1000");
            if (cash.Cents <= 0) return;

            Money salariesDue = company.Ledger.GetBalance("2300");
            if (salariesDue.Cents > 0 && cash.Cents > 0)
            {
                Money pay = cash >= salariesDue ? salariesDue : cash;
                company.Ledger.Post(date, "Pagamento de salários em atraso", "PAY-SAL",
                    new LedgerEntryLine("2300", pay, Money.Zero, "Salários a pagar"),
                    new LedgerEntryLine("1000", Money.Zero, pay, "Caixa"));
                cash = company.Ledger.GetBalance("1000");
            }

            Money accountsDue = company.Ledger.GetBalance("2000");
            if (accountsDue.Cents > 0 && cash.Cents > 0)
            {
                Money pay = cash >= accountsDue ? accountsDue : cash;
                company.Ledger.Post(date, "Pagamento de contas a pagar", "PAY-AP",
                    new LedgerEntryLine("2000", pay, Money.Zero, "Contas a pagar"),
                    new LedgerEntryLine("1000", Money.Zero, pay, "Caixa"));
            }

            company.CashOnHand = company.Ledger.GetBalance("1000");
        }

        private void ApplyCompletedDepartmentProject(Company company, ProjectWorkItem project)
        {
            float q = Clamp(0f, 1f, (project.Quality - 20f) / 80f);
            company.Reputation = Clamp(0f, 100f, company.Reputation + (1.0f + q * 3.0f));

            string dept = (project.DepartmentId ?? "operations").ToLowerInvariant();
            if (dept == "hr")
            {
                for (int i = 0; i < Employees.Count; i++)
                {
                    Employee e = Employees[i];
                    if (!e.IsEmployed || e.CompanyId != company.Id) continue;
                    e.Morale = Clamp(0f, 100f, e.Morale + 3f + (q * 7f));
                    e.Loyalty = Clamp(0f, 100f, e.Loyalty + 2f + (q * 4f));
                }
                company.EmployeeMorale = EstimateAverageMorale(company);
            }
            else if (dept == "marketing" || dept == "sales")
            {
                company.Reputation = Clamp(0f, 100f, company.Reputation + (1.5f + q * 3.0f));
                for (int i = 0; i < Products.Count; i++)
                {
                    ProductInstance p = Products[i];
                    if (p.CompanyId != company.Id || p.Status != ProductStatus.Launched) continue;
                    p.MarketFitScore = Clamp(0f, 100f, p.MarketFitScore + 2f + (q * 4f));
                }
            }
            else if (dept == "quality" || dept == "ai_research" || dept == "research" || dept == "engineering" || dept == "ai_platform" || dept == "rnd")
            {
                float boost = 1.5f + (q * 3.0f);
                for (int i = 0; i < Products.Count; i++)
                {
                    ProductInstance p = Products[i];
                    if (p.CompanyId != company.Id) continue;
                    for (int a = 0; a < p.Attributes.Count; a++)
                    {
                        p.Attributes[a].Value = Clamp(0f, 100f, p.Attributes[a].Value + boost);
                        p.Attributes[a].TargetValue = Math.Max(p.Attributes[a].TargetValue, p.Attributes[a].Value);
                    }
                    p.QualityScore = InvestmentEngine.ComputeQualityScore(p);
                }
            }
            else if ((dept == "operations" || dept == "finance") && company.CashOnHand.Cents > 0)
            {
                company.Risk.ActiveAlerts.Clear();
            }
        }

        private void EvaluateSectorSpecialEvents(Company company, DateTime date)
        {
            for (int i = 0; i < Products.Count; i++)
            {
                ProductInstance p = Products[i];
                if (p.CompanyId != company.Id || p.Status != ProductStatus.Launched) continue;
                if (p.Ai != null)
                {
                    p.Ai.Evaluate(p, company);
                    if (p.Ai.HallucinationRate > 25f && Rng.NextDouble() < 0.25)
                    {
                        p.Ai.SafetyIncidents++;
                        company.Reputation = Clamp(0f, 100f, company.Reputation - 2.5f);
                        AddAlertOnce(company, $"Incidente de segurança/alucinação em {p.Name} ({p.Ai.HallucinationRate:0.#}%).");
                    }
                }
                else if (p.Game != null && date.Month == 12 && p.Game.Critics >= 85)
                {
                    company.Reputation = Clamp(0f, 100f, company.Reputation + 5f);
                    AddAlertOnce(company, $"Prêmio da crítica: {p.Name} ({p.Game.Critics}/100)!");
                }
                else if (p.SectorProfile != null)
                {
                    p.SectorProfile.Evaluate(p, company);
                    if (p.SectorProfile.RiskPercent >= 25f && Rng.NextDouble() < 0.20)
                    {
                        p.SectorProfile.Incidents++;
                        company.Reputation = Clamp(0f, 100f, company.Reputation - 2f);
                        AddAlertOnce(company, p.SectorProfile.IncidentAlert(p.Name));
                    }
                }
            }
        }

        private void ApplyMonthlyOperatingCosts(Company company, DateTime date)
        {
            Money payroll = Hr.MonthlyPayroll(company, Employees);
            Money operations = GetFixedMonthlyOperations(company.SectorId);
            Money total = payroll + operations;

            if (total.Cents <= 0) return;

            company.MonthlyExpenses = total + ExpensesSinceLastClose(company.Ledger);

            Money cash = company.Ledger.GetBalance("1000");
            if (cash.Cents <= 0)
            {
                // Sem caixa: registra conta a pagar (passivo) sem saída de caixa.
                company.Ledger.Post(date, "Custos operacionais mensais (a pagar)", "OPEX-MONTH",
                    new LedgerEntryLine("5100", payroll, Money.Zero, "Salários"),
                    new LedgerEntryLine("5500", operations, Money.Zero, "Operações"),
                    new LedgerEntryLine("2300", Money.Zero, payroll, "Salários a pagar"),
                    new LedgerEntryLine("2000", Money.Zero, operations, "Contas a pagar"));
            }
            else if (cash >= total)
            {
                company.Ledger.Post(date, "Custos operacionais mensais", "OPEX-MONTH",
                    new LedgerEntryLine("5100", payroll, Money.Zero, "Salários"),
                    new LedgerEntryLine("5500", operations, Money.Zero, "Operações"),
                    new LedgerEntryLine("1000", Money.Zero, total, "Caixa"));
            }
            else
            {
                // Pagamento parcial: paga o que tem em caixa, restante vira passivo proporcional.
                Money remaining = total - cash;
                Money salariesPayable = Money.FromCents((long)(remaining.Cents * ((double)payroll.Cents / total.Cents)));
                Money opsPayable = remaining - salariesPayable;
                company.Ledger.Post(date, "Custos operacionais mensais (parcial)", "OPEX-MONTH",
                    new LedgerEntryLine("5100", payroll, Money.Zero, "Salários"),
                    new LedgerEntryLine("5500", operations, Money.Zero, "Operações"),
                    new LedgerEntryLine("1000", Money.Zero, cash, "Caixa"),
                    new LedgerEntryLine("2300", Money.Zero, salariesPayable, "Salários a pagar"),
                    new LedgerEntryLine("2000", Money.Zero, opsPayable, "Contas a pagar"));
            }

            company.CashOnHand = company.Ledger.GetBalance("1000");
            company.EmployeeMorale = EstimateAverageMorale(company);
        }

        public void ClearState()
        {
            Companies.Clear();
            Products.Clear();
            Projects.Clear();
            Investments.Clear();
            Employees.Clear();
        }

        public Company FindCompany(CompanyId id)
        {
            for (int i = 0; i < Companies.Count; i++)
            {
                if (Companies[i].Id == id) return Companies[i];
            }
            return null;
        }

        public ProductInstance FindProduct(string productId)
        {
            for (int i = 0; i < Products.Count; i++)
            {
                if (Products[i].Id.Value == productId) return Products[i];
            }
            return null;
        }

        private string ResolveDepartment(string sectorId, string investmentDefinitionId)
        {
            InvestmentDefinition def = FindInvestmentDefinition(sectorId, investmentDefinitionId);
            return def != null ? def.DepartmentId : "operations";
        }

        private string FindBestInvestmentForAttribute(string sectorId, string attributeId)
        {
            if (!Enum.TryParse(sectorId, out SectorId sid)) return null;
            if (!Sectors.TryGet(sid, out ISectorModule module)) return null;
            IReadOnlyList<InvestmentDefinition> list = module.Investments;
            for (int i = 0; i < list.Count; i++)
            {
                string[] attrs = list[i].AffectedAttributes;
                if (attrs == null) continue;
                for (int a = 0; a < attrs.Length; a++)
                {
                    if (string.Equals(attrs[a], attributeId, StringComparison.OrdinalIgnoreCase))
                        return list[i].Id;
                }
            }
            return null;
        }

        private InvestmentDefinition FindInvestmentDefinition(string sectorId, string investmentId)
        {
            if (!Enum.TryParse(sectorId, out SectorId sid)) return null;
            if (!Sectors.TryGet(sid, out ISectorModule module)) return null;
            IReadOnlyList<InvestmentDefinition> list = module.Investments;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == investmentId) return list[i];
            }
            return null;
        }

        private float EstimateAverageMorale(Company company)
        {
            int count = 0;
            float sum = 0f;
            for (int i = 0; i < Employees.Count; i++)
            {
                Employee e = Employees[i];
                if (!e.IsEmployed || e.CompanyId != company.Id) continue;
                sum += e.Morale;
                count++;
            }
            if (count == 0) return company.EmployeeMorale;
            return sum / count;
        }

        private static float EstimateInfrastructure(Company company)
        {
            float cashScore = company.CashOnHand.Cents <= 0 ? 0.2f : 0.6f;
            float rep = company.Reputation / 100f;
            return Clamp(0.2f, 1.5f, (cashScore * 0.6f) + (rep * 0.6f));
        }

        private static void AddAlertOnce(Company company, string alert)
        {
            if (company == null || string.IsNullOrWhiteSpace(alert)) return;
            for (int i = 0; i < company.Risk.ActiveAlerts.Count; i++)
            {
                if (company.Risk.ActiveAlerts[i] == alert) return;
            }
            company.Risk.ActiveAlerts.Add(alert);
        }

        private static float Clamp(float min, float max, float value)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}


