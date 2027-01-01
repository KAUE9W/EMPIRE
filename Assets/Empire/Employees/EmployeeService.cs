using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Companies;

namespace Empire.Employees
{
    public sealed class EmployeeService
    {
        private readonly Random _rng;

        public EmployeeService(int seed = 12345)
        {
            _rng = new Random(seed);
        }

        public Employee Hire(Company company, string roleId, string departmentId, string name, SeniorityLevel seniority)
        {
            if (company == null) throw new ArgumentNullException(nameof(company));
            Employee e = new Employee
            {
                CompanyId = company.Id,
                Name = string.IsNullOrWhiteSpace(name) ? GenerateName() : name.Trim(),
                RoleId = roleId ?? "general",
                DepartmentId = string.IsNullOrWhiteSpace(departmentId) ? "operations" : departmentId,
                Seniority = seniority,
                ExperienceYears = Math.Max(0, ((int)seniority * 2) + _rng.Next(0, 2)),
                SkillPrimary = Clamp(35f + ((int)seniority * 10f) + _rng.Next(-5, 8), 20f, 98f),
                SkillSecondary = Clamp(25f + ((int)seniority * 8f) + _rng.Next(-8, 10), 15f, 95f),
                Creativity = Clamp(30f + _rng.Next(0, 45), 10f, 99f),
                Leadership = Clamp(20f + ((int)seniority * 8f) + _rng.Next(0, 20), 10f, 99f),
                Productivity = Clamp(40f + ((int)seniority * 8f) + _rng.Next(-5, 10), 20f, 99f),
                Morale = 70f,
                Loyalty = 60f,
                LearningRate = Clamp(35f + _rng.Next(0, 40), 10f, 99f),
            };
            e.Salary = Money.FromCents((long)(e.MarketSalaryFloor().Cents * (0.95m + ((decimal)_rng.NextDouble() * 0.25m))));
            e.IsEmployed = true;
            company.EmployeeIds.Add(e.Id.Value);
            return e;
        }

        public void Fire(Company company, Employee employee)
        {
            if (company == null || employee == null) return;
            employee.IsEmployed = false;
            company.EmployeeIds.Remove(employee.Id.Value);
        }

        public Money MonthlyPayroll(Company company, List<Employee> employees)
        {
            long total = 0;
            for (int i = 0; i < employees.Count; i++)
            {
                Employee e = employees[i];
                if (!e.IsEmployed) continue;
                if (e.CompanyId != company.Id) continue;
                total += e.Salary.Cents;
            }
            return Money.FromCents(total);
        }

        public float TeamEffectiveness(Company company, List<Employee> employees, string departmentId = null)
        {
            int count = 0;
            float sum = 0f;
            float morale = 0f;
            for (int i = 0; i < employees.Count; i++)
            {
                Employee e = employees[i];
                if (!e.IsEmployed || e.CompanyId != company.Id) continue;
                if (!string.IsNullOrWhiteSpace(departmentId) && !string.Equals(e.DepartmentId, departmentId, StringComparison.OrdinalIgnoreCase)) continue;
                sum += e.EffectiveOutput();
                morale += e.Morale;
                count++;
            }

            float fallbackMorale = company.EmployeeMorale / 100f;
            float baseSolo = Clamp(0.20f * (0.7f + (fallbackMorale * 0.6f)), 0.15f, 0.35f);
            if (count == 0)
                return baseSolo;

            float avgMorale = (morale / count) / 100f;
            float moraleFactor = 0.75f + (avgMorale * 0.35f);
            // Aditivo com retorno decrescente: toda contratação sempre melhora o departamento.
            float teamContribution = (float)Math.Pow(sum, 0.65) * 0.48f * moraleFactor;
            return Clamp(baseSolo + teamContribution, 0.15f, 1.8f);
        }

        public string GenerateName()
        {
            string[] first = { "Ana", "Bruno", "Carla", "Diego", "Elisa", "Felipe", "Gabriel", "Helena", "Igor", "Julia", "Lucas", "Marina", "Nina", "Otavio", "Paula", "Rafael", "Sofia", "Tiago", "Vitor", "Yasmin" };
            string[] last = { "Silva", "Souza", "Costa", "Oliveira", "Almeida", "Pereira", "Lima", "Gomes", "Rocha", "Barros", "Mendes", "Nunes", "Araujo", "Cardoso", "Teixeira" };
            return first[_rng.Next(first.Length)] + " " + last[_rng.Next(last.Length)];
        }

        private static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
