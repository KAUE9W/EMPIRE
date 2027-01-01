using System;
using Empire.Core;

namespace Empire.Employees
{
    public enum SeniorityLevel
    {
        Estagiario = 0,
        Junior = 1,
        Pleno = 2,
        Senior = 3,
        Especialista = 4,
        Elite = 5
    }

    [Serializable]
    public sealed class Employee
    {
        public EmployeeId Id = EmployeeId.New();
        public CompanyId CompanyId;
        public string Name;
        public string RoleId;
        public string DepartmentId;
        public SeniorityLevel Seniority = SeniorityLevel.Junior;
        public int ExperienceYears;
        public float SkillPrimary;   // 0-100
        public float SkillSecondary; // 0-100
        public float Creativity;     // 0-100
        public float Leadership;     // 0-100
        public float Productivity;   // 0-100
        public float Morale = 70f;   // 0-100
        public float Loyalty = 60f;  // 0-100
        public float LearningRate = 50f; // 0-100
        public Money Salary = Money.Zero;
        public bool IsEmployed = true;

        public float EffectiveOutput()
        {
            float baseOutput = (SkillPrimary * 0.45f) + (SkillSecondary * 0.2f) + (Productivity * 0.2f) + (Morale * 0.15f);
            float seniorityBonus = 1f + ((int)Seniority * 0.08f);
            return (baseOutput / 100f) * seniorityBonus;
        }

        public Money MarketSalaryFloor()
        {
            decimal baseUnits = 2500m + ((int)Seniority * 3500m) + ((decimal)SkillPrimary * 120m);
            return Money.FromUnits(baseUnits);
        }
    }
}
