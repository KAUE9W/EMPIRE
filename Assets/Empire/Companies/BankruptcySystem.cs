using System;
using Empire.Core;
using Empire.Finance;

namespace Empire.Companies
{
    public enum RecoveryActionType
    {
        RenegotiateDebt,
        JudicialRecovery,
        SellProperty,
        SellEquipment,
        SellPatent,
        SellSubsidiary,
        Layoffs,
        CutExpenses,
        CancelProject,
        SeekInvestor,
        IssueShares,
        ReplaceExecutive,
        ChangeStrategy,
        Merge
    }

    [Serializable]
    public sealed class RecoveryAction
    {
        public RecoveryActionType Type;
        public string Label;
        public Money EstimatedCashImpact;
        public float SuccessChance;     // 0-1
        public float ReputationImpact;  // -100..100
        public float MoraleImpact;      // -100..100
        public int ExecutionDays;
    }

    /// <summary>
    /// Avalia risco financeiro e aplica consequências progressivas.
    /// Não gera falência arbitrária: tudo deriva do estado financeiro real.
    /// </summary>
    public static class BankruptcySystem
    {
        public static void Evaluate(Company company, DateTime now, bool closing = true)
        {
            if (company == null) return;

            FinancialSnapshot snap = company.Ledger.CreateSnapshot(now);
            company.CashOnHand = snap.Cash;
            company.TotalDebt = snap.TotalLiabilities;
            company.Risk.ActiveAlerts.Clear();
            DateTime previous = company.Risk.LastEvaluatedAt;
            bool nextPeriod = previous.Year < now.Year || (previous.Year == now.Year && previous.Month < now.Month);
            if (closing) company.Risk.LastEvaluatedAt = now;

            decimal revenue = company.MonthlyRevenue.Cents;
            decimal expenses = company.MonthlyExpenses.Cents;
            decimal burn = expenses - revenue;
            company.Risk.ProjectedMonthlyBurn = Money.FromCents((long)Math.Max(0, burn));

            if (burn <= 0)
            {
                company.Risk.MonthsOfRunway = 999;
            }
            else
            {
                company.Risk.MonthsOfRunway = (int)Math.Floor((double)snap.Cash.Cents / (double)burn);
            }

            company.Risk.DebtRatio = snap.TotalAssets.Cents <= 0
                ? (snap.TotalLiabilities.Cents > 0 ? 10f : 0f)
                : (float)snap.TotalLiabilities.Cents / (float)Math.Max(1, snap.TotalAssets.Cents);

            company.Risk.LiquidityScore = CalculateLiquidityScore(snap, company);
            company.Risk.CreditRatingScore = CalculateCreditScore(snap, company);
            company.Risk.BankruptcyRisk = CalculateBankruptcyRisk(snap, company);

            ApplyConsequences(company, snap, closing && nextPeriod);
        }

        private static float CalculateLiquidityScore(FinancialSnapshot snap, Company company)
        {
            if (company.MonthlyExpenses.Cents <= 0) return 100f;
            float months = (float)snap.Cash.Cents / (float)Math.Max(1, company.MonthlyExpenses.Cents);
            return Clamp(0f, 100f, months * 20f); // 5 meses = 100
        }

        private static float CalculateCreditScore(FinancialSnapshot snap, Company company)
        {
            float score = 70f;
            score -= Clamp(0f, 50f, company.Risk.DebtRatio * 35f);
            score += Clamp(-20f, 20f, (company.Reputation - 50f) * 0.4f);
            if (snap.NetIncome.Cents < 0) score -= 10f;
            if (company.Risk.MonthsOfRunway < 2) score -= 20f;
            return Clamp(0f, 100f, score);
        }

        private static float CalculateBankruptcyRisk(FinancialSnapshot snap, Company company)
        {
            float risk = 0f;

            if (snap.Cash.Cents <= 0) risk += 40f;
            if (snap.NetIncome.Cents < 0) risk += 15f;
            if (company.Risk.MonthsOfRunway <= 0) risk += 25f;
            else if (company.Risk.MonthsOfRunway < 2) risk += 20f;
            else if (company.Risk.MonthsOfRunway < 4) risk += 10f;

            if (company.Risk.DebtRatio > 1.5f) risk += 20f;
            else if (company.Risk.DebtRatio > 1.0f) risk += 10f;
            else if (company.Risk.DebtRatio > 0.7f) risk += 5f;

            if (company.EmployeeMorale < 25f) risk += 10f;
            else if (company.EmployeeMorale < 45f) risk += 5f;

            if (company.Reputation < 20f) risk += 10f;

            return Clamp(0f, 100f, risk);
        }

        private static void ApplyConsequences(Company company, FinancialSnapshot snap, bool nextPeriod)
        {
            if (company.Status == CompanyStatus.Bankrupt || company.Status == CompanyStatus.Closed || company.Status == CompanyStatus.Acquired)
            {
                return;
            }

            float risk = company.Risk.BankruptcyRisk;

            if (risk >= 90f || (snap.Cash.Cents <= 0 && snap.TotalLiabilities > snap.TotalAssets && company.Risk.MonthsOfRunway <= 0))
            {
                if (company.Status != CompanyStatus.Insolvent || !nextPeriod)
                {
                    company.Status = CompanyStatus.Insolvent;
                    company.Risk.ActiveAlerts.Add("Insolvência. Reforce o caixa pelo celular antes do próximo fechamento.");
                    return;
                }
                company.Status = CompanyStatus.Bankrupt;
                company.Risk.ActiveAlerts.Add("Falência decretada: passivos superam capacidade de pagamento.");
                return;
            }

            if (risk >= 75f)
            {
                company.Status = CompanyStatus.Insolvent;
                company.EmployeeMorale = Clamp(0f, 100f, company.EmployeeMorale - 5f);
                company.Reputation = Clamp(0f, 100f, company.Reputation - 2f);
                company.Risk.ActiveAlerts.Add("Insolvência: crédito restrito e risco de corrida.");
                company.Risk.ActiveAlerts.Add("Fornecedores exigem pagamento antecipado.");
                return;
            }

            if (risk >= 50f)
            {
                company.Status = CompanyStatus.FinancialStress;
                company.EmployeeMorale = Clamp(0f, 100f, company.EmployeeMorale - 2f);
                company.Risk.ActiveAlerts.Add("Estresse financeiro: atraso salarial e queda de moral.");
                if (company.Risk.MonthsOfRunway < 3)
                {
                    company.Risk.ActiveAlerts.Add($"Runway curto: {company.Risk.MonthsOfRunway} mês(es).");
                }
                return;
            }

            if (company.Status == CompanyStatus.InRecovery && risk < 35f)
            {
                company.Status = CompanyStatus.Active;
                company.Risk.ActiveAlerts.Add("Recuperação concluída: operação estabilizada.");
                return;
            }

            if (company.Status == CompanyStatus.FinancialStress || company.Status == CompanyStatus.Insolvent)
            {
                company.Status = CompanyStatus.InRecovery;
                company.Risk.ActiveAlerts.Add("Em recuperação: indicadores melhorando.");
                return;
            }

            company.Status = CompanyStatus.Active;
        }

        public static RecoveryAction[] GetDefaultRecoveryActions(Company company)
        {
            return new[]
            {
                new RecoveryAction { Type = RecoveryActionType.RenegotiateDebt, Label = "Renegociar dívidas", EstimatedCashImpact = Money.Zero, SuccessChance = 0.6f, ReputationImpact = -2f, MoraleImpact = 0f, ExecutionDays = 14 },
                new RecoveryAction { Type = RecoveryActionType.SellEquipment, Label = "Vender equipamentos", EstimatedCashImpact = Money.FromUnits(50000m), SuccessChance = 0.8f, ReputationImpact = -1f, MoraleImpact = -2f, ExecutionDays = 7 },
                new RecoveryAction { Type = RecoveryActionType.Layoffs, Label = "Reduzir quadro", EstimatedCashImpact = Money.FromUnits(30000m), SuccessChance = 0.9f, ReputationImpact = -8f, MoraleImpact = -20f, ExecutionDays = 3 },
                new RecoveryAction { Type = RecoveryActionType.SeekInvestor, Label = "Buscar investidor", EstimatedCashImpact = Money.FromUnits(200000m), SuccessChance = 0.35f, ReputationImpact = 1f, MoraleImpact = 2f, ExecutionDays = 30 },
                new RecoveryAction { Type = RecoveryActionType.IssueShares, Label = "Emitir ações", EstimatedCashImpact = Money.FromUnits(150000m), SuccessChance = 0.45f, ReputationImpact = -1f, MoraleImpact = 0f, ExecutionDays = 21 },
                new RecoveryAction { Type = RecoveryActionType.CancelProject, Label = "Cancelar projeto", EstimatedCashImpact = Money.FromUnits(20000m), SuccessChance = 1f, ReputationImpact = -3f, MoraleImpact = -5f, ExecutionDays = 1 }
            };
        }

        private static float Clamp(float min, float max, float value)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
