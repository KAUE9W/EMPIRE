using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Empire.Companies;
using Empire.Core;
using Empire.Finance;
using Empire.Products;
using Empire.Employees;
using Empire.Economy;

namespace Empire.Persistence
{
    public static class SaveService
    {
        public const int CurrentVersion = 3;

        public static string DefaultSaveDirectory =>
            Path.Combine(Application.persistentDataPath, "Saves");

        public static string SlotPath(string slotName)
        {
            string safe = string.IsNullOrWhiteSpace(slotName) ? "autosave" : slotName.Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
            return Path.Combine(DefaultSaveDirectory, safe + ".json");
        }

        public static SaveGameDto BuildSave(SimulationController sim, SimulationClock clock, CareerState career, NewsFeed news = null)
        {
            SaveGameDto dto = new SaveGameDto
            {
                Version = CurrentVersion,
                SavedAtUtc = DateTime.UtcNow.ToString("o"),
                Career = career ?? new CareerState(),
                Clock = new ClockDto
                {
                    CurrentDate = clock.CurrentDate.ToString("o"),
                    SimulationDay = clock.DayOfMonth,
                    TotalDaysElapsed = clock.TotalDaysElapsed,
                    Speed = (int)clock.Speed,
                    IsPaused = clock.IsPaused,
                    RealSecondsPerGameHour = clock.RealSecondsPerGameHour
                }
            };

            for (int i = 0; i < sim.Companies.Count; i++) dto.Companies.Add(MapCompany(sim.Companies[i]));
            for (int i = 0; i < sim.Products.Count; i++) dto.Products.Add(MapProduct(sim.Products[i]));
            for (int i = 0; i < sim.Investments.Count; i++) dto.Investments.Add(MapInvestment(sim.Investments[i]));
            for (int i = 0; i < sim.Projects.Count; i++) dto.Projects.Add(MapProject(sim.Projects[i]));
            for (int i = 0; i < sim.Employees.Count; i++) dto.Employees.Add(MapEmployee(sim.Employees[i]));
            if (news != null)
            {
                for (int i = 0; i < news.Items.Count; i++) dto.News.Add(news.Items[i]);
            }
            dto.Checksum = ComputeChecksum(dto);
            return dto;
        }

        public static string Serialize(SaveGameDto dto) => JsonUtility.ToJson(dto, true);

        public static SaveGameDto Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidOperationException("Save vazio.");
            SaveGameDto dto = JsonUtility.FromJson<SaveGameDto>(json);
            if (dto == null || dto.Version < 1) throw new InvalidOperationException("Save invalido.");
            if (dto.Version > CurrentVersion) throw new NotSupportedException($"Save versao {dto.Version} nao suportada.");
            string expected = dto.Checksum;
            dto.Checksum = "";
            string actual = ComputeChecksum(dto);
            dto.Checksum = expected;
            if (!string.IsNullOrEmpty(expected) && expected != actual)
                throw new InvalidOperationException("Save corrompido (checksum).");
            return dto;
        }

        public static void WriteToDisk(SaveGameDto dto, string slotName)
        {
            string path = SlotPath(slotName);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            try
            {
                File.WriteAllText(tmp, Serialize(dto));
                if (File.Exists(path))
                    File.Replace(tmp, path, path + ".bak");
                else
                    File.Move(tmp, path);
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
        }

        public static SaveGameDto ReadFromDisk(string slotName) => ReadFromDisk(slotName, out _);

        public static SaveGameDto ReadFromDisk(string slotName, out bool recoveredBackup)
        {
            string path = SlotPath(slotName);
            recoveredBackup = false;
            try
            {
                return Deserialize(File.ReadAllText(path));
            }
            catch (Exception ex) when ((ex is IOException || ex is ArgumentException ||
                                        ex is InvalidOperationException) && File.Exists(path + ".bak"))
            {
                // Never downgrade a newer save. Preserve the original file for inspection.
                SaveGameDto backup = Deserialize(File.ReadAllText(path + ".bak"));
                recoveredBackup = true;
                return backup;
            }
        }

        public static void ApplyToSimulation(SaveGameDto dto, SimulationController sim, SimulationClock clock, NewsFeed news = null)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            // Build em memória primeiro para evitar corromper estado atual em caso de erro.
            var companies = new List<Company>(dto.Companies != null ? dto.Companies.Count : 0);
            var products = new List<ProductInstance>(dto.Products != null ? dto.Products.Count : 0);
            var investments = new List<InvestmentOrder>(dto.Investments != null ? dto.Investments.Count : 0);
            var projects = new List<ProjectWorkItem>(dto.Projects != null ? dto.Projects.Count : 0);
            var employees = new List<Employee>(dto.Employees != null ? dto.Employees.Count : 0);

            if (dto.Companies != null)
            {
                for (int i = 0; i < dto.Companies.Count; i++)
                {
                    CompanyDto c = dto.Companies[i];
                    Company company = new Company
                    {
                        Id = new CompanyId(c.Id),
                        Name = c.Name,
                        SectorId = c.SectorId,
                        Country = c.Country,
                        City = c.City,
                        Status = (CompanyStatus)c.Status,
                        IsPlayerControlled = c.IsPlayerControlled,
                        CashOnHand = Money.FromCents(c.CashCents),
                        TotalDebt = Money.FromCents(c.DebtCents),
                        MonthlyRevenue = Money.FromCents(c.MonthlyRevenueCents),
                        MonthlyExpenses = Money.FromCents(c.MonthlyExpensesCents),
                        Reputation = c.Reputation,
                        MarketShare = c.MarketShare,
                        EmployeeMorale = c.EmployeeMorale,
                        FoundedYear = c.FoundedYear,
                        ProductIds = c.ProductIds ?? new List<string>(),
                        EmployeeIds = c.EmployeeIds ?? new List<string>(),
                        ActiveProjectIds = c.ActiveProjectIds ?? new List<string>(),
                        OwnedAssetIds = c.OwnedAssetIds ?? new List<string>(),
                        Risk = new CompanyRiskProfile
                        {
                            BankruptcyRisk = c.Risk != null ? c.Risk.BankruptcyRisk : 0,
                            LiquidityScore = c.Risk != null ? c.Risk.LiquidityScore : 0,
                            DebtRatio = c.Risk != null ? c.Risk.DebtRatio : 0,
                            LastEvaluatedAt = DateTime.TryParse(c.Risk?.LastEvaluatedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var evaluated) ? evaluated : default,
                            CreditRatingScore = c.Risk != null ? c.Risk.CreditRatingScore : 0,
                            MonthsOfRunway = c.Risk != null ? c.Risk.MonthsOfRunway : 0,
                            ProjectedMonthlyBurn = Money.FromCents(c.Risk != null ? c.Risk.ProjectedMonthlyBurnCents : 0),
                            ActiveAlerts = c.Risk != null && c.Risk.ActiveAlerts != null ? new List<string>(c.Risk.ActiveAlerts) : new List<string>()
                        }
                    };

                    if (c.Departments != null)
                    {
                        for (int d = 0; d < c.Departments.Count; d++)
                        {
                            DepartmentDto dd = c.Departments[d];
                            company.Departments.Add(new Department
                            {
                                Id = dd.Id,
                                Name = dd.Name,
                                BudgetShare = (decimal)dd.BudgetShare,
                                MonthlyBudget = Money.FromCents(dd.MonthlyBudgetCents),
                                Efficiency = dd.Efficiency,
                                StaffCount = dd.StaffCount,
                                ManagerEmployeeIndex = dd.ManagerEmployeeIndex
                            });
                        }
                    }
                    if (company.Departments.Count == 0) company.EnsureDefaultDepartments();

                    List<JournalEntry> journal = new List<JournalEntry>();
                    if (c.Journal != null)
                    {
                        for (int j = 0; j < c.Journal.Count; j++)
                        {
                            JournalEntryDto je = c.Journal[j];
                            JournalEntry entry = new JournalEntry();
                            entry.Id = je.Id;
                            DateTime.TryParse(je.Date, null, System.Globalization.DateTimeStyles.RoundtripKind, out entry.Date);
                            entry.Description = je.Description;
                            entry.Reference = je.Reference;
                            entry.Lines = new List<LedgerEntryLine>();
                            if (je.Lines != null)
                            {
                                for (int l = 0; l < je.Lines.Count; l++)
                                {
                                    LineDto ln = je.Lines[l];
                                    entry.Lines.Add(new LedgerEntryLine
                                    {
                                        AccountCode = ln.AccountCode,
                                        Debit = Money.FromCents(ln.DebitCents),
                                        Credit = Money.FromCents(ln.CreditCents),
                                        Memo = ln.Memo
                                    });
                                }
                            }
                            journal.Add(entry);
                        }
                    }
                    company.Ledger.RebuildFromJournal(journal);
                    company.CashOnHand = company.Ledger.GetBalance("1000");
                    company.TotalDebt = company.Ledger.TotalLiabilities();
                    companies.Add(company);
                }
            }

            if (dto.Products != null)
            {
                for (int i = 0; i < dto.Products.Count; i++)
                {
                    ProductDto p = dto.Products[i];
                    ProductInstance product = new ProductInstance
                    {
                        Id = new ProductId(p.Id),
                        CompanyId = new CompanyId(p.CompanyId),
                        SectorId = p.SectorId,
                        Name = p.Name,
                        Version = p.Version,
                        Status = (ProductStatus)p.Status,
                        UnitPrice = Money.FromCents(p.UnitPriceCents),
                        MonthlyOperatingCost = Money.FromCents(p.MonthlyOperatingCostCents),
                        UnitsSoldTotal = p.UnitsSoldTotal,
                        UnitsSoldLastMonth = p.UnitsSoldLastMonth,
                        QualityScore = p.QualityScore,
                        MarketFitScore = p.MarketFitScore
                    };
                    DateTime.TryParse(p.CreatedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out product.CreatedAt);
                    if (!string.IsNullOrEmpty(p.GameJson)) product.Game = JsonUtility.FromJson<GameProject>(p.GameJson);
                    product.LaunchedAtIso = string.IsNullOrEmpty(p.LaunchedAt) ? "" : p.LaunchedAt;

                    if (p.Attributes != null)
                    {
                        for (int a = 0; a < p.Attributes.Count; a++)
                        {
                            AttrDto ad = p.Attributes[a];
                            product.Attributes.Add(new ProductAttributeValue
                            {
                                AttributeId = ad.AttributeId,
                                Value = ad.Value,
                                TargetValue = ad.TargetValue
                            });
                        }
                    }
                    products.Add(product);
                }
            }

            if (dto.Investments != null)
            {
                for (int i = 0; i < dto.Investments.Count; i++)
                {
                    InvestmentDto inv = dto.Investments[i];
                    InvestmentOrder order = new InvestmentOrder
                    {
                        Id = inv.Id,
                        CompanyId = new CompanyId(inv.CompanyId),
                        InvestmentDefinitionId = inv.InvestmentDefinitionId,
                        TargetProductId = inv.TargetProductId,
                        DepartmentId = inv.DepartmentId,
                        Budget = Money.FromCents(inv.BudgetCents),
                        DeadlineDays = inv.DeadlineDays,
                        ElapsedDays = inv.ElapsedDays,
                        Progress = inv.Progress,
                        Status = (InvestmentOrderStatus)inv.Status,
                        RequestedBy = inv.RequestedBy,
                        Notes = inv.Notes
                    };
                    investments.Add(order);
                }
            }

            if (dto.Projects != null)
            {
                for (int i = 0; i < dto.Projects.Count; i++)
                {
                    ProjectDto p = dto.Projects[i];
                    ProjectWorkItem pr = new ProjectWorkItem
                    {
                        Id = new ProjectId(p.Id),
                        CompanyId = new CompanyId(p.CompanyId),
                        Name = p.Name,
                        SectorId = p.SectorId,
                        ProductId = p.ProductId,
                        DepartmentId = p.DepartmentId,
                        Status = (ProjectStatus)p.Status,
                        Budget = Money.FromCents(p.BudgetCents),
                        Spent = Money.FromCents(p.SpentCents),
                        DurationDays = p.DurationDays,
                        ElapsedDays = p.ElapsedDays,
                        Progress = p.Progress,
                        Risk = p.Risk,
                        Quality = p.Quality
                    };
                    projects.Add(pr);
                }
            }

            if (dto.Employees != null)
            {
                for (int i = 0; i < dto.Employees.Count; i++)
                {
                    EmployeeDto e = dto.Employees[i];
                    Employee emp = new Employee
                    {
                        Id = new EmployeeId(e.Id),
                        CompanyId = new CompanyId(e.CompanyId),
                        Name = e.Name,
                        RoleId = e.RoleId,
                        DepartmentId = e.DepartmentId,
                        Seniority = (SeniorityLevel)e.Seniority,
                        ExperienceYears = e.ExperienceYears,
                        SkillPrimary = e.SkillPrimary,
                        SkillSecondary = e.SkillSecondary,
                        Creativity = e.Creativity,
                        Leadership = e.Leadership,
                        Productivity = e.Productivity,
                        Morale = e.Morale,
                        Loyalty = e.Loyalty,
                        LearningRate = e.LearningRate,
                        Salary = Money.FromCents(e.SalaryCents),
                        IsEmployed = e.IsEmployed
                    };
                    employees.Add(emp);
                }
            }

            // Aplicação atômica (em memória): só limpa o estado após montar tudo.
            sim.ClearState();
            if (dto.Clock != null)
            {
                if (DateTime.TryParse(dto.Clock.CurrentDate, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime dt))
                    clock.RestoreDate(dt, dto.Clock.SimulationDay, dto.Clock.TotalDaysElapsed);
                clock.SetSpeed(Enum.IsDefined(typeof(SimulationSpeed), dto.Clock.Speed)
                    ? (SimulationSpeed)dto.Clock.Speed : SimulationSpeed.Normal);
                clock.SetPaused(dto.Clock.IsPaused);
                clock.RealSecondsPerGameHour = dto.Clock.RealSecondsPerGameHour <= 0 ? 2f : dto.Clock.RealSecondsPerGameHour;
            }

            for (int i = 0; i < companies.Count; i++) sim.Companies.Add(companies[i]);
            for (int i = 0; i < products.Count; i++) sim.Products.Add(products[i]);
            for (int i = 0; i < investments.Count; i++) sim.Investments.Add(investments[i]);
            for (int i = 0; i < projects.Count; i++) sim.Projects.Add(projects[i]);
            for (int i = 0; i < employees.Count; i++) sim.Employees.Add(employees[i]);

            // Remove IDs ativos órfãos (compatibilidade com saves antigos).
            for (int c = 0; c < sim.Companies.Count; c++)
            {
                Company company = sim.Companies[c];
                for (int k = company.ActiveProjectIds.Count - 1; k >= 0; k--)
                {
                    string id = company.ActiveProjectIds[k];
                    bool exists = false;
                    for (int i = 0; i < sim.Investments.Count; i++) { if (sim.Investments[i].Id == id) { exists = true; break; } }
                    if (!exists)
                    {
                        for (int i = 0; i < sim.Projects.Count; i++) { if (sim.Projects[i].Id.Value == id) { exists = true; break; } }
                    }
                    if (!exists) company.ActiveProjectIds.RemoveAt(k);
                }
            }

            if (news != null)
            {
                news.Clear();
                if (dto.News != null)
                {
                    for (int i = 0; i < dto.News.Count; i++) news.Items.Add(dto.News[i]);
                }
            }
        }
        private static CompanyDto MapCompany(Company c)
        {
            CompanyDto dto = new CompanyDto
            {
                Id = c.Id.Value,
                Name = c.Name,
                SectorId = c.SectorId,
                Country = c.Country,
                City = c.City,
                Status = (int)c.Status,
                IsPlayerControlled = c.IsPlayerControlled,
                CashCents = c.CashOnHand.Cents,
                DebtCents = c.TotalDebt.Cents,
                MonthlyRevenueCents = c.MonthlyRevenue.Cents,
                MonthlyExpensesCents = c.MonthlyExpenses.Cents,
                Reputation = c.Reputation,
                MarketShare = c.MarketShare,
                EmployeeMorale = c.EmployeeMorale,
                FoundedYear = c.FoundedYear,
                ProductIds = new List<string>(c.ProductIds),
                EmployeeIds = new List<string>(c.EmployeeIds),
                ActiveProjectIds = new List<string>(c.ActiveProjectIds),
                OwnedAssetIds = new List<string>(c.OwnedAssetIds),
                Risk = new RiskDto
                {
                    BankruptcyRisk = c.Risk.BankruptcyRisk,
                    LiquidityScore = c.Risk.LiquidityScore,
                    DebtRatio = c.Risk.DebtRatio,
                    LastEvaluatedAt = c.Risk.LastEvaluatedAt.ToString("o"),
                    CreditRatingScore = c.Risk.CreditRatingScore,
                    MonthsOfRunway = c.Risk.MonthsOfRunway,
                    ProjectedMonthlyBurnCents = c.Risk.ProjectedMonthlyBurn.Cents,
                    ActiveAlerts = new List<string>(c.Risk.ActiveAlerts)
                }
            };
            for (int i = 0; i < c.Departments.Count; i++)
            {
                Department d = c.Departments[i];
                dto.Departments.Add(new DepartmentDto
                {
                    Id = d.Id, Name = d.Name, BudgetShare = (double)d.BudgetShare,
                    MonthlyBudgetCents = d.MonthlyBudget.Cents, Efficiency = d.Efficiency,
                    StaffCount = d.StaffCount, ManagerEmployeeIndex = d.ManagerEmployeeIndex
                });
            }
            for (int i = 0; i < c.Ledger.Journal.Count; i++)
            {
                JournalEntry e = c.Ledger.Journal[i];
                JournalEntryDto je = new JournalEntryDto
                {
                    Id = e.Id,
                    Date = e.Date.ToString("o"),
                    Description = e.Description,
                    Reference = e.Reference
                };
                for (int l = 0; l < e.Lines.Count; l++)
                {
                    LedgerEntryLine line = e.Lines[l];
                    je.Lines.Add(new LineDto { AccountCode = line.AccountCode, DebitCents = line.Debit.Cents, CreditCents = line.Credit.Cents, Memo = line.Memo });
                }
                dto.Journal.Add(je);
            }
            return dto;
        }

        private static ProductDto MapProduct(ProductInstance p)
        {
            ProductDto dto = new ProductDto
            {
                Id = p.Id.Value,
                CompanyId = p.CompanyId.Value,
                SectorId = p.SectorId,
                Name = p.Name,
                Version = p.Version,
                Status = (int)p.Status,
                UnitPriceCents = p.UnitPrice.Cents,
                MonthlyOperatingCostCents = p.MonthlyOperatingCost.Cents,
                UnitsSoldTotal = p.UnitsSoldTotal,
                UnitsSoldLastMonth = p.UnitsSoldLastMonth,
                QualityScore = p.QualityScore,
                MarketFitScore = p.MarketFitScore,
                CreatedAt = p.CreatedAt.ToString("o"),
                GameJson = p.Game == null ? null : JsonUtility.ToJson(p.Game),
                LaunchedAt = p.LaunchedAtIso ?? ""
            };
            for (int i = 0; i < p.Attributes.Count; i++)
            {
                ProductAttributeValue a = p.Attributes[i];
                dto.Attributes.Add(new AttrDto { AttributeId = a.AttributeId, Value = a.Value, TargetValue = a.TargetValue });
            }
            return dto;
        }

        private static InvestmentDto MapInvestment(InvestmentOrder o)
        {
            return new InvestmentDto
            {
                Id = o.Id,
                CompanyId = o.CompanyId.Value,
                InvestmentDefinitionId = o.InvestmentDefinitionId,
                TargetProductId = o.TargetProductId,
                DepartmentId = o.DepartmentId,
                BudgetCents = o.Budget.Cents,
                DeadlineDays = o.DeadlineDays,
                ElapsedDays = o.ElapsedDays,
                Progress = o.Progress,
                Status = (int)o.Status,
                RequestedBy = o.RequestedBy,
                Notes = o.Notes
            };
        }

        private static ProjectDto MapProject(ProjectWorkItem p)
        {
            return new ProjectDto
            {
                Id = p.Id.Value,
                CompanyId = p.CompanyId.Value,
                Name = p.Name,
                SectorId = p.SectorId,
                ProductId = p.ProductId,
                DepartmentId = p.DepartmentId,
                Status = (int)p.Status,
                BudgetCents = p.Budget.Cents,
                SpentCents = p.Spent.Cents,
                DurationDays = p.DurationDays,
                ElapsedDays = p.ElapsedDays,
                Progress = p.Progress,
                Risk = p.Risk,
                Quality = p.Quality
            };
        }

        private static EmployeeDto MapEmployee(Employee e)
        {
            return new EmployeeDto
            {
                Id = e.Id.Value,
                CompanyId = e.CompanyId.Value,
                Name = e.Name,
                RoleId = e.RoleId,
                DepartmentId = e.DepartmentId,
                Seniority = (int)e.Seniority,
                ExperienceYears = e.ExperienceYears,
                SkillPrimary = e.SkillPrimary,
                SkillSecondary = e.SkillSecondary,
                Creativity = e.Creativity,
                Leadership = e.Leadership,
                Productivity = e.Productivity,
                Morale = e.Morale,
                Loyalty = e.Loyalty,
                LearningRate = e.LearningRate,
                SalaryCents = e.Salary.Cents,
                IsEmployed = e.IsEmployed
            };
        }

        private static string ComputeChecksum(SaveGameDto dto)
        {
            unchecked
            {
                long h = 17;
                h = h * 31 + dto.Version;
                h = h * 31 + (dto.Companies != null ? dto.Companies.Count : 0);
                h = h * 31 + (dto.Products != null ? dto.Products.Count : 0);
                h = h * 31 + (dto.Investments != null ? dto.Investments.Count : 0);
                if (dto.Version >= 2)
                    h = h * 31 + (dto.Employees != null ? dto.Employees.Count : 0);
                if (dto.Version >= 3)
                    h = h * 31 + (dto.Projects != null ? dto.Projects.Count : 0);
                if (dto.Companies != null)
                {
                    for (int i = 0; i < dto.Companies.Count; i++)
                    {
                        CompanyDto c = dto.Companies[i];
                        h = h * 31 + c.CashCents;
                        h = h * 31 + c.DebtCents;
                        h = h * 31 + (c.Journal != null ? c.Journal.Count : 0);
                        h = h * 31 + (c.Name != null ? c.Name.Length : 0);
                    }
                }
                return h.ToString("X16");
            }
        }
    }

    [Serializable]
    public sealed class SaveGameDto
    {
        public int Version;
        public string SavedAtUtc;
        public string Checksum;
        public CareerState Career = new CareerState();
        public ClockDto Clock = new ClockDto();
        public List<CompanyDto> Companies = new List<CompanyDto>();
        public List<ProductDto> Products = new List<ProductDto>();
        public List<InvestmentDto> Investments = new List<InvestmentDto>();
        public List<ProjectDto> Projects = new List<ProjectDto>();
        public List<EmployeeDto> Employees = new List<EmployeeDto>();
        public List<NewsRecord> News = new List<NewsRecord>();
    }

    [Serializable] public sealed class ClockDto { public string CurrentDate; public int SimulationDay; public int TotalDaysElapsed; public int Speed; public bool IsPaused; public float RealSecondsPerGameHour; }

    [Serializable]
    public sealed class CompanyDto
    {
        public string Id; public string Name; public string SectorId; public string Country; public string City;
        public int Status; public bool IsPlayerControlled;
        public long CashCents; public long DebtCents; public long MonthlyRevenueCents; public long MonthlyExpensesCents;
        public float Reputation; public float MarketShare; public float EmployeeMorale; public int FoundedYear;
        public List<string> ProductIds = new List<string>();
        public List<string> EmployeeIds = new List<string>();
        public List<string> ActiveProjectIds = new List<string>();
        public List<string> OwnedAssetIds = new List<string>();
        public RiskDto Risk = new RiskDto();
        public List<DepartmentDto> Departments = new List<DepartmentDto>();
        public List<JournalEntryDto> Journal = new List<JournalEntryDto>();
    }

    [Serializable]
    public sealed class RiskDto
    {
        public string LastEvaluatedAt;
        public float BankruptcyRisk; public float LiquidityScore; public float DebtRatio; public float CreditRatingScore;
        public int MonthsOfRunway; public long ProjectedMonthlyBurnCents; public List<string> ActiveAlerts = new List<string>();
    }

    [Serializable]
    public sealed class DepartmentDto
    {
        public string Id; public string Name; public double BudgetShare; public long MonthlyBudgetCents;
        public float Efficiency; public int StaffCount; public int ManagerEmployeeIndex;
    }

    [Serializable]
    public sealed class JournalEntryDto
    {
        public string Id; public string Date; public string Description; public string Reference;
        public List<LineDto> Lines = new List<LineDto>();
    }

    [Serializable]
    public sealed class LineDto { public string AccountCode; public long DebitCents; public long CreditCents; public string Memo; }

    [Serializable]
    public sealed class ProductDto
    {
        public string Id; public string CompanyId; public string SectorId; public string Name; public string Version;
        public int Status; public long UnitPriceCents; public long MonthlyOperatingCostCents;
        public int UnitsSoldTotal; public int UnitsSoldLastMonth; public float QualityScore; public float MarketFitScore;
        public string CreatedAt; public string LaunchedAt; public string GameJson;
        public List<AttrDto> Attributes = new List<AttrDto>();
    }

    [Serializable] public sealed class AttrDto { public string AttributeId; public float Value; public float TargetValue; }

    [Serializable]
    public sealed class InvestmentDto
    {
        public string Id; public string CompanyId; public string InvestmentDefinitionId; public string TargetProductId; public string DepartmentId;
        public long BudgetCents; public int DeadlineDays; public int ElapsedDays; public float Progress; public int Status;
        public string RequestedBy; public string Notes;
    }

    [Serializable]
    public sealed class ProjectDto
    {
        public string Id; public string CompanyId; public string Name; public string SectorId; public string ProductId; public string DepartmentId;
        public int Status; public long BudgetCents; public long SpentCents; public int DurationDays; public int ElapsedDays;
        public float Progress; public float Risk; public float Quality;
    }

    [Serializable]
    public sealed class EmployeeDto
    {
        public string Id; public string CompanyId; public string Name; public string RoleId; public string DepartmentId;
        public int Seniority; public int ExperienceYears;
        public float SkillPrimary; public float SkillSecondary; public float Creativity; public float Leadership; public float Productivity;
        public float Morale; public float Loyalty; public float LearningRate;
        public long SalaryCents; public bool IsEmployed;
    }
}
