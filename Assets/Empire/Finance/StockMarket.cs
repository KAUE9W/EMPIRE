using System;
using System.Collections.Generic;
using Empire.Companies;
using Empire.Core;
using Empire.Persistence;

namespace Empire.Finance
{
    [Serializable]
    public sealed class StockPosition
    {
        public string CompanyId;
        public int Shares;
        public long CostCents;
    }

    public static class StockMarket
    {
        public const int PositionLimit = 5000;
        private const int SharesIssued = 100000;
        private const decimal Commission = 0.005m;

        // Mercado secundário. Uma ordem pessoal nunca altera o balanço do emissor.
        public static Money Quote(Company c)
        {
            if (c == null || c.IsPlayerControlled || string.IsNullOrEmpty(c.Id.Value) ||
                c.Status == CompanyStatus.Bankrupt || c.Status == CompanyStatus.Closed ||
                c.Status == CompanyStatus.Acquired) return Money.Zero;

            decimal equity = (decimal)c.Ledger.TotalAssets().Cents - c.Ledger.TotalLiabilities().Cents;
            if (equity <= 0) return Money.Zero;
            // Limita o impacto de um único mês excepcional a metade do patrimônio.
            decimal earnings = ((decimal)c.MonthlyRevenue.Cents - c.MonthlyExpenses.Cents) * 6m;
            decimal premium = Math.Max(-equity / 2, Math.Min(equity / 2, earnings));
            decimal risk = (decimal)Math.Clamp(c.Risk.BankruptcyRisk, 0f, 100f);
            decimal valuation = (equity + premium) * (1m - risk / 125m);
            return Money.FromCents((long)Math.Round(valuation / SharesIssued, MidpointRounding.AwayFromZero));
        }

        private static StockPosition Find(CareerState career, Company c) =>
            c == null ? null : career?.StockPositions?.Find(p => p != null && p.CompanyId == c.Id.Value);

        public static int Owned(CareerState career, Company c) => Find(career, c)?.Shares ?? 0;

        public static Money AverageCost(CareerState career, Company c)
        {
            var p = Find(career, c);
            return p == null || p.Shares <= 0 ? Money.Zero :
                Money.FromCents((long)Math.Round((decimal)p.CostCents / p.Shares, MidpointRounding.AwayFromZero));
        }

        public static string Trade(CareerState career, Company c, int quantity)
        {
            if (career == null || c == null || c.IsPlayerControlled || c.Id.Value == career.CompanyId)
                return "Escolha uma empresa concorrente.";
            if (quantity == 0) return "Informe uma quantidade de ações.";
            var position = Find(career, c);
            int held = position?.Shares ?? 0;
            long next = (long)held + quantity;
            if (next < 0) return "Ações insuficientes para a venda.";
            if (next > PositionLimit) return "Limite de 5.000 ações por empresa.";
            long price = Quote(c).Cents;
            if (price <= 0) return "Negociação suspensa para esta empresa.";

            decimal gross = Math.Abs((decimal)quantity) * price;
            decimal fee = Math.Ceiling(gross * Commission);
            decimal payment = quantity > 0 ? gross + fee : fee - gross;
            if (quantity < 0 && payment >= 0) return "A venda não cobre a taxa.";
            decimal balance = career.PersonalCashCents - payment;
            if (balance < 0) return "Reserva pessoal insuficiente para a compra e a taxa.";
            if (balance > long.MaxValue) return "Venda acima do limite de saldo.";

            if (quantity > 0)
            {
                decimal cost = (position?.CostCents ?? 0L) + payment;
                if (cost > long.MaxValue) return "Compra acima do limite de custo.";
                if (position == null)
                {
                    position = new StockPosition { CompanyId = c.Id.Value };
                    career.StockPositions ??= new List<StockPosition>();
                    career.StockPositions.Add(position);
                }
                position.CostCents = (long)cost;
            }
            else if (next == 0) career.StockPositions.Remove(position);
            else position.CostCents = (long)Math.Round((decimal)position.CostCents * next / held);
            position.Shares = (int)next;
            career.PersonalCashCents = (long)balance;
            string action = quantity > 0 ? "Compra" : "Venda";
            return $"{action} de {Math.Abs(quantity)} ações por {Money.FromCents((long)Math.Abs(payment)).ToRawString()} com taxa.";
        }
    }
}