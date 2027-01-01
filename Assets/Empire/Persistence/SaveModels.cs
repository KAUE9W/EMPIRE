using System;
using System.Collections.Generic;
using Empire.Companies;
using Empire.Products;

namespace Empire.Persistence
{
    [Serializable]
    public sealed class SaveGame
    {
        public int Version = 1;
        public DateTime SavedAtUtc;
        public string PlayerName;
        public CareerState Career = new CareerState();
        public SimulationState Simulation = new SimulationState();
        public List<Company> Companies = new List<Company>();
        public List<ProductInstance> Products = new List<ProductInstance>();
        public List<ProjectWorkItem> Projects = new List<ProjectWorkItem>();
        public List<InvestmentOrder> Investments = new List<InvestmentOrder>();
        public List<EmployeeRecord> Employees = new List<EmployeeRecord>();
        public List<NewsRecord> News = new List<NewsRecord>();
        public string Checksum;
    }

    [Serializable]
    public sealed class CareerState
    {
        public string PlayerName;
        public string Nationality;
        public string Country;
        public string City;
        public string Origin; // PequenoEmpreendedor, Trabalhador, Endividado, Herdeiro, Investidor, Milionario
        public string Difficulty; // Facil, Normal, Dificil, Realista
        public string CompanyId;
        public long PersonalCashCents;
        public long PersonalDebtCents;
        public int YearStarted;
        public bool IronmanBankruptcyEndsCareer;
        public List<Empire.Finance.StockPosition> StockPositions = new List<Empire.Finance.StockPosition>();
    }

    [Serializable]
    public sealed class SimulationState
    {
        public int Year;
        public int Month;
        public int Day;
        public int Hour;
        public int TotalDaysElapsed;
        public int Speed; // SimulationSpeed
        public float RealSecondsPerGameHour;
        public long GlobalInflationBasisPoints;
        public long BaseInterestRateBasisPoints;
    }

    [Serializable]
    public sealed class EmployeeRecord
    {
        public string Id;
        public string CompanyId;
        public string Name;
        public string RoleId;
        public string DepartmentId;
        public int Seniority; // 0-5
        public int ExperienceYears;
        public float SkillPrimary;
        public float SkillSecondary;
        public float Creativity;
        public float Productivity;
        public float Morale;
        public float Loyalty;
        public long SalaryCents;
        public bool IsEmployed = true;
    }

    [Serializable]
    public sealed class NewsRecord
    {
        public DateTime Date;
        public string Category;
        public string Headline;
        public string Body;
        public string SourceCompanyId;
    }
}
