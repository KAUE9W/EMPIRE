using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Finance;

namespace Empire.Companies
{
    public enum CompanyStatus
    {
        Active,
        FinancialStress,
        Insolvent,
        InRecovery,
        Bankrupt,
        Acquired,
        Closed
    }

    [Serializable]
    public sealed class Company
    {
        public CompanyId Id;
        public string Name;
        public string SectorId;
        public string Country;
        public string City;
        public CompanyStatus Status = CompanyStatus.Active;
        public bool IsPlayerControlled;

        public Money CashOnHand = Money.Zero;
        public Money TotalDebt = Money.Zero;
        public Money MonthlyRevenue = Money.Zero;
        public Money MonthlyExpenses = Money.Zero;
        public float Reputation = 50f;           // 0-100
        public float MarketShare = 0f;           // 0-100
        public float EmployeeMorale = 70f;       // 0-100
        public int FoundedYear;

        public Ledger Ledger = new Ledger();
        public List<Department> Departments = new List<Department>();
        public List<string> ProductIds = new List<string>();
        public List<string> EmployeeIds = new List<string>();
        public List<string> ActiveProjectIds = new List<string>();
        public List<string> OwnedAssetIds = new List<string>();

        public CompanyRiskProfile Risk = new CompanyRiskProfile();

        public Company() { }

        public Company(string name, string sectorId, bool isPlayerControlled, DateTime foundedDate)
        {
            Id = CompanyId.New();
            Name = name;
            SectorId = sectorId;
            IsPlayerControlled = isPlayerControlled;
            FoundedYear = foundedDate.Year;
        }

        public Money MonthlyProfit() => MonthlyRevenue - MonthlyExpenses;

        public void EnsureDefaultDepartments()
        {
            if (Departments.Count > 0) return;
            Departments.Add(new Department("rnd", "Pesquisa e Desenvolvimento", 0.20m));
            Departments.Add(new Department("engineering", "Engenharia/Produção", 0.25m));
            Departments.Add(new Department("marketing", "Marketing", 0.10m));
            Departments.Add(new Department("hr", "Recursos Humanos", 0.08m));
            Departments.Add(new Department("operations", "Operações", 0.20m));
            Departments.Add(new Department("finance", "Financeiro", 0.07m));
            Departments.Add(new Department("quality", "Qualidade", 0.10m));
        }
    }

    [Serializable]
    public sealed class Department
    {
        public string Id;
        public string Name;
        public decimal BudgetShare; // 0..1
        public Money MonthlyBudget = Money.Zero;
        public float Efficiency = 50f;  // 0-100
        public int StaffCount;
        public int ManagerEmployeeIndex = -1;

        public Department() { }

        public Department(string id, string name, decimal budgetShare)
        {
            Id = id;
            Name = name;
            BudgetShare = budgetShare;
        }
    }

    [Serializable]
    public sealed class CompanyRiskProfile
    {
        public float BankruptcyRisk;        // 0-100
        public float LiquidityScore;        // 0-100
        public float DebtRatio;             // 0-1+
        public float CreditRatingScore;     // 0-100
        public int MonthsOfRunway;
        public Money ProjectedMonthlyBurn = Money.Zero;
        public List<string> ActiveAlerts = new List<string>();
        public DateTime LastEvaluatedAt;
    }
}
